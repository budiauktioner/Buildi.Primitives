using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.TextScanning;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// Tire size notation (<c>däckdimension</c>), e.g. <c>205/55R16</c> or <c>315/70R22.5 154/150L</c>
/// for commercial truck tires, with optional load index, speed symbol, dual load index for
/// twin-mounted tires, and commercial <c>C</c> designation.
/// </summary>
/// <remarks>
/// <para>Besides ISO metric sizes (section width / aspect ratio, construction, rim diameter), the
/// notations still found in the Swedish vehicle register and on older, agricultural, ATV and
/// motorcycle tires are accepted (see <see cref="TireSizeNotation"/>):</para>
/// <list type="bullet">
/// <item><description><c>155R13</c>, <c>185R14C</c> — metric width without aspect ratio (<see cref="TireSizeNotation.MetricWithoutAspectRatio"/>).</description></item>
/// <item><description><c>12R22.5</c>, <c>11.00-28</c>, <c>8.5-14</c> — width in inches (<see cref="TireSizeNotation.Inch"/>).</description></item>
/// <item><description><c>25x8-12</c>, <c>31x10.50R15</c> — overall diameter × width in inches (<see cref="TireSizeNotation.Flotation"/>).</description></item>
/// <item><description><c>130/60-13</c> — metric bias-ply size with a hyphen instead of a construction letter.</description></item>
/// <item><description><c>4.80/4.00-8</c> — small-wheel size with two alternative widths in inches (<see cref="TireSizeNotation.SmallWheel"/>).</description></item>
/// </list>
/// <para>Markings are also read: <c>ZR</c> inside the size (<c>205/55ZR16</c>, <see cref="HasZSpeedRating"/>), the US
/// service prefixes <c>P</c> and <c>LT</c> (<c>LT265/70R17</c>, <see cref="ServiceType"/>), and trailing
/// <c>XL</c>/<c>RF</c>/<c>Reinforced</c>, <c>M+S</c>/<c>M&amp;S</c>/<c>M/S</c> and <c>3PMSF</c> flags
/// (<see cref="IsReinforced"/>, <see cref="IsMudAndSnow"/>, <see cref="IsSevereSnowRated"/>).</para>
/// <para>A hyphen between width and rim means bias-ply construction, so <see cref="Construction"/>
/// is <c>D</c>, while the normalized form keeps the hyphen. <c>Rx</c> (<c>155/80Rx13</c>) and a load
/// index in parentheses (<c>195/65 R15 (95)T</c>) are accepted too.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.iso.org/standard/4600.html">ISO 4000-1 — Passenger car tyres and rims</see></description></item>
/// <item><description><see href="https://en.wikipedia.org/wiki/Tire_code">Wikipedia — Tire code</see></description></item>
/// </list>
/// </remarks>
public sealed class TireDimension : IEquatable<TireDimension>, IComparable<TireDimension>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Tire Dimension", "Däckdimension", "🛞", ["https://www.iso.org/standard/4600.html", "https://en.wikipedia.org/wiki/Tire_code"]);

    private const int MinWidthMm = 100;
    private const int MaxWidthMm = 400;
    private const int MaxRadialWidthMm = 999;
    private const int MinHyphenWidthMm = 60;
    private const int MinAspectRatio = 20;
    private const int MaxAspectRatio = 90;
    private const decimal MinRimInches = 10m;
    private const decimal MaxRimInches = 26.5m;
    private const decimal MinInchRimInches = 8m;
    private const decimal MaxInchRimInches = 54m;
    private const decimal MinWholeInchWidthRimInches = 15m;
    private const decimal MinAgriculturalWideRimInches = 20m;
    private const int MinAgriculturalAspectRatio = 60;
    private const decimal MinWidthInches = 3m;
    private const decimal MaxWidthInches = 30m;
    private const decimal MinOverallDiameterInches = 15m;
    private const decimal MaxOverallDiameterInches = 60m;
    private const decimal MinSmallWheelRimInches = 4m;
    private const decimal MaxSmallWheelRimInches = 12m;
    private const int MinLoadIndex = 0;
    private const int MaxLoadIndex = 279;

    private const string Rim = @"(?<rim>[0-9]{1,2}(?:[.,][0-9])?)";
    private const string ServicePrefix = @"(?<svc>[Pp]|[Ll][Tt])?";
    private const string Flags = @"(?<flags>(?:\s*(?i:XL|RF|Reinforced|M\+S|M&S|M/S|3PMSF))*)";
    private const string Suffix = @"\s?(?<c>C)?\s?(?:[\(\s]?(?<load>[0-9]{2,3})(?:/(?<dual>[0-9]{2,3}))?\s?\)?\s?(?<speed>[A-Za-z])?\s?\)?\s?)?" + Flags + @"\s*";

    private static readonly Regex MetricPattern = new(
        @"^\s*" + ServicePrefix + @"(?<width>[0-9]{3})/(?<aspect>[0-9]{2})\s*(?:(?<z>[Zz])(?<cons>[Rr])|(?<cons>[RDBrdb]))\s*[xX]?\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MetricHyphenPattern = new(
        @"^\s*(?<width>[1-9][0-9]{1,2})/(?<aspect>[0-9]{2})\s*-\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MetricWithoutAspectPattern = new(
        @"^\s*" + ServicePrefix + @"(?<width>[0-9]{3})\s*(?<cons>[RDBrdb])\s*[xX]?\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InchPattern = new(
        @"^\s*(?<width>[0-9]{1,2}(?:[.,][0-9]{1,2})?)\s*(?:(?<cons>[RDBrdb])|(?<hyphen>-))\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FlotationPattern = new(
        @"^\s*" + ServicePrefix + @"(?<diameter>[0-9]{2}(?:[.,][0-9]{1,2})?)\s*[xX×]\s*(?<width>[0-9]{1,2}(?:[.,][0-9]{1,2})?)\s*(?:(?<cons>[RDBrdb])|(?<hyphen>-))\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SmallWheelPattern = new(
        @"^\s*(?<width>[0-9][.,][0-9]{2})/(?<alt>[0-9][.,][0-9]{2})\s*-\s*" + Rim + Suffix + "$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ScanPattern = new(
        @"(?<![0-9.,:/])(?:(?<![A-Za-z])(?:P|LT))?(?:[0-9]{3}/[0-9]{2}\s*Z?[RDBrdb]\s*[0-9]{2}(?:[.,][0-9])?|[0-9]{3}[Rr][0-9]{2}|[0-9]{2}[xX][0-9]{1,2}(?:[.,][0-9]{1,2})?[Rr][0-9]{2})C?(?:\s+([0-9]{2,3})(?:/([0-9]{2,3}))?\s*([A-Za-z])?(?![A-Za-z]))?(?:\s+(?:XL|RF|M\+S|M&S|3PMSF)(?![A-Za-z0-9]))*(?![0-9])(?![.,:][0-9])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Section width in millimetres, e.g. <c>205</c>, or <see langword="null"/> when the width is
    /// given in inches (<see cref="TireSizeNotation.Inch"/> and <see cref="TireSizeNotation.Flotation"/>).
    /// </summary>
    public int? WidthMm { get; }

    /// <summary>
    /// Section width in inches, e.g. <c>11.00</c> in <c>11.00-28</c> or <c>8</c> in <c>25x8-12</c>,
    /// or <see langword="null"/> for metric sizes.
    /// </summary>
    public decimal? WidthInches { get; }

    /// <summary>
    /// Second, alternative section width in inches for small-wheel sizes, e.g. <c>4.00</c> in <c>4.80/4.00-8</c>;
    /// otherwise <see langword="null"/>.
    /// </summary>
    public decimal? AlternateWidthInches { get; }

    /// <summary>
    /// Aspect ratio (sidewall height as a percentage of section width), e.g. <c>55</c>, or
    /// <see langword="null"/> when the notation has no aspect ratio, e.g. <c>155R13</c>.
    /// </summary>
    public int? AspectRatio { get; }

    /// <summary>Overall tire diameter in inches for flotation sizes, e.g. <c>25</c> in <c>25x8-12</c>; otherwise <see langword="null"/>.</summary>
    public decimal? OverallDiameterInches { get; }

    /// <summary>The size notation the value was written in, e.g. <see cref="TireSizeNotation.Metric"/>.</summary>
    public TireSizeNotation Notation { get; }

    /// <summary>Construction code: <c>R</c> radial, <c>D</c> diagonal (also for hyphenated bias-ply sizes), <c>B</c> bias belt.</summary>
    public char Construction { get; }

    /// <summary>Rim diameter in inches, e.g. <c>16</c> or <c>22.5</c> for half-inch commercial rims.</summary>
    public decimal RimDiameterInches { get; }

    /// <summary>Whether the tire has a commercial <c>C</c> designation for light truck / van use.</summary>
    public bool IsCommercial { get; }

    /// <summary>Optional load index, e.g. <c>91</c> in <c>205/55R16 91H</c>.</summary>
    public int? LoadIndex { get; }

    /// <summary>Optional dual (twin-mounted) load index, e.g. <c>150</c> in <c>315/70R22.5 154/150L</c>.</summary>
    public int? DualLoadIndex { get; }

    /// <summary>Optional speed rating letter, e.g. <c>H</c> in <c>205/55R16 91H</c>.</summary>
    public char? SpeedRating { get; }

    /// <summary>Whether the size carries the <c>ZR</c> marking for tires rated above 240 km/h, e.g. <c>205/55ZR16</c>.</summary>
    public bool HasZSpeedRating { get; }

    /// <summary>US service-type prefix, e.g. <see cref="TireServiceType.LightTruck"/> for <c>LT265/70R17</c>.</summary>
    public TireServiceType ServiceType { get; }

    /// <summary>Whether the tire is marked reinforced (<c>XL</c>, <c>RF</c> or <c>Reinforced</c>).</summary>
    public bool IsReinforced { get; }

    /// <summary>Whether the tire is marked mud and snow (<c>M+S</c>, <c>M&amp;S</c> or <c>M/S</c>).</summary>
    public bool IsMudAndSnow { get; }

    /// <summary>Whether the tire carries the three-peak mountain snowflake marking (<c>3PMSF</c>).</summary>
    public bool IsSevereSnowRated { get; }

    /// <summary>
    /// Normalized compact form, e.g. <c>205/55R16</c>, <c>205/55R16 91H</c>, <c>315/70R22.5 154/150L</c>,
    /// <c>155R13</c>, <c>11.00-28</c>, <c>25x8-12</c>, <c>205/55ZR16</c>, <c>LT265/70R17</c> or <c>205/55R16 91V XL</c>.
    /// </summary>
    public string Value { get; }

    private readonly bool _hyphen;

    private TireDimension(
        TireSizeNotation notation,
        int? widthMm,
        decimal? widthInches,
        decimal? alternateWidthInches,
        int? aspectRatio,
        decimal? overallDiameterInches,
        char construction,
        bool hyphen,
        decimal rimDiameterInches,
        bool isCommercial,
        int? loadIndex,
        int? dualLoadIndex,
        char? speedRating,
        TireMarkings markings)
    {
        Notation = notation;
        WidthMm = widthMm;
        WidthInches = widthInches;
        AlternateWidthInches = alternateWidthInches;
        AspectRatio = aspectRatio;
        OverallDiameterInches = overallDiameterInches;
        Construction = construction;
        _hyphen = hyphen;
        RimDiameterInches = rimDiameterInches;
        IsCommercial = isCommercial;
        LoadIndex = loadIndex;
        DualLoadIndex = dualLoadIndex;
        SpeedRating = speedRating;
        HasZSpeedRating = markings.Z;
        ServiceType = markings.Service;
        IsReinforced = markings.Reinforced;
        IsMudAndSnow = markings.MudAndSnow;
        IsSevereSnowRated = markings.SevereSnow;
        Value = BuildCore(compact: true) + BuildLoadSuffix() + BuildFlagSuffix();
    }

    public static bool TryParse(string? input, out TireDimension? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = InputSanitization.CollapseWhitespace(input);

        Match match;
        if ((match = MetricPattern.Match(trimmed)).Success)
        {
            var width = ParseInt(match.Groups["width"]);
            var aspect = ParseInt(match.Groups["aspect"]);
            if (aspect is < MinAspectRatio or > MaxAspectRatio) return false;
            if (width is >= MinWidthMm and <= MaxWidthMm &&
                TryCreate(match, TireSizeNotation.Metric, width, null, null, aspect, null, MinRimInches, MaxRimInches, out result))
                return true;
            if (width is < MinWidthMm or > MaxRadialWidthMm || char.ToUpperInvariant(match.Groups["cons"].Value[0]) != 'R')
                return false;
            var minAgriculturalRim = width > MaxWidthMm ? MinAgriculturalWideRimInches : MaxRimInches;
            if (width <= MaxWidthMm && aspect < MinAgriculturalAspectRatio) return false;
            return TryCreate(match, TireSizeNotation.Metric, width, null, null, aspect, null, minAgriculturalRim, MaxInchRimInches, out result);
        }

        if ((match = MetricHyphenPattern.Match(trimmed)).Success)
        {
            var width = ParseInt(match.Groups["width"]);
            var aspect = ParseInt(match.Groups["aspect"]);
            if (width is < MinHyphenWidthMm or > MaxWidthMm) return false;
            if (aspect is < MinAspectRatio or > MaxAspectRatio) return false;
            return TryCreate(match, TireSizeNotation.Metric, width, null, null, aspect, null, MinRimInches, MaxRimInches, out result);
        }

        if ((match = MetricWithoutAspectPattern.Match(trimmed)).Success)
        {
            var width = ParseInt(match.Groups["width"]);
            if (width is < MinWidthMm or > MaxWidthMm) return false;
            return TryCreate(match, TireSizeNotation.MetricWithoutAspectRatio, width, null, null, null, null, MinRimInches, MaxRimInches, out result);
        }

        if ((match = FlotationPattern.Match(trimmed)).Success)
        {
            var diameter = ParseDecimal(match.Groups["diameter"]);
            var width = ParseDecimal(match.Groups["width"]);
            if (diameter < MinOverallDiameterInches || diameter > MaxOverallDiameterInches) return false;
            if (width < MinWidthInches || width > MaxWidthInches || width >= diameter) return false;
            return TryCreate(match, TireSizeNotation.Flotation, null, width, null, null, diameter, MinInchRimInches, MaxInchRimInches, out result);
        }

        if ((match = InchPattern.Match(trimmed)).Success)
        {
            var width = ParseDecimal(match.Groups["width"]);
            if (width < MinWidthInches || width > MaxWidthInches) return false;
            if (!match.Groups["width"].Value.AsSpan().ContainsAny(".,"))
            {
                if (!match.Groups["cons"].Success || char.ToUpperInvariant(match.Groups["cons"].Value[0]) != 'R') return false;
                return TryCreate(match, TireSizeNotation.Inch, null, width, null, null, null, MinWholeInchWidthRimInches, MaxInchRimInches, out result);
            }
            return TryCreate(match, TireSizeNotation.Inch, null, width, null, null, null, MinInchRimInches, MaxInchRimInches, out result);
        }

        if ((match = SmallWheelPattern.Match(trimmed)).Success)
        {
            var width = ParseDecimal(match.Groups["width"]);
            var alternate = ParseDecimal(match.Groups["alt"]);
            if (width < MinWidthInches || width > MaxWidthInches || alternate < MinWidthInches || alternate > width) return false;
            return TryCreate(match, TireSizeNotation.SmallWheel, null, width, alternate, null, null, MinSmallWheelRimInches, MaxSmallWheelRimInches, out result);
        }

        return false;
    }

    private static bool TryCreate(
        Match match,
        TireSizeNotation notation,
        int? widthMm,
        decimal? widthInches,
        decimal? alternateWidth,
        int? aspect,
        decimal? overallDiameter,
        decimal minRim,
        decimal maxRim,
        out TireDimension? result)
    {
        result = null;

        var rim = ParseDecimal(match.Groups["rim"]);
        if (rim < minRim || rim > maxRim) return false;

        var hyphen = !match.Groups["cons"].Success;
        var construction = hyphen ? 'D' : char.ToUpperInvariant(match.Groups["cons"].Value[0]);
        var isCommercial = match.Groups["c"].Success;

        int? loadIndex = null;
        int? dualLoadIndex = null;
        char? speedRating = null;
        if (match.Groups["load"].Success)
        {
            var load = ParseInt(match.Groups["load"]);
            if (load is < MinLoadIndex or > MaxLoadIndex) return false;
            loadIndex = load;

            if (match.Groups["dual"].Success)
            {
                var dual = ParseInt(match.Groups["dual"]);
                if (dual is < MinLoadIndex or > MaxLoadIndex) return false;
                dualLoadIndex = dual;
            }

            if (match.Groups["speed"].Success)
                speedRating = char.ToUpperInvariant(match.Groups["speed"].Value[0]);
        }
        else if (match.Groups["speed"].Success)
        {
            return false;
        }

        var service = match.Groups["svc"].Value.ToUpperInvariant() switch
        {
            "P" => TireServiceType.Passenger,
            "LT" => TireServiceType.LightTruck,
            _ => TireServiceType.Unknown,
        };
        if (service == TireServiceType.Passenger && notation != TireSizeNotation.Metric) return false;

        var markings = ParseFlags(match.Groups["flags"].Value) with { Z = match.Groups["z"].Success, Service = service };

        result = new TireDimension(notation, widthMm, widthInches, alternateWidth, aspect, overallDiameter, construction, hyphen,
            rim, isCommercial, loadIndex, dualLoadIndex, speedRating, markings);
        return true;
    }

    private readonly record struct TireMarkings(bool Z, TireServiceType Service, bool Reinforced, bool MudAndSnow, bool SevereSnow);

    private static TireMarkings ParseFlags(string flags)
    {
        var upper = flags.ToUpperInvariant();
        return new TireMarkings(
            false,
            TireServiceType.Unknown,
            upper.Contains("XL", StringComparison.Ordinal) || upper.Contains("RF", StringComparison.Ordinal) || upper.Contains("REINFORCED", StringComparison.Ordinal),
            upper.Contains("M+S", StringComparison.Ordinal) || upper.Contains("M&S", StringComparison.Ordinal) || upper.Contains("M/S", StringComparison.Ordinal),
            upper.Contains("3PMSF", StringComparison.Ordinal));
    }

    private static int ParseInt(Group group) =>
        int.Parse(group.Value, NumberStyles.Integer, CultureInfo.InvariantCulture);

    private static decimal ParseDecimal(Group group) =>
        decimal.Parse(group.Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture);

    public static TireDimension Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid tire dimension.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns display form with spaces around the construction letter, e.g. <c>205/55 R 16</c>,
    /// <c>205/55 R 16 91H</c>, <c>315/70 R 22.5 154/150L</c> for truck tires with dual load index,
    /// <c>155 R 13</c>, or <c>11.00-28</c> for hyphenated bias-ply sizes.
    /// Returns <see langword="null"/> when the input is invalid or empty.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>, returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false) =>
        TryParse(input, out var d) && d is not null
            ? d.ToString()
            : fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input)
                ? input!.Trim()
                : null;

    /// <summary>
    /// Returns normalized compact form, e.g. <c>205/55R16</c>, <c>205/55R16 91H</c>,
    /// <c>315/70R22.5 154/150L</c>, <c>155R13</c>, <c>12R22.5</c>, <c>11.00-28</c> or <c>25x8-12</c>.
    /// Returns <see langword="null"/> when the input is invalid.
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var d)) return d?.Value;
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the input is valid and already identical to its normalized form.
    /// </summary>
    public static bool IsNormalized(string? input) =>
        input is not null && Normalize(input.Trim()) == input.Trim();

    /// <summary>Returns normalized compact form, e.g. <c>205/55R16</c>, <c>315/70R22.5 154/150L</c> or <c>11.00-28</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns display form with spaces, e.g. <c>205/55 R 16</c>, <c>315/70 R 22.5 154/150L</c>, <c>205/55 ZR 16 91W XL</c> or <c>11.00-28</c>.</summary>
    public override string ToString() => BuildCore(compact: false) + BuildLoadSuffix() + BuildFlagSuffix();

    /// <summary>
    /// Scans unstructured text for substrings that look like tire dimensions, e.g. <c>205/55R16</c>,
    /// <c>155R13</c> or <c>31x10.50R15</c>. Metric sizes with an aspect ratio get
    /// <see cref="TextMatchConfidence.High"/>; the other notations get <see cref="TextMatchConfidence.Medium"/>.
    /// Hyphenated sizes such as <c>11.00-28</c>, <c>130/60-13</c> or <c>25x8-12</c> are not scanned because they
    /// cannot be told apart from time ranges, prices and dates in prose; use <see cref="TryParse"/> for those.
    /// The patterns are distinctive but scanning remains heuristic-based and may still produce false positives.
    /// </summary>
    public static IReadOnlyList<TextCandidate<TireDimension>> FindCandidatesInText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        var results = new List<TextCandidate<TireDimension>>();
        foreach (Match match in ScanPattern.Matches(text))
        {
            if (!TryParse(match.Value, out var dim)) continue;
            results.Add(new TextCandidate<TireDimension>(
                match.Index,
                match.Length,
                text.Substring(match.Index, match.Length),
                nameof(TireDimension),
                TextCandidateCategory.Vehicle,
                dim!.ToNormalizedString(),
                dim.ToString(),
                dim.ToMaskedString(),
                dim.Notation == TireSizeNotation.Metric ? TextMatchConfidence.High : TextMatchConfidence.Medium,
                dim));
        }

        return results;
    }

    private static string FormatInches(decimal value) =>
        value.ToString(CultureInfo.InvariantCulture);

    private static string FormatRimDiameter(decimal rim) =>
        rim % 1 == 0
            ? FormattableString.Invariant($"{(int)rim}")
            : rim.ToString("0.0", CultureInfo.InvariantCulture);

    private string BuildCore(bool compact, bool includeCommercial = true)
    {
        var rim = FormatRimDiameter(RimDiameterInches);
        var construction = HasZSpeedRating && includeCommercial ? $"Z{Construction}" : Construction.ToString();
        var separator = _hyphen ? "-" : compact ? construction : $" {construction} ";
        var prefix = !includeCommercial ? "" : ServiceType switch
        {
            TireServiceType.Passenger => "P",
            TireServiceType.LightTruck => "LT",
            _ => "",
        };
        var commercial = IsCommercial && includeCommercial ? (compact ? "C" : " C") : "";
        var width = Notation switch
        {
            TireSizeNotation.Metric => FormattableString.Invariant($"{WidthMm}/{AspectRatio}"),
            TireSizeNotation.MetricWithoutAspectRatio => FormattableString.Invariant($"{WidthMm}"),
            TireSizeNotation.Flotation => $"{FormatInches(OverallDiameterInches!.Value)}x{FormatInches(WidthInches!.Value)}",
            TireSizeNotation.SmallWheel => $"{FormatInches(WidthInches!.Value)}/{FormatInches(AlternateWidthInches!.Value)}",
            _ => FormatInches(WidthInches!.Value),
        };
        return $"{prefix}{width}{separator}{rim}{commercial}";
    }

    private string BuildFlagSuffix() =>
        (IsReinforced ? " XL" : "") + (IsMudAndSnow ? " M+S" : "") + (IsSevereSnowRated ? " 3PMSF" : "");

    private string BuildLoadSuffix()
    {
        if (!LoadIndex.HasValue) return "";
        var load = DualLoadIndex.HasValue
            ? FormattableString.Invariant($"{LoadIndex}/{DualLoadIndex}")
            : FormattableString.Invariant($"{LoadIndex}");
        return SpeedRating.HasValue ? $" {load}{SpeedRating}" : $" {load}";
    }

    public static bool operator ==(TireDimension? a, TireDimension? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(TireDimension? a, TireDimension? b) => !(a == b);
    public int CompareTo(TireDimension? other)
    {
        if (other is null) return 1;
        var c = Notation.CompareTo(other.Notation);
        if (c != 0) return c;
        c = Nullable.Compare(WidthMm, other.WidthMm);
        if (c != 0) return c;
        c = Nullable.Compare(WidthInches, other.WidthInches);
        if (c != 0) return c;
        c = Nullable.Compare(AlternateWidthInches, other.AlternateWidthInches);
        if (c != 0) return c;
        c = Nullable.Compare(OverallDiameterInches, other.OverallDiameterInches);
        if (c != 0) return c;
        c = Nullable.Compare(AspectRatio, other.AspectRatio);
        if (c != 0) return c;
        c = RimDiameterInches.CompareTo(other.RimDiameterInches);
        if (c != 0) return c;
        c = Construction.CompareTo(other.Construction);
        if (c != 0) return c;
        c = IsCommercial.CompareTo(other.IsCommercial);
        if (c != 0) return c;
        c = (LoadIndex ?? -1).CompareTo(other.LoadIndex ?? -1);
        if (c != 0) return c;
        c = (DualLoadIndex ?? -1).CompareTo(other.DualLoadIndex ?? -1);
        if (c != 0) return c;
        return (SpeedRating ?? '\0').CompareTo(other.SpeedRating ?? '\0');
    }
    public static bool operator <(TireDimension left, TireDimension right) => left.CompareTo(right) < 0;
    public static bool operator >(TireDimension left, TireDimension right) => left.CompareTo(right) > 0;
    public static bool operator <=(TireDimension left, TireDimension right) => left.CompareTo(right) <= 0;
    public static bool operator >=(TireDimension left, TireDimension right) => left.CompareTo(right) >= 0;

    public bool Equals(TireDimension? other) =>
        other is not null && BuildCore(compact: true, includeCommercial: false) == other.BuildCore(compact: true, includeCommercial: false);
    public override bool Equals(object? obj) => obj is TireDimension other && Equals(other);
    public override int GetHashCode() => BuildCore(compact: true, includeCommercial: false).GetHashCode(StringComparison.Ordinal);
}

/// <summary>The notation a <see cref="TireDimension"/> was written in.</summary>
public enum TireSizeNotation
{
    Unknown = 0,

    /// <summary>Metric width and aspect ratio, e.g. <c>205/55R16</c> or bias-ply <c>130/60-13</c>.</summary>
    Metric,

    /// <summary>Metric width without aspect ratio, e.g. <c>155R13</c> or <c>185R14C</c>.</summary>
    MetricWithoutAspectRatio,

    /// <summary>Width in inches, e.g. <c>12R22.5</c>, <c>11.00-28</c> or <c>8.5-14</c>.</summary>
    Inch,

    /// <summary>Overall diameter by width in inches, e.g. <c>25x8-12</c> or <c>31x10.50R15</c>.</summary>
    Flotation,

    /// <summary>Small-wheel size with two alternative widths in inches, e.g. <c>4.80/4.00-8</c> for trailers and garden machines.</summary>
    SmallWheel,
}

/// <summary>US service-type prefix of a <see cref="TireDimension"/>.</summary>
public enum TireServiceType
{
    /// <summary>No prefix, as on European ISO metric sizes.</summary>
    Unknown = 0,

    /// <summary><c>P</c>, P-metric passenger car tire, e.g. <c>P215/65R15</c>.</summary>
    Passenger,

    /// <summary><c>LT</c>, light truck tire, e.g. <c>LT265/70R17</c>.</summary>
    LightTruck,
}

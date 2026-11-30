using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.TextScanning;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// Wheel rim/wheel size notation (<c>fälgdimension</c>), e.g. <c>18x7J</c>.
/// Specifies rim diameter in inches, width in inches, and optional flange type, hump code and offset.
/// </summary>
/// <remarks>
/// <para>Accepts both diameter-first (<c>16x6.5J</c>) and width-first (<c>6.5Jx16</c>, <c>6.50J15</c>)
/// notation, truck rims without a flange letter in either order (<c>22.5x11.75</c>, <c>11.75x22.5</c>),
/// a hump code (<c>6Jx15H2</c>) and an offset written as <c>ET51</c> or, as in the Swedish vehicle
/// register, a trailing <c>- 44</c>.</para>
/// <para>Inch marks and the Swedish word <c>tum</c> are ignored (<c>17"x7"</c>, <c>17 tum x 7,5</c>, <c>17x7,5 tum</c>).
/// A diameter on its own parses when it is marked as such, <c>R17</c>, <c>17"</c> or <c>17 tum</c>; then
/// <see cref="WidthInches"/> is <see langword="null"/>.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://en.wikipedia.org/wiki/Wheel_sizing">Wikipedia — Wheel sizing</see></description></item>
/// <item><description><see href="https://www.etrto.org/">ETRTO — European Tyre and Rim Technical Organisation</see></description></item>
/// </list>
/// </remarks>
public sealed class WheelRimDimension : IEquatable<WheelRimDimension>, IComparable<WheelRimDimension>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Wheel Rim Dimension", "Fälgdimension", "⭕", ["https://en.wikipedia.org/wiki/Wheel_sizing", "https://www.etrto.org/"]);

    private const decimal MinDiameter = 10m;
    private const decimal MaxDiameter = 26m;
    private const decimal MinWidth = 3m;
    private const decimal MaxWidth = 16m;

    private const int MinOffsetMm = -99;
    private const int MaxOffsetMm = 199;

    private const string Flange = "(?<flange>JJ|JK|J|B|K|P|D)";
    private const string Hump = @"(?:\s*(?<hump>EH2\+|EH2|EH1|FH|CH|H2|H|SL))?";
    private const string EtOffset = @"(?:\s*ET\s*(?<et>-?[0-9]{1,3}))?";
    private const string Offset = @"(?:\s*ET\s*(?<et>-?[0-9]{1,3})|\s+-\s*(?<dash>[0-9]{1,3}))?";

    private static readonly Regex InchMarker = new(
        @"[""”″]|(?<![\p{L}])tums?(?![\p{L}])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex DiameterOnlyPattern = new(
        @"^\s*(?:R\s*(?<diameter>[0-9]{2}(?:[.,][0-9])?)|(?<diameter>[0-9]{2}(?:[.,][0-9])?)\s*(?:[""”″]|tums?))\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly decimal[] TruckRimDiameters = [17.5m, 19.5m, 22.5m, 24.5m];

    private static readonly Regex NormalPattern = new(
        @"^\s*(?<diameter>[0-9]{2}(?:[.,][0-9]{1,2})?)\s*[xX×]\s*(?<width>[0-9]{1,2}(?:[.,][0-9]{1,2})?)\s*" + Flange + "?" + Hump + EtOffset + @"\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex ReversedPattern = new(
        @"^\s*(?<width>[0-9]{1,2}(?:[.,][0-9]{1,2})?)\s*(?:" + Flange + @"\s*[xX×]?|[xX×])\s*(?<diameter>[0-9]{2}(?:[.,][0-9]{1,2})?)" + Hump + Offset + @"\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Normalized compact form, e.g. <c>18x7J</c>, or <c>R17</c> when only the diameter is known.</summary>
    public string Value { get; }

    /// <summary>Rim diameter in inches, e.g. <c>18</c>.</summary>
    public decimal DiameterInches { get; }

    /// <summary>Rim width in inches, e.g. <c>7</c>, or <see langword="null"/> when only the diameter is given, e.g. <c>R17</c>.</summary>
    public decimal? WidthInches { get; }

    /// <summary>Flange type code, e.g. <c>J</c>, <c>JJ</c>, or empty when not specified.</summary>
    public string FlangeType { get; }

    /// <summary>Hump (bead seat) code, e.g. <c>H2</c> in <c>6Jx15H2</c>, or <see langword="null"/> when not specified.</summary>
    public string? HumpCode { get; }

    /// <summary>Offset (<c>inpressningsdjup</c>, ET) in millimetres, e.g. <c>51</c> in <c>6.5Jx16 ET51</c>, or <see langword="null"/> when not specified.</summary>
    public int? OffsetMm { get; }

    private WheelRimDimension(decimal diameter, decimal? width, string flangeType, string? humpCode, int? offsetMm)
    {
        DiameterInches = diameter;
        WidthInches = width;
        FlangeType = flangeType;
        HumpCode = humpCode;
        OffsetMm = offsetMm;
        Value = BuildNormalized(diameter, width, flangeType, humpCode, offsetMm);
    }

    public static bool TryParse(string? input, out WheelRimDimension? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = InputSanitization.SanitizeInput(input!).Trim();

        var diameterOnly = DiameterOnlyPattern.Match(trimmed);
        if (diameterOnly.Success)
        {
            if (!TryParseDecimal(diameterOnly.Groups["diameter"].Value, out var d) || d < MinDiameter || d > MaxDiameter) return false;
            if (d != decimal.Truncate(d) && !TruckRimDiameters.Contains(d)) return false;
            result = new WheelRimDimension(d, null, "", null, null);
            return true;
        }

        trimmed = InchMarker.Replace(trimmed, " ").Trim();

        var normal = NormalPattern.Match(trimmed);
        if (normal.Success && TryCreate(normal, out result)) return true;

        var match = ReversedPattern.Match(trimmed);
        if (!match.Success) return false;
        if (normal.Success && !match.Groups["flange"].Success && !LooksLikeTruckRim(match)) return false;
        if (match.Groups["dash"].Success && !match.Groups["flange"].Success) return false;
        return TryCreate(match, out result);
    }

    private static bool LooksLikeTruckRim(Match match) =>
        match.Groups["width"].Value.AsSpan().ContainsAny(".,") ||
        (TryParseDecimal(match.Groups["diameter"].Value, out var diameter) && TruckRimDiameters.Contains(diameter));

    private static bool TryCreate(Match match, out WheelRimDimension? result)
    {
        result = null;
        if (!TryParseDecimal(match.Groups["diameter"].Value, out var diameter)) return false;
        if (!TryParseDecimal(match.Groups["width"].Value, out var width)) return false;
        if (diameter < MinDiameter || diameter > MaxDiameter) return false;
        if (width < MinWidth || width > MaxWidth) return false;

        int? offset = null;
        var offsetGroup = match.Groups["et"].Success ? match.Groups["et"] : match.Groups["dash"];
        if (offsetGroup.Success)
        {
            var et = int.Parse(offsetGroup.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            if (et is < MinOffsetMm or > MaxOffsetMm) return false;
            offset = et;
        }

        var flange = match.Groups["flange"].Success ? match.Groups["flange"].Value.ToUpperInvariant() : "";
        var hump = match.Groups["hump"].Success ? match.Groups["hump"].Value.ToUpperInvariant() : null;
        result = new WheelRimDimension(diameter, width, flange, hump, offset);
        return true;
    }

    public static WheelRimDimension Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid wheel rim dimension.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns spaced display form, e.g. <c>18 x 7 J</c>, <c>15 x 6 J H2</c>, <c>16 x 6.5 J ET51</c> or <c>17"</c>.
    /// Returns <see langword="null"/> when the input is invalid or empty.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false) =>
        TryParse(input, out var d) && d is not null
            ? d.ToString()
            : fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input)
                ? input!.Trim()
                : null;

    /// <summary>
    /// Returns normalized compact form, e.g. <c>18x7J</c>, <c>15x6JH2</c>, <c>16x6.5J ET51</c> or <c>R17</c>.
    /// Returns <see langword="null"/> when the input is invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input (empty strings become <see langword="null"/>).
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
        input is not null && Normalize(input) == input;

    /// <summary>Returns normalized compact form, e.g. <c>18x7J</c>, <c>16x6.5J ET51</c> or <c>R17</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns spaced display form, e.g. <c>18 x 7 J</c>, <c>16 x 6.5 J ET51</c> or <c>17"</c>.</summary>
    public override string ToString()
    {
        if (WidthInches is null) return FormatDecimal(DiameterInches) + "\"";
        var parts = new List<string> { FormatDecimal(DiameterInches), "x", FormatDecimal(WidthInches.Value) };
        if (FlangeType.Length > 0) parts.Add(FlangeType);
        if (HumpCode is not null) parts.Add(HumpCode);
        if (OffsetMm is not null) parts.Add(FormatOffset(OffsetMm.Value));
        return string.Join(' ', parts);
    }

    private static string BuildNormalized(decimal diameter, decimal? width, string flange, string? hump, int? offset)
    {
        if (width is null) return $"R{FormatDecimal(diameter)}";
        var core = $"{FormatDecimal(diameter)}x{FormatDecimal(width.Value)}{flange}{hump}";
        return offset is null ? core : $"{core} {FormatOffset(offset.Value)}";
    }

    private static string FormatOffset(int offset) =>
        FormattableString.Invariant($"ET{offset}");

    private static bool TryParseDecimal(string s, out decimal value)
    {
        value = 0;
        return decimal.TryParse(s.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    private static string FormatDecimal(decimal value)
    {
        var s = value.ToString(CultureInfo.InvariantCulture);
        if (s.Contains('.'))
            s = s.TrimEnd('0').TrimEnd('.');
        return s;
    }

    // --- Text scanning ---

    private static readonly Regex ScanPattern = new(
        @"(?<!\w)\d{1,2}(?:[.,]\d{1,2})?\s*(?:JJ|JK|J|B|K|P|D)?\s*[xX×]\s*\d{1,2}(?:[.,]\d{1,2})?\s*(?:JJ|JK|J|B|K|P|D)?(?:H2|H)?(?:\s*ET\s*-?\d{1,3})?(?!\w)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>
    /// Scans unstructured text for substrings that look like wheel rim dimensions (e.g. <c>18x7J</c>, <c>7.5Jx17</c>).
    /// This is heuristic-based and may produce false positives.
    /// </summary>
    public static IReadOnlyList<TextCandidate<WheelRimDimension>> FindCandidatesInText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        var results = new List<TextCandidate<WheelRimDimension>>();
        foreach (Match match in ScanPattern.Matches(text))
        {
            if (!TryParse(match.Value, out var dim)) continue;
            results.Add(new TextCandidate<WheelRimDimension>(
                match.Index, match.Length,
                text.Substring(match.Index, match.Length),
                nameof(WheelRimDimension), TextCandidateCategory.Vehicle,
                dim!.ToNormalizedString(), dim.ToString(),
                dim.ToMaskedString(),
                TextMatchConfidence.Medium,
                dim));
        }
        return results;
    }

    public static bool operator ==(WheelRimDimension? a, WheelRimDimension? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(WheelRimDimension? a, WheelRimDimension? b) => !(a == b);

    public int CompareTo(WheelRimDimension? other)
    {
        if (other is null) return 1;
        var c = DiameterInches.CompareTo(other.DiameterInches);
        if (c != 0) return c;
        c = Nullable.Compare(WidthInches, other.WidthInches);
        if (c != 0) return c;
        c = string.Compare(FlangeType, other.FlangeType, StringComparison.Ordinal);
        if (c != 0) return c;
        c = string.Compare(HumpCode, other.HumpCode, StringComparison.Ordinal);
        if (c != 0) return c;
        return Nullable.Compare(OffsetMm, other.OffsetMm);
    }

    public static bool operator <(WheelRimDimension left, WheelRimDimension right) => left.CompareTo(right) < 0;
    public static bool operator >(WheelRimDimension left, WheelRimDimension right) => left.CompareTo(right) > 0;
    public static bool operator <=(WheelRimDimension left, WheelRimDimension right) => left.CompareTo(right) <= 0;
    public static bool operator >=(WheelRimDimension left, WheelRimDimension right) => left.CompareTo(right) >= 0;

    public bool Equals(WheelRimDimension? other) =>
        other is not null && DiameterInches == other.DiameterInches &&
        WidthInches == other.WidthInches && FlangeType == other.FlangeType &&
        HumpCode == other.HumpCode && OffsetMm == other.OffsetMm;

    public override bool Equals(object? obj) => obj is WheelRimDimension other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(DiameterInches, WidthInches, FlangeType, HumpCode, OffsetMm);
}

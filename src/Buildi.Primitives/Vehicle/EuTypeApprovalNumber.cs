using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.TextScanning;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// Vehicle type-approval number (<c>typgodkännandenummer</c>), e.g. the EU whole-vehicle approval
/// <c>e9*2007/46*6364*09</c>.
/// </summary>
/// <remarks>
/// <para>Besides EU whole-vehicle approvals, the formats still found on registered vehicles in Sweden
/// are accepted and identified by <see cref="Scheme"/>:</para>
/// <list type="bullet">
/// <item><description><c>e5*KS07/46*0001*00</c>, <c>e5*NKS*1234*00</c> — EU and national small-series approvals (<see cref="TypeApprovalScheme.EuSmallSeries"/>).</description></item>
/// <item><description><c>e1-74/150-1234</c> — pre-2000 EEC directive approvals without an extension (<see cref="TypeApprovalScheme.EecLegacy"/>).</description></item>
/// <item><description><c>VV-LB-1234-56</c> — Swedish national approvals issued by Vägverket (<see cref="TypeApprovalScheme.SwedishNational"/>), with no directive.</description></item>
/// </list>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32018R0858">Regulation (EU) 2018/858</see> — EU type-approval framework</description></item>
/// <item><description><see href="https://unece.org/transport/vehicle-regulations">UNECE</see> — E-mark country codes</description></item>
/// <item><description><see href="https://www.transportstyrelsen.se/">Transportstyrelsen</see> — typgodkännande</description></item>
/// </list>
/// </remarks>
public sealed class EuTypeApprovalNumber : IEquatable<EuTypeApprovalNumber>, IComparable<EuTypeApprovalNumber>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("EU Type Approval Number", "Typgodkännandenummer", "✅", ["https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=CELEX:32018R0858", "https://unece.org/transport/vehicle-regulations", "https://www.transportstyrelsen.se/"]);

    private const int MaxCountryCode = 58;

    private const int SwedenCountryCode = 5;

    private static readonly Regex ApprovalPattern = new(
        @"^[eE](?<country>[0-9]{1,2})\*(?<directive>(?<ks>[Nn]?[Kk][Ss])[0-9/]*|[0-9/]+)\*(?<type>[0-9]+)\*(?<ext>[0-9]+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex EecLegacyPattern = new(
        @"^[eE](?<country>[0-9]{1,2})-(?<directive>[0-9]{2,4}/[0-9]{2,4})-(?<type>[0-9]+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SwedishNationalPattern = new(
        @"^VV-(?<category>[A-Z]{1,4})-(?<type>[0-9]+)-(?<ext>[0-9]+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Dictionary<int, string> EMarkCountries = new()
    {
        [1] = "Germany",
        [2] = "France",
        [3] = "Italy",
        [4] = "Netherlands",
        [5] = "Sweden",
        [6] = "Belgium",
        [7] = "Hungary",
        [8] = "Czech Republic",
        [9] = "Spain",
        [10] = "Serbia",
        [11] = "United Kingdom",
        [12] = "Austria",
        [13] = "Luxembourg",
        [14] = "Switzerland",
        [16] = "Norway",
        [17] = "Finland",
        [18] = "Denmark",
        [19] = "Romania",
        [20] = "Poland",
        [21] = "Portugal",
        [22] = "Russia",
        [23] = "Greece",
        [24] = "Ireland",
        [25] = "Croatia",
        [26] = "Slovenia",
        [27] = "Slovakia",
        [28] = "Belarus",
        [29] = "Estonia",
        [31] = "Bosnia and Herzegovina",
        [32] = "Latvia",
        [34] = "Bulgaria",
        [36] = "Lithuania",
        [37] = "Turkey",
        [39] = "Azerbaijan",
        [40] = "North Macedonia",
        [42] = "EU",
        [43] = "Japan",
        [45] = "Australia",
        [46] = "Ukraine",
        [47] = "South Africa",
        [48] = "New Zealand",
        [49] = "Cyprus",
        [50] = "Malta",
        [51] = "South Korea",
        [52] = "Malaysia",
        [53] = "Thailand",
        [54] = "Indonesia",
        [56] = "Montenegro",
        [57] = "San Marino",
        [58] = "Tunisia",
    };

    /// <summary>
    /// Canonical form, e.g. <c>e9*2007/46*6364*09</c>, <c>e5*NKS*1234*00</c>, <c>e1-74/150-1234</c>
    /// or <c>VV-LB-1234-56</c>.
    /// </summary>
    public string Value { get; }

    /// <summary>The approval scheme, e.g. <see cref="TypeApprovalScheme.EuWholeVehicle"/>.</summary>
    public TypeApprovalScheme Scheme { get; }

    /// <summary>E-mark country code, e.g. <c>9</c> for Spain, <c>5</c> for Sweden (also for Swedish national approvals).</summary>
    public int ApprovalCountryCode { get; }

    /// <summary>Country name for the E-mark code, or <see langword="null"/> if the code is unassigned.</summary>
    public string? ApprovalCountryName { get; }

    /// <summary>
    /// Directive or regulation reference, e.g. <c>2007/46</c>, <c>2018/858</c>, <c>NKS</c> or <c>74/150</c>,
    /// or <see langword="null"/> for Swedish national approvals.
    /// </summary>
    public string? Directive { get; }

    /// <summary>Type approval number, e.g. <c>6364</c>.</summary>
    public string TypeNumber { get; }

    /// <summary>Extension/variant number, e.g. <c>09</c>, or <see langword="null"/> for pre-2000 EEC approvals.</summary>
    public string? Extension { get; }

    /// <summary>Vehicle category code of a Swedish national approval, e.g. <c>LB</c> in <c>VV-LB-1234-56</c>; otherwise <see langword="null"/>.</summary>
    public string? NationalVehicleCategory { get; }

    private EuTypeApprovalNumber(string value, TypeApprovalScheme scheme, int approvalCountryCode,
        string? directive, string typeNumber, string? extension, string? nationalVehicleCategory)
    {
        Value = value;
        Scheme = scheme;
        ApprovalCountryCode = approvalCountryCode;
        ApprovalCountryName = EMarkCountries.GetValueOrDefault(approvalCountryCode);
        Directive = directive;
        TypeNumber = typeNumber;
        Extension = extension;
        NationalVehicleCategory = nationalVehicleCategory;
    }

    /// <summary>
    /// Attempts to parse a type-approval number such as <c>e9*2007/46*6364*09</c>,
    /// <c>e5*NKS*1234*00</c>, <c>E1-74/150-1234</c> or <c>VV-LB-1234-56</c>.
    /// </summary>
    public static bool TryParse(string? input, out EuTypeApprovalNumber? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = input!.Trim();

        var match = ApprovalPattern.Match(trimmed);
        if (match.Success)
        {
            if (!TryParseCountry(match, out var countryCode)) return false;
            var directive = match.Groups["directive"].Value.ToUpperInvariant();
            var typeNumber = match.Groups["type"].Value;
            var extension = match.Groups["ext"].Value;
            var scheme = match.Groups["ks"].Success ? TypeApprovalScheme.EuSmallSeries : TypeApprovalScheme.EuWholeVehicle;
            result = new EuTypeApprovalNumber($"e{countryCode}*{directive}*{typeNumber}*{extension}", scheme,
                countryCode, directive, typeNumber, extension, null);
            return true;
        }

        match = EecLegacyPattern.Match(trimmed);
        if (match.Success)
        {
            if (!TryParseCountry(match, out var countryCode)) return false;
            var directive = match.Groups["directive"].Value;
            var typeNumber = match.Groups["type"].Value;
            result = new EuTypeApprovalNumber($"e{countryCode}-{directive}-{typeNumber}", TypeApprovalScheme.EecLegacy,
                countryCode, directive, typeNumber, null, null);
            return true;
        }

        match = SwedishNationalPattern.Match(trimmed);
        if (match.Success)
        {
            var category = match.Groups["category"].Value.ToUpperInvariant();
            var typeNumber = match.Groups["type"].Value;
            var extension = match.Groups["ext"].Value;
            result = new EuTypeApprovalNumber($"VV-{category}-{typeNumber}-{extension}", TypeApprovalScheme.SwedishNational,
                SwedenCountryCode, null, typeNumber, extension, category);
            return true;
        }

        return false;
    }

    private static bool TryParseCountry(Match match, out int countryCode)
    {
        countryCode = int.Parse(match.Groups["country"].Value, CultureInfo.InvariantCulture);
        return countryCode is >= 1 and <= MaxCountryCode;
    }

    /// <summary>
    /// Parses an EU type-approval number. Throws <see cref="ArgumentException"/> on failure.
    /// </summary>
    public static EuTypeApprovalNumber Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid EU type-approval number.", nameof(input));
        return result!;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the input is a valid EU type-approval number.
    /// </summary>
    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the canonical type-approval number, e.g. <c>e9*2007/46*6364*09</c>.
    /// Returns <see langword="null"/> when the input is invalid or empty.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false) =>
        TryParse(input, out var e) ? e!.Value
            : fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input) ? input!.Trim() : null;

    /// <summary>
    /// Returns the canonical type-approval number, e.g. <c>e9*2007/46*6364*09</c>.
    /// Returns <see langword="null"/> when the input is invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input (empty strings become <see langword="null"/>).
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var e)) return e!.Value;
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }

    /// <summary>
    /// Returns <see langword="true"/> if the input is valid and already equals its canonical form.
    /// </summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the canonical type-approval number, e.g. <c>e9*2007/46*6364*09</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns the canonical type-approval number, e.g. <c>e9*2007/46*6364*09</c>.</summary>
    public override string ToString() => Value;

    // --- Text scanning ---

    private static readonly Regex ScanPattern = new(
        @"\b(?:[eE][0-9]{1,2}\*(?:N?KS[0-9/]*|[0-9/]+)\*[0-9]+\*[0-9]+|[eE][0-9]{1,2}-[0-9]{2,4}/[0-9]{2,4}-[0-9]+|VV-[A-Z]{1,4}-[0-9]+-[0-9]+)\b",
        RegexOptions.Compiled);

    /// <summary>
    /// Scans unstructured text for substrings that look like type-approval numbers
    /// (e.g. <c>e9*2007/46*6364*09</c>, <c>e1-74/150-1234</c>, <c>VV-LB-1234-56</c>).
    /// The structured formats are distinctive, but scanning remains heuristic-based and may produce false positives.
    /// </summary>
    public static IReadOnlyList<TextCandidate<EuTypeApprovalNumber>> FindCandidatesInText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        var results = new List<TextCandidate<EuTypeApprovalNumber>>();
        foreach (Match match in ScanPattern.Matches(text))
        {
            if (!TryParse(match.Value, out var approval)) continue;
            results.Add(new TextCandidate<EuTypeApprovalNumber>(
                match.Index, match.Length,
                text.Substring(match.Index, match.Length),
                nameof(EuTypeApprovalNumber), TextCandidateCategory.Vehicle,
                approval!.ToNormalizedString(), approval.ToString(),
                approval.ToMaskedString(),
                TextMatchConfidence.High,
                approval));
        }
        return results;
    }

    public static bool operator ==(EuTypeApprovalNumber? a, EuTypeApprovalNumber? b) =>
        a is null ? b is null : a.Equals(b);

    public static bool operator !=(EuTypeApprovalNumber? a, EuTypeApprovalNumber? b) => !(a == b);

    public bool Equals(EuTypeApprovalNumber? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is EuTypeApprovalNumber other && Equals(other);

    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    public int CompareTo(EuTypeApprovalNumber? other) =>
        other is null ? 1 : string.Compare(Value, other.Value, StringComparison.Ordinal);

    public static bool operator <(EuTypeApprovalNumber left, EuTypeApprovalNumber right) => left.CompareTo(right) < 0;
    public static bool operator >(EuTypeApprovalNumber left, EuTypeApprovalNumber right) => left.CompareTo(right) > 0;
    public static bool operator <=(EuTypeApprovalNumber left, EuTypeApprovalNumber right) => left.CompareTo(right) <= 0;
    public static bool operator >=(EuTypeApprovalNumber left, EuTypeApprovalNumber right) => left.CompareTo(right) >= 0;
}

/// <summary>The approval scheme of an <see cref="EuTypeApprovalNumber"/>.</summary>
public enum TypeApprovalScheme
{
    Unknown = 0,

    /// <summary>EU whole-vehicle type approval, e.g. <c>e9*2007/46*6364*09</c>.</summary>
    EuWholeVehicle,

    /// <summary>EU (<c>KS</c>) or national (<c>NKS</c>) small-series approval, e.g. <c>e5*NKS*1234*00</c>.</summary>
    EuSmallSeries,

    /// <summary>Pre-2000 EEC directive approval without an extension, e.g. <c>e1-74/150-1234</c>.</summary>
    EecLegacy,

    /// <summary>Swedish national approval issued by Vägverket, e.g. <c>VV-LB-1234-56</c>.</summary>
    SwedishNational,
}

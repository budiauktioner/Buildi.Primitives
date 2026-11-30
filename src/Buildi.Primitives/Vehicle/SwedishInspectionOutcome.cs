using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// Outcome of a Swedish vehicle inspection (<c>besiktningsresultat</c>), e.g. <c>Godkänd</c>,
/// <c>Underkänd</c> or <c>Körförbud</c>, parsed from register codes such as <c>GODK</c> or from the
/// Swedish and English names.
/// </summary>
/// <remarks>
/// <para>The outcomes follow Transportstyrelsen's rules for kontrollbesiktning (TSFS 2017:54):</para>
/// <list type="bullet">
/// <item><description>Approved: no defects.</description></item>
/// <item><description>Approved with remarks: only minor defects (assessment 2x) that must be fixed, with no re-inspection.</description></item>
/// <item><description>Rejected: defects with assessment 2, so a re-inspection (<c>efterkontroll</c>) is required.</description></item>
/// <item><description>Rejected without re-inspection: the defects must be fixed but the vehicle need not come back.</description></item>
/// <item><description>Driving ban: assessment 3 or S, so the vehicle may not be driven.</description></item>
/// <item><description>Aborted: assessment K, so the inspection could not be completed and the vehicle is rejected.</description></item>
/// </list>
/// <para>The short codes <c>GODK</c>, <c>PÅPEK</c>, <c>UAG</c>, <c>UGK</c>, <c>KBES</c> and <c>AVBR</c> appear in
/// register exports but are not published by Transportstyrelsen. Their mapping is an assumption based on the
/// outcome names. The weakest is <c>UGK</c>, read as rejected without re-inspection.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://transportstyrelsen.se/TSFS/TSFS%202017_54k.pdf">Transportstyrelsen — TSFS 2017:54 om kontrollbesiktning</see></description></item>
/// <item><description><see href="https://www.bilprovningen.se/arkiv/faq/besiktningsresultat--protokoll/vad-betyder-informationen-pa-besiktningsprotokollet">Bilprovningen — Vad betyder informationen på besiktningsprotokollet?</see></description></item>
/// </list>
/// </remarks>
public sealed class SwedishInspectionOutcome : IEquatable<SwedishInspectionOutcome>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new(
        "Inspection Outcome",
        "Besiktningsresultat",
        "🔧",
        ["https://transportstyrelsen.se/TSFS/TSFS%202017_54k.pdf", "https://www.bilprovningen.se/arkiv/faq/besiktningsresultat--protokoll/vad-betyder-informationen-pa-besiktningsprotokollet"]);

    private static readonly Lazy<Dictionary<string, SwedishInspectionOutcome>> Lookup = new(BuildLookup);
    private static readonly Regex KeyNormalizationPattern = new(@"[\s\-_,.]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Register code, e.g. <c>GODK</c>.</summary>
    public string Code { get; }

    /// <summary>English display name, e.g. <c>Approved</c>.</summary>
    public string EnglishName { get; }

    /// <summary>Localized (Swedish) display name, e.g. <c>Godkänd</c>.</summary>
    public string LocalizedName { get; }

    /// <summary>Whether the vehicle passed, with or without remarks.</summary>
    public bool IsApproved { get; }

    /// <summary>Whether the vehicle got a driving ban (<c>körförbud</c>).</summary>
    public bool IsDrivingBan { get; }

    /// <summary>Whether a re-inspection (<c>efterkontroll</c>) or a new inspection is needed.</summary>
    public bool RequiresReinspection { get; }

    /// <summary>Canonical register code; same as <see cref="Code"/>.</summary>
    public string Value => Code;

    public static readonly SwedishInspectionOutcome Approved = new("GODK", "Approved", "Godkänd", approved: true, ban: false, reinspection: false);
    public static readonly SwedishInspectionOutcome ApprovedWithRemarks = new("PÅPEK", "Approved with remarks", "Godkänd med anmärkning", approved: true, ban: false, reinspection: false);
    public static readonly SwedishInspectionOutcome Rejected = new("UAG", "Rejected, re-inspection required", "Underkänd med krav på efterkontroll", approved: false, ban: false, reinspection: true);
    public static readonly SwedishInspectionOutcome RejectedWithoutReinspection = new("UGK", "Rejected, no re-inspection required", "Underkänd utan krav på efterkontroll", approved: false, ban: false, reinspection: false);
    public static readonly SwedishInspectionOutcome DrivingBan = new("KBES", "Driving ban", "Körförbud", approved: false, ban: true, reinspection: true);
    public static readonly SwedishInspectionOutcome Aborted = new("AVBR", "Inspection aborted", "Avbruten besiktning", approved: false, ban: false, reinspection: true);

    /// <summary>All predefined inspection outcomes.</summary>
    public static IReadOnlyList<SwedishInspectionOutcome> All { get; } =
    [
        Approved, ApprovedWithRemarks, Rejected, RejectedWithoutReinspection, DrivingBan, Aborted
    ];

    private SwedishInspectionOutcome(string code, string englishName, string localizedName, bool approved, bool ban, bool reinspection)
    {
        Code = code;
        EnglishName = englishName;
        LocalizedName = localizedName;
        IsApproved = approved;
        IsDrivingBan = ban;
        RequiresReinspection = reinspection;
    }

    /// <summary>
    /// Attempts to parse a register code (<c>GODK</c>, <c>PÅPEK</c>, <c>UAG</c>, <c>UGK</c>, <c>KBES</c>, <c>AVBR</c>)
    /// or a Swedish or English outcome name (case-insensitive).
    /// </summary>
    public static bool TryParse(string? input, out SwedishInspectionOutcome? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;
        var key = NormalizeLookupKey(InputSanitization.SanitizeInput(input!));
        return key.Length > 0 && Lookup.Value.TryGetValue(key, out result);
    }

    public static SwedishInspectionOutcome Parse(string input)
    {
        if (!TryParse(input, out var r))
            throw new ArgumentException("Invalid Swedish inspection outcome.", nameof(input));
        return r!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the locale-dependent display name, e.g. <c>Godkänd</c> or <c>Approved</c>.
    /// Returns <see langword="null"/> when the input is invalid or empty.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r)) return r!.ToString();
        return fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input) ? input!.Trim() : null;
    }

    /// <summary>
    /// Returns the register code, e.g. <c>GODK</c> or <c>PÅPEK</c>.
    /// Returns <see langword="null"/> when the input is invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input
    /// (empty strings become <see langword="null"/>).
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r)) return r!.Code;
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }

    /// <summary>Returns <see langword="true"/> if the input is valid and already equals its register code.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the register code, e.g. <c>GODK</c>.</summary>
    public string ToNormalizedString() => Code;

    /// <summary>Returns the locale-dependent display name, e.g. <c>Godkänd</c> or <c>Approved</c>.</summary>
    public override string ToString() => PrimitivesDefaults.UseLocalizedDisplayNames ? LocalizedName : EnglishName;

    public static bool operator ==(SwedishInspectionOutcome? a, SwedishInspectionOutcome? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(SwedishInspectionOutcome? a, SwedishInspectionOutcome? b) => !(a == b);
    public bool Equals(SwedishInspectionOutcome? other) => other is not null && string.Equals(Code, other.Code, StringComparison.Ordinal);
    public override bool Equals(object? obj) => obj is SwedishInspectionOutcome other && Equals(other);
    public override int GetHashCode() => Code.GetHashCode(StringComparison.Ordinal);

    private static string NormalizeLookupKey(string s)
    {
        var folded = s.Trim().ToLowerInvariant().Replace('å', 'a').Replace('ä', 'a').Replace('ö', 'o');
        return KeyNormalizationPattern.Replace(folded, "");
    }

    private static void AddKey(Dictionary<string, SwedishInspectionOutcome> d, SwedishInspectionOutcome value, string key) =>
        d[NormalizeLookupKey(key)] = value;

    private static Dictionary<string, SwedishInspectionOutcome> BuildLookup()
    {
        var d = new Dictionary<string, SwedishInspectionOutcome>(StringComparer.Ordinal);
        foreach (var o in All)
        {
            AddKey(d, o, o.Code);
            AddKey(d, o, o.EnglishName);
            AddKey(d, o, o.LocalizedName);
        }

        AddKey(d, Approved, "Godkänt");
        AddKey(d, Approved, "Passed");
        AddKey(d, ApprovedWithRemarks, "Godkänd med brister");
        AddKey(d, ApprovedWithRemarks, "Godkänd med påpekande");
        AddKey(d, ApprovedWithRemarks, "Påpekande");
        AddKey(d, Rejected, "Underkänd");
        AddKey(d, Rejected, "Underkänt");
        AddKey(d, Rejected, "Underkänd med efterkontroll");
        AddKey(d, Rejected, "Failed");
        AddKey(d, Rejected, "Rejected");
        AddKey(d, RejectedWithoutReinspection, "Underkänd utan efterkontroll");
        AddKey(d, DrivingBan, "Körförbud vid besiktning");
        AddKey(d, Aborted, "Avbruten");
        AddKey(d, Aborted, "Aborted");
        return d;
    }
}

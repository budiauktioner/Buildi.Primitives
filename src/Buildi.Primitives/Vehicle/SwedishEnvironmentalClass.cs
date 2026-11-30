using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.TextScanning;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// A Swedish vehicle environmental class (<c>miljöklass</c>) as recorded in the Swedish vehicle
/// register, e.g. <c>2005</c>, <c>2005PM</c>, <c>MK1</c>, <c>EEV</c>, <c>El</c> or <c>Laddhybrid</c>.
/// </summary>
/// <remarks>
/// <para>The register's miljöklass field sits next to the Euro emission class
/// (<see cref="EuroEmissionClass"/>) and the eco-vehicle classification
/// (<see cref="SwedishEcoVehicleClassification"/>), but is neither: it is the Swedish exhaust
/// classification under the repealed law (2001:1080) on motor vehicle exhaust cleaning and the
/// earlier miljöklass 1–3 system from the 1993 model year, complemented by <c>El</c>,
/// <c>Elhybrid</c> and <c>Laddhybrid</c> under the exhaust cleaning law (2011:318).</para>
/// <para>A miljöklass does not map to a single Euro stage: miljöklass 2005 covers several Euro levels,
/// which is why <see cref="EuroEmissionClass"/> treats its <c>Miljöklass 2005</c> label as a representative default.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.transportstyrelsen.se/sv/vagtrafik/miljo/luftkvaliet-i-tatorter/avgaser/">Transportstyrelsen — Avgaser</see> — miljöklasser och utsläppsklasser</description></item>
/// <item><description><see href="https://www.transportstyrelsen.se/TSFS/TSFS%202009_59k.pdf">TSFS 2009:59</see> — fordonsuppgifter i vägtrafikregistret</description></item>
/// <item><description><see href="https://www.transportstyrelsen.se/globalassets/global/vag/fordon/for-fordonsbranschen/filbeskrivning---standardiserade-informationspaket.pdf">Transportstyrelsen — Filbeskrivning, standardiserade informationspaket</see> — kodförklaring för miljöklass (1E, 1H, 2000, 2005, 2005PM, 2008, EEV, EL, HYBRID, MK1–MK3)</description></item>
/// </list>
/// </remarks>
public sealed class SwedishEnvironmentalClass : IEquatable<SwedishEnvironmentalClass>, IComparable<SwedishEnvironmentalClass>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new(
        "Swedish Environmental Class",
        "Miljöklass",
        "🍃",
        [
            "https://www.transportstyrelsen.se/sv/vagtrafik/miljo/luftkvaliet-i-tatorter/avgaser/",
            "https://www.transportstyrelsen.se/TSFS/TSFS%202009_59k.pdf",
            "https://www.transportstyrelsen.se/globalassets/global/vag/fordon/for-fordonsbranschen/filbeskrivning---standardiserade-informationspaket.pdf",
        ]);

    private static readonly Lazy<Dictionary<string, SwedishEnvironmentalClass>> Lookup = new(BuildLookup);

    private static readonly Regex SeparatorRun = new(@"[\s\-_.]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ScanPattern = new(
        @"\bMiljöklass\s*(?:2005\s*PM|2000|2005|2008|EEV|Elhybrid|Laddhybrid|Hybrid|El|MK\s*[1-3]|1E|1H|III|II|I|[1-3])(?![\p{L}\p{N}])",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>Canonical register code, e.g. <c>2005PM</c>, <c>MK1</c> or <c>Laddhybrid</c>.</summary>
    public string Value { get; }

    /// <summary>English display name, e.g. <c>Environmental class 2005</c>.</summary>
    public string EnglishName { get; }

    /// <summary>Localized (Swedish) display name, e.g. <c>Miljöklass 2005</c>.</summary>
    public string LocalizedName { get; }

    /// <summary>English description of the class, e.g. <c>Diesel vehicles meeting class 2005 with a particulate filter.</c></summary>
    public string EnglishDescription { get; }

    /// <summary>Swedish description of the class, e.g. <c>Bilar med dieselmotor som klarar kraven i MK 2005 och har partikelfilter.</c></summary>
    public string LocalizedDescription { get; }

    /// <summary>Whether the class marks an electric or hybrid drivetrain, e.g. <c>true</c> for <c>El</c> and <c>Laddhybrid</c>.</summary>
    public bool IsElectrified { get; }

    public static readonly SwedishEnvironmentalClass Mk1 = new("MK1", "Environmental class 1", "Miljöklass 1", false,
        "Earliest Swedish environmental class, from the 1993 model year.",
        "Äldre miljöklassning, från 1993 års modell.");

    public static readonly SwedishEnvironmentalClass Mk2 = new("MK2", "Environmental class 2", "Miljöklass 2", false,
        "Older Swedish environmental class, from the 1993 model year.",
        "Äldre miljöklassning, från 1993 års modell.");

    public static readonly SwedishEnvironmentalClass Mk3 = new("MK3", "Environmental class 3", "Miljöklass 3", false,
        "Older Swedish environmental class, from the 1993 model year.",
        "Äldre miljöklassning, från 1993 års modell.");

    public static readonly SwedishEnvironmentalClass Electric2001 = new("1E", "Electric (until 2001)", "Miljöklass el (t.o.m. 2001)", true,
        "Electric vehicles registered up to 2001.",
        "Bilar som drivs med el (t.o.m. 2001).");

    public static readonly SwedishEnvironmentalClass Hybrid2001 = new("1H", "Hybrid (until 2001)", "Miljöklass hybrid (t.o.m. 2001)", true,
        "Vehicles with an electric and a combustion engine registered up to 2001.",
        "Bilar som drivs med el och förbränningsmotor, s.k. hybrid (t.o.m. 2001).");

    public static readonly SwedishEnvironmentalClass Class2000 = new("2000", "Environmental class 2000", "Miljöklass 2000", false,
        "Older vehicles and a few end-of-series vehicles.",
        "Äldre bilar samt ett fåtal bilar i slutserier.");

    public static readonly SwedishEnvironmentalClass Class2005 = new("2005", "Environmental class 2005", "Miljöklass 2005", false,
        "Vehicles meeting the requirements mandatory in the EU since 2006.",
        "Bilar som uppfyller de krav som är obligatoriska i EU sedan 2006.");

    public static readonly SwedishEnvironmentalClass Class2005Pm = new("2005PM", "Environmental class 2005 PM", "Miljöklass 2005PM", false,
        "Diesel vehicles meeting class 2005 with a particulate filter.",
        "Bilar med dieselmotor som klarar kraven i MK 2005 och har partikelfilter.");

    public static readonly SwedishEnvironmentalClass Class2008 = new("2008", "Environmental class 2008", "Miljöklass 2008", false,
        "Vehicles meeting the then decided upcoming requirements.",
        "Bilar som uppfyller beslutade kommande krav.");

    public static readonly SwedishEnvironmentalClass Eev = new("EEV", "Enhanced environmentally friendly vehicle", "EEV", false,
        "Vehicles meeting the voluntary requirements for enhanced environmentally friendly vehicles.",
        "Bilar som uppfyller krav för särskilt miljövänliga fordon (frivillig).");

    public static readonly SwedishEnvironmentalClass Electric = new("El", "Electric", "El", true,
        "Electric vehicles (from 2002).",
        "Bilar som drivs med el (fr.o.m. 2002).");

    public static readonly SwedishEnvironmentalClass Hybrid = new("Hybrid", "Hybrid", "Hybrid", true,
        "Vehicles with an electric and a combustion engine (from 2002).",
        "Bilar som drivs med el och förbränningsmotor (fr.o.m. 2002).");

    public static readonly SwedishEnvironmentalClass ElectricHybrid = new("Elhybrid", "Hybrid electric", "Elhybrid", true,
        "Hybrid electric vehicles that cannot be charged externally.",
        "Hybridelfordon som inte är externt laddbara.");

    public static readonly SwedishEnvironmentalClass PlugInHybrid = new("Laddhybrid", "Plug-in hybrid", "Laddhybrid", true,
        "Hybrid electric vehicles that can be charged externally.",
        "Hybridelfordon som är externt laddbara.");

    /// <summary>All predefined environmental classes.</summary>
    public static IReadOnlyList<SwedishEnvironmentalClass> All { get; } =
    [
        Mk1, Mk2, Mk3, Electric2001, Hybrid2001, Class2000, Class2005, Class2005Pm, Class2008, Eev,
        Electric, Hybrid, ElectricHybrid, PlugInHybrid
    ];

    private SwedishEnvironmentalClass(string value, string englishName, string localizedName, bool isElectrified,
        string englishDescription, string localizedDescription)
    {
        Value = value;
        EnglishName = englishName;
        LocalizedName = localizedName;
        IsElectrified = isElectrified;
        EnglishDescription = englishDescription;
        LocalizedDescription = localizedDescription;
    }

    public static bool TryParse(string? input, out SwedishEnvironmentalClass? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var key = NormalizeLookupKey(InputSanitization.SanitizeInput(input!));
        return Lookup.Value.TryGetValue(key, out result);
    }

    public static SwedishEnvironmentalClass Parse(string input)
    {
        if (!TryParse(input, out var r))
            throw new ArgumentException("Invalid Swedish environmental class.", nameof(input));
        return r!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the display name in the current UI culture, e.g. <c>Miljöklass 2005</c> (Swedish) or
    /// <c>Environmental class 2005</c> (English). Returns <see langword="null"/> when invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false) =>
        TryParse(input, out var r) ? r!.ToString()
            : fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input) ? input!.Trim() : null;

    /// <summary>
    /// Returns the canonical register code, e.g. <c>2005PM</c>, <c>MK1</c> or <c>Laddhybrid</c>.
    /// Returns <see langword="null"/> when invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input
    /// (empty strings become <see langword="null"/>).
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r)) return r!.Value;
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }

    /// <summary>Returns <see langword="true"/> if the input is valid and already equals its canonical register code.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the canonical register code, e.g. <c>2005PM</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Display name depending on <see cref="PrimitivesDefaults.UICulture"/>, e.g. <c>Miljöklass 2005</c>.</summary>
    public string DisplayName => PrimitivesDefaults.UseLocalizedDisplayNames ? LocalizedName : EnglishName;

    /// <summary>Returns the display name in the current UI culture, e.g. <c>Miljöklass 2005</c> or <c>Environmental class 2005</c>.</summary>
    public override string ToString() => DisplayName;

    /// <summary>
    /// Scans unstructured text for environmental classes written with the <c>Miljöklass</c> label, e.g.
    /// <c>Miljöklass 2005</c>, <c>miljöklass EEV</c> or <c>Miljöklass El</c>. Bare register codes such as
    /// <c>2005</c> are not scanned because they cannot be told apart from years.
    /// This is heuristic-based and may produce false positives.
    /// </summary>
    public static IReadOnlyList<TextCandidate<SwedishEnvironmentalClass>> FindCandidatesInText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];

        var results = new List<TextCandidate<SwedishEnvironmentalClass>>();
        foreach (Match match in ScanPattern.Matches(text))
        {
            if (!TryParse(match.Value, out var c)) continue;
            results.Add(new TextCandidate<SwedishEnvironmentalClass>(
                match.Index, match.Length,
                text.Substring(match.Index, match.Length),
                nameof(SwedishEnvironmentalClass), TextCandidateCategory.Vehicle,
                c!.ToNormalizedString(), c.ToString(),
                c.ToMaskedString(),
                TextMatchConfidence.Medium,
                c));
        }
        return results;
    }

    private static string NormalizeLookupKey(string s)
    {
        var folded = s.Trim().ToLowerInvariant();
        folded = folded.Replace("å", "a").Replace("ä", "a").Replace("ö", "o");
        return SeparatorRun.Replace(folded, "");
    }

    private static void AddKey(Dictionary<string, SwedishEnvironmentalClass> d, SwedishEnvironmentalClass value, string key)
    {
        var k = NormalizeLookupKey(key);
        if (k.Length == 0) return;
        d.TryAdd(k, value);
    }

    private static Dictionary<string, SwedishEnvironmentalClass> BuildLookup()
    {
        var d = new Dictionary<string, SwedishEnvironmentalClass>(StringComparer.Ordinal);

        foreach (var c in All)
        {
            AddKey(d, c, c.Value);
            AddKey(d, c, c.EnglishName);
            AddKey(d, c, c.LocalizedName);
            AddKey(d, c, $"Miljöklass {c.Value}");
            AddKey(d, c, $"MK {c.Value}");
        }

        AddKey(d, Mk1, "Miljöklass I");
        AddKey(d, Mk2, "Miljöklass II");
        AddKey(d, Mk3, "Miljöklass III");
        AddKey(d, Electric, "Electric vehicle");
        AddKey(d, Electric, "Elbil");
        AddKey(d, ElectricHybrid, "HEV");
        AddKey(d, ElectricHybrid, "Hybrid electric vehicle");
        AddKey(d, PlugInHybrid, "PHEV");
        AddKey(d, PlugInHybrid, "Plug-in hybrid electric vehicle");
        AddKey(d, PlugInHybrid, "Laddbar hybrid");

        return d;
    }

    public static bool operator ==(SwedishEnvironmentalClass? a, SwedishEnvironmentalClass? b) =>
        a is null ? b is null : a.Equals(b);
    public static bool operator !=(SwedishEnvironmentalClass? a, SwedishEnvironmentalClass? b) => !(a == b);

    public bool Equals(SwedishEnvironmentalClass? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is SwedishEnvironmentalClass other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    /// <summary>Orders by the sequence of <see cref="All"/>: older classes first (MK1–MK3, 1E/1H, 2000, 2005, 2005PM, 2008, EEV), electrified classes last.</summary>
    public int CompareTo(SwedishEnvironmentalClass? other) =>
        other is null ? 1 : Rank.CompareTo(other.Rank);

    private int Rank
    {
        get
        {
            for (var i = 0; i < All.Count; i++)
                if (ReferenceEquals(All[i], this)) return i;
            return -1;
        }
    }

    public static bool operator <(SwedishEnvironmentalClass a, SwedishEnvironmentalClass b) => a.CompareTo(b) < 0;
    public static bool operator >(SwedishEnvironmentalClass a, SwedishEnvironmentalClass b) => a.CompareTo(b) > 0;
    public static bool operator <=(SwedishEnvironmentalClass a, SwedishEnvironmentalClass b) => a.CompareTo(b) <= 0;
    public static bool operator >=(SwedishEnvironmentalClass a, SwedishEnvironmentalClass b) => a.CompareTo(b) >= 0;
}

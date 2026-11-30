using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// A vehicle or machine make (<c>fabrikat</c>, <c>märke</c>), e.g. <c>Volvo</c>, <c>Mercedes-Benz</c> or
/// <c>BMW</c>, with the all-caps spelling of registers turned into the usual brand spelling.
/// </summary>
/// <remarks>
/// <para>Known makes get their canonical spelling, so <c>MERCEDES-BENZ</c>, <c>MERCEDES BENZ</c> and
/// <c>mercedes</c> all become <c>Mercedes-Benz</c>, and <c>VOLKSWAGEN</c> becomes <c>Volkswagen</c>. Acronym
/// makes stay upper case (<c>BMW</c>, <c>MAN</c>, <c>DAF</c>, <c>VW</c>, <c>KTM</c>, <c>MG</c>, <c>JCB</c>).
/// An unknown make written in all caps or all lower case is title-cased word by word (<c>NORDIC TRAILER</c>
/// becomes <c>Nordic Trailer</c>). An unknown make in mixed case is kept as written. No list of makes can be
/// complete, so any make of letters, digits, spaces, hyphens, <c>&amp;</c>, <c>.</c> and <c>'</c> with at least
/// one letter is accepted.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.transportstyrelsen.se/">Transportstyrelsen</see> — vägtrafikregistret (fabrikat)</description></item>
/// <item><description><see href="https://en.wikipedia.org/wiki/List_of_car_brands">Wikipedia — List of car brands</see></description></item>
/// </list>
/// </remarks>
public sealed class VehicleMake : IEquatable<VehicleMake>, IComparable<VehicleMake>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Vehicle Make", "Fabrikat", "🏭", ["https://www.transportstyrelsen.se/", "https://en.wikipedia.org/wiki/List_of_car_brands"]);

    private const int MaxLength = 50;

    private static readonly Regex AllowedPattern = new(
        @"^[\p{L}0-9][\p{L}0-9 &.'\-]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex WhitespaceRun = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex WordPattern = new(@"[\p{L}0-9']+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex KeyPattern = new(@"[\s\-.']+", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> Acronyms = new(StringComparer.OrdinalIgnoreCase)
    {
        "BMW", "MAN", "DAF", "VW", "KTM", "MG", "JCB", "BYD", "DS", "GMC", "LDV", "BRP", "AGCO", "CFMOTO", "NIU", "MV", "TVS",
    };

    private static readonly string[] KnownMakes =
    [
        "Volvo", "Saab", "Scania", "Volkswagen", "Mercedes-Benz", "Audi", "Škoda", "Seat", "Cupra", "Porsche",
        "Toyota", "Lexus", "Ford", "Opel", "Peugeot", "Citroën", "Renault", "Dacia", "Fiat", "Alfa Romeo",
        "Kia", "Hyundai", "Nissan", "Mazda", "Honda", "Subaru", "Mitsubishi", "Suzuki", "Tesla", "Polestar",
        "Land Rover", "Jaguar", "Mini", "Smart", "Jeep", "Dodge", "Chevrolet", "Cadillac", "Lynk & Co", "Iveco",
        "Isuzu", "Hino", "Renault Trucks", "John Deere", "Valtra", "Massey Ferguson", "New Holland", "Case IH",
        "Fendt", "Claas", "Caterpillar", "Komatsu", "Hitachi", "Liebherr", "Kubota", "Doosan", "Volvo Penta",
        "Harley-Davidson", "Yamaha", "Kawasaki", "Ducati", "Husqvarna", "Triumph", "Can-Am", "Polaris", "Lynx",
        "Ski-Doo", "Hymer", "Kabe", "Adria", "Hobby", "Dethleffs", "Knaus", "Brenderup", "Schmitz Cargobull",
        "Kögel", "Krone", "Ifor Williams", "Zeekr", "Nio", "Xpeng", "Maxus", "Piaggio", "Vespa", "Aprilia",
    ];

    private static readonly Dictionary<string, string> Aliases = new(StringComparer.Ordinal)
    {
        ["mercedes"] = "Mercedes-Benz",
        ["mb"] = "Mercedes-Benz",
        ["skoda"] = "Škoda",
        ["citroen"] = "Citroën",
        ["kogel"] = "Kögel",
        ["cat"] = "Caterpillar",
        ["deere"] = "John Deere",
        ["harley"] = "Harley-Davidson",
        ["landrover"] = "Land Rover",
        ["lynkandco"] = "Lynk & Co",
        ["vag"] = "Volkswagen",
    };

    private static readonly Lazy<Dictionary<string, string>> Lookup = new(BuildLookup);

    /// <summary>The make in its canonical spelling, e.g. <c>Mercedes-Benz</c>, <c>BMW</c> or <c>Volvo</c>.</summary>
    public string Value { get; }

    /// <summary>Whether the make is one of the known makes with a canonical spelling.</summary>
    public bool IsKnown { get; }

    private VehicleMake(string value, bool isKnown)
    {
        Value = value;
        IsKnown = isKnown;
    }

    public static bool TryParse(string? input, out VehicleMake? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = WhitespaceRun.Replace(InputSanitization.SanitizeInput(input!).Trim(), " ");
        if (trimmed.Length == 0 || trimmed.Length > MaxLength) return false;
        if (!AllowedPattern.IsMatch(trimmed) || !trimmed.Any(char.IsLetter)) return false;

        if (Lookup.Value.TryGetValue(ToKey(trimmed), out var canonical))
        {
            result = new VehicleMake(canonical, isKnown: true);
            return true;
        }

        result = new VehicleMake(ApplyCasing(trimmed), isKnown: false);
        return true;
    }

    public static VehicleMake Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid vehicle make.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the make in its canonical spelling, e.g. <c>Mercedes-Benz</c> for <c>MERCEDES BENZ</c> or
    /// <c>BMW</c> for <c>bmw</c>.
    /// Returns <see langword="null"/> when the input is invalid or empty.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r)) return r!.Value;
        return fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input) ? input!.Trim() : null;
    }

    /// <summary>
    /// Returns the make in its canonical spelling, e.g. <c>Volkswagen</c> for <c>VOLKSWAGEN</c>.
    /// Returns <see langword="null"/> when the input is invalid.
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

    /// <summary>Returns <see langword="true"/> if the input is valid and already in its canonical spelling.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the make in its canonical spelling, e.g. <c>Mercedes-Benz</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns the make in its canonical spelling, e.g. <c>Mercedes-Benz</c>.</summary>
    public override string ToString() => Value;

    public static bool operator ==(VehicleMake? a, VehicleMake? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(VehicleMake? a, VehicleMake? b) => !(a == b);
    public bool Equals(VehicleMake? other) => other is not null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);
    public override bool Equals(object? obj) => obj is VehicleMake other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.OrdinalIgnoreCase);
    public int CompareTo(VehicleMake? other) => other is null ? 1 : string.Compare(Value, other.Value, StringComparison.OrdinalIgnoreCase);
    public static bool operator <(VehicleMake left, VehicleMake right) => left.CompareTo(right) < 0;
    public static bool operator >(VehicleMake left, VehicleMake right) => left.CompareTo(right) > 0;
    public static bool operator <=(VehicleMake left, VehicleMake right) => left.CompareTo(right) <= 0;
    public static bool operator >=(VehicleMake left, VehicleMake right) => left.CompareTo(right) >= 0;

    private static string ToKey(string s)
    {
        var folded = s.ToLowerInvariant().Replace("&", "and", StringComparison.Ordinal);
        folded = folded.Normalize(System.Text.NormalizationForm.FormD);
        folded = new string(folded.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return KeyPattern.Replace(folded, "");
    }

    private static string ApplyCasing(string s)
    {
        var hasUpper = s.Any(char.IsUpper);
        var hasLower = s.Any(char.IsLower);
        if (hasUpper && hasLower) return s;

        var culture = CultureInfo.GetCultureInfo("sv-SE");
        return WordPattern.Replace(s, m =>
            Acronyms.Contains(m.Value)
                ? m.Value.ToUpper(culture)
                : char.ToUpper(m.Value[0], culture) + m.Value[1..].ToLower(culture));
    }

    private static Dictionary<string, string> BuildLookup()
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var make in KnownMakes) d[ToKey(make)] = make;
        foreach (var acronym in Acronyms) d[ToKey(acronym)] = acronym.ToUpperInvariant();
        foreach (var (alias, make) in Aliases) d[alias] = make;
        return d;
    }
}

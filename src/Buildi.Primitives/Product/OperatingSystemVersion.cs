using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Product;

/// <summary>
/// An operating system version string, e.g. <c>11</c>, <c>14.5</c>, <c>10.15.7</c>, <c>22.04</c>.
/// </summary>
/// <remarks>
/// <para>A leading macOS release name (<c>Tahoe 26.3.1</c>) and a trailing Windows edition
/// (<c>11 Home</c>) are accepted and exposed as <see cref="Codename"/> and <see cref="Edition"/>;
/// <see cref="Value"/> stays the bare version number.</para>
/// </remarks>
public sealed class OperatingSystemVersion : IEquatable<OperatingSystemVersion>, IComparable<OperatingSystemVersion>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Operating System Version", "Operativsystemversion", "💻", []);

    private static readonly (string Name, int Major, int? Minor)[] Codenames =
    [
        ("Tahoe", 26, null), ("Sequoia", 15, null), ("Sonoma", 14, null), ("Ventura", 13, null),
        ("Monterey", 12, null), ("Big Sur", 11, null), ("Catalina", 10, 15), ("Mojave", 10, 14),
        ("High Sierra", 10, 13), ("Sierra", 10, 12), ("El Capitan", 10, 11), ("Yosemite", 10, 10),
        ("Mavericks", 10, 9),
    ];

    private static readonly string[] Editions =
    [
        "Pro for Workstations", "Home Premium", "Home", "Professional", "Pro", "Enterprise", "Education",
        "Ultimate", "Starter", "Business", "LTSC", "IoT",
    ];

    private static readonly string EditionAlternation = AlternationOf(Editions, @"\s+");

    private static readonly Regex VersionPattern = new(
        @"^\s*(?:(?<codename>" + AlternationOf(Codenames.Select(c => c.Name), @"\s*") + @")\s+)?v?(?<ver>\d+(?:\.\d+){0,3})"
        + @"(?:\s+(?<edition>(?:" + EditionAlternation + @")(?:\s+(?:" + EditionAlternation + @"))?))?\s*$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The version string, e.g. <c>14.5</c>.</summary>
    public string Value { get; }
    public int Major { get; }
    public int? Minor { get; }
    public int? Patch { get; }
    public int? Build { get; }

    /// <summary>macOS release name given with the version, e.g. <c>Tahoe</c>, or <see langword="null"/>.</summary>
    public string? Codename { get; }

    /// <summary>Windows edition given with the version, e.g. <c>Home</c>, or <see langword="null"/>.</summary>
    public string? Edition { get; }

    private OperatingSystemVersion(string value, int major, int? minor, int? patch, int? build, string? codename, string? edition)
    {
        Value = value;
        Major = major;
        Minor = minor;
        Patch = patch;
        Build = build;
        Codename = codename;
        Edition = edition;
    }

    private static string AlternationOf(IEnumerable<string> values, string spacePattern) =>
        string.Join("|", values.Select(v => Regex.Escape(v).Replace(@"\ ", spacePattern)));

    private static string WithoutWhitespace(string s) =>
        string.Concat(s.Where(c => !char.IsWhiteSpace(c)));

    private static bool TryCanonicalCodename(Group group, int major, int? minor, out string? codename)
    {
        codename = null;
        if (!group.Success) return true;
        var key = WithoutWhitespace(group.Value);
        foreach (var c in Codenames)
        {
            if (!string.Equals(WithoutWhitespace(c.Name), key, StringComparison.OrdinalIgnoreCase)) continue;
            if (c.Major != major || (c.Minor is not null && c.Minor != minor)) return false;
            codename = c.Name;
            return true;
        }
        return false;
    }

    private static bool TryCanonicalEdition(Group group, out string? edition)
    {
        edition = null;
        if (!group.Success) return true;
        var words = new List<string>();
        var rest = string.Join(' ', group.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        while (rest.Length > 0)
        {
            var match = Editions.FirstOrDefault(e =>
                rest.StartsWith(e, StringComparison.OrdinalIgnoreCase) &&
                (rest.Length == e.Length || rest[e.Length] == ' '));
            if (match is null) return false;
            words.Add(match);
            rest = rest[match.Length..].TrimStart();
        }
        edition = string.Join(' ', words);
        return true;
    }

    public static bool TryParse(string? input, out OperatingSystemVersion? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var match = VersionPattern.Match(InputSanitization.SanitizeInput(input!));
        if (!match.Success) return false;

        var parts = match.Groups["ver"].Value.Split('.');
        if (!int.TryParse(parts[0], out var major)) return false;
        int? minor = parts.Length > 1 && int.TryParse(parts[1], out var m) ? m : null;
        int? patch = parts.Length > 2 && int.TryParse(parts[2], out var p) ? p : null;
        int? build = parts.Length > 3 && int.TryParse(parts[3], out var b) ? b : null;

        if (!TryCanonicalCodename(match.Groups["codename"], major, minor, out var codename)) return false;
        if (!TryCanonicalEdition(match.Groups["edition"], out var edition)) return false;

        result = new OperatingSystemVersion(match.Groups["ver"].Value, major, minor, patch, build, codename, edition);
        return true;
    }

    public static OperatingSystemVersion Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid OS version.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>Returns the canonical version string, e.g. <c>14.5</c>.</summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r) && r is not null)
            return r.Value;
        return fallbackToTrimmedInputWhenInvalid && !string.IsNullOrWhiteSpace(input) ? input!.Trim() : null;
    }

    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        var result = Format(input);
        if (result is not null) return result;
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    public string ToNormalizedString() => Value;
    public override string ToString() => Value;

    public int CompareTo(OperatingSystemVersion? other)
    {
        if (other is null) return 1;
        var c = Major.CompareTo(other.Major);
        if (c != 0) return c;
        c = (Minor ?? 0).CompareTo(other.Minor ?? 0);
        if (c != 0) return c;
        c = (Patch ?? 0).CompareTo(other.Patch ?? 0);
        if (c != 0) return c;
        return (Build ?? 0).CompareTo(other.Build ?? 0);
    }

    public bool Equals(OperatingSystemVersion? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => obj is OperatingSystemVersion other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public static bool operator ==(OperatingSystemVersion? a, OperatingSystemVersion? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(OperatingSystemVersion? a, OperatingSystemVersion? b) => !(a == b);
    public static bool operator <(OperatingSystemVersion a, OperatingSystemVersion b) => a.CompareTo(b) < 0;
    public static bool operator >(OperatingSystemVersion a, OperatingSystemVersion b) => a.CompareTo(b) > 0;
    public static bool operator <=(OperatingSystemVersion a, OperatingSystemVersion b) => a.CompareTo(b) <= 0;
    public static bool operator >=(OperatingSystemVersion a, OperatingSystemVersion b) => a.CompareTo(b) >= 0;
}

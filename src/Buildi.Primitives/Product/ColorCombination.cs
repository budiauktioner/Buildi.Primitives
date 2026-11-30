using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Product;

/// <summary>
/// One or more colors given together (<c>färgkombination</c>), e.g. <c>Svart/Vit</c>, <c>Svart och vit</c>,
/// <c>Svart-vit</c> or a single <c>Röd</c>, keeping every color instead of only the first.
/// </summary>
/// <remarks>
/// <para>The parts are separated by <c>/</c>, <c>,</c>, <c>&amp;</c>, <c>+</c>, <c>och</c> or <c>and</c>, or by a
/// hyphen between two color names (<c>Svart-vit</c>). A hyphen that belongs to a single color, such as
/// <c>mörk-grå</c>, is kept. Every part must be a valid <see cref="Color"/>, so <c>Svart/Okänd</c> is rejected.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.w3.org/TR/css-color-4/#named-colors">W3C — CSS Color Module — named colors</see></description></item>
/// </list>
/// </remarks>
public sealed class ColorCombination : IEquatable<ColorCombination>, IComparable<ColorCombination>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new(
        "Color Combination",
        "Färgkombination",
        "🎨",
        ["https://www.w3.org/TR/css-color-4/#named-colors"]);

    private static readonly Regex Separator = new(
        @"\s*[/,&+]\s*|\s+(?:och|and)\s+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The colors in the order given, e.g. black then white for <c>Svart/Vit</c>.</summary>
    public IReadOnlyList<Color> Colors { get; }

    /// <summary>The first color, e.g. black for <c>Svart/Vit</c>.</summary>
    public Color Primary => Colors[0];

    /// <summary><see langword="true"/> when more than one color was given.</summary>
    public bool IsCombination => Colors.Count > 1;

    private ColorCombination(IReadOnlyList<Color> colors)
    {
        Colors = colors;
    }

    public static bool TryParse(string? input, out ColorCombination? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var s = InputSanitization.SanitizeInput(input!).Trim();
        var colors = new List<Color>();
        foreach (var part in Separator.Split(s))
        {
            if (part.Length == 0) return false;
            if (Color.TryParse(part, out var color))
            {
                colors.Add(color!);
                continue;
            }

            foreach (var piece in part.Split('-', StringSplitOptions.TrimEntries))
            {
                if (piece.Length == 0 || !Color.TryParse(piece, out var pieceColor)) return false;
                colors.Add(pieceColor!);
            }
        }

        if (colors.Count == 0) return false;
        result = new ColorCombination(colors);
        return true;
    }

    public static ColorCombination Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid color combination.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the color names in the current UI language joined by <c>/</c>, e.g. <c>black/white</c> or
    /// <c>svart/vit</c> under a Swedish <see cref="PrimitivesDefaults.UICulture"/>.
    /// Returns <see langword="null"/> when the input is invalid, or the trimmed input when
    /// <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>.
    /// </summary>
    public static string? Format(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var c)) return c!.ToString();
        return Fallback(input, fallbackToTrimmedInputWhenInvalid);
    }

    /// <summary>
    /// Returns the colors as uppercase hex joined by <c>/</c>, e.g. <c>#000000/#FFFFFF</c>.
    /// Returns <see langword="null"/> when the input is invalid, or the trimmed input when
    /// <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>.
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var c)) return c!.ToNormalizedString();
        return Fallback(input, fallbackToTrimmedInputWhenInvalid);
    }

    /// <summary>Returns <see langword="true"/> if the input is valid and already in normalized form.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the colors as uppercase hex joined by <c>/</c>, e.g. <c>#000000/#FFFFFF</c>.</summary>
    public string ToNormalizedString() => string.Join('/', Colors.Select(c => c.Hex));

    /// <summary>Returns the color names in the current UI language joined by <c>/</c>, e.g. <c>black/white</c>.</summary>
    public override string ToString() => string.Join('/', Colors.Select(c => c.ToString()));

    private static string? Fallback(string? input, bool fallback)
    {
        if (!fallback || string.IsNullOrWhiteSpace(input)) return null;
        return input.Trim();
    }

    public bool Equals(ColorCombination? other) => other is not null && Colors.SequenceEqual(other.Colors);
    public override bool Equals(object? obj) => obj is ColorCombination other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var color in Colors) hash.Add(color);
        return hash.ToHashCode();
    }

    /// <summary>Orders by the normalized hex form, e.g. <c>#000000/#FFFFFF</c> before <c>#FF0000</c>.</summary>
    public int CompareTo(ColorCombination? other) =>
        other is null ? 1 : string.Compare(ToNormalizedString(), other.ToNormalizedString(), StringComparison.Ordinal);

    public static bool operator ==(ColorCombination? a, ColorCombination? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(ColorCombination? a, ColorCombination? b) => !(a == b);
    public static bool operator <(ColorCombination a, ColorCombination b) => a.CompareTo(b) < 0;
    public static bool operator >(ColorCombination a, ColorCombination b) => a.CompareTo(b) > 0;
    public static bool operator <=(ColorCombination a, ColorCombination b) => a.CompareTo(b) <= 0;
    public static bool operator >=(ColorCombination a, ColorCombination b) => a.CompareTo(b) >= 0;
}

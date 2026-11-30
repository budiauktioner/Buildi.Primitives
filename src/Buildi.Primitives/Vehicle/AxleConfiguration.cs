using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// Truck and bus axle configuration (<c>axelkonfiguration</c>, <c>hjulformel</c>), e.g. <c>6x4</c>,
/// <c>8x4</c> or <c>6x2*4</c>: wheel positions × driven wheel positions, optionally followed by steered
/// wheel positions.
/// </summary>
/// <remarks>
/// <para>Each axle has two wheel positions, whether it has single or twin wheels, so <c>6x4</c> is a
/// three-axle vehicle with two driven axles. The number after <c>*</c> or <c>/</c>, as in <c>6x2*4</c> and
/// <c>6x2/4</c>, is read as the number of steered wheel positions. Manufacturers use the two separators
/// slightly differently, so the separator is kept as written.</para>
/// <para>All numbers must be even. Driven and steered positions cannot exceed the wheel positions.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://en.wikipedia.org/wiki/Axle_configuration">Wikipedia — Axle configuration</see></description></item>
/// </list>
/// </remarks>
public sealed class AxleConfiguration : IEquatable<AxleConfiguration>, IComparable<AxleConfiguration>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Axle Configuration", "Axelkonfiguration", "🚛", ["https://en.wikipedia.org/wiki/Axle_configuration"]);

    private const int MinWheelPositions = 4;
    private const int MaxWheelPositions = 20;

    private static readonly Regex InputPattern = new(
        @"^\s*(?<positions>[0-9]{1,2})\s*[xX×]\s*(?<driven>[0-9]{1,2})(?:\s*(?<sep>[*/])\s*(?<steered>[0-9]{1,2}))?\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Number of wheel positions, two per axle, e.g. <c>6</c> in <c>6x4</c>.</summary>
    public int WheelPositions { get; }

    /// <summary>Number of driven wheel positions, e.g. <c>4</c> in <c>6x4</c>.</summary>
    public int DrivenPositions { get; }

    /// <summary>Number of steered wheel positions, e.g. <c>4</c> in <c>6x2*4</c>, or <see langword="null"/> when not given.</summary>
    public int? SteeredPositions { get; }

    /// <summary>Number of axles, e.g. <c>3</c> for <c>6x4</c>.</summary>
    public int AxleCount => WheelPositions / 2;

    /// <summary>Number of driven axles, e.g. <c>2</c> for <c>6x4</c>.</summary>
    public int DrivenAxleCount => DrivenPositions / 2;

    /// <summary>Normalized form, e.g. <c>6x4</c>, <c>6x2*4</c> or <c>6x2/4</c>.</summary>
    public string Value { get; }

    private AxleConfiguration(int wheelPositions, int drivenPositions, int? steeredPositions, char? separator)
    {
        WheelPositions = wheelPositions;
        DrivenPositions = drivenPositions;
        SteeredPositions = steeredPositions;
        Value = steeredPositions is { } steered
            ? FormattableString.Invariant($"{wheelPositions}x{drivenPositions}{separator}{steered}")
            : FormattableString.Invariant($"{wheelPositions}x{drivenPositions}");
    }

    public static bool TryParse(string? input, out AxleConfiguration? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var match = InputPattern.Match(InputSanitization.SanitizeInput(input!));
        if (!match.Success) return false;

        var positions = ParseInt(match.Groups["positions"]);
        var driven = ParseInt(match.Groups["driven"]);
        if (positions is < MinWheelPositions or > MaxWheelPositions || positions % 2 != 0) return false;
        if (driven < 2 || driven > positions || driven % 2 != 0) return false;

        int? steered = null;
        char? separator = null;
        if (match.Groups["steered"].Success)
        {
            var s = ParseInt(match.Groups["steered"]);
            if (s < 2 || s > positions || s % 2 != 0) return false;
            steered = s;
            separator = match.Groups["sep"].Value[0];
        }

        result = new AxleConfiguration(positions, driven, steered, separator);
        return true;
    }

    private static int ParseInt(Group group) =>
        int.Parse(group.Value, NumberStyles.None, CultureInfo.InvariantCulture);

    public static AxleConfiguration Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid axle configuration.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the display form, e.g. <c>6x4</c> or <c>6x2*4</c>.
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
    /// Returns the normalized form with a lower-case <c>x</c> and no spaces, e.g. <c>6x4</c> or <c>6x2*4</c>.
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

    /// <summary>Returns <see langword="true"/> if the input is valid and already in its normalized form.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>Returns the normalized form, e.g. <c>6x4</c> or <c>6x2*4</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns the display form, e.g. <c>6x4</c> or <c>6x2*4</c>.</summary>
    public override string ToString() => Value;

    public static bool operator ==(AxleConfiguration? a, AxleConfiguration? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(AxleConfiguration? a, AxleConfiguration? b) => !(a == b);
    public bool Equals(AxleConfiguration? other) => other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);
    public override bool Equals(object? obj) => obj is AxleConfiguration other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    public int CompareTo(AxleConfiguration? other)
    {
        if (other is null) return 1;
        var c = WheelPositions.CompareTo(other.WheelPositions);
        if (c != 0) return c;
        c = DrivenPositions.CompareTo(other.DrivenPositions);
        if (c != 0) return c;
        return string.CompareOrdinal(Value, other.Value);
    }

    public static bool operator <(AxleConfiguration left, AxleConfiguration right) => left.CompareTo(right) < 0;
    public static bool operator >(AxleConfiguration left, AxleConfiguration right) => left.CompareTo(right) > 0;
    public static bool operator <=(AxleConfiguration left, AxleConfiguration right) => left.CompareTo(right) <= 0;
    public static bool operator >=(AxleConfiguration left, AxleConfiguration right) => left.CompareTo(right) >= 0;
}

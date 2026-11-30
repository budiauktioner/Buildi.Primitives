using System.Text.RegularExpressions;
using Buildi.Primitives;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// One or more fuels a vehicle can run on (<c>drivmedelskombination</c>), e.g. <c>Bensin/Etanol</c> for a
/// flexifuel car or <c>Bensin/Gas</c> for a bi-fuel car, made of <see cref="FuelType"/> parts.
/// </summary>
/// <remarks>
/// <para>Parts are separated by <c>/</c>, <c>+</c>, <c>,</c>, <c>och</c> or <c>and</c>, and each part must be a
/// <see cref="FuelType"/>. A single fuel is accepted too. The same fuel twice is rejected. The parts are kept as
/// written, so <c>Bensin/El</c> is petrol and electric here, while <see cref="FuelType"/> reads it as
/// <see cref="FuelType.Hybrid"/>.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.transportstyrelsen.se/">Transportstyrelsen</see> — fordonsregister</description></item>
/// </list>
/// </remarks>
public sealed class FuelCombination : IEquatable<FuelCombination>, IComparable<FuelCombination>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Fuel Combination", "Drivmedelskombination", "⛽", ["https://www.transportstyrelsen.se/"]);

    private const int MaxInputLength = 100;

    private static readonly Regex Separator = new(
        @"\s*[/+,]\s*|\s+(?:och|and)\s+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The fuels in the order they were written, e.g. <c>Petrol</c>, <c>Ethanol</c>.</summary>
    public IReadOnlyList<FuelType> Fuels { get; }

    /// <summary>The first fuel, e.g. <c>Petrol</c> in <c>Bensin/Etanol</c>.</summary>
    public FuelType Primary => Fuels[0];

    /// <summary>Whether more than one fuel is given.</summary>
    public bool IsCombination => Fuels.Count > 1;

    /// <summary>Normalized Transportstyrelsen codes, e.g. <c>BE/ET</c>.</summary>
    public string Value { get; }

    private FuelCombination(IReadOnlyList<FuelType> fuels)
    {
        Fuels = fuels;
        Value = string.Join('/', fuels.Select(f => f.Code));
    }

    public static bool TryParse(string? input, out FuelCombination? result)
    {
        result = null;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var trimmed = InputSanitization.SanitizeInput(input!).Trim();
        if (trimmed.Length == 0 || trimmed.Length > MaxInputLength) return false;

        var fuels = new List<FuelType>();
        foreach (var part in Separator.Split(trimmed))
        {
            if (!FuelType.TryParse(part, out var fuel) || fuels.Contains(fuel!)) return false;
            fuels.Add(fuel!);
        }

        result = new FuelCombination(fuels);
        return true;
    }

    public static FuelCombination Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid fuel combination.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the fuel names joined by <c>/</c>, in Swedish (e.g. <c>Bensin/Etanol</c>) when
    /// <see cref="PrimitivesDefaults.UICulture"/> is Swedish, otherwise in English (e.g. <c>Petrol/Ethanol</c>).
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
    /// Returns the Transportstyrelsen codes joined by <c>/</c>, e.g. <c>BE/ET</c>.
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

    /// <summary>Returns the Transportstyrelsen codes joined by <c>/</c>, e.g. <c>BE/ET</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns the locale-dependent fuel names joined by <c>/</c>, e.g. <c>Bensin/Etanol</c> or <c>Petrol/Ethanol</c>.</summary>
    public override string ToString() =>
        string.Join('/', Fuels.Select(f => PrimitivesDefaults.UseLocalizedDisplayNames ? f.LocalizedName : f.EnglishName));

    public static bool operator ==(FuelCombination? a, FuelCombination? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(FuelCombination? a, FuelCombination? b) => !(a == b);
    public bool Equals(FuelCombination? other) => other is not null && Fuels.SequenceEqual(other.Fuels);
    public override bool Equals(object? obj) => obj is FuelCombination other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);

    public int CompareTo(FuelCombination? other)
    {
        if (other is null) return 1;
        for (var i = 0; i < Math.Min(Fuels.Count, other.Fuels.Count); i++)
        {
            var c = Fuels[i].CompareTo(other.Fuels[i]);
            if (c != 0) return c;
        }
        return Fuels.Count.CompareTo(other.Fuels.Count);
    }

    public static bool operator <(FuelCombination left, FuelCombination right) => left.CompareTo(right) < 0;
    public static bool operator >(FuelCombination left, FuelCombination right) => left.CompareTo(right) > 0;
    public static bool operator <=(FuelCombination left, FuelCombination right) => left.CompareTo(right) <= 0;
    public static bool operator >=(FuelCombination left, FuelCombination right) => left.CompareTo(right) >= 0;
}

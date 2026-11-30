using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.Validation;

namespace Buildi.Primitives.Vehicle;

/// <summary>
/// A chassis or serial number (<c>chassinummer</c>, <c>tillverkningsnummer</c>) as registered for older
/// vehicles, trailers and machines that have no 17-character VIN, e.g. <c>AB12345</c>.
/// </summary>
/// <remarks>
/// <para>This is a lenient type: spaces and hyphens are removed and letters upper-cased, so
/// <c>AB 12345</c> and <c>ab-12345</c> both become <c>AB12345</c>. The result must be 4 to 20 ASCII letters
/// or digits with at least one digit. No check digit is verified. A value that is also a valid
/// <see cref="VehicleIdentificationNumber"/> is accepted and flagged with <see cref="IsVin"/>; use
/// <see cref="VehicleIdentificationNumber"/> directly when only VINs are acceptable.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.transportstyrelsen.se/">Transportstyrelsen</see> — vägtrafikregistret (chassinummer)</description></item>
/// <item><description><see href="https://en.wikipedia.org/wiki/Vehicle_identification_number">Wikipedia — Vehicle identification number</see></description></item>
/// </list>
/// </remarks>
public sealed class ChassisNumber : IEquatable<ChassisNumber>, IComparable<ChassisNumber>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Chassis Number", "Chassinummer", "🔩", ["https://www.transportstyrelsen.se/", "https://en.wikipedia.org/wiki/Vehicle_identification_number"]);

    /// <summary>Minimum length after removing spaces and hyphens.</summary>
    public const int MinLength = 4;

    /// <summary>Maximum length after removing spaces and hyphens.</summary>
    public const int MaxLength = 20;

    private const int MaxInputLength = 60;

    private static readonly Regex Separators = new(@"[\s\-]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex AllowedCharacters = new(@"^[A-Z0-9]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Normalized chassis number, upper case without spaces or hyphens, e.g. <c>AB12345</c>.</summary>
    public string Value { get; }

    /// <summary>Whether the value is also a valid 17-character <see cref="VehicleIdentificationNumber"/>.</summary>
    public bool IsVin { get; }

    private ChassisNumber(string value)
    {
        Value = value;
        IsVin = VehicleIdentificationNumber.IsValid(value);
    }

    public static bool TryParse(string? input, out ChassisNumber? result)
    {
        result = null;
        if (Check(input, out var compact) != null) return false;
        result = new ChassisNumber(compact);
        return true;
    }

    private static ValidationErrorReason? Check(string? input, out string compact)
    {
        compact = "";
        if (string.IsNullOrWhiteSpace(input)) return ValidationErrorReason.InputIsEmpty;
        if (input!.Length > MaxInputLength) return ValidationErrorReason.InputTooLong;
        compact = Separators.Replace(InputSanitization.SanitizeInput(input), "").ToUpperInvariant();
        if (compact.Length == 0) return ValidationErrorReason.InputIsEmpty;
        if (!AllowedCharacters.IsMatch(compact)) return ValidationErrorReason.InvalidCharacters;
        if (compact.Length < MinLength) return ValidationErrorReason.InputTooShort;
        if (compact.Length > MaxLength) return ValidationErrorReason.InputTooLong;
        if (!compact.Any(char.IsAsciiDigit)) return ValidationErrorReason.InvalidFormat;
        return null;
    }

    public static ChassisNumber Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid chassis number.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the chassis number in upper case without spaces or hyphens, e.g. <c>AB12345</c>.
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
    /// Returns the chassis number in upper case without spaces or hyphens, e.g. <c>AB12345</c>.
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

    /// <summary>
    /// Returns a <see cref="ValidationResult"/> describing why the input is invalid,
    /// or a valid result when the input is a valid chassis number.
    /// </summary>
    public static ValidationResult Validate(string? input) => Check(input, out _) switch
    {
        null => ValidationResult.Valid(input),
        ValidationErrorReason.InputIsEmpty => ValidationResult.Invalid(input, ValidationErrorReason.InputIsEmpty,
            "Input is empty or whitespace.", "Värdet är tomt."),
        ValidationErrorReason.InvalidCharacters => ValidationResult.Invalid(input, ValidationErrorReason.InvalidCharacters,
            "Chassis number may only contain the letters A–Z and digits.", "Chassinumret får bara innehålla bokstäverna A–Z och siffror."),
        ValidationErrorReason.InputTooShort => ValidationResult.Invalid(input, ValidationErrorReason.InputTooShort,
            $"Chassis number must have at least {MinLength} characters.", $"Chassinumret måste ha minst {MinLength} tecken."),
        ValidationErrorReason.InputTooLong => ValidationResult.Invalid(input, ValidationErrorReason.InputTooLong,
            $"Chassis number can have at most {MaxLength} characters.", $"Chassinumret får ha högst {MaxLength} tecken."),
        _ => ValidationResult.Invalid(input, ValidationErrorReason.InvalidFormat,
            "Chassis number must contain at least one digit.", "Chassinumret måste innehålla minst en siffra."),
    };

    /// <summary>Returns the normalized chassis number, e.g. <c>AB12345</c>.</summary>
    public string ToNormalizedString() => Value;

    /// <summary>Returns the normalized chassis number, e.g. <c>AB12345</c>.</summary>
    public override string ToString() => Value;

    public static bool operator ==(ChassisNumber? a, ChassisNumber? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(ChassisNumber? a, ChassisNumber? b) => !(a == b);
    public bool Equals(ChassisNumber? other) => other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);
    public override bool Equals(object? obj) => obj is ChassisNumber other && Equals(other);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public int CompareTo(ChassisNumber? other) => other is null ? 1 : string.CompareOrdinal(Value, other.Value);
    public static bool operator <(ChassisNumber left, ChassisNumber right) => left.CompareTo(right) < 0;
    public static bool operator >(ChassisNumber left, ChassisNumber right) => left.CompareTo(right) > 0;
    public static bool operator <=(ChassisNumber left, ChassisNumber right) => left.CompareTo(right) <= 0;
    public static bool operator >=(ChassisNumber left, ChassisNumber right) => left.CompareTo(right) >= 0;
}

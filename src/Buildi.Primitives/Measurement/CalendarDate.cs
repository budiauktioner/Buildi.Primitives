using System.Globalization;
using System.Text.RegularExpressions;
using Buildi.Primitives;
using Buildi.Primitives.Validation;

namespace Buildi.Primitives.Measurement;

/// <summary>
/// A calendar date without time (<c>datum</c>), e.g. <c>2024-05-12</c>, as registries send it for
/// first registration, inspection and deregistration dates.
/// </summary>
/// <remarks>
/// <para>Accepts ISO 8601 (<c>2024-05-12</c>), slashes (<c>2024/05/12</c>) and the compact register form
/// <c>20240512</c>, which is limited to the years 1900–2099 so other digit runs are not read as dates. With a separator, month and day may have one digit (<c>2024-5-1</c>). The date must
/// exist, so <c>2023-02-29</c> is rejected. Day-first forms such as <c>12/05/2024</c> are not accepted
/// because they are read differently in different countries.</para>
/// <para>Sources:</para>
/// <list type="bullet">
/// <item><description><see href="https://www.iso.org/iso-8601-date-and-time-format.html">ISO 8601</see> — date and time format</description></item>
/// </list>
/// </remarks>
public sealed class CalendarDate : IEquatable<CalendarDate>, IComparable<CalendarDate>
{
    public static PrimitiveTypeInfo TypeInfo { get; } = new("Calendar Date", "Datum", "📆", ["https://www.iso.org/iso-8601-date-and-time-format.html"]);

    /// <summary>Minimum supported year.</summary>
    public const int MinYear = 1000;

    /// <summary>Maximum supported year.</summary>
    public const int MaxYear = 9999;

    private static readonly Regex SeparatedPattern = new(
        @"^\s*(?<year>[0-9]{4})(?<sep>[-/])(?<month>[0-9]{1,2})\k<sep>(?<day>[0-9]{1,2})\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CompactPattern = new(
        @"^\s*(?<year>(?:19|20)[0-9]{2})(?<month>[0-9]{2})(?<day>[0-9]{2})\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>The date, e.g. <c>2024-05-12</c>.</summary>
    public DateOnly Date { get; }

    /// <summary>Calendar year, e.g. <c>2024</c>.</summary>
    public int Year => Date.Year;

    /// <summary>Calendar month (1–12).</summary>
    public int Month => Date.Month;

    /// <summary>Day of month (1–31).</summary>
    public int Day => Date.Day;

    private CalendarDate(DateOnly date)
    {
        Date = date;
    }

    /// <summary>Creates a <see cref="CalendarDate"/> from a <see cref="DateOnly"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the year is before <see cref="MinYear"/>.</exception>
    public static CalendarDate FromDate(DateOnly date)
    {
        if (date.Year < MinYear)
            throw new ArgumentOutOfRangeException(nameof(date), $"Year must be between {MinYear} and {MaxYear}.");
        return new CalendarDate(date);
    }

    public static bool TryParse(string? input, out CalendarDate? result)
    {
        result = null;
        if (!TryMatch(input, out var match) || match is null) return false;
        if (!TryBuildDate(match, out var date)) return false;
        result = new CalendarDate(date);
        return true;
    }

    private static bool TryMatch(string? input, out Match? match)
    {
        match = null;
        if (string.IsNullOrWhiteSpace(input)) return false;
        var sanitized = InputSanitization.SanitizeInput(input!);
        var m = SeparatedPattern.Match(sanitized);
        if (!m.Success) m = CompactPattern.Match(sanitized);
        if (!m.Success) return false;
        match = m;
        return true;
    }

    private static bool TryBuildDate(Match match, out DateOnly date)
    {
        date = default;
        var year = int.Parse(match.Groups["year"].Value, NumberStyles.None, CultureInfo.InvariantCulture);
        var month = int.Parse(match.Groups["month"].Value, NumberStyles.None, CultureInfo.InvariantCulture);
        var day = int.Parse(match.Groups["day"].Value, NumberStyles.None, CultureInfo.InvariantCulture);
        if (year < MinYear || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month)) return false;
        date = new DateOnly(year, month, day);
        return true;
    }

    public static CalendarDate Parse(string input)
    {
        if (!TryParse(input, out var result))
            throw new ArgumentException("Invalid calendar date.", nameof(input));
        return result!;
    }

    public static bool IsValid(string? input) => TryParse(input, out _);

    /// <summary>
    /// Returns the ISO 8601 date, which is also the Swedish display form, e.g. <c>2024-05-12</c>.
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
    /// Returns the ISO 8601 date, e.g. <c>2024-05-12</c>.
    /// Returns <see langword="null"/> when the input is invalid.
    /// When <paramref name="fallbackToTrimmedInputWhenInvalid"/> is <see langword="true"/>,
    /// returns the trimmed original input instead of <see langword="null"/> for non-empty invalid input
    /// (empty strings become <see langword="null"/>).
    /// </summary>
    public static string? Normalize(string? input, bool fallbackToTrimmedInputWhenInvalid = false)
    {
        if (TryParse(input, out var r)) return r!.ToNormalizedString();
        if (!fallbackToTrimmedInputWhenInvalid || string.IsNullOrWhiteSpace(input)) return null;
        var trimmed = input!.Trim();
        return trimmed.Length > 0 ? trimmed : null;
    }

    /// <summary>Returns <see langword="true"/> if the input is valid and already in its normalized form.</summary>
    public static bool IsNormalized(string? input) => input is not null && Normalize(input) == input;

    /// <summary>
    /// Returns a <see cref="ValidationResult"/> describing why the input is invalid,
    /// or a valid result when the input is a valid calendar date.
    /// </summary>
    public static ValidationResult Validate(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return ValidationResult.Invalid(input, ValidationErrorReason.InputIsEmpty,
                "Input is empty or whitespace.", "Värdet är tomt.");

        if (!TryMatch(input, out var match) || match is null)
            return ValidationResult.Invalid(input, ValidationErrorReason.InvalidFormat,
                "Date must be written as YYYY-MM-DD, YYYY/MM/DD or YYYYMMDD.",
                "Datumet ska skrivas som ÅÅÅÅ-MM-DD, ÅÅÅÅ/MM/DD eller ÅÅÅÅMMDD.");

        if (!TryBuildDate(match, out _))
            return ValidationResult.Invalid(input, ValidationErrorReason.InvalidDate,
                "The date does not exist.", "Datumet finns inte.");

        return ValidationResult.Valid(input);
    }

    /// <summary>Returns the ISO 8601 date, e.g. <c>2024-05-12</c>.</summary>
    public string ToNormalizedString() => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Returns the ISO 8601 date, e.g. <c>2024-05-12</c>.</summary>
    public override string ToString() => ToNormalizedString();

    /// <summary>Returns the year and month of the date, e.g. <c>2024-05</c>.</summary>
    public YearMonth ToYearMonth() => YearMonth.FromDate(Date);

    public static bool operator ==(CalendarDate? a, CalendarDate? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(CalendarDate? a, CalendarDate? b) => !(a == b);
    public bool Equals(CalendarDate? other) => other is not null && Date == other.Date;
    public override bool Equals(object? obj) => obj is CalendarDate other && Equals(other);
    public override int GetHashCode() => Date.GetHashCode();
    public int CompareTo(CalendarDate? other) => other is null ? 1 : Date.CompareTo(other.Date);
    public static bool operator <(CalendarDate left, CalendarDate right) => left.CompareTo(right) < 0;
    public static bool operator >(CalendarDate left, CalendarDate right) => left.CompareTo(right) > 0;
    public static bool operator <=(CalendarDate left, CalendarDate right) => left.CompareTo(right) <= 0;
    public static bool operator >=(CalendarDate left, CalendarDate right) => left.CompareTo(right) >= 0;
}

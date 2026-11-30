using Buildi.Primitives.Measurement;
using Buildi.Primitives.Validation;

namespace Buildi.Primitives.Tests.Measurement;

public class CalendarDateTests
{
    [Theory]
    [InlineData("2024-05-12")]
    [InlineData("2024/05/12")]
    [InlineData("20240512")]
    [InlineData("2024-5-1")]
    [InlineData(" 2024-02-29 ")]
    [InlineData("1000-01-01")]
    [InlineData("9999-12-31")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(CalendarDate.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("2023-02-29")]
    [InlineData("2024-13-01")]
    [InlineData("2024-00-10")]
    [InlineData("2024-04-31")]
    [InlineData("20240532")]
    [InlineData("2024-05/12")]
    [InlineData("12/05/2024")]
    [InlineData("2024-05")]
    [InlineData("202405120")]
    [InlineData("21000101")]
    [InlineData("18991231")]
    [InlineData("0999-01-01")]
    [InlineData("２０２４-05-12")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(CalendarDate.IsValid(input));

    [Theory]
    [InlineData("20240512", 2024, 5, 12)]
    [InlineData("2024/5/1", 2024, 5, 1)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, int year, int month, int day)
    {
        Assert.True(CalendarDate.TryParse(input, out var result));
        Assert.Equal(new DateOnly(year, month, day), result!.Date);
        Assert.Equal(year, result.Year);
        Assert.Equal(month, result.Month);
        Assert.Equal(day, result.Day);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2023-02-29")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(CalendarDate.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("2024-13-01")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => CalendarDate.Parse(input));

    [Theory]
    [InlineData("20240512", "2024-05-12")]
    [InlineData("2024/5/1", "2024-05-01")]
    [InlineData("2023-02-29", null)]
    [InlineData(null, null)]
    public void Format_And_Normalize_ReturnExpected(string? input, string? expected)
    {
        Assert.Equal(expected, CalendarDate.Format(input));
        Assert.Equal(expected, CalendarDate.Normalize(input));
    }

    [Fact]
    public void Format_And_Normalize_FallBackToTrimmedInput_WhenRequested()
    {
        Assert.Equal("2023-02-29", CalendarDate.Format(" 2023-02-29 ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Equal("2023-02-29", CalendarDate.Normalize(" 2023-02-29 ", fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("2024-05-12", true)]
    [InlineData("20240512", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, CalendarDate.IsNormalized(input));

    [Fact]
    public void ToString_ReturnsFormattedValue() =>
        Assert.Equal("2024-05-12", CalendarDate.Parse("20240512").ToString());

    [Fact]
    public void ToYearMonth_DropsDay() =>
        Assert.Equal("2024-05", CalendarDate.Parse("2024-05-12").ToYearMonth().ToString());

    [Fact]
    public void FromDate_CreatesValue()
    {
        Assert.Equal("2024-05-12", CalendarDate.FromDate(new DateOnly(2024, 5, 12)).ToString());
        Assert.Throws<ArgumentOutOfRangeException>(() => CalendarDate.FromDate(new DateOnly(999, 1, 1)));
    }

    [Fact]
    public void Equality_And_Ordering()
    {
        Assert.Equal(CalendarDate.Parse("20240512"), CalendarDate.Parse("2024-05-12"));
        Assert.True(CalendarDate.Parse("2024-05-11") < CalendarDate.Parse("2024-05-12"));
    }

    [Fact]
    public void ToMaskedString_MasksDigits() =>
        Assert.Equal("****-**-**", CalendarDate.Parse("2024-05-12").ToMaskedString());

    [Theory]
    [InlineData(null, false, ValidationErrorReason.InputIsEmpty)]
    [InlineData("", false, ValidationErrorReason.InputIsEmpty)]
    [InlineData("12/05/2024", false, ValidationErrorReason.InvalidFormat)]
    [InlineData("2024-05", false, ValidationErrorReason.InvalidFormat)]
    [InlineData("2023-02-29", false, ValidationErrorReason.InvalidDate)]
    [InlineData("20241301", false, ValidationErrorReason.InvalidDate)]
    [InlineData("2024-05-12", true, null)]
    public void Validate_ReturnsExpectedResult(string? input, bool expectedIsValid, ValidationErrorReason? expectedReason)
    {
        var result = CalendarDate.Validate(input);
        Assert.Equal(expectedIsValid, result.IsValid);
        if (expectedReason is { } reason) Assert.Equal(reason, Assert.Single(result.Issues).Reason);
        else Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_Issues_ContainBothLanguageDescriptions()
    {
        var issue = Assert.Single(CalendarDate.Validate("2023-02-29").Issues);
        Assert.False(string.IsNullOrWhiteSpace(issue.EnglishDescription));
        Assert.False(string.IsNullOrWhiteSpace(issue.LocalizedDescription));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2024-05-12")]
    [InlineData("20240512")]
    [InlineData("2023-02-29")]
    [InlineData("abc")]
    public void Validate_IsValid_MatchesIsValid(string? input) =>
        Assert.Equal(CalendarDate.IsValid(input), CalendarDate.Validate(input).IsValid);
}

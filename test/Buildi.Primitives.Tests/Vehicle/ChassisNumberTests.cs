using Buildi.Primitives.Validation;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

public class ChassisNumberTests
{
    [Theory]
    [InlineData("AB12345")]
    [InlineData("AB 12345")]
    [InlineData("ab-12345")]
    [InlineData("1234")]
    [InlineData("12345678901234567890")]
    [InlineData("1M8GDM9AXKP042788")]
    [InlineData("  X 1 2 3  ")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(ChassisNumber.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("--")]
    [InlineData("A12")]
    [InlineData("ABCDEF")]
    [InlineData("123456789012345678901")]
    [InlineData("AB/12345")]
    [InlineData("ÅB12345")]
    [InlineData("AB１２３４５")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(ChassisNumber.IsValid(input));

    [Theory]
    [InlineData("AB 12345", "AB12345", false)]
    [InlineData("1M8GDM9AXKP042788", "1M8GDM9AXKP042788", true)]
    [InlineData("1M8GDM9AXKPO42788", "1M8GDM9AXKPO42788", false)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, string value, bool isVin)
    {
        Assert.True(ChassisNumber.TryParse(input, out var result));
        Assert.Equal(value, result!.Value);
        Assert.Equal(isVin, result.IsVin);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ABCDEF")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(ChassisNumber.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A12")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => ChassisNumber.Parse(input));

    [Theory]
    [InlineData("ab-12345", "AB12345")]
    [InlineData("AB 12 345", "AB12345")]
    [InlineData("ABCDEF", null)]
    [InlineData(null, null)]
    public void Format_And_Normalize_ReturnExpected(string? input, string? expected)
    {
        Assert.Equal(expected, ChassisNumber.Format(input));
        Assert.Equal(expected, ChassisNumber.Normalize(input));
    }

    [Fact]
    public void Format_And_Normalize_FallBackToTrimmedInput_WhenRequested()
    {
        Assert.Equal("ABCDEF", ChassisNumber.Format(" ABCDEF ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Equal("ABCDEF", ChassisNumber.Normalize(" ABCDEF ", fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("AB12345", true)]
    [InlineData("AB 12345", false)]
    [InlineData("ab12345", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, ChassisNumber.IsNormalized(input));

    [Fact]
    public void ToString_ReturnsFormattedValue() =>
        Assert.Equal("AB12345", ChassisNumber.Parse("ab 12345").ToString());

    [Fact]
    public void Equality_And_Ordering()
    {
        Assert.Equal(ChassisNumber.Parse("AB-12345"), ChassisNumber.Parse("ab 12345"));
        Assert.True(ChassisNumber.Parse("AB12345") < ChassisNumber.Parse("AC12345"));
    }

    [Theory]
    [InlineData("AB12345", "AB*****")]
    [InlineData("1234", "12**")]
    public void ToMaskedString_KeepsFirstTwoCharacters(string input, string expected) =>
        Assert.Equal(expected, ChassisNumber.Parse(input).ToMaskedString());

    [Theory]
    [InlineData(null, false, ValidationErrorReason.InputIsEmpty)]
    [InlineData("", false, ValidationErrorReason.InputIsEmpty)]
    [InlineData(" - ", false, ValidationErrorReason.InputIsEmpty)]
    [InlineData("AB/123", false, ValidationErrorReason.InvalidCharacters)]
    [InlineData("A12", false, ValidationErrorReason.InputTooShort)]
    [InlineData("123456789012345678901", false, ValidationErrorReason.InputTooLong)]
    [InlineData("ABCDEF", false, ValidationErrorReason.InvalidFormat)]
    [InlineData("AB12345", true, null)]
    public void Validate_ReturnsExpectedResult(string? input, bool expectedIsValid, ValidationErrorReason? expectedReason)
    {
        var result = ChassisNumber.Validate(input);
        Assert.Equal(expectedIsValid, result.IsValid);
        if (expectedReason is { } reason) Assert.Equal(reason, Assert.Single(result.Issues).Reason);
        else Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_Issues_ContainBothLanguageDescriptions()
    {
        var issue = Assert.Single(ChassisNumber.Validate("ABCDEF").Issues);
        Assert.False(string.IsNullOrWhiteSpace(issue.EnglishDescription));
        Assert.False(string.IsNullOrWhiteSpace(issue.LocalizedDescription));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("AB12345")]
    [InlineData("ABCDEF")]
    [InlineData("A12")]
    [InlineData("AB/123")]
    public void Validate_IsValid_MatchesIsValid(string? input) =>
        Assert.Equal(ChassisNumber.IsValid(input), ChassisNumber.Validate(input).IsValid);
}

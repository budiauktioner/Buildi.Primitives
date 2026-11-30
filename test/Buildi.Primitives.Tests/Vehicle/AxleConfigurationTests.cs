using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

public class AxleConfigurationTests
{
    [Theory]
    [InlineData("4x2")]
    [InlineData("4x4")]
    [InlineData("6x4")]
    [InlineData("6x2")]
    [InlineData("8x4")]
    [InlineData("6x2*4")]
    [InlineData("6x2/4")]
    [InlineData("6 X 4")]
    [InlineData("8×4")]
    [InlineData(" 10x4*6 ")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(AxleConfiguration.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("6")]
    [InlineData("2x2")]
    [InlineData("5x4")]
    [InlineData("6x3")]
    [InlineData("6x8")]
    [InlineData("6x0")]
    [InlineData("22x4")]
    [InlineData("6x2*8")]
    [InlineData("6x2*3")]
    [InlineData("6x2-4")]
    [InlineData("6x4x2")]
    [InlineData("６x４")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(AxleConfiguration.IsValid(input));

    [Theory]
    [InlineData("6x4", 6, 4, null, 3, 2)]
    [InlineData("8x4", 8, 4, null, 4, 2)]
    [InlineData("6x2*4", 6, 2, 4, 3, 1)]
    [InlineData("4x4", 4, 4, null, 2, 2)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, int positions, int driven, int? steered, int axles, int drivenAxles)
    {
        Assert.True(AxleConfiguration.TryParse(input, out var result));
        Assert.Equal(positions, result!.WheelPositions);
        Assert.Equal(driven, result.DrivenPositions);
        Assert.Equal(steered, result.SteeredPositions);
        Assert.Equal(axles, result.AxleCount);
        Assert.Equal(drivenAxles, result.DrivenAxleCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("5x4")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(AxleConfiguration.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("6x3")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => AxleConfiguration.Parse(input));

    [Theory]
    [InlineData("6 X 4", "6x4")]
    [InlineData("6x2 * 4", "6x2*4")]
    [InlineData("6x2/4", "6x2/4")]
    [InlineData("8×4", "8x4")]
    [InlineData("6x3", null)]
    [InlineData(null, null)]
    public void Format_And_Normalize_ReturnExpected(string? input, string? expected)
    {
        Assert.Equal(expected, AxleConfiguration.Normalize(input));
        Assert.Equal(expected, AxleConfiguration.Format(input));
    }

    [Fact]
    public void Format_FallsBackToTrimmedInput_WhenRequested() =>
        Assert.Equal("6x3", AxleConfiguration.Format(" 6x3 ", fallbackToTrimmedInputWhenInvalid: true));

    [Theory]
    [InlineData("6x4", true)]
    [InlineData("6X4", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, AxleConfiguration.IsNormalized(input));

    [Theory]
    [InlineData("6 x 4", "6x4")]
    [InlineData("6x2*4", "6x2*4")]
    public void ToString_ReturnsFormattedValue(string input, string expected) =>
        Assert.Equal(expected, AxleConfiguration.Parse(input).ToString());

    [Fact]
    public void Equality_And_Ordering()
    {
        Assert.Equal(AxleConfiguration.Parse("6x4"), AxleConfiguration.Parse("6 X 4"));
        Assert.NotEqual(AxleConfiguration.Parse("6x2*4"), AxleConfiguration.Parse("6x2/4"));
        Assert.True(AxleConfiguration.Parse("4x2") < AxleConfiguration.Parse("6x2"));
        Assert.True(AxleConfiguration.Parse("6x2") < AxleConfiguration.Parse("6x4"));
    }

    [Theory]
    [InlineData("6x4", "*x*")]
    [InlineData("6x2*4", "*x***")]
    [InlineData("10x4", "**x*")]
    public void ToMaskedString_MasksDigits(string input, string expected) =>
        Assert.Equal(expected, AxleConfiguration.Parse(input).ToMaskedString());
}

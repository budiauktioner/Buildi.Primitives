using System.Globalization;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

[Collection("CultureSensitive")]
public class FuelCombinationTests : IDisposable
{
    public FuelCombinationTests() => PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => PrimitivesDefaults.Reset();

    [Theory]
    [InlineData("Bensin")]
    [InlineData("Bensin/Etanol")]
    [InlineData("BE/ET")]
    [InlineData("Bensin + El")]
    [InlineData("Bensin och gas")]
    [InlineData("Diesel, HVO")]
    [InlineData("petrol and ethanol")]
    [InlineData("Plug-in hybrid/Bensin")]
    [InlineData("  Bensin / Etanol  ")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(FuelCombination.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Bensin/")]
    [InlineData("/Etanol")]
    [InlineData("Bensin/Bensin")]
    [InlineData("BE/Bensin")]
    [InlineData("Bensin/Kol")]
    [InlineData("Ved")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(FuelCombination.IsValid(input));

    [Theory]
    [InlineData("Bensin/Etanol", 2, "Petrol", true)]
    [InlineData("Diesel", 1, "Diesel", false)]
    [InlineData("Bensin/El", 2, "Petrol", true)]
    [InlineData("Diesel, HVO och El", 3, "Diesel", true)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, int count, string primary, bool isCombination)
    {
        Assert.True(FuelCombination.TryParse(input, out var result));
        Assert.Equal(count, result!.Fuels.Count);
        Assert.Equal(primary, result.Primary.Value);
        Assert.Equal(isCombination, result.IsCombination);
    }

    [Fact]
    public void TryParse_KeepsPartsAsWritten() =>
        Assert.Equal([FuelType.Petrol, FuelType.Electric], FuelCombination.Parse("Bensin/El").Fuels);

    [Theory]
    [InlineData(null)]
    [InlineData("Bensin/Kol")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(FuelCombination.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Bensin/Bensin")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => FuelCombination.Parse(input));

    [Theory]
    [InlineData("Bensin/Etanol", "BE/ET")]
    [InlineData("Bensin och gas", "BE/CNG")]
    [InlineData("Diesel", "DI")]
    [InlineData("Bensin/Kol", null)]
    [InlineData(null, null)]
    public void Normalize_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, FuelCombination.Normalize(input));

    [Theory]
    [InlineData("BE/ET", "Petrol/Ethanol")]
    [InlineData("Bensin + El", "Petrol/Electric")]
    [InlineData("Bensin/Kol", null)]
    public void Format_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, FuelCombination.Format(input));

    [Fact]
    public void Format_ReturnsSwedishNames_WhenSwedishCulture()
    {
        PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("sv-SE");
        Assert.Equal("Bensin/Etanol", FuelCombination.Format("BE/ET"));
    }

    [Fact]
    public void Format_And_Normalize_FallBackToTrimmedInput_WhenRequested()
    {
        Assert.Equal("Bensin/Kol", FuelCombination.Format(" Bensin/Kol ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Equal("Bensin/Kol", FuelCombination.Normalize(" Bensin/Kol ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Null(FuelCombination.Normalize(" ", fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("BE/ET", true)]
    [InlineData("Bensin/Etanol", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, FuelCombination.IsNormalized(input));

    [Theory]
    [InlineData("Bensin/Etanol", "Petrol/Ethanol")]
    [InlineData("Diesel", "Diesel")]
    public void ToString_ReturnsFormattedValue(string input, string expected) =>
        Assert.Equal(expected, FuelCombination.Parse(input).ToString());

    [Fact]
    public void Equality_And_Ordering()
    {
        Assert.Equal(FuelCombination.Parse("Bensin/Etanol"), FuelCombination.Parse("BE/ET"));
        Assert.NotEqual(FuelCombination.Parse("Bensin/Etanol"), FuelCombination.Parse("Etanol/Bensin"));
        Assert.True(FuelCombination.Parse("Bensin") < FuelCombination.Parse("Bensin/Etanol"));
    }

    [Fact]
    public void ToMaskedString_MasksEveryCode() =>
        Assert.Equal("**/***", FuelCombination.Parse("Bensin/Gas").ToMaskedString());
}

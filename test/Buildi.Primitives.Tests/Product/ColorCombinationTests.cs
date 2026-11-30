using System.Globalization;
using Buildi.Primitives.Product;

namespace Buildi.Primitives.Tests.Product;

[Collection("CultureSensitive")]
public class ColorCombinationTests : IDisposable
{
    public ColorCombinationTests() => PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => PrimitivesDefaults.Reset();

    [Theory]
    [InlineData("Svart")]
    [InlineData("Svart/Vit")]
    [InlineData("Svart / Vit")]
    [InlineData("Svart och vit")]
    [InlineData("blue and white")]
    [InlineData("Röd, Svart & Vit")]
    [InlineData("Svart-vit")]
    [InlineData("Mörkgrå metallic/Svart")]
    [InlineData("#000000/#FFFFFF")]
    [InlineData("  Röd + Blå  ")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(ColorCombination.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Svart/")]
    [InlineData("/Vit")]
    [InlineData("Svart/Okänd")]
    [InlineData("Flerfärgad")]
    [InlineData("Svart-okänd")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(ColorCombination.IsValid(input));

    [Theory]
    [InlineData("Svart/Vit", 2, "#000000", true)]
    [InlineData("Röd, Svart & Vit", 3, "#FF0000", true)]
    [InlineData("Svart-vit", 2, "#000000", true)]
    [InlineData("Mörkgrå", 1, "#4D4D4D", false)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, int count, string primaryHex, bool isCombination)
    {
        Assert.True(ColorCombination.TryParse(input, out var result));
        Assert.Equal(count, result!.Colors.Count);
        Assert.Equal(primaryHex, result.Primary.Hex);
        Assert.Equal(isCombination, result.IsCombination);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Svart/Okänd")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(ColorCombination.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Svart/")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => ColorCombination.Parse(input));

    [Theory]
    [InlineData("Svart/Vit", "black/white")]
    [InlineData("Svart och vit", "black/white")]
    [InlineData("Mörkgrå metallic & Svart", "dark grey metallic/black")]
    [InlineData("#102030/Vit", "#102030/white")]
    [InlineData(null, null)]
    [InlineData("Svart/Okänd", null)]
    public void Format_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, ColorCombination.Format(input));

    [Fact]
    public void Format_ReturnsSwedishNames_WhenSwedishCulture()
    {
        PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("sv-SE");
        Assert.Equal("svart/vit", ColorCombination.Format("black and white"));
    }

    [Theory]
    [InlineData("Svart/Vit", "#000000/#FFFFFF")]
    [InlineData("Röd, Svart & Vit", "#FF0000/#000000/#FFFFFF")]
    [InlineData("Svart", "#000000")]
    [InlineData("Svart/Okänd", null)]
    public void Normalize_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, ColorCombination.Normalize(input));

    [Fact]
    public void Format_And_Normalize_FallBackToTrimmedInput_WhenRequested()
    {
        Assert.Equal("Svart/Okänd", ColorCombination.Format(" Svart/Okänd ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Equal("Svart/Okänd", ColorCombination.Normalize(" Svart/Okänd ", fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("#000000/#FFFFFF", true)]
    [InlineData("Svart/Vit", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, ColorCombination.IsNormalized(input));

    [Theory]
    [InlineData("Svart/Vit", "black/white")]
    [InlineData("Svart", "black")]
    public void ToString_ReturnsFormattedValue(string input, string expected) =>
        Assert.Equal(expected, ColorCombination.Parse(input).ToString());

    [Fact]
    public void Equality_ComparesColorsInOrder()
    {
        Assert.Equal(ColorCombination.Parse("Svart/Vit"), ColorCombination.Parse("black and white"));
        Assert.NotEqual(ColorCombination.Parse("Svart/Vit"), ColorCombination.Parse("Vit/Svart"));
        Assert.True(ColorCombination.Parse("Svart/Vit") == ColorCombination.Parse("#000000/#FFFFFF"));
    }

    [Fact]
    public void ToMaskedString_MasksEveryColor() =>
        Assert.Equal("#******/#******", ColorCombination.Parse("Svart/Vit").ToMaskedString());
}

using System.Globalization;
using Buildi.Primitives.TextScanning;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

[Collection("CultureSensitive")]
public class SwedishEnvironmentalClassTests
{
    [Fact]
    public void All_HasExpectedCount() =>
        Assert.Equal(14, SwedishEnvironmentalClass.All.Count);

    [Theory]
    [InlineData("2000")]
    [InlineData("2005")]
    [InlineData("2005PM")]
    [InlineData("2005 PM")]
    [InlineData("2008")]
    [InlineData("MK1")]
    [InlineData("MK 2")]
    [InlineData("mk3")]
    [InlineData("1E")]
    [InlineData("1H")]
    [InlineData("EEV")]
    [InlineData("El")]
    [InlineData("EL")]
    [InlineData("Hybrid")]
    [InlineData("HYBRID")]
    [InlineData("Elhybrid")]
    [InlineData("Laddhybrid")]
    [InlineData("Miljöklass 2005")]
    [InlineData("Miljöklass 1")]
    [InlineData("Miljoklass 2000")]
    [InlineData("  2005  ")]
    [InlineData("PHEV")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(SwedishEnvironmentalClass.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("2006")]
    [InlineData("MK4")]
    [InlineData("Euro 6")]
    [InlineData("Miljöbil 2013")]
    [InlineData("Diesel")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(SwedishEnvironmentalClass.IsValid(input));

    [Theory]
    [InlineData("2005", "2005", "Environmental class 2005", "Miljöklass 2005", false)]
    [InlineData("2005 pm", "2005PM", "Environmental class 2005 PM", "Miljöklass 2005PM", false)]
    [InlineData("Miljöklass 1", "MK1", "Environmental class 1", "Miljöklass 1", false)]
    [InlineData("EL", "El", "Electric", "El", true)]
    [InlineData("laddhybrid", "Laddhybrid", "Plug-in hybrid", "Laddhybrid", true)]
    [InlineData("1H", "1H", "Hybrid (until 2001)", "Miljöklass hybrid (t.o.m. 2001)", true)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(
        string input, string expectedValue, string expectedEnglish, string expectedSwedish, bool expectedElectrified)
    {
        Assert.True(SwedishEnvironmentalClass.TryParse(input, out var result));
        Assert.NotNull(result);
        Assert.Equal(expectedValue, result.Value);
        Assert.Equal(expectedEnglish, result.EnglishName);
        Assert.Equal(expectedSwedish, result.LocalizedName);
        Assert.Equal(expectedElectrified, result.IsElectrified);
        Assert.False(string.IsNullOrWhiteSpace(result.EnglishDescription));
        Assert.False(string.IsNullOrWhiteSpace(result.LocalizedDescription));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MK4")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(SwedishEnvironmentalClass.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("MK4")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => SwedishEnvironmentalClass.Parse(input));

    [Fact]
    public void Parse_ReturnsSameInstance() =>
        Assert.Same(SwedishEnvironmentalClass.Class2005Pm, SwedishEnvironmentalClass.Parse("2005PM"));

    [Theory]
    [InlineData("2005", "Miljöklass 2005")]
    [InlineData("mk2", "Miljöklass 2")]
    [InlineData("EL", "El")]
    [InlineData(null, null)]
    [InlineData("MK4", null)]
    public void Format_ReturnsExpected(string? input, string? expected)
    {
        var previous = PrimitivesDefaults.UICulture;
        PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("sv-SE");
        try
        {
            Assert.Equal(expected, SwedishEnvironmentalClass.Format(input));
        }
        finally
        {
            PrimitivesDefaults.UICulture = previous;
        }
    }

    [Fact]
    public void Format_WithFallback_ReturnsTrimmedInput_WhenInvalid() =>
        Assert.Equal("MK4", SwedishEnvironmentalClass.Format(" MK4 ", fallbackToTrimmedInputWhenInvalid: true));

    [Theory]
    [InlineData("2005 PM", "2005PM")]
    [InlineData("Miljöklass 2000", "2000")]
    [InlineData("mk1", "MK1")]
    [InlineData("HYBRID", "Hybrid")]
    [InlineData("PHEV", "Laddhybrid")]
    [InlineData(null, null)]
    [InlineData("MK4", null)]
    public void Normalize_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, SwedishEnvironmentalClass.Normalize(input));

    [Theory]
    [InlineData("2005PM", true)]
    [InlineData("2005 PM", false)]
    [InlineData("El", true)]
    [InlineData("EL", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, SwedishEnvironmentalClass.IsNormalized(input));

    [Fact]
    public void ToString_ReturnsDisplayName()
    {
        var previous = PrimitivesDefaults.UICulture;
        try
        {
            PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal("Environmental class 2005", SwedishEnvironmentalClass.Class2005.ToString());
            PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("sv-SE");
            Assert.Equal("Miljöklass 2005", SwedishEnvironmentalClass.Class2005.ToString());
            Assert.Equal("2005", SwedishEnvironmentalClass.Class2005.ToNormalizedString());
        }
        finally
        {
            PrimitivesDefaults.UICulture = previous;
        }
    }

    [Fact]
    public void ToMaskedString_ReturnsStars() =>
        Assert.Equal("******", SwedishEnvironmentalClass.Class2005Pm.ToMaskedString());

    [Fact]
    public void Equality_AndComparison()
    {
        Assert.True(SwedishEnvironmentalClass.Parse("2005 PM") == SwedishEnvironmentalClass.Class2005Pm);
        Assert.True(SwedishEnvironmentalClass.Class2000 < SwedishEnvironmentalClass.Class2005);
        Assert.Equal(1, SwedishEnvironmentalClass.Class2000.CompareTo(null));
    }

    [Fact]
    public void CompareTo_FollowsRegisterOrder()
    {
        var shuffled = SwedishEnvironmentalClass.All.Reverse().ToList();
        shuffled.Sort();
        Assert.Equal(SwedishEnvironmentalClass.All, shuffled);
        Assert.True(SwedishEnvironmentalClass.Mk3 < SwedishEnvironmentalClass.Class2000);
        Assert.True(SwedishEnvironmentalClass.Eev < SwedishEnvironmentalClass.Electric);
        Assert.True(SwedishEnvironmentalClass.Class2008 < SwedishEnvironmentalClass.Eev);
    }

    [Fact]
    public void FindCandidatesInText_FindsLabelledClasses()
    {
        var candidates = SwedishEnvironmentalClass.FindCandidatesInText(
            "Bilen har miljöklass 2005 PM, släpet Miljöklass EEV och den andra MILJÖKLASS El.");
        Assert.Equal(["2005PM", "EEV", "El"], candidates.Select(c => c.Value.Value));
        Assert.All(candidates, c => Assert.Equal(TextMatchConfidence.Medium, c.Confidence));
        Assert.Equal("miljöklass 2005 PM", candidates[0].OriginalText);
    }

    [Theory]
    [InlineData("Årsmodell 2005, besiktad 2008.")]
    [InlineData("Miljöklassning saknas.")]
    [InlineData("Miljöklass 2006 enligt säljaren.")]
    [InlineData("Miljöklass Elektrisk")]
    [InlineData("")]
    public void FindCandidatesInText_IgnoresBareYearsAndUnknownLabels(string text) =>
        Assert.Empty(SwedishEnvironmentalClass.FindCandidatesInText(text));

    [Fact]
    public void TextScanner_ReportsEnvironmentalClasses()
    {
        var result = new TextScanner().Scan("Miljöklass 2005 och Euro 4.");
        Assert.Single(result.SwedishEnvironmentalClasses);
        Assert.Contains(result.All, c => c.TypeName == nameof(SwedishEnvironmentalClass));
    }

    [Fact]
    public void TypeInfo_HasExpectedMetadata()
    {
        Assert.Equal("Swedish Environmental Class", SwedishEnvironmentalClass.TypeInfo.EnglishName);
        Assert.Equal("Miljöklass", SwedishEnvironmentalClass.TypeInfo.LocalizedName);
        Assert.Equal(3, SwedishEnvironmentalClass.TypeInfo.Sources.Count);
    }
}

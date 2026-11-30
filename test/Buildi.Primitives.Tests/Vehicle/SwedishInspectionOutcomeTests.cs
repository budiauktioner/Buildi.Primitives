using System.Globalization;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

[Collection("CultureSensitive")]
public class SwedishInspectionOutcomeTests : IDisposable
{
    public SwedishInspectionOutcomeTests() => PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("en-US");

    public void Dispose() => PrimitivesDefaults.Reset();

    [Fact]
    public void All_HasExpectedCount() => Assert.Equal(6, SwedishInspectionOutcome.All.Count);

    [Theory]
    [InlineData("GODK")]
    [InlineData("godk")]
    [InlineData("PÅPEK")]
    [InlineData("PAPEK")]
    [InlineData("UAG")]
    [InlineData("UGK")]
    [InlineData("KBES")]
    [InlineData("AVBR")]
    [InlineData("Godkänd")]
    [InlineData("Godkänd med anmärkning")]
    [InlineData("Underkänd")]
    [InlineData("Körförbud")]
    [InlineData("Avbruten besiktning")]
    [InlineData("Approved")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(SwedishInspectionOutcome.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("GOD")]
    [InlineData("Besiktigad")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(SwedishInspectionOutcome.IsValid(input));

    [Theory]
    [InlineData("GODK", "GODK", true, false, false)]
    [InlineData("Påpekande", "PÅPEK", true, false, false)]
    [InlineData("Underkänd med efterkontroll", "UAG", false, false, true)]
    [InlineData("Underkänd utan efterkontroll", "UGK", false, false, false)]
    [InlineData("körförbud", "KBES", false, true, true)]
    [InlineData("Avbruten", "AVBR", false, false, true)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, string code, bool approved, bool ban, bool reinspection)
    {
        Assert.True(SwedishInspectionOutcome.TryParse(input, out var result));
        Assert.Equal(code, result!.Code);
        Assert.Equal(approved, result.IsApproved);
        Assert.Equal(ban, result.IsDrivingBan);
        Assert.Equal(reinspection, result.RequiresReinspection);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("GOD")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(SwedishInspectionOutcome.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("GOD")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => SwedishInspectionOutcome.Parse(input));

    [Theory]
    [InlineData("godkänd", "GODK")]
    [InlineData("papek", "PÅPEK")]
    [InlineData("Driving ban", "KBES")]
    [InlineData("GOD", null)]
    public void Normalize_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, SwedishInspectionOutcome.Normalize(input));

    [Theory]
    [InlineData("GODK", "Approved")]
    [InlineData("KBES", "Driving ban")]
    [InlineData("GOD", null)]
    public void Format_ReturnsExpected(string? input, string? expected) =>
        Assert.Equal(expected, SwedishInspectionOutcome.Format(input));

    [Fact]
    public void Format_ReturnsSwedishName_WhenSwedishCulture()
    {
        PrimitivesDefaults.UICulture = CultureInfo.GetCultureInfo("sv-SE");
        Assert.Equal("Godkänd med anmärkning", SwedishInspectionOutcome.Format("PÅPEK"));
        Assert.Equal("Körförbud", SwedishInspectionOutcome.Parse("KBES").ToString());
    }

    [Fact]
    public void Format_FallsBackToTrimmedInput_WhenRequested() =>
        Assert.Equal("GOD", SwedishInspectionOutcome.Format(" GOD ", fallbackToTrimmedInputWhenInvalid: true));

    [Theory]
    [InlineData("GODK", true)]
    [InlineData("PÅPEK", true)]
    [InlineData("PAPEK", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, SwedishInspectionOutcome.IsNormalized(input));

    [Fact]
    public void ToString_ReturnsFormattedValue() =>
        Assert.Equal("Inspection aborted", SwedishInspectionOutcome.Parse("AVBR").ToString());

    [Fact]
    public void Equality_ByCode() =>
        Assert.Equal(SwedishInspectionOutcome.Approved, SwedishInspectionOutcome.Parse("godkänt"));

    [Fact]
    public void ToMaskedString_MasksCode() =>
        Assert.Equal("*****", SwedishInspectionOutcome.Parse("PÅPEK").ToMaskedString());
}

using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

public class VehicleMakeTests
{
    [Theory]
    [InlineData("VOLVO")]
    [InlineData("Mercedes-Benz")]
    [InlineData("BMW")]
    [InlineData("NORDIC TRAILER")]
    [InlineData("Lynk & Co")]
    [InlineData("O'Brien Trailers")]
    [InlineData("3M")]
    [InlineData("  scania  ")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input) =>
        Assert.True(VehicleMake.IsValid(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("123")]
    [InlineData("-Volvo")]
    [InlineData("Volvo/Saab")]
    [InlineData("Volvo<script>")]
    [InlineData("ABCDEFGHIJABCDEFGHIJABCDEFGHIJABCDEFGHIJABCDEFGHIJX")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input) =>
        Assert.False(VehicleMake.IsValid(input));

    [Theory]
    [InlineData("VOLVO", "Volvo", true)]
    [InlineData("MERCEDES-BENZ", "Mercedes-Benz", true)]
    [InlineData("MERCEDES BENZ", "Mercedes-Benz", true)]
    [InlineData("mercedes", "Mercedes-Benz", true)]
    [InlineData("VOLKSWAGEN", "Volkswagen", true)]
    [InlineData("bmw", "BMW", true)]
    [InlineData("Man", "MAN", true)]
    [InlineData("DAF", "DAF", true)]
    [InlineData("vw", "VW", true)]
    [InlineData("KTM", "KTM", true)]
    [InlineData("MG", "MG", true)]
    [InlineData("JCB", "JCB", true)]
    [InlineData("SKODA", "Škoda", true)]
    [InlineData("CITROEN", "Citroën", true)]
    [InlineData("LAND ROVER", "Land Rover", true)]
    [InlineData("LANDROVER", "Land Rover", true)]
    [InlineData("JOHN DEERE", "John Deere", true)]
    [InlineData("HARLEY DAVIDSON", "Harley-Davidson", true)]
    [InlineData("LYNK & CO", "Lynk & Co", true)]
    [InlineData("NORDIC TRAILER", "Nordic Trailer", false)]
    [InlineData("nordic trailer", "Nordic Trailer", false)]
    [InlineData("ÅKERMAN", "Åkerman", false)]
    [InlineData("McLaren", "McLaren", false)]
    [InlineData("TRAILER MAN", "Trailer MAN", false)]
    public void TryParse_ReturnsExpectedProperties_ForValidInput(string input, string expected, bool isKnown)
    {
        Assert.True(VehicleMake.TryParse(input, out var result));
        Assert.Equal(expected, result!.Value);
        Assert.Equal(isKnown, result.IsKnown);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("123")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        Assert.False(VehicleMake.TryParse(input, out var result));
        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Volvo/Saab")]
    public void Parse_Throws_ForInvalidInputs(string input) =>
        Assert.Throws<ArgumentException>(() => VehicleMake.Parse(input));

    [Theory]
    [InlineData("MERCEDES BENZ", "Mercedes-Benz")]
    [InlineData("  VOLVO   PENTA ", "Volvo Penta")]
    [InlineData("123", null)]
    [InlineData(null, null)]
    public void Format_And_Normalize_ReturnExpected(string? input, string? expected)
    {
        Assert.Equal(expected, VehicleMake.Format(input));
        Assert.Equal(expected, VehicleMake.Normalize(input));
    }

    [Fact]
    public void Format_And_Normalize_FallBackToTrimmedInput_WhenRequested()
    {
        Assert.Equal("123", VehicleMake.Format(" 123 ", fallbackToTrimmedInputWhenInvalid: true));
        Assert.Equal("123", VehicleMake.Normalize(" 123 ", fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("Volvo", true)]
    [InlineData("BMW", true)]
    [InlineData("VOLVO", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected) =>
        Assert.Equal(expected, VehicleMake.IsNormalized(input));

    [Fact]
    public void ToString_ReturnsFormattedValue() =>
        Assert.Equal("Mercedes-Benz", VehicleMake.Parse("MERCEDES-BENZ").ToString());

    [Fact]
    public void Equality_And_Ordering()
    {
        Assert.Equal(VehicleMake.Parse("VOLVO"), VehicleMake.Parse("volvo"));
        Assert.True(VehicleMake.Parse("Audi") < VehicleMake.Parse("Volvo"));
    }

    [Theory]
    [InlineData("Mercedes-Benz", "********-****")]
    [InlineData("Land Rover", "**** *****")]
    public void ToMaskedString_KeepsSpacesAndHyphens(string input, string expected) =>
        Assert.Equal(expected, VehicleMake.Parse(input).ToMaskedString());
}

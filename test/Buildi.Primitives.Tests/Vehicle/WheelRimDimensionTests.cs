using Buildi.Primitives.TextScanning;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

public class WheelRimDimensionTests
{
    [Theory]
    [InlineData("18X7J")]
    [InlineData("16x6.5J")]
    [InlineData("22.5x9.00")]
    [InlineData("7Jx16")]
    [InlineData("15x6JJ")]
    [InlineData("  18x7J  ")]
    [InlineData("18,0x7J")]
    [InlineData("20x8")]
    [InlineData("18x7j")]
    [InlineData("10x3")]
    [InlineData("26x16")]
    [InlineData("6.5Jx15")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input)
    {
        Assert.True(WheelRimDimension.IsValid(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("5x1J")]
    [InlineData("30x7J")]
    [InlineData("18x1J")]
    [InlineData("18x20J")]
    [InlineData("9x7J")]
    [InlineData("27x7J")]
    [InlineData("18x2J")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input)
    {
        Assert.False(WheelRimDimension.IsValid(input));
    }

    [Theory]
    [InlineData("18X7J", 18, 7, "J", "18x7J", "18 x 7 J")]
    [InlineData("16x6.5J", 16, 6.5, "J", "16x6.5J", "16 x 6.5 J")]
    [InlineData("22.5x9.00", 22.5, 9, "", "22.5x9", "22.5 x 9")]
    [InlineData("7Jx16", 16, 7, "J", "16x7J", "16 x 7 J")]
    [InlineData("15x6JJ", 15, 6, "JJ", "15x6JJ", "15 x 6 JJ")]
    [InlineData("20x8", 20, 8, "", "20x8", "20 x 8")]
    [InlineData("18x7j", 18, 7, "J", "18x7J", "18 x 7 J")]
    [InlineData("18,0x7J", 18, 7, "J", "18x7J", "18 x 7 J")]
    [InlineData("6.5Jx15", 15, 6.5, "J", "15x6.5J", "15 x 6.5 J")]
    public void TryParse_ReturnsExpectedProperties(
        string input,
        double expectedDiameter,
        double expectedWidth,
        string expectedFlange,
        string expectedValue,
        string expectedFormatted)
    {
        var ok = WheelRimDimension.TryParse(input, out var dim);

        Assert.True(ok);
        Assert.NotNull(dim);
        Assert.Equal((decimal)expectedDiameter, dim.DiameterInches);
        Assert.Equal((decimal)expectedWidth, dim.WidthInches);
        Assert.Equal(expectedFlange, dim.FlangeType);
        Assert.Equal(expectedValue, dim.Value);
        Assert.Equal(expectedFormatted, dim.ToString());
        Assert.Equal(expectedValue, dim.ToNormalizedString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("5x1J")]
    [InlineData("30x7J")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        var ok = WheelRimDimension.TryParse(input, out var dim);

        Assert.False(ok);
        Assert.Null(dim);
    }

    [Fact]
    public void Parse_Throws_ForInvalidInput()
    {
        Assert.Throws<ArgumentException>(() => WheelRimDimension.Parse("not-a-rim"));
    }

    [Theory]
    [InlineData("18X7J", "18 x 7 J")]
    [InlineData("22.5x9.00", "22.5 x 9")]
    [InlineData("7Jx16", "16 x 7 J")]
    [InlineData(null, null)]
    [InlineData("bad", null)]
    public void Format_ReturnsExpected(string? input, string? expected)
    {
        Assert.Equal(expected, WheelRimDimension.Format(input));
    }

    [Theory]
    [InlineData("bad", "bad")]
    [InlineData("  x  ", "x")]
    public void Format_WithFallback_ReturnsTrimmedInput_WhenInvalid(string input, string expected)
    {
        Assert.Equal(expected, WheelRimDimension.Format(input, fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("18X7J", "18x7J")]
    [InlineData("22.5x9.00", "22.5x9")]
    [InlineData("7Jx16", "16x7J")]
    [InlineData(null, null)]
    public void Normalize_ReturnsExpected(string? input, string? expected)
    {
        Assert.Equal(expected, WheelRimDimension.Normalize(input));
    }

    [Theory]
    [InlineData("18x7J", true)]
    [InlineData("18X7J", false)]
    [InlineData("7Jx16", false)]
    [InlineData("22.5x9", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected)
    {
        Assert.Equal(expected, WheelRimDimension.IsNormalized(input));
    }

    [Fact]
    public void Equality_SameDimension()
    {
        var a = WheelRimDimension.Parse("18X7J");
        var b = WheelRimDimension.Parse("18x7J");
        Assert.True(a == b);
        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_ReversedFormat_SameDimension()
    {
        var a = WheelRimDimension.Parse("16x7J");
        var b = WheelRimDimension.Parse("7Jx16");
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentDimensions()
    {
        var a = WheelRimDimension.Parse("18x7J");
        var b = WheelRimDimension.Parse("16x6.5J");
        Assert.True(a != b);
    }

    [Fact]
    public void CompareTo_OrdersCorrectly()
    {
        var a = WheelRimDimension.Parse("15x6J");
        var b = WheelRimDimension.Parse("18x7J");
        Assert.True(a.CompareTo(b) < 0);
        Assert.True(b.CompareTo(a) > 0);
        Assert.Equal(0, a.CompareTo(a));
    }

    [Fact]
    public void CompareTo_Null_ReturnsPositive()
    {
        var a = WheelRimDimension.Parse("18x7J");
        Assert.Equal(1, a.CompareTo(null));
    }

    [Theory]
    [InlineData("6.5Jx16 ET51", 16, 6.5, "J", null, 51, "16x6.5J ET51", "16 x 6.5 J ET51")]
    [InlineData("6.50J15", 15, 6.5, "J", null, null, "15x6.5J", "15 x 6.5 J")]
    [InlineData("6.00 J 15 - 44", 15, 6, "J", null, 44, "15x6J ET44", "15 x 6 J ET44")]
    [InlineData("6Jx15H2", 15, 6, "J", "H2", null, "15x6JH2", "15 x 6 J H2")]
    [InlineData("11.75x22.5", 22.5, 11.75, "", null, null, "22.5x11.75", "22.5 x 11.75")]
    [InlineData("16x6.5J ET-10", 16, 6.5, "J", null, -10, "16x6.5J ET-10", "16 x 6.5 J ET-10")]
    [InlineData("15x6JH2 ET45", 15, 6, "J", "H2", 45, "15x6JH2 ET45", "15 x 6 J H2 ET45")]
    public void TryParse_AcceptsOffsetHumpAndTruckRims(
        string input, double diameter, double width, string flange, string? hump, int? offset,
        string expectedValue, string expectedFormatted)
    {
        Assert.True(WheelRimDimension.TryParse(input, out var dim));
        Assert.Equal((decimal)diameter, dim!.DiameterInches);
        Assert.Equal((decimal)width, dim.WidthInches);
        Assert.Equal(flange, dim.FlangeType);
        Assert.Equal(hump, dim.HumpCode);
        Assert.Equal(offset, dim.OffsetMm);
        Assert.Equal(expectedValue, dim.Value);
        Assert.Equal(expectedFormatted, dim.ToString());
        Assert.True(WheelRimDimension.IsNormalized(expectedValue));
    }

    [Theory]
    [InlineData("16x6.5J ET500")]
    [InlineData("16x6.5J ET")]
    [InlineData("6.5 16")]
    [InlineData("18x20J ET40")]
    [InlineData("25x8-12")]
    [InlineData("16x6.5-44")]
    [InlineData("16x6.5J-44")]
    [InlineData("6.00J15-44")]
    [InlineData("6x15 - 44")]
    [InlineData("10x20")]
    [InlineData("12x18")]
    [InlineData("１６x6.5J")]
    public void IsValid_ReturnsFalse_ForInvalidOffsetOrMissingSeparator(string input) =>
        Assert.False(WheelRimDimension.IsValid(input));

    [Theory]
    [InlineData("11.75x22.5", "22.5x11.75")]
    [InlineData("8.25x22.5", "22.5x8.25")]
    [InlineData("9x22.5", "22.5x9")]
    [InlineData("6x15", "15x6")]
    [InlineData("6.00 J 15 - 44", "15x6J ET44")]
    public void Normalize_SwapsOnlyWidthFirstSizes(string input, string expected) =>
        Assert.Equal(expected, WheelRimDimension.Normalize(input));

    [Fact]
    public void FindCandidatesInText_IgnoresPlainPictureSizes() =>
        Assert.Empty(WheelRimDimension.FindCandidatesInText("Bild 10x20 cm, ram 12x18."));

    [Fact]
    public void Equality_DiffersByOffset() =>
        Assert.NotEqual(WheelRimDimension.Parse("16x6.5J ET51"), WheelRimDimension.Parse("16x6.5J ET45"));

    [Theory]
    [InlineData("18x7J", "** x * J")]
    [InlineData("6.5Jx16 ET51", "** x *** J ET**")]
    [InlineData("6Jx15H2", "** x * J H2")]
    public void ToMaskedString_KeepsFlangeAndHumpVisible(string input, string expected) =>
        Assert.Equal(expected, WheelRimDimension.Parse(input).ToMaskedString());

    [Fact]
    public void FindCandidatesInText_IncludesOffset()
    {
        var candidates = WheelRimDimension.FindCandidatesInText("Fälgar 6.5Jx16 ET51 medföljer.");
        var candidate = Assert.Single(candidates);
        Assert.Equal("16x6.5J ET51", candidate.Value.Value);
        Assert.Equal(TextMatchConfidence.Medium, candidate.Confidence);
    }

    [Theory]
    [InlineData("17\"x7\"", "17x7")]
    [InlineData("17” x 7,5”", "17x7.5")]
    [InlineData("17 tum x 7,5", "17x7.5")]
    [InlineData("17x7,5 tum", "17x7.5")]
    [InlineData("7.5Jx17\" ET45", "17x7.5J ET45")]
    [InlineData("17 TUM X 7J", "17x7J")]
    public void TryParse_IgnoresInchMarksAndTum(string input, string normalized) =>
        Assert.Equal(normalized, WheelRimDimension.Normalize(input));

    [Theory]
    [InlineData("R17", 17)]
    [InlineData("r 17", 17)]
    [InlineData("17\"", 17)]
    [InlineData("17 tum", 17)]
    [InlineData("22.5\"", 22.5)]
    public void TryParse_DiameterOnly_HasNullWidth(string input, decimal diameter)
    {
        var rim = WheelRimDimension.Parse(input);
        Assert.Equal(diameter, rim.DiameterInches);
        Assert.Null(rim.WidthInches);
        Assert.Equal("", rim.FlangeType);
        Assert.Null(rim.OffsetMm);
    }

    [Fact]
    public void DiameterOnly_NormalizesFormatsAndMasks()
    {
        var rim = WheelRimDimension.Parse("17 tum");
        Assert.Equal("R17", rim.Value);
        Assert.Equal("17\"", rim.ToString());
        Assert.Equal("17\"", WheelRimDimension.Format("R17"));
        Assert.Equal("R**", rim.ToMaskedString());
        Assert.True(WheelRimDimension.IsNormalized("R17"));
        Assert.Equal(WheelRimDimension.Parse("R17"), rim);
        Assert.True(WheelRimDimension.Parse("R17") < WheelRimDimension.Parse("17x7"));
    }

    [Theory]
    [InlineData("17")]
    [InlineData("R")]
    [InlineData("R9")]
    [InlineData("R27")]
    [InlineData("tum")]
    [InlineData("17 tumm")]
    [InlineData("R17x7")]
    [InlineData("15.6\"")]
    [InlineData("R16.5")]
    public void IsValid_ReturnsFalse_ForUnmarkedOrOutOfRangeDiameters(string input) =>
        Assert.False(WheelRimDimension.IsValid(input));
}

using Buildi.Primitives.TextScanning;
using Buildi.Primitives.Vehicle;

namespace Buildi.Primitives.Tests.Vehicle;

public class TireDimensionTests
{
    [Theory]
    [InlineData("205/55R16")]
    [InlineData("205/55 R 16")]
    [InlineData("225/45R17")]
    [InlineData("195/65R15 91H")]
    [InlineData("205/55r16")]
    [InlineData("  225/45R17  ")]
    [InlineData("195/65R15  91h")]
    [InlineData("205/55R16 91")]
    [InlineData("385/65R22,5")]
    [InlineData("385/65R22.5")]
    [InlineData("315/70R22,5 154/150L")]
    [InlineData("315/80R22,5 156K")]
    [InlineData("315/70R22,5 154/150")]
    [InlineData("255/60R18 112H")]
    [InlineData("225/65R16C 112/110R")]
    [InlineData("385/55R22,5 160")]
    public void IsValid_ReturnsTrue_ForValidInputs(string input)
    {
        Assert.True(TireDimension.IsValid(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("205/55")]
    [InlineData("205/55R")]
    [InlineData("20/550R16")]
    [InlineData("205/5R16")]
    [InlineData("205/55X16")]
    [InlineData("205/55R09")]
    [InlineData("205/55R27")]
    [InlineData("099/55R16")]
    [InlineData("401/55R16")]
    [InlineData("205/19R16")]
    [InlineData("205/91R16")]
    [InlineData("205/55R16 H91")]
    [InlineData("385/65R99,5")]
    [InlineData("205/55R16 999H")]
    public void IsValid_ReturnsFalse_ForInvalidInputs(string? input)
    {
        Assert.False(TireDimension.IsValid(input));
    }

    [Theory]
    [InlineData("205/55R16", 205, 55, 'R', 16, null, null, "205/55R16", "205/55 R 16")]
    [InlineData("225/45 R 17", 225, 45, 'R', 17, null, null, "225/45R17", "225/45 R 17")]
    [InlineData("195/65R15 91H", 195, 65, 'R', 15, 91, 'H', "195/65R15 91H", "195/65 R 15 91H")]
    [InlineData("195/65d15 91H", 195, 65, 'D', 15, 91, 'H', "195/65D15 91H", "195/65 D 15 91H")]
    public void TryParse_ReturnsExpectedProperties(
        string input,
        int width,
        int aspect,
        char construction,
        int rim,
        int? load,
        char? speed,
        string expectedValue,
        string expectedFormatted)
    {
        var ok = TireDimension.TryParse(input, out var dim);

        Assert.True(ok);
        Assert.NotNull(dim);
        Assert.Equal(width, dim.WidthMm);
        Assert.Equal(aspect, dim.AspectRatio);
        Assert.Equal(TireSizeNotation.Metric, dim.Notation);
        Assert.Null(dim.WidthInches);
        Assert.Equal(construction, dim.Construction);
        Assert.Equal(rim, dim.RimDiameterInches);
        Assert.Equal(load, dim.LoadIndex);
        Assert.Equal(speed, dim.SpeedRating);
        Assert.Equal(expectedValue, dim.Value);
        Assert.Equal(expectedFormatted, dim.ToString());
        Assert.Equal(expectedValue, dim.ToNormalizedString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("205/55")]
    [InlineData("205/55R09")]
    public void TryParse_ReturnsNull_ForInvalidInput(string? input)
    {
        var ok = TireDimension.TryParse(input, out var dim);

        Assert.False(ok);
        Assert.Null(dim);
    }

    [Fact]
    public void Parse_Throws_ForInvalidInput()
    {
        Assert.Throws<ArgumentException>(() => TireDimension.Parse("not-a-tire"));
    }

    [Theory]
    [InlineData("205/55R16", "205/55 R 16")]
    [InlineData("195/65R15 91H", "195/65 R 15 91H")]
    [InlineData(null, null)]
    [InlineData("bad", null)]
    public void Format_ReturnsExpected(string? input, string? expected)
    {
        Assert.Equal(expected, TireDimension.Format(input));
    }

    [Theory]
    [InlineData("  x  ", "x")]
    [InlineData("nope", "nope")]
    public void Format_WithFallback_ReturnsTrimmedInput_WhenInvalid(string input, string expected)
    {
        Assert.Equal(expected, TireDimension.Format(input, fallbackToTrimmedInputWhenInvalid: true));
    }

    [Theory]
    [InlineData("205/55R16", "205/55R16")]
    [InlineData("205/55 R 16", "205/55R16")]
    [InlineData("195/65R15 91H", "195/65R15 91H")]
    [InlineData(null, null)]
    public void Normalize_ReturnsExpected(string? input, string? expected)
    {
        Assert.Equal(expected, TireDimension.Normalize(input));
    }

    [Theory]
    [InlineData("205/55R16", true)]
    [InlineData("205/55 R 16", false)]
    [InlineData("195/65R15 91H", true)]
    [InlineData("195/65 R 15 91H", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsNormalized_ReturnsExpected(string? input, bool expected)
    {
        Assert.Equal(expected, TireDimension.IsNormalized(input));
    }

    [Fact]
    public void ToMaskedString_MasksCoreAndOptionalSuffix()
    {
        var a = TireDimension.Parse("205/55R16");
        Assert.Equal("***/**R**", a.ToMaskedString());

        var b = TireDimension.Parse("195/65R15 91H");
        Assert.Equal("***/**R******", b.ToMaskedString());
    }

    [Fact]
    public void FindCandidatesInText_FindsDimensions_WithHighConfidence()
    {
        const string text = "Vi monterade 205/55R16 och sedan 225/45 R 17 på bilen.";
        var candidates = TireDimension.FindCandidatesInText(text);

        Assert.Equal(2, candidates.Count);
        foreach (var candidate in candidates)
        {
            Assert.Equal(TextCandidateCategory.Vehicle, candidate.Category);
            Assert.Equal(TextMatchConfidence.High, candidate.Confidence);
            Assert.Equal(nameof(TireDimension), candidate.TypeName);
        }

        Assert.Equal("205/55R16", candidates[0].Value.Value);
        Assert.Equal("225/45R17", candidates[1].Value.Value);
        Assert.True(candidates[0].StartIndex > 0);
    }

    [Fact]
    public void FindCandidatesInText_IncludesLoadIndexAndSpeed_WhenPresent()
    {
        const string text = "Däck: 195/65R15 91H enligt spec.";
        var candidates = TireDimension.FindCandidatesInText(text);

        Assert.Single(candidates);
        var c = candidates[0];
        Assert.Equal(91, c.Value.LoadIndex);
        Assert.Equal('H', c.Value.SpeedRating);
        Assert.Equal("195/65R15 91H", c.Value.Value);
        Assert.Equal("195/65R15 91H", c.OriginalText.Trim());
    }

    [Fact]
    public void FindCandidatesInText_DoesNotMatchInsideLongerDigitRun()
    {
        const string text = "id1205/55R16x";
        var candidates = TireDimension.FindCandidatesInText(text);

        Assert.Empty(candidates);
    }

    [Fact]
    public void FindCandidatesInText_ReturnsEmpty_ForNullOrEmpty()
    {
        Assert.Empty(TireDimension.FindCandidatesInText(""));
        Assert.Empty(TireDimension.FindCandidatesInText(string.Empty));
    }

    [Fact]
    public void Equality_SameDimension()
    {
        var a = TireDimension.Parse("205/55R16");
        var b = TireDimension.Parse("205/55 R 16");
        Assert.True(a == b);
        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equality_DifferentDimensions()
    {
        var a = TireDimension.Parse("205/55R16");
        var b = TireDimension.Parse("225/45R17");
        Assert.True(a != b);
    }

    [Fact]
    public void CompareTo_OrdersCorrectly()
    {
        var a = TireDimension.Parse("195/65R15");
        var b = TireDimension.Parse("225/45R17");
        Assert.True(a.CompareTo(b) < 0);
        Assert.True(b.CompareTo(a) > 0);
        Assert.Equal(0, a.CompareTo(a));
    }

    [Fact]
    public void CompareTo_Null_ReturnsPositive()
    {
        var a = TireDimension.Parse("205/55R16");
        Assert.Equal(1, a.CompareTo(null));
    }

    [Theory]
    [InlineData("385/65R22,5", 385, 65, 'R', 22.5, null, null, null, false)]
    [InlineData("315/70R22,5 154/150L", 315, 70, 'R', 22.5, 154, 150, 'L', false)]
    [InlineData("315/80R22,5 156K", 315, 80, 'R', 22.5, 156, null, 'K', false)]
    [InlineData("385/55R22,5 160", 385, 55, 'R', 22.5, 160, null, null, false)]
    [InlineData("225/65R16C 112/110R", 225, 65, 'R', 16.0, 112, 110, 'R', true)]
    public void TryParse_ReturnsExpectedProperties_ForTruckTires(
        string input, int width, int aspect, char construction, double rim,
        int? load, int? dualLoad, char? speed, bool isCommercial)
    {
        var ok = TireDimension.TryParse(input, out var dim);

        Assert.True(ok);
        Assert.NotNull(dim);
        Assert.Equal(width, dim.WidthMm);
        Assert.Equal(aspect, dim.AspectRatio);
        Assert.Equal(construction, dim.Construction);
        Assert.Equal((decimal)rim, dim.RimDiameterInches);
        Assert.Equal(load, dim.LoadIndex);
        Assert.Equal(dualLoad, dim.DualLoadIndex);
        Assert.Equal(speed, dim.SpeedRating);
        Assert.Equal(isCommercial, dim.IsCommercial);
    }

    [Theory]
    [InlineData("385/65R22,5", "385/65 R 22.5")]
    [InlineData("315/70R22,5 154/150L", "315/70 R 22.5 154/150L")]
    [InlineData("225/65R16C 112/110R", "225/65 R 16 C 112/110R")]
    [InlineData("385/55R22,5 160", "385/55 R 22.5 160")]
    public void Format_ReturnsExpected_ForTruckTires(string input, string expected)
    {
        Assert.Equal(expected, TireDimension.Format(input));
    }

    [Theory]
    [InlineData("385/65R22,5", "385/65R22.5")]
    [InlineData("315/70R22,5 154/150L", "315/70R22.5 154/150L")]
    [InlineData("225/65R16C 112/110R", "225/65R16C 112/110R")]
    [InlineData("385/55R22,5 160", "385/55R22.5 160")]
    public void Normalize_ReturnsExpected_ForTruckTires(string input, string expected)
    {
        Assert.Equal(expected, TireDimension.Normalize(input));
    }

    [Theory]
    [InlineData("155R13", TireSizeNotation.MetricWithoutAspectRatio, "155R13", "155 R 13")]
    [InlineData("155/80Rx13", TireSizeNotation.Metric, "155/80R13", "155/80 R 13")]
    [InlineData("185R14C", TireSizeNotation.MetricWithoutAspectRatio, "185R14C", "185 R 14 C")]
    [InlineData("195/65 R15 (95)T", TireSizeNotation.Metric, "195/65R15 95T", "195/65 R 15 95T")]
    [InlineData("12R22,5", TireSizeNotation.Inch, "12R22.5", "12 R 22.5")]
    [InlineData("11.00-28", TireSizeNotation.Inch, "11.00-28", "11.00-28")]
    [InlineData("25X8-12", TireSizeNotation.Flotation, "25x8-12", "25x8-12")]
    [InlineData("8,5-14", TireSizeNotation.Inch, "8.5-14", "8.5-14")]
    [InlineData("130/60-13", TireSizeNotation.Metric, "130/60-13", "130/60-13")]
    [InlineData("90/90-21", TireSizeNotation.Metric, "90/90-21", "90/90-21")]
    [InlineData("31x10.50R15 109Q", TireSizeNotation.Flotation, "31x10.50R15 109Q", "31x10.50 R 15 109Q")]
    [InlineData("12R22.5 152/148L", TireSizeNotation.Inch, "12R22.5 152/148L", "12 R 22.5 152/148L")]
    public void TryParse_AcceptsRegisterAndLegacyNotations(string input, TireSizeNotation notation, string expectedValue, string expectedFormatted)
    {
        Assert.True(TireDimension.TryParse(input, out var dim));
        Assert.Equal(notation, dim!.Notation);
        Assert.Equal(expectedValue, dim.Value);
        Assert.Equal(expectedFormatted, dim.ToString());
        Assert.True(TireDimension.IsNormalized(expectedValue));
    }

    [Fact]
    public void TryParse_MetricWithoutAspectRatio_HasNullAspectRatio()
    {
        var dim = TireDimension.Parse("185R14C");
        Assert.Equal(185, dim.WidthMm);
        Assert.Null(dim.AspectRatio);
        Assert.Null(dim.WidthInches);
        Assert.Equal('R', dim.Construction);
        Assert.Equal(14m, dim.RimDiameterInches);
        Assert.True(dim.IsCommercial);
    }

    [Fact]
    public void TryParse_InchBias_UsesDiagonalConstruction()
    {
        var dim = TireDimension.Parse("11.00-28");
        Assert.Null(dim.WidthMm);
        Assert.Null(dim.AspectRatio);
        Assert.Equal(11.00m, dim.WidthInches);
        Assert.Equal('D', dim.Construction);
        Assert.Equal(28m, dim.RimDiameterInches);
    }

    [Fact]
    public void TryParse_Flotation_ExposesOverallDiameter()
    {
        var dim = TireDimension.Parse("25X8-12");
        Assert.Equal(25m, dim.OverallDiameterInches);
        Assert.Equal(8m, dim.WidthInches);
        Assert.Equal(12m, dim.RimDiameterInches);
        Assert.Equal('D', dim.Construction);
    }

    [Fact]
    public void TryParse_ParenthesisedLoadIndex_ExposesLoadAndSpeed()
    {
        var dim = TireDimension.Parse("195/65 R15 (95)T");
        Assert.Equal(95, dim.LoadIndex);
        Assert.Equal('T', dim.SpeedRating);
    }

    [Theory]
    [InlineData("11-28")]
    [InlineData("8x25-12")]
    [InlineData("12R60")]
    [InlineData("2.00-10")]
    [InlineData("099R13")]
    [InlineData("155R13 T")]
    [InlineData("50/60-13")]
    public void IsValid_ReturnsFalse_ForImplausibleLegacyNotations(string input) =>
        Assert.False(TireDimension.IsValid(input));

    [Theory]
    [InlineData("155R13", "***R**")]
    [InlineData("11.00-28", "*****-**")]
    [InlineData("25x8-12", "**x*-**")]
    [InlineData("185R14C 102Q", "***R**C*****")]
    public void ToMaskedString_MasksLegacyNotations(string input, string expected) =>
        Assert.Equal(expected, TireDimension.Parse(input).ToMaskedString());

    [Fact]
    public void FindCandidatesInText_FindsLegacyNotations_WithMediumConfidence()
    {
        const string text = "Traktor med 11.00-28 bak, släpet har 155R13 och jeepen 31x10.50R15.";
        var candidates = TireDimension.FindCandidatesInText(text);

        Assert.Equal(["155R13", "31x10.50R15"], candidates.Select(c => c.Value.Value));
        Assert.All(candidates, c => Assert.Equal(TextMatchConfidence.Medium, c.Confidence));
    }

    [Theory]
    [InlineData("Visning lördag 10.00-14.00, hämtning söndag 09.00-17.00.")]
    [InlineData("Öppet kl 12.30-16 idag, kl. 8.30-12 i morgon.")]
    [InlineData("Pris 12,50-15 kr per styck.")]
    [InlineData("Version 3.10-15 släpptes.")]
    [InlineData("Datum 75/80-12 och 130/60-13.")]
    [InlineData("Mått 50x20-30 cm, fyrhjulingen 25x8-12.")]
    [InlineData("Bild 10x20 cm, ram 12x18.")]
    [InlineData("Kurs 1.205/55R16 rad")]
    public void FindCandidatesInText_IgnoresTimeRangesPricesAndHyphenatedSizes(string text) =>
        Assert.Empty(TireDimension.FindCandidatesInText(text));

    [Fact]
    public void Equality_DiffersByNotation()
    {
        Assert.NotEqual(TireDimension.Parse("155R13"), TireDimension.Parse("155/80R13"));
    }

    [Theory]
    [InlineData("11.0-28", "11.00-28")]
    [InlineData("8.5-14", "8.5D14")]
    [InlineData("130/60-13", "130/60D13")]
    [InlineData("12R22.5", "12.00R22.5")]
    public void Equality_FollowsNormalizedSize(string a, string b)
    {
        var x = TireDimension.Parse(a);
        var y = TireDimension.Parse(b);
        Assert.NotEqual(x.ToNormalizedString(), y.ToNormalizedString());
        Assert.NotEqual(x, y);
    }

    [Theory]
    [InlineData("205/55R16", "205/55 R 16 91H")]
    [InlineData("11.00-28", "11,00 - 28")]
    [InlineData("185R14", "185R14C")]
    public void Equality_IgnoresLoadSuffixAndSpacing(string a, string b)
    {
        Assert.Equal(TireDimension.Parse(a), TireDimension.Parse(b));
        Assert.Equal(TireDimension.Parse(a).GetHashCode(), TireDimension.Parse(b).GetHashCode());
    }

    [Theory]
    [InlineData("480/70R38", 480, 38)]
    [InlineData("650/65R42", 650, 42)]
    [InlineData("380/85R28", 380, 28)]
    [InlineData("600/50R22.5", 600, 22.5)]
    public void TryParse_AcceptsAgriculturalRadialSizes(string input, int width, decimal rim)
    {
        Assert.True(TireDimension.TryParse(input, out var d));
        Assert.Equal(width, d!.WidthMm);
        Assert.Equal(rim, d.RimDiameterInches);
    }

    [Theory]
    [InlineData("5R10")]
    [InlineData("10D12")]
    [InlineData("8D15")]
    [InlineData("12-22.5")]
    [InlineData("480/70D38")]
    [InlineData("205/55R28")]
    [InlineData("401/55R19")]
    [InlineData("２０５/５５R１６")]
    [InlineData("205/55R١٦")]
    public void IsValid_ReturnsFalse_ForImplausibleOrNonAsciiSizes(string input) =>
        Assert.False(TireDimension.IsValid(input));

    [Fact]
    public void TryParse_IsFast_ForLongWhitespaceRuns()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        foreach (var core in new[] { "11.00-28", "155R13", "25x8-12", "130/60-13", "205/55R16" })
            Assert.False(TireDimension.IsValid(core + new string(' ', 3000) + "x"));
        Assert.True(sw.ElapsedMilliseconds < 1000, $"took {sw.ElapsedMilliseconds} ms");
    }

    [Theory]
    [InlineData("205/55ZR16", "205/55ZR16", "205/55 ZR 16")]
    [InlineData("205/55 ZR 16 91W", "205/55ZR16 91W", "205/55 ZR 16 91W")]
    [InlineData("245/40zr18 97Y XL", "245/40ZR18 97Y XL", "245/40 ZR 18 97Y XL")]
    public void TryParse_ReadsZrMarking(string input, string normalized, string formatted)
    {
        var tire = TireDimension.Parse(input);
        Assert.True(tire.HasZSpeedRating);
        Assert.Equal('R', tire.Construction);
        Assert.Equal(normalized, tire.Value);
        Assert.Equal(formatted, tire.ToString());
        Assert.True(TireDimension.IsNormalized(normalized));
    }

    [Theory]
    [InlineData("205/55R16 91V XL", "205/55R16 91V XL", true, false, false)]
    [InlineData("205/55R16 91V RF", "205/55R16 91V XL", true, false, false)]
    [InlineData("205/55R16 91V Reinforced", "205/55R16 91V XL", true, false, false)]
    [InlineData("205/55R16 91H M+S", "205/55R16 91H M+S", false, true, false)]
    [InlineData("205/55R16 91H M&S", "205/55R16 91H M+S", false, true, false)]
    [InlineData("205/55R16 M/S", "205/55R16 M+S", false, true, false)]
    [InlineData("205/55R16 94H XL M+S 3PMSF", "205/55R16 94H XL M+S 3PMSF", true, true, true)]
    [InlineData("205/55R16 xl", "205/55R16 XL", true, false, false)]
    [InlineData("185R14C 102/100Q M+S", "185R14C 102/100Q M+S", false, true, false)]
    public void TryParse_ReadsTrailingFlags(string input, string normalized, bool reinforced, bool mudAndSnow, bool severeSnow)
    {
        var tire = TireDimension.Parse(input);
        Assert.Equal(reinforced, tire.IsReinforced);
        Assert.Equal(mudAndSnow, tire.IsMudAndSnow);
        Assert.Equal(severeSnow, tire.IsSevereSnowRated);
        Assert.Equal(normalized, tire.Value);
    }

    [Theory]
    [InlineData("LT265/70R17", TireServiceType.LightTruck, "LT265/70R17", "LT265/70 R 17")]
    [InlineData("lt265/70r17 121/118S", TireServiceType.LightTruck, "LT265/70R17 121/118S", "LT265/70 R 17 121/118S")]
    [InlineData("P215/65R15 95H", TireServiceType.Passenger, "P215/65R15 95H", "P215/65 R 15 95H")]
    [InlineData("LT31x10.50R15", TireServiceType.LightTruck, "LT31x10.50R15", "LT31x10.50 R 15")]
    [InlineData("205/55R16", TireServiceType.Unknown, "205/55R16", "205/55 R 16")]
    public void TryParse_ReadsServicePrefix(string input, TireServiceType service, string normalized, string formatted)
    {
        var tire = TireDimension.Parse(input);
        Assert.Equal(service, tire.ServiceType);
        Assert.Equal(normalized, tire.Value);
        Assert.Equal(formatted, tire.ToString());
    }

    [Theory]
    [InlineData("P31x10.50R15")]
    [InlineData("X205/55R16")]
    [InlineData("205/55ZD16")]
    [InlineData("205/55R16 XX")]
    [InlineData("4.00/4.80-8")]
    [InlineData("4.80/4.00-3")]
    [InlineData("4.80/4.00-14")]
    public void IsValid_ReturnsFalse_ForInvalidMarkingsAndSmallWheelSizes(string input) =>
        Assert.False(TireDimension.IsValid(input));

    [Theory]
    [InlineData("4.80/4.00-8", 4.80, 4.00, 8, "4.80/4.00-8")]
    [InlineData("4,10/3,50-4", 4.10, 3.50, 4, "4.10/3.50-4")]
    [InlineData("4.80/4.00 - 8 4PR", 0, 0, 0, null)]
    [InlineData("5.70/5.00-8 70M", 5.70, 5.00, 8, "5.70/5.00-8 70M")]
    public void TryParse_ReadsSmallWheelSizes(string input, decimal width, decimal alternate, decimal rim, string? normalized)
    {
        if (normalized is null)
        {
            Assert.False(TireDimension.IsValid(input));
            return;
        }
        var tire = TireDimension.Parse(input);
        Assert.Equal(TireSizeNotation.SmallWheel, tire.Notation);
        Assert.Equal(width, tire.WidthInches);
        Assert.Equal(alternate, tire.AlternateWidthInches);
        Assert.Equal(rim, tire.RimDiameterInches);
        Assert.Equal('D', tire.Construction);
        Assert.Equal(normalized, tire.Value);
        Assert.Equal(normalized, tire.ToString());
        Assert.Equal("****/****-*", TireDimension.Parse("4.80/4.00-8").ToMaskedString());
    }

    [Fact]
    public void Equality_IgnoresMarkings()
    {
        Assert.Equal(TireDimension.Parse("205/55R16"), TireDimension.Parse("205/55ZR16 91W XL"));
        Assert.Equal(TireDimension.Parse("265/70R17"), TireDimension.Parse("LT265/70R17"));
    }

    [Fact]
    public void ToMaskedString_KeepsMarkingLettersInCore() =>
        Assert.Equal("LT***/**ZR**************", TireDimension.Parse("LT265/70ZR17 121S XL M+S").ToMaskedString());

    [Fact]
    public void FindCandidatesInText_FindsZrPrefixesAndFlags()
    {
        var found = TireDimension.FindCandidatesInText(
            "Sommardäck 225/45ZR17 94W XL, vinterdäck 205/55R16 91H M+S och LT265/70R17 till pickupen.");
        Assert.Equal(["225/45ZR17 94W XL", "205/55R16 91H M+S", "LT265/70R17"], found.Select(c => c.NormalizedForm));
        Assert.All(found, c => Assert.Equal(TextMatchConfidence.High, c.Confidence));
    }

    [Fact]
    public void FindCandidatesInText_DoesNotTakePrefixFromWord()
    {
        var found = TireDimension.FindCandidatesInText("ALT265/70R17");
        Assert.Equal(["265/70R17"], found.Select(c => c.NormalizedForm));
    }
}

using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A radioisotope generator's years, its capsule and its dust (Framework 0.441.0; docs/development/rtg.md).</summary>
public class RadioisotopeRuleTests
{
    [Theory]
    [InlineData(0, 1200, 1200)]
    [InlineData(1, 1200, 1191)]
    [InlineData(20, 1200, 1025)]     // the owner's card said about 1,020 W after 20 years
    [InlineData(87.7, 300, 150)]     // a half-life
    [InlineData(-3, 300, 300)]       // a clock put back gives no more than new
    public void ItWeakensAsPlutoniumDoes(double years, double watts, double left) =>
        Assert.Equal(left, watts * RadioisotopeRule.Left(years), 0);

    [Fact]
    public void EachFallBelowAThirdIsOneChance()
    {
        Assert.True(RadioisotopeRule.FellToBadlyDamaged(0.5, 0.2));
        Assert.True(RadioisotopeRule.FellToBadlyDamaged(1, 0));
        Assert.False(RadioisotopeRule.FellToBadlyDamaged(0.9, 0.5));
        Assert.False(RadioisotopeRule.FellToBadlyDamaged(0.3, 0.1));    // already badly damaged: no second chance for each bullet
    }

    [Theory]
    [InlineData(CapsuleGrade.Mild, true, 1500, 0)]
    [InlineData(CapsuleGrade.Realistic, false, 20, 0)]       // shot or beaten to pieces: it holds
    [InlineData(CapsuleGrade.Realistic, false, 600, 0)]      // an ordinary house fire: it holds
    [InlineData(CapsuleGrade.Realistic, true, 20, 0.1)]
    [InlineData(CapsuleGrade.Realistic, false, 1000, 0.1)]
    [InlineData(CapsuleGrade.Harsh, false, 20, 1)]
    public void TheCapsuleCracksByGradeBlastAndFire(CapsuleGrade grade, bool blast, double celsius, double chance) =>
        Assert.Equal(chance, RadioisotopeRule.CrackChance(grade, blast, celsius), 9);

    [Fact]
    public void TheDustGivesLessWhereItIsThinAndNothingThroughAGoodMask()
    {
        Assert.Equal(0.1, RadioisotopeRule.Grays(9, 1, 1), 9);
        Assert.Equal(0.1, RadioisotopeRule.Grays(27, 1, 1), 9);      // no more than the most
        Assert.Equal(0.2 / 3, RadioisotopeRule.Grays(3, 1, 2), 9);
        Assert.Equal(0, RadioisotopeRule.Grays(9, 0, 5), 9);
        Assert.Equal(0, RadioisotopeRule.Grays(0, 1, 5), 9);
    }

    [Theory]
    [InlineData(21, 1.0)]          // the rated room
    [InlineData(40, 0.964)]        // a warm room: a few per cent less
    [InlineData(-20, 1.078)]       // a freezer: a little more
    [InlineData(100, 0.851)]       // a furnace room
    [InlineData(400, 0.5)]         // held at the least
    [InlineData(-200, 1.15)]       // held at the most
    public void AHotRoomTakesALittleOffItsOutput(double celsius, double share) =>
        Assert.Equal(share, RadioisotopeRule.RoomShare(celsius), 3);

    [Fact]
    public void WithNoRoomReadItGivesItsRating() => Assert.Equal(1.0, RadioisotopeRule.RoomShare(double.NaN), 9);
}

using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class HeightReachRuleTests
{
    /// <summary>The transport aircraft's 60 metres over a map, at a metre and a half to the cell.</summary>
    const double Up = 40;

    [Theory]
    [InlineData(28, 49)]    // her tight circle, from its middle
    [InlineData(36, 54)]    // her middle one
    [InlineData(45, 60)]    // her wide one
    public void TheDesignsThreeCircles(double ground, double slant) => Assert.Equal(slant, HeightReachRule.Slant(ground, Up), 0);

    [Theory]
    [InlineData(55, 28, true)]      // an assault rifle at the middle of the tight circle
    [InlineData(55, 36, true)]
    [InlineData(55, 45, false)]     // but not of the wide one
    [InlineData(62, 45, true)]      // a light machine gun reaches all three
    [InlineData(75, 45, true)]      // as her own gun does, down
    [InlineData(30.9, 0, false)]    // a short gun never reaches, even from right beneath
    public void ARangeMustCoverTheStraightLine(double range, double ground, bool reaches) =>
        Assert.Equal(reaches, HeightReachRule.Reaches(range, ground, Up));

    [Fact]
    public void AtTheSameHeightItIsTheRangeAlone()
    {
        Assert.True(HeightReachRule.Reaches(55, 55, 0));
        Assert.False(HeightReachRule.Reaches(55, 55.1, 0));
        Assert.Equal(55, HeightReachRule.GroundReach(55, 0));
    }

    [Theory]
    [InlineData(55, 37.7)]
    [InlineData(62, 47.4)]
    [InlineData(75, 63.4)]
    [InlineData(40, 0)]
    [InlineData(20, 0)]
    public void TheGroundReachIsWhatIsLeft(double range, double left) => Assert.Equal(left, HeightReachRule.GroundReach(range, Up), 1);

    [Theory]
    [InlineData(62)]
    [InlineData(75)]
    public void TheGroundReachIsTheVeryEdge(double range)
    {
        double edge = HeightReachRule.GroundReach(range, Up);
        Assert.True(HeightReachRule.Reaches(range, edge - 0.01, Up));
        Assert.False(HeightReachRule.Reaches(range, edge + 0.01, Up));
    }

    /// <summary>The guns other authors' aircraft carry, from the owner's own Defs: what reaches the ground from 60 metres up, and what does not.</summary>
    [Theory]
    [InlineData(36, false)]     // a helicopter's gun pods
    [InlineData(40, false)]     // a helicopter's heavy machine gun
    [InlineData(41, true)]      // a chin cannon, by a few cells
    [InlineData(72, true)]      // a guided missile
    public void AShortGunNeverReachesTheGround(double range, bool ever) => Assert.Equal(ever, HeightReachRule.EverReaches(range, Up));

    /// <summary>A burst's radius is asked as a range is.</summary>
    [Theory]
    [InlineData(4.9, 0, false)]     // a mortar shell right beneath
    [InlineData(4.9, 0, true, 3)]   // and one just as it lifts off
    [InlineData(48, 20, true)]      // a burst as wide as the height is reached by it
    public void ABurstReachesOnlyAsFarAsItsRadius(double radius, double ground, bool reaches, double up = Up) =>
        Assert.Equal(reaches, HeightReachRule.Reaches(radius, ground, up));

    [Fact]
    public void UpAndDownAreTheSame()
    {
        Assert.Equal(HeightReachRule.GroundReach(62, Up), HeightReachRule.GroundReach(62, -Up));
        Assert.Equal(HeightReachRule.EverReaches(39, Up), HeightReachRule.EverReaches(39, -Up));
    }

    [Fact]
    public void AWeaponShorterThanTheHeightNeverReaches()
    {
        Assert.False(HeightReachRule.EverReaches(40, Up));
        Assert.True(HeightReachRule.EverReaches(40.5, Up));
        Assert.False(HeightReachRule.EverReaches(1.42, 0.5 * Up));
    }

    [Fact]
    public void NoRangeReachesNothing() => Assert.False(HeightReachRule.Reaches(0, 0, 0));
}

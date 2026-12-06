using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Slice 12 of the 6 Dec 2026 round (ACM11 to ACM13): flares lure heat, chaff lures radar, a cue helps, and a rocket may go for a flare.</summary>
public class LureRuleTests
{
    const double PerFlare = 0.35, PerChaff = 0.3, Late = 0.5;

    [Fact]
    public void FlaresLureHeatAndNotRadar()
    {
        Assert.True(LureRule.Chance(SeekerKind.Heat, 3, 0, true, PerFlare, PerChaff, Late) > 0.7);
        Assert.Equal(0.0, LureRule.Chance(SeekerKind.Radar, 3, 0, true, PerFlare, PerChaff, Late));
    }

    [Fact]
    public void ChaffLuresRadarAndNotHeat()
    {
        Assert.Equal(0.3, LureRule.Chance(SeekerKind.Radar, 3, 1, true, PerFlare, PerChaff, Late), 6);
        Assert.Equal(0.0, LureRule.Chance(SeekerKind.Heat, 0, 4, true, PerFlare, PerChaff, Late));
    }

    [Fact]
    public void NothingFoolsAWeaponThatSeeksNothing() =>
        Assert.Equal(0.0, LureRule.Chance(SeekerKind.None, 6, 6, true, PerFlare, PerChaff, Late));

    [Fact]
    public void EachBundleLuresOnItsOwn()
    {
        // Three flares at 0.35 each: 1 − 0.65³.
        Assert.Equal(1.0 - 0.65 * 0.65 * 0.65, LureRule.Chance(SeekerKind.Heat, 3, 1, true, PerFlare, PerChaff, Late), 9);
        Assert.True(LureRule.Chance(SeekerKind.Heat, 6, 2, true, PerFlare, PerChaff, Late) > LureRule.Chance(SeekerKind.Heat, 3, 1, true, PerFlare, PerChaff, Late));
    }

    [Fact]
    public void FiredLateByEyeLuresLess() =>
        Assert.Equal(LureRule.Chance(SeekerKind.Heat, 3, 1, true, PerFlare, PerChaff, Late) * Late,
            LureRule.Chance(SeekerKind.Heat, 3, 1, false, PerFlare, PerChaff, Late), 9);

    [Fact]
    public void ARocketGoesForAFlareLessOften()
    {
        Assert.Equal(0.0, LureRule.RocketChance(0, 0.15));
        Assert.True(LureRule.RocketChance(3, 0.15) < LureRule.Chance(SeekerKind.Heat, 3, 1, true, PerFlare, PerChaff, Late));
    }

    [Fact]
    public void TheHitFactorIsWhatALureLeaves()
    {
        Assert.Equal(0.25, LureRule.HitFactor(0.75), 9);
        Assert.Equal(1.0, LureRule.HitFactor(-1.0));
        Assert.Equal(0.0, LureRule.HitFactor(2.0));
    }
}

using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

public class CombatExtendedRuleTests
{
    [Fact]
    public void WithoutCombatExtendedTheVehicleFrameworkWeightStands() =>
        Assert.Equal(0.3, CombatExtendedRules.HitWeight(0.3, double.NaN, ceActive: false));

    [Fact]
    public void UnderCombatExtendedARarelyHitPartGetsALargeWeight()
    {
        // CE sorts by a random draw times the weight, smallest first: a part meant to be hit rarely needs a large weight.
        Assert.Equal(1 / 0.3, CombatExtendedRules.HitWeight(0.3, double.NaN, ceActive: true), 6);
        Assert.Equal(5, CombatExtendedRules.HitWeight(0.2, 5, ceActive: true));
        Assert.Equal(0.2, CombatExtendedRules.HitWeight(0.2, 5, ceActive: false));
    }

    [Theory]
    [InlineData(0.02)]
    [InlineData(0.05)]
    [InlineData(0.1)]
    [InlineData(0.15)]
    public void ASmallBayIsHitLessThanAnOrdinaryPartUnderBoth(double weight)
    {
        // 4 Dec 2026: radio bays were given 2 under CE by hand, so they were hit before almost every other part inside.
        Assert.True(CombatExtendedRules.HitWeight(weight, double.NaN, ceActive: false) < CombatExtendedRules.HitWeight(0.3, double.NaN, ceActive: false));
        Assert.True(CombatExtendedRules.HitWeight(weight, double.NaN, ceActive: true) > CombatExtendedRules.HitWeight(0.3, double.NaN, ceActive: true));
    }

    [Fact]
    public void BlastPenetrationFollowsTheScaleInUse()
    {
        Assert.Equal(0.9f, CombatExtendedRules.BlastPenetrationForDamage(60, ceActive: false), 3);
        Assert.Equal(60f * 62f / 156f, CombatExtendedRules.BlastPenetrationForDamage(60, ceActive: true), 3);
        Assert.True(CombatExtendedRules.BlastPenetrationForDamage(60, ceActive: true) > 20f, "about 24 MPa, enough to matter to armour");
    }
}

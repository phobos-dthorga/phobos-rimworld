using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Tests;

/// <summary>What landing with no engine on open land costs (Framework 0.979.0; docs/development/airmanship.md, the owner's answer am-rough-ground).</summary>
public class RoughGroundRuleTests
{
    static double Rough(int hills, double marsh = 0, double trees = 0, bool road = false, bool rotors = false) =>
        RoughGroundRule.Rough(new LandUnder(hills, marsh, trees, road), rotors);

    [Fact]
    public void FlatOpenLandCostsOnlyTheLandingGear()
    {
        // Desert and grassland: a tree here and there.
        double rough = Rough(1, trees: 0.007);
        Assert.InRange(rough, 0, RoughGroundRule.Smooth);
        Assert.Equal(0, RoughGroundRule.PartShare(rough));
        Assert.Equal(0, RoughGroundRule.CrewHarm(rough));
        Assert.InRange(RoughGroundRule.GearShare(rough), 0.04, 0.06);
    }

    [Fact]
    public void RougherLandCostsMoreEachStepOfTheWay()
    {
        double[] ways = { Rough(1), Rough(2), Rough(3), Rough(3, trees: 0.065), Rough(4), Rough(4, trees: 0.1) };
        for (int i = 1; i < ways.Length; i++)
        {
            Assert.True(ways[i] > ways[i - 1]);
            Assert.True(RoughGroundRule.PartShare(ways[i]) > RoughGroundRule.PartShare(ways[i - 1]));
        }
        Assert.InRange(ways[^1], 0.8, 1);
        Assert.InRange(RoughGroundRule.PartShare(ways[^1]), 0.2, 0.3);
    }

    [Fact]
    public void MarshAndForestCountOnFlatLandToo()
    {
        Assert.InRange(Rough(1, trees: 0.065), 0.3, 0.35);
        Assert.InRange(Rough(1, marsh: 1), 0.34, 0.36);
        // A forest thicker than thick is no worse, and one feature never makes another's smaller.
        Assert.Equal(Rough(1, trees: 0.1), Rough(1, trees: 0.4));
        Assert.True(Rough(1, marsh: 1, trees: 0.4) > Rough(1, trees: 0.4));
    }

    [Fact]
    public void ARoadAndRotorsEachHalveIt()
    {
        Assert.Equal(Rough(3) / 2, Rough(3, road: true), 9);
        Assert.Equal(Rough(3) / 2, Rough(3, rotors: true), 9);
        Assert.Equal(Rough(3) / 4, Rough(3, road: true, rotors: true), 9);
    }

    [Fact]
    public void ATownIsAsGoodAsFlat() => Assert.Equal(0, RoughGroundRule.Rough(LandUnder.Cleared, rotors: false));
}

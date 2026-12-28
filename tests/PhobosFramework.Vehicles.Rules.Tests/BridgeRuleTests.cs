using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The bridges between rooms (docs/development/rooms-that-close.md, RL12, RL13, RL15): stowing while shut, and the feeder's pour.</summary>
public class BridgeRuleTests
{
    // The generator hall's inside as its Def writes it since Framework 0.733.0: one stores rack beside the way out.
    static readonly string[] Hall = { "WW.W.W", "......", "......", "ER...." };

    [Fact]
    public void ARackReadsAsStores()
    {
        CabinPlan plan = CabinLayoutRule.Parse(Hall);
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(CabinCell.Stores, plan.Cells[1, 0]);
        Assert.Equal(1, CabinLayoutRule.Count(plan, CabinCell.Stores));
    }

    [Fact]
    public void ARackHoldsNobodysPlace() => Assert.Equal(0, CabinLayoutRule.Places(CabinLayoutRule.Parse(Hall)));

    [Fact]
    public void ARackHoldsThreeStacksAsAShelfCellDoes() => Assert.Equal(3, BridgeRule.StowLimit(1, 3));

    [Fact]
    public void NoRackHoldsNothingShut()
    {
        Assert.Equal(0, BridgeRule.StowLimit(0, 3));
        Assert.False(BridgeRule.MayStow(0, 3, 0, mergesWhole: true));
    }

    [Fact]
    public void AFullRackTakesOnlyWhatMergesIntoAStack()
    {
        Assert.Equal(0, BridgeRule.StacksFree(1, 3, 3));
        Assert.False(BridgeRule.MayStow(1, 3, 3, mergesWhole: false));
        Assert.True(BridgeRule.MayStow(1, 3, 3, mergesWhole: true));
    }

    [Fact]
    public void FreeStacksAreNeverBelowNone() => Assert.Equal(0, BridgeRule.StacksFree(1, 3, 5));

    [Fact]
    public void AFeederPoursWhatTheTankWantsUpToWhatIsHeld()
    {
        Assert.Equal(30, BridgeRule.FeedCount(30, 75));
        Assert.Equal(20, BridgeRule.FeedCount(30, 20));
        Assert.Equal(0, BridgeRule.FeedCount(0, 75));
        Assert.Equal(0, BridgeRule.FeedCount(30, 0));
    }

    [Fact]
    public void AFeederObeysThePlayersRefuelSwitch()
    {
        Assert.True(BridgeRule.ShouldFeed(allowsAutoRefuel: true, full: false));
        Assert.False(BridgeRule.ShouldFeed(allowsAutoRefuel: false, full: false));
        Assert.False(BridgeRule.ShouldFeed(allowsAutoRefuel: true, full: true));
    }
}

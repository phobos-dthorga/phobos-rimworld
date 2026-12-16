using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Walk-in machines (docs/development/walk-in-machines.md, WR1, WR10, WR16): work points in a plan, the team inside, the noise.</summary>
public class WalkInRuleTests
{
    // The generator hall's inside, as its Def writes it (6 by 4: two engine flank points, the alternator's end, the switch panel).
    static readonly string[] Hall = { "WW.W.W", "......", "......", "ER...." };

    [Fact]
    public void AWorkPointReadsAsOne()
    {
        CabinPlan plan = CabinLayoutRule.Parse(Hall);
        Assert.True(plan.Valid, string.Join("; ", plan.Problems));
        Assert.Equal(CabinCell.WorkPoint, plan.Cells[0, 3]);
        Assert.Equal(4, CabinLayoutRule.Count(plan, CabinCell.WorkPoint));
    }

    [Fact]
    public void AWorkPointHoldsNobodysPlace() => Assert.Equal(0, CabinLayoutRule.Places(CabinLayoutRule.Parse(Hall)));

    [Fact]
    public void TheHallTakesFourHands() => Assert.Equal(4, WalkInRule.Hands(CabinLayoutRule.Parse(Hall), 24));

    [Fact]
    public void HandsAreNeverMoreThanTheMachinesSizeAllows() => Assert.Equal(ManyHandsRule.Large, WalkInRule.Hands(7, 54));

    [Fact]
    public void HandsAreNeverMoreThanItsWorkPoints() => Assert.Equal(2, WalkInRule.Hands(2, 54));

    [Fact]
    public void AnInsideWithNoWorkPointStillTakesOne() => Assert.Equal(1, WalkInRule.Hands(0, 24));

    [Fact]
    public void InsideARunningHallIsDeafening()
    {
        Assert.Equal(100, WalkInRule.HeardInside(100, 1), 6);
        Assert.True(LoudnessRule.Deafening(WalkInRule.HeardInside(100, 1)));
    }

    [Fact]
    public void HalfTheHearingHearsItSixDecibelsQuieter() => Assert.Equal(100 - 6.02, WalkInRule.HeardInside(100, 0.5), 1);

    // Who switches it off for a large repair (Framework 0.724.0; card wi-inside-while-running): the player chooses.
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    [InlineData(false, true, true)]
    public void ARepairWaitsForTheSwitchUnlessTheBuildersMayLockItOut(bool switchedOn, bool buildersLockOut, bool may) =>
        Assert.Equal(may, WalkInRule.MayWork(switchedOn, buildersLockOut));

    [Fact]
    public void BuildersLockOutOnlyARunningMachineWithARepairReady()
    {
        Assert.True(WalkInRule.ShouldLockOut(true, true, true));
        Assert.False(WalkInRule.ShouldLockOut(false, true, true));
        Assert.False(WalkInRule.ShouldLockOut(true, false, true));
        Assert.False(WalkInRule.ShouldLockOut(true, true, false));
    }

    [Fact]
    public void OnlyWhatTheBuildersSwitchedOffIsSwitchedBackOn()
    {
        Assert.True(WalkInRule.ShouldSwitchBackOn(true, false));
        Assert.False(WalkInRule.ShouldSwitchBackOn(false, false));
        Assert.False(WalkInRule.ShouldSwitchBackOn(true, true));
    }

    [Fact]
    public void ThePlayersTouchOnTheSwitchEndsTheBuildersLockOut()
    {
        Assert.True(WalkInRule.LockOutStands(true, false));
        Assert.False(WalkInRule.LockOutStands(true, true));
        Assert.False(WalkInRule.LockOutStands(false, false));
    }
}

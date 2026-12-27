using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>A new boat's sea trials (YD9 of docs/development/strategic-submarine-yard.md).</summary>
public class SeaTrialRuleTests
{
    /// <summary>At periscope depth with her plant running, her air good and every budget holding.</summary>
    static readonly TrialLook Good = new(Rung: 1, PlantRuns: true, AirServes: true, WeightAndLevel: true, PowerCovers: true, CoolingHolds: true);

    [Fact]
    public void HoursCountOnlyBelowWithPlantAndAirRunning()
    {
        Assert.Equal(3f, SeaTrialRule.HoursAfter(1f, 2f, Good));
        Assert.Equal(1f, SeaTrialRule.HoursAfter(1f, 2f, Good with { Rung = 0 }));
        Assert.Equal(1f, SeaTrialRule.HoursAfter(1f, 2f, Good with { Rung = -1 }));
        Assert.Equal(1f, SeaTrialRule.HoursAfter(1f, 2f, Good with { PlantRuns = false }));
        Assert.Equal(1f, SeaTrialRule.HoursAfter(1f, 2f, Good with { AirServes = false }));
        // A budget that fails does not stop the clock: only the budgets' own line waits for it.
        Assert.Equal(3f, SeaTrialRule.HoursAfter(1f, 2f, Good with { CoolingHolds = false }));
    }

    [Fact]
    public void HoursStopAtWhatIsAsked() => Assert.Equal(SeaTrialRule.SealedHours, SeaTrialRule.HoursAfter(23f, 5f, Good));

    [Fact]
    public void EveryBudgetMustHoldAtOnceWhileSealed()
    {
        Assert.True(SeaTrialRule.BudgetsHold(Good));
        Assert.False(SeaTrialRule.BudgetsHold(Good with { WeightAndLevel = false }));
        Assert.False(SeaTrialRule.BudgetsHold(Good with { PowerCovers = false }));
        Assert.False(SeaTrialRule.BudgetsHold(Good with { CoolingHolds = false }));
        Assert.False(SeaTrialRule.BudgetsHold(Good with { Rung = 0 }));
    }

    [Fact]
    public void EachRungBelowTheSurfaceIsAskedForOnce()
    {
        Assert.Equal(new[] { 1, 2, 3 }, SeaTrialRule.RungsLeft(4, new int[0]));
        Assert.Equal(new[] { 2 }, SeaTrialRule.RungsLeft(4, new[] { 3, 1, 1 }));
        Assert.Empty(SeaTrialRule.RungsLeft(4, new[] { 1, 2, 3 }));
        // A boat with no ladder is only under or not.
        Assert.Equal(new[] { 1 }, SeaTrialRule.RungsLeft(2, new int[0]));
    }

    [Fact]
    public void TrialsAreDoneOnlyWithAllThree()
    {
        int[] all = { 1, 2, 3 };
        Assert.True(SeaTrialRule.Done(4, all, 24f, true));
        Assert.False(SeaTrialRule.Done(4, new[] { 1, 2 }, 24f, true));
        Assert.False(SeaTrialRule.Done(4, all, 23.9f, true));
        Assert.False(SeaTrialRule.Done(4, all, 24f, false));
    }
}

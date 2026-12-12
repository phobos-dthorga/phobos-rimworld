using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MachineFillRuleTests
{
    // The server rack: 24 slots (2 processors, 2 graphics, 8 memory, 8 storage, 2 network, a supply and a cooler), drawn in 8 units.
    const int RackSlots = 24, RackUnits = 8;

    [Fact]
    public void AnEmptyMachineShowsNothing() => Assert.Equal(0, MachineFillRule.Step(0, RackSlots, RackUnits));

    [Fact]
    public void OnePartAlwaysShows() => Assert.Equal(1, MachineFillRule.Step(1, RackSlots, RackUnits));

    [Fact]
    public void EveryThirdPartAddsAUnitOnTheRack()
    {
        Assert.Equal(1, MachineFillRule.Step(3, RackSlots, RackUnits));
        Assert.Equal(2, MachineFillRule.Step(4, RackSlots, RackUnits));
        Assert.Equal(4, MachineFillRule.Step(12, RackSlots, RackUnits));
        Assert.Equal(7, MachineFillRule.Step(21, RackSlots, RackUnits));
        Assert.Equal(8, MachineFillRule.Step(22, RackSlots, RackUnits));
    }

    [Fact]
    public void AFullMachineShowsEveryUnit() => Assert.Equal(RackUnits, MachineFillRule.Step(RackSlots, RackSlots, RackUnits));

    [Fact]
    public void NoStepsOrNoSlotsShowNothing()
    {
        Assert.Equal(0, MachineFillRule.Step(3, 0, RackUnits));
        Assert.Equal(0, MachineFillRule.Step(3, RackSlots, 0));
    }
}

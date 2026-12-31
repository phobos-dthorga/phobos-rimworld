using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>The dry dock's flooding and draining (Part L of the strategic submarine, YD1 and YD8).</summary>
public class DryDockRuleTests
{
    const int Basin = 11 * 49;

    /// <summary>A finished, empty, powered dock, dry: ready to flood.</summary>
    static DockFacts Ready(int flooded = 0) => new(1500, 1500, PumpsFitted: true, Powered: true, FloorMissing: 0, WallGaps: 0, SeaBeyond: true,
        PersonBelow: false, SinkingThing: false, FloodedCells: flooded, BasinCells: Basin);

    [Fact]
    public void AFinishedEmptyDockMayFloodAndAFullOneMayDrain()
    {
        Assert.Equal(DockRefusal.None, DryDockRule.Flood(Ready()));
        Assert.Equal(DockRefusal.None, DryDockRule.Drain(Ready(Basin)));
        Assert.Equal(DockRefusal.None, DryDockRule.Flood(Ready(100)));
        Assert.Equal(DockRefusal.None, DryDockRule.Drain(Ready(100)));
    }

    [Fact]
    public void AFullDockIsNotFloodedAgainNorADryOneDrained()
    {
        Assert.Equal(DockRefusal.AlreadyDone, DryDockRule.Flood(Ready(Basin)));
        Assert.Equal(DockRefusal.AlreadyDone, DryDockRule.Drain(Ready()));
    }

    [Fact]
    public void FloodingIsRefusedWhileAnyoneOrAnythingThatWouldSinkIsBelow()
    {
        Assert.Equal(DockRefusal.PersonBelow, DryDockRule.Flood(Ready() with { PersonBelow = true }));
        Assert.Equal(DockRefusal.SinkingThing, DryDockRule.Flood(Ready() with { SinkingThing = true }));
        // Someone is named before something: a person below matters more than a crate.
        Assert.Equal(DockRefusal.PersonBelow, DryDockRule.Flood(Ready() with { PersonBelow = true, SinkingThing = true }));
    }

    [Fact]
    public void AHullStillBeingBuiltHoldsTheFloodingAndNeverTheDraining()
    {
        // Her builders are below with her: it is her build that is named.
        Assert.Equal(DockRefusal.HullUnbuilt, DryDockRule.Flood(Ready() with { HullUnbuilt = true, PersonBelow = true }));
        // The dock's own faults still come first.
        Assert.Equal(DockRefusal.WallGaps, DryDockRule.Flood(Ready() with { HullUnbuilt = true, WallGaps = 1 }));
        Assert.Equal(DockRefusal.None, DryDockRule.Drain(Ready(100) with { HullUnbuilt = true }));
    }

    [Fact]
    public void ABrokenGateRefusesBothWays()
    {
        DockFacts broken = Ready() with { GateHitPoints = 700 };
        Assert.Equal(DockRefusal.GateBroken, DryDockRule.Flood(broken));
        Assert.Equal(DockRefusal.GateBroken, DryDockRule.Drain(broken with { FloodedCells = Basin }));
        // Half its strength is still a gate.
        Assert.Equal(DockRefusal.None, DryDockRule.Flood(Ready() with { GateHitPoints = 750 }));
    }

    [Fact]
    public void AnUnfinishedBasinWillNotFlood()
    {
        Assert.Equal(DockRefusal.NoPumps, DryDockRule.Flood(Ready() with { PumpsFitted = false }));
        Assert.Equal(DockRefusal.NoPower, DryDockRule.Flood(Ready() with { Powered = false }));
        Assert.Equal(DockRefusal.FloorMissing, DryDockRule.Flood(Ready() with { FloorMissing = 3 }));
        Assert.Equal(DockRefusal.WallGaps, DryDockRule.Flood(Ready() with { WallGaps = 1 }));
        Assert.Equal(DockRefusal.NoSea, DryDockRule.Flood(Ready() with { SeaBeyond = false }));
    }

    [Fact]
    public void TheGateAndPumpsAreNamedBeforeTheBasinAndTheBasinBeforeWhoIsBelow()
    {
        DockFacts everything = new(100, 1500, false, false, 5, 5, false, true, true, 0, Basin);
        Assert.Equal(DockRefusal.GateBroken, DryDockRule.Flood(everything));
        Assert.Equal(DockRefusal.NoPumps, DryDockRule.Flood(everything with { GateHitPoints = 1500 }));
        Assert.Equal(DockRefusal.FloorMissing, DryDockRule.Flood(Ready() with { FloorMissing = 5, WallGaps = 5, PersonBelow = true }));
    }

    [Fact]
    public void DrainingNeedsOnlyTheGateThePumpsAndPower()
    {
        // A boat lying in the dock, walls and the sea outside do not stop the pumps.
        DockFacts full = Ready(Basin) with { WallGaps = 4, SeaBeyond = false, SinkingThing = true, FloorMissing = 2 };
        Assert.Equal(DockRefusal.None, DryDockRule.Drain(full));
        Assert.Equal(DockRefusal.NoPower, DryDockRule.Drain(full with { Powered = false }));
        Assert.Equal(DockRefusal.NoPumps, DryDockRule.Drain(full with { PumpsFitted = false }));
    }

    [Fact]
    public void StepsCarryThePartOfACellLeftOver()
    {
        float carry = 0f;
        int total = 0;
        // 45 cells an hour, a look every 250 ticks: 4.5 cells a look, so 9 cells every two looks.
        for (int i = 0; i < 10; i++) total += DryDockRule.Step(45f, 250, ref carry);
        Assert.Equal(45, total);
        Assert.Equal(0f, carry, 4);
        Assert.Equal(0, DryDockRule.Step(0f, 250, ref carry));
        Assert.Equal(0, DryDockRule.Step(45f, 0, ref carry));
    }

    [Theory]
    [InlineData(539, 180f, 2.994f)]
    [InlineData(539, 45f, 11.98f)]
    [InlineData(0, 45f, 0f)]
    public void HoursLeftFollowTheRate(int cells, float rate, float hours) => Assert.Equal(hours, DryDockRule.HoursLeft(cells, rate), 2);

    [Fact]
    public void HoursLeftWithStillPumpsAreEndless() => Assert.True(float.IsPositiveInfinity(DryDockRule.HoursLeft(10, 0f)));

    [Fact]
    public void ItFloodsFromTheGateInwardAndDrainsFromTheHead()
    {
        var flood = DryDockRule.FloodOrder(3, 4).ToList();
        var drain = DryDockRule.DrainOrder(3, 4).ToList();
        Assert.Equal(12, flood.Count);
        // Each row from its middle outward, so the water comes in as a tongue and goes out as one.
        Assert.Equal((0, 1), flood[0]);
        Assert.Equal(0, flood[2].row);
        Assert.Equal((3, 2), flood[^1]);
        Assert.Equal((3, 2), drain[0]);
        Assert.Equal((0, 1), drain[^1]);
        Assert.Equal(flood.OrderBy(c => c).ToList(), drain.OrderBy(c => c).ToList());
    }
}

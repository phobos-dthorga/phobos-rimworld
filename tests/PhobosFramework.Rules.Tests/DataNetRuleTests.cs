using System.Collections.Generic;
using System.Linq;

using Phobos.Framework.Computing;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class DataNetRuleTests
{
    static readonly DataNetFigures Figures = DataNetFigures.Cable;

    /// <summary>Cable along the row z = 0, from x = <paramref name="from"/> to <paramref name="to"/>.</summary>
    static HashSet<PipeCell> Row(int from, int to, int z = 0) => Enumerable.Range(from, to - from + 1).Select(x => new PipeCell(x, z)).ToHashSet();

    static DataDevice Machine(int x, int z, bool card = true, double mbit = 1000) => new(new[] { new PipeCell(x, z) }, DataDeviceKind.Machine, card, mbit);
    static DataDevice Switch(int x, int z, bool powered = true) => new(new[] { new PipeCell(x, z) }, DataDeviceKind.Switch, powered, 1000);
    static DataDevice Gateway(int x, int z) => new(new[] { new PipeCell(x, z) }, DataDeviceKind.Gateway, true, 1000);

    [Fact]
    public void CableJoinsTwoMachinesBesideItsEnds()
    {
        var result = DataNetRule.Work(Row(1, 5), new[] { Machine(0, 0), Machine(6, 0) }, Figures);
        Assert.Single(result.Networks);
        Assert.Equal(new[] { 0, 0 }, result.NetworkOf);
        Assert.Equal(2, result.Networks[0].Machines);
        Assert.Equal(1000, result.Networks[0].SlowestMbitPerSecond);
    }

    [Fact]
    public void AMachineStandingOnTheCableTouchesIt()
    {
        var result = DataNetRule.Work(Row(0, 5), new[] { Machine(2, 0), Machine(5, 0) }, Figures);
        Assert.Equal(new[] { 0, 0 }, result.NetworkOf);
    }

    [Fact]
    public void AnyNumberOfThingsShareARunWithNoSwitch()
    {
        var devices = new[] { Machine(0, 1), Machine(3, 1), Machine(6, 1), Gateway(5, -1) };
        var result = DataNetRule.Work(Row(0, 6), devices, Figures);
        Assert.Single(result.Networks);
        Assert.Equal(3, result.Networks[0].Machines);
        Assert.Equal(1, result.Networks[0].Gateways);
        Assert.All(result.Why, why => Assert.Equal(DataDeviceFault.None, why));
    }

    [Fact]
    public void ARunMayBeAnyLength()
    {
        var result = DataNetRule.Work(Row(1, 400), new[] { Machine(0, 0), Machine(401, 0) }, Figures);
        Assert.Single(result.Networks);
        Assert.Equal(400, result.Runs[0].Cells.Count);
    }

    [Fact]
    public void ASwitchBetweenTwoRunsJoinsThemOnlyWithPower()
    {
        // Two runs meet at the switch: x = 0..4 and x = 6..10, the switch at x = 5.
        var cable = Row(0, 4);
        cable.UnionWith(Row(6, 10));
        var powered = DataNetRule.Work(cable, new[] { Machine(0, 1), Machine(10, 1), Switch(5, 0) }, Figures);
        Assert.Single(powered.Networks);
        Assert.Equal(powered.NetworkOf[0], powered.NetworkOf[1]);
        Assert.Equal(1, powered.Networks[0].Switches);

        var off = DataNetRule.Work(cable, new[] { Machine(0, 1), Machine(10, 1), Switch(5, 0, powered: false) }, Figures);
        Assert.Equal(2, off.Networks.Count);
        Assert.NotEqual(off.NetworkOf[0], off.NetworkOf[1]);
        Assert.Equal(DataDeviceFault.SwitchOff, off.Why[2]);
    }

    [Fact]
    public void ASwitchWithoutPowerStopsTheCableLaidBeneathIt()
    {
        var devices = new[] { Machine(0, 1), Machine(10, 1), Switch(5, 0, powered: false) };
        var result = DataNetRule.Work(Row(0, 10), devices, Figures);
        Assert.Equal(2, result.Runs.Count);
        Assert.Equal(2, result.Networks.Count);
        Assert.False(result.RunOf.ContainsKey(new PipeCell(5, 0)));
    }

    [Fact]
    public void ASwitchWithoutPowerBesideARunLeavesItWhole()
    {
        var devices = new[] { Machine(0, 1), Machine(10, 1), Switch(5, 1, powered: false) };
        var result = DataNetRule.Work(Row(0, 10), devices, Figures);
        Assert.Single(result.Networks);
        Assert.Equal(2, result.Networks[0].Machines);
    }

    [Fact]
    public void AThingTouchedOnlyByADeadSwitchSaysSo()
    {
        var result = DataNetRule.Work(Row(5, 5), new[] { Machine(5, 1), Switch(5, 0, powered: false) }, Figures);
        Assert.Equal(DataDeviceFault.SwitchOff, result.Why[0]);
    }

    [Fact]
    public void ComputersSideBySideAreNotJoinedWithNoCable()
    {
        // As two lamps beside each other are not, and so a machine kept off the network stays off it.
        var result = DataNetRule.Work(Row(1, 3), new[] { Machine(4, 0), Machine(5, 0) }, Figures);
        Assert.Equal(DataDeviceFault.None, result.Why[0]);
        Assert.Equal(DataDeviceFault.NoCable, result.Why[1]);
    }

    [Fact]
    public void AComputerWithoutACardLeavesTheCableBeneathItWhole()
    {
        var result = DataNetRule.Work(Row(0, 6), new[] { Machine(0, 1), Machine(3, 0, card: false), Machine(6, 1) }, Figures);
        Assert.Equal(DataDeviceFault.NoCard, result.Why[1]);
        Assert.Equal(result.NetworkOf[0], result.NetworkOf[2]);
    }

    [Fact]
    public void AMachineWithoutACardOrCableIsOnNoNetwork()
    {
        var result = DataNetRule.Work(Row(1, 3), new[] { Machine(0, 0, card: false), Machine(4, 0), Machine(20, 20) }, Figures);
        Assert.Equal(DataDeviceFault.NoCard, result.Why[0]);
        Assert.Equal(DataDeviceFault.NoCable, result.Why[2]);
        // The one left alone on its run is a network of its own: it reaches nothing, and the page says so.
        Assert.Equal(DataDeviceFault.None, result.Why[1]);
        Assert.Equal(-1, result.NetworkOf[0]);
    }

    [Fact]
    public void AWayOutIsCountedOnItsNetwork()
    {
        var result = DataNetRule.Work(Row(1, 3), new[] { Machine(0, 0), Gateway(4, 0) }, Figures);
        Assert.Single(result.Networks);
        Assert.Equal(1, result.Networks[0].Gateways);
    }

    [Fact]
    public void AMachineOfAWorksJoinsByItsCableAloneAndIsNoWayOut()
    {
        var works = new DataDevice(new[] { new PipeCell(4, 0) }, DataDeviceKind.Works, true, 1000);
        var result = DataNetRule.Work(Row(1, 3), new[] { Machine(0, 0), works }, Figures);
        Assert.Equal(1, Assert.Single(result.Networks).Works);
        Assert.Equal(0, result.Networks[0].Gateways);
        Assert.Equal(1, result.Networks[0].Machines);
    }

    [Fact]
    public void TheSlowestHopIsTheSlowestCard()
    {
        var result = DataNetRule.Work(Row(1, 3), new[] { Machine(0, 0, mbit: 100), Machine(4, 0) }, Figures);
        Assert.Equal(100, result.Networks[0].SlowestMbitPerSecond);
    }

    [Fact]
    public void GroupsJoinOnlySideBySide()
    {
        var cells = new HashSet<PipeCell> { new(0, 0), new(1, 0), new(2, 1) };
        (var groups, var of) = CellGroupsRule.Groups(cells);
        Assert.Equal(2, groups.Count);
        Assert.Equal(of[new PipeCell(0, 0)], of[new PipeCell(1, 0)]);
        Assert.NotEqual(of[new PipeCell(0, 0)], of[new PipeCell(2, 1)]);
    }
}

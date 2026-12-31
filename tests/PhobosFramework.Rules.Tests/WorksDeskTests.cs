using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The control desk (docs/development/machines-and-chemistry/running-a-works.md, HM340 to HM343): what a watch-keeper sees coming, and the order a whole works is stopped in.</summary>
public class WorksDeskTests
{
    const double PerHour = 10;

    static readonly List<ReadingStage> Heat = new()
    {
        new ReadingStage { to = 350, label = "cold", level = ReadingLevel.Watch },
        new ReadingStage { from = 350, to = 520, label = "right" },
        new ReadingStage { from = 520, to = 560, label = "hot", level = ReadingLevel.Watch },
        new ReadingStage { from = 560, label = "too hot", level = ReadingLevel.Trouble },
    };

    /// <summary>Two days of a reading, from the figure at each hour ago, oldest first.</summary>
    static HistoryRing Past(Func<double, double> atHoursAgo, double hours = 48)
    {
        var ring = new HistoryRing(480);
        for (int i = (int)(hours * PerHour) - 1; i >= 0; i--) ring.Push((float)atHoursAgo(i / PerHour));
        return ring;
    }

    [Fact]
    public void ASteadyReadingIsNoDrift() => Assert.Null(DriftRule.Of(Past(_ => 450), PerHour, Heat));

    [Fact]
    public void OneThatClimbsIsNamedWithItsHours()
    {
        // Steady at 450, then 5 a degree-hour up for six hours: 480 now, and 520 is eight hours on.
        Drift? drift = DriftRule.Of(Past(ago => 450 + 5 * Math.Max(0, 6 - ago)), PerHour, Heat);
        Assert.NotNull(drift);
        Assert.Equal("hot", Heat[drift!.Value.Stage].label);
        Assert.Equal(8, drift.Value.Hours, 1);
    }

    [Fact]
    public void OneThatFallsIsNamedTheOtherWay()
    {
        Drift? drift = DriftRule.Of(Past(ago => 450 - 10 * Math.Max(0, 5 - ago)), PerHour, Heat);
        Assert.Equal("cold", Heat[drift!.Value.Stage].label);
        Assert.Equal(5, drift.Value.Hours, 1);
    }

    [Fact]
    public void AFurnaceStillWarmingUpIsNotCalledAFault() =>
        // From cold at 100 degrees an hour: it has been in its right heat for under an hour.
        Assert.Null(DriftRule.Of(Past(ago => 420 - 100 * ago, hours: 4), PerHour, Heat));

    [Fact]
    public void OneLevellingOffIsNotFollowedPastWhereItStops() =>
        Assert.Null(DriftRule.Of(Past(ago => ago > 1.5 ? 500 - 10 * (ago - 1.5) : 500, hours: 10), PerHour, Heat));

    [Fact]
    public void AStoreBurntDownAndFilledAgainIsNoDriftUntilItIsLowerThanItHasBeen()
    {
        var wood = new List<ReadingStage> { new() { to = 10, label = "nearly out", level = ReadingLevel.Watch }, new() { from = 10, label = "enough" } };
        // Down by five an hour from 80, filled again every ten hours.
        Assert.Null(DriftRule.Of(Past(ago => 80 - 5 * ((50 - ago) % 10)), PerHour, wood));
        // The last filling never came.
        Drift? drift = DriftRule.Of(Past(ago => ago > 12 ? 80 - 5 * ((52 - ago) % 10) : 80 - 5 * (12 - ago)), PerHour, wood);
        Assert.Equal(2, drift!.Value.Hours, 1);
    }

    [Fact]
    public void ASkilledWatchKeeperSeesFurther()
    {
        Assert.Equal(2, DriftRule.Ahead(0));
        Assert.Equal(12, DriftRule.Ahead(20));
    }

    [Fact]
    public void AWorksIsStoppedFromItsFeedsDownWithTheHotUnitsLast()
    {
        // A cell and a separator feed a converter, which feeds a urea works; a boiler heats both; a holder has no switch.
        var streams = new List<SheetStream> { Stream((0, PortRole.Gives), (2, PortRole.Takes), (5, PortRole.Holds)), Stream((1, PortRole.Gives), (2, PortRole.Takes)), Stream((2, PortRole.Gives), (3, PortRole.Takes)), Stream((4, PortRole.Gives), (2, PortRole.Takes), (3, PortRole.Takes)) };
        List<List<int>> steps = WorksOrderRule.Steps(new OrderTurn?[] { OrderTurn.Cool, OrderTurn.Cool, OrderTurn.Hot, OrderTurn.Hot, OrderTurn.Heats, null }, streams);
        Assert.Equal(new[] { "0 1", "2", "3", "4" }, steps.Select(step => string.Join(" ", step)));
    }

    [Fact]
    public void ARoundOfStreamsStillEnds()
    {
        var streams = new List<SheetStream> { Stream((0, PortRole.Gives), (1, PortRole.Takes)), Stream((1, PortRole.Gives), (0, PortRole.Takes)) };
        List<List<int>> steps = WorksOrderRule.Steps(new OrderTurn?[] { OrderTurn.Cool, OrderTurn.Cool }, streams);
        Assert.Equal(2, steps.Sum(step => step.Count));
    }

    [Fact]
    public void WhatMustNotGoColdIsKeptWarm()
    {
        foreach (string name in new[] { "PhobosPlant_LimeKiln", "PhobosPlant_WorksBoiler", "PhobosPlant_BoilerHouse", "PhobosPlant_UreaWorks", "PhobosPlant_RotaryKiln" })
        {
            PlantSpec plant = ShippedPlants.Plants[name];
            ControlSpec control = plant.controls[WorksOrderRule.Switch(plant)];
            Assert.True(control.options[WorksOrderRule.Stopped(control)].rests, name);
        }
        Assert.Equal(OrderTurn.Heats, WorksOrderRule.Turn(ShippedPlants.Plants["PhobosPlant_WorksBoiler"]));
        Assert.Equal(OrderTurn.Hot, WorksOrderRule.Turn(ShippedPlants.Plants["PhobosPlant_LimeKiln"]));
        Assert.Equal(OrderTurn.Cool, WorksOrderRule.Turn(ShippedPlants.Plants["PhobosPlant_HydrogenCell"]));
    }

    [Fact]
    public void EveryPlantWithASwitchCanBeStoppedAndStartedAgain()
    {
        foreach ((string name, PlantSpec plant) in ShippedPlants.Plants)
        {
            int at = WorksOrderRule.Switch(plant);
            if (at < 0) continue;
            ControlSpec control = plant.controls[at];
            Assert.True(WorksOrderRule.Stands(control.options[WorksOrderRule.Stopped(control)]), name);
            Assert.True(control.options.Exists(option => !WorksOrderRule.Stands(option) && option.needs == ""), name + " could never be started from a desk");
        }
    }

    static SheetStream Stream(params (int unit, PortRole role)[] ends)
    {
        var stream = new SheetStream { Good = "x" };
        foreach ((int unit, PortRole role) in ends) stream.Join(unit, role);
        return stream;
    }
}

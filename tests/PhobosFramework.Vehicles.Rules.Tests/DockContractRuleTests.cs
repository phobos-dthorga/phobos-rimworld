using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>What a dock's and a ship's Defs must say for one to be built in the other (YD32 to YD34, Framework 0.945.0).</summary>
public class DockContractRuleTests
{
    /// <summary>D'thorga Vehicles' own gate: 11 by 2, a basin of 49, hulls of 9 by 45.</summary>
    static readonly DockDef OurDock = new("Dock", HasComp: true, TicksRarely: true, HasFloor: true, Water: "Water", WaterTemporary: true, WaterSailed: true, WaterTakesFloor: false,
        GetsPumps: true, FloodRate: 180f, DrainRate: 45f, HasPlaceWorker: true, BasinWidth: 11, BasinLength: 49, GateDepth: 2, SaidLength: 45, SaidBeam: 9);

    static readonly DockDef SmallDock = OurDock with { Name = "Small", BasinWidth = 5, BasinLength = 10, GateDepth = 1, SaidLength = 0, SaidBeam = 0 };

    /// <summary>A barge of 3 by 7, its Defs leaving out all they may.</summary>
    static readonly DockShipDef Barge = new("Barge", Boat: true, Wide: 3, Long: 7, OnMenu: false, Frame: "BargeFrame", FrameStages: 2, FrameWide: 3, FrameLong: 7, FrameBecomes: null,
        FrameOnMenu: false, SaidAfter: 0, SaidBefore: 0, YardStages: 1, NoDocks: Array.Empty<string>());

    static readonly DockDef[] Both = { OurDock, SmallDock };

    static string Only(List<DockFault> faults) => Assert.Single(faults).Text;

    static void StopsFor(string why, DockShipDef ship)
    {
        DockFault fault = Assert.Single(DockContractRule.Of(ship, Both));
        Assert.Contains(why, fault.Text);
        Assert.True(fault.Stops, fault.Text);
    }

    static void SaysOnly(string why, DockShipDef ship, params DockDef[] docks)
    {
        DockFault fault = Assert.Single(DockContractRule.Of(ship, docks.Length == 0 ? Both : docks));
        Assert.Contains(why, fault.Text);
        Assert.False(fault.Stops, fault.Text);
    }

    [Fact]
    public void DocksAndAShipThatSayAllTheyMustHaveNoFaults()
    {
        Assert.Empty(DockContractRule.Of(OurDock));
        Assert.Empty(DockContractRule.Of(SmallDock));
        Assert.Empty(DockContractRule.Of(Barge, Both));
        // The strategic submarine, as her own Defs give her: every figure written out.
        Assert.Empty(DockContractRule.Of(Barge with { Wide = 9, Long = 45, FrameWide = 9, FrameLong = 45, FrameStages = 4, FrameBecomes = "Barge", SaidAfter = 1, SaidBefore = 4 }, Both));
    }

    [Fact]
    public void ADockTakesWhatItsDefSaysAndNeverMoreThanItsBasinHolds()
    {
        Assert.Equal((45, 9), (OurDock.LongestHull, OurDock.BroadestHull));
        Assert.Equal((9, 5), (SmallDock.LongestHull, SmallDock.BroadestHull));
        Assert.True(SmallDock.Takes(5, 9));
        Assert.False(SmallDock.Takes(5, 10));
        Assert.False(SmallDock.Takes(6, 9));
        // 47 rows lie behind our gate, but the dock says 45.
        Assert.False(OurDock.Takes(9, 46));
        Assert.Equal(47, (OurDock with { SaidLength = 60 }).LongestHull);
        Assert.False(OurDock.Takes(0, 0));
    }

    [Fact]
    public void EachThingADockForgetsIsNamed()
    {
        Assert.Contains("CompProperties_PhobosDryDock", Only(DockContractRule.Of(OurDock with { HasComp = false })));
        Assert.Contains("<tickerType>Rare", Only(DockContractRule.Of(OurDock with { TicksRarely = false })));
        Assert.Contains("floorTerrain", Only(DockContractRule.Of(OurDock with { HasFloor = false })));
        // Without a water there is one fault, not four.
        Assert.Contains("needs a waterTerrain", Only(DockContractRule.Of(OurDock with { Water = null, WaterTemporary = false, WaterSailed = false })));
        Assert.Contains("<temporary>true", Only(DockContractRule.Of(OurDock with { WaterTemporary = false })));
        Assert.Contains("tag Water", Only(DockContractRule.Of(OurDock with { WaterSailed = false })));
        Assert.Contains("destroysFloors", Only(DockContractRule.Of(OurDock with { WaterTakesFloor = true })));
        Assert.Contains("<pumpsBuiltIn>true", Only(DockContractRule.Of(OurDock with { GetsPumps = false })));
        Assert.Contains("above 0", Only(DockContractRule.Of(OurDock with { DrainRate = 0f })));
        Assert.Contains("PlaceWorker_PhobosDryDock", Only(DockContractRule.Of(OurDock with { HasPlaceWorker = false })));
    }

    [Fact]
    public void ADockThatPromisesMoreThanItsBasinHoldsIsTold()
    {
        Assert.Contains("the 47 cells behind its gate", Only(DockContractRule.Of(OurDock with { SaidLength = 48 })));
        Assert.Contains("the basin's 11 cells", Only(DockContractRule.Of(OurDock with { SaidBeam = 12 })));
        Assert.Contains("leaves no room", Only(DockContractRule.Of(OurDock with { BasinLength = 2 })));
    }

    [Fact]
    public void AShipThatWouldGoWrongIsOfferedAtNoDock()
    {
        DockFault none = Assert.Single(DockContractRule.Of(Barge with { Frame = null, FrameStages = -1, FrameWide = 0, FrameLong = 0 }, Both));
        Assert.Contains("names no frame", none.Text);
        Assert.True(none.Stops);
        StopsFor("not built in stages", Barge with { FrameStages = -1 });
        StopsFor("not built in stages", Barge with { FrameStages = 0 });
        StopsFor("becomes OtherShip", Barge with { FrameBecomes = "OtherShip" });
        StopsFor("<vehicleType>Sea", Barge with { Boat = false });
        StopsFor("they must be the same size", Barge with { FrameLong = 8 });
    }

    [Fact]
    public void AHullWrittenSidewaysIsToldToTurn()
    {
        List<DockFault> faults = DockContractRule.Of(Barge with { Wide = 7, Long = 3, FrameWide = 7, FrameLong = 3 }, new[] { OurDock });
        Assert.Contains("as 3 by 7", Assert.Single(faults).Text);
        Assert.True(faults[0].Stops);
    }

    [Fact]
    public void WhatOnlyWarnsLeavesTheShipOffered()
    {
        SaysOnly("which is no dock", Barge with { NoDocks = new[] { "Wall" } });
        SaysOnly("takes a hull of 3 by 60", Barge with { Long = 60, FrameLong = 60 });
        SaysOnly("on the build menu, so it could be set down outside", Barge with { FrameOnMenu = true });
        SaysOnly("can be built whole", Barge with { OnMenu = true });
        SaysOnly("2 stages come after it, and it has 1", Barge with { SaidAfter = 2 });
        SaysOnly("3 stages stood before its own, and its frame has 2", Barge with { SaidBefore = 3 });
    }

    [Fact]
    public void AnExtensionAddedToTheParentsIsTheOneThingSaid()
    {
        // What is read is the parent's, so its own figures are not judged: a gate that wrote its pumps is not told to write them.
        Assert.Contains("PhobosDryDockExtension twice", Only(DockContractRule.Of(OurDock with { Extensions = 2, GetsPumps = false, HasFloor = false })));
        StopsFor("PhobosDockBuiltExtension twice", Barge with { Extensions = 2, FrameBecomes = "OtherShip" });
    }

    [Fact]
    public void AShipWhoseDocksAreNoneIsNotToldThatThereAreNone() =>
        Assert.Contains("which is no dock", Assert.Single(DockContractRule.Of(Barge with { NoDocks = new[] { "Wall" } }, Array.Empty<DockDef>())).Text);

    [Fact]
    public void AShipWithNoDockAtAllIsToldWhereToFindOne()
    {
        DockFault fault = Assert.Single(DockContractRule.Of(Barge, Array.Empty<DockDef>()));
        Assert.Contains("D'thorga Vehicles", fault.Text);
        Assert.False(fault.Stops);
    }

    [Fact]
    public void AFrameNoShipNamesSaysWhichShipShould() => Assert.Contains("Barge does not name it", DockContractRule.Unclaimed("Barge").Text);
}

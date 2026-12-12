using System.Collections.Generic;
using System.Linq;

using Phobos.Framework.Computing;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ComputerPartsRuleTests
{
    // The record's [authored] parts (docs/development/computers-kit.md, CK2 to CK7), as its mock-up holds them.
    static readonly PartFigures FastProcessor = new(PartRole.Processor, 125, WorkPerHour: 250);
    static readonly PartFigures PlainProcessor = new(PartRole.Processor, 65, WorkPerHour: 100);
    static readonly PartFigures GraphicsCard = new(PartRole.Graphics, 250, WideMultiplier: 4);
    static readonly PartFigures Memory8 = new(PartRole.Memory, 3, MemoryGb: 8);
    static readonly PartFigures HardDisk = new(PartRole.Storage, 8, StorageGb: 500, StorageMbPerSecond: 100);
    static readonly PartFigures CableCard = new(PartRole.Network, 5);
    static readonly PartFigures Supply300 = new(PartRole.Supply, 0, SupplyWatts: 300, SupplyEfficiency: 0.80);
    static readonly PartFigures Supply600 = new(PartRole.Supply, 0, SupplyWatts: 600, SupplyEfficiency: 0.85);
    static readonly PartFigures StockFan = new(PartRole.Cooler, 0, CoolerCPerWatt: 0.12);

    static List<FittedPart> ExampleDesktop() =>
        new[] { FastProcessor, GraphicsCard, Memory8, Memory8, HardDisk, CableCard, Supply600, StockFan }.Select(p => new FittedPart(p)).ToList();

    [Fact]
    public void TheExampleDesktopSumsAsTheRecordSays()
    {
        var sums = ComputerPartsRule.Sum(ExampleDesktop());
        Assert.Equal(ComputerFault.None, sums.Fault);
        Assert.Equal(394, sums.BusyWatts, 6);
        Assert.Equal(250, sums.WorkPerHour, 6);
        Assert.Equal(4, sums.WideMultiplier, 6);
        Assert.Equal(1000, sums.WideWorkPerHour, 6);
        Assert.Equal(16, sums.MemoryGb, 6);
        Assert.Equal(500, sums.StorageGb, 6);
        Assert.Equal(600, sums.SupplyWatts, 6);
        Assert.Equal(0.85, sums.SupplyEfficiency, 6);
        Assert.Equal(0.12, sums.CoolerCPerWatt, 6);
        // Idle, every part draws a third.
        Assert.Equal(394.0 / 3, sums.IdleWatts, 6);
        Assert.Equal(394.0 / 3 + (394 - 394.0 / 3) / 2, ComputerPartsRule.DrawAt(sums, 0.5), 6);
    }

    [Fact]
    public void NoGraphicsLeavesWideWorkAtItsPlainSpeedAndTwoCardsAdd()
    {
        var plain = ComputerPartsRule.Sum(new[] { PlainProcessor, Supply300, StockFan }.Select(p => new FittedPart(p)).ToList());
        Assert.Equal(1, plain.WideMultiplier, 6);
        var two = ComputerPartsRule.Sum(new[] { FastProcessor, GraphicsCard, GraphicsCard, Supply600, StockFan }.Select(p => new FittedPart(p)).ToList());
        Assert.Equal(8, two.WideMultiplier, 6);
    }

    [Fact]
    public void AMachineSaysWhatItLacks()
    {
        Assert.Equal(ComputerFault.NoSupply, ComputerPartsRule.Sum(new[] { new FittedPart(FastProcessor), new FittedPart(StockFan) }).Fault);
        Assert.Equal(ComputerFault.NoCooler, ComputerPartsRule.Sum(new[] { new FittedPart(FastProcessor), new FittedPart(Supply300) }).Fault);
        Assert.Equal(ComputerFault.NoProcessor, ComputerPartsRule.Sum(new[] { new FittedPart(Supply300), new FittedPart(StockFan) }).Fault);
        var tooMuch = new[] { FastProcessor, GraphicsCard, Supply300, StockFan }.Select(p => new FittedPart(p)).ToList();
        Assert.Equal(ComputerFault.SupplyTooSmall, ComputerPartsRule.Sum(tooMuch).Fault);
    }

    [Fact]
    public void AWornPartGivesItsShareAndAFailedOneNothing()
    {
        var parts = ExampleDesktop();
        parts[0] = new FittedPart(FastProcessor, 0.75 /* a slowing part's share: its stage's Effect_PartWorking in PhobosComputing_Computer */);
        var slowed = ComputerPartsRule.Sum(parts);
        Assert.Equal(250 * 0.75, slowed.WorkPerHour, 6);
        Assert.Equal(394, slowed.BusyWatts, 6);

        parts[0] = new FittedPart(FastProcessor, 0);
        var failed = ComputerPartsRule.Sum(parts);
        Assert.Equal(ComputerFault.NoProcessor, failed.Fault);
        Assert.Equal(394 - 125, failed.BusyWatts, 6);
    }

    [Fact]
    public void ADesktopTakesOneProcessorAndTheSupplyRefusesWhatItCannotCarry()
    {
        var slots = ChassisSlots.Desktop;
        var fitted = new List<PartFigures> { FastProcessor, Supply300 };
        Assert.Equal(FitAnswer.NoFreeSlot, ComputerPartsRule.Fit(slots, fitted, PlainProcessor));
        Assert.Equal(FitAnswer.Fits, ComputerPartsRule.Fit(slots, fitted, Memory8));
        // 125 W and 250 W are more than 300 W gives: the graphics card is refused before it is fitted.
        Assert.Equal(FitAnswer.SupplyTooSmall, ComputerPartsRule.Fit(slots, fitted, GraphicsCard));
        // With no supply yet any part fits; the small supply that comes last is refused for the parts already in.
        var noSupply = new List<PartFigures> { FastProcessor, GraphicsCard, Memory8, Memory8, HardDisk, CableCard };
        Assert.Equal(FitAnswer.SupplyTooSmallForParts, ComputerPartsRule.Fit(slots, noSupply, Supply300));
        Assert.Equal(FitAnswer.Fits, ComputerPartsRule.Fit(slots, noSupply, Supply600));
        Assert.Equal(FitAnswer.NoFreeSlot, ComputerPartsRule.Fit(slots, new List<PartFigures> { Supply600 }, Supply600));
    }

    [Fact]
    public void TheRecordsChassisHaveTheirSlots()
    {
        Assert.Equal(1, ChassisSlots.Desktop.For(PartRole.Processor));
        Assert.Equal(2, ChassisSlots.Desktop.For(PartRole.Storage));
        Assert.Equal(8, ChassisSlots.ServerRack.For(PartRole.Memory));
        Assert.Equal(2, ChassisSlots.ServerRack.For(PartRole.Network));
        Assert.Equal(1, ChassisSlots.ServerRack.For(PartRole.Supply));
        Assert.Equal(1, ChassisSlots.ServerRack.For(PartRole.Cooler));
    }

    // The persona core analyst (Framework 0.653.0): a mind part [authored], ten times on work a mind helps, at 300 W.
    static readonly PartFigures PersonaCore = new(PartRole.Mind, 300, MindMultiplier: 10);

    [Fact]
    public void A_mind_part_sums_its_multiplier_and_none_leaves_it_whole()
    {
        var without = ComputerPartsRule.Sum(ExampleDesktop());
        Assert.False(without.HasMind);
        Assert.Equal(1, without.MindMultiplier, 9);
        var parts = ExampleDesktop();
        parts.Add(new FittedPart(PersonaCore));
        var with = ComputerPartsRule.Sum(parts);
        Assert.True(with.HasMind);
        Assert.Equal(10, with.MindMultiplier, 9);
        Assert.Equal(694, with.BusyWatts, 6);
        // A failed mind gives and draws nothing.
        parts[^1] = new FittedPart(PersonaCore, 0);
        Assert.False(ComputerPartsRule.Sum(parts).HasMind);
    }

    [Fact]
    public void A_desktop_takes_no_mind_and_a_rack_one()
    {
        Assert.Equal(0, ChassisSlots.Desktop.For(PartRole.Mind));
        var rack = ChassisSlots.ServerRack with { Minds = 1 };
        Assert.Equal(FitAnswer.NoFreeSlot, ComputerPartsRule.Fit(ChassisSlots.Desktop, new List<PartFigures>(), PersonaCore));
        Assert.Equal(FitAnswer.Fits, ComputerPartsRule.Fit(rack, new List<PartFigures>(), PersonaCore));
        Assert.Equal(FitAnswer.NoFreeSlot, ComputerPartsRule.Fit(rack, new List<PartFigures> { PersonaCore }, PersonaCore));
    }
}

using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Coastal trade by sea, the living economy's ST2 and ST3 (docs/development/living-economy-next.md).</summary>
public class SeaTradeRuleTests
{
    static readonly EconomyFigures F = new();

    static EconomyPlace Town(int id) => new() { key = "t" + id };

    [Fact]
    public void ShipsBetweenPortsMakePartnersBySea()
    {
        EconomyPlace a = Town(1), b = Town(2);
        EconomyPlace.Partnered(a, 1, b, 2, 150, bySea: true);
        Assert.Equal(150, a.now.trade);
        Assert.Equal(150, b.now.trade);
        Assert.Equal(150, a.now.bySea);
        Assert.Equal(150, a.partners[2]);
        Assert.Equal(150, b.partners[1]);
        Assert.Contains(2, a.seaPartners);
        Assert.Contains(1, b.seaPartners);
        Assert.Equal(1.0, a.now.SeaShare, 5);
    }

    [Fact]
    public void RoadPartiesMakePartnersAsBefore()
    {
        EconomyPlace a = Town(1), b = Town(2);
        EconomyPlace.Partnered(a, 1, b, 2, 150, bySea: false);
        Assert.Equal(150, a.partners[2]);
        Assert.Empty(a.seaPartners);
        Assert.Equal(0, a.now.bySea);
        // Nothing comes of nothing.
        EconomyPlace.Partnered(a, 1, b, 2, 0, bySea: true);
        Assert.Empty(a.seaPartners);
    }

    [Fact]
    public void TheSpillFollowsTheSeaRoute()
    {
        EconomyPlace port = Town(1), across = Town(2);
        for (int i = 0; i < 4; i++)
        {
            EconomyPlace.Partnered(port, 1, across, 2, 150, bySea: true);
            port.Turn(50, F, new Dictionary<int, double>());
        }
        // A hard quadrum at the port: half its people's output lost to a hit.
        EconomyPlace.Partnered(port, 1, across, 2, 150, bySea: true);
        port.now.hits = 10;
        var spill = new Dictionary<int, double>();
        port.Turn(50, F, spill);
        Assert.True(spill[2] < 0, "the port's hard times reach its partner across the water");
        Assert.Contains(2, port.seaPartners);
    }

    [Fact]
    public void ASeaPartnerIsForgottenWithThePartner()
    {
        EconomyPlace port = Town(1), across = Town(2);
        EconomyPlace.Partnered(port, 1, across, 2, 1, bySea: true);
        // 1 silver halves to 0.5, then below it: the partner goes, and so does its mark.
        port.Turn(50, F, new Dictionary<int, double>());
        port.Turn(50, F, new Dictionary<int, double>());
        Assert.False(port.partners.ContainsKey(2));
        Assert.Empty(port.seaPartners);
    }

    [Fact]
    public void ATripTheSeaTurnedBackCostsItsPort()
    {
        Assert.Equal(75, EconomyRule.StormLoss(1, F), 5);
        Assert.Equal(0, EconomyRule.StormLoss(-2, F));
        EconomyPlace calm = Town(1), stormy = Town(2);
        calm.now.trade = stormy.now.trade = 1000;
        stormy.now.stormbound = 2;
        double a = calm.Turn(50, F, new Dictionary<int, double>());
        double b = stormy.Turn(50, F, new Dictionary<int, double>());
        Assert.Equal(150, a - b, 5);
        // Cleared at the turn.
        Assert.Equal(0, stormy.now.stormbound);
    }

    [Fact]
    public void AWaitInPortCostsByItsHoursAndNeverMoreThanATurnBack()
    {
        // The owner's card of 14 Dec 2026, "A wait costs by the hours held": a share of her cargo a day, by the hour, capped at a trip turned back.
        Assert.Equal(0, EconomyRule.HeldLoss(0, 150, F));
        Assert.Equal(F.seaHeldDayShare * 150, EconomyRule.HeldLoss(24, 150, F), 5);
        Assert.Equal(F.seaHeldDayShare * 150 / 4, EconomyRule.HeldLoss(6, 150, F), 5);
        Assert.Equal(F.seaTurnedBackShare * 150, EconomyRule.HeldLoss(24 * 1000, 150, F), 5);
        Assert.True(EconomyRule.HeldLoss(48, 150, F) < EconomyRule.StormLoss(1, F));
        Assert.Equal(0, EconomyRule.HeldLoss(-5, 150, F));
    }

    [Fact]
    public void AShipCaughtOutThenLostCostsOnlyWhatIsLeftAboard()
    {
        // The owner's card bh-caught-then-founder, 14 Dec 2026: caught out, then foundering, takes the three quarters still aboard, not 125%.
        Assert.Equal(150, EconomyRule.LeftAboard(150, false, F), 5);
        Assert.Equal(150 * (1 - F.seaCaughtOutShare), EconomyRule.LeftAboard(150, true, F), 5);
        Assert.Equal(150, EconomyRule.LeftAboard(150, true, F) + F.seaCaughtOutShare * 150, 5);
        Assert.Equal(0, EconomyRule.LeftAboard(-10, true, F));
    }

    [Fact]
    public void ATurnBackOnAWarningCostsByTheHoursBack()
    {
        // LR66, the owner's card A of 14 Dec 2026, "Cost by hours lost": as a wait, never more than half her cargo (card bh-held-loss-cap).
        Assert.Equal(F.seaHeldDayShare * 150 / 2, EconomyRule.WarnedBackLoss(12, 150, F), 5);
        Assert.Equal(F.seaTurnedBackShare * 150, EconomyRule.WarnedBackLoss(24 * 1000, 150, F), 5);
        Assert.True(EconomyRule.WarnedBackLoss(24, 150, F) < F.seaCaughtOutShare * 150);
    }

    [Fact]
    public void CargoTheSeaCostIsAStormLossAndIsKept()
    {
        // LR52: a voyage caught out costs her port cargo, counted with the turned-back trips, kept in the saved line and cleared at the turn.
        EconomyPlace calm = Town(1), caught = Town(2);
        calm.now.trade = caught.now.trade = 1000;
        caught.now.seaLost = 40;
        Assert.Equal(40, caught.now.StormLoss(F), 5);
        Assert.Equal(40, EconomyPlace.Parse(caught.ToLine())!.now.seaLost, 5);
        Assert.Equal(0, EconomyPlace.Parse(calm.ToLine())!.now.seaLost);
        double a = calm.Turn(50, F, new Dictionary<int, double>());
        double b = caught.Turn(50, F, new Dictionary<int, double>());
        Assert.Equal(40, a - b, 5);
        Assert.Equal(0, caught.now.seaLost);
    }

    [Fact]
    public void StormsNameTheQuadrumWhenTheirsIsTheLargestChange()
    {
        var q = new EconomyQuadrum { stormbound = 4, supplied = 100, spill = -50, tradeChange = -200 };
        Assert.Equal(EconomyCause.Stormbound, EconomyRule.MainCause(q, 1000, 900, F));
        // Supplies larger than the storms' loss name the quadrum instead.
        q.supplied = 400;
        Assert.Equal(EconomyCause.Supplied, EconomyRule.MainCause(q, 1000, 900, F));
        // Too small against the output to name anything.
        var small = new EconomyQuadrum { stormbound = 1 };
        Assert.Equal(EconomyCause.None, EconomyRule.MainCause(small, 10000, 10000, F));
        // A hit still outweighs them.
        var hit = new EconomyQuadrum { stormbound = 4, hits = 1 };
        Assert.Equal(EconomyCause.Hit, EconomyRule.MainCause(hit, 1000, 900, F));
    }

    [Fact]
    public void SeaFiguresAreSavedAndReadBack()
    {
        EconomyPlace port = Town(1), across = Town(2);
        EconomyPlace.Partnered(port, 1, across, 2, 150, bySea: true);
        port.now.stormbound = 3;
        port.Close(500, EconomyCause.Stormbound, 40, F);
        EconomyPlace back = EconomyPlace.Parse(port.ToLine())!;
        Assert.Equal(150, back.now.bySea);
        Assert.Equal(3, back.now.stormbound);
        Assert.Contains(2, back.seaPartners);
        Assert.Equal(EconomyCause.Stormbound, back.causes[^1]);
        // A line from before sea trade loads with none.
        string older = string.Join("|", port.ToLine().Split('|')[..15]);
        EconomyPlace old = EconomyPlace.Parse(older)!;
        Assert.Equal(0, old.now.bySea);
        Assert.Empty(old.seaPartners);
        // A cause past the last known is held to it (since Framework 0.783.0, plenty from deals: world industry slice 2, piece 6).
        Assert.Equal(EconomyCause.GoodsPlenty, EconomyPlace.Parse("t1|0;0;0|100|99")!.causes[0]);
    }
}

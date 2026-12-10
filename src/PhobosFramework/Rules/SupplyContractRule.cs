using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a town asks the colony for after a hard quadrum (CC1), by what the goods do, never by their names.</summary>
public enum SupplyNeed
{
    /// <summary>For the hurt: after strikes from the air, a nuclear strike, people lost, or days at war.</summary>
    Medicine,
    /// <summary>For mortar and rebuilding: after strikes from the air or a nuclear strike.</summary>
    Lime,
    /// <summary>For the next harvest: after a poor one.</summary>
    Fertiliser,
    /// <summary>For a town at war: a war good, so supplying one side costs goodwill with its enemy (CC5, the owner's answer).</summary>
    Fuel,
}

/// <summary>
/// Supply contracts, game-free (docs/development/living-economy-next.md, CC1 to CC5; the owner's answers of 10 Dec 2026). <b>No dice</b>: a town's needs come
/// from its measured quadrum (<see cref="EconomyQuadrum"/>: hits, a nuclear strike, people lost, war days and its harvest share), each a worth in silver;
/// the largest over <see cref="EconomyFigures.supplyLeast"/> is what it asks for. Its price is the worth by the town's hardship, held to a band. What the
/// colony delivers under a contract helps the town recover: a share of it counts in its next output, named as the cause <see cref="EconomyCause.Supplied"/>.
/// </summary>
public static class SupplyContractRule
{
    /// <summary>Whether a need is a war good: supplying it to one side of a war costs goodwill with the other (CC5).</summary>
    public static bool WarGood(SupplyNeed need) => need == SupplyNeed.Fuel;

    /// <summary>A town's needs from a closed quadrum, each a worth in silver (CC1). <paramref name="people"/> sizes the harvest's need.</summary>
    public static Dictionary<SupplyNeed, double> Needs(EconomyQuadrum q, float harvestShare, int people, EconomyFigures f)
    {
        var needs = new Dictionary<SupplyNeed, double>();
        double medicine = q.hits * f.supplyMedicinePerHit + q.peopleLost * f.supplyMedicinePerPersonLost + q.warDays * f.supplyMedicinePerWarDay + (q.nuclear ? f.supplyNuclear : 0);
        double lime = q.hits * f.supplyLimePerHit + (q.nuclear ? f.supplyNuclear : 0);
        // A poor harvest: what the shortfall below the cause's line cost its people, a share of it asked for as fertiliser.
        double shortfall = q.days > 0 ? Math.Max(0.0, 1.0 - f.causeHarvest - harvestShare) : 0;
        double fertiliser = shortfall * Math.Max(0, people) * f.harvestPerPerson * f.supplyFertiliserShare;
        double fuel = q.warDays * f.supplyFuelPerWarDay;
        if (medicine > 0) needs[SupplyNeed.Medicine] = medicine;
        if (lime > 0) needs[SupplyNeed.Lime] = lime;
        if (fertiliser > 0) needs[SupplyNeed.Fertiliser] = fertiliser;
        if (fuel > 0) needs[SupplyNeed.Fuel] = fuel;
        return needs;
    }

    /// <summary>The need a town asks for: the largest at or over the least worth, held to the most one ask may be; null for none.</summary>
    public static (SupplyNeed Need, double Worth)? Ask(Dictionary<SupplyNeed, double> needs, EconomyFigures f)
    {
        (SupplyNeed Need, double Worth)? best = null;
        foreach (KeyValuePair<SupplyNeed, double> need in needs)
            if (need.Value >= f.supplyLeast && (best == null || need.Value > best.Value.Worth)) best = (need.Key, need.Value);
        return best is { } ask ? (ask.Need, Math.Min(ask.Worth, Math.Max(f.supplyLeast, f.supplyMost))) : null;
    }

    /// <summary>What a town pays for an ask's worth (CC2): the worth by its hardship (1 in ordinary times), held to the band.</summary>
    public static double Price(double worth, float hardship, EconomyFigures f) =>
        Math.Max(0.0, worth) * Math.Clamp(float.IsNaN(hardship) ? 1f : hardship, f.supplyPriceLeast, f.supplyPriceMost);

    /// <summary>What is still owed when an ask is met: its price less what the town already paid for the same goods in trade, never below nought.</summary>
    public static double StillOwed(double price, double paidInTrade) => Math.Max(0.0, price - Math.Max(0.0, paidInTrade));

    /// <summary>The silver a delivery adds to the town's next output as recovery (CC4): a share of what came, never more than the ask's worth.</summary>
    public static double Recovery(double delivered, double worth, EconomyFigures f) => Math.Min(Math.Max(0.0, delivered), Math.Max(0.0, worth)) * Math.Max(0f, f.supplyRecovery);
}

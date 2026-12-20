using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The kinds of goods a ship's hold is reckoned in (living region LR47), the kinds the economy's prices by goods kind (EC8) will name.</summary>
public enum CargoKind
{
    Food,
    Raw,
    Made,
    Medicine,
    Weapons,
}

/// <summary>What a ship carries, in silver by kind: figures only, until somebody meets her and her goods are made from them.</summary>
public sealed class CargoManifest
{
    public static readonly int Kinds = Enum.GetValues(typeof(CargoKind)).Length;

    readonly double[] silver = new double[Kinds];

    public double this[CargoKind kind]
    {
        get => silver[(int)kind];
        set => silver[(int)kind] = Math.Max(0.0, double.IsNaN(value) ? 0.0 : value);
    }

    public double Total => silver.Sum();

    public bool Empty => Total < 1.0;

    /// <summary>The figures as a list, by kind in order, for saving.</summary>
    public List<double> ToList() => silver.ToList();

    /// <summary>Back from a saved list; kinds a list lacks are nothing, so an older save loads.</summary>
    public static CargoManifest FromList(IReadOnlyList<double>? values)
    {
        var manifest = new CargoManifest();
        if (values == null) return manifest;
        for (int i = 0; i < Math.Min(values.Count, Kinds); i++) manifest[(CargoKind)i] = values[i];
        return manifest;
    }
}

/// <summary>
/// Real cargo, game-free (Framework 0.652.0; docs/development/living-region.md, section I, LR47 to LR49; the owner's cards of 13 Dec 2026: figures
/// made into goods at a meeting, the port of call by need alone, hardship before prices). <b>No randomness</b>: what a ship loads comes from her
/// port's own state, and where she sails from who needs it. Every figure is the agent's proposal [A], for the owner to revise.
/// </summary>
public static class CargoRule
{
    /// <summary>The mix of an ordinary port's hold, by kind [A]: food, raw goods, made goods, medicine, weapons.</summary>
    public static readonly double[] OrdinaryMix = { 0.35, 0.25, 0.25, 0.05, 0.10 };

    /// <summary>How much more or less a port loads for each part of its gap from trend [A]: a tenth below trend loads a fifth less.</summary>
    public const double LoadPerGap = 2.0;

    /// <summary>The least and most a hold is, as a share of an ordinary arrival's silver [A].</summary>
    public const double LeastLoad = 0.25, MostLoad = 2.0;

    /// <summary>The most a good harvest raises the food in a hold, as a share of the ordinary [A].</summary>
    public const double MostFoodShare = 2.0;

    /// <summary>
    /// What a ship loads at her port (LR47): an ordinary arrival's silver (<paramref name="arrivalSilver"/>), more in good times and less in hard ones
    /// by the port's gap from trend, in the ordinary mix; its food by the port's last harvest share (<paramref name="harvestShare"/>; 1 is ordinary, a
    /// negative share is none measured), since a port whose harvest failed has little food to spare.
    /// </summary>
    public static CargoManifest Load(double arrivalSilver, double gap, float harvestShare) => Load(arrivalSilver, gap, harvestShare, null);

    /// <summary>
    /// As the other <c>Load</c>, in <paramref name="mix"/>'s mix where it has one (world industry slice 2, piece 4; the owner's card <c>wi2-ship-holds</c>):
    /// her port's spare by family, summed by each family's ship kind (<see cref="GoodsManifestRule.ToCargo"/>), in place of the ordinary mix. How much
    /// she loads is still the port's gap's, so the sea's costs to her port keep their size. Her food is still weighed by the harvest, the one thing the
    /// family sums do not see, since they make a town's goods from its output [A].
    /// </summary>
    public static CargoManifest Load(double arrivalSilver, double gap, float harvestShare, CargoManifest? mix)
    {
        double total = Math.Max(0.0, arrivalSilver) * Math.Clamp(1.0 + (double.IsNaN(gap) ? 0.0 : gap) * LoadPerGap, LeastLoad, MostLoad);
        double food = harvestShare < 0f || float.IsNaN(harvestShare) ? 1.0 : Math.Clamp(harvestShare, 0.0, MostFoodShare);
        double[] weights = mix is { Empty: false } given ? given.ToList().ToArray() : OrdinaryMix.ToArray();
        weights[(int)CargoKind.Food] *= food;
        double sum = weights.Sum();
        var manifest = new CargoManifest();
        if (sum <= 0.0) return manifest;
        for (int i = 0; i < weights.Length; i++) manifest[(CargoKind)i] = total * weights[i] / sum;
        return manifest;
    }

    /// <summary>A port's want of food: the share its last harvest fell short of the ordinary, 0 to 1; none for a harvest not measured.</summary>
    public static double FoodNeed(float harvestShare) => harvestShare < 0f || float.IsNaN(harvestShare) ? 0.0 : Math.Clamp(1.0 - harvestShare, 0.0, 1.0);

    /// <summary>
    /// How much a port needs a hold (LR48): its food by its want of food, and all of it by how far its hardship is above ordinary (1 is ordinary,
    /// the loans' figure, EC3). Nought for a port in ordinary times with a good harvest.
    /// </summary>
    public static double Need(CargoManifest cargo, double foodNeed, float hardship) =>
        cargo[CargoKind.Food] * Math.Clamp(foodNeed, 0.0, 1.0) + cargo.Total * Math.Max(0.0, float.IsNaN(hardship) ? 0.0 : hardship - 1.0);

    /// <summary>A port a ship could sail for, as <see cref="Order"/> weighs it.</summary>
    public readonly record struct PortOfCall(int Id, double Need, double TradeWithHer, float Tiles);

    /// <summary>
    /// The ports in the order she would choose them (LR48): the one that needs her most first; where none needs her, the one her port has traded
    /// with least lately, so trade spreads; then the nearest; then by id, so the same facts always give the same port.
    /// </summary>
    public static List<PortOfCall> Order(IEnumerable<PortOfCall> ports) => ports
        .OrderByDescending(static p => p.Need > 0.0 ? p.Need : 0.0)
        .ThenBy(static p => p.TradeWithHer)
        .ThenBy(static p => p.Tiles)
        .ThenBy(static p => p.Id)
        .ToList();

    /// <summary>
    /// What food landed at a port adds to its next output as recovery (LR49): the share <see cref="EconomyFigures.seaFoodRecovery"/> of what came,
    /// never more than its harvest fell short in silver (its people, the harvest's worth to each, and its want of food). Nothing at a port whose
    /// harvest was ordinary: there it is trade only, counted as every arrival is.
    /// </summary>
    public static double FoodRecovery(double food, float harvestShare, int people, EconomyFigures f)
    {
        double shortfall = Math.Max(0, people) * Math.Max(0f, f.harvestPerPerson) * FoodNeed(harvestShare);
        return Math.Min(Math.Max(0.0, food), shortfall) * Math.Max(0f, f.seaFoodRecovery);
    }
}

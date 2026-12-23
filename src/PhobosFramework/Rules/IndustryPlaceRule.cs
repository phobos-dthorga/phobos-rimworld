using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// A family a kind of place may work for, and the ground it wants (Framework 0.866.0): each yield by its name, with how much that yield counts. Rock gives
/// stone everywhere, so a mine's stone counts for less than its ore, and ore wins wherever there is a fair amount of it.
/// </summary>
/// <param name="MetalsShare">The share of its smoke that is metals, which never fade, while it works for this family (the owner, card wi4-smoke-fades: a
/// tenth for a mine that digs metal, so not for one that digs stone).</param>
public sealed record PlaceWant(string Family, IReadOnlyDictionary<string, double> Yields, double MetalsShare = 0.0);

/// <summary>A kind of place as the game-free rules know it (world industry IN24): what it works for, how long its ground lasts, and its smoke.</summary>
public sealed class PlaceKindFigures
{
    public string Key = "";
    public IReadOnlyList<PlaceWant> Wants = Array.Empty<PlaceWant>();
    /// <summary>The most of its town's output it moves into its family, on the best ground, new and at full work.</summary>
    public double MovesMost = 0.08;
    /// <summary>How many years its ground lasts, on the barest and on the richest (the owner, IN29: a mine 5 to 15); 0 for a kind that never runs out.</summary>
    public double LeastYears, MostYears;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work; 0 for none.</summary>
    public double Smoke;
}

/// <summary>The places' figures (world industry IN24, IN29, IN42). Every one is the agent's proposal [A], for the owner to revise and the replay to tune.</summary>
public sealed class IndustryPlaceFigures
{
    /// <summary>How far from its town a place may stand, in tiles, and what each tile takes off its score.</summary>
    public int farthest = 12;
    public double tileStep = 0.02;
    /// <summary>The least the ground must give, as the kind counts it, for a place to be worth opening there.</summary>
    public double leastGround = 0.3;
    /// <summary>The most of a town's output all its places move together. Halls keep a cap of their own, for they add work and places do not.</summary>
    public double movedMost = 0.15;
    /// <summary>What a place still gives in the last year of its ground, as a share of what it gave in the first.</summary>
    public double lastYear = 0.75;
    /// <summary>How many quadrums before its end a place's town is warned (the owner, IN29: "a year ahead").</summary>
    public int warnQuadrums = 4;
    /// <summary>The share of a place's smoke that falls on its own tile when the wind can carry the rest to a neighbour.</summary>
    public double smokeStays = 0.5;
    /// <summary>The part of our soot on a tile that is gone each quadrum; metals never go by themselves.</summary>
    public double sootFades = 0.05;
    /// <summary>What a clean-up takes of both.</summary>
    public double cleanUpTakes = 0.5;
    /// <summary>
    /// How thick a biome's trees, and the plants grazing animals eat, must stand to count as a full share of forest and of grassland, in the game's own
    /// plant density (Framework 0.867.0). The game's boreal forest has 0.11 of trees and its temperate forest 0.07; its grasslands have 1 of grazing.
    /// </summary>
    public double fullForest = 0.1, fullGrazing = 0.6;
}

/// <summary>A tile a town might open a place on. Every tile given is the town's own land; who holds what is the game side's to know.</summary>
/// <param name="Tile">The tile's number, which settles a tie.</param>
/// <param name="Distance">How many tiles from the town.</param>
/// <param name="Yields">What its ground gives, yield name to share (0 to about 1), or null where its sheet is not worked out yet.</param>
/// <param name="Taken">Whether something already stands there.</param>
public sealed record PlaceTile(int Tile, int Distance, IReadOnlyDictionary<string, double>? Yields, bool Taken = false);

/// <summary>Why a town has, or has not, a tile for a kind of place: the first that holds.</summary>
public enum PlaceSiting
{
    Found,
    /// <summary>It holds no land within reach.</summary>
    NoLand,
    /// <summary>None of its land known so far will do, and some of it is not known yet: look again later.</summary>
    NotKnownYet,
    /// <summary>Its good ground all has something on it.</summary>
    AllTaken,
    /// <summary>None of its land gives enough of what the kind wants.</summary>
    NoGround,
    /// <summary>There is ground, but nobody is short of what it would give, or it lies too far off to be worth it.</summary>
    NotWorthIt,
}

/// <summary>The best tile for a kind of place (-1 for none), the family it would work for there, its ground as the kind counts it, and its score.</summary>
public readonly record struct PlaceSite(PlaceSiting Why, int Tile, string Family, double Ground, double Score);

/// <summary>What a place would move of its town's output into a family, in silver a quadrum (<see cref="IndustryPlaceRule.Gives"/>).</summary>
public readonly record struct PlaceGift(string Family, double Silver);

/// <summary>A town's makes once its places have moved their part, and how much each place really moved, in the order given.</summary>
public sealed record PlacesMoved(double[] Makes, double[] Moved);

/// <summary>Our own smoke on one tile, as parts of the tile's pollution: the soot, which fades, and the metals, which stay.</summary>
public readonly record struct PlaceSmoke(double Soot, double Metals)
{
    public double All => Soot + Metals;
}

/// <summary>
/// Mines, farms, mills and salvage yards on the world map (Framework 0.866.0; IN24, IN25, IN29 and IN42 in docs/development/world-industry.md, piece 1 of
/// docs/development/world-industry-slice-4.md): where one may stand, what it gives, how its ground runs down and where its smoke goes. Game-free, with
/// tests, and no dice. <b>A place moves part of its town's output into its family and never adds to it</b> (the owner, card wi4-output), so the world
/// holds no silver it did not make.
/// </summary>
public static class IndustryPlaceRule
{
    public const int QuadrumsPerYear = 4;

    /// <summary>The two yields the ground sheet does not have, which come from a tile's biome (<see cref="Yields"/>). A kind's Def names them so.</summary>
    public const string ForestYield = "Forest", GrasslandYield = "Grassland";

    /// <summary>
    /// What a tile's ground gives a place, by name: its ground sheet's yields, and its biome's forest and grassland (Framework 0.867.0). Grassland is what
    /// grazes where no trees stand, so thick forest is no pasture.
    /// </summary>
    /// <param name="trees">How thick the biome's trees stand, in the game's plant density.</param>
    /// <param name="grazing">How thick its other plants that animals eat stand.</param>
    public static Dictionary<string, double> Yields(IEnumerable<GroundYield> sheet, double trees, double grazing, IndustryPlaceFigures f)
    {
        var yields = new Dictionary<string, double>(StringComparer.Ordinal);
        void Give(string name, double share)
        {
            if (share > 0.0 && (!yields.TryGetValue(name, out double had) || share > had)) yields[name] = share;
        }
        foreach (GroundYield one in sheet) Give(one.Yield, Share(one.Share));
        double forest = Full(trees, f.fullForest);
        Give(ForestYield, forest);
        Give(GrasslandYield, Full(grazing, f.fullGrazing) * (1.0 - forest));
        return yields;
    }

    static double Full(double density, double full) => full > 0.0 ? Share(Clean(density) / full) : 0.0;

    /// <summary>
    /// The best of a town's tiles for a kind of place. A tile's score is its ground, times how short the family is, less a step for each tile from the town;
    /// a tie falls to the lower tile number.
    /// </summary>
    /// <param name="shortOf">How short somebody is of each family, 0 to 1; a family not named counts 0. Null weighs every family in full.</param>
    public static PlaceSite Site(PlaceKindFigures kind, IEnumerable<PlaceTile> land, IndustryPlaceFigures f, IReadOnlyDictionary<string, double>? shortOf = null)
    {
        bool any = false, unknown = false, good = false, free = false;
        var best = new PlaceSite(PlaceSiting.NoLand, -1, "", 0.0, 0.0);
        foreach (PlaceTile tile in land)
        {
            if (tile.Distance > f.farthest) continue;
            any = true;
            if (tile.Yields == null)
            {
                unknown |= !tile.Taken;
                continue;
            }
            foreach (PlaceWant want in kind.Wants)
            {
                double ground = Ground(want, tile.Yields);
                if (ground <= 0.0 || ground < f.leastGround) continue;
                good = true;
                if (tile.Taken) continue;
                free = true;
                double lack = shortOf == null ? 1.0 : shortOf.TryGetValue(want.Family, out double s) ? Share(s) : 0.0;
                double score = ground * lack - Clean(f.tileStep) * Math.Max(0, tile.Distance);
                if (score <= 0.0 || score < best.Score || (score == best.Score && tile.Tile >= best.Tile)) continue;
                best = new PlaceSite(PlaceSiting.Found, tile.Tile, want.Family, ground, score);
            }
        }
        if (best.Tile >= 0) return best;
        return best with { Why = !any ? PlaceSiting.NoLand : unknown ? PlaceSiting.NotKnownYet : free ? PlaceSiting.NotWorthIt : good ? PlaceSiting.AllTaken : PlaceSiting.NoGround };
    }

    /// <summary>What a tile's ground gives of a want, 0 to 1: the best of its yields, each by how much the kind counts it.</summary>
    public static double Ground(PlaceWant want, IReadOnlyDictionary<string, double> yields)
    {
        double best = 0.0;
        foreach (KeyValuePair<string, double> wanted in want.Yields)
            if (yields.TryGetValue(wanted.Key, out double share)) best = Math.Max(best, Share(share) * Share(wanted.Value));
        return best;
    }

    /// <summary>
    /// What a place would move of its town's output in a quadrum, in silver: the kind's most, by its ground, by how deep it is (<see cref="Depth"/>) and by
    /// how far it is open (<paramref name="open"/>: 0 while being built or shut, 1 at full work).
    /// </summary>
    public static double Gives(PlaceKindFigures kind, double ground, double townOutput, double depth, double open) =>
        Clean(townOutput) * Share(kind.MovesMost) * Share(ground) * Share(depth) * Share(open);

    /// <summary>
    /// A town's output with its places' part moved. What they take comes only from what the town can spare: past what its people need
    /// (<paramref name="basket"/>) and what it has promised others (<paramref name="promised"/>), and never from a family another of its places works for. All
    /// together move at most <see cref="IndustryPlaceFigures.movedMost"/> of the output; where there is too little to spare, each moves less in proportion.
    /// The sum is the same before and after.
    /// </summary>
    public static PlacesMoved Move(IReadOnlyList<double> makes, IReadOnlyList<double> basket, IReadOnlyList<double>? promised, IReadOnlyList<PlaceGift> places,
        IReadOnlyList<GoodsFamilyFigures> families, IndustryPlaceFigures f)
    {
        int n = families.Count;
        var made = new double[n];
        for (int i = 0; i < n; i++) made[i] = At(makes, i);
        var moved = new double[places.Count];
        var into = new int[places.Count];
        var fed = new bool[n];
        double asked = 0.0;
        for (int p = 0; p < places.Count; p++)
        {
            into[p] = IndexOf(families, places[p].Family);
            if (into[p] < 0) continue;
            fed[into[p]] = true;
            asked += Clean(places[p].Silver);
        }
        var spare = new double[n];
        for (int i = 0; i < n; i++) spare[i] = fed[i] ? 0.0 : Math.Max(0.0, made[i] - At(basket, i) - At(promised, i));
        double free = spare.Sum(), all = Math.Min(asked, Math.Min(free, Share(f.movedMost) * made.Sum()));
        if (all <= 0.0) return new PlacesMoved(made, moved);
        for (int i = 0; i < n; i++) made[i] -= all * spare[i] / free;
        for (int p = 0; p < places.Count; p++)
        {
            if (into[p] < 0) continue;
            moved[p] = all * Clean(places[p].Silver) / asked;
            made[into[p]] += moved[p];
        }
        return new PlacesMoved(made, moved);
    }

    /// <summary>How many quadrums of work a place's ground holds, fixed when it is founded: more on richer ground. 0 for a kind that never runs out.</summary>
    public static int Deposit(PlaceKindFigures kind, double ground)
    {
        double least = Clean(kind.LeastYears), most = Math.Max(least, Clean(kind.MostYears));
        return most <= 0.0 ? 0 : Math.Max(1, (int)Math.Round((least + (most - least) * Share(ground)) * QuadrumsPerYear, MidpointRounding.AwayFromZero));
    }

    /// <summary>What a place gives for how deep it is: all in its first year, a little less each year, <see cref="IndustryPlaceFigures.lastYear"/> in its last, and nothing once worked out.</summary>
    public static double Depth(int deposit, int worked, IndustryPlaceFigures f)
    {
        if (deposit <= 0) return 1.0;
        if (worked >= deposit) return 0.0;
        int last = (deposit - 1) / QuadrumsPerYear;
        return last == 0 ? 1.0 : 1.0 - (1.0 - Share(f.lastYear)) * (Math.Max(0, worked) / QuadrumsPerYear) / last;
    }

    /// <summary>Whether a place is near enough its end that its town is told.</summary>
    public static bool Warns(int deposit, int worked, IndustryPlaceFigures f) => deposit > 0 && worked >= deposit - f.warnQuadrums;

    /// <summary>Whether a place's ground is worked out.</summary>
    public static bool WorkedOut(int deposit, int worked) => deposit > 0 && worked >= deposit;

    /// <summary>
    /// Where a place's smoke falls: the part on its own tile, and each neighbour's, by how far downwind it lies. Nothing goes upwind or straight across. With
    /// no wind known (<paramref name="windFrom"/> null) or no neighbour downwind, it all stays. The parts always add up to <paramref name="smoke"/>.
    /// </summary>
    /// <param name="bearings">The bearing to each neighbouring tile, degrees clockwise from north. Give the sea's too: smoke blown out to sea is gone, not kept.</param>
    public static (double Own, double[] Neighbours) Drift(double smoke, double? windFrom, IReadOnlyList<double> bearings, IndustryPlaceFigures f)
    {
        smoke = Clean(smoke);
        var parts = new double[bearings.Count];
        if (windFrom is not { } from || double.IsNaN(from) || double.IsInfinity(from)) return (smoke, parts);
        for (int i = 0; i < parts.Length; i++)
        {
            double down = Clean(PrevailingWindRule.Downwind(bearings[i], from));
            // A right angle's cosine is not quite 0 in a computer's sums.
            parts[i] = down < 1e-6 ? 0.0 : down;
        }
        double sum = parts.Sum();
        if (sum <= 0.0) return (smoke, parts);
        double own = smoke * Share(f.smokeStays), carried = smoke - own;
        for (int i = 0; i < parts.Length; i++) parts[i] = carried * parts[i] / sum;
        return (own, parts);
    }

    /// <summary>A quadrum on a tile: some of the soot there fades, then the new smoke falls, <paramref name="metalsShare"/> of it as metals.</summary>
    public static PlaceSmoke Turn(PlaceSmoke on, double falls, double metalsShare, IndustryPlaceFigures f)
    {
        double metals = Clean(falls) * Share(metalsShare);
        return new PlaceSmoke(Clean(on.Soot) * (1.0 - Share(f.sootFades)) + Clean(falls) - metals, Clean(on.Metals) + metals);
    }

    /// <summary>
    /// Our smoke on a tile held to what the tile has: where somebody cleaned it below what we put there, soot and metals drop in proportion, so our own
    /// fading never cleans what is not ours.
    /// </summary>
    public static PlaceSmoke Held(PlaceSmoke on, double tilePollution)
    {
        double all = on.All, now = Clean(tilePollution);
        return all <= now || all <= 0.0 ? on : new PlaceSmoke(on.Soot * now / all, on.Metals * now / all);
    }

    /// <summary>A town's clean-up: it takes the same part of the soot and the metals, and is the only thing that shifts the metals.</summary>
    public static PlaceSmoke CleanUp(PlaceSmoke on, IndustryPlaceFigures f)
    {
        double left = 1.0 - Share(f.cleanUpTakes);
        return new PlaceSmoke(on.Soot * left, on.Metals * left);
    }

    static double At(IReadOnlyList<double>? list, int i) => list != null && i < list.Count ? Clean(list[i]) : 0.0;

    static int IndexOf(IReadOnlyList<GoodsFamilyFigures> families, string key)
    {
        for (int i = 0; i < families.Count; i++)
            if (families[i].Key == key) return i;
        return -1;
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);

    static double Share(double value) => Math.Min(1.0, Clean(value));
}

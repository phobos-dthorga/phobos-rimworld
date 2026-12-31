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
    /// <summary>What a clean-up takes of both, and the share of its harvest a town must lose to our smoke on its tile before it thinks of one.</summary>
    public double cleanUpTakes = 0.5, cleanUpAt = 0.1;
    /// <summary>How many times the light smoke halls and places give with the setting "Halls and places pollute" at "As the game's machines".</summary>
    public double smokeAsMachines = 4.0;
    /// <summary>
    /// How thick a biome's trees, and the plants grazing animals eat, must stand to count as a full share of forest and of grassland, in the game's own
    /// plant density (Framework 0.867.0). The game's boreal forest has 0.11 of trees and its temperate forest 0.07; its grasslands have 1 of grazing.
    /// </summary>
    public double fullForest = 0.1, fullGrazing = 0.6;
    /// <summary>
    /// The cap (Framework 0.868.0; the owner, cards wi4-cap-full and wi4-near-share): the share of the world's places kept for towns near a colony, and how
    /// many tiles off a town still counts as near.
    /// </summary>
    public double nearShare = 0.25;
    public int nearTiles = 75;
    /// <summary>How much more a new place must be worth than the weakest standing for that one to make way: a quarter more.</summary>
    public double betterBy = 0.25;
    /// <summary>The most places that make way for better ones in one quadrum, so the world's places change slowly.</summary>
    public int closingsAQuadrum = 2;
    /// <summary>
    /// The most of the cap one kind may hold (Framework 0.875.0). Good fields are far commoner than ore or a mill's river, so without it nearly every
    /// place in the world was a farm (the replay of 23 Dec 2026: 35 of 40). 1 sets no limit.
    /// </summary>
    public double kindShare = 0.3;
    /// <summary>The most places one town may have (Framework 0.875.0): two at their most already move all that <see cref="movedMost"/> lets a town's places move.</summary>
    public int mostATown = 2;
    /// <summary>How much of what a town buys in by its deals counts as a want its own place would answer, as for halls (<see cref="HallFigures.boughtIn"/>).</summary>
    public double boughtIn = 1.0;
    /// <summary>
    /// A place is of no use in a quadrum when it moved less than this share of what it could, its town having nobody to spare, or when less than this share of
    /// what it gave was used or sold (Framework 0.909.0); after <see cref="closeAfter"/> such quadrums running, its town closes it.
    /// </summary>
    public double closeMoved = 0.25, closeUsed = 0.25;
    public int closeAfter = 6;
    /// <summary>
    /// What a place sells to a caravan (Framework 0.913.0): goods worth this share of what it gave its town last quadrum, up to a most in silver, of so many
    /// kinds at once, made again after so many days, as the game's towns make theirs.
    /// </summary>
    public double stockShare = 1.0, stockMost = 2000.0;
    public int stockKinds = 4;
    public double stockDays = 30.0;
    /// <summary>What a caravan gets by stripping a place the day its people left, as a share of the silver it cost to open; it falls to nothing by the day it is gone.</summary>
    public double stripShare = 0.3;
    /// <summary>What a place its people have just left counts for as ground that gives salvage, for a town that takes such places over; it falls the same way.</summary>
    public double leftSalvage = 0.6;
}

/// <summary>A place standing, as the cap weighs it: its tile, whether its town is near a colony, what it is worth now, whether nobody works it, and its
/// kind's key.</summary>
public readonly record struct PlaceStanding(int Tile, bool Near, double Score, bool Abandoned, string Kind = "");

/// <summary>Whether the world has room for one more place (<see cref="IndustryPlaceRule.Room"/>).</summary>
public enum PlaceRoom
{
    /// <summary>There is room.</summary>
    Free,
    /// <summary>The cap is reached, and the weakest place closes for it.</summary>
    MakesWay,
    /// <summary>The cap is reached, and it is not a quarter better than the weakest standing.</summary>
    NotBetter,
    /// <summary>The cap is reached, and enough places have made way this quadrum.</summary>
    ClosedEnough,
    /// <summary>No place of its part may stand at all: the cap is 0, or all of it is kept for towns near a colony.</summary>
    None,
}

/// <summary>The cap's answer, and the tile of the place that makes way (-1 for none).</summary>
public readonly record struct PlaceRoomFor(PlaceRoom Room, int Closes);

/// <summary>
/// A place as others ask for it (Framework 0.868.0; the contract is <c>IndustryPlaces</c>): its kind, where it stands, the family it works for, its ground as
/// its kind counts it, its deposit and how much of it is worked, and how far it is open (0 while it is being built, shut or abandoned; 1 at full work).
/// </summary>
public sealed record PlaceAt(PlaceKindFigures Kind, int Tile, string Family, double Ground, int Deposit, int Worked, double Open);

/// <summary>A tile a town might open a place on. Every tile given is the town's own land; who holds what is the game side's to know.</summary>
/// <param name="Tile">The tile's number, which settles a tie.</param>
/// <param name="Distance">How many tiles from the town.</param>
/// <param name="Yields">What its ground gives, yield name to share (0 to about 1), or null where its sheet is not worked out yet.</param>
/// <param name="Taken">Whether something already stands there.</param>
/// <param name="Rough">Whether its yields are the near-enough ones (<see cref="GroundSheetRule.Rough"/>), its sheet not worked out yet.</param>
public sealed record PlaceTile(int Tile, int Distance, IReadOnlyDictionary<string, double>? Yields, bool Taken = false, bool Rough = false);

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

/// <summary>
/// The best tile for a kind of place (-1 for none), the family it would work for there, its ground as the kind counts it, its score, and whether that goes
/// by rough yields: then its sheet is worked out before anything is opened there.
/// </summary>
public readonly record struct PlaceSite(PlaceSiting Why, int Tile, string Family, double Ground, double Score, bool Rough = false);

/// <summary>
/// How much a place working for a family would be worth to a town (<see cref="IndustryPlaceRule.LackOf"/>), 0 to 1, and the trading partner that wants it
/// most, "" where the town's own people do.
/// </summary>
public readonly record struct PlaceLack(double Share, string Buyer);

/// <summary>What becomes of a place when whose land is whose is worked out again (<see cref="IndustryPlaceRule.LandUnder"/>). A shut place's reason is saved by
/// these names: never rename one.</summary>
public enum PlaceLand
{
    /// <summary>Its town's people hold the land: it stays its town's, and is open.</summary>
    Kept,
    /// <summary>Another people holds the land now, or its own town is gone: it goes to the town whose land it is.</summary>
    Passes,
    /// <summary>The land is held against its owner: shut until the peace.</summary>
    Held,
    /// <summary>Nobody holds the land now: shut until somebody does.</summary>
    Nobodys,
    /// <summary>The land is the colony's own now: shut while it is.</summary>
    Colonys,
}

/// <summary>
/// A town's land looked over for a place of one kind, a tile at a time (Framework 0.875.0), so a search over hundreds of tiles needs no list of them. The
/// answer is <see cref="IndustryPlaceRule.Site"/>'s, whatever the order.
/// </summary>
public sealed class PlaceSearch
{
    readonly PlaceKindFigures kind;
    readonly IndustryPlaceFigures f;
    readonly IReadOnlyDictionary<string, double>? shortOf;
    bool any, unknown, good, free;
    PlaceSite best = new(PlaceSiting.NoLand, -1, "", 0.0, 0.0);

    /// <param name="shortOf">How short somebody is of each family, 0 to 1; a family not named counts 0. Null weighs every family in full.</param>
    public PlaceSearch(PlaceKindFigures kind, IndustryPlaceFigures f, IReadOnlyDictionary<string, double>? shortOf = null) => (this.kind, this.f, this.shortOf) = (kind, f, shortOf);

    /// <summary>One tile of the town's own land; the parameters are <see cref="PlaceTile"/>'s. The yields are only read, never kept.</summary>
    public void Look(int tile, int distance, IReadOnlyDictionary<string, double>? yields, bool taken = false, bool rough = false)
    {
        if (distance > f.farthest) return;
        any = true;
        if (yields == null)
        {
            unknown |= !taken;
            return;
        }
        foreach (PlaceWant want in kind.Wants)
        {
            double ground = IndustryPlaceRule.Ground(want, yields);
            if (ground <= 0.0 || ground < f.leastGround) continue;
            good = true;
            if (taken) continue;
            free = true;
            double lack = shortOf == null ? 1.0 : shortOf.TryGetValue(want.Family, out double s) ? IndustryPlaceRule.Share(s) : 0.0;
            double score = ground * lack - IndustryPlaceRule.Clean(f.tileStep) * Math.Max(0, distance);
            if (score <= 0.0 || score < best.Score || (score == best.Score && tile >= best.Tile)) continue;
            best = new PlaceSite(PlaceSiting.Found, tile, want.Family, ground, score, rough);
        }
    }

    public PlaceSite Best => best.Tile >= 0 ? best : best with
    {
        Why = !any ? PlaceSiting.NoLand : unknown ? PlaceSiting.NotKnownYet : free ? PlaceSiting.NotWorthIt : good ? PlaceSiting.AllTaken : PlaceSiting.NoGround,
    };
}

/// <summary>What a place would move of its town's output into a family, in silver a quadrum (<see cref="IndustryPlaceRule.Gives"/>).</summary>
public readonly record struct PlaceGift(string Family, double Silver);

/// <summary>A town's makes once its places have moved their part, and how much each place really moved, in the order given.</summary>
public sealed record PlacesMoved(double[] Makes, double[] Moved);

/// <summary>
/// What one place did in a quadrum (Framework 0.907.0): its tile and family, the silver it would have moved with enough to spare, and the silver it moved.
/// </summary>
/// <param name="Used">The share of what it moved that was used at home or sold by the deals in force (0.909.0), once they are delivered.</param>
public readonly record struct PlaceRun(int Tile, string Family, double Asked, double Moved, double Used = 1.0);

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

    /// <summary>The yield of ground with things lying on it to take apart, by the ground sheet's name for it.</summary>
    public const string SalvageYield = "Salvage";

    /// <summary>
    /// What a tile's ground gives a place, by name: its ground sheet's yields, and its biome's forest and grassland (Framework 0.867.0). Grassland is what
    /// grazes where no trees stand, so thick forest is no pasture.
    /// </summary>
    /// <param name="trees">How thick the biome's trees stand, in the game's plant density.</param>
    /// <param name="grazing">How thick its other plants that animals eat stand.</param>
    public static Dictionary<string, double> Yields(IEnumerable<GroundYield> sheet, double trees, double grazing, IndustryPlaceFigures f)
    {
        var yields = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (GroundYield one in sheet) Give(yields, one.Yield, Share(one.Share));
        Grown(yields, trees, grazing, f);
        return yields;
    }

    /// <summary>Adds a biome's forest and grassland to a tile's yields, as <see cref="Yields"/> does.</summary>
    public static void Grown(IDictionary<string, double> yields, double trees, double grazing, IndustryPlaceFigures f)
    {
        double forest = Full(trees, f.fullForest);
        Give(yields, ForestYield, forest);
        Give(yields, GrasslandYield, Full(grazing, f.fullGrazing) * (1.0 - forest));
    }

    static void Give(IDictionary<string, double> yields, string name, double share)
    {
        if (share > 0.0 && (!yields.TryGetValue(name, out double had) || share > had)) yields[name] = share;
    }

    static double Full(double density, double full) => full > 0.0 ? Share(Clean(density) / full) : 0.0;

    /// <summary>
    /// The best of a town's tiles for a kind of place. A tile's score is its ground, times how short the family is, less a step for each tile from the town;
    /// a tie falls to the lower tile number.
    /// </summary>
    /// <param name="shortOf">How short somebody is of each family, 0 to 1; a family not named counts 0. Null weighs every family in full.</param>
    public static PlaceSite Site(PlaceKindFigures kind, IEnumerable<PlaceTile> land, IndustryPlaceFigures f, IReadOnlyDictionary<string, double>? shortOf = null)
    {
        var search = new PlaceSearch(kind, f, shortOf);
        foreach (PlaceTile tile in land) search.Look(tile.Tile, tile.Distance, tile.Yields, tile.Taken, tile.Rough);
        return search.Best;
    }

    /// <summary>
    /// How much a town would gain by a place of a kind working for a family (Framework 0.875.0), 0 to 1: how much of what the place could move at its most
    /// the town and the partners it can reach want (<see cref="HallMarket.Wanted"/>), times how much of it the town has to spare of its other goods, since a
    /// place moves output and adds none.
    /// </summary>
    /// <param name="output">The town's output a quadrum, in silver.</param>
    /// <param name="gave">For a place that stands already, the silver it moved last quadrum (Framework 0.907.0), given back before anything is weighed: the
    /// lack is what there would be without it. Else a place that meets its town's whole want would look worth nothing, and close.</param>
    public static PlaceLack LackOf(string town, PlaceKindFigures kind, string family, double output, HallMarket market, IndustryPlaceFigures f, double gave = 0.0)
    {
        double most = Share(kind.MovesMost) * Clean(output);
        if (most <= 0.0) return new PlaceLack(0.0, "");
        (double wanted, string buyer) = market.Wanted(town, family, Clean(f.boughtIn));
        gave = Clean(gave);
        // What was sold of it counts as its buyers' want already, and what lies unsold nobody wants: only what its own people used is missing.
        double used = Math.Max(0.0, gave - market.Sold(town, family) - market.Free(town, family));
        return new PlaceLack(Share((wanted + used) / most) * Share((market.FreeBut(town, family) + gave) / most), buyer);
    }

    /// <summary>
    /// How short a town and its partners are of each family a kind may work for (<see cref="LackOf"/>), leaving out those one of the town's places works for
    /// already; empty for a town with as many places as it may have.
    /// </summary>
    /// <param name="has">The family of each place the town has.</param>
    public static Dictionary<string, PlaceLack> Lacks(string town, PlaceKindFigures kind, double output, IReadOnlyCollection<string> has, HallMarket market, IndustryPlaceFigures f)
    {
        var lacks = new Dictionary<string, PlaceLack>(StringComparer.Ordinal);
        if (has.Count >= f.mostATown) return lacks;
        foreach (PlaceWant want in kind.Wants)
            if (!has.Contains(want.Family)) lacks[want.Family] = LackOf(town, kind, want.Family, output, market, f);
        return lacks;
    }

    /// <summary>
    /// What becomes of a place for the land under it (Framework 0.875.0; the owner, card wi4-land-lost: it passes to the land's new holder). Asked only once
    /// whose land is whose has been worked out: before that every tile answers "nobody's". Land that passes between two towns of one people moves no place:
    /// the place stays with the town that opened it.
    /// </summary>
    /// <param name="holder">Who holds the tile, by the game's number for a people; <see cref="TerritoryMap.Nobody"/> for nobody.</param>
    /// <param name="occupied">Whether the tile's land is held against its owner until the peace.</param>
    /// <param name="colony">Whether the tile is the colony's own land.</param>
    /// <param name="ownHolder">Who holds the place's own town now; <see cref="TerritoryMap.Nobody"/> where that town is gone.</param>
    public static PlaceLand LandUnder(int holder, bool occupied, bool colony, int ownHolder) =>
        holder == TerritoryMap.Nobody ? PlaceLand.Nobodys : occupied ? PlaceLand.Held : colony ? PlaceLand.Colonys : holder == ownHolder ? PlaceLand.Kept : PlaceLand.Passes;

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
            // One that asks for nothing (shut, or being built) keeps no family from being taken from.
            into[p] = Clean(places[p].Silver) > 0.0 ? IndexOf(families, places[p].Family) : -1;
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

    /// <summary>
    /// A quadrum of a town's places (Framework 0.907.0): what each asks for (<see cref="Gives"/>, at its <see cref="Depth"/>), moved by <see cref="Move"/>.
    /// Answers the town's makes by family and each place's run, in the order given.
    /// </summary>
    public static (double[] Makes, PlaceRun[] Runs) Run(IReadOnlyList<PlaceAt> places, double townOutput, IReadOnlyList<double> makes, IReadOnlyList<double> basket,
        IReadOnlyList<double>? promised, IReadOnlyList<GoodsFamilyFigures> families, IndustryPlaceFigures f)
    {
        PlaceGift[] gifts = places.Select(p => new PlaceGift(p.Family, Gives(p.Kind, p.Ground, townOutput, Depth(p.Deposit, p.Worked, f), p.Open))).ToArray();
        PlacesMoved moved = Move(makes, basket, promised, gifts, families, f);
        return (moved.Makes, places.Select((p, i) => new PlaceRun(p.Tile, p.Family, gifts[i].Silver, moved.Moved[i])).ToArray());
    }

    /// <summary>How many of the world's places are kept for towns near a colony (the owner, card wi4-near-share: 10 of 40, a quarter of whatever the cap is).</summary>
    public static int Kept(int cap, IndustryPlaceFigures f) => cap <= 0 ? 0 : Math.Min(cap, (int)Math.Round(cap * Share(f.nearShare), MidpointRounding.AwayFromZero));

    /// <summary>
    /// What a standing place is worth now, on the scale of <see cref="Site"/>'s score: its ground, by how deep it is (<see cref="Depth"/>) and by how short
    /// its town is of its family (0 to 1).
    /// </summary>
    public static double Standing(double ground, double depth, double lack) => Share(ground) * Share(depth) * Share(lack);

    /// <summary>
    /// Whether one more place may stand (the owner, cards wi4-cap-full and wi4-near-share). <see cref="Kept"/> of the cap is kept for towns near a colony:
    /// far towns share the rest, and a near town may take any free spot. At the cap, the weakest place of the new one's part makes way if the new one is
    /// worth <see cref="IndustryPlaceFigures.betterBy"/> more: an abandoned place first, then the lowest score, then the lower tile. One closes for one, so
    /// places over a lowered cap never grow in number, and none closes but for a better one. A kind that holds its most (<see cref="KindMost"/>) opens
    /// another only in place of the weakest of its own.
    /// </summary>
    /// <param name="near">Whether the new place's town is near a colony.</param>
    /// <param name="score">What the new place is worth (<see cref="PlaceSite.Score"/>).</param>
    /// <param name="closedThisQuadrum">How many places have already made way this quadrum.</param>
    /// <param name="kind">The new place's kind; "" for one no kind's share limits.</param>
    public static PlaceRoomFor Room(int cap, IReadOnlyList<PlaceStanding> standing, bool near, double score, int closedThisQuadrum, IndustryPlaceFigures f, string kind = "")
    {
        if (cap <= 0) return new PlaceRoomFor(PlaceRoom.None, -1);
        int farMost = cap - Kept(cap, f), far = 0, ofKind = 0;
        foreach (PlaceStanding one in standing)
        {
            if (!one.Near) far++;
            if (kind != "" && one.Kind == kind && !one.Abandoned) ofKind++;
        }
        bool kindFull = kind != "" && ofKind >= KindMost(cap, f);
        if (!kindFull && standing.Count < cap && (near || far < farMost)) return new PlaceRoomFor(PlaceRoom.Free, -1);
        if (!near && farMost <= 0) return new PlaceRoomFor(PlaceRoom.None, -1);
        // Whose part gives way: the part that holds more than its share, else the new place's own.
        bool fromFar = near ? far > farMost || far == standing.Count : far >= farMost;
        PlaceStanding? weakest = null;
        foreach (PlaceStanding one in standing)
        {
            // For its own kind's: a far town's may close only a far one, so the spots kept for near towns stay theirs; a near town's may close either.
            if (kindFull ? one.Kind != kind || one.Abandoned || (one.Near && !near) : one.Near == fromFar) continue;
            if (weakest is not { } so || Weaker(one, so)) weakest = one;
        }
        if (weakest is not { } least) return new PlaceRoomFor(kindFull ? PlaceRoom.NotBetter : PlaceRoom.None, -1);
        if (closedThisQuadrum >= f.closingsAQuadrum) return new PlaceRoomFor(PlaceRoom.ClosedEnough, -1);
        double worth = Clean(score), than = Clean(least.Score);
        bool better = least.Abandoned || (worth > than && worth >= than * (1.0 + Clean(f.betterBy)));
        return better ? new PlaceRoomFor(PlaceRoom.MakesWay, least.Tile) : new PlaceRoomFor(PlaceRoom.NotBetter, -1);
    }

    /// <summary>The most places of one kind the cap allows (Framework 0.875.0): at least one, so a small cap still opens every kind.</summary>
    public static int KindMost(int cap, IndustryPlaceFigures f) => cap <= 0 ? 0 : Math.Max(1, (int)Math.Round(cap * Share(f.kindShare), MidpointRounding.AwayFromZero));

    static bool Weaker(PlaceStanding a, PlaceStanding b) =>
        a.Abandoned != b.Abandoned ? a.Abandoned : a.Score != b.Score ? a.Score < b.Score : a.Tile < b.Tile;

    /// <summary>The yield of the ground a want is counted by on a tile: the best, as <see cref="Ground"/> counts it; a tie falls to the name first in order. Null for none.</summary>
    public static string? Leading(PlaceWant want, IReadOnlyDictionary<string, double> yields)
    {
        string? leading = null;
        double best = 0.0;
        foreach (KeyValuePair<string, double> wanted in want.Yields.OrderBy(static one => one.Key, StringComparer.Ordinal))
        {
            if (!yields.TryGetValue(wanted.Key, out double share)) continue;
            double counted = Share(share) * Share(wanted.Value);
            if (counted > best) (leading, best) = (wanted.Key, counted);
        }
        return leading;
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

    // ---- What a caravan may do at one, and what is left of one (Framework 0.913.0; piece 9) ----

    /// <summary>What a place has to sell, in silver, by what it gave its town last quadrum: nothing before its first.</summary>
    public static double StockWorth(double gave, IndustryPlaceFigures f) => Math.Min(Clean(gave) * Clean(f.stockShare), Clean(f.stockMost));

    /// <summary>
    /// How many of each good make up a worth, each good given its part of it by its weight. A good dearer than its part is there once while the worth still
    /// covers it, so what a place has never comes to more than it is worth.
    /// </summary>
    /// <param name="goods">Each good's own worth in silver, and its weight. One worth nothing, or of no weight, counts none.</param>
    public static int[] Counts(double worth, IReadOnlyList<(double Each, double Weight)> goods)
    {
        var counts = new int[goods.Count];
        double weights = 0.0, left = Clean(worth);
        foreach ((double each, double weight) in goods)
            if (each > 0.0) weights += Clean(weight);
        if (weights <= 0.0) return counts;
        double whole = left;
        for (int i = 0; i < goods.Count; i++)
        {
            if (goods[i].Each <= 0.0 || Clean(goods[i].Weight) <= 0.0) continue;
            // A hair over, so a part worth exactly so many of a good is not one short by rounding.
            counts[i] = (int)Math.Min(1_000_000.0, Math.Floor(whole * Clean(goods[i].Weight) / weights / goods[i].Each + 1e-9));
            left -= counts[i] * goods[i].Each;
        }
        for (int i = 0; i < goods.Count; i++)
            if (counts[i] == 0 && goods[i].Each > 0.0 && Clean(goods[i].Weight) > 0.0 && goods[i].Each <= left)
            {
                counts[i] = 1;
                left -= goods[i].Each;
            }
        return counts;
    }

    /// <summary>How much of what was left behind is still there, 1 on the day its people went to 0 on the day the place is gone; 0 once it has been stripped.</summary>
    /// <param name="stood">The years since its people left.</param>
    /// <param name="stands">The years what is left stands before it is gone.</param>
    public static double LeftNow(double stood, double stands, bool stripped) => stripped || stands <= 0.0 ? 0.0 : 1.0 - Share(Math.Max(0.0, stood) / stands);

    /// <summary>What stripping a place gives, in silver's worth of goods.</summary>
    public static double StripWorth(double cost, double left, IndustryPlaceFigures f) => Clean(cost) * Share(f.stripShare) * Share(left);

    /// <summary>A tile's yields with a place left standing on it: as much salvage as is left of it, where the ground itself gives less.</summary>
    public static Dictionary<string, double> WithLeft(IReadOnlyDictionary<string, double> yields, double left, IndustryPlaceFigures f)
    {
        var with = new Dictionary<string, double>(yields, StringComparer.Ordinal);
        Give(with, SalvageYield, Share(f.leftSalvage) * Share(left));
        return with;
    }

    /// <summary>Whether a quadrum's work was of no use to its town: it had nobody to spare for it, or hardly anybody wanted what it gave.</summary>
    public static bool Idle(PlaceRun run, IndustryPlaceFigures f) =>
        run.Asked > 0.0 && (run.Moved < run.Asked * Share(f.closeMoved) || run.Used < Share(f.closeUsed));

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

    /// <summary>
    /// What stays on a source's own tile once its stacks lift part of it off (Framework 0.1046.0, HM416): <paramref name="home"/> of what would have stayed; the rest goes
    /// the way the wind already takes it. In a calm, with nowhere to go, it all stays.
    /// </summary>
    public static (double Own, double[] Neighbours) LiftedOff((double Own, double[] Neighbours) drift, double home)
    {
        double carried = drift.Neighbours.Sum(), own = carried > 0.0 ? drift.Own * Math.Clamp(home, 0.0, 1.0) : drift.Own;
        return (own, drift.Neighbours.Select(part => carried > 0.0 ? part + (drift.Own - own) * part / carried : 0.0).ToArray());
    }

    /// <summary>A quadrum on a tile: some of the soot there fades, then the new smoke falls, <paramref name="metalsShare"/> of it as metals.</summary>
    public static PlaceSmoke Turn(PlaceSmoke on, double falls, double metalsShare, IndustryPlaceFigures f) => Fall(Fade(on, f), falls, metalsShare);

    /// <summary>What is left of our smoke on a tile after a quadrum: part of the soot is gone, and the metals stay.</summary>
    public static PlaceSmoke Fade(PlaceSmoke on, IndustryPlaceFigures f) => new(Clean(on.Soot) * (1.0 - Share(f.sootFades)), Clean(on.Metals));

    /// <summary>New smoke on a tile, <paramref name="metalsShare"/> of it as metals.</summary>
    public static PlaceSmoke Fall(PlaceSmoke on, double falls, double metalsShare)
    {
        double metals = Clean(falls) * Share(metalsShare);
        return new PlaceSmoke(Clean(on.Soot) + Clean(falls) - metals, Clean(on.Metals) + metals);
    }

    /// <summary>
    /// A tile's pollution once our own part of it changes from <paramref name="before"/> to <paramref name="after"/> (Framework 0.912.0). What is not ours is
    /// left as it is. A tile holds no more than 1, so what of ours would not fit is gone. Hold <paramref name="before"/> to the tile first (<see cref="Held"/>).
    /// </summary>
    public static (double Tile, PlaceSmoke Ours) OnTile(double tilePollution, PlaceSmoke before, PlaceSmoke after)
    {
        double others = Math.Min(1.0, Math.Max(0.0, Clean(tilePollution) - before.All));
        PlaceSmoke ours = Held(after, 1.0 - others);
        return (others + ours.All, ours);
    }

    /// <summary>The share of a tile's harvest our smoke on it costs, by the living economy's own rule for pollution.</summary>
    public static double HarvestLost(PlaceSmoke on) => Math.Min(1.0, on.All) * EconomyRule.LostToPollution;

    /// <summary>
    /// The smoke of several works in one place as one: how much, and the share of it that is metals. Each is its smoke at full work, how much of its work it
    /// did (0 to 1) and its own share of metals.
    /// </summary>
    public static (double Smoke, double MetalsShare) Together(IEnumerable<(double Smoke, double Worked, double MetalsShare)> works)
    {
        double all = 0.0, metals = 0.0;
        foreach ((double smoke, double worked, double share) in works)
        {
            double one = Clean(smoke) * Share(worked);
            all += one;
            metals += one * Share(share);
        }
        return (all, all <= 0.0 ? 0.0 : metals / all);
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

    internal static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);

    internal static double Share(double value) => Math.Min(1.0, Clean(value));
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One thing that is so of a town (Radio 0.590.0, RW30): what it is about, how many days ago it was, and what there is to tell of it. With <paramref name="UpTo"/>, it is only known to have been
/// within that many days, since the quadrum's turn.
/// </summary>
public sealed record TownTruth(string Topic, int Days, bool UpTo, Dictionary<string, string> Say, WorldObject? About = null);

/// <summary>
/// What is so of the world's towns now (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW30): read from the living economy, world industry and the colony's own paper, which measure
/// them. The boards' notices and a town's everyday letters both come from here, so neither tells what is not so. <b>Nothing is made up and nothing is drawn for.</b>
/// <para>Cost: made for one look and let go. For each town a few numbers it already keeps; the first town asked about its goods pays for one pass over the world's towns and deals (469 towns by 20
/// families on the owner's game). Nothing is saved and nothing runs by itself.</para>
/// </summary>
public sealed class TownTruths
{
    // What a town can tell of itself. The names are what a Def's topics and its words ask for: never translated, never changed.
    public const string Struck = "struck", Burst = "burst", Owner = "owner", Lost = "lost", Besieged = "besieged", Frost = "frost", Good = "goodfields", Poor = "poorfields", Robbed = "robbed",
        Guests = "guests", Away = "away", Boom = "boom", Hard = "hard", Spare = "spare", Short = "short", Works = "works";

    /// <summary>Every topic that is so of a town only when it is. Any other a Def names is small talk, which claims nothing.</summary>
    public static readonly string[] Topics = { Struck, Burst, Owner, Lost, Besieged, Frost, Good, Poor, Robbed, Guests, Away, Boom, Hard, Spare, Short, Works };

    /// <summary>A frost that took less of the crop than this is no news [A], and fields are judged from this many days of a quadrum on.</summary>
    const double FrostLeast = 0.05;
    const int FieldDays = 5;

    readonly EconomyFigures figures = LivingEconomy.F;
    readonly int today = Gazette.Today, sinceTurn = SinceTurn;
    readonly ILookup<string, GazetteStory> works;
    HallMarket? market;
    bool marketRead;

    public TownTruths() => works = Told(today - TownBoardRule.Hangs).Where(static story => story.Kind is GazetteKind.HallOpened or GazetteKind.HallGrew or GazetteKind.HallClosed)
        .ToLookup(static story => story.Key);

    /// <summary>The whole days gone since the quadrum's turn.</summary>
    public static int SinceTurn => (int)(Find.TickManager.TicksAbs % GenDate.TicksPerQuadrum / GenDate.TicksPerDay);

    /// <summary>What the colony's paper has noted since a day, printed already or not: what happened, dated.</summary>
    internal static IEnumerable<GazetteStory> Told(int from) =>
        GameComponent_PhobosGazette.Current is { } store ? store.notes.Concat(store.issues.Where(issue => issue.toDay > from).SelectMany(static issue => issue.stories)).Where(story => story.Day >= from)
            : Enumerable.Empty<GazetteStory>();

    /// <summary>What is so of a town now, in the order it would tell it: the newest first, and of two as new, the graver.</summary>
    public List<TownTruth> Of(Settlement town)
    {
        var found = new List<TownTruth>();
        void Add(string topic, int days, bool upTo, params (string Name, string Text)[] say) =>
            found.Add(new TownTruth(topic, Math.Max(0, days), upTo, say.ToDictionary(static each => each.Name, static each => each.Text)));

        string key = LivingEconomy.KeyOf(town);
        if (LivingEconomy.Of(town) is { } place)
        {
            EconomyQuadrum now = place.now;
            if (now.nuclear) Add(Burst, sinceTurn, true);
            if (place.lastHit >= 0 && (Find.TickManager.TicksGame - place.lastHit) / GenDate.TicksPerDay is var days and <= TownBoardRule.Hangs) Add(Struck, days, false);
            if (now.newOwner) Add(Owner, sinceTurn, true, ("holder", (TownHolders.OfOthers(town) ?? town.Faction)?.Name ?? "?"));
            if (now.peopleLost > 0) Add(Lost, sinceTurn, true, ("count", now.peopleLost.ToString()));
            if (LivingEconomy.Besieged(town)) Add(Besieged, 0, false);
            double grown = now.realGrowth + now.frostLost;
            if (grown > 0.0 && now.frostLost / grown >= FrostLeast) Add(Frost, sinceTurn, true, ("share", ((float)(now.frostLost / grown)).ToStringPercent()));
            if (now.robbed > 0.0) Add(Robbed, sinceTurn, true, ("silver", Silver(now.robbed)));
            if (now.days >= FieldDays && now.HarvestShare(figures) is var share)
            {
                if (share >= 1f + figures.causeHarvest) Add(Good, 0, false);
                else if (share <= 1f - figures.causeHarvest) Add(Poor, 0, false);
            }
            if (place.guests.Count > 0 && place.guests.MaxBy(static each => each.Value) is { Value: >= 1.0 } most)
                Add(Guests, sinceTurn, true, ("count", ((int)Math.Round(most.Value)).ToString()), ("other", TownNamed(most.Key) ?? "PhobosBoard_TownGone".Translate().Resolve()));
            if (place.away >= 1.0) Add(Away, sinceTurn, true, ("count", ((int)Math.Round(place.away)).ToString()));
            if (place.outputs.Count >= 1 && place.run.Verdict == EconomyVerdict.Boom) Add(Boom, sinceTurn, true);
            if (place.outputs.Count >= 1 && place.run.Verdict == EconomyVerdict.Recession) Add(Hard, sinceTurn, true);
        }
        foreach (GazetteStory story in works[key]) Add(Works, today - story.Day, false, ("story", story.Detail));
        Goods(key, true, Add);
        Goods(key, false, Add);
        return found.OrderBy(static truth => truth.Days).ToList();
    }

    /// <summary>What a town has most of that nobody has a deal for, or lacks most of that no deal brings, by its worth; and how its own price stands.</summary>
    void Goods(string key, bool spare, Action<string, int, bool, (string, string)[]> add)
    {
        if (!marketRead)
        {
            marketRead = true;
            if (WorldIndustry.Book() is { } book) market = new HallMarket(book, GoodsFamilies.WorthPerKg, WorldIndustry.DealRules);
        }
        if (market == null) return;
        int best = -1;
        double most = TownBoardRule.GoodsLeastWorth;
        IReadOnlyList<GoodsFamilyFigures> families = GoodsFamilies.Figures;
        for (int i = 0; i < families.Count; i++)
            if ((spare ? market.Free(key, families[i].Key) : market.Lack(key, families[i].Key)) is var worth && worth > most) (best, most) = (i, worth);
        if (best < 0) return;
        double price = GoodsPrices.Factor(key, best), kilograms = most / GoodsFamilies.WorthPerKg[families[best].Key];
        add(spare ? Spare : Short, sinceTurn, true, new[]
        {
            ("goods", WorldIndustry.FamilyLabel(families[best].Key)), ("weight", ((float)TownBoardRule.Rounded(kilograms)).ToStringMass()), ("price", price < 0.97 ? "low" : price > 1.03 ? "high" : "usual"),
        });
    }

    static string Silver(double silver) => ((float)Math.Round(silver)).ToStringMoney();

    static string? TownNamed(int id) => Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == id)?.LabelCap;
}

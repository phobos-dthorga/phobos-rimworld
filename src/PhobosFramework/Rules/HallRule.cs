using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>How large a hall inside a town is (world industry IN9; the owner, 18 Dec 2026: "small, medium, and large halls"). Saved by name.</summary>
public enum HallSize
{
    Small,
    Medium,
    Large,
}

/// <summary>
/// A kind of hall as the game-free rules know it (Framework 0.860.0; world industry IN9): the family it makes, the least place and tech level that
/// hold one, the goods it turns out a quadrum at each size in silver, and what each size costs to build or grow to.
/// </summary>
public sealed class HallKindFigures
{
    public string Key = "", Family = "";
    public int LeastPlace, LeastTech;
    /// <summary>Only a town by the sea or on a river may have one (Framework 0.936.0): a shipyard has to launch what it builds.</summary>
    public bool NeedsWater;
    /// <summary>The worth of the goods it turns out a quadrum with all its inputs met, by <see cref="HallSize"/>.</summary>
    public double[] Goods = { 0, 0, 0 };
    /// <summary>What it costs in silver to reach each size from the one before.</summary>
    public int[] Cost = { 0, 0, 0 };
    /// <summary>What it is made from and what its work adds: the kind's own where its Def gives one, else its family's row of the input table.</summary>
    public GoodsInputRow? Row;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work, by <see cref="HallSize"/> (Framework 0.912.0); none given, none.</summary>
    public double[] Smoke = Array.Empty<double>();
    /// <summary>The share of its smoke that is metals, which never fade: a tenth for a foundry (the owner, card wi4-smoke-fades).</summary>
    public double MetalsShare;

    /// <summary>Whether it can work at all: its goods must be worth more than what they are made from.</summary>
    public bool CanWork => Row is { WorkShare: > 0.0 };

    public double GoodsAt(HallSize size) => At(Goods, size);
    public int CostAt(HallSize size) => At(Cost, size);
    public double SmokeAt(HallSize size) => At(Smoke, size);

    static T At<T>(T[] values, HallSize size) => values.Length == 0 ? default! : values[Math.Clamp((int)size, 0, values.Length - 1)];
}

/// <summary>The halls' figures (world industry IN9, IN11, IN15). Every one is the agent's proposal [A], set by the replay, for the owner to revise.</summary>
public sealed class HallFigures
{
    /// <summary>How many halls a town of each size may have, a village, a town, a large town and a city (the owner, card wi3-hall-count: 1, 2 and 3).</summary>
    public int mostVillage = 1, mostTown = 2, mostLargeTown = 2, mostCity = 3;
    /// <summary>
    /// How much of what a town buys in by its deals counts as a want its own hall would answer: a town replaces what it brings in with what it makes, as
    /// Jane Jacobs saw cities grow (The Economy of Cities, 1969).
    /// </summary>
    public double boughtIn = 1.0;
    /// <summary>How much of a partner's free goods a town counts on for its hall's inputs: others may buy them first.</summary>
    public double nearShare = 0.5;
    /// <summary>An input that is at least this share of what a hall is made from may not be missing outright; short of a lesser one it opens and works slower.</summary>
    public double mainInput = 0.4;
    /// <summary>
    /// What each trading partner that already has the same kind of hall leaves of a kind's score, multiplied together: neighbours take up different trades,
    /// so a town is known for something.
    /// </summary>
    public double neighbourHas = 0.75;
    /// <summary>A hall that would not earn its cost back from its work within this many quadrums scores less, in proportion.</summary>
    public double paybackQuadrums = 20.0;
    /// <summary>What ground that gives nothing of its family takes off a kind's score: the score's share left there, up to all of it on ordinary ground.</summary>
    public double groundBare = 0.5;
    /// <summary>A hall grows once its inputs were met and its goods sold to at least these shares, <see cref="running"/> quadrums running.</summary>
    public double growMet = 0.9, growSold = 0.75;
    /// <summary>A hall closes once its inputs were met, or its goods sold, to less than these shares, <see cref="running"/> quadrums running (the owner, card wi3-close-line).</summary>
    public double closeMet = 0.4, closeSold = 0.25;
    public int running = 3;
}

/// <summary>A hall at work in a town, as the town's sums take it: its kind and size.</summary>
public readonly record struct HallAt(HallKindFigures Kind, HallSize Size);

/// <summary>What one hall did in a quadrum: how far its inputs were met, the family it lacked most ("" for none), the goods it made and its work in them.</summary>
public sealed class HallRun
{
    public string Kind = "", Family = "", Lacks = "";
    public double Met, Made, Work;
    /// <summary>The share of its goods the town used or sold, once the quadrum's deals are delivered (<see cref="HallRule.Sold"/>).</summary>
    public double Sold = 1.0;
}

/// <summary>A town's halls together in a quadrum: each one's run, what they want and used of each family, what they made of it, and their work in all.</summary>
public sealed class HallsRun
{
    public List<HallRun> Runs = new();
    public double[] Wants = Array.Empty<double>(), Used = Array.Empty<double>(), Made = Array.Empty<double>();
    public double Work;
}

/// <summary>
/// One hall as a town keeps it (Framework 0.860.0): its kind, size, the quadrum it opened, how its inputs were met and its goods sold these last
/// quadrums, the oldest first, and what it lacked last. Saved as one readable line; game-free, so the replay keeps the same.
/// </summary>
public sealed class HallState
{
    /// <summary>How many quadrums are kept: enough for the longest look back.</summary>
    public const int Kept = 4;

    public string Kind = "", Lacks = "";
    public HallSize Size;
    public int Opened = -1;
    public List<double> Met = new(), Sold = new();

    /// <summary>A quadrum's run goes in, and the oldest beyond <see cref="Kept"/> out.</summary>
    public void Ran(HallRun run)
    {
        Push(Met, run.Met);
        Push(Sold, run.Sold);
        Lacks = run.Lacks;
    }

    /// <summary>Its last quadrum's share met, or null before its first.</summary>
    public double? LastMet => Met.Count > 0 ? Met[Met.Count - 1] : null;

    static void Push(List<double> list, double value)
    {
        list.Add(double.IsNaN(value) ? 0.0 : Math.Clamp(value, 0.0, 1.0));
        if (list.Count > Kept) list.RemoveAt(0);
    }

    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public string ToLine() => string.Join("|", Kind, Size.ToString(), Opened.ToString(Invariant), Shares(Met), Shares(Sold), Lacks);

    /// <summary>Back from <see cref="ToLine"/>, or null for a line that does not read.</summary>
    public static HallState? Parse(string? line)
    {
        string[] f = (line ?? "").Split('|');
        if (f.Length < 6 || f[0].Length == 0 || !Enum.TryParse(f[1], out HallSize size) || !Enum.IsDefined(size)
            || !int.TryParse(f[2], NumberStyles.Integer, Invariant, out int opened)) return null;
        return new HallState { Kind = f[0], Size = size, Opened = opened, Met = Shares(f[3]), Sold = Shares(f[4]), Lacks = f[5] };
    }

    static string Shares(List<double> values) => string.Join(";", values.Select(static v => v.ToString("0.###", Invariant)));

    static List<double> Shares(string text)
    {
        var values = new List<double>();
        foreach (string part in text.Split(';'))
            if (double.TryParse(part, NumberStyles.Float, Invariant, out double value) && !double.IsNaN(value)) values.Add(Math.Clamp(value, 0.0, 1.0));
        return values;
    }
}

/// <summary>Why a hall closes by itself.</summary>
public enum HallClosing
{
    None,
    /// <summary>Its inputs were met under the line, three quadrums running.</summary>
    Inputs,
    /// <summary>Hardly anybody bought its goods, three quadrums running.</summary>
    Unsold,
}

/// <summary>A hall a town would build: its kind (null for none), its score, and the facts behind it, for the reason and the "why not".</summary>
public sealed class HallPlan
{
    public HallKindFigures? Kind;
    public double Score;
    /// <summary>The share of its inputs within reach, and the family that keeps it down most ("" for none).</summary>
    public double Inputs;
    public string Lacks = "";
    /// <summary>The input family the town has most of to spare ("" where all would come from partners).</summary>
    public string Spares = "";
    /// <summary>The share of its goods somebody near is short of, and the partner shortest of them ("" for the town itself, or nobody).</summary>
    public double Market;
    public string Buyer = "";
}

/// <summary>
/// What is free and lacked near every town (Framework 0.860.0), in silver a quadrum: each town's spare less what its deals already promise, and its
/// lack less what its deals already bring. Made once from a quadrum's sums, then only read, so scoring a town costs its partners and no more.
/// </summary>
public sealed class HallMarket
{
    readonly Dictionary<(string, string), double> free = new(), lack = new(), bought = new(), sold = new();
    readonly HashSet<(string, string)> halls = new();
    readonly IndustryWorld world;
    readonly IReadOnlyDictionary<string, double> worth;
    readonly CarriageFigures carriage;

    /// <param name="halls">Every hall standing or being built, by its town and kind.</param>
    public HallMarket(IndustryWorld world, IReadOnlyDictionary<string, double> worthPerKg, IndustryDealFigures deals, IEnumerable<(string Town, string Kind)>? halls = null)
    {
        if (halls != null) this.halls.UnionWith(halls);
        (this.world, worth, carriage) = (world, worthPerKg, deals.carriage);
        foreach (IndustryTown town in world.Towns)
        {
            foreach (KeyValuePair<string, double> each in town.spare) free[(town.key, each.Key)] = each.Value;
            foreach (KeyValuePair<string, double> each in town.shortOf) lack[(town.key, each.Key)] = each.Value;
        }
        foreach (IndustryDeal deal in world.Deals.Deals)
        {
            Take(free, (deal.seller, deal.family), deal.kilograms);
            Take(lack, (deal.buyer, deal.family), deal.kilograms);
            bought[(deal.buyer, deal.family)] = (bought.TryGetValue((deal.buyer, deal.family), out double had) ? had : 0.0) + deal.kilograms;
            sold[(deal.seller, deal.family)] = (sold.TryGetValue((deal.seller, deal.family), out double gone) ? gone : 0.0) + deal.kilograms;
        }
    }

    static void Take(Dictionary<(string, string), double> from, (string, string) key, double kilograms)
    {
        if (from.TryGetValue(key, out double had)) from[key] = Math.Max(0.0, had - kilograms);
    }

    double Worth(string family) => worth.TryGetValue(family, out double w) && w > 0.0 ? w : 0.0;

    /// <summary>What a town has of a family that nobody has a deal for, and what it still lacks, in silver a quadrum.</summary>
    public double Free(string town, string family) => (free.TryGetValue((town, family), out double kg) ? kg : 0.0) * Worth(family);
    public double Lack(string town, string family) => (lack.TryGetValue((town, family), out double kg) ? kg : 0.0) * Worth(family);

    /// <summary>How many of a town's partners have a kind of hall.</summary>
    public int Neighbours(string town, string kind)
    {
        int count = 0;
        foreach (IndustryPartner partner in world.Partners.Of(town))
            if (halls.Contains((partner.Key, kind))) count++;
        return count;
    }

    /// <summary>What a town's deals bring it of a family, in silver a quadrum.</summary>
    public double Bought(string town, string family) => (bought.TryGetValue((town, family), out double kg) ? kg : 0.0) * Worth(family);

    /// <summary>What a town's deals take from it of a family, in silver a quadrum (Framework 0.907.0).</summary>
    public double Sold(string town, string family) => (sold.TryGetValue((town, family), out double kg) ? kg : 0.0) * Worth(family);

    /// <summary>
    /// What a town and the partners its goods can reach want of a family beyond what they make themselves, in silver a quadrum (Framework 0.875.0): each
    /// one's lack, and <paramref name="boughtIn"/> of what its deals bring in; and the partner that wants most, "" where the town itself does.
    /// </summary>
    public (double Silver, string Buyer) Wanted(string town, string family, double boughtIn)
    {
        double all = Lack(town, family) + Bought(town, family) * boughtIn, most = all;
        string buyer = "";
        foreach (string partner in Reach(town, family))
        {
            double wants = Lack(partner, family) + Bought(partner, family) * boughtIn;
            all += wants;
            if (wants > most) (most, buyer) = (wants, partner);
        }
        return (all, buyer);
    }

    /// <summary>What a town has to spare of every family but one, in silver a quadrum (Framework 0.875.0): what a place working for that one could move.</summary>
    public double FreeBut(string town, string family)
    {
        double all = 0.0;
        foreach (string each in worth.Keys)
            if (each != family) all += Free(town, each);
        return all;
    }

    /// <summary>A town's partners a family can be carried to or from.</summary>
    public IEnumerable<string> Reach(string town, string family)
    {
        double w = Worth(family);
        if (w <= 0.0) yield break;
        foreach (IndustryPartner partner in world.Partners.Of(town))
            if (CarriageRule.Carries(w, partner.Tiles, partner.Way, carriage)) yield return partner.Key;
    }
}

/// <summary>
/// Halls inside towns (Framework 0.860.0; IN9, IN11, IN12 and IN15 in docs/development/world-industry.md, piece 4 of
/// docs/development/world-industry-slice-3.md): game-free, with tests, and no dice. A hall turns materials into goods: <b>its materials leave their
/// own families and come back in the goods it makes, and only its work is new worth</b>, never more than
/// <see cref="GoodsTownFigures.HallCap"/> of the town's output for all its halls together. Short of an input it makes less, and says of what.
/// The replay (tools/EconomyReplay) runs the same rules.
/// </summary>
public static class HallRule
{
    /// <summary>
    /// What a kind is made from: the row given (<paramref name="measured"/>, its family's of the input table), or the kind's own shares and work where it has
    /// them (<paramref name="work"/> above 0). Its own family is left out and the rest made up to the whole: what a trade makes for itself never leaves the
    /// hall. Null where nothing says what it is made from.
    /// </summary>
    public static GoodsInputRow? RowOf(string family, GoodsInputRow? measured, double work = 0.0, IReadOnlyDictionary<string, double>? inputs = null)
    {
        IReadOnlyDictionary<string, double>? from = inputs is { Count: > 0 } ? inputs : measured?.Shares;
        double adds = work > 0.0 ? work : measured?.WorkShare ?? 0.0;
        if (from == null || adds <= 0.0) return null;
        List<KeyValuePair<string, double>> others = from.Where(pair => pair.Key != family && pair.Key != GoodsInputRule.Unsorted && pair.Value > 0.0).ToList();
        double all = others.Sum(static pair => pair.Value);
        if (all <= 0.0) return null;
        var row = new GoodsInputRow { Family = family, WorkShare = Math.Min(1.0, adds) };
        foreach (KeyValuePair<string, double> pair in others) row.Shares[pair.Key] = pair.Value / all;
        return row;
    }

    /// <summary>How many halls a town of a size may have, by its place: 0 a village to 3 a city.</summary>
    public static int Most(int place, HallFigures f) => Math.Max(0, place switch { <= 0 => f.mostVillage, 1 => f.mostTown, 2 => f.mostLargeTown, _ => f.mostCity });

    /// <summary>
    /// A quadrum of a town's halls. <paramref name="has"/> is what the town has at hand by family without them (made, and brought by its deals, less what it has promised others), and
    /// <paramref name="basket"/> what its people need of it first: the halls share what is left, each by what it wants. What one hall makes, another
    /// may use. A kind with no row, or whose goods are worth no more than their materials, stands idle.
    /// </summary>
    public static HallsRun Run(IReadOnlyList<HallAt> halls, double output, IReadOnlyList<double> has, IReadOnlyList<double> basket,
        IReadOnlyList<GoodsFamilyFigures> families, GoodsTownFigures f)
    {
        int n = families.Count;
        var all = new HallsRun { Wants = new double[n], Used = new double[n], Made = new double[n] };
        double[] works = halls.Select(static h => h.Kind.CanWork ? Math.Max(0.0, h.Kind.GoodsAt(h.Size)) * Math.Min(1.0, h.Kind.Row!.WorkShare) : 0.0).ToArray();
        double sum = works.Sum(), most = Math.Max(0.0, f.HallCap) * (output > 0.0 ? output : 0.0);
        double held = sum > most ? most / sum : 1.0;
        var wants = new double[halls.Count][];
        for (int h = 0; h < halls.Count; h++)
        {
            works[h] *= held;
            wants[h] = GoodsTownRule.HallInputs(works[h], halls[h].Kind.Row, families);
            for (int i = 0; i < n; i++) all.Wants[i] += wants[h][i];
        }
        var left = new double[n];
        for (int i = 0; i < n; i++) left[i] = Math.Max(0.0, At(has, i) - At(basket, i));
        // Twice: first from what the town has, then with what its other halls made of it.
        double[] first = new double[halls.Count];
        for (int h = 0; h < halls.Count; h++) first[h] = One(halls[h], works[h], wants[h], all.Wants, left, null, halls, null, families, null).Made;
        for (int h = 0; h < halls.Count; h++)
        {
            HallRun run = One(halls[h], works[h], wants[h], all.Wants, left, first, halls, h, families, all.Used);
            all.Runs.Add(run);
            all.Work += run.Work;
            int at = IndexOf(families, run.Family);
            if (at >= 0) all.Made[at] += run.Made;
        }
        return all;
    }

    static HallRun One(HallAt hall, double work, double[] wants, double[] wanted, double[] left, double[]? others, IReadOnlyList<HallAt> halls, int? self,
        IReadOnlyList<GoodsFamilyFigures> families, double[]? used)
    {
        var run = new HallRun { Kind = hall.Kind.Key, Family = hall.Kind.Family };
        if (work <= 0.0) return run;
        double all = 0.0, got = 0.0, worst = 0.0;
        for (int i = 0; i < wants.Length; i++)
        {
            if (wants[i] <= 0.0) continue;
            double here = left[i];
            if (others != null)
                for (int o = 0; o < halls.Count; o++)
                    if (o != self && halls[o].Kind.Family == families[i].Key) here += others[o];
            double cover = Math.Min(1.0, here / wanted[i]);
            all += wants[i];
            got += wants[i] * cover;
            if (used != null) used[i] += wants[i] * cover;
            double lost = wants[i] * (1.0 - cover);
            if (lost <= worst) continue;
            (worst, run.Lacks) = (lost, families[i].Key);
        }
        run.Met = all > 0.0 ? got / all : 1.0;
        if (run.Met > 0.995) run.Lacks = "";
        run.Work = work * run.Met;
        run.Made = run.Work + got;
        return run;
    }

    /// <summary>
    /// The share of the halls' goods of a family that found a use: <paramref name="needs"/> (people's and halls') and <paramref name="sold"/> by the
    /// town's deals, past what it makes without them. 1 where the halls made none, as nothing was left unsold.
    /// </summary>
    public static double Sold(double makes, double madeByHalls, double needs, double sold) =>
        madeByHalls <= 1e-6 ? 1.0 : Math.Clamp((needs + sold - (makes - madeByHalls)) / madeByHalls, 0.0, 1.0);

    /// <summary>
    /// The hall a town would build next: of the kinds it may have and has none of, the best by its score: how far its inputs are within reach, how
    /// much of its goods somebody near is short of, whether its work earns its cost back, and its ground. Its facts come with it, cleared or not; a
    /// null kind where it may have none. A tie falls by <paramref name="seed"/>, through <see cref="InitiativeRule.Pick"/>. Only a town
    /// <paramref name="byWater"/> weighs a kind that needs it; true for a caller that does not know, so nothing is left out unsaid.
    /// </summary>
    public static HallPlan Build(string town, int place, int tech, IReadOnlyList<double>? ground, IReadOnlyCollection<string> has, HallMarket market,
        IReadOnlyList<HallKindFigures> kinds, IReadOnlyList<GoodsFamilyFigures> families, int seed, HallFigures f, bool byWater = true)
    {
        if (has.Count >= Most(place, f)) return new HallPlan();
        var plans = new List<HallPlan>();
        foreach (HallKindFigures kind in kinds)
            if (kind.CanWork && place >= kind.LeastPlace && tech >= kind.LeastTech && (byWater || !kind.NeedsWater) && !has.Contains(kind.Key))
                plans.Add(Weigh(town, kind, ground, market, families, f));
        int pick = InitiativeRule.Pick(plans.Select(static p => p.Score).ToList(), plans.Select(static _ => double.MinValue).ToList(), seed);
        return pick < 0 ? new HallPlan() : plans[pick];
    }

    /// <summary>One kind weighed for one town, as a small hall (<see cref="Build"/>).</summary>
    public static HallPlan Weigh(string town, HallKindFigures kind, IReadOnlyList<double>? ground, HallMarket market,
        IReadOnlyList<GoodsFamilyFigures> families, HallFigures f)
    {
        var plan = new HallPlan { Kind = kind };
        double goods = kind.GoodsAt(HallSize.Small), work = goods * Math.Min(1.0, kind.Row?.WorkShare ?? 0.0);
        if (goods <= 0.0 || work <= 0.0) return plan;
        double[] wants = GoodsTownRule.HallInputs(work, kind.Row, families);
        double all = wants.Sum(), got = 0.0, worst = 0.0, most = 0.0;
        bool missing = false;
        for (int i = 0; i < wants.Length; i++)
        {
            if (wants[i] <= 0.0) continue;
            string family = families[i].Key;
            double own = market.Free(town, family), near = 0.0;
            foreach (string partner in market.Reach(town, family)) near += market.Free(partner, family);
            double cover = Math.Min(1.0, (own + near * f.nearShare) / wants[i]);
            got += wants[i] * cover;
            if (own > 0.0 && Math.Min(own, wants[i]) > most) (most, plan.Spares) = (Math.Min(own, wants[i]), family);
            if (cover < 0.01 && wants[i] >= f.mainInput * all)
            {
                if (!missing || wants[i] > worst) (worst, plan.Lacks) = (wants[i], family);
                missing = true;
            }
            else if (!missing && wants[i] * (1.0 - cover) > worst) (worst, plan.Lacks) = (wants[i] * (1.0 - cover), family);
        }
        plan.Inputs = missing ? 0.0 : all > 0.0 ? got / all : 1.0;
        (double wanted, plan.Buyer) = market.Wanted(town, kind.Family, f.boughtIn);
        plan.Market = Math.Min(1.0, wanted / goods);
        int cost = kind.CostAt(HallSize.Small);
        double pays = cost <= 0 ? 1.0 : Math.Min(1.0, work * Math.Max(0.0, f.paybackQuadrums) / cost);
        int at = IndexOf(families, kind.Family);
        double suits = ground == null || at < 0 || at >= ground.Count ? 1.0 : f.groundBare + (1.0 - f.groundBare) * Math.Clamp(ground[at], 0.0, 1.0);
        plan.Score = plan.Inputs * plan.Market * pays * suits * Math.Pow(Math.Clamp(f.neighbourHas, 0.0, 1.0), market.Neighbours(town, kind.Key));
        return plan;
    }

    /// <summary>The place in a town's halls of the one that has earned its next size, the best run first; -1 for none.</summary>
    public static int Grow(IReadOnlyList<HallState> halls, HallFigures f)
    {
        int best = -1;
        double run = 0.0;
        for (int i = 0; i < halls.Count; i++)
        {
            HallState hall = halls[i];
            if (hall.Size >= HallSize.Large || !Lately(hall.Met, f.running, v => v >= f.growMet) || !Lately(hall.Sold, f.running, v => v >= f.growSold)) continue;
            double each = hall.Met.Sum() / hall.Met.Count + hall.Sold.Sum() / hall.Sold.Count;
            if (best < 0 || each > run) (best, run) = (i, each);
        }
        return best;
    }

    /// <summary>The place in a town's halls of the one to close, and why; -1 for none.</summary>
    public static (int At, HallClosing Why) Close(IReadOnlyList<HallState> halls, HallFigures f)
    {
        for (int i = 0; i < halls.Count; i++)
        {
            if (Lately(halls[i].Met, f.running, v => v < f.closeMet)) return (i, HallClosing.Inputs);
            if (Lately(halls[i].Sold, f.running, v => v < f.closeSold)) return (i, HallClosing.Unsold);
        }
        return (-1, HallClosing.None);
    }

    static bool Lately(List<double> values, int quadrums, Func<double, bool> holds)
    {
        if (quadrums <= 0 || values.Count < quadrums) return false;
        for (int i = values.Count - quadrums; i < values.Count; i++)
            if (!holds(values[i])) return false;
        return true;
    }

    static double At(IReadOnlyList<double> list, int i) => i < list.Count && !double.IsNaN(list[i]) ? Math.Max(0.0, list[i]) : 0.0;

    static int IndexOf(IReadOnlyList<GoodsFamilyFigures> families, string key)
    {
        for (int i = 0; i < families.Count; i++)
            if (families[i].Key == key) return i;
        return -1;
    }
}

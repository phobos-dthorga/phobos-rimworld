using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.EconomyReplay;

/// <summary>
/// Halls inside towns in the replay (Framework 0.860.0; docs/development/world-industry-slice-3.md, piece 4 and "Replay checks before it ships"): each
/// town's purse, its look at its choices on its own day of the quadrum, and its halls, through the same <see cref="PurseRule"/>, <see cref="HallRule"/>
/// and <see cref="InitiativeRule"/> the game runs. What the initiative kit does with Defs, the choices' lines and stages, stands here as figures:
/// a change to them in HallChoices.xml is made here too.
/// </summary>
sealed class HallsReplay
{
    /// <summary>The halls' rule figures, set as <c>industry.NAME</c>.</summary>
    public readonly HallFigures Figures = new();
    public readonly Playing Play = new();
    /// <summary>The towns' other choice (Framework 0.875.0): a place on their own land, from the same purse, one work at a time.</summary>
    public readonly PlacesReplay Places = new();
    /// <summary>What the towns' halls leave on their own ground, and the clean-ups they pay for (Framework 0.912.0).</summary>
    public readonly SmokeReplay Smoke = new();

    /// <summary>What a player's setting and the choices' Defs say: no halls (0) or halls, the pace, the line a build must clear, and the stages' days.</summary>
    public sealed class Playing
    {
        public int halls = 1;
        /// <summary>How busy towns are: 0 off, 1 slow, 2 ordinary, 3 busy (<see cref="InitiativePaceKind"/>).</summary>
        public int pace = 2;
        /// <summary>1: first starts spread over one least gap (<see cref="InitiativeRule.FirstStart"/>), as the game does; 0: all at once.</summary>
        public int spread = 1;
        public double buildLine = 0.35;
        public int buildDays = 25, growDays = 20, closeDays = 5;
        /// <summary>The period D'thorga Industry is taken away in, every hall at once (IN13); -1 for never.</summary>
        public int hallsGoneAt = -1;
        /// <summary>Scales every kind's goods and costs, to sweep them.</summary>
        public double goodsScale = 1.0, costScale = 1.0;
    }

    sealed class TownHalls
    {
        public double Purse;
        public int LastStart = -1, Ends;
        public string Work = "", Kind = "";
        public HallClosing Why;
        public readonly List<HallState> Halls = new();
    }

    readonly List<HallKindFigures> kinds = new();
    public IReadOnlyList<HallKindFigures> Kinds => kinds;
    readonly Dictionary<string, HallKindFigures> byKey = new(StringComparer.Ordinal);
    readonly Dictionary<string, TownHalls> towns = new(StringComparer.Ordinal);
    readonly List<int> standing = new(), opened = new(), grew = new(), closed = new(), tooPoor = new();
    readonly List<double> met = new(), sold = new(), workShare = new();
    readonly Dictionary<string, int> closings = new(), builtByKind = new();
    int starts, townsRun, startsWaited;
    double mostShare;
    int firstDay = -1;
    readonly Dictionary<string, (int Towns, double Inputs, double Market, int Clears)> weighed = new();

    /// <summary>Every kind weighed for every town that may hold it, every fifth year: what keeps a kind from being built.</summary>
    void Weigh(HallMarket market, List<IndustryTownFacts> facts, IReadOnlyList<GoodsFamilyFigures> families)
    {
        foreach (HallKindFigures kind in kinds.Where(static k => k.CanWork))
            foreach (IndustryTownFacts town in facts.Where(t => t.Place >= kind.LeastPlace && t.Tech >= kind.LeastTech && !Of(t.Key).Halls.Exists(h => h.Kind == kind.Key)))
            {
                HallPlan plan = HallRule.Weigh(town.Key, kind, town.Ground, market, families, Figures);
                var had = weighed.TryGetValue(kind.Key, out var w) ? w : default;
                weighed[kind.Key] = (had.Towns + 1, had.Inputs + plan.Inputs, had.Market + plan.Market, had.Clears + (InitiativeRule.Clears(plan.Score, Play.buildLine) ? 1 : 0));
            }
    }

    public void Read(JsonObject given)
    {
        foreach (JsonNode? node in given["hallKinds"]?.AsArray() ?? new JsonArray())
        {
            if (node is not JsonObject k) continue;
            Dictionary<string, double> Shares(string name) => (k[name]?.AsObject() ?? new JsonObject()).Where(static p => p.Value != null)
                .ToDictionary(static p => p.Key, static p => p.Value!.GetValue<double>());
            string family = (string?)k["family"] ?? "";
            var kind = new HallKindFigures
            {
                Key = (string?)k["key"] ?? "", Family = family, LeastPlace = (int?)k["leastPlace"] ?? 0, LeastTech = (int?)k["leastTech"] ?? 0,
                Goods = k["goods"]!.AsArray().Select(static v => v!.GetValue<double>()).ToArray(), Cost = k["cost"]!.AsArray().Select(static v => v!.GetValue<int>()).ToArray(),
                Row = HallRule.RowOf(family, new GoodsInputRow { Family = family, Shares = Shares("measuredInputs"), WorkShare = (double?)k["measuredWork"] ?? 0 },
                    (double?)k["work"] ?? 0, Shares("inputs")),
                Smoke = (k["smoke"]?.AsArray() ?? new JsonArray()).Select(static v => v!.GetValue<double>()).ToArray(), MetalsShare = (double?)k["metalsShare"] ?? 0,
                NeedsWater = (bool?)k["needsWater"] ?? false,
            };
            for (int i = 0; i < kind.Goods.Length; i++) kind.Goods[i] *= Play.goodsScale;
            for (int i = 0; i < kind.Cost.Length; i++) kind.Cost[i] = (int)(kind.Cost[i] * Play.costScale);
            kinds.Add(kind);
            byKey[kind.Key] = kind;
        }
    }

    bool On => Play.halls != 0 && kinds.Count > 0;

    TownHalls Of(string key) => towns.TryGetValue(key, out TownHalls? town) ? town : towns[key] = new TownHalls();

    public IReadOnlyList<HallAt>? At(string key) => towns.TryGetValue(key, out TownHalls? town) && town.Halls.Count > 0
        ? town.Halls.Select(h => new HallAt(byKey[h.Kind], h.Size)).ToList() : null;

    /// <summary>What ended since the last pass: halls opened, grown and closed; and the mod taken away, where the run asks.</summary>
    public void Before(int period, IndustryWorld world)
    {
        if (!On) return;
        int day = period * InitiativeRule.DaysPerQuadrum, open = 0, larger = 0, shut = 0;
        foreach (TownHalls town in towns.Values.Where(t => t.Work.Length > 0 && t.Ends < day))
        {
            HallState? hall = town.Halls.Find(h => h.Kind == town.Kind);
            if (town.Work == "build" && hall == null)
            {
                town.Halls.Add(new HallState { Kind = town.Kind, Opened = period });
                Count(builtByKind, town.Kind);
                open++;
            }
            else if (town.Work == "grow" && hall != null) { hall.Size++; larger++; }
            else if (town.Work == "clean") Smoke.Cleaned(town.Kind, Places.Figures);
            else if (town.Work == "place") Places.Finished(town.Kind);
            else if (town.Work == "close" && hall != null) { town.Halls.Remove(hall); Count(closings, town.Why + ": " + (town.Why == HallClosing.Inputs ? hall.Lacks : hall.Kind)); shut++; }
            town.Work = "";
        }
        opened.Add(open);
        grew.Add(larger);
        closed.Add(shut);
        if (period != Play.hallsGoneAt) return;
        var touched = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var each in towns.Where(static t => t.Value.Halls.Count > 0))
            touched[each.Key] = each.Value.Halls.SelectMany(h => byKey[h.Kind].Row!.Shares.Keys.Append(byKey[h.Kind].Family)).ToHashSet(StringComparer.Ordinal);
        world.ForgetHalls(touched);
        towns.Clear();
    }

    static void Count(Dictionary<string, int> counts, string key) => counts[key] = (counts.TryGetValue(key, out int n) ? n : 0) + 1;

    /// <summary>After a quadrum's deliveries: the halls' runs kept, the purses filled, and each town's look on its own day of the quadrum begun.</summary>
    public void After(int period, IndustryWorld world, List<IndustryTownFacts> facts, IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyDictionary<string, double> worth,
        IndustryDealFigures deals, IReadOnlyDictionary<string, EconomyVerdict>? verdicts)
    {
        if (!On) return;
        double metSum = 0, soldSum = 0, work = 0, output = 0;
        int runs = 0;
        foreach (IndustryTownFacts town in facts)
        {
            IndustryTownSums sum = world.Sums[town.Key];
            output += sum.Output;
            if (sum.Halls == null)
            {
                Smoke.Fall(town.Key, Array.Empty<(double, double, double)>(), Places.Figures);
                continue;
            }
            TownHalls had = Of(town.Key);
            for (int i = 0; i < sum.Halls.Runs.Count && i < had.Halls.Count; i++)
            {
                had.Halls[i].Ran(sum.Halls.Runs[i]);
                metSum += sum.Halls.Runs[i].Met;
                soldSum += sum.Halls.Runs[i].Sold;
                runs++;
            }
            work += sum.Halls.Work;
            Smoke.Fall(town.Key, had.Halls.Select(h => (byKey[h.Kind].SmokeAt(h.Size), h.LastMet ?? 0.0, byKey[h.Kind].MetalsShare)), Places.Figures);
            if (sum.Output > 0) mostShare = Math.Max(mostShare, sum.Halls.Work / sum.Output);
        }
        standing.Add(runs);
        met.Add(runs == 0 ? 0 : metSum / runs);
        sold.Add(runs == 0 ? 0 : soldSum / runs);
        workShare.Add(output > 0 ? work / output : 0);
        int poor = 0;
        Places.Begin();
        if (Play.hallsGoneAt < 0 || period < Play.hallsGoneAt)
        {
            var market = new HallMarket(world, worth, deals, towns.SelectMany(static t => t.Value.Halls.Select(h => (t.Key, h.Kind))
                .Concat(t.Value.Work == "build" ? new[] { (t.Key, t.Value.Kind) } : Array.Empty<(string, string)>())));
            int day = (period + 1) * InitiativeRule.DaysPerQuadrum, leastGap = InitiativeRule.LeastGapTicks((InitiativePaceKind)Play.pace, 60);
            if (firstDay < 0) firstDay = day;
            Dictionary<string, double> outputs = facts.ToDictionary(static t => t.Key, t => world.Sums[t.Key].Output, StringComparer.Ordinal);
            if (period % 20 == 19) Weigh(market, facts, families);
            foreach (IndustryTownFacts town in facts)
            {
                TownHalls had = Of(town.Key);
                int id = int.TryParse(town.Key.AsSpan(1), out int number) ? number : 0, look = day + InitiativeRule.DayOf(id);
                had.Purse = PurseRule.After(had.Purse, world.Sums[town.Key].Output, verdicts != null && verdicts.TryGetValue(town.Key, out var v) ? v : EconomyVerdict.Normal,
                    false, PurseFigures.Standard);
                townsRun++;
                if (had.Work.Length > 0 && had.Ends >= look) continue;
                (int close, HallClosing why) = HallRule.Close(had.Halls, Figures);
                if (close >= 0) { Start(had, "close", had.Halls[close].Kind, look + Play.closeDays, 0, why); continue; }
                if (!InitiativeRule.MayStart(false, had.LastStart, look, leastGap)) continue;
                if (Play.spread != 0 && had.LastStart < 0 && look < InitiativeRule.FirstStart(id, firstDay, leastGap)) continue;
                int grow = HallRule.Grow(had.Halls, Figures);
                // It scores how many times over it is worth it, and growing scores 2 (HallChoiceWorkers.cs): the higher goes first.
                double times = Smoke.Times(town.Key, Places.Figures);
                if (times >= (grow >= 0 ? 2.0 : 1.0) && had.Purse >= Smoke.Play.cost)
                {
                    Start(had, "clean", town.Key, look + Smoke.Play.days, Smoke.Play.cost);
                    had.LastStart = look;
                    continue;
                }
                if (grow >= 0)
                {
                    int more = byKey[had.Halls[grow].Kind].CostAt(had.Halls[grow].Size + 1);
                    if (had.Purse >= more) { Start(had, "grow", had.Halls[grow].Kind, look + Play.growDays, more); had.LastStart = look; continue; }
                }
                HallPlan plan = HallRule.Build(town.Key, town.Place, town.Tech, town.Ground, had.Halls.Select(static h => h.Kind).ToList(), market, kinds, families, id, Figures);
                bool hall = plan.Kind != null && InitiativeRule.Clears(plan.Score, Play.buildLine);
                PlacesReplay.Plan place = Places.PlanFor(town, market, outputs);
                bool open = Places.May(place);
                if (!hall && !open) continue;
                // As the kit picks: the higher score first, and the other where the purse cannot pay for that one.
                bool placeFirst = open && (!hall || place.Site.Score > plan.Score);
                int hallCost = plan.Kind?.CostAt(HallSize.Small) ?? 0;
                if (open && had.Purse >= Places.Play.cost && (placeFirst || had.Purse < hallCost))
                {
                    Places.Open(town.Key, place, period);
                    Start(had, "place", town.Key, look + Places.Play.days, Places.Play.cost);
                    had.LastStart = look;
                    continue;
                }
                if (!hall || had.Purse < hallCost) { poor++; startsWaited++; continue; }
                Start(had, "build", plan.Kind!.Key, look + Play.buildDays, hallCost);
                had.LastStart = look;
            }
        }
        Places.End(period);
        Smoke.End(period);
        tooPoor.Add(poor);
    }

    void Start(TownHalls town, string work, string kind, int ends, int cost, HallClosing why = HallClosing.None)
    {
        (town.Work, town.Kind, town.Ends, town.Why) = (work, kind, ends, why);
        town.Purse -= cost;
        if (work != "close") starts++;
    }

    static JsonArray Counts(List<int> values) => new(values.Select(static v => (JsonNode)v).ToArray());
    static JsonArray Shares(List<double> values) => new(values.Select(static v => (JsonNode)Math.Round(v, 3)).ToArray());
    static JsonObject Tally(IEnumerable<KeyValuePair<string, int>> counts) =>
        new(counts.OrderByDescending(static p => p.Value).ThenBy(static p => p.Key, StringComparer.Ordinal).Select(static p => KeyValuePair.Create(p.Key, (JsonNode?)p.Value)));

    /// <summary>The halls over the whole history, for the answer's "industry.halls" block; null with none run.</summary>
    public JsonObject? Summary() => !On ? null : new JsonObject
    {
        ["standing"] = Counts(standing), ["opened"] = Counts(opened), ["grew"] = Counts(grew), ["closed"] = Counts(closed), ["tooPoor"] = Counts(tooPoor),
        ["met"] = Shares(met), ["sold"] = Shares(sold), ["workShareOfOutput"] = Shares(workShare), ["mostWorkShareOfOutput"] = Math.Round(mostShare, 4),
        ["yearsBetweenStarts"] = starts == 0 ? null : Math.Round(townsRun / 4.0 / starts, 2),
        ["townsByHalls"] = Tally(towns.Values.GroupBy(static t => t.Halls.Count.ToString()).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["bySize"] = Tally(towns.Values.SelectMany(static t => t.Halls).GroupBy(static h => h.Size.ToString()).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["byKind"] = Tally(towns.Values.SelectMany(static t => t.Halls).GroupBy(static h => h.Kind).Select(static g => KeyValuePair.Create(g.Key, g.Count()))),
        ["builtByKind"] = Tally(builtByKind), ["closings"] = Tally(closings),
        ["weighed"] = new JsonObject(weighed.OrderBy(static p => p.Key, StringComparer.Ordinal).Select(static p => KeyValuePair.Create(p.Key, (JsonNode?)new JsonObject
        {
            ["towns"] = p.Value.Towns, ["inputs"] = Math.Round(p.Value.Inputs / p.Value.Towns, 3), ["market"] = Math.Round(p.Value.Market / p.Value.Towns, 3),
            ["clears"] = p.Value.Clears,
        }))),
        ["smoke"] = Smoke.Summary(),
        ["neverFed"] = towns.Values.SelectMany(static t => t.Halls).Count(static h => h.Met.Count >= HallState.Kept && h.Met.All(static m => m < 0.05)),
    };
}

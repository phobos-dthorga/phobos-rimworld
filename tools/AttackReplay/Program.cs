using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Phobos.Framework.Rules;

namespace Phobos.Tools.AttackReplay;

/// <summary>
/// The attack plan replay (docs/development/faction-attacks.md, FA123, slice fa-s6): factions' plans of attack run over a save's past by the game's
/// own plan rule (<see cref="AttackPlanRule"/>, compiled from src/), against the raids the storyteller really sent, for phobos-modkit's <c>replay</c>
/// command (its docs/replay.md gives the JSON in and out). Standard input: <c>{"figures": {name: value}, "inputs": history}</c>, the history from
/// <c>python scripts/attack-replay.py inputs</c>. Standard output: each faction's quadrums, by whether a plan was afoot and whether its raids came
/// from one.
/// <para><b>What is the game's and what is ours here.</b> A plan's stages, how long each lasts, whether a faction may make one (one at a time, the
/// world's cap) and when a ripe plan stands down are the rule's own. <b>The day's pass and a raid's call</b> mirror <c>AttackPlans.Pass</c> and
/// <c>AttackPlans.CallOn</c> (src/PhobosFramework.World/Operations/AttackPlans.cs), which are bound to the game: once a day at the pass's tick plans
/// move on and a faction with none makes one, and a raid by a faction while its plan is ripe becomes that plan. A plan's reason, its town and its
/// target are taken to hold throughout (the save keeps no history of goodwill or of causes), and a raid is never held back on its way in.</para>
/// </summary>
public static class Program
{
    const int TicksPerDay = 60000, TicksPerQuadrum = TicksPerDay * 15;

    /// <summary>The figures a run may change, with the values PhobosAttackPlansRulesDef's fields start at (src/PhobosFramework.World/Operations/AttackPlans.cs);
    /// the history's <c>ruleFigures</c>, read from the Def as installed, stand over them.</summary>
    static Dictionary<string, double> CodeDefaults() => new()
    {
        ["lookDays"] = 2,
        ["gatherDays"] = 3,
        ["gatherDaysPerHundredTiles"] = 2,
        ["ripeDays"] = 40,
        ["worldCap"] = 12,
    };

    sealed class Tally
    {
        public int Made, Struck, StoodDown, Raids, Planned, CapHeld;
        public double AfootDays, GatherDays, RipeWaitDays;

        public void Add(Tally o)
        {
            Made += o.Made; Struck += o.Struck; StoodDown += o.StoodDown; Raids += o.Raids; Planned += o.Planned; CapHeld += o.CapHeld;
            AfootDays += o.AfootDays; GatherDays += o.GatherDays; RipeWaitDays += o.RipeWaitDays;
        }

        /// <summary>0 quiet (no raid, no plan afoot), 1 planning (a plan afoot, no raid), 2 planned raids (every raid came from a ripe plan),
        /// 3 a raid with no plan.</summary>
        public int State => Raids > Planned ? 3 : Raids > 0 ? 2 : AfootDays > 0 ? 1 : 0;

        /// <summary>The share of the raids that came from a ripe plan, in percent; NaN with no raid.</summary>
        public double Share => Raids == 0 ? double.NaN : 100.0 * Planned / Raids;
    }

    sealed class Plan
    {
        public PlanStage Stage;
        public int Since, Made, GatherFrom = -1;
        public float Tiles;
    }

    static readonly string[] States = { "Quiet", "Planning", "PlannedRaids", "UnplannedRaid" };

    public static int Main()
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(Console.In.ReadToEnd());
        }
        catch (System.Text.Json.JsonException error)
        {
            Console.Error.WriteLine("The replay's input is not JSON: " + error.Message);
            return 1;
        }
        JsonNode? inputs = root?["inputs"];
        var defaults = CodeDefaults();
        foreach (KeyValuePair<string, JsonNode?> own in inputs?["ruleFigures"]?.AsObject() ?? new JsonObject())
            if (defaults.ContainsKey(own.Key)) defaults[own.Key] = own.Value!.GetValue<double>();
        var f = new Dictionary<string, double>(defaults);
        foreach (KeyValuePair<string, JsonNode?> set in root?["figures"]?.AsObject() ?? new JsonObject())
        {
            if (!f.ContainsKey(set.Key))
            {
                Console.Error.WriteLine("No figure is named " + set.Key + ". The figures: " + string.Join(", ", defaults.Keys) + ".");
                return 1;
            }
            f[set.Key] = set.Value!.GetValue<double>();
        }
        int periods = inputs?["periods"]?.AsArray().Count ?? 0;
        var answer = new JsonObject
        {
            ["states"] = new JsonArray(States.Select(static s => (JsonNode)s).ToArray()),
            ["figures"] = Numbers(f),
            ["defaults"] = Numbers(defaults),
        };
        var places = new JsonArray();
        var groups = new Dictionary<string, Tally[]>(StringComparer.Ordinal);
        var whole = NewTallies(periods);
        if (inputs != null && periods > 0) Run(inputs, periods, f, places, groups, whole);
        answer["places"] = places;
        answer["groups"] = new JsonArray(groups.OrderBy(static g => g.Key, StringComparer.Ordinal).Select(g => (JsonNode)Row(g.Key, g.Value, g.Key)).ToArray());
        answer["whole"] = Row(null, whole, null);
        answer["check"] = inputs == null ? null : Check(inputs, Times(f));
        Console.Out.WriteLine(answer.ToJsonString());
        return 0;
    }

    static PlanTimes Times(Dictionary<string, double> f) => new((int)(f["lookDays"] * TicksPerDay), (int)(f["gatherDays"] * TicksPerDay),
        (int)(f["gatherDaysPerHundredTiles"] * TicksPerDay), f["ripeDays"] < 0 ? -1 : (int)(f["ripeDays"] * TicksPerDay));

    static Tally[] NewTallies(int periods) => Enumerable.Range(0, periods).Select(static _ => new Tally()).ToArray();

    static void Run(JsonNode inputs, int periods, Dictionary<string, double> f, JsonArray places, Dictionary<string, Tally[]> groups, Tally[] whole)
    {
        PlanTimes times = Times(f);
        int cap = (int)f["worldCap"];
        int start = inputs["startTick"]!.GetValue<int>(), end = inputs["endTick"]!.GetValue<int>();
        long startAbs = inputs["gameStartAbsTick"]!.GetValue<long>();
        int firstQuadrum = inputs["firstQuadrum"]!.GetValue<int>(), passOffset = inputs["passOffset"]!.GetValue<int>();
        var factions = inputs["places"]!.AsArray().Select(static p => p!).ToList();
        var raids = factions.Select(static p => p["measures"]!["raids"]!.AsArray().Select(static r => r!.GetValue<int>()).OrderBy(static r => r).ToList()).ToList();
        var tiles = factions.Select(static p => p["measures"]!["tiles"]!.GetValue<float>()).ToList();
        // A faction with no town on the colony's layer makes no plan (AttackPlans.Pass picks the sending town first): its raids all come unplanned.
        var mayPlan = factions.Select(static p => p["measures"]!["plans"]?.GetValue<int>() != 0).ToList();
        var tallies = factions.Select(_ => NewTallies(periods)).ToList();
        var plans = new Plan?[factions.Count];
        var next = new int[factions.Count];

        int Period(int tick) => (int)((startAbs + tick) / TicksPerQuadrum) - firstQuadrum;

        void Count(int i, int tick, Action<Tally> add)
        {
            int p = Period(tick);
            if (p >= 0 && p < periods) add(tallies[i][p]);
        }

        int firstPass = (start / TicksPerDay) * TicksPerDay + passOffset;
        if (firstPass < start) firstPass += TicksPerDay;
        for (int pass = firstPass; pass <= end; pass += TicksPerDay)
        {
            // The raids that came since the last pass, in order: each becomes its faction's ripe plan, or comes with none (AttackPlans.CallOn).
            for (int i = 0; i < factions.Count; i++)
            {
                while (next[i] < raids[i].Count && raids[i][next[i]] < pass)
                {
                    int tick = raids[i][next[i]++];
                    if (tick < start) continue;
                    Plan? plan = plans[i];
                    bool ripe = plan != null && plan.Stage == PlanStage.Ripe;
                    Count(i, tick, t =>
                    {
                        t.Raids++;
                        if (!ripe) return;
                        t.Planned++;
                        t.Struck++;
                        t.GatherDays += (tick - plan!.GatherFrom) / (double)TicksPerDay;
                        t.RipeWaitDays += (tick - plan.Since) / (double)TicksPerDay;
                    });
                    if (ripe) plans[i] = null;
                }
            }
            // The day's pass (AttackPlans.Pass): plans afoot move on; then factions with none may make one, under the world's cap.
            int afoot = 0;
            for (int i = 0; i < factions.Count; i++)
            {
                Plan? plan = plans[i];
                if (plan == null) continue;
                PlanStage stage = AttackPlanRule.Next(plan.Stage, plan.Since, pass, times, plan.Tiles);
                if (stage != plan.Stage)
                {
                    plan.Stage = stage;
                    plan.Since = pass;
                    if (stage == PlanStage.Gather) plan.GatherFrom = pass;
                }
                if (!AttackPlanRule.Afoot(plan.Stage))
                {
                    Count(i, pass, static t => t.StoodDown++);
                    plans[i] = null;
                    continue;
                }
                afoot++;
                Count(i, pass, static t => t.AfootDays++);
            }
            for (int i = 0; i < factions.Count; i++)
            {
                if (plans[i] != null || !mayPlan[i]) continue;
                if (!AttackPlanRule.MayMake(0, afoot, cap))
                {
                    Count(i, pass, static t => t.CapHeld++);
                    continue;
                }
                plans[i] = new Plan { Stage = PlanStage.Look, Since = pass, Made = pass, Tiles = tiles[i] };
                afoot++;
                Count(i, pass, static t => t.Made++);
            }
        }
        for (int i = 0; i < factions.Count; i++)
        {
            string key = factions[i]["key"]!.GetValue<string>(), group = factions[i]["group"]?.GetValue<string>() ?? key;
            places.Add(Row(key, tallies[i], null));
            if (!groups.TryGetValue(group, out Tally[]? sum)) groups[group] = sum = NewTallies(periods);
            for (int p = 0; p < periods; p++)
            {
                sum[p].Add(tallies[i][p]);
                whole[p].Add(tallies[i][p]);
            }
        }
    }

    /// <summary>
    /// The plans the save really holds, against the rule at these figures: for each stage a plan moved on to by its dates (gather, ripe, and a ripe
    /// plan's standing down), the day's pass the rule gives for it, set against the day the save says. A plan that stood down for another reason
    /// (its cause, town or target gone; its town attacked) does so earlier than the rule, and is counted apart.
    /// </summary>
    static JsonObject Check(JsonNode inputs, PlanTimes times)
    {
        int passOffset = inputs["passOffset"]?.GetValue<int>() ?? 0;
        // A plan whose town lost means slips (Framework 0.802.0, FA29): a ripe plan goes back to gathering, a gathering one ripens later. The save
        // keeps no history of a town's means, so a step back to Gather, or a later ripening, is counted as slipped, never as off the rule.
        int compared = 0, agree = 0, earlier = 0, slipped = 0;
        var off = new JsonArray();
        foreach (JsonNode? saved in inputs["savedPlans"]?.AsArray() ?? new JsonArray())
        {
            var stages = saved!["stages"]!.AsArray().Select(static s => s!.GetValue<string>()).ToList();
            var ticks = saved["ticks"]!.AsArray().Select(static t => t!.GetValue<int>()).ToList();
            float tiles = saved["tiles"]?.GetValue<float>() ?? 0f;
            for (int s = 0; s + 1 < stages.Count && s + 1 < ticks.Count; s++)
            {
                if (!Enum.TryParse(stages[s], out PlanStage from) || !Enum.TryParse(stages[s + 1], out PlanStage to)) continue;
                if (to == PlanStage.Struck) continue;
                if (from == PlanStage.Ripe && to == PlanStage.Gather)
                {
                    compared++;
                    slipped++;
                    continue;
                }
                int pass = ticks[s] - ticks[s] % TicksPerDay + passOffset;
                if (pass <= ticks[s]) pass += TicksPerDay;
                int given = -1;
                for (int day = 0; day < 400 && given < 0; day++, pass += TicksPerDay)
                    if (AttackPlanRule.Next(from, ticks[s], pass, times, tiles) != from) given = pass;
                compared++;
                if (given / TicksPerDay == ticks[s + 1] / TicksPerDay) agree++;
                else if (to == PlanStage.StoodDown && (given < 0 || ticks[s + 1] < given)) earlier++;
                else if (from == PlanStage.Gather && to == PlanStage.Ripe && given >= 0 && ticks[s + 1] > given) slipped++;
                else off.Add($"plan {saved["id"]}: {from} to {to} on day {ticks[s + 1] / TicksPerDay}, the rule gives day {(given < 0 ? -1 : given / TicksPerDay)}");
            }
        }
        return new JsonObject { ["compared"] = compared, ["agree"] = agree, ["earlier"] = earlier, ["slipped"] = slipped, ["off"] = off };
    }

    static JsonObject Row(string? key, Tally[] tallies, string? name)
    {
        var row = new JsonObject
        {
            ["values"] = Figures(tallies, static t => t.Share, raidsOnly: true),
            ["trends"] = Figures(tallies, static t => t.Share, raidsOnly: true),
            ["states"] = new JsonArray(tallies.Select(static t => (JsonNode)t.State).ToArray()),
            ["series"] = new JsonObject
            {
                ["plans made"] = Figures(tallies, static t => t.Made),
                ["became raids"] = Figures(tallies, static t => t.Struck),
                ["stood down"] = Figures(tallies, static t => t.StoodDown),
                ["raids"] = Figures(tallies, static t => t.Raids),
                ["raids from a plan"] = Figures(tallies, static t => t.Planned),
                ["days afoot"] = Figures(tallies, static t => t.AfootDays),
                ["days from gathering to raid"] = Figures(tallies, static t => t.GatherDays),
                ["days ripe before the raid"] = Figures(tallies, static t => t.RipeWaitDays),
                ["days held by the world's cap"] = Figures(tallies, static t => t.CapHeld),
            },
        };
        if (key != null) row["key"] = key;
        if (name != null) row["name"] = name;
        return row;
    }

    static JsonArray Figures(Tally[] tallies, Func<Tally, double> of, bool raidsOnly = false) =>
        new(tallies.Select(t => (raidsOnly && t.Raids == 0) || double.IsNaN(of(t)) ? null : (JsonNode)Math.Round(of(t), 3)).ToArray());

    static JsonObject Numbers(Dictionary<string, double> figures)
    {
        var o = new JsonObject();
        foreach (KeyValuePair<string, double> pair in figures) o[pair.Key] = pair.Value;
        return o;
    }
}

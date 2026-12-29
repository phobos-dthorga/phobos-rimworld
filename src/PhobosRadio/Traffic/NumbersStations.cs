using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// Numbers stations (Radio 0.610.0; docs/development/numbers-stations.md, NS1 to NS4 and NS8 to NS10): a side with enough industry and somebody to spy on reads out lists of numbers on shortwave to
/// its agents, from its main town. How many a day follows what is really going on, never dice (the owner's card N1): a few in quiet times, more for each war it fights and each attack it plans.
/// So a listener who only counts them is warned (N2). What they say is kept by a one-time pad, which nothing here opens.
/// <para>Worked out when somebody asks what was on the air, and never written down: the wars and the plans are the record. Cost: the world's factions, a few comparisons each; each one's
/// town is looked for once an hour.</para>
/// </summary>
public static class NumbersStations
{
    static readonly Dictionary<int, (int Until, RelayNode? Station, string Name, int Town)> known = new();

    internal static void Clear() => known.Clear();

    static PhobosTrafficRulesDef Figures => PhobosTrafficRulesDef.Current;

    /// <summary>How many lists this side reads out a day now; nought for one that runs no station.</summary>
    public static int ListsADay(Faction side)
    {
        if (side is not { IsPlayer: false, Hidden: false, defeated: false, temporary: false } || side.def.techLevel < TechLevel.Industrial) return 0;
        int wars = 0;
        bool enemy = false;
        foreach (Faction other in Find.FactionManager.AllFactionsListForReading)
        {
            if (other == side || other.Hidden || other.defeated || other.temporary || !side.HostileTo(other)) continue;
            enemy = true;
            // Where no war is kept as such, being hostile is all there is, and it is always so.
            if (FactionWars.Listed && FactionWars.AtWar(side, other)) wars++;
        }
        if (!enemy) return 0;
        int plans = 0;
        if (GameComponent_PhobosOperations.Current is { } operations)
            foreach (PhobosAttackPlan plan in operations.Plans)
                if (plan.faction == side && plan.stage is PlanStage.Look or PlanStage.Gather or PlanStage.Ripe) plans++;
        return NetReadingRule.NumberLists(wars, plans, TrafficDefOf.PhobosTraffic_Numbers.messages, Figures.numbersPerWar, Figures.numbersPerPlan, Figures.numbersMost);
    }

    /// <summary>Adds the lists read out within these ticks.</summary>
    internal static void Between(int from, int to, List<TrafficMessage> found)
    {
        PhobosTrafficKindDef kind = TrafficDefOf.PhobosTraffic_Numbers;
        foreach (Faction side in Find.FactionManager.AllFactionsListForReading)
        {
            int lists = ListsADay(side);
            if (lists == 0 || Station(side) is not { Station: { } station } at) continue;
            // A run like any other, numbered by the side itself, so its hours are the same after a load.
            var run = new TrafficEntry { id = side.loadID, sent = 0, until = TrafficRule.Open, run = true, messages = lists, seconds = kind.seconds };
            var sender = new TrafficParty(TrafficEnd.Town, at.Town, at.Name, side.loadID);
            foreach (int tick in TrafficRule.Times(run, System.Math.Max(1, from), to, GenDate.TicksPerDay))
                if (TrafficNets.Carry(kind, station, null, tick) is { } sent)
                    found.Add(new TrafficMessage(kind, tick, sent.Band, station, sender, new TrafficParty(TrafficEnd.None, -1, "", side.loadID), -1,
                        PhobosTrafficProtectionDef.For(kind, side.def.techLevel), kind.seconds, TrafficEvent.None, side.loadID));
        }
    }

    /// <summary>Where a side reads them out: its main town if that sends on shortwave, else the first that does.</summary>
    static (int Until, RelayNode? Station, string Name, int Town) Station(Faction side)
    {
        int now = Find.TickManager.TicksGame;
        if (known.TryGetValue(side.loadID, out (int Until, RelayNode? Station, string Name, int Town) held) && now < held.Until && held.Until - now <= GenDate.TicksPerHour) return held;
        (int, RelayNode?, string, int) made = (now + GenDate.TicksPerHour, null, "", -1);
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => town.Faction == side && !town.Destroyed).OrderByDescending(SettlementRadios.IsMain).ThenBy(static town => town.ID))
        {
            if (SettlementRadios.EndOf(town) is not { } end || !HfReach.HasHf(end.End)) continue;
            made = (now + GenDate.TicksPerHour, end, town.LabelCap, town.ID);
            break;
        }
        return known[side.loadID] = made;
    }
}

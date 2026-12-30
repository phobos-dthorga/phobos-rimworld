using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// The front page of every town that prints, read out each evening to whoever listens (Radio 0.617.0; docs/development/colony-gazette.md, GZ29, and docs/development/signals-intelligence.md, SI5; the
/// owner's card of 30 Dec 2026, "Read out on the air"): in clear, on its nearby band, and by a faction's main town on shortwave, so an intercept desk hears it from far away. Friend or enemy, it is
/// meant to be heard.
/// <para>Worked out when somebody asks what was on the air, and never written down. Which minute of the evening is a town's follows from its own number and the day, never dice. Cost: once a day, a
/// walk over the world's towns for those that print; with each look of the ears, two numbers compared for each of them.</para>
/// </summary>
public static class PaperReadings
{
    /// <summary>A town that prints, with how far its clock is from the world's, in ticks.</summary>
    readonly record struct Reader(Settlement Town, int Offset, bool Main);

    static List<Reader>? readers;
    static int readersOf = -1;

    internal static void Clear() => (readers, readersOf) = (null, -1);

    static List<Reader> Readers()
    {
        int today = Gazette.Today;
        if (readers != null && readersOf == today) return readers;
        readersOf = today;
        return readers = TownPapers.Printing.Select(static town => new Reader(town, GenDate.TimeZoneAt(Find.WorldGrid.LongLatOf(town.Tile).x) * GenDate.TicksPerHour, SettlementRadios.IsMain(town))).ToList();
    }

    /// <summary>Adds what was read out within these ticks.</summary>
    internal static void Between(int from, int to, List<TrafficMessage> found)
    {
        FloatRange hours = PhobosTownPaperRulesDef.Current.readHours;
        long begun = Find.TickManager.gameStartAbsTick;
        foreach (Reader each in Readers())
        {
            long first = (from + begun + each.Offset) / GenDate.TicksPerDay, last = (to + begun + each.Offset) / GenDate.TicksPerDay;
            for (long day = first; day <= last; day++)
            {
                double share = TownBoardRule.Seed(each.Town.ID, (int)day, 17) % 10000 / 10000.0;
                long tick = day * GenDate.TicksPerDay + (long)((hours.min + share * hours.Span) * GenDate.TicksPerHour) - each.Offset - begun;
                if (tick < from || tick >= to || tick < 0 || each.Town.Destroyed || SettlementRadios.EndOf(each.Town) is not { } station) continue;
                PhobosTrafficKindDef kind = each.Main && HfReach.HasHf(station.End) ? TrafficDefOf.PhobosTraffic_PaperReadFar : TrafficDefOf.PhobosTraffic_PaperRead;
                if (TrafficNets.Carry(kind, station, null, (int)tick) is { } sent)
                    found.Add(new TrafficMessage(kind, (int)tick, sent.Band, station, TrafficLedger.Party(each.Town), new TrafficParty(TrafficEnd.None, -1, "", each.Town.Faction.loadID), -1, kind.protection,
                        kind.seconds, TrafficEvent.None, -1));
            }
        }
    }
}

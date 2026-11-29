using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>An amplifier on a station's coax as the Log tab's front panel shows it: what it puts out now (0 while it is off) and its rating.</summary>
public sealed record AmplifierLine(Thing Thing, float Watts, bool Powered, float RatedWatts);

/// <summary>What a station sends (Radio 0.93.0): the radio's own power, the most it puts into any of its antennas after the amplifiers on that
/// antenna's coax (the figure the link budget uses), and each amplifier on its coax.</summary>
public sealed record StationTransmit(float RigWatts, float PeakWatts, IReadOnlyList<AmplifierLine> Amplifiers);

/// <summary>A settlement in reach as the Log tab lists it: the link, its place's area, and the faction's standing.</summary>
public sealed record ReachRow(FactionDoctorLink Link, string Area, FactionStanding Standing);

/// <summary>
/// What the station's Log tab shows, worked out here so the tab only reads (Radio 0.93.0; docs/development/radio-logbook-qsl-sstv-morse.md,
/// "The Log tab's new look"): the station's callsign, locator and power through its amplifiers, and the settlements in reach.
/// <para>Cost: nothing while no Log tab is open. While one is, the power is worked out at most once every <see cref="PowerKeepTicks"/> ticks
/// for the station shown (a walk of its coax to each antenna, as the net's own recompute does), and the settlements in reach once a game hour,
/// as before; the S-meter reads a figure the reach search already has.</para>
/// </summary>
public static class StationLogbook
{
    /// <summary>How long a station's power is kept before it is looked at again: a few seconds, so an amplifier switched on shows soon.</summary>
    public const int PowerKeepTicks = 250;

    private static Thing? powerOf;
    private static int powerTick = -1;
    private static StationTransmit? power;

    private static Map? reachMap;
    private static int reachTick = -1;
    private static List<ReachRow> reach = new();

    /// <summary>Forgets what was kept, at a new game or a load.</summary>
    public static void Clear()
    {
        powerOf = null;
        power = null;
        powerTick = -1;
        reachMap = null;
        reachTick = -1;
        reach = new List<ReachRow>();
    }

    /// <summary>What a station sends: its own power, and through each antenna's amplifiers the most it puts out.</summary>
    public static StationTransmit PowerOf(CompRadio station)
    {
        int now = Find.TickManager.TicksGame;
        if (power != null && powerOf == station.parent && powerTick >= 0 && now - powerTick < PowerKeepTicks) return power;
        powerOf = station.parent;
        powerTick = now;
        float rig = station.Props.transmitPowerWatts;
        float peak = rig;
        var lines = new List<AmplifierLine>();
        var seen = new HashSet<CompAmplifier>();
        if (station.parent.TryGetComp<CompFeedlinePort>() is { PipeNet: { } net } port)
        {
            foreach (CompAntenna antenna in FeedlineService.AntennasOn(port))
            {
                if (!antenna.parent.Spawned) continue;
                if (FeedlineService.Path(net, station.parent, antenna.parent, RadioMod.Settings.metresPerCell) is not { } path) continue;
                peak = UnityEngine.Mathf.Max(peak, RadioEndpoint.ThroughAmplifiers(rig, path.Amplifiers, out _));
                foreach (CompAmplifier amplifier in path.Amplifiers)
                {
                    if (!seen.Add(amplifier)) continue;
                    bool on = amplifier.Powered;
                    lines.Add(new AmplifierLine(amplifier.parent, on ? amplifier.OutputWatts(station) : 0f, on, amplifier.Props.ratedOutputWatts));
                }
            }
        }
        power = new StationTransmit(rig, peak, lines);
        if (lines.Count > 0 && Seen.Wants("radio.log-tab-power", station.parent))
            Seen.Note("radio.log-tab-power", station.parent, rig.ToString("0") + " W rig, " + peak.ToString("0") + " W out", null,
                new[] { new KeyValuePair<string, double>("rigWatts", rig), new KeyValuePair<string, double>("peakWatts", peak) });
        return power;
    }

    /// <summary>The settlements of factions that talk that this map reaches, one for each faction, worked out once a game hour.</summary>
    public static IReadOnlyList<ReachRow> Reach(Map map)
    {
        int now = Find.TickManager.TicksGame;
        if (reachMap == map && reachTick >= 0 && now - reachTick < GenDate.TicksPerHour) return reach;
        reachMap = map;
        reachTick = now;
        reach = new List<ReachRow>();
        // Radio 0.54.0: the same list the world map's contact arcs draw; since 0.65.0 with the named place its prefix comes from.
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(map))
            reach.Add(new ReachRow(link, QslCalls.AreaOf(link.Settlement.Tile), FactionDoctors.StandingOf(link.Faction)));
        return reach;
    }

    /// <summary>What our receiver's S-meter shows for a settlement in reach, or null where the reach search did not work it out.</summary>
    public static SReading? Meter(FactionDoctorLink link) =>
        double.IsNaN(link.ReceivedDbm) || link.Band == null ? null : SMeter.Read(link.ReceivedDbm, link.Band.centreMHz);

    /// <summary>The time in UTC as operators log it: the game's own day at longitude 0, "08:04".</summary>
    public static string Utc(int ticksAbs)
    {
        float hour = GenDate.HourFloat(ticksAbs, 0f);
        return ((int)hour).ToString("00") + ":" + ((int)(hour % 1f * 60f)).ToString("00");
    }
}

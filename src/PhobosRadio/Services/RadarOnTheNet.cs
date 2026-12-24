using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The radar on the net (Radio 0.126.0; docs/development/radio-everyday-and-radar.md, RR1 to RR3). When the radar holds a raid, the radar
/// alarm wakes the on-call watcher if nobody is at a scope (RR1), and whoever is listening puts it on the net as urgent traffic (RR2); when
/// it lands, a second call sends those in touch who do not fight to cover, by the standing order (RR2), and those who heard the first call
/// keep a good memory, while those caught outdoors with no radio are rattled (RR3). Since Radio 0.192.0 a console with a watch alarm rings for anything else
/// unknown too (RU28).
/// <para>Cost (the record's, stated before building): once a held raid, a walk over the map's free colonists for the alarm and for who
/// heard; once a landing, one more walk. The warnings' own look (every 250 ticks) finds both moments.</para>
/// </summary>
public static class RadarOnTheNet
{
    /// <summary>The radar has just held this raid: the alarm, then the call on the net. From the warnings' look, once a raid.</summary>
    public static void Held(PhobosInboundRaid raid)
    {
        if (raid.map is not { } map) return;
        var rules = RadioRulesDef.Current;
        // Radio 0.200.0: one seen over the horizon, hours beyond any other radar's warning, is no reason to wake anybody.
        if (!raid.overHorizon || raid.fireTick - Find.TickManager.TicksGame <= rules.radarMaximumWarningHours * GenDate.TicksPerHour) Alarm(map);
        // Test row 1543: held over the horizon only, and the alarm left alone.
        else if (Seen.Wants("radio.far-raid-quiet"))
            Seen.Note("radio.far-raid-quiet", null, map.Parent.LabelCap, null, new[] { new KeyValuePair<string, double>("hours", (raid.fireTick - Find.TickManager.TicksGame) / (double)GenDate.TicksPerHour) });
        if (Caller(map) is not { } caller) return;
        string side = RadarWarning.CompassOf(raid.bearing);
        string who = raid.identified && raid.faction != null ? raid.faction.Name : "PhobosRadar_UnknownContacts".Translate().Resolve();
        string time = System.Math.Max(0, raid.fireTick - Find.TickManager.TicksGame).ToStringTicksToPeriod();
        Over(caller, map, rules);
        string text = "PhobosRadarNet_Held".Translate(RadioOperators.Name(caller).Named("CALLER"), who.Named("WHO"), raid.CountText.Named("COUNT"),
            side.Named("SIDE"), time.Named("TIME")).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, new LookTargets(caller), MessageTypeDefOf.ThreatSmall, historical: false);
        // Who heard it: everyone in touch now (by kit), and the caller.
        raid.warned ??= new List<Pawn>();
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn == caller || RadioUsers.OnNet(pawn)) raid.warned.Add(pawn);
        if (Seen.Wants("radio.radar-net", caller, "held"))
            Seen.Note("radio.radar-net", caller, who, "held", new[] { new KeyValuePair<string, double>("heard", raid.warned.Count) });
    }

    /// <summary>The held raid lands now: the second call and cover by the standing order, and the memories.</summary>
    public static void Landed(PhobosInboundRaid raid)
    {
        if (raid.map is not { } map) return;
        var rules = RadioRulesDef.Current;
        var net = RadioNet.For(map);
        if (Caller(map) is { } caller)
        {
            Over(caller, map, rules);
            string text = "PhobosRadarNet_Landing".Translate(RadioOperators.Name(caller).Named("CALLER"), RadarWarning.CompassOf(raid.bearing).Named("SIDE")).Resolve();
            RadioLog.Add(RadioLogKind.Urgent, text);
            Messages.Message(text, new LookTargets(caller), MessageTypeDefOf.ThreatBig, historical: false);
            if (RadioMod.Settings.sightingsTakeCover && RadioStandingOrders.PassesSightings(map)) RadioUrgent.TakeCover(map, net, rules);
            if (Seen.Wants("radio.radar-net", caller, "landing")) Seen.Note("radio.radar-net", caller, map.Parent.LabelCap, "landing");
        }
        // RR3: those who heard the first call, and those caught outdoors with no radio.
        int ready = 0, caught = 0;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            if (raid.warned != null && raid.warned.Contains(pawn))
            {
                memories.TryGainMemory(RadarNetDefOf.PhobosRadio_SawThemComing);
                ready++;
            }
            else if (pawn.Awake() && pawn.GetRoom() is { PsychologicallyOutdoors: true } && !RadioUsers.OnNet(pawn))
            {
                memories.TryGainMemory(RadarNetDefOf.PhobosRadio_CaughtUnawares);
                caught++;
            }
        }
        if ((ready > 0 || caught > 0) && Seen.Wants("radio.radar-memories", null))
            Seen.Note("radio.radar-memories", null, ready + " ready, " + caught + " caught", null,
                new[] { new KeyValuePair<string, double>("ready", ready), new KeyValuePair<string, double>("caught", caught) });
    }

    /// <summary>
    /// The watch alarm (Radio 0.192.0; docs/development/radio-upgrades-review.md, RU28; the owner's card of 3 Dec 2026), from the warnings' look: a home map
    /// whose console has one looks at its sky, and an aircraft, missile or shell still unknown with nobody at a scope rings it.
    /// <para>Cost: without the upgrade, one pass over a map's consoles every 250 ticks. With it, the contacts once in that time, one sum for each thing in flight
    /// and each radar.</para>
    /// </summary>
    public static void WatchAlarms()
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.GetComponent<MapComponent_PhobosRadar>() is not { HasWatchAlarm: true } picture || !picture.AnyEyes) continue;
            if (picture.RingsNow(AtScope(map) != null)) Ring(map, "PhobosRadarNet_WatchAlarm", "watch");
        }
    }

    /// <summary>RR1, the radar alarm: for a raid the radar has just held, with any working console.</summary>
    private static void Alarm(Map map) => Ring(map, "PhobosRadarNet_Alarm", "raid");

    /// <summary>
    /// With nobody at a scope, the colonist asleep with Radar watch at its highest priority who can hear is woken, with the game's broken sleep, and goes to
    /// the scope as any watcher would.
    /// </summary>
    private static void Ring(Map map, string key, string kind)
    {
        if (WatchRoster.RadarWork is not { } work || AtScope(map) != null || !MapComponent_PhobosRadar.For(map).HasWorkingConsole) return;
        Pawn? onCall = null;
        int best = int.MaxValue;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.Awake() || pawn.Downed || pawn.workSettings is not { } settings || pawn.WorkTypeIsDisabled(work) || !settings.WorkIsActive(work)) continue;
            if (!pawn.health.capacities.CapableOf(PawnCapacityDefOf.Hearing)) continue;
            int priority = settings.GetPriority(work);
            if (priority <= 0 || priority >= best) continue;
            best = priority;
            onCall = pawn;
        }
        if (onCall == null) return;
        RestUtility.WakeUp(onCall);
        onCall.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtDefOf.SleepDisturbed);
        string text = key.Translate(onCall.LabelShort.Named("NAME")).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, new LookTargets(onCall), MessageTypeDefOf.NeutralEvent, historical: false);
        if (kind == "raid" && Seen.Wants("radio.radar-alarm", onCall)) Seen.Note("radio.radar-alarm", onCall);
        if (kind == "watch" && Seen.Wants("radio.watch-alarm", onCall)) Seen.Note("radio.watch-alarm", onCall);
    }

    /// <summary>A colonist at a radar console now, or null.</summary>
    public static Pawn? AtScope(Map map)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.jobs?.curDriver is Work.JobDriver_RadarWatch && pawn.Awake()) return pawn;
        return null;
    }

    /// <summary>Who puts it on the net: the colonist at a scope, else whoever listens to the radio (a desk first, then a hand-held).</summary>
    private static Pawn? Caller(Map map) => AtScope(map) ?? RadioWatch.Of(map, fresh: true).FirstListener;

    /// <summary>An urgent over from the caller: served on the urgent kind, so the lamp and the waterfall show it.</summary>
    private static void Over(Pawn caller, Map map, RadioRulesDef rules)
    {
        int now = Find.TickManager.TicksGame;
        var stations = new List<Thing>(1);
        if (RadioNet.For(map).ServedBy(caller) is { } station) stations.Add(station);
        else if (RadioWatch.DeskOf(caller) is { } desk) stations.Add(NetworkDesks.StationFor(desk));
        RadioAir.Begin(new Over(caller, null, null, OverKind.Sighting, now, now + rules.urgentOverTicks, false, stations));
    }
}

[DefOf]
public static class RadarNetDefOf
{
    public static ThoughtDef PhobosRadio_SawThemComing = null!;
    public static ThoughtDef PhobosRadio_CaughtUnawares = null!;

    static RadarNetDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadarNetDefOf));
}

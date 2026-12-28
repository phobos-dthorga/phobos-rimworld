using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Incidents;

/// <summary>
/// One hold per raid (Framework 0.383.0; the owner's card of 28 Nov 2026, docs/development/radar-and-air-defence.md, row RD7). Three
/// mods can each hold the same raid back to give a warning: the Radio Framework's allied warning, Dubs Rimatomics' radar with its ATOM
/// upgrade, and Fortified Features Framework's radars, which take falling drop pods out of the sky for a while. The first hold counts:
/// while a raid that has already been held is being let go, none of the three holds it again.
/// <para>Why, read from their code on 28 Nov 2026: Rimatomics fires a raid it held as if the storyteller had just sent it, so the radio
/// held it again; and when Rimatomics held a raid the radio had queued, the game's queue tried it again a few game minutes later, past
/// Rimatomics, so the raid arrived then, and again when Rimatomics let its own copy go, over and over while both ran.</para>
/// <para>A raid one of our mods holds is recorded with <see cref="MarkHeld"/> (saved, so a save and load in between changes nothing);
/// Rimatomics' own releases are recognised from where they are fired. Cost: nothing until a raid fires; then one look through a list
/// of the few raids held in the last day.</para>
/// </summary>
public static class RaidHolds
{
    static int releasing;

    /// <summary>True while a raid that has already had its hold is being let go: nothing holds it again.</summary>
    public static bool Releasing => releasing > 0;

    internal static void BeginRelease() => releasing++;

    internal static void EndRelease()
    {
        if (releasing > 0) releasing--;
    }

    /// <summary>Records a raid one of our mods held and queued to fire at <paramref name="fireTick"/>, so that nothing holds it again.</summary>
    public static void MarkHeld(FiringIncident fi, int fireTick) => MarkHeld(fi, fireTick, known: false);

    /// <summary>
    /// The same, saying whether the warning told whose raid it is (<paramref name="known"/>). Framework 0.861.0 (FA30, slice fa-s5): a held raid that walks in from
    /// a town becomes a column on the world map (<see cref="RaidColumns"/>), so its faction and way in are chosen now where nothing chose them before.
    /// </summary>
    public static void MarkHeld(FiringIncident fi, int fireTick, bool known)
    {
        if (GameComponent_PhobosRaidHolds.Current is not { } holds) return;
        // Before the record is made: it knows its raid by the faction chosen here.
        bool walks = RaidColumns.Chosen(fi);
        PhobosHeldRaid raid = holds.Add(fi, fireTick);
        raid.known = known;
        if (walks) RaidColumns.SetOut(raid);
    }

    /// <summary>
    /// Changes a held raid's points while it waits (Framework 0.388.0; air defence thinning a raid on its way in): the raid's own points and
    /// its record together, since the record knows its raid by its points. False when no record of ours matches it; nothing is changed then.
    /// </summary>
    public static bool SetPoints(FiringIncident fi, float points)
    {
        if (fi?.parms == null || GameComponent_PhobosRaidHolds.Current?.Find(fi) is not { } record) return false;
        fi.parms.points = points;
        record.points = points;
        return true;
    }

    /// <summary>Drops a held raid's record (Framework 0.388.0): the raid was called off before it came, and the plan it became with it (Framework
    /// 0.861.0). False when none matches it.</summary>
    public static bool Forget(FiringIncident fi)
    {
        if (fi?.parms == null || GameComponent_PhobosRaidHolds.Current is not { } holds || holds.Find(fi) is not { } record) return false;
        holds.Remove(record);
        Operations.AttackPlans.TurnedBack(record.plan);
        return true;
    }

    static readonly FieldInfo? queuedIncidents = AccessTools.Field(typeof(IncidentQueue), "queuedIncidents");

    /// <summary>Takes a raid out of the game's queue (Framework 0.861.0). False when it is no longer there; nothing is changed then.</summary>
    static bool TakeOut(QueuedIncident queued) =>
        queuedIncidents?.GetValue(Find.Storyteller.incidentQueue) is List<QueuedIncident> queue && queue.Remove(queued);

    /// <summary>A held raid turns back before it comes (Framework 0.861.0): out of the game's queue, its record dropped. False when it is not in the queue.</summary>
    public static bool CallOff(QueuedIncident queued)
    {
        if (!TakeOut(queued)) return false;
        Forget(queued.FiringIncident);
        return true;
    }

    /// <summary>Takes a held raid out of the game's queue to be met on the road (Framework 0.861.0): its firing, or null when it is not there.</summary>
    internal static FiringIncident? TakeForMeeting(PhobosHeldRaid raid)
    {
        foreach (object entry in Find.Storyteller.incidentQueue)
            if (entry is QueuedIncident { FiringIncident: { } fi } queued && queued.FireTick == raid.fireTick && raid.Matches(fi))
                return TakeOut(queued) ? fi : null;
        return null;
    }

    /// <summary>Puts a raid taken out to be met back in the game's queue, to come once the time it had left has passed (Framework 0.861.0).</summary>
    internal static void PutBack(PhobosHeldRaid raid, FiringIncident firing)
    {
        raid.met = null;
        raid.road = null;
        raid.fireTick = Find.TickManager.TicksGame + Math.Max(1, raid.metLeft);
        Find.Storyteller.incidentQueue.Add(firing.def, raid.fireTick, firing.parms, GenDate.TicksPerDay);
    }

    /// <summary>
    /// Called when a stand-down is seen working: another mod's hold let a raid go because it had been held already.
    /// </summary>
    internal static void NoteStoodDown(string whose)
    {
        if (Seen.Wants("framework.raid-hold-once", null, whose)) Seen.Note("framework.raid-hold-once", null, whose + " let a raid already held go", whose);
    }
}

/// <summary>
/// One raid one of our mods held, as the game's own queue will fire it: its incident, target, faction and points, and when; and since Framework
/// 0.476.0 the town it set out from (<see cref="RaidHomes"/>, LM1), so the raid that comes is the one announced, across a save and load.
/// </summary>
public sealed class PhobosHeldRaid : IExposable
{
    /// <summary>Raid points are saved as text and read back; two raids this close in points, of one faction on one map, are the same raid.</summary>
    const float PointsTolerance = 0.5f;

    public IncidentDef? def;
    public Map? map;
    public Faction? faction;
    public float points;
    public int fireTick;
    public Settlement? home;
    /// <summary>The plan of attack the raid became, by its number, or -1 (the fault-read of 16 Dec 2026, D4): the link is kept by the raid's own
    /// choices, which a save and load makes anew, so the record carries it across and the release puts it back.</summary>
    public int plan = -1;
    /// <summary>Whether the warning told whose raid it is (Framework 0.861.0, FA32).</summary>
    public bool known;
    /// <summary>Its place on the world map (Framework 0.861.0, slice fa-s5): the column on the road, or the fight with it; null for none.</summary>
    public WorldObject? road;
    /// <summary>While it is being fought on the road, the raid itself, out of the game's queue, and the ticks it had left to come; else null.</summary>
    public FiringIncident? met;
    public int metLeft;

    public PhobosHeldRaid() { }

    public PhobosHeldRaid(FiringIncident fi, int fireTick)
    {
        def = fi.def;
        map = fi.parms.target as Map;
        faction = fi.parms.faction;
        points = fi.parms.points;
        this.fireTick = fireTick;
        home = RaidHomes.Known(fi.parms);
        plan = Operations.AttackPlans.Of(fi.parms)?.id ?? -1;
    }

    public bool Matches(FiringIncident fi) =>
        fi.def == def && fi.parms != null && fi.parms.target == map && fi.parms.faction == faction && Math.Abs(fi.parms.points - points) <= PointsTolerance;

    /// <summary>The game's queue keeps trying a queued raid for a day after it is due (RetryDurationTicks); then it is gone.</summary>
    public bool Expired(int now) => def == null || map == null || met == null && now > fireTick + GenDate.TicksPerDay + GenDate.TicksPerHour;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref map, "map");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref points, "points");
        Scribe_Values.Look(ref fireTick, "fireTick");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Values.Look(ref plan, "PhobosPlan", -1);
        Scribe_Values.Look(ref known, "PhobosKnown");
        Scribe_References.Look(ref road, "PhobosRoad");
        Scribe_Deep.Look(ref met, "PhobosMet");
        Scribe_Values.Look(ref metLeft, "PhobosMetLeft");
    }
}

/// <summary>The raids our mods have held and not yet let go (Framework 0.383.0). Saved; a handful at most.</summary>
public sealed class GameComponent_PhobosRaidHolds : GameComponent
{
    List<PhobosHeldRaid> held = new();

    public GameComponent_PhobosRaidHolds(Game game) { }

    public static GameComponent_PhobosRaidHolds? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosRaidHolds>();

    internal PhobosHeldRaid Add(FiringIncident fi, int fireTick)
    {
        Prune();
        var raid = new PhobosHeldRaid(fi, fireTick);
        held.Add(raid);
        return raid;
    }

    /// <summary>The held raid this place on the world map stands for (Framework 0.861.0), or null once it has come or turned back.</summary>
    internal PhobosHeldRaid? At(WorldObject place)
    {
        Prune();
        foreach (PhobosHeldRaid raid in held)
            if (raid.road == place) return raid;
        return null;
    }

    /// <summary>The columns of the raids held now (Framework 0.865.0).</summary>
    internal IEnumerable<WorldObject_PhobosRaidColumn> Columns()
    {
        foreach (PhobosHeldRaid raid in held)
            if (raid.road is WorldObject_PhobosRaidColumn { Destroyed: false } column) yield return column;
    }

    /// <summary>The held raid this firing lets go, or null.</summary>
    internal PhobosHeldRaid? Find(FiringIncident fi)
    {
        if (held.Count == 0) return null;
        Prune();
        foreach (PhobosHeldRaid raid in held)
        {
            if (raid.met == null && raid.Matches(fi)) return raid;
        }
        return null;
    }

    internal void Remove(PhobosHeldRaid raid)
    {
        held.Remove(raid);
        // Framework 0.861.0: a column whose raid has come or turned back leaves the world map with it.
        if (raid.road is WorldObject_PhobosRaidColumn { Destroyed: false } column) column.Destroy();
    }

    /// <summary>Whether a raid held now became the plan of this number (D1, D4): a walk along the few held.</summary>
    internal bool Names(int planId)
    {
        if (planId < 0) return false;
        foreach (PhobosHeldRaid raid in held)
            if (raid.plan == planId) return true;
        return false;
    }

    void Prune()
    {
        int now = Verse.Find.TickManager.TicksGame;
        // Framework 0.861.0: a raid being fought on the road whose fight is no longer in the world goes on to the colony; it is never lost.
        foreach (PhobosHeldRaid raid in held)
            if (raid is { met: { } firing, map: not null } && raid.road is not { Destroyed: false }) RaidHolds.PutBack(raid, firing);
        held.RemoveAll(raid => raid.Expired(now));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref held, "PhobosRaidHolds_Held", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            held ??= new List<PhobosHeldRaid>();
            held.RemoveAll(raid => raid == null || raid.def == null || raid.map == null);
            foreach (PhobosHeldRaid raid in held)
                if (raid.road != null && Seen.Wants("world.raid-column-loaded", null, raid.met == null ? "on the road" : "in the fight"))
                    Seen.Note("world.raid-column-loaded", null, raid.faction?.Name ?? "", raid.met == null ? "on the road" : "in the fight");
        }
    }
}

/// <summary>
/// Opens the release while the game's queue fires a raid one of our mods held (Framework 0.383.0): a prefix and finalizer on
/// <see cref="Storyteller.TryFire"/>, which only look, never skip it. When the raid comes, its record goes.
/// </summary>
[HarmonyPatch(typeof(Storyteller), nameof(Storyteller.TryFire))]
internal static class Patch_Storyteller_TryFire_RaidHolds
{
    static void Prefix(FiringIncident fi, bool queued, out PhobosHeldRaid? __state)
    {
        __state = null;
        if (!queued || fi?.def == null || GameComponent_PhobosRaidHolds.Current?.Find(fi) is not { } raid) return;
        __state = raid;
        RaidHomes.Keep(fi.parms, raid.home);
        Operations.AttackPlans.Relink(fi.parms, raid.plan);
        RaidHolds.BeginRelease();
    }

    static void Finalizer(PhobosHeldRaid? __state, bool __result)
    {
        if (__state == null) return;
        RaidHolds.EndRelease();
        if (__result) GameComponent_PhobosRaidHolds.Current?.Remove(__state);
    }
}

/// <summary>
/// Dubs Rimatomics lets its held raids go from RimatomicsResearch.IncidentQueueTick, through Storyteller.TryFire as a fresh firing
/// (read 28 Nov 2026). Everything it fires there has had its hold, so the release is open for it. Only with Rimatomics active.
/// </summary>
[HarmonyPatch]
internal static class Patch_Rimatomics_IncidentQueueTick_RaidHolds
{
    const string TypeName = "Rimatomics.RimatomicsResearch";

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.Rimatomics) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.TypeByName(TypeName) is { } type ? AccessTools.Method(type, "IncidentQueueTick") : null;

    static void Prefix() => RaidHolds.BeginRelease();

    static void Finalizer() => RaidHolds.EndRelease();
}

/// <summary>
/// Dubs Rimatomics' ATOM hold (RimatomicsResearch.DonkeyRubarb, read 28 Nov 2026) is skipped for a raid already held, leaving its answer
/// "let the raid come" as the caller set it. A prefix that skips the original: the reason is the one-hold rule above, and nothing else of
/// Rimatomics' changes. Only with Rimatomics active.
/// </summary>
[HarmonyPatch]
internal static class Patch_Rimatomics_DonkeyRubarb_RaidHolds
{
    const string TypeName = "Rimatomics.RimatomicsResearch";

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.Rimatomics) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.TypeByName(TypeName) is { } type ? AccessTools.Method(type, "DonkeyRubarb") : null;

    static bool Prefix()
    {
        if (!RaidHolds.Releasing) return true;
        RaidHolds.NoteStoodDown("Rimatomics");
        return false;
    }
}

/// <summary>
/// Fortified Features Framework holds a falling drop pod when a radar of a faction hostile to its crew runs on the map, asking
/// MapComponent_AirDefense.ResolveDefender which faction catches it (read 28 Nov 2026). While a raid already held arrives, nobody catches
/// it. Missiles ask the same question, but never while a raid is being let go. Only with Fortified Features Framework active.
/// </summary>
[HarmonyPatch]
internal static class Patch_Fortified_ResolveDefender_RaidHolds
{
    const string TypeName = "Fortified.MapComponent_AirDefense";

    static bool Prepare() => OptionalMods.IsActive(OptionalMods.FortifiedFeatures) && TargetMethod() != null;

    static MethodBase? TargetMethod() =>
        AccessTools.TypeByName(TypeName) is { } type ? AccessTools.Method(type, "ResolveDefender", new[] { typeof(Faction) }) : null;

    static void Postfix(ref Faction? __result)
    {
        if (!RaidHolds.Releasing || __result == null) return;
        __result = null;
        RaidHolds.NoteStoodDown("Fortified");
    }
}

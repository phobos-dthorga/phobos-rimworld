using System.Collections.Generic;
using HarmonyLib;
using IRBM;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Irbm;

/// <summary>
/// Our interceptor silos meet InterRim Ballistic Missile's warheads (Signals and Society 0.515.0, Framework 0.759.0;
/// docs/development/strategic-submarine-tubes.md, TB25). Its missiles are world objects (<c>WorldObject_Missile</c>), and our radars already
/// see them (<see cref="IrbmRadar"/>), so the Framework's missile defence is given them as one more source of incoming missiles: every one of
/// another faction hostile to the colony, flying at the colony's side as IRBM itself judges it (<c>IsIncoming</c>), not an anti-air missile,
/// and not yet stopped. The defence decides by its own sums (two at a warhead, no dice: card tb-interception). IRBM's missiles have no fixed
/// arrival time: they fly in stages of steady acceleration, so the time left is worked out from where each is, how fast it goes and its
/// stages, by <see cref="StagedFlightRule"/> (exact while it keeps to them).
/// <para>A warhead our interceptors engage is stopped when they meet it, or at the moment it would arrive if that comes first: it is taken out
/// of the world, as IRBM's own interceptors take one out, so it never lands and IRBM sends no letter for it; ours says what was stopped. IRBM's
/// own interceptors keep working beside ours: one that meets it first takes it out by IRBM's own roll, and ours then have nothing to meet.</para>
/// <para>Saved: when an engaged warhead is to be stopped, and by whom, on IRBM's own missile (<c>PhobosStoppedAt</c>, <c>PhobosStoppedBy</c>),
/// which IRBM ignores if this mod is removed. Cost: nothing while no IRBM missile flies; while one does, one look along a short list each time
/// a ready silo asks (every 250 ticks), and a dictionary's count each tick a missile flies.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class IrbmInterception
{
    /// <summary>IRBM's missiles in flight, kept as they are added (and once from the world after a load), let go once destroyed.</summary>
    static readonly List<WorldObject_Missile> flying = new();
    static readonly Dictionary<WorldObject_Missile, (int tick, string by)> stops = new();
    static World? seededFor;

    static readonly AccessTools.FieldRef<WorldObjectComp_Missile, float> TotalArc = AccessTools.FieldRefAccess<WorldObjectComp_Missile, float>("totalArcLength");
    static readonly AccessTools.FieldRef<WorldObjectComp_Missile, float[]> StageEnds = AccessTools.FieldRefAccess<WorldObjectComp_Missile, float[]>("stageEndDistances");
    static readonly AccessTools.FieldRef<WorldObjectComp_Missile, float[]> Accelerations = AccessTools.FieldRefAccess<WorldObjectComp_Missile, float[]>("scaledAccelerations");

    static IrbmInterception() => MissileDefence.Register(new Source());

    internal static void Added(WorldObject_Missile missile)
    {
        if (!flying.Contains(missile)) flying.Add(missile);
    }

    /// <summary>The list, true to the world now: seeded once for each world loaded, then pruned of the destroyed.</summary>
    static List<WorldObject_Missile> Flying()
    {
        World? world = Find.World;
        if (world != seededFor)
        {
            seededFor = world;
            flying.Clear();
            if (world != null)
                foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
                    if (place is WorldObject_Missile missile) flying.Add(missile);
            // Stops of an earlier game's missiles are let go; this one's were read back as its missiles loaded.
            foreach (WorldObject_Missile gone in new List<WorldObject_Missile>(stops.Keys))
                if (!flying.Contains(gone)) stops.Remove(gone);
        }
        flying.RemoveAll(static one => one == null || one.Destroyed);
        return flying;
    }

    /// <summary>Whether our defence should weigh it: another faction's warhead, hostile, at the colony's side, not stopped already.</summary>
    static bool Threat(WorldObject_Missile missile) =>
        !missile.Destroyed && !missile.isAntiAir && missile.Faction is { } faction && faction != Faction.OfPlayer && faction.HostileTo(Faction.OfPlayer)
        && missile.MissileComp is { IsIncoming: true, isAntiAirMode: false } && !stops.ContainsKey(missile);

    /// <summary>Ticks before it comes down, by its stages' sums; null while its flight is not laid out yet, or where it would never arrive.</summary>
    static int? TicksLeft(WorldObjectComp_Missile comp)
    {
        float total = TotalArc(comp);
        if (total <= 0f || comp.bodyDef?.stages is not { Count: > 0 } stages) return null;
        float[]? ends = StageEnds(comp), accelerations = Accelerations(comp);
        var endsAt = new double[stages.Count];
        var accelerationOf = new double[stages.Count];
        for (int i = 0; i < stages.Count; i++)
        {
            endsAt[i] = ends != null && i < ends.Length ? ends[i] : stages[i].endProgress * total;
            accelerationOf[i] = accelerations != null && i < accelerations.Length ? accelerations[i] : stages[i].acceleration;
        }
        double? steps = StagedFlightRule.StepsLeft(comp.distanceTraveled, comp.currentSpeed, comp.currentStageIndex, endsAt, accelerationOf, total);
        return steps is { } left ? Mathf.Max(1, Mathf.CeilToInt((float)left)) : null;
    }

    static void Stop(WorldObject_Missile missile, int tick, string by)
    {
        if (stops.ContainsKey(missile)) return;
        stops[missile] = (tick, by);
        RadioMod.Logger.Info($"Our interceptors were sent at {missile.Label} ({missile.Faction?.Name ?? "no faction"}), to meet it at tick {tick}.");
    }

    /// <summary>Whether this missile is to be stopped now: at its meeting tick, or (<paramref name="arriving"/>) as it would arrive.</summary>
    internal static bool StopsNow(WorldObject_Missile missile, bool arriving)
    {
        if (stops.Count == 0 || !stops.TryGetValue(missile, out (int tick, string by) stop)) return false;
        if (!arriving && Find.TickManager.TicksGame < stop.tick) return false;
        stops.Remove(missile);
        string place = WorldPlaces.Describe(missile.destinationTile);
        MissileDefence.TellStopped(place, stop.by, new GlobalTargetInfo(missile.destinationTile), theirs: true);
        if (Seen.Wants("radio.irbm-missile-stopped", null, arriving ? "arriving" : "met"))
            Seen.Note("radio.irbm-missile-stopped", null, missile.Label + " bound for " + place, arriving ? "arriving" : "met");
        missile.Destroy();
        return true;
    }

    internal static void Save(WorldObjectComp_Missile comp)
    {
        if (comp.parent is not WorldObject_Missile missile) return;
        int tick = -1;
        string by = "";
        if (Scribe.mode == LoadSaveMode.Saving && stops.TryGetValue(missile, out (int tick, string by) stop)) (tick, by) = stop;
        Scribe_Values.Look(ref tick, "PhobosStoppedAt", -1);
        Scribe_Values.Look(ref by, "PhobosStoppedBy", "");
        if (Scribe.mode == LoadSaveMode.LoadingVars && tick >= 0) stops[missile] = (tick, by ?? "");
    }

    sealed class Source : IIncomingMissileSource
    {
        public bool Any
        {
            get
            {
                List<WorldObject_Missile> all = Flying();
                for (int i = 0; i < all.Count; i++)
                    if (Threat(all[i])) return true;
                return false;
            }
        }

        public void Collect(List<IncomingMissile> into)
        {
            int now = Find.TickManager.TicksGame;
            foreach (WorldObject_Missile missile in Flying())
            {
                if (!Threat(missile) || TicksLeft(missile.MissileComp) is not { } left) continue;
                WorldObject_Missile one = missile;
                into.Add(new IncomingMissile { Key = one, Target = one.destinationTile, ArrivesTick = now + left, Stop = (tick, by) => Stop(one, tick, by) });
            }
        }
    }
}

/// <summary>An IRBM missile joins our list as it is added to the world (Signals and Society 0.515.0, TB25): a postfix, so nothing of IRBM's changes.</summary>
[HarmonyPatch(typeof(WorldObject_Missile), nameof(WorldObject_Missile.PostAdd))]
public static class IrbmMissileAddedPatch
{
    public static void Postfix(WorldObject_Missile __instance) => IrbmInterception.Added(__instance);
}

/// <summary>A warhead our interceptors engaged is taken out when they meet it (Signals and Society 0.515.0, TB25). A prefix that skips IRBM's
/// flight for that tick only when the warhead is taken out, as it then no longer flies; every other tick, and every missile not engaged, flies
/// as IRBM flies it.</summary>
[HarmonyPatch(typeof(WorldObjectComp_Missile), nameof(WorldObjectComp_Missile.CompTick))]
public static class IrbmMissileTickPatch
{
    public static bool Prefix(WorldObjectComp_Missile __instance) => __instance.parent is not WorldObject_Missile missile || !IrbmInterception.StopsNow(missile, arriving: false);
}

/// <summary>A warhead our interceptors engaged never arrives (Signals and Society 0.515.0, TB25): where it would come down before they meet it
/// (its stages' sums ran short), it is taken out as it arrives. A prefix that skips IRBM's arrival, and with it its payload and its letter, for
/// that warhead only: the defence's sums said it is stopped (card tb-interception), and our letter says so.</summary>
[HarmonyPatch(typeof(WorldObject_Missile), nameof(WorldObject_Missile.OnArrived))]
public static class IrbmMissileArrivedPatch
{
    public static bool Prefix(WorldObject_Missile __instance) => !IrbmInterception.StopsNow(__instance, arriving: true);
}

/// <summary>When an engaged warhead is to be stopped is saved on IRBM's own missile (Signals and Society 0.515.0, TB25): a postfix writing two keys
/// of ours, which IRBM never reads, so a save from between launch and meeting keeps the stop.</summary>
[HarmonyPatch(typeof(WorldObjectComp_Missile), nameof(WorldObjectComp_Missile.PostExposeData))]
public static class IrbmMissileSavePatch
{
    public static void Postfix(WorldObjectComp_Missile __instance) => IrbmInterception.Save(__instance);
}

using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// By road only with a pool (Framework 0.800.0; FA38 in docs/development/faction-attacks.md, slice fa-s4). VehicleRaid Framework still decides whether a
/// raid brings vehicles (its own chance) and picks them from its own lists by the raid's points; a pick the raid's home town does not have at home is
/// refused, as many of each kind as it has, so VehicleRaid moves on to its next pick, and a raid from a town with none brings none. The same holds for
/// the vehicles standing at a town whose map is made: only what is at home. A raid with no home known (a quest's, one from no town) is VehicleRaid's
/// as before. Nothing here makes, sizes or times a raid (src/AGENTS.md): it says which of the town's vehicles come.
/// <para>Behind "Enemies plan their raids" (the way in from real means) and "A beaten raid weakens the town it came from" (the pools). Soft: every member is read by
/// name from VehicleRaid's 28 Nov 2026 build; without it nothing is patched.</para>
/// <para>Cost: once per raid or town map, the home asked; once per vehicle VehicleRaid prepares, one look along the town's pool.</para>
/// </summary>
public static class MotorPoolPicks
{
    internal const string PrepareRaid = "VehicleRaidFramework.Patch_NaturalRaidVehicleInjector:PrepareResolvedRaid";
    internal const string SpawnAtTown = "VehicleRaidFramework.VRF_SettlementSpawnHelper:SpawnVehiclesDeferred";
    internal const string Prepare = "VehicleRaidFramework.VRF_VehiclePreparation:Prepare";

    /// <summary>The town whose vehicles are being prepared now, and how many of each kind it has sent so far. Not saved: one call's scope.</summary>
    [ThreadStatic] static Settlement? town;
    [ThreadStatic] static Dictionary<ThingDef, int>? sent;
    [ThreadStatic] static bool raid;

    /// <summary>Whether raids' means come from their towns' pools: "Enemies plan their raids" and "A beaten raid weakens the town it came from" both on.
    /// Read by the vehicles' air assault too (FA46).</summary>
    public static bool On => FrameworkMod.Settings.factionsPlanAttacks && MotorPools.On;

    internal static void Begin(Settlement? home, bool forRaid)
    {
        town = On ? home : null;
        raid = forRaid;
        // Whatever is due to come back or be traded is done now, before the first pick (Framework 0.856.0).
        MotorPools.Of(town);
        (sent ??= new Dictionary<ThingDef, int>()).Clear();
    }

    internal static void End()
    {
        if (town != null && Seen.Wants("world.motor-pool-sent", null, raid ? "raid" : "town"))
            Seen.Note("world.motor-pool-sent", null, town.LabelCap + ": " + Sent() + " of " + MotorPools.AtHome(town).Count + " at home", raid ? "raid" : "town",
                new[] { new KeyValuePair<string, double>("sent", Sent()) });
        town = null;
        sent?.Clear();
    }

    /// <summary>How many vehicles the town in scope has sent so far.</summary>
    static int Sent()
    {
        int count = 0;
        if (sent != null) foreach (int each in sent.Values) count += each;
        return count;
    }

    /// <summary>Whether VehicleRaid may prepare one more of this kind for the town in scope: true with no town in scope.</summary>
    internal static bool May(ThingDef? def)
    {
        // Framework 0.861.0 (FA30, FA39): a raid met on the road is a column, and only what drives is in it.
        if (def != null && RaidColumns.Meeting && RoadParties.Vehicles?.ByLand(def) == false) return false;
        if (town == null || def == null) return true;
        sent!.TryGetValue(def, out int already);
        if (already >= MotorPools.AtHome(town, def))
        {
            if (Seen.Wants("world.motor-pool-refused", null)) Seen.Note("world.motor-pool-refused", null, town.LabelCap + ": no " + def.LabelCap + " at home");
            return false;
        }
        sent[def] = already + 1;
        return true;
    }
}

/// <summary>A raid's vehicles are being prepared: its home town's pool is in scope (Framework 0.800.0, FA38). A prefix and a finalizer that only set and clear it.</summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_PrepareResolvedRaid_MotorPool
{
    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method(MotorPoolPicks.PrepareRaid);

    static void Prefix(IncidentParms parms, bool debugTest) => MotorPoolPicks.Begin(debugTest ? null : RaidHomes.For(parms), forRaid: true);

    static void Finalizer() => MotorPoolPicks.End();
}

/// <summary>A town's own vehicles are being put on its map: its pool is in scope (Framework 0.800.0, FA38). A prefix and a finalizer that only set and clear it.</summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_SpawnVehiclesDeferred_MotorPool
{
    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method(MotorPoolPicks.SpawnAtTown);

    /// <summary>Only a town's own vehicles: VehicleRaid also calls this for quest sites and caravans, whose maps are no town of that faction's.</summary>
    static void Prefix(Map map, Faction faction) =>
        MotorPoolPicks.Begin(map?.Parent is Settlement town && town.Faction == faction ? town : null, forRaid: false);

    static void Finalizer() => MotorPoolPicks.End();
}

/// <summary>
/// One vehicle is about to be made for VehicleRaid (Framework 0.800.0, FA38). <b>A prefix that skips the original</b>, the recorded reason: a vehicle the
/// town in scope does not have at home must not be made at all, and VehicleRaid takes a null as "could not prepare" and moves on to its next pick (its raid
/// list drops that pick; a town's list goes on to its next entry). Its result type is VehicleRaid's own and internal, so the skipped call's result is left at
/// its default, null. Outside a scope it never skips.
/// </summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_Prepare_MotorPool
{
    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method(MotorPoolPicks.Prepare);

    static bool Prefix(object[] __args) => MotorPoolPicks.May(__args.Length > 0 ? __args[0] as ThingDef : null);
}

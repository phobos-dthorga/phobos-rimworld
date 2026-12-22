using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>What the colony may expect of a town's vehicles (Framework 0.543.0, VR11): about how many it keeps when it keeps any, how likely that is, and of what kinds.
/// Since Framework 0.799.0 (FA37) a town's pool is kept: <paramref name="About"/> is then how many are at home, <paramref name="Chance"/> 1, and <paramref name="Full"/>
/// how many it keeps in full (-1 for a guess, as before).</summary>
public sealed record TownVehicleGuess(int About, float Chance, IReadOnlyList<string> Kinds, int Full = -1);

/// <summary>
/// A town's vehicles under VehicleRaid Framework, and which town a raid vehicle came from (Framework 0.543.0; docs/development/vehicleraid-tie-in.md,
/// VR11 to VR13 and VR15, on the owner's word of 8 Dec 2026). Its budget for the vehicles waiting at a town is the same for every town of a faction
/// (its settings' figure, plus the player's own wealth ÷ 50); here it follows the town, by <see cref="TownVehicleRule"/>: its people (LR28), the
/// fighters it still has after beaten raids (LM3, <see cref="TownLosses.DefenderShare"/>) and the storyteller's say (<see cref="StoryMercy.Share"/>,
/// which only ever softens). Raids are never touched: the storyteller chose them.
/// <para>A soft dependency: every member is read by name from its 28 Nov 2026 build (VRF_CaravanBudgetUtility.GetBudget, VRF_ContextVehicleCandidates.GetEligible,
/// Patch_CaravanAmbushVehicleInjector.BuildSpawnList, VRF_ModSettings.SettlementVehicleSpawnChance, LordJob_VehicleRaid.naturalRaidLord); without the mod each
/// lookup is null and nothing changes. Behind "A beaten raid weakens the town it came from", whose losses it reads.</para>
/// <para>Cost: the budget, one sum when a town's map is made; a guess, one seeded roll of its list when a town's sheet is read; a vehicle's town, one look
/// along a short list, kept for a game hour.</para>
/// </summary>
public static class TownVehicles
{
    internal const string Budget = "VehicleRaidFramework.VRF_CaravanBudgetUtility:GetBudget";

    static bool read;
    static PropertyInfo? settings;
    static MethodInfo? factionConfig, eligible, spawnList, budget, cost, choose;
    static FieldInfo? settlementChance, naturalLord;
    static object? settlementContext;

    static bool Ready()
    {
        if (!read)
        {
            read = true;
            settings = AccessTools.Property(AccessTools.TypeByName("VehicleRaidFramework.VRF_Mod"), "Settings");
            if (settings != null)
            {
                factionConfig = AccessTools.Method("VehicleRaidFramework.VRF_ModSettings:GetFactionConfig", new[] { typeof(string) });
                eligible = AccessTools.Method("VehicleRaidFramework.VRF_ContextVehicleCandidates:GetEligible");
                spawnList = AccessTools.Method("VehicleRaidFramework.Patch_CaravanAmbushVehicleInjector:BuildSpawnList");
                budget = AccessTools.Method(Budget);
                // Framework 0.856.0: only a changed vehicle's pick reads these two; without them the old kind comes back.
                cost = AccessTools.Method("VehicleRaidFramework.VRF_ContextVehicleCandidates:GetCost");
                choose = AccessTools.Method("VehicleRaidFramework.VRF_ContextVehicleCandidates:Choose");
                settlementChance = AccessTools.Field("VehicleRaidFramework.VRF_ModSettings:SettlementVehicleSpawnChance");
                naturalLord = AccessTools.Field("VehicleRaidFramework.LordJob_VehicleRaid:naturalRaidLord");
                Type? context = AccessTools.TypeByName("VehicleRaidFramework.VRF_SpawnContext");
                settlementContext = context != null && Enum.IsDefined(context, "Settlement") ? Enum.Parse(context, "Settlement") : null;
                if (factionConfig == null || eligible == null || spawnList == null || budget == null || settlementChance == null || naturalLord == null || settlementContext == null)
                {
                    FrameworkMod.Logger.WarnOnce("VehicleRaid Framework's settlement vehicles have changed: towns no longer size their vehicles, and their sheets say nothing of them.");
                    settings = null;
                }
            }
        }
        return settings != null;
    }

    static bool On => FrameworkMod.Settings.beatenRaidsWeaken;

    /// <summary>The share of VehicleRaid's budget this town keeps (VR12).</summary>
    public static double ShareOf(Settlement town) =>
        TownVehicleRule.Share(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople, TownLosses.DefenderShare(town), StoryMercy.Share());

    /// <summary>The town whose vehicles a map's budget is for: the town itself, or for an outpost the nearest town of its faction (as a raid's home is chosen). Null for anything else.</summary>
    internal static Settlement? TownFor(Map? map)
    {
        if (map?.Parent is Settlement { Faction.IsPlayer: false } town) return town;
        if (map?.Parent is Site { Faction: { IsPlayer: false } faction } site) return RaidHomes.Pick(site.Tile, faction, site.ID);
        return null;
    }

    /// <summary>VehicleRaid's budget for a town's waiting vehicles, made the town's own (VR12). Only while a map of a town or an outpost is being made.</summary>
    internal static void Sized(Map? map, ref float result)
    {
        if (!On || result <= 0f || TownFor(map) is not { } town) return;
        double share = ShareOf(town);
        if (Math.Abs(share - 1.0) < 0.001) return;
        float before = result;
        result = (float)(before * share);
        if (Seen.Wants("world.town-vehicles-sized", null))
            Seen.Note("world.town-vehicles-sized", null, town.LabelCap + ": " + before.ToString("0") + " to " + result.ToString("0"), null,
                new[] { new KeyValuePair<string, double>("share", share) });
    }

    /// <summary>
    /// What may be expected of a town's vehicles (VR11): about how many it keeps when it keeps any, the chance it does, and the kinds. Null without VehicleRaid,
    /// or when its faction keeps none. The same seeded roll each time, so the sheet does not change while nothing changes.
    /// </summary>
    public static TownVehicleGuess? Guess(Settlement town)
    {
        // Framework 0.799.0 (FA37): what is kept, at home now.
        if (MotorPools.Of(town) is { } pool)
        {
            if (pool.Full == 0) return null;
            var home = new List<string>();
            foreach (ThingDef def in MotorPools.AtHome(town))
                if (!home.Contains(def.LabelCap)) home.Add(def.LabelCap);
            return new TownVehicleGuess(pool.AtHome, 1f, home, pool.Full);
        }
        if (Roll(town, out float chance) is not { Count: > 0 } defs) return null;
        var kinds = new List<string>();
        foreach (ThingDef def in defs)
            if (!kinds.Contains(def.LabelCap)) kinds.Add(def.LabelCap);
        return new TownVehicleGuess(defs.Count, chance, kinds);
    }

    /// <summary>
    /// The vehicles a town keeps (Framework 0.553.0, for MD17's truck): the same seeded roll as <see cref="Guess"/>, one def for each vehicle, so what its sheet
    /// promises is what it can send. Empty without VehicleRaid, or when its faction keeps none.
    /// <para>Since Framework 0.799.0 (FA37), with pools kept: the vehicles at home now.</para>
    /// </summary>
    public static IReadOnlyList<ThingDef> Keeps(Settlement town) =>
        MotorPools.On ? MotorPools.AtHome(town) : Roll(town, out _) ?? (IReadOnlyList<ThingDef>)Array.Empty<ThingDef>();

    /// <summary>
    /// The vehicles a town's kept pool starts with (Framework 0.799.0, FA37): whether it keeps any, by VehicleRaid's own settlement chance taken once with the
    /// town's own seed, and then the same seeded roll of its list as <see cref="Guess"/> made, at the town's size before any losses. Null without VehicleRaid
    /// or when its faction keeps none; empty when the town keeps none. [A] The once-only chance is the seed of the town's first state, as the record says:
    /// nothing after it rolls.
    /// </summary>
    internal static List<ThingDef>? FirstRoll(Settlement town)
    {
        if (Roll(town, out float chance, TownVehicleRule.Size(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople)) is not { } defs) return null;
        Rand.PushState(Gen.HashCombineInt(town.ID, 104729));
        bool keeps;
        try { keeps = Rand.Chance(chance); }
        finally { Rand.PopState(); }
        return keeps ? defs : new List<ThingDef>();
    }

    /// <summary>
    /// The kind to stand in one vehicle's place in a town's pool, from VehicleRaid's settlement list as it is today (Framework 0.856.0, card fa-pool-new-kinds):
    /// one whose cost fits the room the place leaves in the town's budget, or is no more than the old one's (<see cref="MotorPoolRule.Room"/>), picked by
    /// VehicleRaid's own rule with the seed. Null without VehicleRaid, or when nothing fits.
    /// </summary>
    /// <param name="others">The Def names of the pool's other vehicles, one for each.</param>
    internal static ThingDef? PickOne(Settlement town, List<string> others, string old, int seed, bool onlyNew)
    {
        if (!Ready() || cost == null || choose == null) return null;
        try
        {
            if (Candidates(town, out _, out object? config) is not { } candidates) return null;
            var costs = new Dictionary<string, float>();
            foreach (object? each in candidates)
                if (each is ITuple { Length: >= 3 } tuple && tuple[2] is ThingDef def) costs.TryAdd(def.defName, CostOf(tuple));
            double kept = 0;
            foreach (string other in others) kept += costs.GetValueOrDefault(other);
            double size = TownVehicleRule.Size(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople);
            double room = MotorPoolRule.Room(BudgetOf(config) * size, kept, costs.GetValueOrDefault(old));
            // The same kind of list as VehicleRaid's own, whose types are internal, for its own choice among them.
            var fit = (IList)Activator.CreateInstance(candidates.GetType())!;
            foreach (object? each in candidates)
                if (each is ITuple { Length: >= 3 } tuple && tuple[2] is ThingDef def && CostOf(tuple) <= room
                    && !(onlyNew && (def.defName == old || others.Contains(def.defName)))) fit.Add(each);
            if (fit.Count == 0) return null;
            Rand.PushState(seed);
            try { return (choose.Invoke(null, new object[] { fit }) as ITuple)?[2] as ThingDef; }
            finally { Rand.PopState(); }
        }
        catch (Exception)
        {
            return null;
        }
    }

    static float CostOf(ITuple candidate) => cost!.Invoke(null, new[] { candidate[0], candidate[1] }) is float each ? each : 0f;

    static float BudgetOf(object? config) => budget!.Invoke(null, new object?[] { config, settlementContext, null, null }) is float each ? each : 0f;

    /// <summary>VehicleRaid's settlement list for the town's faction, with its chance and its settings for the faction; null when it keeps none.</summary>
    static IList? Candidates(Settlement town, out float chance, out object? config)
    {
        chance = 0f;
        config = null;
        if (town.Faction is not { IsPlayer: false } faction || settings!.GetValue(null) is not { } all
            || settlementChance!.GetValue(all) is not float rolled || rolled <= 0f) return null;
        chance = rolled;
        config = factionConfig!.Invoke(all, new object[] { faction.def.defName });
        return config != null && eligible!.Invoke(null, new[] { config, settlementContext! }) is IList { Count: > 0 } candidates ? candidates : null;
    }

    static List<ThingDef>? Roll(Settlement town, out float chance, double? share = null)
    {
        chance = 0f;
        if (!Ready()) return null;
        try
        {
            if (Candidates(town, out chance, out object? config) is not { } candidates) return null;
            float sized = (float)(BudgetOf(config) * (share ?? (On ? ShareOf(town) : 1.0)));
            Rand.PushState(Gen.HashCombineInt(town.ID, 7919));
            IList? list;
            try { list = spawnList!.Invoke(null, new object[] { config!, candidates, sized }) as IList; }
            finally { Rand.PopState(); }
            if (list == null) return null;
            var defs = new List<ThingDef>();
            foreach (object? each in list)
                if (each is ITuple { Length: >= 3 } tuple && tuple[2] is ThingDef def) defs.Add(def);
            return defs;
        }
        catch (Exception)
        {
            return null;
        }
    }

    sealed class Kept { public Settlement? town; public int until; }
    static readonly ConditionalWeakTable<Pawn, Kept> homes = new();

    /// <summary>
    /// The town a raid vehicle of VehicleRaid's came from (VR13, VR15): the home of the raid its group rides with (LM1), else of the latest raid of its faction still
    /// watched. Null for anything that is not one of its raid vehicles, or with no raid home known. Kept for a game hour.
    /// </summary>
    public static Settlement? HomeOf(Pawn? vehicle) => vehicle == null ? null : HomeOf(vehicle, vehicle.GetLord(), vehicle.Faction);

    /// <summary>
    /// The town a raid group is from (Framework 0.546.0, for a VehicleRaid vehicle's crew): a raid vehicle's own group by <see cref="HomeOf(Pawn)"/>'s rule, or any group with
    /// the raid's own people in it. Null with neither.
    /// </summary>
    internal static Settlement? HomeOfGroup(Lord group, Faction faction)
    {
        if (group.LordJob?.GetType().FullName == "VehicleRaidFramework.LordJob_VehicleRaid" && Ready())
            return TownLosses.HomeOfRaid((naturalLord!.GetValue(group.LordJob) as Lord)?.ownedPawns, faction);
        return TownLosses.HomeOfRaid(group.ownedPawns, faction, latestToo: false);
    }

    internal static Settlement? HomeOf(Pawn vehicle, Lord? lord, Faction? faction)
    {
        if (!On || lord?.LordJob == null || faction == null || faction.IsPlayer || !Ready() || lord.LordJob.GetType().FullName != "VehicleRaidFramework.LordJob_VehicleRaid") return null;
        int now = Find.TickManager.TicksGame;
        if (homes.TryGetValue(vehicle, out Kept? kept) && kept.until > now && kept.town is { Destroyed: false }) return kept.town;
        Lord? infantry = naturalLord!.GetValue(lord.LordJob) as Lord;
        Settlement? home = TownLosses.HomeOfRaid(infantry?.ownedPawns, faction);
        homes.AddOrUpdate(vehicle, new Kept { town = home, until = now + GenDate.TicksPerHour });
        return home;
    }
}

/// <summary>
/// VehicleRaid's budget for a town's waiting vehicles follows the town (Framework 0.543.0, VR12): a postfix on its budget, read only while a town's or an
/// outpost's map is made (the map it is given), so caravan ambushes and raids are untouched. Its lists cannot say this, so it is a patch, on the patch watch
/// (config/patch-watch.json) until it can.
/// </summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_GetBudget_TownVehicles
{
    static bool Prepare() => OptionalMods.IsActive(OptionalMods.VehicleRaid) && TargetMethod() != null;

    static MethodBase? TargetMethod() => AccessTools.Method("VehicleRaidFramework.VRF_CaravanBudgetUtility:GetBudget");

    static void Postfix(object[] __args, ref float __result)
    {
        if (__args.Length < 4 || __args[1]?.ToString() is not ("Settlement" or "Outpost")) return;
        TownVehicles.Sized(__args[3] as Map, ref __result);
    }
}

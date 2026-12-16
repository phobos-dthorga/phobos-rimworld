using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Patching;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// The patches that make a map rest and wake it (Framework 0.726.0; PS2 and PS4 in docs/development/places-that-sleep.md). <b>Every one is out
/// of the game while no place rests</b> (<see cref="SwitchedPatch"/>), so a player who never rests a place runs the game's methods exactly as
/// written. They go in the moment a place rests, and come out at the next frame once none does: never from inside one of the methods they patch.
///
/// <para><b>Skipping prefixes, and why</b> (src/AGENTS.md: a prefix that skips needs a recorded reason): the game has no switch to stop one map
/// ticking, and Custom Base Framework rests its levels the same way. <c>Map.MapPreTick</c>, <c>Map.MapPostTick</c> and <c>Map.MapUpdate</c> are
/// skipped only for a map that rests, and run first, so other mods' bool prefixes on them are skipped there too (Harmony stops at the first
/// that returns false), while their void prefixes and postfixes still run: those were read one by one (config/place-rest.json), and the four
/// that would still change a resting map are skipped below, each by its own method.</para>
/// </summary>
public static class PlaceRestPatches
{
    static readonly Harmony harmony = new(FrameworkMod.PackageId + ".Places");

    static SwitchedPatch Prefix(System.Func<System.Reflection.MethodBase?> find, string patch) =>
        new(harmony, find, prefix: AccessTools.Method(typeof(PlaceRestPatches), patch));

    // The game's own: the two map ticks, the frame update, the tick lists' door, and incidents.
    static readonly SwitchedPatch preTick = Prefix(() => AccessTools.Method("Verse.Map:MapPreTick"), nameof(MapTicks));
    static readonly SwitchedPatch postTick = Prefix(() => AccessTools.Method("Verse.Map:MapPostTick"), nameof(MapTicks));
    static readonly SwitchedPatch update = Prefix(() => AccessTools.Method("Verse.Map:MapUpdate"), nameof(MapUpdate));
    static readonly SwitchedPatch arrivals = new(harmony, () => AccessTools.Method("Verse.TickList:RegisterThing"),
        postfix: AccessTools.Method(typeof(PlaceRestPatches), nameof(Registered)));
    static readonly SwitchedPatch incidents = Prefix(() => AccessTools.Method("RimWorld.IncidentWorker:TryExecute"), nameof(Incident));
    static readonly SwitchedPatch conditions = new(harmony, () => AccessTools.Method("RimWorld.GameCondition:get_AffectedMaps"),
        postfix: AccessTools.Method(typeof(PlaceRestPatches), nameof(AffectedMaps)));
    static readonly SwitchedPatch gameEnds = Prefix(() => AccessTools.Method("Verse.Profile.MemoryUtility:ClearAllMapsAndWorld"), nameof(GameEnds));

    // Other mods' per-map work that skipping the map ticks does not reach (config/place-rest.json, "tie-in"). A mod that is not loaded leaves
    // its patch out, with nothing said: its type is looked for quietly.
    static readonly SwitchedPatch vefTerrain = Prefix(() => OptionalMods.TypeNamed("VEF.Maps.SpecialTerrainList") is { } type
        ? AccessTools.Method(type, "TerrainUpdate") : null, nameof(TerrainOfMap));
    static readonly SwitchedPatch wavesSwimming = Prefix(() => OptionalMods.TypeNamed("RimWorldWaves.Swimming") is { } type
        ? AccessTools.Method(type, "Tick") : null, nameof(OtherModsTick));
    static readonly SwitchedPatch riversDrift = Prefix(() => OptionalMods.TypeNamed("RimWorldRivers.RiverDrift") is { } type
        ? AccessTools.Method(type, "Tick") : null, nameof(OtherModsTick));
    static readonly SwitchedPatch vehicleRaidNudger = Prefix(() => OptionalMods.TypeNamed("VehicleRaidFramework.VehicleNPCJobNudger") is { } type
        ? AccessTools.Method(type, "Tick") : null, nameof(OtherModsTick));

    static readonly SwitchedPatch[] all =
    {
        preTick, postTick, update, arrivals, incidents, conditions, gameEnds, vefTerrain, wavesSwimming, riversDrift, vehicleRaidNudger,
    };

    static bool waitingToComeOut;

    /// <summary>After a place rests or wakes: every patch in while any place rests; out at the next frame once none does.</summary>
    public static void Apply()
    {
        if (PlaceRest.Count > 0)
        {
            waitingToComeOut = false;
            foreach (SwitchedPatch patch in all) patch.Set(true);
        }
        else waitingToComeOut = true;
    }

    /// <summary>Once a frame: takes the patches out if no place has rested since they were last needed.</summary>
    internal static void Settle()
    {
        if (!waitingToComeOut) return;
        waitingToComeOut = false;
        if (PlaceRest.Count > 0) return;
        foreach (SwitchedPatch patch in all) patch.Set(false);
        awakeMaps.Clear();
    }

    /// <summary>Whether the patch that skips the game's map ticks is in, and why not when it should be: for the load line and the debug action.</summary>
    public static string? Problem => preTick.Problem ?? postTick.Problem ?? update.Problem ?? arrivals.Problem;

    // ---- The patches ----

    /// <summary>A resting map's pre-tick and post-tick do not run (PS2).</summary>
    [HarmonyPriority(Priority.First)]
    static bool MapTicks(Map __instance) => !PlaceRest.IsResting(__instance);

    /// <summary>A resting map's frame update does not run, unless the player has just turned to look at it: then it wakes first (PS4).</summary>
    [HarmonyPriority(Priority.First)]
    static bool MapUpdate(Map __instance)
    {
        if (!PlaceRest.IsResting(__instance)) return true;
        if (!PlaceRest.InView(__instance)) return false;
        PlaceRest.Wake(__instance, WakeCause.Viewed);
        return true;
    }

    /// <summary>
    /// The net under everything (PS4): a thing of a resting map put on a tick list by anyone's code wakes the map rather than tick alone. Arrivals
    /// by caravan, pods, shuttle, vehicle or gravship all come this way, as each spawns what it brings.
    /// </summary>
    static void Registered(Thing t)
    {
        if (PlaceRest.Count == 0) return;
        Map? map = t.Map;
        if (map != null && PlaceRest.IsResting(map)) PlaceRest.Wake(map, WakeCause.ThingArrived);
    }

    /// <summary>
    /// An incident aimed at a resting map wakes it before the incident runs (PS4, PS5): the storyteller chose it, and it lands on a living map.
    /// Run last and never skipping, so it reads the target as other mods' prefixes left it (one moves incidents to a signal tower's map), and
    /// one that cancelled the incident has skipped this too: a cancelled incident wakes nothing.
    /// </summary>
    [HarmonyPriority(Priority.Last)]
    static bool Incident(IncidentParms parms)
    {
        if (PlaceRest.Count > 0 && parms?.target is Map map && PlaceRest.IsResting(map)) PlaceRest.Wake(map, WakeCause.Incident);
        return true;
    }

    /// <summary>The awake maps of each condition's own list, by that list, worked out again when places rest or wake or the maps change.</summary>
    sealed class AwakeMaps
    {
        public int version = -1;
        public readonly List<Map> source = new(), awake = new();
    }

    static readonly Dictionary<List<Map>, AwakeMaps> awakeMaps = new();

    /// <summary>
    /// A world-wide condition (a scenario's toxic fallout, a volcanic winter) acts on every map through this list; a resting map is left out of
    /// it (fault-read B7), as its people's own ticks are frozen and toxins would build up on them unseen. It stands as it was, as everything on a
    /// resting map does, and the condition reaches it again the moment it wakes. No list is made a tick: each condition's awake list is kept
    /// and made again only when a place rests or wakes or the maps change.
    /// </summary>
    static void AffectedMaps(ref List<Map> __result)
    {
        if (PlaceRest.Count == 0 || __result == null || __result.Count == 0) return;
        if (!awakeMaps.TryGetValue(__result, out AwakeMaps? kept)) awakeMaps[__result] = kept = new AwakeMaps();
        if (kept.version != PlaceRest.Version || !GenCollection.ListsEqual(kept.source, __result))
        {
            kept.version = PlaceRest.Version;
            kept.source.Clear();
            kept.source.AddRange(__result);
            kept.awake.Clear();
            foreach (Map map in __result)
                if (!PlaceRest.IsResting(map)) kept.awake.Add(map);
        }
        __result = kept.awake;
    }

    /// <summary>
    /// The game is ending, to the main menu or a load (fault-read B11): the resting maps are forgotten, so they are not kept in memory, and every
    /// patch but this one comes out now; this one comes out at the next game's first frame (never from inside the method it patches).
    /// </summary>
    static void GameEnds()
    {
        PlaceRest.Clear();
        awakeMaps.Clear();
        foreach (SwitchedPatch patch in all)
            if (patch != gameEnds) patch.Set(false);
    }

    /// <summary>Vanilla Expanded Framework's active terrain (heating, cleaning, healing floors, hot springs) waits on a resting map.</summary>
    static bool TerrainOfMap(Map ___map) => !PlaceRest.IsResting(___map);

    /// <summary>
    /// Another mod's per-map tick that runs from its own postfix on a map tick, which a skipped map tick does not stop: RimWorld: Waves' swimming
    /// (a downed pawn in deep water would drown on a resting map), RimWorld: Living Waters' drift, and VehicleRaid Framework's nudge of raiders'
    /// vehicles. Each takes the map as its one parameter, named map.
    /// </summary>
    static bool OtherModsTick(Map map) => !PlaceRest.IsResting(map);
}

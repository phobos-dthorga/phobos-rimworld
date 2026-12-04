using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Phobos.Framework;
using Verse;

namespace Phobos.ApexMechanoidsPatches;

/// <summary>
/// Whether a mech is claimed by a repair station is asked of the map's repair stations, not of every building on it (Patches 0.57.0; temporary,
/// docs/development/temporary-patches.md row 30).
/// <para>
/// The fault, from the owner's recordings of 4 and 5 Dec 2026 (docs/development/performance-savings.md): Apex Mechanoids puts a prefix on the game's
/// "may this mech be repaired", which asks Building_RepairStation.IsPawnClaimedByAnyRepairStation. That goes through every building on the mech's
/// map (ThingRequestGroup.BuildingArtificial) to find the repair stations among them. The game asks it of each mech for its damaged mech alert and
/// for repair work, so a big base with a hundred mechs pays thousands of buildings a hundred times over: about 2.5 s in 60 of the main thread,
/// with no repair station on the map at all.
/// </para>
/// <para>
/// What it does: the one call in that method that fetches the buildings is given the map's repair stations instead, by the kinds of thing whose
/// class is theirs. The author's own loop, its questions and its answer are untouched, and a list with everything else left out gives them the
/// same answer. Nothing is saved or remembered between calls.
/// </para>
/// <para>It stands down where the method is gone, or no longer fetches that list once and looks for stations in it, as a fix of the author's would do.</para>
/// </summary>
public static class RepairStationSearch
{
    const string StationType = "ApexMechanoids.Building_RepairStation";
    const string TargetMethod = "IsPawnClaimedByAnyRepairStation";

    static readonly MethodInfo? thingsInGroup = AccessTools.Method(typeof(ListerThings), nameof(ListerThings.ThingsInGroup), new[] { typeof(ThingRequestGroup) });
    static readonly List<Thing> none = new();

    static Type? station;

    /// <summary>The kinds of thing that are repair stations; null until the game's Defs are loaded, when the whole list is still handed out.</summary>
    static ThingDef[]? kinds;

    /// <summary>The stations of one ask, where a map has several kinds. Read at once by the asker, so one list for each thread is enough.</summary>
    [ThreadStatic] static List<Thing>? gathered;

    /// <summary>Puts the patch in. Returns why it could not, or null.</summary>
    public static string? Apply(Harmony harmony)
    {
        station = OptionalMods.TypeNamed(StationType);
        MethodInfo? target = station == null ? null : AccessTools.Method(station, TargetMethod, new[] { typeof(Pawn), station });
        if (target == null || thingsInGroup == null) return "its repair stations' code has changed";
        List<CodeInstruction> code = PatchProcessor.GetOriginalInstructions(target);
        if (code.Count(Fetches) != 1 || !code.Any(static c => c.opcode == OpCodes.Isinst && Equals(c.operand, station)))
            return "not needed any more, or its code has changed: it no longer looks for stations among all buildings";
        try
        {
            harmony.Patch(target, transpiler: new HarmonyMethod(AccessTools.Method(typeof(RepairStationSearch), nameof(Transpiler))));
            return null;
        }
        catch (Exception error)
        {
            return "the patch did not go in: " + error.GetType().Name + ", " + error.Message;
        }
    }

    static bool Fetches(CodeInstruction code) => code.operand is MethodInfo called && called == thingsInGroup;

    /// <summary>Finds which kinds of thing are repair stations, once the Defs are loaded; how many there are.</summary>
    public static int FindKinds()
    {
        kinds = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(static def => def.thingClass != null && station!.IsAssignableFrom(def.thingClass) && ThingRequestGroup.BuildingArtificial.Includes(def)).ToArray();
        return kinds.Length;
    }

    static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        foreach (CodeInstruction code in instructions)
        {
            if (Fetches(code))
            {
                code.opcode = OpCodes.Call;
                code.operand = AccessTools.Method(typeof(RepairStationSearch), nameof(Stations));
            }
            yield return code;
        }
    }

    /// <summary>In place of the map's whole list of buildings: those of them that are repair stations.</summary>
    public static List<Thing> Stations(ListerThings lister, ThingRequestGroup group)
    {
        if (kinds == null || group != ThingRequestGroup.BuildingArtificial) return lister.ThingsInGroup(group);
        List<Thing> found = none;
        foreach (ThingDef kind in kinds)
        {
            List<Thing> these = lister.ThingsOfDef(kind);
            if (these.Count == 0) continue;
            if (found.Count == 0)
            {
                found = these;
                continue;
            }
            if (!ReferenceEquals(found, gathered))
            {
                gathered ??= new List<Thing>();
                gathered.Clear();
                gathered.AddRange(found);
                found = gathered;
            }
            found.AddRange(these);
        }
        if (found.Count > 0 && Seen.Wants("patches.repair-stations-asked")) Seen.Note("patches.repair-stations-asked", null, found.Count + " on the map");
        return found;
    }
}

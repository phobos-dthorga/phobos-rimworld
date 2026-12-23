using System.Collections.Generic;
using HarmonyLib;
using Phobos.VehicleFrameworkPatches.Rules;
using RimWorld.Planet;
using UnityEngine;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleFrameworkPatches;

/// <summary>
/// TEMPORARY (docs/development/temporary-patches.md, row 34): an aircraft flying to a caravan, or to anything else that moves on the world
/// map, keeps its place over a save and load (Patches 0.66.2). Vehicle Framework aims such a flight at the thing itself, not its tile
/// (FlightNode.GetCenter gives its DrawPos), and starts every flight again as the aircraft loads (AerialVehicleInFlight.ExposeData, in the
/// PostLoadInit pass, calls ResumePathPostLoad, which reads the aircraft's own DrawPos). The game places a moving thing only after every
/// world object has loaded (WorldObjectsHolder.ExposeData calls each SpawnSetup last), so at that moment a caravan's drawn place is still
/// (0, 0, 0), the planet's middle. The aircraft's place is mixed with it by the share of the leg flown and kept: each load pulls it
/// further underground, and a point near the middle is drawn at the middle of the screen wherever the camera looks (the owner's Osprey,
/// 23 Dec 2026, flying to land beside a merchant guild caravan: saved 23.8 from the middle of a planet of radius 100).
/// <para>Two patches. This postfix gives the node's own tile centre whenever the thing's drawn place is beneath the ground, which is only
/// ever while loading; it changes nothing else, and costs one comparison a call. <see cref="FlightLiftedOnLoadPatch"/> mends an aircraft
/// already sunk. Stands down by itself: once Vehicle Framework waits for the world before starting flights again, no drawn place is ever
/// beneath the ground and neither patch acts.</para>
/// </summary>
[HarmonyPatch(typeof(FlightNode), nameof(FlightNode.GetCenter))]
public static class FlightAimOnLoadPatch
{
    public static void Postfix(ref Vector3 __result, Vector3 ___origin)
    {
        if (!SunkFlightRule.Sunk(__result.sqrMagnitude, ___origin.sqrMagnitude)) return;
        __result = ___origin;
        FlightSunkReport.Aimed();
    }
}

/// <summary>
/// TEMPORARY (the same row): an aircraft already pulled underground by earlier loads is stood back on the ground as it loads. The fault
/// only ever shortened its place toward the planet's middle, so its direction from the middle is still where it truly was: the place is
/// lengthened along it to the radius of the aircraft's own tile. A prefix in the PostLoadInit pass, before Vehicle Framework starts the
/// flight again from that place; it never skips the original. An aircraft whose direction is lost too goes over its own tile.
/// </summary>
[HarmonyPatch(typeof(AerialVehicleInFlight), nameof(AerialVehicleInFlight.ExposeData))]
public static class FlightLiftedOnLoadPatch
{
    public static void Prefix(AerialVehicleInFlight __instance)
    {
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        PlanetTile tile = __instance.Tile;
        if (!tile.Valid) return;
        Vector3 centre = Find.WorldGrid.GetTileCenter(tile);
        Vector3 place = __instance.position;
        if (!SunkFlightRule.Sunk(place.sqrMagnitude, centre.sqrMagnitude)) return;
        float lift = (float)SunkFlightRule.Lift(place.magnitude, centre.magnitude);
        __instance.position = lift > 0f ? place * lift : centre;
        FlightSunkReport.Lifted(__instance.Vehicle?.LabelShort ?? __instance.Label, place.magnitude / centre.magnitude);
    }
}

/// <summary>
/// What the two patches did during a load, said once it is over: a save loads off the main thread, where nothing of ours logs or notes.
/// </summary>
static class FlightSunkReport
{
    static readonly object Gate = new();
    static readonly List<string> lifted = new();
    static int aimed;
    static bool waiting;

    internal static void Aimed()
    {
        lock (Gate)
        {
            aimed++;
            Wait();
        }
    }

    internal static void Lifted(string aircraft, float share)
    {
        lock (Gate)
        {
            lifted.Add(aircraft + " (at " + share.ToStringPercent() + " of the ground's radius)");
            Wait();
        }
    }

    static void Wait()
    {
        if (waiting) return;
        waiting = true;
        LongEventHandler.ExecuteWhenFinished(Report);
    }

    static void Report()
    {
        int aims;
        string[] names;
        lock (Gate)
        {
            aims = aimed;
            names = lifted.ToArray();
            aimed = 0;
            lifted.Clear();
            waiting = false;
        }
        if (names.Length > 0)
        {
            VehicleFrameworkPatchesMod.Logger.Info("Stood " + names.Length + " aircraft back on the ground that earlier loads had pulled beneath it: "
                + string.Join(", ", names) + ".");
            if (Seen.Wants("patches.flight-lifted-on-load")) Seen.Note("patches.flight-lifted-on-load", null, string.Join(", ", names));
        }
        if (aims > 0)
        {
            if (VehicleFrameworkPatchesMod.Logger.DebugEnabled)
                VehicleFrameworkPatchesMod.Logger.Debug(aims + " flight aim(s) were asked for before their target was placed; each was given its tile's centre");
            if (Seen.Wants("patches.flight-aim-on-load")) Seen.Note("patches.flight-aim-on-load", null, aims + " aim(s) held to the tile");
        }
    }
}

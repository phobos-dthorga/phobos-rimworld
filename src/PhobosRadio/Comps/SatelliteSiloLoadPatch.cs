using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Notes which kind of satellite a colonist loads into a launch silo (Radio 0.106.0; docs/development/radio-orbit-and-satellites.md, slice 4).
/// The silo takes its satellite as fuel, and the game's refuel keeps only a count, so a prefix (before the items are used up) tells the
/// silo the item's kind. Nothing else is changed; any other refuelable is left alone at the cost of one comp lookup.
/// </summary>
[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.Refuel), new[] { typeof(List<Thing>) })]
public static class SatelliteSiloLoadPatch
{
    public static void Prefix(CompRefuelable __instance, List<Thing> fuelThings)
    {
        if (fuelThings is not { Count: > 0 } || __instance.parent.TryGetComp<CompSatelliteSilo>() is not { } silo) return;
        silo.NoteLoaded(fuelThings[0].def);
    }
}

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// Put on an item's Def to say how much fuel one unit of it gives, as a share of what the fuel list's usual item gives (Framework 0.620.0; the colony
/// gazette's old copies as kindling, docs/development/colony-gazette.md, GZ16): a newspaper is a fifth of a bundle of newsprint, which burns as a log does,
/// so it gives a fifth of a log's fuel. Without it, the game gives every item in a fuel list one unit each, however little it holds.
/// </summary>
public class PhobosFuelPerUnitExtension : DefModExtension
{
    public float fuel = 1f;
}

/// <summary>
/// The game's refuel counts each item as one unit of fuel. This prefix takes the items whose Def gives less (<see cref="PhobosFuelPerUnitExtension"/>) out of
/// the list first and adds their own share, then lets the game burn the rest as ever. When nothing is left for the game, it skips the original (its only
/// work would be to refuse an empty list on an all-or-nothing burner): the recorded reason for a prefix that skips.
/// <para>Haulers still bring as many items as the burner wants units, so a fire fed only on such items takes several trips: nothing worth hauling far, as
/// the record says of old papers. Cost: one Def look per item, at a refuel only.</para>
/// </summary>
[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.Refuel), new[] { typeof(List<Thing>) })]
public static class FuelPerUnitPatch
{
    public static bool Prefix(CompRefuelable __instance, List<Thing> fuelThings)
    {
        if (fuelThings is not { Count: > 0 }) return true;
        bool took = false;
        for (int i = fuelThings.Count - 1; i >= 0; i--)
        {
            Thing thing = fuelThings[i];
            if (thing.def.GetModExtension<PhobosFuelPerUnitExtension>() is not { } per || per.fuel <= 0f) continue;
            float wanted = __instance.Props.fuelCapacity - __instance.Fuel;
            int used = Mathf.Clamp(Mathf.CeilToInt(wanted / per.fuel), 0, thing.stackCount);
            if (used > 0)
            {
                __instance.Refuel(used * per.fuel);
                thing.SplitOff(used).Destroy();
            }
            fuelThings.RemoveAt(i);
            took = true;
        }
        if (took && Seen.Wants("framework.fuel-per-unit", __instance.parent)) Seen.Note("framework.fuel-per-unit", __instance.parent, __instance.parent.LabelCap);
        return fuelThings.Count > 0;
    }
}

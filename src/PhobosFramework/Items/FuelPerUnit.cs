using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Rules;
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
/// Put on a fuel item's Def to give the energy one of it holds, in megajoules (Framework 0.722.0; docs/development/walk-in-machines.md, WR17: the owner's
/// card wi-generator-fuel, "any fuel our fuel model knows, by its energy"). Every burner that counts its fuel by energy (<see cref="PhobosBurnsByEnergyExtension"/>)
/// takes this item, and counts it by its energy. A new fuel joins every such burner by giving its energy, in XML.
/// </summary>
public class PhobosFuelEnergyExtension : DefModExtension
{
    public float megajoules;
}

/// <summary>
/// Put on a burner's Def (a building with a fuel tank) to count its fuel by energy (Framework 0.722.0, WR17): its tank is measured in units of
/// <see cref="referenceMegajoules"/> each (a litre of chemfuel for the generator hall), it takes every item that gives its energy
/// (<see cref="PhobosFuelEnergyExtension"/>), and each such item fills as many units as its energy is worth (<see cref="FuelEnergyRule.UnitsPerItem"/>).
/// </summary>
public class PhobosBurnsByEnergyExtension : DefModExtension
{
    public float referenceMegajoules;
}

/// <summary>How much of its tank's units one item fills in a burner, where our Defs say so: by energy, or by a share of its own.</summary>
public static class FuelShares
{
    /// <summary>The units one of <paramref name="item"/> gives in <paramref name="burner"/>, or null to leave it to the game (one unit each).</summary>
    public static float? Of(ThingDef burner, ThingDef item)
    {
        if (burner.GetModExtension<PhobosBurnsByEnergyExtension>() is { referenceMegajoules: > 0f } byEnergy
            && item.GetModExtension<PhobosFuelEnergyExtension>() is { megajoules: > 0f } energy)
        {
            return (float)FuelEnergyRule.UnitsPerItem(energy.megajoules, byEnergy.referenceMegajoules);
        }
        return item.GetModExtension<PhobosFuelPerUnitExtension>() is { fuel: > 0f } per ? per.fuel : null;
    }
}

/// <summary>
/// The game's refuel counts each item as one unit of fuel. This prefix takes the items that give another amount (<see cref="FuelShares.Of"/>: a share of
/// their own, or their energy in a burner that counts by energy) out of the list first and adds their own amount, then lets the game burn the rest as ever.
/// When nothing is left for the game, it skips the original (its only work would be to refuse an empty list on an all-or-nothing burner): the recorded
/// reason for a prefix that skips.
/// <para>Haulers still bring as many items as the burner wants units, so a fire fed only on small items takes several trips: nothing worth hauling far, as
/// the record says of old papers. Cost: two Def looks per item, at a refuel only.</para>
/// </summary>
[HarmonyPatch(typeof(CompRefuelable), nameof(CompRefuelable.Refuel), new[] { typeof(List<Thing>) })]
public static class FuelPerUnitPatch
{
    public static bool Prefix(CompRefuelable __instance, List<Thing> fuelThings)
    {
        if (fuelThings is not { Count: > 0 }) return true;
        bool took = false, byEnergy = false;
        for (int i = fuelThings.Count - 1; i >= 0; i--)
        {
            Thing thing = fuelThings[i];
            if (FuelShares.Of(__instance.parent.def, thing.def) is not { } share || share <= 0f) continue;
            float wanted = __instance.Props.fuelCapacity - __instance.Fuel;
            int used = Mathf.Clamp(Mathf.CeilToInt(wanted / share), 0, thing.stackCount);
            if (used > 0)
            {
                __instance.Refuel(used * share);
                thing.SplitOff(used).Destroy();
            }
            byEnergy |= thing.def.HasModExtension<PhobosFuelEnergyExtension>() && __instance.parent.def.HasModExtension<PhobosBurnsByEnergyExtension>();
            if (byEnergy && Seen.Wants("framework.fuel-by-energy", __instance.parent))
                Seen.Note("framework.fuel-by-energy", __instance.parent, null, thing.def.defName, new[] { new KeyValuePair<string, double>("unitsEach", share) });
            fuelThings.RemoveAt(i);
            took = true;
        }
        if (took && !byEnergy && Seen.Wants("framework.fuel-per-unit", __instance.parent)) Seen.Note("framework.fuel-per-unit", __instance.parent, __instance.parent.LabelCap);
        return fuelThings.Count > 0;
    }
}

/// <summary>
/// Every burner that counts its fuel by energy takes every fuel that gives its energy (Framework 0.722.0, WR17), worked out once after the Defs load:
/// each such fuel is allowed in the burner's fuel list, so a fuel another mod of ours adds (D'thorga Chemistry's rocket kerosene) joins by its own Def.
/// </summary>
[StaticConstructorOnStartup]
public static class FuelsByEnergy
{
    static FuelsByEnergy()
    {
        var fuels = new List<ThingDef>();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.GetModExtension<PhobosFuelEnergyExtension>() is { megajoules: > 0f }) fuels.Add(def);
        }
        foreach (ThingDef burner in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!burner.HasModExtension<PhobosBurnsByEnergyExtension>() || burner.GetCompProperties<CompProperties_Refuelable>() is not { } tank) continue;
            foreach (ThingDef fuel in fuels) tank.fuelFilter.SetAllow(fuel, true);
        }
    }
}

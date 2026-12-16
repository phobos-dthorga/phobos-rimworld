using System;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// The fresh water a map holds in Dubs Bad Hygiene's stores (Framework 0.735.0; the owner's answer to card <c>sp-water-limits</c>, 16 Dec 2026:
/// "Read the tanks now"; docs/development/strategic-submarine-plant.md, SP11): its water towers' litres, and its bottled water, which D'thorga
/// Water Tap's bottle tap fills from them. Read only, by name, so the Framework needs nothing of Dubs Bad Hygiene's to build; with it absent the
/// answer is nothing. Contaminated towers are left out, as nobody should drink from them [A].
/// </summary>
public static class StoredWater
{
    /// <summary>Dubs Bad Hygiene's water tower comp.</summary>
    public const string TowerCompType = "DubsBadHygiene.CompWaterStorage";

    /// <summary>Its bottled water, which D'thorga Water Tap bottles too.</summary>
    public const string BottleDefName = "DBH_WaterBottle";

    /// <summary>Litres in a bottle [C: Dubs Bad Hygiene charges 0.5 of a tower's water to fill one, and the bottle weighs 0.5 kg].</summary>
    public const double LitresPerBottle = 0.5;

    static bool looked;
    static Type? towerType;
    static FieldInfo? storage, quality;

    /// <summary>The litres of drinkable water held on a map, in towers and bottles. Walks the colony's buildings once; called at a rare tick.</summary>
    public static double On(Map map)
    {
        Find();
        double litres = 0.0;
        if (towerType != null && storage != null)
        {
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                if (building is not ThingWithComps { AllComps: { } comps }) continue;
                foreach (ThingComp comp in comps)
                {
                    if (!towerType.IsInstanceOfType(comp)) continue;
                    if (quality?.GetValue(comp)?.ToString() == "Contaminated") continue;
                    if (storage.GetValue(comp) is float held && held > 0f) litres += held;
                }
            }
        }
        if (OptionalMods.ThingDefNamed(BottleDefName) is { } bottle)
            foreach (Thing thing in map.listerThings.ThingsOfDef(bottle))
                litres += thing.stackCount * LitresPerBottle;
        return litres;
    }

    static void Find()
    {
        if (looked) return;
        looked = true;
        towerType = OptionalMods.TypeNamed(TowerCompType);
        if (towerType == null) return;
        storage = AccessTools.Field(towerType, "WaterStorage");
        quality = AccessTools.Field(towerType, "WaterQuality");
    }
}

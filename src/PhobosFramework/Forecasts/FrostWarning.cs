using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>
/// The frost told the evening before (Framework 0.451.0; docs/development/weather-station.md, WX12): which crops would die at tonight's low, how many, and
/// which are safe. By the game's own rule for plants and cold, kind by kind.
/// <para>Cost: once an evening on a map with a screen that is read, and then the fields' cells only if the night is cold enough to harm something that grows there.</para>
/// </summary>
public static class FrostWarning
{
    /// <summary>Fewer than this many plants are not worth a letter (authored).</summary>
    const int LeastPlants = 3;

    /// <summary>
    /// A night's low foretold at the evening look, whether or not the colony's own crops are at risk or its warnings are on (Framework 0.528.0; MA33 of
    /// docs/development/radio-mail-answers.md): D'thorga Radio Framework passes a frost on to the towns downwind.
    /// </summary>
    public static event Action<Map, float>? Foreseen;

    internal static void Foresee(Map map, float low) => Foreseen?.Invoke(map, low);

    public static void Give(Map map, Forecast forecast, bool always = false)
    {
        float low = forecast.TonightLow;
        var lost = new Dictionary<ThingDef, double>();
        var safe = new HashSet<ThingDef>();
        var targets = new List<GlobalTargetInfo>();
        foreach (Plant plant in Crops(map, low))
        {
            double share = ForecastRule.FrostShare(low, plant.def.plant.minGrowthTemperature);
            if (share <= 0)
            {
                safe.Add(plant.def);
                continue;
            }
            // Healroot and trees only drop their leaves, and come back.
            if (!plant.def.plant.dieIfLeafless) continue;
            lost[plant.def] = lost.GetValueOrDefault(plant.def) + share;
            if (targets.Count < 1) targets.Add(plant);
        }
        double all = lost.Values.Sum();
        if (all < LeastPlants && !always) return;
        string list = lost.OrderByDescending(pair => pair.Value)
            .Select(pair => "PhobosForecast_FrostCrop".Translate(Mathf.RoundToInt((float)pair.Value).Named("COUNT"), pair.Key.label.Named("CROP")).Resolve()).ToLineList("- ");
        string text = "PhobosForecast_FrostText".Translate(low.ToStringTemperature("F0").Named("LOW"), list.Named("CROPS")).Resolve();
        if (safe.Count > 0) text += "\n\n" + "PhobosForecast_FrostSafe".Translate(safe.Select(def => def.label).OrderBy(label => label).ToCommaList(useAnd: true).Named("CROPS")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosForecast_FrostLabel".Translate(low.ToStringTemperature("F0").Named("LOW")), text, LetterDefOf.NegativeEvent, new LookTargets(targets));
        if (Seen.Wants("framework.frost-warning")) Seen.Note("framework.frost-warning", null, Mathf.RoundToInt((float)all) + " plants at " + low.ToString("0") + " C");
    }

    /// <summary>The crops that stand in the open air, if the night would harm any kind that the fields are set to grow.</summary>
    static IEnumerable<Plant> Crops(Map map, float low)
    {
        bool Harmed(ThingDef? def) => def?.plant is { dieIfLeafless: true } && ForecastRule.FrostShare(low, def.plant.minGrowthTemperature) > 0;
        List<Zone_Growing> fields = map.zoneManager.AllZones.OfType<Zone_Growing>().ToList();
        List<Building_PlantGrower> planters = map.listerBuildings.AllBuildingsColonistOfClass<Building_PlantGrower>().ToList();
        if (!fields.Any(field => Harmed(field.GetPlantDefToGrow())) && !planters.Any(planter => Harmed(planter.GetPlantDefToGrow()))) yield break;
        foreach (Zone_Growing field in fields)
            foreach (IntVec3 cell in field.Cells)
                if (cell.GetPlant(map) is { IsCrop: true } plant && InOpenAir(plant)) yield return plant;
        foreach (Building_PlantGrower planter in planters)
            foreach (Plant plant in planter.PlantsOnMe)
                if (InOpenAir(plant)) yield return plant;
    }

    static bool InOpenAir(Plant plant) => plant.GetRoom() is { UsesOutdoorTemperature: true };
}

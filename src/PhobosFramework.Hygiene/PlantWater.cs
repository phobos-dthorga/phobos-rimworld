using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Plants;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// Fills one store of a plant (the plants part's, through the core's <see cref="IPlantStoreFeed"/> since Framework 0.958.0) from Dubs Bad Hygiene's plumbing (Framework 0.438.0; docs/development/building-systems.md), as the oxygen
/// electrolyser is fed. It needs power, which opens its valve. In Dubs' lite mode, with no plumbing at all, the machine has a well of its own. Add it in a patch that runs
/// only with that mod, with CompProperties_PhobosPipeUnderlay so a pipe joins it, and take the plant's own well out there.
/// </summary>
public class CompProperties_PhobosPlantWater : CompProperties
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";
    /// <summary>The litres that run in while it fills, at most. Authored: a garden tap's, about.</summary>
    public float litresPerHour = 120f;

    public CompProperties_PhobosPlantWater() => compClass = typeof(CompPhobosPlantWater);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (litresPerHour <= 0f) yield return "PhobosPlantWater: litresPerHour must be above 0.";
        if (PlantNetworks.Part is not { } plants) yield return "PhobosPlantWater: no mod that makes plants is active, so the building has no plant to fill.";
        else if (plants.StoreError(parentDef, vessel, substance) is { } wrong) yield return "PhobosPlantWater: " + wrong;
    }
}

public class CompPhobosPlantWater : ThingComp, ISteadyLook
{
    /// <summary>It fills once it has room for this many litres, so the pipes are not asked for a cupful every few seconds (authored).</summary>
    const double LeastLitres = 2;
    const float LookHours = 250f / GenDate.TicksPerHour;

    readonly PlumbingFeed feed = new();
    IPlantStoreFeed? plant;

    CompProperties_PhobosPlantWater Props => (CompProperties_PhobosPlantWater)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = null;
        foreach (ThingComp comp in parent.AllComps)
        {
            if (comp is IPlantStoreFeed store) plant = store;
        }
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        if (!parent.Spawned || plant is not { TakesFeed: true }) return;
        // A litre of water is a kilogram.
        double litres = Math.Min(plant.RoomFor(Props.vessel, Props.substance), Props.litresPerHour * LookHours);
        if (litres < LeastLitres) return;
        if (!PlumbingFeed.LiteMode && feed.TryPull(parent, (float)litres, out _) != WaterDraw.Flowing) return;
        plant.Feed(Props.vessel, Props.substance, litres);
        if (!PlumbingFeed.LiteMode && Seen.Wants("hygiene.plant-water", parent)) Seen.Note("hygiene.plant-water", parent, litres.ToString("0.0") + " L");
    }

    public override string? CompInspectStringExtra()
    {
        if (!parent.Spawned) return null;
        if (PlumbingFeed.LiteMode) return "PhobosPlantWater_OwnWell".Translate().Resolve();
        // Read only while it is selected, so the line is never behind the pipes.
        return (feed.Check(parent, (float)LeastLitres) switch
        {
            WaterDraw.NoPlumbing => "PhobosPlantWater_NoPlumbing",
            WaterDraw.TowersEmpty => "PhobosPlantWater_TowersEmpty",
            _ => "PhobosPlantWater_Connected",
        }).Translate().Resolve();
    }
}

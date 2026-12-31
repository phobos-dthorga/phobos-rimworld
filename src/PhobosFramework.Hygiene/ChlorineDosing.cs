using System.Collections.Generic;
using DubsBadHygiene;
using Phobos.Framework.Environment;
using Phobos.Framework.Items;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// On a water tower of Dubs Bad Hygiene (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, the owner's card "Chlorine makes water safe"): while the chemical is stored
/// on the map, a little of it goes into the tower, and nobody falls ill from its water, filter or no filter. Added by a patch that runs only with that mod.
/// </summary>
public class CompProperties_PhobosWaterDosing : CompProperties
{
    public ThingDef? chemical;
    /// <summary>How many days one of it keeps a tower's water safe, whatever is drawn. Authored.</summary>
    public float daysEach = 5f;

    public CompProperties_PhobosWaterDosing() => compClass = typeof(CompPhobosWaterDosing);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (chemical == null) yield return "PhobosWaterDosing: it names no chemical";
        if (daysEach <= 0f) yield return "PhobosWaterDosing: a dose lasts no time";
    }
}

/// <summary>
/// Keeps one tower's water treated while its dose lasts. Dubs sets a tower's water back to untreated every 5,000 ticks where no filter stands on its pipes, so this says it again at each look.
/// <para>Cost: one comparison every 250 ticks for each tower, and one look for a stored cylinder when a dose runs out.</para>
/// </summary>
public class CompPhobosWaterDosing : ThingComp, ISteadyLook
{
    int untilTick;
    [Unsaved]
    CompWaterStorage? water;

    CompProperties_PhobosWaterDosing Props => (CompProperties_PhobosWaterDosing)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        water = parent.GetComp<CompWaterStorage>();
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        if (!parent.Spawned || water == null || parent.Faction != Faction.OfPlayer) return;
        int now = Find.TickManager.TicksGame;
        if (now >= untilTick)
        {
            // An empty tower wants none.
            if (water.WaterStorage <= 0f || StockUse.Use(parent.Map, Props.chemical, 1) == 0) return;
            untilTick = now + (int)(Props.daysEach * GenDate.TicksPerDay);
            string found = water.WaterQuality.ToString();
            if (Seen.Wants("chemistry.water-dosed", parent, found)) Seen.Note("chemistry.water-dosed", parent, Props.chemical!.defName, found);
        }
        water.WaterQuality = ContaminationLevel.Treated;
    }

    public override string CompInspectStringExtra()
    {
        int left = untilTick - Find.TickManager.TicksGame;
        return left > 0 ? "PhobosHygiene_Dosed".Translate(Props.chemical!.label.Named("CHEMICAL"), left.ToStringTicksToPeriod().Named("TIME")).Resolve() : "";
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref untilTick, "PhobosDosing_until");
    }
}

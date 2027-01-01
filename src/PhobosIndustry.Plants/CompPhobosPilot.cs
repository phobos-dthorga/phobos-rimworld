using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Plants;
using Phobos.Industry.ScaleUp;
using RimWorld;
using Verse;

namespace Phobos.Industry.Pilots;

/// <summary>Lets plans be drawn from a process plant once it has worked a year. The mod adds it to every plant by itself, so no Def writes it.</summary>
public class CompProperties_PhobosPilot : CompProperties
{
    public CompProperties_PhobosPilot() => compClass = typeof(CompPhobosPilot);
}

/// <summary>
/// A plant as a pilot (D'thorga Industry 0.30.0; docs/development/world/scale-up.md, HM440 and HM441): after a working year its plans can be drawn, once a quadrum, so that plans are a good and no living.
/// Cost: nothing but while the plant is selected, when its book's few pages are counted.
/// </summary>
public class CompPhobosPilot : ThingComp
{
    /// <summary>The quadrum its plans were last drawn in, from the world's first; -1 for never.</summary>
    int drawn = -1;

    static int Quadrum => Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || !parent.Spawned || parent.TryGetComp<CompPhobosPlant>() is not { } plant || !PilotYear.Could(plant)) yield break;
        var draw = new Command_Action
        {
            defaultLabel = "PhobosGreatWorks_Draw".Translate(),
            defaultDesc = "PhobosGreatWorks_DrawDesc".Translate().Resolve(),
            icon = KitIcons.Get("Things/Item/Book/Schematic/Schematic"),
            action = () => Draw(plant),
        };
        int counted = PilotYear.Counted(plant);
        if (counted < PilotYear.Wanted) draw.Disable("PhobosGreatWorks_DrawQuadrums".Translate(counted.Named("COUNT"), PilotYear.Wanted.Named("ALL")).Resolve());
        else if (drawn == Quadrum) draw.Disable("PhobosGreatWorks_DrawAgain".Translate().Resolve());
        yield return draw;
        if (DebugSettings.ShowDevGizmos && counted < PilotYear.Wanted) yield return new Command_Action { defaultLabel = "DEV: A working year", action = () => PilotDebug.Year(plant) };
    }

    void Draw(CompPhobosPlant plant)
    {
        if (PilotYear.Plans(plant, out string why) is not { } plans)
        {
            Messages.Message(why, parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (CompPhobosPlans.Roll(plans) is not { } roll || !GenPlace.TryPlaceThing(roll, parent.InteractionCell.IsValid ? parent.InteractionCell : parent.Position, parent.Map, ThingPlaceMode.Near)) return;
        drawn = Quadrum;
        Messages.Message("PhobosGreatWorks_Drawn".Translate(roll.LabelNoCount.Named("WHAT")).Resolve(), roll, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.plans-drawn", parent))
            Seen.Note("industry.plans-drawn", parent, plans.pilot + ": " + plans.Name, null, new[] { new KeyValuePair<string, double>("worked", plans.worked), new KeyValuePair<string, double>("takes", plans.takes.Count), new KeyValuePair<string, double>("makes", plans.makes.Count) });
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref drawn, "PhobosPilot_Drawn", -1);
    }
}

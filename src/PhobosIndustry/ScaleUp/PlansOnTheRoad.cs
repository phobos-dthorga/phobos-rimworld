using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.ScaleUp;

/// <summary>Plans in a caravan's packs (D'thorga Industry 0.30.0): read where it stands, so that the towns near there are those asked. No button without plans.</summary>
static class PlansOnTheRoad
{
    internal static List<WorksPlans> Carried(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan).Select(static thing => thing.TryGetComp<CompPhobosPlans>()?.plans).Where(static plans => plans is { Whole: true }).Select(static plans => plans!).ToList();

    public static IEnumerable<Gizmo> Buttons(Caravan caravan)
    {
        List<WorksPlans> carried = Carried(caravan);
        if (carried.Count == 0) yield break;
        Command_Action read = CompPhobosPlans.ReadButton(carried[0], caravan.Tile);
        if (carried.Count > 1) read.action = () => Find.WindowStack.Add(new FloatMenu(carried.Select(plans =>
            new FloatMenuOption(plans.Name.CapitalizeFirst() + " (" + plans.pilot + ", " + CompPhobosPlans.DrawnOn(plans) + ")", () => KitWindow.Open(new Dialog_PhobosPlans(plans, caravan.Tile)))).ToList()));
        yield return read;
    }
}

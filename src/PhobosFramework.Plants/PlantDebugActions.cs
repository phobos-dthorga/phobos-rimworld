using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Dev actions for the plants (Framework 0.1027.0): what takes a plant years to come to, at once, so it can be seen.</summary>
public static class PlantDebugActions
{
    [DebugAction(DebugCategory.Name, "Plants: foul the selected by half a run", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Foul()
    {
        int fouled = 0;
        foreach (CompPhobosPlant plant in Find.Selector.SelectedObjects.OfType<ThingWithComps>().Select(thing => thing.GetComp<CompPhobosPlant>()).Where(plant => plant?.Run is { Spec.fouling: not null }))
        {
            PlantRun run = plant.Run!;
            run.RestoreFouling(run.Runs + 0.5, run.Failures, run.RunsPerDay);
            run.Tune();
            fouled++;
            Log.Message("[Phobos] " + plant.parent.LabelCap + ": " + FoulingRule.Dirt(run.Runs).ToString("P0") + " fouled");
        }
        if (fouled == 0) Log.Message("[Phobos] Nothing selected is a plant that fouls.");
    }
}

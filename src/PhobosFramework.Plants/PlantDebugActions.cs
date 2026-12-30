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

    [DebugAction(DebugCategory.Name, "Control desk: a look is due at every works", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void WatchDue()
    {
        foreach (CompPhobosPlant plant in Environment.MapRegistry<CompPhobosPlant>.On(Find.CurrentMap)) plant.DebugWatchDue();
        Log.Message("[Phobos] Every works on this map wants looking at now.");
    }

    [DebugAction(DebugCategory.Name, "Control desk: the next step of every order now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HurryOrders() => Log.Message("[Phobos] Orders hurried on: " + (MapComponent_PhobosWorksDesks.For(Find.CurrentMap)?.DebugHurry() ?? 0));

    [DebugAction(DebugCategory.Name, "Stockyard: 20 t of each ticked good", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FillYard() => OnYard(static heap =>
    {
        foreach (ThingDef good in HeapGoods.Things.Where(heap.Ticked).Take(HeapRule.Bays)) heap.DebugFill(good, 20, 0f);
    });

    [DebugAction(DebugCategory.Name, "Stockyard: 60 t of brown coal, nearly warm", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void WarmCoal() => OnYard(static heap => Coal(heap, 60, 0.59f));

    [DebugAction(DebugCategory.Name, "Stockyard: its coal about to smoulder", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HotCoal() => OnYard(static heap => Coal(heap, 0, 0.999f));

    /// <summary>By name: the coal is D'thorga Industry's.</summary>
    static void Coal(CompPhobosHeap heap, double tonnes, float warmed)
    {
        if (DefDatabase<ThingDef>.GetNamedSilentFail("PhobosBrownCoal") is { } coal) heap.DebugFill(coal, tonnes, warmed);
        else Log.Message("[Phobos] There is no brown coal without D'thorga Industry.");
    }

    static void OnYard(System.Action<CompPhobosHeap> act)
    {
        if (Find.Selector.SingleSelectedThing is ThingWithComps thing && thing.GetComp<CompPhobosHeap>() is { } heap) act(heap);
        else Log.Message("[Phobos] The one thing selected is not a stockyard.");
    }
}

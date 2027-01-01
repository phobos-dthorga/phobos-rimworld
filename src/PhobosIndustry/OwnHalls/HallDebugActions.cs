using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Industry.Rules;
using Phobos.Industry.ScaleUp;
using Phobos.Framework.Debug;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>A dev action for halls (D'thorga Industry 0.27.0): one of any kind on the selected tile. The hall's own dev buttons do the rest.</summary>
public static class HallDebugActions
{
    [DebugAction(DebugCategory.Name, "Industry: a hall on the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void Found()
    {
        PlanetTile tile = Pits.PitDebugActions.Selected();
        // On a town it is a hall in that town, whatever the town thinks of it.
        if (tile.Valid && Find.WorldObjects.SettlementAt(tile) is { Faction: { IsPlayer: false } } town)
        {
            Find.WindowStack.Add(new FloatMenu(HallFounding.DevKinds.Select(kind => new FloatMenuOption(kind.LabelCap, () =>
            {
                if (TownHalls.DevFound(town, kind) is not { } hall) return;
                while (!hall.Build.Finished) hall.FinishStage(quietly: true);
                HallLedger.Open(hall);
            })).ToList()));
            return;
        }
        if (!tile.Valid || Find.WorldObjects.ObjectsAt(tile).Any(static there => there is not Caravan))
        {
            Log.Warning(IndustryMod.LogPrefix + " Select an empty tile of the world map, or a town, first.");
            return;
        }
        Find.WindowStack.Add(new FloatMenu(HallFounding.DevKinds.Select(kind => new FloatMenuOption(kind.LabelCap, () =>
        {
            if (HallFounding.DevFound(tile, kind) is not { } hall) return;
            while (!hall.Build.Finished) hall.FinishStage(quietly: true);
            CameraJumper.TryJumpAndSelect(hall);
        })).ToList()));
    }

    /// <summary>A finished works by any roll of plans that lies in a colony's map or a caravan, at a size chosen (0.31.0).</summary>
    [DebugAction(DebugCategory.Name, "Industry: a works on the selected tile", allowedGameStates = AllowedGameStates.Playing)]
    public static void FoundWorks()
    {
        PlanetTile tile = Pits.PitDebugActions.Selected();
        List<WorksPlans> plans = Find.Maps.SelectMany(static map => map.listerThings.AllThings).Select(static thing => thing.TryGetComp<CompPhobosPlans>()?.plans).Where(static one => one is { Whole: true }).Select(static one => one!)
            .Concat(Find.WorldObjects.Caravans.SelectMany(PlansOnTheRoad.Carried)).ToList();
        if (!tile.Valid || plans.Count == 0 || Find.WorldObjects.ObjectsAt(tile).Any(static there => there is not Caravan))
        {
            Log.Warning(IndustryMod.LogPrefix + " Select an empty tile of the world map first, and have a roll of plans on a map or in a caravan.");
            return;
        }
        Find.WindowStack.Add(new FloatMenu(plans.SelectMany(static one => new[] { 5, 10, 50, 200 }, (one, size) => new FloatMenuOption(one.Name.CapitalizeFirst() + ", " + PlansWords.SizeText(size), () =>
        {
            if (WorksFounding.DevFound(tile, new WorksDesign(one, ScaleUpRule.Nearest(size), cooled: false)) is not { } works) return;
            while (!works.Build.Finished) works.FinishStage(quietly: true);
            CameraJumper.TryJumpAndSelect(works);
        })).ToList()));
    }
}

using System.Linq;
using LudeonTK;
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
        if (!tile.Valid || Find.WorldObjects.ObjectsAt(tile).Any(static there => there is not Caravan))
        {
            Log.Warning(IndustryMod.LogPrefix + " Select an empty tile of the world map first.");
            return;
        }
        Find.WindowStack.Add(new FloatMenu(HallFounding.DevKinds.Select(kind => new FloatMenuOption(kind.LabelCap, () =>
        {
            if (HallFounding.DevFound(tile, kind) is not { } hall) return;
            while (!hall.Build.Finished) hall.FinishStage(quietly: true);
            CameraJumper.TryJumpAndSelect(hall);
        })).ToList()));
    }
}

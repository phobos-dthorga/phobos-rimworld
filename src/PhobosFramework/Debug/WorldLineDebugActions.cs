using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.WorldLines;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// For trying lines across the world map without the weeks of work (Framework 0.894.0). Each changes the running game, as its name says. The power lines'
/// own actions went with them into Signals and Society (Framework 0.956.0).
/// </summary>
public static class WorldLineDebugActions
{
    [DebugAction(DebugCategory.Name, "World lines: finish every planned line and mend every fallen one, but power lines", allowedGameStates = AllowedGameStates.Playing)]
    public static void FinishOthers() => Say((WorldComponent_PhobosWorldLines.Current?.Nets.Sum(static net => net.DevFinish()) ?? 0) + " stretches stand.");

    [DebugAction(DebugCategory.Name, "World lines: bring down a stretch, but no power line", allowedGameStates = AllowedGameStates.Playing)]
    public static void FallOthers()
    {
        if ((WorldComponent_PhobosWorldLines.Current?.Nets ?? new List<WorldLineNet>()).SelectMany(static net => net.All.Where(static stretch => stretch.Live).Select(stretch => (net, stretch))).TryRandomElement(out (WorldLineNet Net, WorldStretch Stretch) one)) one.Net.Fall(one.Stretch);
        else Say("No line stands.");
    }

    [DebugAction(DebugCategory.Name, "World lines: burst a full pipe, and have it burn if it can", allowedGameStates = AllowedGameStates.Playing)]
    public static void Burst()
    {
        if ((WorldComponent_PhobosWorldLines.Current?.Nets ?? new List<WorldLineNet>()).SelectMany(static net => net.All.Where(static stretch => stretch.Live && stretch is PipeStretch).Select(stretch => (net, stretch)))
            .TryRandomElement(out (WorldLineNet Net, WorldStretch Stretch) one)) one.Net.Fall(one.Stretch, worst: true);
        else Say("No pipe stands.");
    }

    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.TaskCompletion, historical: false);
}

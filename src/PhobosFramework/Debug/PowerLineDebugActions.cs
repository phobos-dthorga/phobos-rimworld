using System.Linq;
using LudeonTK;
using Phobos.Framework.PowerLines;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>For trying power lines without the weeks of work (Framework 0.450.0). Each changes the running game, as its name says.</summary>
public static class PowerLineDebugActions
{
    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.TaskCompletion, historical: false);

    [DebugAction(DebugCategory.Name, "Power lines: finish every planned line and mend every fallen one", allowedGameStates = AllowedGameStates.Playing)]
    public static void Finish()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        int count = LineWork.DevFinish(lines);
        lines.Settle();
        Say(count + " stretches stand.");
    }

    [DebugAction(DebugCategory.Name, "Power lines: bring down a stretch", allowedGameStates = AllowedGameStates.Playing)]
    public static void Fall()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        if (lines.Spans.Where(static span => span.Live).TryRandomElement(out PowerSpan span)) lines.Fall(span);
        else Say("No line stands.");
    }

    [DebugAction(DebugCategory.Name, "Power lines: a line to the nearest town that would buy, and its contract", allowedGameStates = AllowedGameStates.Playing)]
    public static void ToTown()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines || lines.Transformers.FirstOrDefault(static one => one.Tile.Valid) is not { } home)
        {
            Say("Build a transformer first.");
            return;
        }
        Settlement? town = Find.WorldObjects.Settlements.Where(one => PowerTowns.Buys(one) && PowerTowns.ContractOf(lines, one) == null).OrderBy(one => WorldMap.WorldPlaces.TilesApart(home.Tile, one.Tile)).FirstOrDefault();
        if (town == null || LineRoutes.Between(home.Tile, town.Tile) is not { } way)
        {
            Say("No town that would buy can be reached.");
            return;
        }
        lines.Plan(way, PhobosPowerWireDef.All[0]);
        PowerTowns.Agree(lines, town, PowerTowns.WantsWatts(town));
        LineWork.DevFinish(lines);
        lines.Settle();
        CameraJumper.TryJumpAndSelect(town);
        Say((way.Count - 1) + " tiles to " + town.LabelCap + ".");
    }

    [DebugAction(DebugCategory.Name, "Power lines: every town pays what it owes", allowedGameStates = AllowedGameStates.Playing)]
    public static void Pay()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        foreach (PowerContract contract in lines.Contracts) (contract.owed, contract.nextSendTick) = (UnityEngine.Mathf.Max(contract.owed, 150f), 0);
        PowerTowns.Hour(lines);
    }
}

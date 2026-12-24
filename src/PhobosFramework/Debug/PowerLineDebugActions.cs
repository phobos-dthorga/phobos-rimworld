using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldLines;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>For trying power lines without the weeks of work (Framework 0.455.0). Each changes the running game, as its name says.</summary>
public static class PowerLineDebugActions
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

    [DebugAction(DebugCategory.Name, "Power lines: finish every planned line and mend every fallen one", allowedGameStates = AllowedGameStates.Playing)]
    public static void Finish()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        int count = lines.Works.DevFinish() + lines.Cable.DevFinish();
        lines.Settle();
        Say(count + " stretches stand.");
    }

    [DebugAction(DebugCategory.Name, "Power lines: bring down a stretch", allowedGameStates = AllowedGameStates.Playing)]
    public static void Fall()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        if (lines.Spans.Where(static span => span.Live).TryRandomElement(out PowerSpan span)) lines.NetOf(span).Fall(span);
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
        if (town == null || WorldLineRoutes.Between(lines.Works.Kind, home.Tile, town.Tile) is not { } way)
        {
            Say("No town that would buy can be reached.");
            return;
        }
        lines.Works.Plan(way, lines.Works.Materials[0]);
        PowerTowns.Agree(lines, town, PowerTowns.WantsWatts(town));
        lines.Works.DevFinish();
        lines.Settle();
        CameraJumper.TryJumpAndSelect(town);
        Say((way.Count - 1) + " tiles to " + town.LabelCap + ".");
    }

    [DebugAction(DebugCategory.Name, "Power lines: one comes down and burns", allowedGameStates = AllowedGameStates.Playing)]
    public static void Burn()
    {
        if (WorldComponent_PhobosPowerLines.Current is { } lines) Say(PowerLineDangers.DevBurn(lines));
    }

    [DebugAction(DebugCategory.Name, "Power lines: enemies cut one", allowedGameStates = AllowedGameStates.Playing)]
    public static void Cut()
    {
        if (WorldComponent_PhobosPowerLines.Current is { } lines) Say(PowerLineDangers.DevCut(lines));
    }

    [DebugAction(DebugCategory.Name, "Power lines: enemies tap one", allowedGameStates = AllowedGameStates.Playing)]
    public static void Tap()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        Say(PowerLineDangers.DevTap(lines));
        lines.Settle();
    }

    [DebugAction(DebugCategory.Name, "Power lines: nobody has seen to them for 3 years", allowedGameStates = AllowedGameStates.Playing)]
    public static void Age()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        foreach (PowerSpan span in lines.Spans) span.tendedTick = Find.TickManager.TicksGame - 3 * GenDate.TicksPerYear;
        lines.Settle();
        Say(lines.Spans.Count + " stretches are 3 years old.");
    }

    [DebugAction(DebugCategory.Name, "Power lines: a finished power place near home, with a line...", allowedGameStates = AllowedGameStates.Playing)]
    public static void Station()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines || Find.AnyPlayerHomeMap is not { } home) return;
        Find.WindowStack.Add(new FloatMenu(PowerStations.Kinds.Select(def => new FloatMenuOption(def.LabelCap, () => Station(lines, home, def))).ToList()));
    }

    static void Station(WorldComponent_PhobosPowerLines lines, Map home, WorldObjectDef def)
    {
        if (PowerStations.DevFound(def, home.Tile) is not { } station)
        {
            Say("No ground for one within 25 tiles.");
            return;
        }
        if (WorldLineRoutes.Between(lines.Works.Kind, home.Tile, station.Tile) is { } way) lines.Works.Plan(way, lines.Works.Materials[0]);
        lines.Works.DevFinish();
        lines.Settle();
        CameraJumper.TryJumpAndSelect(station);
        Say(station.LabelCap + ", " + WorldMap.WorldPlaces.TilesApart(home.Tile, station.Tile).ToString("0") + " tiles away.");
    }

    [DebugAction(DebugCategory.Name, "Power lines: every town pays what it owes", allowedGameStates = AllowedGameStates.Playing)]
    public static void Pay()
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) return;
        foreach (PowerContract contract in lines.Contracts) (contract.owed, contract.nextSendTick) = (UnityEngine.Mathf.Max(contract.owed, 150f), 0);
        PowerTowns.Hour(lines);
    }
}

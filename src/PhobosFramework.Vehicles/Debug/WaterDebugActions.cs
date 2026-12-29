using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Trying out others' water without sailing there for days (Framework 0.974.0; WM21 to WM25 in docs/development/strategic-submarine-world.md): each works on the convoys
/// selected on the world map.
/// </summary>
public static class WaterDebugActions
{
    /// <summary>The first side that has a coastal town and is no enemy, else any with one: whose water a convoy is said to be in, where it is in nobody's.</summary>
    static Faction? AnyCoast(VehicleCaravan caravan) => ForeignWaters.ClosedTo(caravan.Faction, caravan.Tile) ?? Find.WorldObjects.Settlements
        .Where(static town => town.Faction is { IsPlayer: false, defeated: false, Hidden: false } && Ports.Is(town)).OrderBy(static town => town.Faction.HostileTo(Faction.OfPlayer))
        .ThenBy(town => WorldPlaces.TilesApart(town.Tile, caravan.Tile)).FirstOrDefault()?.Faction;

    [DebugAction(DebugCategory.Name, "Others' water: challenge the selected convoy", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void Challenge()
    {
        foreach (VehicleCaravan caravan in DebugSelection.SelectedWorldObjects<VehicleCaravan>())
        {
            VehiclePawn? boat = caravan.VehiclesListForReading.FirstOrDefault(static vehicle => Submersibles.CompOf(vehicle) != null);
            if (boat == null || AnyCoast(caravan) is not { } side) Messages.Message("No boat that dives is selected, or nobody has a coast.", MessageTypeDefOf.RejectInput, false);
            else if (!WaterCases.Challenge(boat, side, caravan.Tile)) Messages.Message(side.Name + " has challenged her already.", MessageTypeDefOf.RejectInput, false);
        }
    }

    [DebugAction(DebugCategory.Name, "Others' water: every boat's time is up now", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void NextHour()
    {
        if (GameComponent_PhobosWaterCases.Current is not { } store) return;
        foreach (WaterCase one in store.Cases) one.until = Find.TickManager.TicksGame;
        WaterCases.Hour(store);
    }

    /// <summary>The ports nearest the first selected convoy, no enemy's (Framework 0.980.0).</summary>
    static List<Settlement> PortsNear(VehicleCaravan caravan) => Find.WorldObjects.Settlements
        .Where(town => town.Faction is { IsPlayer: false, defeated: false, Hidden: false } && town.Visitable && Ports.Is(town) && WorldPlaces.SameLayer(town.Tile, caravan.Tile))
        .OrderBy(town => WorldPlaces.TilesApart(town.Tile, caravan.Tile)).Take(20).ToList();

    [DebugAction(DebugCategory.Name, "Ports: the selected convoy lies at...", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void LieAt()
    {
        if (DebugSelection.SelectedWorldObjects<VehicleCaravan>().FirstOrDefault() is not { } caravan) return;
        Find.WindowStack.Add(new FloatMenu(PortsNear(caravan).Select(town => new FloatMenuOption(town.Label + ", " + town.Faction.Name, () =>
        {
            WaterCases.Move(caravan, town.Tile);
            PortCalls.Look(caravan);
        })).DefaultIfEmpty(new FloatMenuOption("No port", null)).ToList()));
    }

    /// <summary>As if a nuclear warhead had burst on that port, for its side's memory and its farms: nothing is destroyed.</summary>
    [DebugAction(DebugCategory.Name, "Ports: remember a nuclear strike on...", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void StruckAt()
    {
        if (DebugSelection.SelectedWorldObjects<VehicleCaravan>().FirstOrDefault() is not { } caravan) return;
        Find.WindowStack.Add(new FloatMenu(PortsNear(caravan).Select(town => new FloatMenuOption(town.Label + ", " + town.Faction.Name, () => WorldFallout.Note(town.Tile, town.Faction, fallout: true)))
            .DefaultIfEmpty(new FloatMenuOption("No port", null)).ToList()));
    }

    [DebugAction(DebugCategory.Name, "Others' water: hold the selected convoy", allowedGameStates = AllowedGameStates.PlayingOnWorld)]
    static void Hold()
    {
        foreach (VehicleCaravan caravan in DebugSelection.SelectedWorldObjects<VehicleCaravan>())
            foreach (WaterCase one in GameComponent_PhobosWaterCases.Current?.Cases.Where(one => one.stage == WaterStage.Challenged && one.Caravan == caravan).ToList() ?? new())
                if (!WaterCases.Hold(one)) Messages.Message(one.owner!.Name + " has no port to take her to.", MessageTypeDefOf.RejectInput, false);
    }
}

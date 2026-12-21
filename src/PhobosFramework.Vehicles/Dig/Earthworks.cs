using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

// Framework 0.848.0 (docs/development/vehicle-excavator.md, "4. Earthworks for defence", slice fossor-s4): how vehicles meet the earthworks, and a
// vehicle's own firing position. The pieces themselves are the Framework core's (Machines/Earthworks.cs) and are dug like any dug order: by people at
// the ordinary rate, by a digging machine faster.
namespace Phobos.VehicleSystems;

/// <summary>
/// At start-up, every vehicle design of any mod learns what each earthwork costs it to cross (Framework 0.848.0): a wheeled one is sent round a ditch
/// or a bank, a tracked one crosses slowly, as the earthwork's <see cref="PhobosEarthworkExtension"/> says. Written into Vehicle Framework's own cost
/// tables, which its path grids read for each map, so nothing runs in play. A cost a vehicle's own Def already gives is left as its author wrote it.
/// Whether a design runs on tracks is read from its parts' names, as the thrown track and the burning tyre read it.
/// </summary>
[StaticConstructorOnStartup]
public static class EarthworkCrossing
{
    /// <summary>How many vehicle designs were given a cost, for the load line and a dev check.</summary>
    public static int Designs { get; private set; }

    static EarthworkCrossing()
    {
        var terrains = new List<(TerrainDef def, PhobosEarthworkExtension work)>();
        foreach (TerrainDef terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
        {
            if (Earthworks.Of(terrain) is { } work && (work.wheeledCost >= 0 || work.trackedCost >= 0)) terrains.Add((terrain, work));
        }
        var things = new List<(ThingDef def, PhobosEarthworkExtension work)>();
        foreach (ThingDef thing in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (thing is not VehicleDef && Earthworks.Of(thing) is { } work && (work.wheeledCost >= 0 || work.trackedCost >= 0)) things.Add((thing, work));
        }
        if (terrains.Count == 0 && things.Count == 0) return;
        foreach (VehicleDef vehicle in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            // Vehicle Framework fills both tables when it resolves a design, so neither is null here.
            if (vehicle.properties?.customTerrainCosts == null || vehicle.properties.customThingCosts == null) continue;
            bool tracked = VehicleFittings.TrackedDesign(vehicle);
            bool gave = false;
            foreach ((TerrainDef def, PhobosEarthworkExtension work) in terrains)
            {
                int cost = tracked ? work.trackedCost : work.wheeledCost;
                if (cost < 0 || vehicle.properties.customTerrainCosts.ContainsKey(def)) continue;
                vehicle.properties.customTerrainCosts[def] = cost;
                gave = true;
            }
            foreach ((ThingDef def, PhobosEarthworkExtension work) in things)
            {
                int cost = tracked ? work.trackedCost : work.wheeledCost;
                if (cost < 0) continue;
                if (vehicle.properties.customThingCosts.ContainsKey(def)) continue;
                vehicle.properties.customThingCosts[def] = cost;
                gave = true;
            }
            if (gave) Designs++;
        }
        VehicleSystemsMod.Logger.Debug("Earthworks: " + Designs + " vehicle designs know how to cross ditches and banks.");
    }
}

/// <summary>
/// A vehicle's firing position, laid out round where it stands (Framework 0.848.0; the design's "A three-sided bank a vehicle backs into"): the pit
/// under it and an earth bank along both its sides and across its front, the back left open. The orders are the game's own blueprints, so builders
/// or a digging machine dig them; nothing is dug at once. A cell that cannot take its order (a wall, rock, water) is passed over and counted.
/// </summary>
public static class DigIn
{
    const string PitDef = "PhobosEarthwork_FiringPit";
    const string BankDef = "PhobosEarthwork_Bank";

    /// <summary>Whether the button is shown: the player's land vehicle on a map. A boat or an aircraft never fights from a pit.</summary>
    public static bool Offered(VehiclePawn vehicle) =>
        vehicle.Spawned && vehicle.Faction == Faction.OfPlayer && vehicle.VehicleDef.type == VehicleType.Land;

    /// <summary>Why it cannot be dug in now, or null: it must stand still. The pit and the bank ship in the same mod as this button.</summary>
    public static string? Refusal(VehiclePawn vehicle) => !VehicleMotion.AtRest(vehicle) ? "PhobosEarthwork_DigInMoving".Translate() : null;

    /// <summary>Lays out the pit and the bank round the vehicle as it stands; says what was laid out and what was passed over.</summary>
    public static void Order(VehiclePawn vehicle)
    {
        if (Refusal(vehicle) is { } why)
        {
            Messages.Message(why, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Map map = vehicle.Map;
        TerrainDef pitDef = DefDatabase<TerrainDef>.GetNamed(PitDef);
        ThingDef bankDef = DefDatabase<ThingDef>.GetNamed(BankDef);
        CellRect rect = vehicle.OccupiedRect();
        EarthworkRule.FiringPosition(rect.minX, rect.minZ, rect.maxX, rect.maxZ, vehicle.Rotation.AsInt, out List<GridCell> pit, out List<GridCell> bank);
        int laid = 0, passed = 0;
        // The pit first: the bank is thrown up from it, so its orders must stand before the bank's are laid beside them.
        foreach (GridCell c in pit) Place(pitDef, new IntVec3(c.X, 0, c.Z), map, ref laid, ref passed);
        foreach (GridCell c in bank) Place(bankDef, new IntVec3(c.X, 0, c.Z), map, ref laid, ref passed);
        string text = laid == 0 && passed == 0 ? "PhobosEarthwork_AlreadyDugIn".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : passed > 0 ? "PhobosEarthwork_DugInSome".Translate(vehicle.LabelShort.Named("VEHICLE"), laid.Named("LAID"), passed.Named("PASSED")).Resolve()
            : "PhobosEarthwork_DugIn".Translate(vehicle.LabelShort.Named("VEHICLE"), laid.Named("LAID")).Resolve();
        Messages.Message(text, vehicle, laid > 0 ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.RejectInput, historical: false);
        if (laid > 0 && Seen.Wants("vehicles.dug-in", vehicle))
            Seen.Note("vehicles.dug-in", vehicle, vehicle.def.defName, null, new[] { new KeyValuePair<string, double>("laid", laid), new KeyValuePair<string, double>("passed", passed) });
    }

    static void Place(BuildableDef def, IntVec3 cell, Map map, ref int laid, ref int passed)
    {
        if (!cell.InBounds(map))
        {
            passed++;
            return;
        }
        // Already dug, or already ordered: nothing to lay, and nothing lost.
        if (map.terrainGrid.TopTerrainAt(cell) == def || cell.GetEdifice(map)?.def == def || HasOrder(def, cell, map)) return;
        if (!GenConstruct.CanPlaceBlueprintAt(def, cell, Rot4.North, map).Accepted)
        {
            passed++;
            return;
        }
        GenConstruct.PlaceBlueprintForBuild(def, cell, map, Rot4.North, Faction.OfPlayer, null);
        laid++;
    }

    static bool HasOrder(BuildableDef def, IntVec3 cell, Map map)
    {
        foreach (Thing thing in map.thingGrid.ThingsListAtFast(cell))
        {
            if (thing is Blueprint_Build blueprint && blueprint.def.entityDefToBuild == def) return true;
            if (thing is Frame frame && frame.def.entityDefToBuild == def) return true;
        }
        return false;
    }

    /// <summary>The button: greyed, with its reason, while the vehicle cannot be dug in.</summary>
    public static Command Button(VehiclePawn vehicle)
    {
        var button = new Command_Action
        {
            defaultLabel = "PhobosEarthwork_DigIn_Label".Translate(),
            defaultDesc = "PhobosEarthwork_DigIn_Desc".Translate(),
            icon = SystemIcons.For("Phobos/Framework/Earthworks/DigIn"),
            action = () => Order(vehicle),
        };
        if (Refusal(vehicle) is { } why) button.Disable(why);
        return button;
    }
}

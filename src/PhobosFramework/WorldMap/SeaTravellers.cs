using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Sea lanes between ports (Framework 0.612.0; docs/development/living-region.md, LR40): a search over water tiles from one port's water to the
/// other's, open sea cheaper than the shore and the shallows (<see cref="SeaLaneRule"/>), so a lane keeps to open water and comes in at the port.
/// Worked out once for each pair of ports and kept for the session, as <see cref="RoadRoutes"/> keeps a way by road; never saved (derived state).
/// A pair with no lane, or one longer than <see cref="SeaLaneRule.MostWaterTiles"/>, has no coaster.
/// <para>Cost: one search when a pair is first asked for, of at most <see cref="SeaLaneRule.MostLooked"/> water tiles looked at; nothing after.</para>
/// </summary>
public static class SeaLanes
{
    static readonly Dictionary<(int, int), List<PlanetTile>?> kept = new();
    static World? keptFor;

    /// <summary>The lane from one port to another: the port's own tile, the water between, and the other port's tile; null where there is none.</summary>
    public static List<PlanetTile>? Between(Settlement from, Settlement to)
    {
        if (from == to || !WorldPlaces.SameLayer(from.Tile, to.Tile)) return null;
        if (keptFor != Find.World)
        {
            kept.Clear();
            keptFor = Find.World;
        }
        var key = (from.ID, to.ID);
        if (kept.TryGetValue(key, out List<PlanetTile>? lane)) return lane;
        return kept[key] = Search(from.Tile, to.Tile);
    }

    static List<PlanetTile>? Search(PlanetTile fromPort, PlanetTile toPort)
    {
        PlanetTile start = TileSea.WaterFor(fromPort), end = TileSea.WaterFor(toPort);
        if (!start.Valid || !end.Valid) return null;
        PlanetLayer layer = start.Layer;
        WorldGrid grid = Find.WorldGrid;
        var beside = new List<PlanetTile>();
        bool Water(int id) => grid[new PlanetTile(id, layer)] is { WaterCovered: true };
        IEnumerable<int> Beside(int id)
        {
            layer.GetTileNeighbors(new PlanetTile(id, layer), beside);
            return beside.Select(static tile => tile.tileId).Where(Water).ToArray();
        }
        double Enter(int id)
        {
            var tile = new PlanetTile(id, layer);
            layer.GetTileNeighbors(tile, beside);
            int land = beside.Count(next => grid[next] is { WaterCovered: false });
            return SeaLaneRule.EnterCost(land, -(grid[tile]?.elevation ?? 0f));
        }
        // Every step costs at least 1, so the straight distance never overestimates.
        List<int>? water = TileRouteRule.Find(start.tileId, end.tileId, Beside, Enter, id => 0.9 * grid.ApproxDistanceInTiles(new PlanetTile(id, layer), end), SeaLaneRule.MostLooked);
        if (water == null || !SeaLaneRule.Sailable(water.Count)) return null;
        var lane = new List<PlanetTile>(water.Count + 2);
        if (fromPort != start) lane.Add(fromPort);
        lane.AddRange(water.Select(id => new PlanetTile(id, layer)));
        if (toPort != end) lane.Add(toPort);
        return lane;
    }
}

/// <summary>Ships at sea between ports (Framework 0.612.0; LR39): what a mod that sends them is told of them.</summary>
public static class SeaTravellers
{
    /// <summary>Told when a ship reaches the port at the end of her lane, after <see cref="SeaTrade.Arrived"/> and before she leaves the map.</summary>
    public static Action<WorldObject_PhobosShip>? Arrived { get; set; }

    /// <summary>Puts a ship on the world map in her home port, named, at the start of her lane; null where the lane is too short or the Def is no ship's.</summary>
    public static WorldObject_PhobosShip? Send(WorldObjectDef def, Faction faction, Settlement from, Settlement to, List<PlanetTile> lane, float tilesPerDay, string reason)
    {
        if (!typeof(WorldObject_PhobosShip).IsAssignableFrom(def.worldObjectClass)) return null;
        if (RoadTravellers.Send(def, faction, from, to, lane, tilesPerDay, reason) is not WorldObject_PhobosShip ship) return null;
        ship.Named(SeaTravellerDefOf.PhobosSea_ShipNames);
        ship.Log(WorldObject_PhobosShip.LogSailed, from.LabelCap);
        return ship;
    }
}

/// <summary>A line of a ship's logbook: when, what (a saved key), and where.</summary>
public sealed class ShipLogLine : IExposable
{
    public int tick;
    public string what = "", place = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "PhobosSea_Tick");
        Scribe_Values.Look(ref what, "PhobosSea_What", "");
        Scribe_Values.Look(ref place, "PhobosSea_Place", "");
    }
}

/// <summary>
/// A coaster between two ports (Framework 0.612.0; docs/development/living-region.md, LR39; the owner's card <c>st4-object</c>: a ship class built
/// on the road traveller). She shares the traveller's panel, found-out code and saved form, and adds a ship's own parts: <b>her name</b> and
/// <b>her home port</b> (the town she sailed from), and <b>her logbook</b>. Her way is a sea lane (<see cref="SeaLanes"/>); reaching the far
/// port she raises <see cref="SeaTrade.Arrived"/> between the two towns, so the living economy counts it as trade by sea (LR43). No town vehicle
/// rides with her, and until meeting at sea is built (LR44) a caravan of the player's on her tile can do nothing with her.
/// <para>Cost: the traveller's own, a few sums every 250 ticks. Saved: her own keys, <c>PhobosSea_*</c>, after the traveller's.</para>
/// </summary>
public class WorldObject_PhobosShip : WorldObject_PhobosRoadTraveller
{
    /// <summary>The logbook's kinds of line, as saved keys.</summary>
    public const string LogSailed = "sailed", LogArrived = "arrived";

    /// <summary>The most lines a logbook keeps; the oldest go first (authored [A]: a trip's worth and the last few before it).</summary>
    public const int MostLogLines = 12;

    string shipName = "";
    List<ShipLogLine> logbook = new();

    /// <summary>Her name, as painted on her bow.</summary>
    public string ShipName => shipName;

    /// <summary>Her logbook, oldest first.</summary>
    public IReadOnlyList<ShipLogLine> Logbook => logbook;

    /// <summary>Her home port: the town she sailed from.</summary>
    public Settlement? HomePort => from;

    protected override bool TakesVehicle => false;

    internal void Named(RulePackDef? names)
    {
        if (names != null) shipName = NameGenerator.GenerateName(names);
    }

    /// <summary>Writes a line in her logbook: what happened (one of the <c>Log*</c> keys) and where.</summary>
    public void Log(string what, string place)
    {
        logbook.Add(new ShipLogLine { tick = Find.TickManager.TicksGame, what = what, place = place });
        if (logbook.Count > MostLogLines) logbook.RemoveRange(0, logbook.Count - MostLogLines);
    }

    protected override void ReachedEnd()
    {
        Log(LogArrived, toName);
        if (from != null && to != null) SeaTrade.Arrived?.Invoke(from, to, Tile, 0);
        SeaTravellers.Arrived?.Invoke(this);
    }

    /// <summary>Meeting a ship at sea comes with LR44; until then, nothing.</summary>
    protected override IEnumerable<Gizmo> MeetingGizmos(Caravan caravan) => Enumerable.Empty<Gizmo>();

    public override string Label => shipName.Length == 0 || Faction == null ? base.Label
        : "PhobosSea_ShipLabel".Translate(shipName.Named("NAME"), Faction.Name.Named("FACTION")).Resolve();

    public override string GetInspectString()
    {
        string text = "PhobosSea_ShipPort".Translate(fromName.Named("PORT")).Resolve() + "\n" + base.GetInspectString();
        if (logbook.Count > 0 && LogText(logbook[logbook.Count - 1]) is { Length: > 0 } last) text += "\n" + "PhobosSea_ShipLastLog".Translate(last.Named("LINE")).Resolve();
        return text;
    }

    /// <summary>A logbook line in words, with how long ago.</summary>
    public static string LogText(ShipLogLine line)
    {
        NamedArgument place = line.place.Named("PLACE"), ago = (Find.TickManager.TicksGame - line.tick).ToStringTicksToPeriod().Named("AGO");
        return line.what switch
        {
            LogSailed => "PhobosSea_LogSailed".Translate(place, ago).Resolve(),
            LogArrived => "PhobosSea_LogArrived".Translate(place, ago).Resolve(),
            _ => "",
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref shipName, "PhobosSea_Name", "");
        Scribe_Collections.Look(ref logbook, "PhobosSea_Logbook", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) logbook ??= new List<ShipLogLine>();
    }
}

[DefOf]
public static class SeaTravellerDefOf
{
    public static RulePackDef PhobosSea_ShipNames = null!;

    static SeaTravellerDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaTravellerDefOf));
}

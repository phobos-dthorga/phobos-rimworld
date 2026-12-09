using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A way round known fire for one leg: the tile to turn at, the chance of being hit straight across and round, and how much longer
/// the way round is, as a share of the straight way.</summary>
public readonly record struct Detour(PlanetTile Turn, double Straight, double Round, double Longer);

/// <summary>
/// Routes round threats for the player's aircraft (UA6, Framework 0.572.0; docs/development/autonomous-aircraft.md, step 6). The way round is
/// the faction dispatches' own (<see cref="Skies.Round"/>: the safest of a few ways round by one turning place, only where clearly safer), weighed
/// only by the sites the colony knows of and that are no friend's, as the box before a launch weighs them; so the margin kept from a site is its
/// own missile reach, with nothing added (the owner's choice of 10 Dec 2026, the agent's lean). A crewless round takes it before it leaves, and any
/// crewless flight turns when its warning receiver hears a site track it; a crewed aircraft's box before a launch offers it.
/// <para>Cost: nothing until asked. Then the dispatches' sum, a few ways each over the list of sites, once before a leg or once a site.</para>
/// </summary>
public static class ThreatRoutes
{
    static readonly List<SkyThreat> straightThreats = new(), roundThreats = new();

    /// <summary>Whether a threat counts for a player's aircraft: a site the colony knows of, and no friend firing by mistake.</summary>
    static bool Known(SkyThreat threat) => threat.Site is { Known: true } && !threat.Mistake;

    /// <summary>The way round known fire from one tile to the next, or null where there is none clearly safer.</summary>
    public static Detour? Find(VehiclePawn vehicle, PlanetTile from, PlanetTile to)
    {
        if (!EnemySkies.On || WorldComponent_PhobosSkies.Current == null || !from.Valid || !to.Valid || !WorldPlaces.SameLayer(from, to)) return null;
        var straight = new SkyWay(EnemySkies.Traveller(vehicle), from, to);
        if (Skies.Round(straight, StoryMercy.Share(), Known) is not { } round) return null;
        PlanetTile turn = round.ViaTile;
        if (!turn.Valid || turn == from || turn == to) return null;
        // Weighed again over the tiles it will really fly, as the box and the round weigh a flight.
        double before = EnemySkies.KnownRisk(vehicle, from, new[] { to }, straightThreats);
        double after = EnemySkies.KnownRisk(vehicle, from, new[] { turn, to }, roundThreats);
        return after < before ? new Detour(turn, before, after, round.Tiles / Math.Max(1e-6, straight.Tiles)) : null;
    }

    /// <summary>Whether it carries the fuel for the way round, with the rounds' margin: the straight leg's burn, made longer by the detour's share.</summary>
    public static bool FuelFor(VehiclePawn vehicle, double straightTiles, Detour detour)
    {
        if (vehicle.CompFueledTravel is not { } fuel || vehicle.CompVehicleLauncher is not { } launcher) return true;
        float needed = launcher.FuelNeededToLaunchAtDist((float)(straightTiles * detour.Longer));
        return RoundRule.HasFuelFor(fuel.Fuel, needed);
    }

    /// <summary>The tiles a leg is flown through: the turn first where it goes round.</summary>
    public static IEnumerable<PlanetTile> Through(PlanetTile? turn, PlanetTile to)
    {
        if (turn is { Valid: true } at) yield return at;
        yield return to;
    }

    /// <summary>
    /// In flight: a crewless aircraft of the player's whose warning receiver has just heard a site track it turns round the known fire on its way
    /// to its next place, where a way round is clearly safer and its fuel allows, and the player is told. A hold kept circling is left alone.
    /// </summary>
    public static void Tracked(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (vehicle.Faction != Faction.OfPlayer || RemoteControl.CrewDrives(vehicle) || FrameworkMod.Settings.crewlessIgnoreDefences) return;
        if (flight.flightPath is not { Empty: false, Circling: false } path || path.ArrivalAction is not { } arrival || HoldStation.Holding(flight)) return;
        if (FlightPlace.TileUnder(flight) is not { Valid: true } here) return;
        PlanetTile next = path.First.Tile;
        if (Find(vehicle, here, next) is not { } detour) return;
        double tiles = WorldPlaces.TilesApart(here, next);
        if (!FuelFor(vehicle, tiles, detour)) return;
        var nodes = new List<FlightNode> { new(detour.Turn) };
        for (int i = 0; i < path.Count; i++) nodes.Add(path[i]);
        flight.OrderFlyToTiles(nodes, arrival);
        if (Seen.Wants("aircraft.threat-round", vehicle, "in flight"))
            Seen.Note("aircraft.threat-round", vehicle, variant: "in flight", values: new List<KeyValuePair<string, double>> { new("straight", detour.Straight), new("round", detour.Round) });
        Messages.Message("PhobosThreatRoute_TurnedInFlight".Translate(vehicle.LabelShort.Named("VEHICLE"), SkyRule.Percent(detour.Straight).Named("BEFORE"),
            SkyRule.Percent(detour.Round).Named("AFTER")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.CautionInput, historical: false);
    }
}

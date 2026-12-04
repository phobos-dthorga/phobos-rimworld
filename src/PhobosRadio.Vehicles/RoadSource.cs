using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The colony's caravans, convoys and aircraft as their radios would speak of them (Radio 0.189.0; docs/development/radio-mail.md, slice 3): where each is, whether its radio gets home
/// and by what, when it ought to arrive, and what its vehicles' own logbooks say has happened. And fuel depots as far places, by a relay mast or post of the colony's on their tile or next to it.
/// <para>Cost: once a game hour, with <see cref="LastHeard"/>: one kept way home each, the one its inspect pane shows, so at most one relay search each an hour that would not have run.
/// What has happened is read only when somebody sits down to write it. Saves nothing.</para>
/// </summary>
public sealed class RoadSource : IRoadSource
{
    public IEnumerable<RoadNow> Look()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled) continue;
            RoadNow? road = caravan is VehicleCaravan { } convoy && Lead(convoy) is { } lead ? OfConvoy(convoy, lead) : CaravansOnly.Of(caravan);
            if (road != null) yield return Reached(road, ConvoyRadio.Of(caravan), () => ConvoyLinks.Paths(caravan));
        }
        foreach (WorldObject each in Find.WorldObjects.AllWorldObjects)
            if (each is AerialVehicleInFlight { Destroyed: false, Vehicle: { } vehicle } flight && vehicle.Faction == Faction.OfPlayer && OfFlight(flight, vehicle) is { } aloft)
                yield return Reached(aloft, FlightRadio.Of(flight), () => ConvoyLinks.Paths(flight));
    }

    public string? KeyOf(WorldObject at) => at switch
    {
        VehicleCaravan convoy when convoy.IsPlayerControlled && Lead(convoy) is { } lead => KeyFor(lead),
        Caravan { IsPlayerControlled: true } caravan => CaravansOnly.KeyFor(caravan),
        AerialVehicleInFlight { Vehicle: { } vehicle } when vehicle.Faction == Faction.OfPlayer => KeyFor(vehicle),
        _ => null,
    };

    static string KeyFor(VehiclePawn vehicle) => "PhobosRoad_" + vehicle.thingIDNumber;

    /// <summary>The vehicle a convoy goes by: one home knows already, or else its first.</summary>
    static VehiclePawn? Lead(VehicleCaravan convoy)
    {
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
            if (LastHeard.WithKey(KeyFor(vehicle)) != null) return vehicle;
        return convoy.LeadVehicle ?? convoy.VehiclesListForReading.FirstOrDefault();
    }

    static List<Pawn> People(IEnumerable<Pawn> pawns) => pawns.Where(static pawn => pawn.IsColonist && !pawn.Dead).Distinct().ToList();

    static RoadNow OfConvoy(VehicleCaravan convoy, VehiclePawn lead)
    {
        bool moving = VehicleMotion.Moving(convoy), bound = convoy.vehiclePather is { Moving: true };
        int ticks = bound ? VehicleCaravanPathingHelper.EstimatedTicksToArrive(convoy, true) : 0;
        return new RoadNow(KeyFor(lead), convoy.LabelCap, convoy, convoy.Tile, People(convoy.PawnsListForReading.Concat(convoy.VehiclesListForReading.SelectMany(static vehicle => vehicle.AllPawnsAboard))))
        {
            Lead = lead, Moving = moving, Resting = !moving, Going = bound ? convoy.vehiclePather.Destination : PlanetTile.Invalid,
            ExpectedAt = ticks > 0 ? Find.TickManager.TicksAbs + ticks : 0, State = since => StateOf(convoy, since),
        };
    }

    static RoadNow? OfFlight(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        var place = FlightRadio.PlaceOf(flight, vehicle);
        if (!place.Tile.Valid) return null;
        return new RoadNow(KeyFor(vehicle), vehicle.LabelCap, flight, place.Tile, People(vehicle.AllPawnsAboard))
        {
            Lead = vehicle, Moving = place.Moving, Aloft = place.Aloft, Resting = !place.Aloft, State = since => StateOf(flight, since),
        };
    }

    // ---- Whether it gets home ----

    static RoadNow Reached(RoadNow road, ConvoyReach? at, Func<IReadOnlyList<WorldLinkPath>> paths)
    {
        if (at is not { InTouch: true } reach || Find.Maps.FirstOrDefault(map => map.Tile == reach.HomeTile) is not { } home) return road;
        PhobosMailWayDef way = reach.Morse || reach.Digital ? RadioMailDefOf.PhobosRadio_ByHF : RadioMailDefOf.PhobosRadio_ByVoice;
        var passed = new List<(string, PlanetTile)>();
        IReadOnlyList<WorldLinkPath> hops = paths();
        for (int i = 0; i < hops.Count; i++)
        {
            if (hops[i].Link?.Band.path == BandPath.Hf) way = RadioMailDefOf.PhobosRadio_ByHF;
            else if (hops[i].Sky != null) way = RadioMailDefOf.PhobosRadio_BySatellite;
            if (i == hops.Count - 1) break;
            RelayNode relay = hops[i].B;
            passed.Add((relay.Label, relay.Moving ? PlanetTile.Invalid : relay.Tile));
        }
        return road with { Home = home, Faint = reach.Faint, MarginDb = reach.MarginDb, Way = way, Passed = passed, Radio = hops.Count > 0 ? hops[0].A : null };
    }

    // ---- What has happened ----

    static RoadState StateOf(WorldObject at, int sinceTick)
    {
        var state = new RoadState();
        var entries = new List<(int Tick, string Text)>();
        foreach (CompPhobosVehicleSystems comp in WITab_PhobosVehicles.Comps(at))
        {
            VehiclePawn vehicle = comp.Vehicle;
            if (state.Vehicle.Length == 0) state.Vehicle = vehicle.def.label;
            if (comp.Trip is { } trip) state.Km = Math.Max(state.Km, WorldDistance.KmOfTiles(trip.tiles));
            state.Stuck ??= Stranding.Reason(comp);
            if (vehicle.CompFueledTravel is { } fuel && fuel.Props.fuelType != null && (state.Fuel is not { } least || fuel.FuelPercent < least))
                (state.Fuel, state.FuelOf) = (fuel.FuelPercent, vehicle.LabelShort);
            if (comp.Book is not { } book) continue;
            // Newest last: only the end of a long book is read.
            for (int i = book.Entries.Count - 1; i >= 0 && book.Entries[i].tick >= sinceTick; i--)
            {
                if (book.Entries[i] is not { def: { } kind } entry) continue;
                state.Wrong |= kind.bad;
                entries.Add((entry.tick, vehicle.LabelShort + ": " + entry.Text()));
            }
        }
        state.Happened.AddRange(entries.OrderBy(static entry => entry.Tick).Select(static entry => entry.Text).Distinct());
        return state;
    }

    // ---- Far places ----

    /// <summary>The colony's fuel depots with a relay of its own beside them: what fuel there is, and what time is doing to it.</summary>
    internal static IEnumerable<FarPlaceNow> DepotsNow()
    {
        foreach (PhobosSlingWreck depot in Depots.All())
        {
            if (FarPlaces.RelayBeside(depot.Tile) is not { } relay) continue;
            yield return new FarPlaceNow(depot, Depots.Summary(depot).Split('\n').ToList(), Depots.TotalFuel(depot) <= 0 ? "empty" : "", relay);
        }
    }
}

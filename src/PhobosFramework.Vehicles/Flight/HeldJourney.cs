using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The journey an aircraft was on when its last engine stopped (Framework 0.989.0; AM8 in docs/development/airmanship.md): the places it still had to reach, and
/// what it was to do at the end. Saved with the flight, and gone once it is taken up again, or given up.
/// </summary>
public sealed class HeldJourney : IExposable
{
    List<PlanetTile>? places;
    IArrivalAction? arrival;
    /// <summary>Where it is making for meanwhile, an engine running again: sent anywhere else, it has another journey.</summary>
    internal PlanetTile landsAt = PlanetTile.Invalid;

    public HeldJourney()
    {
    }

    internal HeldJourney(List<PlanetTile> places, IArrivalAction arrival)
    {
        this.places = places;
        this.arrival = arrival;
    }

    internal IReadOnlyList<PlanetTile> Places => places!;
    internal IArrivalAction Arrival => arrival!;

    /// <summary>Whether a load brought back all of it: a mod taken away may have taken the end of it along.</summary>
    internal bool Whole => !places.NullOrEmpty() && arrival != null;

    public void ExposeData()
    {
        Scribe_Collections.Look(ref places, "PhobosJourney_Places", LookMode.Value);
        Scribe_Deep.Look(ref arrival, "PhobosJourney_Arrival");
        Scribe_Values.Look(ref landsAt, "PhobosJourney_LandsAt", PlanetTile.Invalid);
    }
}

/// <summary>
/// Holds a journey while its aircraft glides, and takes it up again once enough engines run (Framework 0.989.0; AM8): where the engines it has climb over the
/// ground on the way, its fuel lasts, and does not freeze again. Until then it makes for the glide's own landing place. The player's word comes first: sent
/// to another place, gliding or not, it goes there and the journey is given up.
/// <para>Never taken up: an attack, which the player should order again themself, a hold or an escort, and a circle flown to look at the ground.</para>
/// </summary>
static class HeldJourneys
{
    /// <summary>Why a journey is not taken up, for the player.</summary>
    enum Bar
    {
        None,
        Way,
        Engines,
        Fuel,
        Cold,
    }

    static WorldObjectComp_PhobosFlightSystems? Kept(AerialVehicleInFlight flight) => flight.GetComponent<WorldObjectComp_PhobosFlightSystems>();

    /// <summary>Its last engine has stopped: the journey it was on is held. One already held stays, where it was only making for its landing place.</summary>
    internal static void Hold(AerialVehicleInFlight flight)
    {
        if (Kept(flight) is not { } kept) return;
        FlightPath path = flight.flightPath;
        if (kept.Journey is { } held && !path.Empty && path.Last.Tile == held.landsAt) return;
        kept.Journey = path.Empty || path.Circling || flight.recon || !Holds(path.ArrivalAction) ? null
            : new HeldJourney(path.Path.Select(static node => node.Tile).ToList(), path.ArrivalAction);
    }

    static bool Holds(IArrivalAction? arrival) =>
        arrival is not (null or ArrivalAction_PhobosGlide or ArrivalAction_PhobosHoldStation or ArrivalAction_AttackSettlement or AerialVehicleArrivalAction_StrafeMap);

    /// <summary>It is given up.</summary>
    internal static void Drop(AerialVehicleInFlight flight)
    {
        if (Kept(flight) is { } kept) kept.Journey = null;
    }

    /// <summary>An engine runs again: it takes up its journey, and true; or it is given its landing place meanwhile, with why in words where it gives the journey up.</summary>
    internal static bool TakeUp(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, PlanetTile landsAt, out PlanetTile end, out string? why)
    {
        end = PlanetTile.Invalid;
        why = null;
        if (Kept(flight) is not { Journey: { Whole: true } journey } kept) return false;
        Bar bar = Try(flight, comp, kept, journey);
        end = journey.Places[^1];
        if (bar == Bar.None) return true;
        // With engines still to be relit it may take it up yet.
        if (comp.Relights.Any)
        {
            journey.landsAt = landsAt;
        }
        else
        {
            kept.Journey = null;
            why = Words(bar);
        }
        if (Seen.Wants("aircraft.journey-held", comp.Vehicle, bar.ToString())) Seen.Note("aircraft.journey-held", comp.Vehicle, "on to " + landsAt, bar.ToString());
        return false;
    }

    /// <summary>The flight's look, every 250 ticks while a journey is held and it does not glide: more engines may have been relit since.</summary>
    internal static void Look(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp)
    {
        if (Kept(flight) is not { Journey: { } journey } kept) return;
        if (!journey.Whole || flight.flightPath.Empty || flight.flightPath.Last.Tile != journey.landsAt)
        {
            // Sent somewhere else since.
            kept.Journey = null;
            return;
        }
        PlanetTile end = journey.Places[^1];
        NamedArgument who = comp.Vehicle.LabelShort.Named("VEHICLE");
        if (Try(flight, comp, kept, journey) is not Bar.None and var bar)
        {
            if (comp.Relights.Any) return;
            // Every engine that could be relit has been, and still it cannot.
            kept.Journey = null;
            Messages.Message("PhobosRelight_MsgGivenUp".Translate(who, Words(bar).Named("WHY"), WorldPlaces.Describe(journey.landsAt).Named("PLACE")).Resolve(), new GlobalTargetInfo(flight),
                MessageTypeDefOf.CautionInput);
            return;
        }
        Messages.Message("PhobosRelight_MsgJourney".Translate(who, WorldPlaces.Describe(end).Named("PLACE")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.PositiveEvent);
    }

    static string Words(Bar bar) => bar switch
    {
        Bar.Engines => "PhobosRelight_NotEngines".Translate().Resolve(),
        Bar.Fuel => "PhobosRelight_NotFuel".Translate().Resolve(),
        Bar.Cold => "PhobosRelight_NotCold".Translate().Resolve(),
        _ => "PhobosRelight_NotWay".Translate().Resolve(),
    };

    /// <summary>Takes the journey up where nothing bars it, and says what does.</summary>
    static Bar Try(AerialVehicleInFlight flight, CompPhobosVehicleSystems comp, WorldObjectComp_PhobosFlightSystems kept, HeldJourney journey)
    {
        VehiclePawn vehicle = comp.Vehicle;
        PlanetTile under = FlightPlace.TileUnder(flight);
        if (!under.Valid || FlightWay.Of(flight, under, journey.Places) is not { } way) return Bar.Way;
        double needs = FlightWay.FuelFor(vehicle, way, null);
        if (double.IsNaN(needs)) return Bar.Engines;
        if (needs * ColdFuelRule.FuelMargin > FlightWay.FuelToBurn(vehicle, comp)) return Bar.Fuel;
        ColdFlight? cold = kept.Cold;
        if (!ColdFuel.Lasts(vehicle, comp, way, ref cold)) return Bar.Cold;
        kept.Cold = cold;
        kept.Journey = null;
        flight.OrderFlyToTiles(journey.Places.Select(static place => new FlightNode(place)).ToList(), journey.Arrival);
        CruiseLeg? leg = CruiseHeight.Current(vehicle);
        bool held = flight.flightPath.Last.Tile == journey.Places[^1] && flight.flightPath.ArrivalAction == journey.Arrival && leg is null or { Flyable: true };
        if (Seen.WantsResult("aircraft.journey-taken-up", held, vehicle))
            Seen.Result("aircraft.journey-taken-up", held, vehicle, journey.Arrival.GetType().Name + " " + journey.Places[^1], values: new KeyValuePair<string, double>[]
                { new("needs", needs), new("has", FlightWay.FuelToBurn(vehicle, comp)), new("metres", leg?.HeightMetres ?? 0) });
        return Bar.None;
    }
}

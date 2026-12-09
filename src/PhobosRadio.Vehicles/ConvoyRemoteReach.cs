using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>A colony reached between world tiles: its map, how much the weakest hop has to spare, and the station there that takes the call.</summary>
public readonly record struct ReachedHome(Map Home, double MarginDb, Thing Station);

/// <summary>
/// Where a person away from home reaches home by radio (Radio 0.23.0, for advice by radio). In a convoy: first the colony the convoy's reach
/// home finds, as D'thorga Framework keeps it (asked at most once a tenth of a game hour); then, since Radio 0.24.1, each other colony of the
/// player's, asked only when the caller goes on looking (a lazy list), through any relay, another colony's repeater station among them
/// (<see cref="ConvoyReachSource.MarginTo"/>). Since Radio 0.25.0, on a map no station serves, through a vehicle there with the dual-band
/// radio (<see cref="CrossBand"/>): the colony its chain reaches first, then the others, each link the worse of the hand-held's hop and the
/// vehicle's chain. Nothing when there is no way home.
/// </summary>
public sealed class ConvoyRemoteReach : IRemoteReachSource
{
    public IEnumerable<RemoteHome> Homes(Pawn pawn)
    {
        if (pawn.Spawned)
        {
            foreach (RemoteHome home in ThroughGateway(pawn)) yield return home;
            yield break;
        }
        // Radio 0.139.0: an aircraft in flight's way home serves whoever is aboard, as a convoy's does.
        Caravan? convoy = pawn.GetCaravan();
        AerialVehicleInFlight? flight = convoy == null ? FlightRadio.FlightOf(pawn) : null;
        // Out of reach of every colony, no search aimed at one could reach it either: the same relays, fewer targets.
        if ((convoy != null ? ConvoyRadio.Of(convoy) : flight != null ? FlightRadio.Of(flight) : null) is not { InTouch: true } reach || reach.HomeTile < 0) yield break;
        Map? first = Find.Maps.FirstOrDefault(map => map.Tile == reach.HomeTile);
        if (first != null) yield return new RemoteHome(reach.MarginDb, first, reach.Morse, reach.Digital);
        // Radio 0.40.0: by Morse there are no relays, so no other colony is reached through one; nor by digital (Radio 0.89.0).
        if (reach.Morse || reach.Digital) yield break;
        foreach (Map colony in Find.Maps.Where(map => WorldPlaces.PlayersPlace(map) && map != first).ToList())
        {
            double? margin = convoy != null ? ConvoyReachSource.MarginTo(convoy, colony)
                : FlightRadio.VoiceEnds(flight!) is { Count: > 0 } starts ? ConvoyReachSource.ChainHome(starts, colony, (flight!.Vehicle, colony))?.MarginDb : null;
            if (margin is { } spare) yield return new RemoteHome(spare, colony);
        }
    }

    /// <summary>A map where a dual-band vehicle stands, or somebody with a satellite manpack, is worth looking at for advice, though no station is there.</summary>
    public bool Serves(Map map) => !map.IsPlayerHome && (CrossBand.AnyOn(map) || StandingSets.AnyOn(map));

    /// <summary>
    /// What a person on a map no station serves talks home through (Radio 0.169.0): the dual-band vehicle their hand-held reaches, where that gets home; else
    /// what they point at the sky themselves; else the vehicle all the same, for a call to somebody nearer than home. Null with neither.
    /// </summary>
    internal static CrossBand.Gateway? GatewayOf(Pawn pawn)
    {
        CrossBand.Gateway? vehicle = CrossBand.For(pawn);
        return vehicle != null && FirstHome(vehicle) != null ? vehicle : StandingSets.For(pawn) ?? vehicle;
    }

    /// <summary>
    /// A person's end between world tiles, for a call that searches its own chain (radio-elmer's faction doctors): a convoy's radio, or the
    /// dual-band vehicle a spawned colonist's hand-held reaches on a map no station serves; null with neither.
    /// </summary>
    public static RelayNode? WorldEndOf(Pawn pawn) =>
        pawn.Spawned ? GatewayOf(pawn)?.WorldEnd
        // Radio 0.92.0: a convoy with no VHF radio calls from its vehicles' HF set.
        : pawn.GetCaravan() is { } convoy ? ConvoyReachSource.ConvoyEnds(convoy).FirstOrDefault() ?? VehicleHf.ConvoyNode(convoy)
        : FlightRadio.FlightOf(pawn) is { } flight ? FlightRadio.Ends(flight).FirstOrDefault() : null;

    public PlanetTile TileOf(Pawn pawn) => FlightRadio.FlightOf(pawn) is { } flight ? FlightRadio.PlaceOf(flight, flight.Vehicle).Tile : PlanetTile.Invalid;

    /// <summary>
    /// Every end the person calls from (Radio 0.92.0; docs/development/radio-vehicle-hf.md, slice 2): a convoy's VHF radio and its HF set;
    /// on a map no station serves, the dual-band vehicle's VHF and that vehicle's HF set.
    /// </summary>
    public IReadOnlyList<RelayNode>? WorldEnds(Pawn pawn)
    {
        if (!pawn.Spawned)
            return pawn.GetCaravan() is { } convoy ? AwayCalls.Ends(convoy) : FlightRadio.FlightOf(pawn) is { } flight ? FlightRadio.Ends(flight) : null;
        if (GatewayOf(pawn) is not { } gateway) return null;
        var ends = new List<RelayNode> { gateway.WorldEnd };
        if (gateway.Vehicle is { } vehicle && VehicleHf.GatewayNode(vehicle, out _) is { } hf) ends.Add(hf);
        return ends;
    }

    /// <summary>Radio 0.26.0: the person's end between tiles for another faction's doctor, with the hand-held's hop to a cross-band vehicle.</summary>
    public (RelayNode End, double HopMarginDb)? WorldEnd(Pawn pawn)
    {
        if (pawn.Spawned) return GatewayOf(pawn) is { } gateway ? (gateway.WorldEnd, gateway.MapMarginDb) : null;
        return WorldEndOf(pawn) is { } end ? (end, double.PositiveInfinity) : null;
    }

    /// <summary>The first colony each gateway reaches, by the vehicle or the person who carries it, kept a tenth of a game hour, as a convoy's reach is: a call's look asks often.</summary>
    const int KeepTicks = 250;
    static readonly Phobos.Framework.Persistence.TickCache<Pawn, ReachedHome?> firstKept = new(KeepTicks, 64);

    /// <summary>The first colony a gateway vehicle reaches, as last worked out, while fresh; never searches (Radio 0.34.0: the mood reads it).</summary>
    public static ReachedHome? KeptFirstHome(CrossBand.Gateway gateway) =>
        firstKept.TryGet(gateway.Carrier, out var first, KeepTicks * 2) ? first : null;

    /// <summary>The first colony a gateway vehicle reaches, searched when the kept answer is stale.</summary>
    // Radio 0.90.0 (docs/development/radio-vehicle-hf.md): where its VHF finds no way home, the vehicle's HF set passes the call on.
    internal static ReachedHome? FirstHome(CrossBand.Gateway gateway) =>
        firstKept.Get(gateway.Carrier, carrier => ConvoyReachSource.ChainHome(new[] { gateway.WorldEnd }, null, carrier)
            ?? (carrier is VehiclePawn vehicle ? VehicleHf.HomeThrough(vehicle) : null));

    /// <summary>Radio 0.141.0: the station that takes a person's call at the colony their gateway vehicle reaches first, from the kept answers.</summary>
    public Thing? Station(Pawn pawn) => pawn.Spawned && GatewayOf(pawn) is { } gateway ? FirstHome(gateway)?.Station : null;

    static IEnumerable<RemoteHome> ThroughGateway(Pawn pawn)
    {
        if (GatewayOf(pawn) is not { } gateway) yield break;
        if (FirstHome(gateway) is not { } first) yield break;
        yield return new RemoteHome(System.Math.Min(gateway.MapMarginDb, first.MarginDb), first.Home);
        foreach (Map colony in Find.Maps.Where(map => WorldPlaces.PlayersPlace(map) && map != first.Home).ToList())
        {
            if (ConvoyReachSource.ChainHome(new[] { gateway.WorldEnd }, colony, (gateway.Carrier, colony)) is { } other)
                yield return new RemoteHome(System.Math.Min(gateway.MapMarginDb, other.MarginDb), colony);
        }
    }
}

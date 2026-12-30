using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The radios of an aircraft in flight on the world map (Radio 0.139.0; docs/development/radio-everywhere.md, RV2; the owner's card of 2 Dec 2026,
/// "Everything a convoy can"): every voice radio it works and its HF set, from its height, as ends the searches weigh like any other; its way home,
/// kept; and its place, which the flying relay reads too. Before it, a flight's only radio was its HF set's one line (Radio 0.95.0).
/// <para>Cost: nothing on its own. The way home is worked out when a selected aircraft's panel asks, and, with the in-touch mood on, for an
/// aircraft with people aboard, at most once a tenth of a game hour a flight: one relay search, as for a convoy. Saves nothing.</para>
/// </summary>
public static class FlightRadio
{
    /// <summary>How long a flight's way home is kept, in ticks: a tenth of a game hour, as a convoy's is.</summary>
    internal const int KeepTicks = 250;
    /// <summary>The mood reads an answer up to twice as old, so it never blinks between two looks.</summary>
    static readonly Phobos.Framework.Persistence.TickCache<VehiclePawn, ConvoyReach?> kept = new(KeepTicks * 2, 64);

    /// <summary>
    /// Where a flight is, for a radio: the tile it holds station over, else the tile under it, and the height it cruises at (the leg's, or its
    /// track's figure) less the ground under it; down on a refuel stop, that tile and its hills. The tile is invalid when there is none.
    /// </summary>
    public static (PlanetTile Tile, double SiteMetres, bool Aloft, bool Moving) PlaceOf(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        if (!flight.Flying) return (flight.Tile, flight.Tile.Valid ? RelayNode.SiteOf(flight.Tile) : 0, false, false);
        bool holding = HoldStation.Holding(flight);
        PlanetTile tile = holding && HoldStation.Of(flight) is { } hold ? hold.Centre : FlightPlace.TileUnder(flight);
        if (!tile.Valid) return (tile, 0, true, true);
        double metres = AirCombat.MetresOverGround(vehicle, tile);
        return (tile, metres, true, !holding);
    }

    /// <summary>One of a flight's radios as an end between tiles, owned by its vehicle, which outlives each flight's world object.</summary>
    static RelayNode NodeOf((PlanetTile Tile, double SiteMetres, bool Aloft, bool Moving) place, VehiclePawn vehicle, RadioEndpoint end, bool repeats = false) =>
        new(end, place.Tile, vehicle.LabelShort, vehicle, Repeater: repeats, SiteMetres: place.SiteMetres, Airborne: place.Aloft, Moving: place.Moving);

    /// <summary>Every voice radio a flight works, as ends; <paramref name="repeats"/> marks them as the repeater kit's.</summary>
    public static List<RelayNode> VoiceEnds(AerialVehicleInFlight flight, bool repeats = false)
    {
        var ends = new List<RelayNode>();
        if (flight.Vehicle is not { } vehicle || !VehicleVoice.Any(vehicle)) return ends;
        var place = PlaceOf(flight, vehicle);
        if (!place.Tile.Valid) return ends;
        foreach (CompRadio radio in VehicleVoice.Of(vehicle)) ends.Add(NodeOf(place, vehicle, VehicleVoice.EndOf(vehicle, radio), repeats));
        return ends;
    }

    /// <summary>Every radio a flight can call from: its voice radios, then its HF set when it can be worked.</summary>
    public static List<RelayNode> Ends(AerialVehicleInFlight flight)
    {
        List<RelayNode> ends = VoiceEnds(flight);
        if (HfNode(flight, out _, out _) is { } hf) ends.Add(hf);
        return ends;
    }

    /// <summary>A flight's HF set as an end, or null with none that can be worked, and why. A set that does not link by itself needs someone aboard
    /// able to talk.</summary>
    internal static RelayNode? HfNode(AerialVehicleInFlight flight, out VehicleHfSetDef? set, out HfFault why)
    {
        why = HfFault.None;
        set = flight.Vehicle is { } vehicle ? VehicleHf.SetOf(vehicle) : null;
        if (set == null) return null;
        if (!set.automaticLink && !flight.Vehicle.AllPawnsAboard.Any(VehicleHf.Able))
        {
            why = HfFault.NoOperator;
            return null;
        }
        if (VehicleHf.EndOf(flight.Vehicle) is not { } end)
        {
            why = VehicleHf.WhyNot(flight.Vehicle);
            return null;
        }
        var place = PlaceOf(flight, flight.Vehicle);
        return place.Tile.Valid ? NodeOf(place, flight.Vehicle, end) : null;
    }

    /// <summary>Whether this flight is the player's and has any radio: one that works, or an HF set aboard, working or not.</summary>
    public static bool HasRadio(AerialVehicleInFlight flight) =>
        flight.Vehicle is { } vehicle && vehicle.Faction == Faction.OfPlayer && (VehicleVoice.Any(vehicle) || VehicleHf.Carries(vehicle));

    /// <summary>A flight's way home, kept a tenth of a game hour; null with no radio.</summary>
    public static ConvoyReach? Of(AerialVehicleInFlight flight)
    {
        if (flight.Vehicle is not { } vehicle) return null;
        if (kept.TryGet(vehicle, out ConvoyReach? held, KeepTicks)) return held;
        ConvoyReach? reach = HasRadio(flight) ? WorkOut(flight, vehicle) : null;
        kept.Set(vehicle, reach);
        return reach;
    }

    /// <summary>Lets go of a vehicle's kept way home, so the next look works it out again (UA33: a pulse tripped its radios).</summary>
    internal static void Forget(VehiclePawn vehicle) => kept.Forget(vehicle);

    static ConvoyReach? WorkOut(AerialVehicleInFlight flight, VehiclePawn vehicle)
    {
        List<RelayNode> starts = VoiceEnds(flight);
        // UA23 (Radio 0.368.0): a crewless aircraft's orders go as a crewless convoy's do: Morse or digital on HF, which carry an order whole,
        // before speech too faint for one. Before, a flight always counted as crewed, so a faint voice way was taken and lost the link.
        bool unmanned = Crewless(vehicle);
        if (starts.Count == 0) return VehicleHf.ReachHome(flight, sayWhy: true, unmanned: unmanned);
        ConvoyReach reach = HomeReach.Work(vehicle, starts, voiceOnly => VehicleHf.ReachHome(flight, sayWhy: false, voiceOnly, unmanned), otherwise: null,
            unmanned: unmanned);
        if (unmanned && reach is { InTouch: true } && (reach.Morse || reach.Digital) && Seen.Wants("radio.crewless-flight-hf", vehicle, reach.Morse ? "morse" : "digital"))
            Seen.Note("radio.crewless-flight-hf", vehicle, reach.MarginDb.ToString("0") + " dB", reach.Morse ? "morse" : "digital");
        return reach;
    }

    /// <summary>Whether nobody aboard flies it, as the lost-link procedure judges it: its orders come by radio alone (UA23).</summary>
    internal static bool Crewless(VehiclePawn vehicle) => !RemoteControl.CrewDrives(vehicle);

    /// <summary>The flight somebody is aboard, or null: asked only of a person on no map and in no caravan.</summary>
    public static AerialVehicleInFlight? FlightOf(Pawn pawn) => pawn.Spawned || pawn.MapHeld != null || pawn.GetVehicle() == null ? null : pawn.GetAerialVehicle();

    /// <summary>What someone aboard an aircraft in flight has to spare home, from its kept answer, or null: the in-touch mood reads it and never works
    /// it out. Short of in touch it counts as faint at most, as on the road.</summary>
    internal static double? KeptMargin(Pawn pawn)
    {
        if (pawn.Spawned || pawn.MapHeld != null || pawn.GetVehicle() is not { } vehicle || !kept.TryGet(vehicle, out ConvoyReach? held) || held is not { } reach) return null;
        RadioRulesDef rules = RadioRulesDef.Current;
        return reach.InTouch ? reach.MarginDb : Math.Min(reach.MarginDb, rules.workableDb - 0.1);
    }

    /// <summary>A flight's buttons: the radio's, its bars by the way home, opening the path seen from the side; and Call a faction. None with no radio.</summary>
    public static IEnumerable<Gizmo> Gizmos(AerialVehicleInFlight flight)
    {
        if (!HasRadio(flight))
        {
            // Radio 0.248.1: Call a faction stays, greyed out by its own refusal: no radio aboard (phobos-modkit rules/designs.md, "What is possible stays in view").
            yield return AwayCalls.Button(AwayCalls.From(flight)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.call");
            yield break;
        }
        ConvoyReach? reach = Of(flight);
        yield return WorldLinkGizmo.Make(flight.Vehicle.LabelShort, reach is { } way ? CaravanTouch.OutcomeOf(way) : null, reach?.Line, () => ConvoyLinks.Paths(flight)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.link");
        yield return AwayCalls.Button(AwayCalls.From(flight)).In(BarFamilyDefOf.PhobosBar_Radio, "radio.call");
    }

    /// <summary>A seen-in-play note for a flight's way home by its voice radios: which radio, straight or relayed.</summary>
    internal static void Note(RelayNode start, RelayRule.Chain chain, List<RelayNode> nodes)
    {
        if (start.End.Thing is not VehiclePawn vehicle) return;
        string radio = VehicleVoice.NameOf(start.End);
        if (Seen.Wants("radio.flight-radio", vehicle, radio))
            Seen.Note("radio.flight-radio", vehicle, start.SiteMetres.ToString("0") + " m up, " + chain.Relays + " relays, " + chain.WorstMarginDb.ToString("0") + " dB", radio);
        for (int i = 1; i <= chain.Relays; i++)
        {
            RelayNode relay = nodes[chain.Path[i]];
            if (relay.Owner is ISpaceNode && Seen.Wants("radio.flight-satellite", vehicle, radio))
                Seen.Note("radio.flight-satellite", vehicle, relay.Label + ", " + chain.WorstMarginDb.ToString("0") + " dB", radio);
        }
    }
}

/// <summary>
/// An aircraft in flight's radios on its world object (Radio 0.95.0 for its HF set, every radio since Radio 0.139.0): its inspect line, its buttons,
/// and its way home kept fresh for the in-touch mood. Added to the flight's world object by the radio's own patch; it keeps its first name.
/// <para>Cost: a modulo each tick for every flight; with the mood setting on, for a player's aircraft with people and a radio aboard, one look each
/// tenth of an hour (<see cref="FlightRadio"/>). Saves nothing.</para>
/// </summary>
public class WorldObjectComp_PhobosFlightHf : WorldObjectComp
{
    public override void CompTick()
    {
        if ((Find.TickManager.TicksGame + parent.ID) % FlightRadio.KeepTicks != 0 || !RadioMod.Settings.inTouchThought) return;
        if (parent is not AerialVehicleInFlight { Vehicle: { } vehicle } flight || vehicle.Faction != Faction.OfPlayer) return;
        if (vehicle.AllPawnsAboard.Exists(p => p.RaceProps.Humanlike)) _ = FlightRadio.Of(flight);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (parent is not AerialVehicleInFlight flight) yield break;
        foreach (Gizmo gizmo in FlightRadio.Gizmos(flight)) yield return gizmo;
        // Radio 0.595.0 (AM10): the order to call Mayday, while it glides and the crew does not always call by itself.
        foreach (Gizmo gizmo in AircraftMayday.Buttons(flight)) yield return gizmo;
        // Slice 11 of the 6 Dec 2026 round (RMV7): its radar's scope, in flight too.
        if (flight.Vehicle is not { } vehicle) yield break;
        foreach (Gizmo gizmo in CarriedRadarButtons.For(vehicle)) yield return gizmo;
        // Radio 0.569.0 (JS9): its camera's pictures of what it passes.
        foreach (Gizmo gizmo in AircraftCamera.Buttons(vehicle)) yield return gizmo;
    }

    public override string? CompInspectStringExtra()
    {
        if (parent is not AerialVehicleInFlight flight) return null;
        string? reach = FlightRadio.Of(flight)?.Line;
        // Radio 0.570.0 (JS14): who it shares what it sees with.
        if (flight.Vehicle is { } linked && DataLinks.Inspect(linked) is { } links) reach = reach == null ? links : reach + "\n" + links;
        if (flight.Vehicle is { } jammer && AimedJamming.WhatFor(jammer) is { } jamming) reach = reach == null ? jamming : reach + "\n" + jamming;
        // UA33 (Radio 0.366.0): its radios and avionics knocked off the air by a pulse, and when they are back.
        if (flight.Vehicle is { } aboard && VehiclePulseLines.Of(aboard) is { } pulse) reach = reach == null ? pulse : pulse + "\n" + reach;
        // Radio 0.189.0: when home last heard it.
        string heard = string.Join("\n", LastHeard.Lines(flight));
        return heard.Length == 0 ? reach : reach == null ? heard : reach + "\n" + heard;
    }
}

using System.Collections.Generic;
using Phobos.Framework.Emitters;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Whom an aircraft's transponder answers (slice 34 of the 6 Dec 2026 round, FDP14; docs/development/vehicle-fittings-depth.md; the owner's
/// card of 6 Dec 2026: "Two settings: friends only, or answering everyone"). Every aircraft carries one (the vehicle standard's radios).
/// <list type="bullet">
/// <item><b>Friends only</b>, as it comes and as before: our own and our allies' radars know it at once; nobody else learns anything from it.</item>
/// <item><b>Answering everyone</b>, as airliners do: a site that is no enemy knows whose it is and never fires at it by mistake, but an enemy's
/// radar finds it as far as it reaches, however small it is (<see cref="Phobos.Framework.Rules.SkyRule.AnsweredSquareMetres"/>), and ground
/// clutter no longer hides it low; the horizon and high ground still do.</item>
/// </list>
/// Any faction's aircraft may answer everyone; only the player's has the switch, and another faction's keeps friends only.
/// <para>Cost: one saved bool, read where a sky sum already reads the aircraft.</para>
/// </summary>
public static class Transponder
{
    /// <summary>
    /// Whether this aircraft's transponder answers every radar that asks now. One told to be quiet or silent (<see cref="EmissionControl"/>; Framework 0.943.0,
    /// JS18) does not, whatever its own switch says; the switch keeps its place for when it is open again.
    /// </summary>
    public static bool AnswersEveryone(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosVehicleSystems>() is { AnswersEveryone: true } && EmissionControl.Open(vehicle);

    /// <summary>Whether its switch says to answer everyone while it is told to be quiet or silent, so it does not.</summary>
    public static bool HeldBack(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosVehicleSystems>() is { AnswersEveryone: true } && !EmissionControl.Open(vehicle);

    // ---- As an emitter (JS19) ----

    /// <summary>What a transponder answers on and how strongly [the frequency is aviation's own; the power authored, a small set's].</summary>
    const float Watts = 250f;
    static readonly FloatRange[] AnswersOn = { new(1090f, 1090f) };

    /// <summary>One in the air that answers everyone is on the list of what transmits (<see cref="EmitterList"/>). One that answers friends only is not: it sends
    /// nothing to anybody else.</summary>
    internal static void Register()
    {
        EmitterList.Register(OnMap);
        EmitterList.RegisterWorld(Overhead);
    }

    static IEnumerable<Emitter> OnMap(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
            if (pawns[i] is VehiclePawn vehicle && Answering(vehicle) is { } answers) yield return answers;
    }

    static IEnumerable<Emitter> Overhead()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
            if (place is AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } && Answering(vehicle) is { } answers) yield return answers;
    }

    static Emitter? Answering(VehiclePawn vehicle) =>
        AnswersEveryone(vehicle) && VehicleDevices.PlaceOf(vehicle, 0f) is { Valid: true, airborne: true } place
            ? VehicleDevices.AsEmitter(vehicle, place, EmitterUse.Talks, Watts, AnswersOn, 0f, true) : null;

    /// <summary>Whether the switch is offered: the player's own aircraft.</summary>
    public static bool Offered(VehiclePawn? vehicle) => vehicle is { CompVehicleLauncher: not null } && vehicle.Faction == Faction.OfPlayer;

    /// <summary>Sets whom the transponder answers and says so. The button's one call.</summary>
    public static void Set(CompPhobosVehicleSystems systems, bool everyone)
    {
        systems.AnswersEveryone = everyone;
        NamedArgument who = systems.Vehicle.LabelShort.Named("VEHICLE");
        string said = (!everyone ? "PhobosTransponder_SetFriends" : HeldBack(systems.Vehicle) ? "PhobosTransponder_SetHeldBack" : "PhobosTransponder_SetEveryone").Translate(who).Resolve();
        Messages.Message(said, MessageTypeDefOf.SilentInput, historical: false);
        string variant = everyone ? "everyone" : "friends";
        if (Seen.Wants("vehicles.transponder-mode", systems.Vehicle, variant)) Seen.Note("vehicles.transponder-mode", systems.Vehicle, variant, variant);
    }
}

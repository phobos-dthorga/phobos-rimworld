using RimWorld;
using Vehicles;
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
    /// <summary>Whether this aircraft's transponder answers every radar that asks.</summary>
    public static bool AnswersEveryone(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosVehicleSystems>() is { AnswersEveryone: true };

    /// <summary>Whether the switch is offered: the player's own aircraft.</summary>
    public static bool Offered(VehiclePawn? vehicle) => vehicle is { CompVehicleLauncher: not null } && vehicle.Faction == Faction.OfPlayer;

    /// <summary>Sets whom the transponder answers and says so. The button's one call.</summary>
    public static void Set(CompPhobosVehicleSystems systems, bool everyone)
    {
        systems.AnswersEveryone = everyone;
        NamedArgument who = systems.Vehicle.LabelShort.Named("VEHICLE");
        string said = everyone ? "PhobosTransponder_SetEveryone".Translate(who).Resolve() : "PhobosTransponder_SetFriends".Translate(who).Resolve();
        Messages.Message(said, MessageTypeDefOf.SilentInput, historical: false);
        string variant = everyone ? "everyone" : "friends";
        if (Seen.Wants("vehicles.transponder-mode", systems.Vehicle, variant)) Seen.Note("vehicles.transponder-mode", systems.Vehicle, variant, variant);
    }
}

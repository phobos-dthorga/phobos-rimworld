using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// An aircraft's calls for help between places (Radio 0.594.0; AM3 in docs/development/airmanship.md): Mayday with every engine out, Pan-Pan with some of them. The best
/// talker aboard calls, over every radio aboard that works a band with a guard frequency; who hears is <see cref="Maydays"/>' to say. An aircraft that nobody aboard
/// flies makes no call: there is nobody to help.
/// <para><b>Who decides whether they call is the player's setting</b> (Radio 0.595.0; AM10, the owner's card of 29 Dec 2026): they always call, the crew judges
/// (<see cref="Maydays.SilentFor"/>), or the player orders it with the gliding aircraft's own button. Pan-Pan is always called: nobody comes for it.</para>
/// <para>Cost: nothing while the engines run. The button is looked at only while its aircraft is selected.</para>
/// </summary>
public sealed class AircraftMayday : IAircraftDistressListener
{
    // Looked up at first use, never as the class loads: this class is made at start-up, before the game's pictures are.
    static Texture2D? icon;

    static Texture2D Icon => icon ??= ContentFinder<Texture2D>.Get("Phobos/Radio/UI/CallMayday", reportFailure: false) ?? RadioTextures.RadioCalls;

    static List<RelayNode> Radios(AerialVehicleInFlight flight) => FlightRadio.VoiceEnds(flight).Where(static node => Maydays.Guards(node.End)).ToList();

    public string? Mayday(AerialVehicleInFlight flight, VehiclePawn vehicle, MaydayNews news)
    {
        if (FlightRadio.Crewless(vehicle)) return null;
        if (AwayCalls.Caller(AwayCalls.From(flight)) is not { } caller) return Silent(vehicle, "PhobosRadioMayday_NobodyAble".Translate().Resolve(), "nobody-able");
        List<RelayNode> radios = Radios(flight);
        if (radios.Count == 0) return Silent(vehicle, "PhobosRadioMayday_NoRadio".Translate().Resolve(), "no-radio");
        NamedArgument pilot = caller.LabelShort.Named("PILOT");
        switch (RadioMod.Settings.maydayCalls)
        {
            case MaydayCalling.Ordered:
                return Silent(vehicle, "PhobosRadioMayday_AwaitsOrder".Translate(pilot).Resolve(), "awaits-order");
            case MaydayCalling.CrewJudges when Maydays.SilentFor(news.To, news.Crashes) is { } enemy:
                return Silent(vehicle, "PhobosRadioMayday_CrewSilent".Translate(pilot, enemy.LabelCap.Named("TOWN"), enemy.Faction.Name.Named("FACTION")).Resolve(), "crew-judged");
            default:
                return Maydays.Called(new MaydayWords(vehicle, caller, radios, news.Why, news.To, news.Crashes));
        }
    }

    static string Silent(VehiclePawn vehicle, string why, string how)
    {
        if (Seen.Wants("radio.mayday-silent", vehicle, how)) Seen.Note("radio.mayday-silent", vehicle, how, how);
        return why;
    }

    public string? CalledOff(AerialVehicleInFlight flight, VehiclePawn vehicle) => Maydays.CalledOff(vehicle, AwayCalls.Caller(AwayCalls.From(flight)));

    public void PanPan(AerialVehicleInFlight flight, VehiclePawn vehicle, PanPanNews news)
    {
        if (FlightRadio.Crewless(vehicle) || AwayCalls.Caller(AwayCalls.From(flight)) is not { } caller || Radios(flight) is not { Count: > 0 } radios) return;
        Maydays.PanPan(vehicle, caller, radios, string.Join("; ", news.Stopped), news.Working, news.Engines);
    }

    // ---- The player's order (AM10) ----

    /// <summary>
    /// The button that has a gliding aircraft call Mayday now, under either setting that lets a crew keep silent. Greyed out, with why, once they have called, and
    /// where nobody aboard can talk or no radio aboard works a guard frequency.
    /// <para>Hidden for two of the shared rule's strong reasons (phobos-modkit rules/designs.md, "What is possible stays in view"): with "The crew always calls" the
    /// player switched the order off in the settings; and while an engine runs there is no Mayday to call, as Fight fire shows only while something burns.</para>
    /// </summary>
    public static IEnumerable<Gizmo> Buttons(AerialVehicleInFlight flight)
    {
        if (RadioMod.Settings.maydayCalls == MaydayCalling.Always || flight.Vehicle is not { Faction.IsPlayer: true } vehicle || WorldGlide.Of(flight) == null) yield break;
        var button = new Command_Action
        {
            defaultLabel = "PhobosRadioMayday_Order".Translate(),
            defaultDesc = "PhobosRadioMayday_OrderDesc".Translate(),
            icon = Icon,
            action = () => CallNow(flight),
        };
        if (Refusal(flight, vehicle) is { } why) button.Disable(why);
        yield return button;
    }

    /// <summary>Why this gliding aircraft cannot be told to call now, or null when it can.</summary>
    static string? Refusal(AerialVehicleInFlight flight, VehiclePawn vehicle) =>
        Maydays.Open(vehicle) ? "PhobosRadioMayday_OrderAlready".Translate().Resolve()
        : FlightRadio.Crewless(vehicle) || AwayCalls.Caller(AwayCalls.From(flight)) == null ? "PhobosRadioMayday_NobodyAble".Translate().Resolve()
        : Radios(flight).Count == 0 ? "PhobosRadioMayday_NoRadio".Translate().Resolve()
        : null;

    /// <summary>The player's order: the gliding aircraft calls now, for where it is making for now, and a letter says what came of it.</summary>
    public static void CallNow(AerialVehicleInFlight flight)
    {
        if (flight.Vehicle is not { } vehicle || WorldGlide.Of(flight) is not { } glide || Refusal(flight, vehicle) != null) return;
        if (AwayCalls.Caller(AwayCalls.From(flight)) is not { } caller) return;
        string text = Maydays.Called(new MaydayWords(vehicle, caller, Radios(flight), WorldGlide.CauseWords(glide), glide.To, glide.Crashes));
        Find.LetterStack.ReceiveLetter("PhobosRadioMayday_OrderedLabel".Translate(vehicle.LabelShort.Named("VEHICLE")), text, LetterDefOf.NeutralEvent, new GlobalTargetInfo(flight));
        if (Seen.Wants("radio.mayday-ordered", vehicle)) Seen.Note("radio.mayday-ordered", vehicle, caller.LabelShort);
    }
}

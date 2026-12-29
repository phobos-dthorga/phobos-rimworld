using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// An aircraft's calls for help between places (Radio 0.594.0; AM3 in docs/development/airmanship.md): Mayday with every engine out, Pan-Pan with some of them. The best
/// talker aboard calls, over every radio aboard that works a band with a guard frequency; who hears is <see cref="Maydays"/>' to say. An aircraft that nobody aboard
/// flies makes no call: there is nobody to help.
/// <para>Cost: nothing while the engines run.</para>
/// </summary>
public sealed class AircraftMayday : IAircraftDistressListener
{
    static List<RelayNode> Radios(AerialVehicleInFlight flight) => FlightRadio.VoiceEnds(flight).Where(static node => Maydays.Guards(node.End)).ToList();

    public string? Mayday(AerialVehicleInFlight flight, VehiclePawn vehicle, MaydayNews news)
    {
        if (FlightRadio.Crewless(vehicle)) return null;
        if (AwayCalls.Caller(AwayCalls.From(flight)) is not { } caller) return Silent(vehicle, "PhobosRadioMayday_NobodyAble".Translate().Resolve(), "nobody-able");
        List<RelayNode> radios = Radios(flight);
        return radios.Count == 0 ? Silent(vehicle, "PhobosRadioMayday_NoRadio".Translate().Resolve(), "no-radio")
            : Maydays.Called(new MaydayWords(vehicle, caller, radios, news.Why, news.To, news.Crashes));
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
}

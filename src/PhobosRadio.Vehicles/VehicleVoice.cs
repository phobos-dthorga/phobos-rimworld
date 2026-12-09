using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The voice radios a vehicle works now (Radio 0.138.1; docs/development/radio-everywhere.md, the owner's report of 2 Dec 2026): its own set on
/// the net (the remote control kit's, an aircraft's aviation radio, a boat's marine radio) and the dual-band radio beside it. The one place
/// that says so, for every call that leaves the vehicle's map: a convoy's way home, calls to other factions, and what a repeater kit passes on.
/// Before it, the road counted only the kit's radio. The HF set is <see cref="VehicleHf"/>'s.
/// <para>Cost: a few fitting lookups, when a caller asks.</para>
/// </summary>
public static class VehicleVoice
{
    static readonly List<FeedSegment> NoFeedline = new();

    /// <summary>Every voice radio on this vehicle that is fitted and has power, and none while a pulse has tripped it (UA33, Radio 0.366.0: in
    /// flight or on the road too, not only on a map).</summary>
    public static IEnumerable<CompRadio> Of(VehiclePawn vehicle)
    {
        if (Phobos.Radio.Services.RadioPulse.Tripped(vehicle)) yield break;
        if (vehicle.GetComp<CompRadio>() is { } own && VehicleRadios.OnNet(vehicle)) yield return own;
        if (CrossBand.Fitted(vehicle) && CrossBand.Voice is { } dualBand) yield return dualBand;
    }

    /// <summary>Whether this vehicle works any voice radio now.</summary>
    public static bool Any(VehiclePawn vehicle) => !Phobos.Radio.Services.RadioPulse.Tripped(vehicle)
        && (CrossBand.Fitted(vehicle) || vehicle.GetComp<CompRadio>() != null && VehicleRadios.OnNet(vehicle));

    /// <summary>One of a vehicle's voice radios as an end between tiles, its aerial on a mast of this height when that is higher.</summary>
    public static RadioEndpoint EndOf(VehiclePawn vehicle, CompRadio radio, float mastMetres = 0f) =>
        new RadioEndpoint(vehicle, vehicle.Spawned ? vehicle.Position : IntVec3.Zero, radio, radio.Props.bands, System.Math.Max(mastMetres, radio.Props.antennaHeightMetres), radio.Props.antennaGainDbi, NoFeedline,
            vehicle.LabelShort)
        {
            // Radio 0.113.0: its built-in antenna's own figures by band, as a hand-held's.
            GainByBand = RadioEndpoint.BuiltInGains(radio.Props),
        }.PointAtSky(radio == CrossBand.Voice ? SatelliteDome.On(vehicle) : null);   // Radio 0.169.0, SG7: the dual-band radio's dome, for the sky alone.

    /// <summary>
    /// The convoy's vehicles' voice radios as ends, the strongest first: one of each kind of radio, since they all stand on one tile, on a
    /// vehicle with the repeater kit where one has it. Since Radio 0.169.0 a radio beside a satellite dome, or another antenna for the sky, is a kind of its own. Empty with none.
    /// </summary>
    public static List<RelayNode> ConvoyNodes(Caravan convoy, float mastMetres)
    {
        var nodes = new List<RelayNode>();
        if (convoy is not VehicleCaravan vehicles) return nodes;
        var best = new Dictionary<(CompProperties_Radio Kind, SkyGear? Sky), (VehiclePawn Vehicle, CompRadio Radio, bool Repeats)>();
        foreach (VehiclePawn vehicle in vehicles.VehiclesListForReading)
        {
            bool repeats = VehicleRadios.Repeats(vehicle);
            foreach (CompRadio radio in Of(vehicle))
            {
                var kind = (radio.Props, radio == CrossBand.Voice ? SatelliteDome.On(vehicle) : null);
                if (!best.TryGetValue(kind, out var held) || repeats && !held.Repeats) best[kind] = (vehicle, radio, repeats);
            }
        }
        // With a dome in the convoy, the same radio without one, or with a weaker antenna for the sky, adds nothing, unless it alone has the repeater kit.
        foreach (var kind in new List<(CompProperties_Radio Kind, SkyGear? Sky)>(best.Keys))
            foreach (var other in best)
                if (other.Key.Kind == kind.Kind && other.Key.Sky is { } better && (kind.Sky == null || better.GainDbi > kind.Sky.Value.GainDbi)
                    && (other.Value.Repeats || !best[kind].Repeats))
                {
                    best.Remove(kind);
                    break;
                }
        if (best.Count == 0) return nodes;
        double site = RelayNode.SiteOf(convoy.Tile);
        foreach (var (vehicle, radio, repeats) in best.Values)
            nodes.Add(new RelayNode(EndOf(vehicle, radio, mastMetres), convoy.Tile, convoy.LabelCap, convoy, Repeater: repeats, SiteMetres: site));
        nodes.Sort(StrongestFirst);
        return nodes;
    }

    /// <summary>The most power first, then the most bands.</summary>
    static int StrongestFirst(RelayNode a, RelayNode b)
    {
        int byPower = b.End.TransmitPowerWatts.CompareTo(a.End.TransmitPowerWatts);
        return byPower != 0 ? byPower : b.End.Bands.Count.CompareTo(a.End.Bands.Count);
    }

    /// <summary>Which of the vehicles' radios an end is, for a seen-in-play note's case: kit, dual-band, aviation or marine.</summary>
    internal static string NameOf(RadioEndpoint end) =>
        end.Kind != ChannelKindDef.LocalVoice ? "kit"
        : end.Bands.Count == 0 ? "none"
        : end.Bands[0].defName switch
        {
            "PhobosRadio_Marine" => "marine",
            "PhobosRadio_Airband" => "aviation",
            _ => "dual-band",
        };
}

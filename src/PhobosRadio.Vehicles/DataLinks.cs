using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Emitters;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The data links between the player's aircraft and vehicles, and home (Radio 0.570.0; JS14 in docs/development/vehicle-f35b-signature-sensors.md). A **narrow** link
/// is a beam between two that are near: hardly anybody else hears it. A **wide** link sends every way as far as the horizon, to others and to a home with a
/// working radio or radar, and anybody listening hears it. Whoever is joined, directly or through others, makes a net, and what one of a net sees by its own
/// sensors they all see (<see cref="CarriedRadarPictures"/>); a net that reaches a home gives it the same (<see cref="CarriedPictureSource"/>).
/// <para>A link is two-way, so one that keeps silent (<see cref="EmissionControl"/>) is in no net; but the wide link's sending is there for anybody with a set, so
/// it still hears a net it is in reach of, and sees what they see while nobody hears it. One told to be quiet (Radio 0.571.0, JS18) keeps its narrow link, and its
/// wide one only listens; what it hears so it does not pass on [A].</para>
/// <para>[A], simplifications: the wide link's far end at home is a set like the aircraft's own, on the home's highest working antenna; rain takes nothing from
/// a beam; a hostile jamming field over a map drowns the wide link and leaves the beam; and what a net knows goes through it at once.</para>
/// <para>Cost: nothing while none of ours carries a link that works, but one pass over the player's vehicles every <see cref="KeepTicks"/> ticks, and only when
/// something asks. With links: a sum for each two that carry one (15 for six jets), and the ground between only for those within reach and horizon. Nothing is
/// saved.</para>
/// </summary>
public static class DataLinks
{
    internal const int KeepTicks = 250;
    /// <summary>How high its antenna sits on one standing on the ground, in metres [authored].</summary>
    const float MountMetres = 2f;

    /// <summary>One of ours with a link that works, and what net it is in.</summary>
    sealed class Node
    {
        public VehiclePawn Vehicle = null!;
        public DevicePlace Place;
        /// <summary>Its links that send, and the wide one that only listens because it is told to be quiet or silent.</summary>
        public DataLinkSpec? Narrow, Wide, Ear;
        public bool Silent, Jammed, NarrowTalks;
        /// <summary>The others whose sight it has: of its net, and of the net it only hears.</summary>
        public List<VehiclePawn> Tellers = none;
        /// <summary>Those of them it only hears.</summary>
        public List<VehiclePawn> Hears = none;
        public List<Map> Homes = nowhere;
        /// <summary>For each home, the speed of the wide link that reaches it, bits a second.</summary>
        public float HomeBps;
    }

    static readonly List<VehiclePawn> none = new();
    static readonly List<Map> nowhere = new();
    static readonly Dictionary<VehiclePawn, Node> nodes = new();
    static readonly List<Node> sending = new();
    static int looked = -999999;
    static readonly PerGame game = new(() => { looked = -999999; nodes.Clear(); sending.Clear(); });

    /// <summary>Whether it carries a data link of either kind, working or not.</summary>
    public static bool Carries(VehiclePawn vehicle) =>
        AircraftSensors.First(vehicle, SensorKind.WideLink) != null || AircraftSensors.First(vehicle, SensorKind.NarrowLink) != null;

    /// <summary>The others that tell it what they see now; empty for none.</summary>
    public static IReadOnlyList<VehiclePawn> Tellers(VehiclePawn vehicle) => NodeOf(vehicle)?.Tellers ?? none;

    /// <summary>How fast its net's wide link carries what it knows to this home, in bits a second; null where none of its net reaches it, or it keeps silent.</summary>
    public static float? HomeBps(VehiclePawn vehicle, Map home) => NodeOf(vehicle) is { Silent: false } node && node.Homes.Contains(home) ? node.HomeBps : null;

    static Node? NodeOf(VehiclePawn vehicle)
    {
        Look();
        return nodes.Count > 0 && nodes.TryGetValue(vehicle, out Node? node) ? node : null;
    }

    // ---- Who reaches whom ----

    static void Look()
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (now - looked < KeepTicks && now >= looked) return;
        looked = now;
        nodes.Clear();
        sending.Clear();
        CarriedRadarFleet.Each(Gather);
        if (nodes.Count == 0) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        var joined = new HashSet<(int, int)>();
        for (int i = 0; i < sending.Count; i++)
            for (int j = i + 1; j < sending.Count; j++)
                if (Join(sending[i], sending[j], rules)) joined.Add((i, j));
        int[] net = DataLinkRule.Nets(sending.Count, (i, j) => joined.Contains((i, j)));
        for (int i = 0; i < sending.Count; i++)
        {
            Node node = sending[i];
            for (int j = 0; j < sending.Count; j++)
                if (j != i && net[j] == net[i]) (node.Tellers == none ? node.Tellers = new List<VehiclePawn>() : node.Tellers).Add(sending[j].Vehicle);
        }
        Homes(net, rules);
        foreach (Node listener in nodes.Values)
            if (listener.Ear != null) Listen(listener, net, rules);
    }

    static void Gather(VehiclePawn vehicle)
    {
        DataLinkSpec? narrow = AircraftSensors.Working(vehicle, SensorKind.NarrowLink)?.link, wide = AircraftSensors.Working(vehicle, SensorKind.WideLink)?.link;
        if (narrow == null && wide == null || RadioPulse.Tripped(vehicle)) return;
        DevicePlace place = VehicleDevices.PlaceOf(vehicle, MountMetres);
        if (!place.Valid) return;
        var node = new Node { Vehicle = vehicle, Place = place, Narrow = narrow, Wide = wide, Silent = EmissionControl.Silent(vehicle), Jammed = wide != null && JamFields.Covering(vehicle) != null };
        if (node.Jammed) node.Wide = null;
        if (!EmissionControl.Open(vehicle)) (node.Ear, node.Wide) = (node.Wide, null);
        nodes[vehicle] = node;
        if (!node.Silent) sending.Add(node);
    }

    /// <summary>Whether two that send are joined by either kind of link, which each keeps to its own.</summary>
    static bool Join(Node a, Node b, RadioRulesDef rules)
    {
        bool narrow = a.Narrow != null && b.Narrow != null && Reaches(a.Place, a.Narrow.Figures, b.Place, b.Narrow.Figures, rules, out _);
        double spare = 0.0;
        bool wide = a.Wide != null && b.Wide != null && Reaches(a.Place, a.Wide.Figures, b.Place, b.Wide.Figures, rules, out spare);
        if (narrow) a.NarrowTalks = b.NarrowTalks = true;
        if (narrow) Note(a, b, a.Narrow!, "narrow", rules);
        if (wide) Note(a, b, a.Wide!, "wide", rules);
        return narrow || wide;
    }

    static void Note(Node a, Node b, DataLinkSpec link, string kind, RadioRulesDef rules)
    {
        if (!Seen.Wants("radio.data-link", a.Vehicle, kind)) return;
        Seen.Note("radio.data-link", a.Vehicle, "with " + b.Vehicle.LabelShort, kind, Noted(link, Apart(a.Place, b.Place, rules)));
    }

    static KeyValuePair<string, double>[] Noted(DataLinkSpec link, double metres) => new[]
    {
        new KeyValuePair<string, double>("km", metres / 1000.0), new KeyValuePair<string, double>("spareDb", DataLinkRule.SpareDb(link.Figures, link.Figures, metres)),
        new KeyValuePair<string, double>("reachKm", DataLinkRule.ReachMetres(link.Figures) / 1000.0), new KeyValuePair<string, double>("heardKm", DataLinkRule.HeardMetres(link.Figures) / 1000.0),
    };

    /// <summary>How far apart two places are, in metres: by the cells of a map both stand over, else by the world's tiles.</summary>
    static double Apart(DevicePlace a, DevicePlace b, RadioRulesDef rules) =>
        a.OnMap && a.map == b.map ? (a.cell - b.cell).LengthHorizontal * RadioMod.Settings.metresPerCell
            : a.tile == b.tile ? 0.0 : WorldPlaces.TilesApart(a.tile, b.tile) * rules.radarMetresPerWorldTile;

    /// <summary>Whether two sets reach each other: the sum both ways, the horizon, and no high ground between.</summary>
    static bool Reaches(DevicePlace a, DataLinkFigures from, DevicePlace b, DataLinkFigures to, RadioRulesDef rules, out double spareDb)
    {
        spareDb = double.NegativeInfinity;
        if (!WorldPlaces.SameLayer(a.tile, b.tile)) return false;
        double metres = Apart(a, b, rules);
        spareDb = DataLinkRule.BothWaysDb(from, to, metres);
        if (spareDb < 0.0) return false;
        return a.tile == b.tile || metres <= PathLossRule.RadioHorizonMetres(a.heightMetres, b.heightMetres)
            && !MapComponent_PhobosRadar.Shadowed(a.tile, b.tile, a.heightMetres, b.heightMetres, metres, rules);
    }

    /// <summary>The homes each net reaches: by any of it with a wide link, or because one of it stands there.</summary>
    static void Homes(int[] net, RadioRulesDef rules)
    {
        if (sending.Count == 0) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            double? antenna = null;
            bool asked = false;
            var done = new HashSet<int>();
            for (int i = 0; i < sending.Count; i++)
            {
                if (sending[i].Wide is not { } wide || done.Contains(net[i])) continue;
                if (sending[i].Place.map != map)
                {
                    if (!asked) (antenna, asked) = (HomeMetres(map), true);
                    // On to the next (Radio 0.579.1): one that stands on this very map needs no antenna here. A break left it unreached whenever
                    // a linked vehicle elsewhere came first in the list.
                    if (antenna is not { } metres) continue;
                    if (!Reaches(sending[i].Place, wide.Figures, new DevicePlace(null, IntVec3.Invalid, map.Tile, metres, false), wide.Figures, rules, out _)) continue;
                }
                done.Add(net[i]);
                for (int j = 0; j < sending.Count; j++)
                {
                    if (net[j] != net[i]) continue;
                    (sending[j].Homes == nowhere ? sending[j].Homes = new List<Map>() : sending[j].Homes).Add(map);
                    sending[j].HomeBps = System.Math.Max(sending[j].HomeBps, wide.bitsPerSecond);
                }
            }
        }
    }

    /// <summary>The highest antenna of a home's that works, a radio station's or a radar's, in metres; null with none, and then nothing there answers.</summary>
    static double? HomeMetres(Map map)
    {
        double? best = null;
        RadioNet radios = RadioNet.For(map);
        foreach (CompRadio station in radios.Stations)
        {
            if (!RadioFlare.Works(station.parent)) continue;
            foreach (RadioEndpoint end in radios.EndpointsOf(station, RadioMod.Settings.metresPerCell)) best = System.Math.Max(best ?? 0.0, end.AntennaHeightMetres);
        }
        foreach (CompRadar radar in MapComponent_PhobosRadar.For(map).Radars)
            if (radar.Radiating) best = System.Math.Max(best ?? 0.0, radar.HeightMetres);
        return best;
    }

    /// <summary>One whose wide link only listens: it hears the first net, other than its own, with a sender in reach, one way, and is told what that net sees.</summary>
    static void Listen(Node listener, int[] net, RadioRulesDef rules)
    {
        int own = sending.IndexOf(listener);
        for (int i = 0; i < sending.Count; i++)
        {
            if (own >= 0 && net[i] == net[own]) continue;
            if (sending[i].Wide is not { } wide || !Reaches(sending[i].Place, wide.Figures, listener.Place, listener.Ear!.Figures, rules, out _)) continue;
            listener.Hears = new List<VehiclePawn>();
            for (int j = 0; j < sending.Count; j++)
                if (net[j] == net[i]) listener.Hears.Add(sending[j].Vehicle);
            listener.Tellers = listener.Tellers.Concat(listener.Hears).ToList();
            if (listener.Silent && Seen.Wants("radio.data-link-silent", listener.Vehicle)) Seen.Note("radio.data-link-silent", listener.Vehicle, "hears " + listener.Hears.Count);
            if (!listener.Silent && Seen.Wants("radio.data-link-quiet", listener.Vehicle))
                Seen.Note("radio.data-link-quiet", listener.Vehicle, "hears " + listener.Hears.Count + ", shares with " + (listener.Tellers.Count - listener.Hears.Count));
            return;
        }
    }

    // ---- Heard ----

    /// <summary>
    /// Each of ours that sends by a link now, with how far off a station of another side's hears it, for the hearing of what our vehicles send
    /// (<see cref="CarriedRadarHearing"/>). A wide link sends while it is on, whoever answers; a beam only while it has somebody to talk to.
    /// </summary>
    internal static IEnumerable<(VehiclePawn Vehicle, DevicePlace Place, bool Wide, double HeardMetres)> Heard()
    {
        Look();
        foreach (Node node in sending)
        {
            if (node.Wide is { } wide) yield return (node.Vehicle, node.Place, true, DataLinkRule.HeardMetres(wide.Figures));
            else if (node.NarrowTalks) yield return (node.Vehicle, node.Place, false, DataLinkRule.HeardMetres(node.Narrow!.Figures));
        }
    }

    /// <summary>The data links that send on this map, any side's, as emitters.</summary>
    public static IEnumerable<Emitter> OnMap(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is not VehiclePawn vehicle || !Carries(vehicle)) continue;
            foreach (Emitter link in Of(vehicle)) yield return link;
        }
    }

    /// <summary>The same over the world map.</summary>
    public static IEnumerable<Emitter> Overhead()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not AerialVehicleInFlight { Flying: true, Vehicle: { } vehicle } || !Carries(vehicle)) continue;
            foreach (Emitter link in Of(vehicle)) yield return link;
        }
    }

    /// <summary>Its links that send, each with what it lets out toward whoever is not its partner. Another side's beam counts as talking [A].</summary>
    static IEnumerable<Emitter> Of(VehiclePawn vehicle)
    {
        bool ours = vehicle.Faction is { IsPlayer: true };
        if (ours && EmissionControl.Silent(vehicle)) yield break;
        DevicePlace place = VehicleDevices.PlaceOf(vehicle, MountMetres);
        if (!place.Valid) yield break;
        if ((!ours || EmissionControl.Open(vehicle)) && AircraftSensors.Working(vehicle, SensorKind.WideLink)?.link is { } wide) yield return As(vehicle, place, wide);
        if (AircraftSensors.Working(vehicle, SensorKind.NarrowLink)?.link is { } narrow && (!ours || NodeOf(vehicle) is { NarrowTalks: true })) yield return As(vehicle, place, narrow);
    }

    static Emitter As(VehiclePawn vehicle, DevicePlace place, DataLinkSpec link) =>
        VehicleDevices.AsEmitter(vehicle, place, EmitterUse.Talks, link.watts, new[] { new FloatRange(link.megahertz, link.megahertz) }, link.asideDbi, true);

    // ---- In words ----

    /// <summary>Its links, whether each works, and who shares what they see: "Data links: narrow, wide. Shared with Raven 2 and Amber Eyrie." Null with none.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        if (vehicle.Faction is not { IsPlayer: true } || !Carries(vehicle)) return null;
        Node? node = NodeOf(vehicle);
        var links = new List<string>(2);
        Say(SensorKind.NarrowLink, "PhobosDataLink_Narrow", false);
        Say(SensorKind.WideLink, "PhobosDataLink_Wide", node is { Jammed: true });
        string line = "PhobosDataLink_Line".Translate(links.ToCommaList().Named("LINKS")).Resolve();
        if (node == null || node.Narrow == null && node.Wide == null && node.Ear == null) return line;
        string hears = node.Hears.Select(static heard => heard.LabelShort).ToCommaList(useAnd: true);
        if (node.Silent)
            return line + " " + (node.Hears.Count == 0 ? "PhobosDataLink_SilentAlone".Translate() : "PhobosDataLink_Listens".Translate(hears.Named("WHO"))).Resolve();
        List<string> who = node.Tellers.Except(node.Hears).Select(static teller => teller.LabelShort).Concat(node.Homes.Select(static home => home.Parent.LabelCap)).ToList();
        if (who.Count > 0) line += " " + "PhobosDataLink_Shares".Translate(who.ToCommaList(useAnd: true).Named("WHO")).Resolve();
        if (node.Hears.Count > 0) line += " " + "PhobosDataLink_QuietHears".Translate(hears.Named("WHO")).Resolve();
        return who.Count + node.Hears.Count > 0 ? line : line + " " + "PhobosDataLink_Alone".Translate().Resolve();

        void Say(SensorKind kind, string key, bool jammed)
        {
            if (AircraftSensors.First(vehicle, kind) == null) return;
            string name = key.Translate().Resolve();
            string? why = jammed ? "PhobosDataLink_Jammed".Translate().Resolve() : AircraftSensors.WhyOut(vehicle, kind);
            links.Add(why == null ? name : "PhobosDataLink_Out".Translate(name.Named("LINK"), why.Named("WHY")).Resolve());
        }
    }

    /// <summary>What its radar jams, what it marks for the guns, its links' line and what its camera has aboard, for the inspect pane; null for none of them.</summary>
    internal static string? InspectWithCamera(VehiclePawn vehicle)
    {
        string said = string.Join("\n", new[] { AimedJamming.WhatFor(vehicle), AirSpotting.Inspect(vehicle), Inspect(vehicle), AircraftCamera.Inspect(vehicle) }.Where(static line => line != null));
        return said.Length == 0 ? null : said;
    }
}

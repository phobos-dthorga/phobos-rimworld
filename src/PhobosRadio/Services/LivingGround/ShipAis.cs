using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The AIS set a ship carries (Radio 0.460.0; docs/development/living-region.md, LR53), on her <see cref="WorldObjectDef"/>. A ship whose Def has
/// none sails dark: she sends nothing, and only a radar or an eye finds her (LR57's raiders).
/// </summary>
public sealed class ShipAisExtension : DefModExtension
{
    /// <summary>Her set, weighed by the link sum as a town's radio is: never on a map.</summary>
    public ThingDef? set;
}

/// <summary>
/// Ships on a chart (Radio 0.460.0; docs/development/living-region.md, LR53; the owner's card 5 of 13 Dec 2026, "World map and radar scope"). A home
/// station with an AIS receiver hears a coaster's AIS set by the ordinary link sum, one way, from her set to the station's marine antenna, and needs
/// nobody listening: the receiver decodes it by itself. What it hears goes on the world map and the radar scope by name, port and course, without a radar.
/// <para><b>The scale:</b> AIS is VHF, so it counts VHF's settled 1 km a tile (docs/development/decisions/radio-links.md): a coaster is heard some tens
/// of tiles out, where a real station hears about 20 nautical miles. The squeeze is the world's, as for every VHF link between tiles.</para>
/// <para>Cost: nothing per tick. For each ship (eight at most), one link sum to each home station's marine ends within <see cref="FarthestTiles"/>,
/// worked out again only when she moves to another tile or an hour has passed; each home's AIS ends are gathered again at most every 250 ticks. The
/// radar picture asks every 250 ticks while its tracks are kept, and reads what is kept.</para>
/// </summary>
public static class ShipAis
{
    /// <summary>The figure an AIS receiver sets on a station.</summary>
    public const string ReceiverFigure = "aisReceiver";

    /// <summary>The farthest a home is weighed for a ship, in tiles [A]: past a radio horizon of about 40 km for a 30 m mast and her 15 m one,
    /// at 1 km a tile, the sum would fail anyway; this spares the sums.</summary>
    public const float FarthestTiles = 40f;

    static readonly Dictionary<WorldObject_PhobosShip, (PlanetTile Tile, int Hour, List<Map> By)> heard = new();
    static readonly Dictionary<int, (int Tick, List<RelayNode> Ends)> ends = new();
    static readonly Dictionary<int, AisPicture> pictures = new();
    static readonly List<Map> NoHomes = new();
    static Game? game;
    static ModeDef? mode;
    static BandDef? marine;

    static ModeDef? Mode => mode ??= DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_Ais");
    static BandDef? Marine => marine ??= DefDatabase<BandDef>.GetNamedSilentFail("PhobosRadio_Marine");

    static void Reset()
    {
        if (game == Current.Game) return;
        heard.Clear();
        ends.Clear();
        pictures.Clear();
        game = Current.Game;
    }

    /// <summary>Her AIS set, or null for a ship that sails dark.</summary>
    public static ThingDef? SetOf(WorldObject_PhobosShip ship) => ship.def.GetModExtension<ShipAisExtension>()?.set;

    /// <summary>A home's stations with an AIS receiver, by each of their ends that works the marine band: kept 250 ticks.</summary>
    public static List<RelayNode> Ends(Map map)
    {
        Reset();
        int now = Find.TickManager.TicksGame;
        if (ends.TryGetValue(map.uniqueID, out var kept) && now - kept.Tick < GenTicks.TickRareInterval && now >= kept.Tick) return kept.Ends;
        var list = kept.Ends ?? new List<RelayNode>();
        list.Clear();
        if (Marine is { } band && map.Parent != null)
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (!RadioFlare.Works(station.parent) || RadioUpgrades.Figure(station.parent, ReceiverFigure, 0f) < 1f) continue;
                foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                    if (Contains(end.Bands, band)) list.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
            }
        list.Sort(static (a, b) => b.End.AntennaHeightMetres.CompareTo(a.End.AntennaHeightMetres));
        ends[map.uniqueID] = (now, list);
        return list;
    }

    static bool Contains(IReadOnlyList<BandDef> bands, BandDef band)
    {
        for (int i = 0; i < bands.Count; i++)
            if (bands[i] == band) return true;
        return false;
    }

    /// <summary>The homes whose AIS receivers hear her now; none for a ship that sails dark, is calling at a jetty, or is out of reach.</summary>
    public static List<Map> HeardAt(WorldObject_PhobosShip ship)
    {
        Reset();
        if (ship.Destroyed || ship.Calling || !ship.Tile.Valid || SetOf(ship) is not { } set) return NoHomes;
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (heard.TryGetValue(ship, out var kept) && kept.Tile == ship.Tile && kept.Hour == hour) return kept.By;
        List<Map> by = kept.By ?? new List<Map>();
        Work(ship, set, by);
        if (heard.Count > 32) heard.RemoveAll(static pair => pair.Key.Destroyed);
        heard[ship] = (ship.Tile, hour, by);
        return by;
    }

    /// <summary>A home whose AIS receiver hears her now, or null.</summary>
    public static Map? HeardBy(WorldObject_PhobosShip ship) => HeardAt(ship) is { Count: > 0 } by ? by[0] : null;

    static void Work(WorldObject_PhobosShip ship, ThingDef set, List<Map> into)
    {
        into.Clear();
        if (Mode is not { } ais || SettlementRadios.EndFor(set) is not { } end) return;
        var rules = RadioRulesDef.Current;
        RelayNode? aboard = null;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || WorldPlaces.TilesApart(map.Tile, ship.Tile) > FarthestTiles) continue;
            List<RelayNode> stations = Ends(map);
            if (stations.Count == 0) continue;
            // At sea her site is the water's: no hill lifts her mast.
            aboard ??= new RelayNode(end, ship.Tile, ship.ShipName, ship, Moving: true);
            foreach (RelayNode station in stations)
            {
                // One way only: her set sends, the station's receiver hears. Nothing is sent back.
                if (LinkBudgetService.EvaluateWorld(aboard, station, rules, ais) is not { } link || link.Budget.Forward.MarginDb < 0.0) continue;
                into.Add(map);
                if (Seen.Wants("radio.ais-heard", station.End.Thing))
                    Seen.Note("radio.ais-heard", station.End.Thing, ship.ShipName + " to " + map.Parent?.LabelCap, null, new[]
                    {
                        new KeyValuePair<string, double>("marginDb", link.Budget.Forward.MarginDb),
                        new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(map.Tile, ship.Tile)),
                    });
                break;
            }
        }
    }

    /// <summary>What she says of herself: her name, her port and where she is bound.</summary>
    public static string Says(WorldObject_PhobosShip ship) =>
        "PhobosRadioSea_AisSays".Translate(ship.ShipName.Named("SHIP"), ship.fromName.Named("FROM"), (ship.Homeward ? ship.fromName : ship.toName).Named("TO")).Resolve();

    /// <summary>The AIS picture of a home with an AIS receiver, for its radar picture (<see cref="MapComponent_PhobosRadar.AisPictures"/>).</summary>
    internal static void Collect(Map home, List<SentPicture> into)
    {
        Reset();
        if (Ends(home).Count == 0) return;
        if (!pictures.TryGetValue(home.uniqueID, out AisPicture? picture)) pictures[home.uniqueID] = picture = new AisPicture(home);
        into.Add(picture);
    }
}

/// <summary>
/// What a home's AIS receiver hears (Radio 0.460.0, LR53), as its radar picture holds it: each coaster heard, known at first sight by her name, as a
/// civil aircraft's transponder makes it known, and placed exactly. Taken again every 250 ticks from what <see cref="ShipAis"/> keeps.
/// </summary>
public sealed class AisPicture : SentPicture
{
    readonly Map home;

    public AisPicture(Map home)
    {
        this.home = home;
        RefreshTicks = GenTicks.TickRareInterval;
    }

    public override bool Sees(RadarTarget target, RadioRulesDef rules) => false;

    public override void Take(PlanetTile tile, RadioRulesDef rules)
    {
        if (GameComponent_PhobosSeaTraffic.Current is not { Ships.Count: > 0 } traffic) return;
        foreach (WorldObject_PhobosShip ship in traffic.Ships)
            if (ship != null && ShipAis.HeardAt(ship).Contains(home) && SeaTrafficTargets.TargetOf(ship) is { } target)
                Held.Add(target with { Civil = true, Says = ShipAis.Says(ship) });
    }
}

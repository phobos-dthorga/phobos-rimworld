using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The colony's VLF stations (Radio 0.496.0; docs/development/submarine-signals.md, VL7 and VL8): each registers as it spawns and goes as it despawns.
/// Not saved: the stations are buildings, and register again on load. Cost: a list of a few.
/// </summary>
public static class VlfStations
{
    static readonly List<CompVlfStation> all = new();
    static Game? game;

    static void Reset()
    {
        if (game == Current.Game) return;
        all.Clear();
        game = Current.Game;
    }

    internal static void Add(CompVlfStation station)
    {
        Reset();
        if (!all.Contains(station)) all.Add(station);
    }

    internal static void Remove(CompVlfStation station)
    {
        Reset();
        all.Remove(station);
    }

    /// <summary>Every station of the colony's, on the air or not.</summary>
    public static IReadOnlyList<CompVlfStation> All
    {
        get
        {
            Reset();
            all.RemoveAll(static station => station.parent is not { Spawned: true });
            return all;
        }
    }

    /// <summary>The colony's stations that can send now.</summary>
    public static IEnumerable<CompVlfStation> OnAir => All.Where(static station => station.OnAir);
}

/// <summary>
/// One place of the colony's that listens on VLF: a home with a radio station that has a VLF receiver fitted, or a caravan carrying a VLF receiver
/// (Radio 0.496.0, VL6). Made afresh for each look, never saved: its world object's id is what a timetable keeps.
/// </summary>
public sealed class VlfListener
{
    public int Id;
    public string Label = "";
    public PlanetTile Tile;
    public Map? Map;
    public Caravan? Caravan;

    /// <summary>Whether it hears now: a home always, a caravan only at a halt, where someone can set the loop up and listen.</summary>
    public bool Listening => Caravan == null || !Caravan.pather.MovingNow;

    /// <summary>The colony's own people there, who read what came.</summary>
    public IEnumerable<Pawn> People => Map != null ? Map.mapPawns.FreeColonistsSpawned
        : Caravan?.PawnsListForReading.Where(static pawn => pawn.IsColonist && pawn.needs?.mood != null) ?? Enumerable.Empty<Pawn>();
}

/// <summary>
/// Who of the colony's listens on VLF (Radio 0.496.0, VL6). <b>A station's receiver</b> is an upgrade (the <c>vlfReceiver</c> figure), heard through a loop in
/// its case, so it needs no aerial on the coax and nothing drawn; <b>a caravan's</b> is a receiver in a case among its goods (<see cref="VlfReceiverExtension"/>),
/// with someone of the colony's able to listen.
/// <para>Cost: asked once a game hour while the timetable has something to send, and when the send window opens: a look over the colony's homes'
/// stations and each caravan's goods.</para>
/// </summary>
public static class VlfListeners
{
    public const string ReceiverFigure = "vlfReceiver";

    /// <summary>Whether a home's radio station has a VLF receiver and works now.</summary>
    public static bool Hears(CompRadio station) =>
        station.Props.isStation && RadioUpgrades.Figure(station.parent, ReceiverFigure, 0f) >= 1f && RadioFlare.Works(station.parent);

    /// <summary>Every place of the colony's that can hear VLF, listening now or not.</summary>
    public static List<VlfListener> All()
    {
        var list = new List<VlfListener>();
        foreach (Map map in Find.Maps)
        {
            if (map.Parent == null || !WorldPlaces.PlayersPlace(map) || !WorldPlaces.OnSurface(map.Tile)) continue;
            if (!RadioNet.For(map).Stations.Any(Hears)) continue;
            list.Add(new VlfListener { Id = map.Parent.ID, Label = map.Parent.LabelCap, Tile = map.Tile, Map = map });
        }
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || !CarriesReceiver(caravan) || !caravan.PawnsListForReading.Any(CanListen)) continue;
            list.Add(new VlfListener { Id = caravan.ID, Label = caravan.LabelCap, Tile = caravan.Tile, Caravan = caravan });
        }
        return list;
    }

    /// <summary>The listener with this world object's id, or null where it no longer listens.</summary>
    public static VlfListener? WithId(int id) => All().FirstOrDefault(listener => listener.Id == id);

    static bool CarriesReceiver(Caravan caravan)
    {
        foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan))
            if (thing.def.HasModExtension<VlfReceiverExtension>()) return true;
        return false;
    }

    static bool CanListen(Pawn pawn) => pawn.IsColonist && !pawn.Downed && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Hearing);
}

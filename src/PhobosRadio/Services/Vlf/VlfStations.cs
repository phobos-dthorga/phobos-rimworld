using System;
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
    /// <summary>How far under the sea its aerial is, in metres (Radio 0.508.0, VL17): nought on land and on the surface; a boat under, her hull's depth, or
    /// her trailed wire's while it streams. It hears only what the depth rule still carries that deep.</summary>
    public double AerialDepthMetres;
    /// <summary>A receiver fitted to a boat hears under way (Radio 0.508.0); a receiver in a case among a caravan's goods only at a halt.</summary>
    public bool ListensUnderWay;
    /// <summary>Those who read what came, where they are not the caravan's own walkers: a boat's crew, aboard her.</summary>
    public List<Pawn>? Aboard;
    /// <summary>The hulls that hear, for when each last heard home (Radio 0.508.0, VL16): a caravan's boats with a receiver fitted.</summary>
    public List<Thing>? Hulls;

    /// <summary>Whether it hears now: a home always, a fitted receiver always, a caravan's case only at a halt, where someone can set the loop up and listen.</summary>
    public bool Listening => Caravan == null || ListensUnderWay || !Caravan.pather.MovingNow;

    /// <summary>Whether its aerial is shallow enough for a signal heard so: the depth rule's reach against how deep it is.</summary>
    public bool DeepEnough(VlfHeard heard) => heard.Heard && AerialDepthMetres <= heard.DepthMetres + 1e-9;

    /// <summary>The colony's own people there, who read what came.</summary>
    public IEnumerable<Pawn> People => Map != null ? Map.mapPawns.FreeColonistsSpawned
        : Aboard?.Where(static pawn => pawn.IsColonist && pawn.needs?.mood != null)
          ?? Caravan?.PawnsListForReading.Where(static pawn => pawn.IsColonist && pawn.needs?.mood != null) ?? Enumerable.Empty<Pawn>();
}

/// <summary>
/// What a caravan's own gear says of its listening, from a mod that knows the vehicles it is made of (Radio 0.508.0; docs/development/submarine-signals.md,
/// VL6 and VL17): whether a receiver is fitted, how deep its aerial is, and who is aboard to read what comes. Null from a source that has nothing to say.
/// </summary>
public readonly record struct VlfEar(bool Receiver, double AerialDepthMetres, bool ListensUnderWay, List<Pawn>? Aboard, List<Thing>? Hulls = null);

/// <summary>The sources of <see cref="VlfEar"/>, registered at start-up by the vehicles' side of the radio. Empty without Vehicle Framework: one empty loop.</summary>
public static class VlfEars
{
    static readonly List<Func<Caravan, VlfEar?>> sources = new();

    public static void Register(Func<Caravan, VlfEar?> source) => sources.Add(source);

    /// <summary>The first thing a source says of a caravan, or null.</summary>
    public static VlfEar? Of(Caravan caravan)
    {
        foreach (Func<Caravan, VlfEar?> source in sources)
            if (source(caravan) is { } ear) return ear;
        return null;
    }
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
            if (!caravan.IsPlayerControlled) continue;
            // Radio 0.508.0 (VL17): a boat's fitted receiver, her depth, and her crew aboard, from the vehicles' side; a case in her hold is as deep as she is.
            VlfEar? ear = VlfEars.Of(caravan);
            if (!(ear is { Receiver: true } || CarriesReceiver(caravan))) continue;
            List<Pawn>? aboard = ear?.Aboard;
            if (!(aboard ?? caravan.PawnsListForReading).Any(CanListen)) continue;
            list.Add(new VlfListener
            {
                Id = caravan.ID, Label = caravan.LabelCap, Tile = caravan.Tile, Caravan = caravan, Aboard = aboard, Hulls = ear?.Hulls,
                AerialDepthMetres = ear?.AerialDepthMetres ?? 0.0, ListensUnderWay = ear is { Receiver: true, ListensUnderWay: true },
            });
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

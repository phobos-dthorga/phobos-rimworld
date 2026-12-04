using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;
using Phobos.Framework.Persistence;

namespace Phobos.VehicleSystems;

/// <summary>Whether a convoy can talk to home now, and why: what the radio's own link budget found (EM33). <paramref name="HomeTile"/> is the
/// home it reaches (Framework 0.330.0, for advice by radio), or -1.</summary>
/// <remarks><paramref name="Morse"/> (Framework, with Radio 0.40.0): in touch only by Morse, which carries no speech: the radio's advice is held
/// to a marginal link's share, and nothing that needs talk (a lesson, a chat) goes over it.</remarks>
/// <para>Framework 0.391.0: <paramref name="Digital"/>, reached only by weak-signal digital (the radio's HF station upgrades): in touch, but
/// with no speech and no advice.</para>
/// <para>Framework 0.429.0: <paramref name="Faint"/>, reached only by speech too weak for every word: talk and advice by what gets through, and no orders.</para>
public readonly record struct ConvoyReach(bool InTouch, double DistanceKm, double HorizonKm, double MarginDb, string Line, int HomeTile = -1, bool Morse = false,
    bool Digital = false, bool Faint = false)
{
    /// <summary>Whether an order to a vehicle with nobody aboard gets through: in touch, and not only by faint speech (Framework 0.429.0).</summary>
    public bool CarriesOrders => InTouch && !Faint;
}

/// <summary>Something that can answer whether a convoy is in radio reach of home: the Radio Framework's tie-in, when it is installed.</summary>
public interface IConvoyReachSource
{
    ConvoyReach? Reach(Caravan convoy, float mastMetres);

    /// <summary>Buttons the radio offers a convoy on the world map (Framework 0.329.0: putting up a relay mast).</summary>
    IEnumerable<Gizmo> CaravanGizmos(Caravan convoy) => System.Linq.Enumerable.Empty<Gizmo>();

    /// <summary>A line for the radio's logbook (Framework 0.348.0: the medevac's calls); nothing without the Radio Framework.</summary>
    void Log(string text) { }

    /// <summary>
    /// Who the convoy hears on the common road channel (Framework 0.387.0, with Radio 0.83.0: life on the air RN27): another faction's
    /// travellers or a town near it, or null. Nothing without the Radio Framework.
    /// </summary>
    string? RoadChannel(Caravan convoy) => null;

    /// <summary>Whether home sees the road ahead of the convoy through a camera of its own (Framework 0.430.0, with Radio 0.180.0).</summary>
    bool SeenFromHome(Caravan convoy) => false;

    /// <summary>Lines on when home last heard the convoy and the mail that waits for it (Framework 0.442.0, with Radio 0.189.0); none without the Radio Framework.</summary>
    IEnumerable<string> HeardLines(Caravan convoy) => System.Linq.Enumerable.Empty<string>();

    /// <summary>
    /// Asks for someone on the radio to trade for a vehicle at a town (Framework 0.400.0, with Radio 0.136.0: trading by radio, the owner's
    /// cards of 1 Dec 2026). Null when it is asked (a colonist is called as one can be), else why it cannot be: the setting off, or no radio
    /// tie-in. The ask is withdrawn by setting its <see cref="Phobos.Framework.Trade.RemoteTradeAsk.Withdrawn"/>.
    /// </summary>
    string? AskTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) => "PhobosTownTrade_NoRadio".Translate().Resolve();

    /// <summary>
    /// Asks for someone on the radio to give the player's order to a convoy with nobody aboard (Framework 0.407.0, with Radio 0.146.0). Null when it
    /// is asked (it may be given at once), else why nobody can be called: the setting off, or a radio that does not know how.
    /// </summary>
    string? AskOrder(RoadOrder order) => "PhobosTownTrade_NoRadio".Translate().Resolve();

    /// <summary>Why no trade by radio can be asked for now, or null (Framework 0.400.0): asked as a town stop is set to trade.</summary>
    string? TradeRefusal() => "PhobosTownTrade_NoRadio".Translate().Resolve();

    /// <summary>Why nobody is on the line for this ask now, or null with someone on it (Framework 0.404.0, with Radio 0.140.0).</summary>
    string? LineRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) => "PhobosTownTrade_NoRadio".Translate().Resolve();

    /// <summary>Why the trade window cannot open for this ask now, or null (Framework 0.404.0).</summary>
    string? TradeWindowRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) => "PhobosTownTrade_NoRadio".Translate().Resolve();

    /// <summary>Opens the trade window for this ask, the colonist on the line as negotiator; says why not otherwise (Framework 0.404.0).</summary>
    void OpenTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) { }
}

/// <summary>
/// A convoy's radio reach home (Framework 0.325.0, EM33; docs/development/vehicle-road-work.md; the owner's card of 26 Nov 2026: "Both",
/// a supply drop guided in and an early ambush warning). D'thorga Framework only asks: the Radio Framework's vehicle tie-in answers, through
/// its one link budget, so without it a convoy is never in reach and nothing here shows. A Datum stopped with its mast up lifts the convoy's
/// antenna to <see cref="MastMetres"/>. Asked at most once a tenth of a game hour for each convoy; nothing runs while nobody asks.
/// </summary>
public static class ConvoyRadio
{
    /// <summary>The Datum's boom raised as a mast, in metres (agent's figure: a light truck's telescopic mast is commonly 9 to 15 m).</summary>
    public const float MastMetres = 10f;

    static IConvoyReachSource? source;
    // Framework 0.399.0 (the owner's card of 1 Dec 2026, "stale caches"): the core's tick cache, emptied as a game starts or loads.
    static readonly TickCache<Caravan, ConvoyReach?> cache = new(RoadWork.Interval * 2, 64);

    public static void Register(IConvoyReachSource reachSource) => source = reachSource;

    /// <summary>Whether anything can answer: the radio tie-in is loaded.</summary>
    public static bool Available => source != null;

    /// <summary>The convoy's mast height now: a Datum's boom raised at a halt, or nothing.</summary>
    public static float Mast(Caravan convoy) =>
        WorldComponent_PhobosRoadWork.Current?.JobOf<RoadMast>(convoy) is { heldUp: null } && !VehicleMotion.Moving(convoy) ? MastMetres : 0f;

    /// <summary>The convoy's reach home, or null with no radio tie-in or no radio to ask with; kept for a tenth of a game hour.</summary>
    public static ConvoyReach? Of(Caravan convoy)
    {
        if (source == null || convoy.Faction != Faction.OfPlayer) return null;
        if (cache.TryGet(convoy, out ConvoyReach? held, RoadWork.Interval)) return held;
        ConvoyReach? reach = source.Reach(convoy, Mast(convoy));
        cache.Set(convoy, reach);
        return reach;
    }

    /// <summary>
    /// The convoy's reach home as last worked out, while it is fresh (two tenths of a game hour), or null; never works it out (Framework
    /// 0.353.0: the in-touch mood reads it, which must never compute).
    /// </summary>
    public static ConvoyReach? Kept(Caravan convoy) =>
        cache.TryGet(convoy, out ConvoyReach? held) ? held : null;

    /// <summary>Asks again at once: a mast went up or down.</summary>
    public static void Forget(Caravan convoy) => cache.Forget(convoy);

    public static bool InTouch(Caravan convoy) => Of(convoy) is { InTouch: true };

    /// <summary>Whether a convoy with nobody aboard hears its orders from home.</summary>
    public static bool CarriesOrders(Caravan convoy) => Of(convoy) is { CarriesOrders: true };

    /// <summary>Whether home sees the road ahead of the convoy through a camera of its own (Framework 0.430.0); never without the Radio Framework.</summary>
    public static bool SeenFromHome(Caravan convoy) => source != null && convoy.Faction == Faction.OfPlayer && source.SeenFromHome(convoy);

    /// <summary>When home last heard the convoy, and the mail that waits for it (Framework 0.442.0): reads what home keeps, and works nothing out.</summary>
    public static IEnumerable<string> HeardLines(Caravan convoy) =>
        source == null || convoy.Faction != Faction.OfPlayer ? System.Linq.Enumerable.Empty<string>() : source.HeardLines(convoy);

    static readonly TickCache<Caravan, string?> roadCache = new(RoadWork.Interval, 64);

    /// <summary>
    /// Who the convoy hears on the road channel (Framework 0.387.0; the radio's RN27): other travellers or a town near it, as the Radio
    /// Framework's tie-in finds them through its one link budget; null without it, or with nobody heard. Kept a tenth of a game hour, as the
    /// reach home is.
    /// </summary>
    public static string? RoadChannel(Caravan convoy)
    {
        if (source == null || convoy.Faction != Faction.OfPlayer) return null;
        return roadCache.Get(convoy, source.RoadChannel);
    }

    /// <summary>Asks the radio for someone to trade for a vehicle at a town (Framework 0.400.0): null when asked, else why not.</summary>
    public static string? AskTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) =>
        source == null ? "PhobosTownTrade_NoRadio".Translate().Resolve() : source.AskTrade(ask);

    /// <summary>Asks the radio for someone to give the player's order to a crewless convoy (Framework 0.407.0): null when asked, else why not.</summary>
    public static string? AskOrder(RoadOrder order) =>
        source == null ? "PhobosTownTrade_NoRadio".Translate().Resolve() : source.AskOrder(order);

    /// <summary>Why a town stop cannot trade by radio now, or null (Framework 0.400.0).</summary>
    public static string? TradeRefusal() => source == null ? "PhobosTownTrade_NoRadio".Translate().Resolve() : source.TradeRefusal();

    /// <summary>Why nobody is on the line for this ask now, or null with someone on it (Framework 0.404.0).</summary>
    public static string? LineRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) =>
        source == null ? "PhobosTownTrade_NoRadio".Translate().Resolve() : source.LineRefusal(ask);

    /// <summary>Why the trade window cannot open for this ask now, or null (Framework 0.404.0).</summary>
    public static string? TradeWindowRefusal(Phobos.Framework.Trade.RemoteTradeAsk ask) =>
        source == null ? "PhobosTownTrade_NoRadio".Translate().Resolve() : source.TradeWindowRefusal(ask);

    /// <summary>Opens the trade window for this ask (Framework 0.404.0).</summary>
    public static void OpenTrade(Phobos.Framework.Trade.RemoteTradeAsk ask) => source?.OpenTrade(ask);

    /// <summary>Writes a line in the radio's logbook, when the Radio Framework keeps one (Framework 0.348.0).</summary>
    public static void Log(string text) => source?.Log(text);

    /// <summary>The radio's buttons for a convoy, or none without the Radio Framework.</summary>
    public static IEnumerable<Gizmo> Gizmos(Caravan convoy) =>
        source == null || convoy.Faction != Faction.OfPlayer ? System.Linq.Enumerable.Empty<Gizmo>() : source.CaravanGizmos(convoy);
}

/// <summary>The Datum's boom raised as a radio mast at a halt (Framework 0.325.0, EM33): no work to finish; it stands until the convoy drives
/// on or the player lowers it.</summary>
public sealed class RoadMast : RoadHaltJob
{
    public override string? Refusal(bool starting) => RoadWork.MastRefusal(caravan!, vehicle!);

    public override void Work(float hours) { }

    public override string LeftText() => "PhobosRadioReach_MastLeft".Translate(caravan!.LabelCap.Named("CARAVAN")).Resolve();

    public override string InspectLine() => "PhobosRadioReach_InspectMast".Translate(vehicle!.LabelShort.Named("VEHICLE"),
        ConvoyRadio.MastMetres.ToString("0").Named("METRES")).Resolve();

    public override void Ended()
    {
        if (caravan != null) ConvoyRadio.Forget(caravan);
    }

    public override void ExposeData()
    {
        Scribe_References.Look(ref caravan, "PhobosMastCaravan");
        Scribe_References.Look(ref vehicle, "PhobosMastTruck");
    }
}

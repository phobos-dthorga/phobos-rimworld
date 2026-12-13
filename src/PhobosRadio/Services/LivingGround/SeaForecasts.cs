using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Sea forecasts sent to ships (Radio 0.464.0; docs/development/living-region.md, LR52; the owner's cards of 13 and 14 Dec 2026). Every
/// <see cref="RadioRulesDef.seaForecastHours"/> hours a home with a coast station sends on NAVTEX the sea its harbour boards read ahead. A port
/// hears it by the ordinary link sum, one way, from the station's mast to the NAVTEX receiver aboard a ship in that port; nothing is sent back.
/// A coaster in a port that heard it reads the forecast's hours ahead before she sails, where by herself she sees only
/// <see cref="SeaVoyageRule.OwnLookHours"/>.
/// <para><b>Who hears it</b> (the owner's card, "Free gale word, then subscribe", as the frost trade does): a port that takes the colony's sea
/// forecasts hears every sending; any other port in reach hears only a free gale warning, when a ship of its own in port would be held by it. A
/// free warning that measurably spared a ship's cargo makes her port warmer and has it ask for the forecasts, for a flat fee a year, renewed only
/// while they keep sparing it something. Needs the living economy: without it nothing is measured or paid, and the forecasts still keep ships in port.</para>
/// <para><b>No dice</b>: the forecast is the sea as it will be (<see cref="TileSea"/>), so it never misses; what it spared is the share of her cargo
/// the sea would have cost her, counted only where her own look would have sailed her.</para>
/// <para>Cost: every four hours, for each home with a coast station and a harbour board reading past a skipper's own look, one link sum to each port
/// that takes the forecasts and to the port of each ship in port (eight ships at most), and for those not taking them, at most twelve sea readings
/// a ship. A ship in port asks one dictionary look when she reads the sea, every six hours.</para>
/// </summary>
public static class SeaForecasts
{
    /// <summary>The ports that heard the last sending, by town id: when, and how many hours ahead it read. Not saved: worked out again at the next
    /// sending, at most <see cref="RadioRulesDef.seaForecastHours"/> later.</summary>
    static readonly Dictionary<int, (int Tick, int Hours)> heard = new();
    static Game? game;
    static ModeDef? mode;
    static BandDef? band;
    static ThingDef? receiver;

    static RadioRulesDef Rules => RadioRulesDef.Current;
    static GameComponent_PhobosEconomy? Store => RadioMod.Settings.livingEconomy ? GameComponent_PhobosEconomy.Current : null;
    internal static ModeDef? Mode => mode ??= DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_Navtex");
    static BandDef? Band => band ??= DefDatabase<BandDef>.GetNamedSilentFail("PhobosRadio_Navtex");
    internal static ThingDef? Receiver => receiver ??= DefDatabase<ThingDef>.GetNamedSilentFail("PhobosRadio_ShipNavtexReceiver");

    static void Reset()
    {
        if (game == Current.Game) return;
        heard.Clear();
        game = Current.Game;
    }

    /// <summary>The town's subscription to the colony's sea forecasts, or null.</summary>
    public static ForecastSubscription? Of(Settlement town) => Store?.SeaForecasts.FirstOrDefault(sub => sub.town == town.ID);

    /// <summary>How many hours ahead the forecast her port last heard still reads for her, or 0 when it heard none, or the last is past its time.</summary>
    public static int HoursFor(WorldObject_PhobosShip ship)
    {
        Reset();
        if (ship.HomePort is not { } port || !heard.TryGetValue(port.ID, out var word)) return 0;
        int since = (Find.TickManager.TicksGame - word.Tick) / GenDate.TicksPerHour;
        return since < 0 || since > Rules.seaForecastHours ? 0 : Math.Max(0, word.Hours - since);
    }

    /// <summary>A home's coast stations: each end that sends on NAVTEX, of a station that works (and, with <paramref name="only"/>, that it
    /// allows: LR66's weather radar).</summary>
    internal static List<RelayNode> Ends(Map map, Func<CompRadio, bool>? only = null)
    {
        var list = new List<RelayNode>();
        if (Band is not { } navtex || map.Parent == null) return list;
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            if (!RadioFlare.Works(station.parent) || only != null && !only(station)) continue;
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
                if (end.Bands.Contains(navtex) && end.SendsOn(navtex)) list.Add(new RelayNode(end, map.Tile, map.Parent.LabelCap, map, SiteMetres: RelayNode.SiteOf(map.Tile)));
        }
        return list;
    }

    /// <summary>
    /// A sending (every <see cref="RadioRulesDef.seaForecastHours"/> hours, by the sea traffic): each home with a coast station and a board reading past a
    /// skipper's own look tells the ports in reach. The ships in port are those of <paramref name="ships"/>.
    /// </summary>
    internal static void Send(IReadOnlyList<WorldObject_PhobosShip> ships)
    {
        Reset();
        heard.Clear();
        if (Mode is not { } navtex || Receiver is not { } set || SettlementRadios.EndFor(set) is not { } aboard) return;
        int now = Find.TickManager.TicksGame;
        RadioRulesDef rules = Rules;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            int hours = SeaTravellers.BoardHours?.Invoke(map) ?? 0;
            if (SeaVoyageRule.LookHours(hours) <= SeaVoyageRule.OwnLookHours) continue;
            List<RelayNode> stations = Ends(map);
            if (stations.Count == 0) continue;
            foreach (Settlement port in PortsFor(ships))
            {
                if (port.Destroyed || WorldPlaces.TilesApart(map.Tile, port.Tile) > rules.seaForecastFarthestTiles) continue;
                bool subscribed = Of(port) != null;
                bool gale = !subscribed && ships.Any(ship => ship.HomePort == port && ship.ForecastWouldHold(hours));
                if (!subscribed && !gale) continue;
                if (Heard(stations, new RelayNode(aboard, port.Tile, port.LabelCap, port), rules, navtex) is not { } margin) continue;
                heard[port.ID] = (now, heard.TryGetValue(port.ID, out var before) ? Math.Max(before.Hours, hours) : hours);
                if (gale)
                    RadioLog.Add(RadioLogKind.World, "PhobosSeaForecast_GaleWord".Translate(map.Parent.LabelCap.Named("HOME"), port.LabelCap.Named("TOWN")).Resolve());
                if (Seen.Wants("radio.sea-forecast-sent", null, gale ? "gale" : "subscriber"))
                    Seen.Note("radio.sea-forecast-sent", null, map.Parent.LabelCap + " to " + port.LabelCap, gale ? "gale" : "subscriber", new[]
                    {
                        new KeyValuePair<string, double>("marginDb", margin), new KeyValuePair<string, double>("hours", hours),
                        new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(map.Tile, port.Tile)),
                    });
            }
        }
    }

    /// <summary>The ports a sending is for: those that take the forecasts, and the home ports of ships waiting in port.</summary>
    static IEnumerable<Settlement> PortsFor(IReadOnlyList<WorldObject_PhobosShip> ships)
    {
        var seen = new HashSet<int>();
        if (Store is { } store)
            foreach (ForecastSubscription sub in store.SeaForecasts)
                if (Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == sub.town) is { } town && seen.Add(town.ID)) yield return town;
        foreach (WorldObject_PhobosShip ship in ships)
            if (!ship.Destroyed && ship.InPort && ship.HomePort is { } port && seen.Add(port.ID)) yield return port;
    }

    /// <summary>The margin, in dB, by which the best of a home's coast stations reaches a port's receiver, one way; null where none does.</summary>
    internal static double? Heard(List<RelayNode> stations, RelayNode port, RadioRulesDef rules, ModeDef navtex)
    {
        double? best = null;
        foreach (RelayNode station in stations)
            if (LinkBudgetService.EvaluateWorld(station, port, rules, navtex) is { } link && link.Budget.Forward.MarginDb >= 0.0
                && (best == null || link.Budget.Forward.MarginDb > best)) best = link.Budget.Forward.MarginDb;
        return best;
    }

    // ---- What it spared, and the trade (the owner's card 3: the ports pay, through the forecast trade) ----

    /// <summary>
    /// A forecast held a ship of this port that her own look would have sailed into a sea above her limit: it spared the port <paramref name="silver"/>.
    /// A port that takes the forecasts counts it towards its year; one the free warning spared grows warmer and, once a year, asks for them.
    /// </summary>
    internal static void Saved(GameComponent_PhobosEconomy store, Settlement town, double silver)
    {
        if (silver <= 0) return;
        if (store.SeaForecasts.FirstOrDefault(sub => sub.town == town.ID) is { } sub)
        {
            sub.savedNow += silver;
            if (Seen.Wants("radio.sea-forecast-saved", null, "subscriber"))
                Seen.Note("radio.sea-forecast-saved", null, town.LabelCap, "subscriber", new[] { new KeyValuePair<string, double>("silver", silver) });
            return;
        }
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, WeatherByRadio.FrostGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        string text = "PhobosSeaForecast_Saved".Translate(town.LabelCap.Named("TOWN"), ((int)silver).Named("SILVER"), WeatherByRadio.FrostGoodwill.Named("GOODWILL")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.sea-forecast-saved", null, "free"))
            Seen.Note("radio.sea-forecast-saved", null, town.LabelCap, "free", new[] { new KeyValuePair<string, double>("silver", silver) });
        int year = GameComponent_PhobosEconomy.YearOf(store.Quadrum);
        if (store.SeaAsked.TryGetValue(town.ID, out int asked) && asked >= year || town.Faction.HostileTo(Faction.OfPlayer)) return;
        store.SeaAsked[town.ID] = year;
        int fee = ForecastTrade.FeeOf(town);
        var letter = (ChoiceLetter_PhobosForecastAsk)LetterMaker.MakeLetter(ForecastTradeDefOf.PhobosRadio_ForecastAsk);
        letter.Set(town, "PhobosSeaForecast_AskLabel".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosSeaForecast_AskText".Translate(town.LabelCap.Named("TOWN"), ((int)silver).Named("SILVER"), ForecastTrade.PayText(town, fee).Named("FEE"),
                Rules.seaForecastHours.Named("HOURS")).Resolve(), sea: true);
        letter.EndsAt(Find.TickManager.TicksGame + GenDate.TicksPerDay * 7);
        Find.LetterStack.ReceiveLetter(letter);
        if (Seen.Wants("radio.sea-forecast-asked", null)) Seen.Note("radio.sea-forecast-asked", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", fee) });
    }

    /// <summary>Why the colony cannot take a port on now, or null.</summary>
    public static string? AcceptRefusal(Settlement? town) =>
        town is not { Destroyed: false } ? "PhobosForecastTrade_TownGone".Translate().Resolve()
        : Store is not { } store ? "PhobosForecastTrade_NoEconomy".Translate().Resolve()
        : store.SeaForecasts.Any(sub => sub.town == town.ID) ? "PhobosSeaForecast_Already".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : null;

    /// <summary>The colony says yes: the port hears every sending from now and pays its first year's fee.</summary>
    public static void Accept(Settlement town)
    {
        if (AcceptRefusal(town) != null || Store is not { } store) return;
        int year = GameComponent_PhobosEconomy.YearOf(GameComponent_PhobosEconomy.QuadrumNow);
        var sub = new ForecastSubscription { town = town.ID, since = year };
        ForecastTradeRule.NewYear(sub, year, ForecastTrade.FeeOf(town));
        store.SeaForecasts.Add(sub);
        store.Changed();
        string text = "PhobosSeaForecast_Taken".Translate(town.LabelCap.Named("TOWN"), ForecastTrade.Pay(town, sub.fee).Named("PAID")).Resolve();
        Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.sea-forecast-taken", null)) Seen.Note("radio.sea-forecast-taken", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("fee", sub.fee) });
    }

    /// <summary>The year turns: a port the forecasts spared nothing in two years lets them go; each other pays its fee for the new year.</summary>
    internal static void YearTurned(GameComponent_PhobosEconomy store, int closedYear)
    {
        foreach (ForecastSubscription sub in store.SeaForecasts.ToList())
        {
            if (Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == sub.town && !town.Destroyed) is not { } town)
            {
                store.SeaForecasts.Remove(sub);
                continue;
            }
            string text;
            if (ForecastTradeRule.Ends(sub, closedYear) is { } why)
            {
                store.SeaForecasts.Remove(sub);
                text = "PhobosSeaForecast_Ended".Translate(town.LabelCap.Named("TOWN")).Resolve();
                Messages.Message(text, town, MessageTypeDefOf.NegativeEvent);
                if (Seen.Wants("radio.sea-forecast-ended", null, why)) Seen.Note("radio.sea-forecast-ended", null, town.LabelCap, why);
            }
            else
            {
                int saved = (int)sub.savedNow;
                ForecastTradeRule.NewYear(sub, closedYear + 1, ForecastTrade.FeeOf(town));
                text = "PhobosSeaForecast_Renewed".Translate(town.LabelCap.Named("TOWN"), saved.Named("SAVED"), ForecastTrade.Pay(town, sub.fee).Named("PAID")).Resolve();
                Messages.Message(text, town, MessageTypeDefOf.PositiveEvent, historical: false);
            }
            RadioLog.Add(RadioLogKind.Diplomacy, text);
        }
        store.Changed();
    }

    /// <summary>The port's line on the Ledger's Economy page, or null for a town that does not take the sea forecasts.</summary>
    public static string? LedgerLine(Settlement town) => Of(town) is not { } sub ? null
        : "PhobosSeaForecast_Ledger".Translate(sub.fee.Named("FEE"), ((int)sub.savedNow).Named("SAVED")).Resolve();
}

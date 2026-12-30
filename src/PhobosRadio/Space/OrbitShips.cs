using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Identity;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Ships passing overhead, by radio (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14): a home's own station hears a trade ship coming, says that one is there
/// where no comms console does, and hails her. One link budget decides, the ship straight overhead at the orbit's height (<see cref="LinkBudgetService.EvaluateOverhead"/>).
/// The comms console goes on as before. What children ask her crew is <see cref="ShipTalk"/>.
/// <para>Cost: one link a station antenna when a ship comes and when somebody asks, kept a rare tick; once a game hour, a look at each home's list of ships, which is
/// nearly always empty. Nothing is saved but what <see cref="ShipTalk"/> keeps.</para>
/// </summary>
public static class OrbitShips
{
    static readonly TickCache<Map, List<(Thing Station, LinkEvaluation Link)>> links = new(GenTicks.TickRareInterval, 16);

    /// <summary>What each working station of a home has to a ship overhead, by the best of its antennas, weak ones too. A ship over a home that is itself in orbit is taken
    /// to be as far off [authored].</summary>
    static List<(Thing Station, LinkEvaluation Link)> Links(Map map) => links.Get(map, static home =>
    {
        var best = new List<(Thing Station, LinkEvaluation Link)>();
        RadioRulesDef rules = RadioRulesDef.Current;
        if (rules.shipSet == null || SettlementRadios.EndFor(rules.shipSet) is not { } set) return best;
        set.SkyShape = SkyShape.Even;
        set.Circular = true;
        set.LooksUp = true;
        foreach (RelayNode node in FactionDoctors.StationEnds(home))
        {
            if (LinkBudgetService.EvaluateOverhead(node, set, rules.orbitHeightMetres, rules) is not { } link) continue;
            Thing station = node.End.Radio.parent;
            int at = best.FindIndex(known => known.Station == station);
            if (at < 0) best.Add((station, link));
            else if (link.MarginDb > best[at].Link.MarginDb) best[at] = (station, link);
        }
        return best;
    });

    /// <summary>What a station has to a ship overhead now, or null: no antenna on a band ships use, or no power.</summary>
    public static LinkEvaluation? LinkFrom(Thing station)
    {
        if (station.Map is not { } map) return null;
        foreach ((Thing Station, LinkEvaluation Link) known in Links(map))
            if (known.Station == station) return known.Link;
        return null;
    }

    /// <summary>Whether a station makes out what a ship overhead says, whether or not she hears it.</summary>
    static bool Hears(LinkEvaluation link) => SpareDb(link) >= 0;

    /// <summary>What a station has to spare on what it hears of a ship overhead, in dB over the least that can be made out.</summary>
    static double SpareDb(LinkEvaluation link) => link.Budget.Reverse.MarginDb - RadioRulesDef.Current.marginalDb;

    /// <summary>The station of a home that hears a ship best; null when none hears her.</summary>
    static (Thing Station, LinkEvaluation Link)? BestHearing(Map map)
    {
        (Thing Station, LinkEvaluation Link)? best = null;
        foreach ((Thing Station, LinkEvaluation Link) known in Links(map))
            if (Hears(known.Link) && (best == null || SpareDb(known.Link) > SpareDb(best.Value.Link))) best = known;
        return best;
    }

    /// <summary>The ships passing over a home.</summary>
    public static List<PassingShip> Over(Map map) => map.passingShipManager.passingShips;

    /// <summary>Why this station cannot reach a ship overhead, in the player's words, or null.</summary>
    public static string? Refusal(Thing station)
    {
        if (LinkFrom(station) is not { } link) return "PhobosRadioShips_NoAntenna".Translate().Resolve();
        if (link.InTouch) return null;
        return (Hears(link) ? "PhobosRadioShips_TheyCannotHear".Translate() : "PhobosRadioShips_TooWeak".Translate()).Resolve();
    }

    /// <summary>The ship overhead that a home's turning antennas stand straight up at, for looks and for the player (<see cref="SkyMounts"/>): the first that it knows of,
    /// when ships use one of these bands.</summary>
    internal static SkyTarget? Target(Map map, List<BandDef>? bands)
    {
        if (Over(map).Count == 0 || RadioRulesDef.Current.shipSet?.GetCompProperties<CompProperties_Radio>() is not { } set || (bands != null && !set.bands.Exists(bands.Contains))) return null;
        PassingShip? ship = Over(map).FirstOrDefault(over => over is not TradeShip { WasAnnounced: false });
        return ship == null ? null : new SkyTarget(map.Parent, ship.name, RadioRulesDef.Current.orbitHeightMetres, Still: false, Up: true, RisesInTicks: 0);
    }

    // ---- Hearing one coming ----

    static readonly MethodInfo? canSpawn = AccessTools.Method(typeof(IncidentWorker_OrbitalTraderArrival), "CanSpawn");

    /// <summary>Holds a trade ship the storyteller sends for as long as a home hears her coming, and says so. True when she was held (the caller skips her).</summary>
    public static bool TryHold(FiringIncident fi)
    {
        if (fi?.def?.Worker is not IncidentWorker_OrbitalTraderArrival || fi.parms is not { forced: false, quest: null, target: Map { IsPlayerHome: true } map }) return false;
        return Hold(map, fi.def, fi.parms) == null;
    }

    /// <summary>The same: why no ship was held, for the dev action, or null when one was. Nobody is woken, and a ship that nobody hears comes as the game sends her.</summary>
    internal static string? Hold(Map map, IncidentDef incident, IncidentParms parms)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (BestHearing(map) is not { } heard) return "no working station hears a ship overhead";
        double spare = SpareDb(heard.Link);
        // Radio 0.193.0 (docs/development/radio-huge-telescopes.md, HT11): a great dish picks a ship up from twice as far out as any other antenna may.
        bool dish = Telescopes.All.Any(telescope => telescope.TelescopeMap == map && telescope.Stopped == null && telescope.State.guestHours <= 0f && telescope is CompTelescope { Props.sweeps: true });
        double hours = PassingShipRule.HoursAhead(spare, rules.orbitHeightMetres, rules.shipApproachMetresPerSecond, rules.shipHeardLeastHours, rules.shipHeardMostHours * (dish ? 2f : 1f));
        if (hours <= 0) return "a ship overhead is heard with " + spare.ToString("0") + " dB to spare, too little to hear her coming";
        if (RadioWatch.Of(map, fresh: true).FirstListener is not { } listener) return "nobody is listening";
        if (!incident.Worker.CanFireNow(parms)) return "the game sends no ship now";
        if (parms.traderKind == null && !PickKind(map, incident, out parms.traderKind)) return "no kind of trader comes here";
        int ticks = Mathf.RoundToInt((float)(hours * GenDate.TicksPerHour));
        // Queued, she comes through the storyteller again, then as any ship does; she is tried for as long as the game tries its own.
        Find.Storyteller.incidentQueue.Add(incident, Find.TickManager.TicksGame + ticks, parms, GenDate.TicksPerDay);
        double metres = PassingShipRule.MetresOut(hours, rules.orbitHeightMetres, rules.shipApproachMetresPerSecond);
        NamedArgument who = listener.LabelShort.Named("LISTENER"), kind = parms.traderKind.label.Named("KIND"), time = ticks.ToStringTicksToPeriod().Named("TIME");
        string text = "PhobosRadioShips_Coming".Translate(who, heard.Station.LabelShort.Named("STATION"), kind, map.Parent.LabelCap.Named("COLONY"),
            WorldDistance.Text(metres / 1000.0).Named("KM"), time).Resolve() + ChildrenLine(map);
        Find.LetterStack.ReceiveLetter("PhobosRadioShips_ComingLabel".Translate(), text, LetterDefOf.PositiveEvent, new LookTargets(heard.Station));
        RadioLog.Add(RadioLogKind.World, "PhobosRadioShips_LogComing".Translate(who, kind, time).Resolve());
        if (Seen.Wants("radio.ship-heard-coming", heard.Station))
            Seen.Note("radio.ship-heard-coming", heard.Station, parms.traderKind.label + " in " + ticks.ToStringTicksToPeriod(), null,
                new[] { new KeyValuePair<string, double>("hours", hours), new KeyValuePair<string, double>("spareDb", spare) });
        return null;
    }

    /// <summary>Which kind of trader comes, by the game's own rule, so that the ship that comes is the one that was heard.</summary>
    static bool PickKind(Map map, IncidentDef incident, out TraderKindDef kind) =>
        DefDatabase<TraderKindDef>.AllDefs.Where(def => def.orbital && canSpawn?.Invoke(incident.Worker, new object[] { map, def }) is true)
            .TryRandomElementByWeight(def => def.CalculatedCommonality, out kind);

    /// <summary>What children may do with her, where a home has any.</summary>
    static string ChildrenLine(Map map) =>
        map.mapPawns.FreeColonistsSpawned.Any(ShipTalk.IsChild) ? "\n\n" + "PhobosRadioShips_Children".Translate().Resolve() : "";

    // ---- With no comms console ----

    /// <summary>Once a game hour: a ship that no comms console announced is announced by whoever listens at a station that hears her, in the game's own words.</summary>
    public static void Hourly()
    {
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && Over(map).Count > 0) Announce(map);
        ShipTalk.Forget();
    }

    internal static void Announce(Map map)
    {
        foreach (PassingShip passing in Over(map))
        {
            if (passing is not TradeShip { WasAnnounced: false, Departed: false } ship) continue;
            if (BestHearing(map) is not { } heard || RadioWatch.Of(map, fresh: true).FirstListener is not { } listener) return;
            ship.WasAnnounced = true;
            bool answers = heard.Link.InTouch;
            NamedArgument who = listener.LabelShort.Named("LISTENER"), station = heard.Station.LabelShort.Named("STATION");
            string text = "TraderArrival".Translate(ship.name, ship.def.label,
                ship.Faction == null ? "TraderArrivalNoFaction".Translate() : "TraderArrivalFromFaction".Translate(ship.Faction.Named("FACTION"))).Resolve();
            text += "\n\n" + (answers ? "PhobosRadioShips_HeardHere".Translate(who, station) : "PhobosRadioShips_HeardOnly".Translate(who, station)).Resolve();
            Find.LetterStack.ReceiveLetter(ship.def.LabelCap, text + (answers ? ChildrenLine(map) : ""), LetterDefOf.PositiveEvent, new LookTargets(heard.Station));
            RadioLog.Add(RadioLogKind.World, "PhobosRadioShips_LogHeard".Translate(who, ship.FullTitle.Named("SHIP")).Resolve());
            if (Seen.Wants("radio.ship-announced", heard.Station)) Seen.Note("radio.ship-announced", heard.Station, ship.FullTitle);
        }
    }

    /// <summary>A ship a station announced is leaving, with no comms console to say so.</summary>
    internal static void Leaving(PassingShip passing)
    {
        if (passing is not TradeShip { WasAnnounced: true } ship || ship.Map is not { IsPlayerHome: true } map
            || map.listerBuildings.ColonistsHaveBuilding(thing => thing.def.IsCommsConsole) || BestHearing(map) is not { } heard) return;
        Messages.Message("PhobosRadioShips_Left".Translate(ship.FullTitle.Named("SHIP")).Resolve(), new LookTargets(heard.Station), MessageTypeDefOf.SituationResolved, historical: false);
        if (Seen.Wants("radio.ship-left", heard.Station)) Seen.Note("radio.ship-left", heard.Station, ship.FullTitle);
    }

    // ---- Hailing one ----

    static readonly MethodInfo? canCommunicate = AccessTools.Method(typeof(PassingShip), "CanCommunicateWith");

    /// <summary>Why this colonist cannot trade with a ship by radio, whatever they call from, or null: what the comms console asks too.</summary>
    public static string? TradeRefusal(PassingShip ship, Pawn pawn)
    {
        if (Gone(ship, pawn.Map)) return "PhobosRadioShips_Gone".Translate().Resolve();
        if (canCommunicate?.Invoke(ship, new object[] { pawn }) is AcceptanceReport { Accepted: false } no)
            return no.Reason.NullOrEmpty() ? "PhobosRadioShips_WillNotDeal".Translate(pawn.LabelShort.Named("PAWN")).Resolve() : no.Reason;
        return Building_OrbitalTradeBeacon.AllPowered(ship.Map).Any() ? null : "MessageNeedBeaconToTradeWithShip".Translate().Resolve();
    }

    /// <summary>Whether a ship is no longer over this map.</summary>
    public static bool Gone(PassingShip? ship, Map? map) => ship == null || ship.Departed || map == null || ship.Map != map;

    /// <summary>The colony speaks with a ship: what a hail opens, once she has answered.</summary>
    public static void Open(PassingShip ship, Pawn pawn, Thing station, bool handheld)
    {
        Worked(ship, pawn, station);
        string variant = handheld ? "handheld" : "desk";
        if (Seen.Wants("radio.ship-hailed", pawn, variant)) Seen.Note("radio.ship-hailed", pawn, ship.GetCallLabel() + " from " + station.LabelShort, variant);
        ship.TryOpenComms(pawn);
    }

    /// <summary>How long a hail takes to get across beyond saying it once, in ticks.</summary>
    public static int WaitTicks(Thing station) => LinkFrom(station) is { } link ? SpeechLines.RequestTicks(link.Mode, link.MarginDb) : 0;

    /// <summary>A number that is always the same for the same ship.</summary>
    internal static int SeedOf(PassingShip ship) => GenText.StableStringHash(ship.GetUniqueLoadID());

    /// <summary>A ship's callsign [authored]: a prefix from her name, a digit and letters of her own, and "/S" for a station in space.</summary>
    public static string CallOf(PassingShip ship)
    {
        int seed = SeedOf(ship);
        return QslRule.Callsign(QslRule.PlacePrefix(ship.name ?? "", seed), (seed & 0x7FFF) % 180 - 90, seed) + "/S";
    }

    /// <summary>A contact with a ship: in the Log, and the first with each earns her card.</summary>
    public static void Worked(PassingShip ship, Pawn pawn, Thing station)
    {
        if (LinkFrom(station) is not { } link) return;
        string call = CallOf(ship), report = RadioQsl.Report(link.MarginDb, link.Mode.keyed);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioShips_LogHailed".Translate(pawn.LabelShort.Named("PAWN"), ship.GetCallLabel().Named("SHIP")).Resolve(),
            new RadioLogContact(call, link.Band, link.Mode, report, link.A.Radio.Props.transmitPowerWatts, ship.Faction));
        if (RadioQsl.Cards.Any(card => card.Kind == QslContact.Ship && card.Call == call)) return;
        RadioQsl.Earn(new QslCard
        {
            Faction = ship.Faction,
            Place = ship.name ?? "?",
            Operator = pawn.LabelShort,
            OperatorId = Persons.Of(pawn),
            Tick = Find.TickManager.TicksAbs,
            Report = report,
            Kind = QslContact.Ship,
            Band = link.Band,
            Mode = link.Mode,
            Call = call,
            OurCall = QslCalls.Home(station.Map.Tile),
        }, pawn);
        if (Seen.Wants("radio.ship-card", pawn)) Seen.Note("radio.ship-card", pawn, call + ", " + ship.name);
    }

    /// <summary>The station's line on the ships it hears overhead, for its inspect text, or null.</summary>
    public static string? InspectLine(Thing station)
    {
        if (station.Map is not { IsPlayerHome: true } map || Over(map).Count == 0 || LinkFrom(station) is not { } link || !Hears(link)) return null;
        NamedArgument ships = string.Join(", ", Over(map).Select(ship => "PhobosRadioShips_InspectShip".Translate(ship.GetCallLabel().Named("SHIP"),
            Math.Max(0, ship.ticksUntilDeparture).ToStringTicksToPeriod().Named("TIME")).Resolve())).Named("SHIPS");
        return (link.InTouch ? "PhobosRadioShips_InspectHail".Translate(ships) : "PhobosRadioShips_InspectHeard".Translate(ships)).Resolve();
    }
}

/// <summary>
/// A ship leaving is told of by the radio where no comms console tells of it (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14): the game's own message needs a
/// console. A prefix, which never skips the original, since the ship no longer knows its map afterwards.
/// </summary>
[HarmonyPatch(typeof(PassingShip), nameof(PassingShip.Depart))]
internal static class Patch_PassingShip_Depart
{
    static void Prefix(PassingShip __instance) => OrbitShips.Leaving(__instance);
}

[DefOf]
public static class OrbitShipDefOf
{
    public static JobDef PhobosRadio_HailShip = null!;
    public static JobDef PhobosRadio_AskShip = null!;
    public static ThoughtDef PhobosRadio_TalkedToShip = null!;
    public static RulePackDef PhobosRadio_ShipTalk = null!;

    static OrbitShipDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(OrbitShipDefOf));
}

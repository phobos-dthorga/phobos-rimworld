using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One exchange between two who are at war: what was sent, what got through, and what is still to be said of it. Saved.</summary>
public sealed class SkyExchange : IExposable
{
    public int id;
    public Faction attacker = null!, defender = null!;
    public Settlement? from, target;
    public string fromName = "", targetName = "", craft = "";
    public int sent, left, hits;
    /// <summary>When the last of it was over; -1 while something is in the air.</summary>
    public int over = -1;
    /// <summary>How many the colony's radars followed, and how many of those they saw stopped.</summary>
    public int followed, stopped;
    /// <summary>When each thing is said, or -1: never, or said already.</summary>
    public int boastAt = -1, denialAt = -1, pleaAt = -1, roadAt = -1;
    /// <summary>Until when medicine is wanted there, and how much has come.</summary>
    public int pleaUntil = -1, medicine;
    public bool helped;
    /// <summary>Whether the colony knows that the town was hit, so that its strip of years shows it (Radio 0.214.0).</summary>
    public bool told;

    /// <summary>The colony has seen or heard that something came down there.</summary>
    internal void Told()
    {
        if (told || hits == 0 || target is not { Destroyed: false } town) return;
        told = true;
        TownYears.Note(TownRadios.Held(town), TownDid.Struck, attacker.Name, day: over / GenDate.TicksPerDay);
    }

    internal static bool Comes(SkyFlight flight) => flight.def.reason is SkyReason.Missile or SkyReason.Strike;

    internal void Plotted(SkyFlight flight)
    {
        if (!Comes(flight)) return;
        if (followed++ == 0) SkyCrossfire.NotHere(this);
    }

    internal void Over(SkyFlight flight)
    {
        if (!Comes(flight)) return;
        if (flight.lostShare >= 1f)
        {
            hits++;
            // Radio 0.367.0 (EC1): a hit is damage to the town's economy.
            LivingEconomy.Hit(target);
        }
        else if (flight.plotted) stopped++;
        if (--left <= 0 && over < 0) SkyCrossfire.IsOver(this);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_References.Look(ref attacker, "attacker");
        Scribe_References.Look(ref defender, "defender");
        Scribe_References.Look(ref from, "from");
        Scribe_References.Look(ref target, "target");
        Scribe_Values.Look(ref fromName!, "fromName", "");
        Scribe_Values.Look(ref targetName!, "targetName", "");
        Scribe_Values.Look(ref craft!, "craft", "");
        Scribe_Values.Look(ref sent, "sent");
        Scribe_Values.Look(ref left, "left");
        Scribe_Values.Look(ref hits, "hits");
        Scribe_Values.Look(ref over, "over", -1);
        Scribe_Values.Look(ref followed, "followed");
        Scribe_Values.Look(ref stopped, "stopped");
        Scribe_Values.Look(ref boastAt, "boastAt", -1);
        Scribe_Values.Look(ref denialAt, "denialAt", -1);
        Scribe_Values.Look(ref pleaAt, "pleaAt", -1);
        Scribe_Values.Look(ref roadAt, "roadAt", -1);
        Scribe_Values.Look(ref pleaUntil, "pleaUntil", -1);
        Scribe_Values.Look(ref medicine, "medicine");
        Scribe_Values.Look(ref helped, "helped");
        Scribe_Values.Look(ref told, "told");
    }
}

/// <summary>
/// Small exchanges between two who are at war (Radio 0.213.0; docs/development/living-region.md, LR11 to LR13; the owner's answer of 4 Dec 2026, "both"): a few missiles or an aircraft, some met on the way,
/// and afterwards what each side says of it, which do not agree. The colony's own radar is the third witness.
/// <para><b>No second war.</b> It changes who holds what nowhere, it never wipes a town out, and it never comes at the colony. A town that is hit has a radio down for a while, as after a storm, and only
/// where the player lets towns change by themselves. Where RimPacts is, only its real wars count (<see cref="FactionWars"/>).</para>
/// <para>Cost: one chance an hour; and a few looks as each is reported.</para>
/// </summary>
public static class SkyCrossfire
{
    // All authored [A]: docs/development/living-region.md says what each is for.
    const float MeanDays = 8f, NearTiles = 20f, LeastTiles = 4f;
    const int Tries = 24, InterceptTicks = 360, StruckDays = 3, PleaDays = 10, PleaMedicine = 5, PleaGoodwill = 8, TownsAsked = 6;
    const float RoadChance = 0.6f;

    internal static void Hourly(GameComponent_PhobosSky sky, int now)
    {
        sky.Exchanges.RemoveAll(each => each.over >= 0 && now - each.over > GameComponent_PhobosSky.KeepTicks);
        // One at a time, so that each can be followed.
        if (RadioMod.Settings.skyCrossfire && !sky.Exchanges.Exists(static each => each.over < 0) && Rand.MTBEventOccurs(MeanDays, GenDate.TicksPerDay, GenDate.TicksPerHour)) Begin(sky, now);
    }

    /// <summary>Whether something came down on a town within the last days.</summary>
    internal static bool StruckLately(Settlement town, int now) =>
        GameComponent_PhobosSky.Current?.Exchanges.Exists(each => each.target == town && each.hits > 0 && each.over >= 0 && now - each.over < StruckDays * GenDate.TicksPerDay) == true;

    // ---- It happens ----

    /// <summary>Two at war in the region exchange something now. Null when there are none whose way passes near a home.</summary>
    internal static SkyExchange? Begin(GameComponent_PhobosSky sky, int now)
    {
        List<PlanetTile> homes = SkyPlans.Homes();
        List<Settlement> towns = SkyPlans.Towns(homes);
        List<PhobosSkyTrafficDef> sorts = DefDatabase<PhobosSkyTrafficDef>.AllDefsListForReading.Where(static def => def.reason is SkyReason.Missile or SkyReason.Strike).ToList();
        List<Settlement> able = towns.Where(town => sorts.Exists(def => def.Fits(SkyPlans.Side(town)!))).ToList();
        for (int i = 0; i < Tries && able.Count > 0; i++)
        {
            Settlement from = able.RandomElement();
            if (!towns.Where(town => FactionWars.AtWar(SkyPlans.Side(from)!, SkyPlans.Side(town)!) && WorldPlaces.TilesApart(from.Tile, town.Tile) >= LeastTiles && !StruckLately(town, now)).TryRandomElement(out Settlement target)) continue;
            float apart = WorldPlaces.TilesApart(from.Tile, target.Tile);
            if (!sorts.Where(def => def.Fits(SkyPlans.Side(from)!) && def.longestTiles >= apart).TryRandomElement(out PhobosSkyTrafficDef sort)) continue;
            SkyCraft craft = SkyCrafts.Pick(sort, SkyPlans.Side(from)!);
            var way = new SkyWay(new SkyTraveller(SkyPlans.Side(from)!, craft.Metres, craft.SquareMetres), from.Tile, target.Tile);
            if (way.Known && SkyPlans.Nearest(way, homes) <= NearTiles) return Send(sky, now, sort, craft, from, target, way);
        }
        return null;
    }

    static SkyExchange Send(GameComponent_PhobosSky sky, int now, PhobosSkyTrafficDef sort, SkyCraft craft, Settlement from, Settlement target, SkyWay way)
    {
        var made = new SkyExchange
        {
            id = sky.NextId(), attacker = SkyPlans.Side(from)!, defender = SkyPlans.Side(target)!, from = from, target = target, fromName = from.Label, targetName = target.Label, craft = craft.Label,
            sent = sort.reason == SkyReason.Strike ? Rand.RangeInclusive(1, 2) : Rand.RangeInclusive(1, SkyPlans.Side(from)!.def.techLevel >= TechLevel.Spacer ? 4 : 3),
        };
        made.left = made.sent;
        sky.Exchanges.Add(made);
        double stop = SkyExchangeRule.StopChance((int)SkyPlans.Side(target)!.def.techLevel, (int)SkyPlans.Side(from)!.def.techLevel);
        PhobosSkyTrafficDef? up = DefDatabase<PhobosSkyTrafficDef>.AllDefsListForReading.Where(def => def.reason == SkyReason.Interceptor && def.Fits(SkyPlans.Side(target)!)).RandomElementWithFallback();
        int start = now;
        for (int i = 0; i < made.sent; i++)
        {
            start += Rand.Range(120, 300);
            var flight = new SkyFlight(sky.NextId(), sort, SkyPlans.Side(from)!, craft, way, from.Label, target.Label, start) { exchange = made.id };
            bool met = up != null && Rand.Chance((float)stop);
            float share = Rand.Range((float)SkyExchangeRule.MetLeast, (float)SkyExchangeRule.MetMost);
            if (met) flight.lostShare = share;
            sky.Add(flight);
            // Something goes up at about half of those it will not stop, too.
            if (up != null && (met || Rand.Bool)) Meet(sky, up, flight, share, target);
        }
        if (Seen.Wants("radio.sky-exchange", null, sort.reason.ToString()))
            Seen.Note("radio.sky-exchange", null, from.Label + " to " + target.Label, sort.reason.ToString(), new[] { new KeyValuePair<string, double>("sent", made.sent) });
        return made;
    }

    static void Meet(GameComponent_PhobosSky sky, PhobosSkyTrafficDef def, SkyFlight comes, float share, Settlement target)
    {
        int at = comes.start + (int)((comes.end - comes.start) * share);
        var craft = new SkyCraft(def.craft.RandomElement(), (float)comes.MetresAt(at), def.squareMetres);
        var way = new SkyWay(new SkyTraveller(SkyPlans.Side(target)!, craft.Metres, craft.SquareMetres), target.Tile, comes.Way.TileAt(share));
        sky.Add(new SkyFlight(sky.NextId(), def, SkyPlans.Side(target)!, craft, way, target.Label, "", at - InterceptTicks) { end = at, exchange = comes.exchange });
    }

    // ---- What it did ----

    /// <summary>The first of them on a radar of the colony's: at once, what it is not.</summary>
    internal static void NotHere(SkyExchange exchange)
    {
        string text = "PhobosSkyWar_NotHere".Translate(exchange.fromName.Named("FROM"), exchange.targetName.Named("TARGET")).Resolve();
        Messages.Message(text, exchange.target is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid, MessageTypeDefOf.SilentInput, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
    }

    internal static void IsOver(SkyExchange exchange)
    {
        int now = exchange.over = Find.TickManager.TicksGame;
        if (exchange.hits > 0 && exchange.target is { Destroyed: false } town && RadioMod.Settings.townChanges != TownChanging.Never && TownRadios.MayChange(town)
            && TownHappenings.Happen(town, SkyTrafficDefOf.PhobosRadio_PastPlayStruck) == null) TownHappenings.Happen(town, SkyTrafficDefOf.PhobosRadio_PastPlayStruckNear);
        // One that the radars followed and did not see stopped came down.
        if (exchange.followed > exchange.stopped) exchange.Told();
        if (exchange.followed > 0)
            RadioLog.Add(RadioLogKind.World, "PhobosSkyWar_RadarCount".Translate(exchange.followed.Named("SEEN"), exchange.targetName.Named("TARGET"), exchange.stopped.Named("STOPPED")).Resolve());
        exchange.boastAt = now + Rand.RangeInclusive(1, 4) * GenDate.TicksPerHour;
        exchange.denialAt = now + Rand.RangeInclusive(4, 9) * GenDate.TicksPerHour;
        if (exchange.hits == 0 || exchange.defender.HostileTo(Faction.OfPlayer)) return;
        exchange.pleaAt = now + Rand.RangeInclusive(9, 16) * GenDate.TicksPerHour;
        if (Rand.Chance(RoadChance)) exchange.roadAt = now + Rand.RangeInclusive(24, 48) * GenDate.TicksPerHour;
    }

    // ---- What it meant, by radio (LR13) ----

    internal static void Step(GameComponent_PhobosSky sky, int now)
    {
        foreach (SkyExchange exchange in sky.Exchanges)
        {
            if (Due(ref exchange.boastAt, now))
                Says(exchange, exchange.attacker, exchange.from, SkyExchangeRule.AttackerSays(exchange.sent, exchange.hits), "boast");
            if (Due(ref exchange.denialAt, now))
                Says(exchange, exchange.defender, exchange.target, SkyExchangeRule.DefenderSays(exchange.hits), "denial");
            if (Due(ref exchange.pleaAt, now)) Plea(exchange, now);
            if (Due(ref exchange.roadAt, now)) OnTheRoad(exchange);
        }
    }

    static bool Due(ref int at, int now)
    {
        if (at < 0 || now < at) return false;
        at = -1;
        return true;
    }

    /// <summary>The first of a faction's towns that somebody at home hears now, beginning with the one it is about.</summary>
    static (Settlement Town, Pawn Listener)? Heard(Faction faction, Settlement? first)
    {
        List<PlanetTile> homes = SkyPlans.Homes();
        if (homes.Count == 0) return null;
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => town.Faction == faction).OrderBy(town => town == first ? -1f : homes.Min(home => WorldPlaces.TilesApart(home, town.Tile))).Take(TownsAsked))
            if (SettlementRadios.EndOf(town) is { } end && TownOwners.HomeHearing(end) is { } listener) return (town, listener);
        return null;
    }

    static void Says(SkyExchange exchange, Faction faction, Settlement? first, int count, string how)
    {
        if (Heard(faction, first) is not { } heard) return;
        if (count > 0) exchange.Told();
        NamedArgument who = heard.Listener.LabelShort.Named("LISTENER"), where = heard.Town.Label.Named("TOWN"), whose = faction.Name.Named("FACTION"), target = exchange.targetName.Named("TARGET");
        TownRadios.Say((count == 0 ? "PhobosSkyWar_SaysNone".Translate(who, where, whose, target, exchange.sent.Named("SENT"))
            : "PhobosSkyWar_Says".Translate(who, where, whose, target, count.Named("COUNT"), exchange.sent.Named("SENT"))).Resolve(), heard.Town);
        if (Seen.Wants("radio.sky-war-news", heard.Listener, how))
            Seen.Note("radio.sky-war-news", heard.Listener, heard.Town.Label, how, new[] { new KeyValuePair<string, double>("says", count), new KeyValuePair<string, double>("hits", exchange.hits) });
    }

    static void Plea(SkyExchange exchange, int now)
    {
        // Radio 0.411.0 (CS11): a client of the colony's calls the colony itself, by radio or rider, in place of this plea.
        if (exchange.target is { Destroyed: false } struck && SkyPlans.Side(struck) == exchange.defender && ClientStates.Of(exchange.defender) != null)
        {
            ClientCalls.Struck(struck);
            return;
        }
        if (exchange.target is not { Destroyed: false } town || SkyPlans.Side(town) != exchange.defender || exchange.defender.HostileTo(Faction.OfPlayer) || Heard(exchange.defender, town) is not { } heard) return;
        exchange.Told();
        exchange.pleaUntil = now + PleaDays * GenDate.TicksPerDay;
        string text = "PhobosSkyWar_Plea".Translate(heard.Listener.LabelShort.Named("LISTENER"), town.Label.Named("TOWN"), heard.Town.Label.Named("FROM"), PleaMedicine.Named("COUNT"), PleaDays.Named("DAYS"),
            PleaGoodwill.Named("GOODWILL"), exchange.defender.Name.Named("FACTION")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Find.LetterStack.ReceiveLetter("PhobosSkyWar_PleaLabel".Translate(town.Label.Named("TOWN")), text, LetterDefOf.NeutralEvent, new LookTargets(town), exchange.defender);
        if (Seen.Wants("radio.sky-war-news", heard.Listener, "plea")) Seen.Note("radio.sky-war-news", heard.Listener, town.Label, "plea");
    }

    /// <summary>Things were brought or sent to a town: medicine among them, where it was asked for, is thanked for beside what any gift earns.</summary>
    internal static void Came(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> things)
    {
        int now = Find.TickManager.TicksGame;
        if (GameComponent_PhobosSky.Current?.Exchanges.Find(each => each.target == town && !each.helped && each.pleaUntil > now) is not { } exchange) return;
        exchange.medicine += things.Where(static each => each.Thing.IsMedicine).Sum(static each => each.Count);
        if (exchange.medicine < PleaMedicine) return;
        exchange.helped = true;
        TownRadios.Say("PhobosSkyWar_MedicineCame".Translate(town.Label.Named("TOWN")).Resolve(), town, MessageTypeDefOf.PositiveEvent);
        RadioFavours.Thank(exchange.defender, PleaGoodwill, SkyTrafficDefOf.PhobosRadio_SentMedicine);
        if (Seen.Wants("radio.sky-war-news", null, "medicine")) Seen.Note("radio.sky-war-news", null, town.Label, "medicine");
    }

    /// <summary>Some of them walk away from it, past the nearest home: the game's own passing travellers.</summary>
    static void OnTheRoad(SkyExchange exchange)
    {
        if (exchange.target is not { } town || exchange.defender is not { defeated: false } faction || faction.HostileTo(Faction.OfPlayer)) return;
        Map? home = Find.Maps.Where(map => map.IsPlayerHome && WorldPlaces.TilesApart(map.Tile, town.Tile) <= SkyPlans.RegionTiles).OrderBy(map => WorldPlaces.TilesApart(map.Tile, town.Tile)).FirstOrDefault();
        if (home == null || !IncidentDefOf.TravelerGroup.Worker.TryExecute(new IncidentParms { target = home, faction = faction })) return;
        string text = "PhobosSkyWar_OnTheRoad".Translate(exchange.targetName.Named("TOWN"), home.Parent.LabelCap.Named("COLONY")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, home.Parent, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.sky-war-news", null, "road")) Seen.Note("radio.sky-war-news", null, exchange.targetName, "road");
    }

    /// <summary>For a test: whatever is still to be said of the last exchange is said now.</summary>
    internal static void SayAllNow(GameComponent_PhobosSky sky, int now)
    {
        foreach (SkyExchange exchange in sky.Exchanges)
        {
            if (exchange.over < 0) continue;
            (exchange.boastAt, exchange.denialAt, exchange.pleaAt, exchange.roadAt) =
                (Mathf.Min(exchange.boastAt, now), Mathf.Min(exchange.denialAt, now), Mathf.Min(exchange.pleaAt, now), Mathf.Min(exchange.roadAt, now));
        }
        Step(sky, now);
    }
}

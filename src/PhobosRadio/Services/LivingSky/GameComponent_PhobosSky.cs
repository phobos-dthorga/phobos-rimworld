using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The sky over the colony's part of the world (Radio 0.213.0; docs/development/living-region.md, slice 4; the owner, 5 Dec 2026: "Go for the sky"): flights of other factions that have a reason, some of them
/// by timetable, and small exchanges between two who are at war (<see cref="SkyCrossfire"/>). Saved.
/// <para><b>Background life threatens nobody</b> (LR16): nothing here attacks the colony, lands, or takes a town away.</para>
/// <para>Cost: a glance at a dozen records at most every 60 ticks, and once an hour a draw. Nothing is drawn while no home has a radar that works or a station to listen with. Where a flight is gets
/// worked out only for whoever looks.</para>
/// </summary>
public sealed class GameComponent_PhobosSky : GameComponent
{
    const int StepTicks = 60;

    /// <summary>How long what has ended is kept: as long as the radars' strip goes back.</summary>
    internal const int KeepTicks = RadarTracks.StripDays * GenDate.TicksPerDay;

    List<SkyFlight> flights = new();
    List<SkyRoute> routes = new();
    List<SkyExchange> exchanges = new();
    int nextId = 1;

    public GameComponent_PhobosSky(Game game) { }

    public static GameComponent_PhobosSky? Current => RememberedPart.Of<GameComponent_PhobosSky>(Verse.Current.Game);

    public IReadOnlyList<SkyFlight> Flights => flights;
    public IReadOnlyList<SkyRoute> Routes => routes;
    internal List<SkyExchange> Exchanges => exchanges;

    internal int NextId() => nextId++;

    public SkyRoute? RouteOf(int id) => id == 0 ? null : routes.Find(route => route.id == id);

    /// <summary>Whether anybody of the colony's could notice anything up there.</summary>
    public static bool AnybodyLooks => Find.Maps.Any(static map => map.IsPlayerHome && (RadioNet.For(map).Stations.Count > 0 || MapComponent_PhobosRadar.For(map).AnyEyes));

    static bool AnyRadar => Find.Maps.Any(static map => map.IsPlayerHome && MapComponent_PhobosRadar.For(map).AnyEyes);

    /// <summary>Whether something fast is up, so that the radars look more often.</summary>
    public bool AnythingFast
    {
        get
        {
            foreach (SkyFlight flight in flights)
                if (!flight.def.Flown && flight.Aloft) return true;
            return false;
        }
    }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % StepTicks != 0) return;
        for (int i = flights.Count - 1; i >= 0; i--)
        {
            SkyFlight flight = flights[i];
            if (flight.hearAt >= 0 && now >= flight.hearAt)
            {
                flight.hearAt = -1;
                SkyHearing.Listen(flight);
            }
            if (flight.lookAt >= 0 && now >= flight.lookAt && now < flight.Ends)
            {
                flight.lookAt = -1;
                SkySorties.Over(flight);
            }
            if (now < flight.Ends) continue;
            flights.RemoveAt(i);
            Traffic.TrafficLedger.Down(flight);
            if (flight.lostShare < 1f) RadarTracks.Burst(flight);
            exchanges.Find(each => each.id == flight.exchange)?.Over(flight);
        }
        if (exchanges.Count > 0) SkyCrossfire.Step(this, now);
        if (now % GenDate.TicksPerHour == 0) Hourly(now);
    }

    // ---- What sets out ----

    void Hourly(int now)
    {
        routes.RemoveAll(route => route.ended >= 0 && now - route.ended > KeepTicks);
        SkyTraffic traffic = RadioMod.Settings.skyTraffic;
        bool looks = AnybodyLooks;
        foreach (SkyRoute route in routes)
        {
            if (route.ended >= 0 || now < route.due) continue;
            int due = route.due;
            route.due = SkyTrafficRule.Next(due, route.everyDays, Rand.Value, GenDate.TicksPerDay, GenDate.TicksPerHour);
            // After a time with nobody to look, it goes on from today as if nothing had been missed.
            if (route.due <= now) route.due = SkyTrafficRule.Next(now, route.everyDays, Rand.Value, GenDate.TicksPerDay, GenDate.TicksPerHour);
            if (looks && traffic != SkyTraffic.None && now - due < GenDate.TicksPerDay) Due(route, now);
        }
        if (!looks) return;
        if (traffic != SkyTraffic.None)
        {
            // One new one an hour at most, so the first day fills by itself.
            if (routes.Count(static route => route.ended < 0) < SkyTrafficRule.Regulars(traffic)) NewRoute(now);
            if (Rand.Chance((float)(SkyTrafficRule.SinglesADay(traffic) / GenDate.HoursPerDay))) Single(now);
        }
        SkyCrossfire.Hourly(this, now);
    }

    /// <summary>A new regular flight, or null when the region has none to offer.</summary>
    internal SkyRoute? NewRoute(int now)
    {
        if (!DefDatabase<PhobosSkyTrafficDef>.AllDefsListForReading.Where(static def => def.regular && def.commonality > 0f).TryRandomElementByWeight(static def => def.commonality, out PhobosSkyTrafficDef def)
            || SkyPlans.Make(def) is not { } plan) return null;
        // No two between the same towns: it would be the same line on the radar's picture.
        if (routes.Any(route => route.ended < 0 && route.fromTown == plan.From && route.toTown == plan.To)) return null;
        var made = new SkyRoute(NextId(), def, plan, now + Rand.RangeInclusive(1, GenDate.HoursPerDay) * GenDate.TicksPerHour, now + Rand.RangeInclusive(20, 45) * GenDate.TicksPerDay);
        routes.Add(made);
        return made;
    }

    /// <summary>A flight by itself. Null when nobody has anywhere to go that passes near the colony.</summary>
    internal SkyFlight? Single(int now, PhobosSkyTrafficDef? only = null)
    {
        PhobosSkyTrafficDef def;
        if (only != null) def = only;
        else if (!DefDatabase<PhobosSkyTrafficDef>.AllDefsListForReading.TryRandomElementByWeight(static each => each.commonality, out def)) return null;
        return SkyPlans.Make(def) is not { } plan ? null
            : Add(new SkyFlight(NextId(), def, plan.Faction, plan.Craft, plan.Way, plan.From.Label, plan.To.Label, now + Rand.Range(0, GenDate.TicksPerHour / 2)));
    }

    /// <summary>Puts a flight in the air, unless there are as many as there may be. One of an exchange always flies.</summary>
    internal SkyFlight? Add(SkyFlight flight)
    {
        // Radio 0.259.0: one sent to look always flies, as one of an exchange does.
        if (flight.exchange == 0 && flight.lookAt < 0 && flights.Count >= SkyTrafficRule.MostAloft || !flight.Way.Known) return null;
        if (flight.def.radio != null) flight.hearAt = SkyHearing.When(flight);
        flights.Add(flight);
        Traffic.TrafficLedger.Up(flight);
        if (Seen.Wants("radio.sky-flight", null, flight.def.reason.ToString())) Seen.Note("radio.sky-flight", null, flight.Label(places: true), flight.def.reason.ToString());
        if (Seen.On) NoteCraft(flight);
        return flight;
    }

    /// <summary>Test rows 1807 and 2972: the aircraft in the game a flight in the air is named after, with its mod, and its level beside the faction's. One with a plain name
    /// of the flight's own says nothing; one with a name that is neither is an aircraft of a mod that is not on.</summary>
    static void NoteCraft(SkyFlight flight)
    {
        if (flight.def.craft.Contains(flight.craft)) return;
        List<ThingDef> named = flight.def.vehicles.Select(static name => DefDatabase<ThingDef>.GetNamedSilentFail(name)).Where(def => def != null && def.label == flight.craft).ToList();
        bool here = named.Count > 0;
        string which = here ? named[0].defName : flight.craft;
        if (Seen.WantsResult("radio.sky-craft-mod", here, null, which))
            Seen.Result("radio.sky-craft-mod", here, null, flight.craft + ", " + (here ? named[0].modContentPack?.Name ?? "?" : "in no mod that is on"), which);
        // Of two with one name nobody can say which it is.
        if (named.Count != 1) return;
        int craft = (int)named[0].techLevel, faction = (int)flight.faction.def.techLevel;
        if (Seen.WantsResult("radio.sky-craft-level", craft <= faction, null, which))
            Seen.Result("radio.sky-craft-level", craft <= faction, null, flight.Label(places: false), which, new[]
            {
                new KeyValuePair<string, double>("aircraftLevel", craft), new KeyValuePair<string, double>("factionLevel", faction),
            });
    }

    // ---- What comes by timetable ----

    void Due(SkyRoute route, int now)
    {
        if (!route.Stands || route.fromTown != route.toTown && route.faction.HostileTo(route.toTown!.Faction))
        {
            End(route, now, (route.Stands ? "PhobosSkyTraffic_EndedFellOut" : "PhobosSkyTraffic_EndedGone").Translate().Resolve());
            return;
        }
        if (now >= route.until)
        {
            End(route, now, "PhobosSkyTraffic_EndedDone".Translate().Resolve());
            return;
        }
        Due(route, now, WhyNot(route, now));
    }

    /// <summary>For a test: it comes, or fails to.</summary>
    internal void Due(SkyRoute route, int now, bool comes) => Due(route, now, comes ? null : "PhobosSkyTraffic_WhyWeather".Translate().Resolve());

    void Due(SkyRoute route, int now, string? whyNot)
    {
        if (whyNot != null) Missed(route, now, whyNot);
        else if (Fly(route, now + Rand.Range(0, GenDate.TicksPerHour / 4)) != null && route.absent)
        {
            route.absent = false;
            if (route.Known) Say("PhobosSkyTraffic_Back".Translate(route.craft.Named("CRAFT"), route.Label.Named("ROUTE")).Resolve(), route, "back");
        }
    }

    internal SkyFlight? Fly(SkyRoute route, int start) => route.Way() is not { } way ? null
        : Add(new SkyFlight(NextId(), route.def, route.faction, new SkyCraft(route.craft, route.metres, route.squareMetres), way, route.fromName, route.toName, start) { route = route.id });

    /// <summary>Why it does not come this time, in the player's words; null when it does.</summary>
    static string? WhyNot(SkyRoute route, int now)
    {
        foreach (Settlement town in new[] { route.fromTown!, route.toTown! })
        {
            if (SkyCrossfire.StruckLately(town, now)) return "PhobosSkyTraffic_WhyStruck".Translate(town.Label.Named("TOWN")).Resolve();
            if (TownRadios.HeldOf(town) is { down.Count: > 0 } && !SettlementRadios.Talks(town)) return "PhobosSkyTraffic_WhySilent".Translate(town.Label.Named("TOWN")).Resolve();
        }
        return Rand.Chance((float)SkyTrafficRule.MissChance) ? "PhobosSkyTraffic_WhyWeather".Translate().Resolve() : null;
    }

    /// <summary>It should have come, and did not (LR9: an absence is news), to whoever knows it and can see that it is not there.</summary>
    internal void Missed(SkyRoute route, int now, string why)
    {
        route.missed.Add(now);
        route.missed.RemoveAll(tick => now - tick > KeepTicks);
        bool first = !route.absent;
        route.absent = true;
        if (first && route.Known && AnyRadar) Say("PhobosSkyTraffic_Missed".Translate(route.craft.Named("CRAFT"), route.Label.Named("ROUTE"), why.Named("WHY")).Resolve(), route, "missed");
    }

    void End(SkyRoute route, int now, string why)
    {
        route.ended = now;
        if (route.Known) Say("PhobosSkyTraffic_Ended".Translate(route.craft.Named("CRAFT"), route.Label.Named("ROUTE"), why.Named("WHY")).Resolve(), route, "ended");
    }

    static void Say(string text, SkyRoute route, string how)
    {
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, route.fromTown is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.sky-route", null, how)) Seen.Note("radio.sky-route", null, text, how);
    }

    /// <summary>A radar of the colony's has it on its picture for the first time.</summary>
    internal void Plotted(SkyFlight flight)
    {
        if (flight.plotted) return;
        flight.plotted = true;
        if (RouteOf(flight.route) is { } route) route.seen++;
        exchanges.Find(each => each.id == flight.exchange)?.Plotted(flight);
    }

    /// <summary>For a test: an empty sky, as on the first day.</summary>
    internal void Empty()
    {
        flights.Clear();
        routes.Clear();
        exchanges.Clear();
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref flights!, "PhobosSky_Flights", LookMode.Deep);
        Scribe_Collections.Look(ref routes!, "PhobosSky_Routes", LookMode.Deep);
        Scribe_Collections.Look(ref exchanges!, "PhobosSky_Exchanges", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosSky_NextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        flights ??= new List<SkyFlight>();
        routes ??= new List<SkyRoute>();
        exchanges ??= new List<SkyExchange>();
        // Of a mod, or a faction, that is gone.
        flights.RemoveAll(static each => each?.def == null || each.faction == null || !each.Way.Known);
        routes.RemoveAll(static each => each?.def == null || each.faction == null);
        exchanges.RemoveAll(static each => each?.attacker == null || each.defender == null);
    }
}

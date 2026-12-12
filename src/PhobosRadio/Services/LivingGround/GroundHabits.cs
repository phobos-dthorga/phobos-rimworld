using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A town's weekly run to another (Radio 0.351.0; docs/development/living-region.md, LR36, "habits and absences", as LR9 does in the air): it
/// sets out on its day, and once the colony has found it out <see cref="RadioRulesDef.groundTrafficRouteKnownAfter"/> times it is known, so the
/// week it does not come is news. A town hurt (struck from the air lately, its radio silent, or still feeling a raid the colony beat) sends none.
/// </summary>
public sealed class GroundRoute : IExposable
{
    public Faction faction = null!;
    public Settlement? fromTown, toTown;
    public string fromName = "", toName = "";
    public int everyDays = 7, due, until, ended = -1;
    /// <summary>How often the colony has found one of its parties.</summary>
    public int seen;
    /// <summary>Whether it failed to come the last time.</summary>
    public bool absent;

    public bool Known => seen >= RadioRulesDef.Current.groundTrafficRouteKnownAfter;

    public bool Stands => fromTown is { Destroyed: false } from && toTown is { Destroyed: false } to && from.Faction == faction
        && to.Faction is { defeated: false } && !faction.HostileTo(to.Faction);

    public bool Is(WorldObject_PhobosRoadTraveller party) => party.from == fromTown && party.to == toTown;

    public GroundRoute() { }

    public GroundRoute(Settlement from, Settlement to, int everyDays, int due, int until)
    {
        (faction, fromTown, toTown, fromName, toName) = (from.Faction, from, to, from.LabelCap, to.LabelCap);
        (this.everyDays, this.due, this.until) = (everyDays, due, until);
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref fromTown, "fromTown");
        Scribe_References.Look(ref toTown, "toTown");
        Scribe_Values.Look(ref fromName!, "fromName", "");
        Scribe_Values.Look(ref toName!, "toName", "");
        Scribe_Values.Look(ref everyDays, "everyDays", 7);
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref until, "until");
        Scribe_Values.Look(ref ended, "ended", -1);
        Scribe_Values.Look(ref seen, "seen");
        Scribe_Values.Look(ref absent, "absent");
    }
}

/// <summary>
/// The weekly runs (LR36). Cost: once a game hour, a pass over a handful of routes; one route search the first time a pair is asked (kept for
/// the session, as every trip's). Saved: the routes, a few numbers and two town references each.
/// </summary>
public static class GroundHabits
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>Runs at once: half the setting's parties, rounded up, so random trips still have room [A].</summary>
    public static int MostRoutes => (GroundTraffic.Most + 1) / 2;

    static int KeepTicks => Rules.groundTrafficRouteKeepDays * GenDate.TicksPerDay;

    /// <summary>Whether a town is too hurt to send anyone, and why, in the player's words; null when it is not (LR14's state, never a flag of its own).
    /// Since Radio 0.434.0 a town held against its owner (a World War's, <see cref="TownHolders"/>) sends nobody either: its owner's traders cannot
    /// leave it, and its holder's do not trade from it [A].</summary>
    internal static string? Hurt(Settlement town, int now)
    {
        if (TownHolders.OccupierOf(town) is { } holder)
        {
            if (Seen.Wants("radio.traffic-held", null)) Seen.Note("radio.traffic-held", null, town.Label + ", held by " + holder.Name);
            return "PhobosRadioGround_WhyHeld".Translate(town.Label.Named("TOWN"), holder.Name.Named("HOLDER")).Resolve();
        }
        if (SkyCrossfire.StruckLately(town, now)) return "PhobosSkyTraffic_WhyStruck".Translate(town.Label.Named("TOWN")).Resolve();
        if (TownRadios.HeldOf(town) is { down.Count: > 0 } && !SettlementRadios.Talks(town)) return "PhobosSkyTraffic_WhySilent".Translate(town.Label.Named("TOWN")).Resolve();
        if (TownLosses.Felt(town) >= Rules.groundTrafficHurtFelt) return "PhobosRadioGround_WhyLosses".Translate(town.Label.Named("TOWN")).Resolve();
        return null;
    }

    /// <summary>The hour's work: runs that are due set out or are missed, ended ones are forgotten, and at most one new run starts.</summary>
    internal static void Hourly(GameComponent_PhobosGroundTraffic traffic, List<GroundRoute> routes, int now)
    {
        routes.RemoveAll(route => route.ended >= 0 && now - route.ended > KeepTicks);
        foreach (GroundRoute route in routes)
        {
            if (route.ended >= 0 || now < route.due) continue;
            int due = route.due;
            route.due = SkyTrafficRule.Next(due, route.everyDays, Rand.Value, GenDate.TicksPerDay, GenDate.TicksPerHour);
            // After a time with no traffic at all (the setting at None), it goes on from today as if nothing had been missed.
            if (route.due <= now) route.due = SkyTrafficRule.Next(now, route.everyDays, Rand.Value, GenDate.TicksPerDay, GenDate.TicksPerHour);
            if (GroundTraffic.Most > 0 && now - due < GenDate.TicksPerDay) Due(traffic, route, now);
        }
        if (routes.Count(static route => route.ended < 0) < MostRoutes) NewRoute(routes, now);
    }

    static void NewRoute(List<GroundRoute> routes, int now)
    {
        if (GroundTraffic.Pick() is not var (from, to, _) || routes.Any(route => route.ended < 0 && route.fromTown == from && route.toTown == to)) return;
        int every = Rules.groundTrafficRouteEveryDays;
        routes.Add(new GroundRoute(from, to, every, now + Rand.RangeInclusive(1, every * GenDate.HoursPerDay) * GenDate.TicksPerHour,
            now + Rules.groundTrafficRouteDays.RandomInRange * GenDate.TicksPerDay));
    }

    static void Due(GameComponent_PhobosGroundTraffic traffic, GroundRoute route, int now)
    {
        if (!route.Stands)
        {
            End(route, now, (route.fromTown is { Destroyed: false } from && from.Faction == route.faction ? "PhobosSkyTraffic_EndedFellOut" : "PhobosSkyTraffic_EndedGone").Translate().Resolve());
            return;
        }
        if (now >= route.until)
        {
            End(route, now, "PhobosSkyTraffic_EndedDone".Translate().Resolve());
            return;
        }
        string? whyNot = Hurt(route.fromTown!, now) ?? Hurt(route.toTown!, now)
            ?? (Rand.Chance(Rules.groundTrafficRouteMissChance) ? "PhobosRadioGround_WhyUnknown".Translate().Resolve() : null);
        if (whyNot == null && traffic.SendRun(route) != null)
        {
            if (!route.absent) return;
            route.absent = false;
            if (route.Known) Say("PhobosRadioGround_RunBack".Translate(route.faction.Name.Named("FACTION"), route.fromName.Named("FROM"), route.toName.Named("TO")).Resolve(), route, "back");
            return;
        }
        // No way between them this week counts as a week missed, for no reason the colony could know.
        Missed(route, whyNot ?? "PhobosRadioGround_WhyUnknown".Translate().Resolve());
    }

    /// <summary>It should have set out and did not (LR36: an absence is news), told once, to a colony that knows the run.</summary>
    internal static void Missed(GroundRoute route, string why)
    {
        bool first = !route.absent;
        route.absent = true;
        if (first && route.Known)
            Say("PhobosRadioGround_RunMissed".Translate(route.faction.Name.Named("FACTION"), route.fromName.Named("FROM"), route.toName.Named("TO"), why.Named("WHY")).Resolve(), route, "missed");
    }

    static void End(GroundRoute route, int now, string why)
    {
        route.ended = now;
        if (route.Known) Say("PhobosRadioGround_RunEnded".Translate(route.faction.Name.Named("FACTION"), route.fromName.Named("FROM"), route.toName.Named("TO"), why.Named("WHY")).Resolve(), route, "ended");
    }

    /// <summary>One of its parties was found out: one more time the colony has seen the run, and the time it becomes known is told.</summary>
    internal static void Found(List<GroundRoute> routes, WorldObject_PhobosRoadTraveller party)
    {
        if (party.reason != GameComponent_PhobosGroundTraffic.ReasonWeekly || routes.Find(route => route.ended < 0 && route.Is(party)) is not { } route) return;
        bool was = route.Known;
        route.seen++;
        if (!was && route.Known)
            Say("PhobosRadioGround_RunKnown".Translate(route.faction.Name.Named("FACTION"), route.fromName.Named("FROM"), route.toName.Named("TO"), route.everyDays.Named("DAYS")).Resolve(), route, "known");
    }

    static void Say(string text, GroundRoute route, string how)
    {
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, route.fromTown is { Destroyed: false } town ? new LookTargets(town) : LookTargets.Invalid, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.ground-route", null, how)) Seen.Note("radio.ground-route", null, text, how);
    }
}

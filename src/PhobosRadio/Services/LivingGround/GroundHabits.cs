using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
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
/// <para>Since world industry's slice 2, piece 5 (the owner's card <c>wi2-route-dice</c>, "Honest: real causes and seeds"): a run started from a deal
/// (<see cref="deal"/>) lasts while the deal does and ends when it breaks, with the reason; its day comes from a seed of the run and the week, never the
/// dice; and a week is missed only for a real cause (a town hurt, no way open, nothing to spare).</para>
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
    /// <summary>The pair whose deals it carries (piece 5, <see cref="TripDemandRule.KeyOf"/>), or empty for a run with no deal behind it.</summary>
    public string deal = "";

    public bool Known => seen >= RadioRulesDef.Current.groundTrafficRouteKnownAfter;

    public bool Stands => fromTown is { Destroyed: false } from && toTown is { Destroyed: false } to && from.Faction == faction
        && to.Faction is { defeated: false } && !faction.HostileTo(to.Faction);

    public bool Is(WorldObject_PhobosRoadTraveller party) => party.from == fromTown && party.to == toTown;

    public GroundRoute() { }

    public GroundRoute(Settlement from, Settlement to, int everyDays, int due, int until, string deal = "")
    {
        (faction, fromTown, toTown, fromName, toName) = (from.Faction, from, to, from.LabelCap, to.LabelCap);
        (this.everyDays, this.due, this.until, this.deal) = (everyDays, due, until, deal);
    }

    /// <summary>The run's seed key (piece 5): its two towns, so the same run always falls on the same hours.</summary>
    public string SeedKey => "run:" + (fromTown?.ID ?? 0) + ">" + (toTown?.ID ?? 0);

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
        Scribe_Values.Look(ref deal!, "deal", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) deal ??= "";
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
            route.due = NextDue(route, due);
            // After a time with no traffic at all (the setting at None), it goes on from today as if nothing had been missed.
            if (route.due <= now) route.due = NextDue(route, now);
            if (GroundTraffic.Most > 0 && now - due < GenDate.TicksPerDay) Due(traffic, route, now);
        }
        if (routes.Count(static route => route.ended < 0) < MostRoutes) NewRoute(routes, now);
    }

    /// <summary>When a run next sets out after <paramref name="from"/> (piece 5): its day and a seeded hour of the week it falls in, in place of a roll.</summary>
    static int NextDue(GroundRoute route, int from) => SkyTrafficRule.Next(from, route.everyDays,
        (float)TripDemandRule.RunRoll(GroundTraffic.Seed, route.SeedKey, TripDemandRule.WeekOf(from, route.everyDays, GenDate.TicksPerDay)), GenDate.TicksPerDay, GenDate.TicksPerHour);

    static void NewRoute(List<GroundRoute> routes, int now)
    {
        if (GroundTraffic.Pick() is not var (from, to, _, deal) || routes.Any(route => route.ended < 0 && route.fromTown == from && route.toTown == to)) return;
        int every = Rules.groundTrafficRouteEveryDays;
        var route = new GroundRoute(from, to, every, 0, int.MaxValue, deal);
        route.due = now + TripDemandRule.FirstHour(GroundTraffic.Seed, route.SeedKey, every, GenDate.HoursPerDay) * GenDate.TicksPerHour;
        // A run from a deal lasts while its deal does (piece 5); one with nothing behind it keeps the old length, by its seed rather than the dice.
        if (deal.Length == 0)
            route.until = now + TripDemandRule.Within(GroundTraffic.Seed, route.SeedKey, Rules.groundTrafficRouteDays.min, Rules.groundTrafficRouteDays.max) * GenDate.TicksPerDay;
        routes.Add(route);
    }

    /// <summary>
    /// Why a run from a deal has ended, or null while its deal stands (piece 5): the reason the deal broke, where its last deliveries broke it, or its year
    /// run out. A run whose book is not there (world industry switched off) goes on as a run with no deal.
    /// </summary>
    static string? DealGone(GroundRoute route)
    {
        if (route.deal.Length == 0 || WorldIndustry.Book() is not { } world || route.fromTown == null || route.toTown == null) return null;
        string seller = LivingEconomy.KeyOf(route.fromTown), buyer = LivingEconomy.KeyOf(route.toTown);
        if (world.Deals.Between(seller, buyer).Count > 0) return null;
        foreach ((IndustryDeal broken, DealBreak reason) in WorldIndustry.BrokenLately(world))
            if (broken.seller == seller && broken.buyer == buyer)
                return "PhobosRadioGround_EndedDeal".Translate(WorldIndustry.ReasonText(reason).Named("REASON")).Resolve();
        return "PhobosSkyTraffic_EndedDone".Translate().Resolve();
    }

    static void Due(GameComponent_PhobosGroundTraffic traffic, GroundRoute route, int now)
    {
        if (!route.Stands)
        {
            End(route, now, (route.fromTown is { Destroyed: false } from && from.Faction == route.faction ? "PhobosSkyTraffic_EndedFellOut" : "PhobosSkyTraffic_EndedGone").Translate().Resolve());
            return;
        }
        if (DealGone(route) is { } gone)
        {
            End(route, now, gone);
            if (Seen.Wants("radio.industry-trip", null, "run ended")) Seen.Note("radio.industry-trip", null, route.fromName + " to " + route.toName, "run ended");
            return;
        }
        if (now >= route.until)
        {
            End(route, now, "PhobosSkyTraffic_EndedDone".Translate().Resolve());
            return;
        }
        // Piece 5: a week is missed only for a real cause, never "for no reason" (groundTrafficRouteMissChance is retired).
        string? whyNot = Hurt(route.fromTown!, now) ?? Hurt(route.toTown!, now)
            ?? (GroundTraffic.NothingToCarry(route.fromTown!, route.toTown!, route.deal) ? "PhobosRadioGround_WhyNothingSpare".Translate(route.fromName.Named("TOWN")).Resolve() : null);
        if (whyNot == null && traffic.SendRun(route) != null)
        {
            if (!route.absent) return;
            route.absent = false;
            if (route.Known) Say("PhobosRadioGround_RunBack".Translate(route.faction.Name.Named("FACTION"), route.fromName.Named("FROM"), route.toName.Named("TO")).Resolve(), route, "back");
            return;
        }
        // No way between them this week counts as a week missed, and says so.
        Missed(route, whyNot ?? "PhobosRadioGround_WhyNoWay".Translate().Resolve());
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

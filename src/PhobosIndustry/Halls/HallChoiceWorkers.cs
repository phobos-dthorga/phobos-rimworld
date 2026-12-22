using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Halls;

/// <summary>
/// The facts towns weigh their halls by (world industry slice 3, piece 4): the book of deals as D'thorga Signals and Society last settled it, made ready
/// once a day, and the plan of the town looking. Nothing here is saved.
/// </summary>
static class HallScores
{
    public static readonly HallFigures Figures = new();

    static int marketDay = -1, planTown = -1, planTick = -1;
    static HallMarket? market;
    static HallPlan plan = new();

    public static void NewGame()
    {
        (marketDay, planTown, planTick, market) = (-1, -1, -1, null);
        HallNews.NewGame();
    }

    /// <summary>Whether towns may start on halls at all: the setting, and world industry running.</summary>
    public static bool On => IndustryMod.Settings.townsBuildHalls && WorldIndustry.Enabled && PhobosHallKindDef.Kinds.Count > 0;

    /// <summary>What is free and lacked near every town, made at the first town that asks each day; null while the book is not at hand.</summary>
    public static HallMarket? Market()
    {
        int day = Find.TickManager.TicksGame / GenDate.TicksPerDay;
        if (marketDay == day && market != null) return market;
        if (WorldIndustry.Settled() is not { } world || GameComponent_PhobosHalls.Current is not { } book) return market = null;
        marketDay = day;
        IEnumerable<(string, string)> building = GameComponent_PhobosInitiatives.Current?.Books.Where(static b => b.work?.Def?.Worker is BuildHallWorker)
            .Select(static b => ("t" + b.actor, b.work!.subject)) ?? Enumerable.Empty<(string, string)>();
        return market = new HallMarket(world, GoodsFamilies.WorthPerKg, WorldIndustry.DealRules, book.All.Select(static hall => ("t" + hall.Town, hall.Kind)).Concat(building));
    }

    /// <summary>The hall a town would build next (<see cref="HallRule.Build"/>), worked out once for each look.</summary>
    public static HallPlan PlanFor(Settlement town)
    {
        int now = Find.TickManager.TicksGame;
        if (planTown == town.ID && planTick == now) return plan;
        (planTown, planTick) = (town.ID, now);
        if (Market() is not { } near || GameComponent_PhobosHalls.Current is not { } book || town.Faction == null) return plan = new HallPlan();
        return plan = HallRule.Build(LivingEconomy.KeyOf(town), (int)(TownKinds.Of(town)?.Size ?? TownSize.Town), (int)town.Faction.def.techLevel,
            WorldIndustry.GroundOf(town), book.Of(town.ID).Select(static hall => hall.State.Kind).ToList(), near, PhobosHallKindDef.Kinds, GoodsFamilies.Figures,
            TownKinds.SeedOf(town), Figures);
    }

    public static List<HallState> States(InitiativeActor actor) => (GameComponent_PhobosHalls.Current?.Of(actor.Id) ?? new List<TownHall>()).Select(static hall => hall.State).ToList();
}

/// <summary>What the three choices share: whether they may be scored, and the hall they are about.</summary>
abstract class HallWorker : InitiativeWorker
{
    /// <summary>Scores that put closing before growing, and growing before building, whose own score is at most 1 (a town grows a hall before it builds another).</summary>
    protected const double CloseScore = 3.0, GrowScore = 2.0;

    protected static bool MayAct(InitiativeActor actor) => HallScores.On && LivingEconomy.Counts(actor.Town) && TownHolders.OfOthers(actor.Town) == null;

    protected static GameComponent_PhobosHalls? Book => GameComponent_PhobosHalls.Current;

    protected static string Label(string kind) => PhobosHallKindDef.LabelOf(kind);

    /// <summary>The words added to a reason when the town could not have paid without the player's gifts (IN8).</summary>
    protected static string Gift(InitiativeActor actor, int cost) =>
        TownPurses.NeedsGift(actor.Town, cost) ? "PhobosIndustry_WhyGift".Translate(Faction.OfPlayer.Name.Named("COLONY")).Resolve() : "";

    public override bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) =>
        TownHolders.OfOthers(actor.Town) == null && PhobosHallKindDef.Of(work.subject) != null && Book?.Of(actor.Id, work.subject) != null;
}

/// <summary>Builds a small hall of a kind the town has none of, where its inputs are at hand and somebody near is short of its goods.</summary>
sealed class BuildHallWorker : HallWorker
{
    static HallPlan Plan(InitiativeActor actor) => HallScores.PlanFor(actor.Town);

    public override bool Ready(InitiativeActor actor) => !MayAct(actor) || HallScores.Market() != null;

    public override double Score(InitiativeActor actor) => MayAct(actor) && Plan(actor).Kind != null ? Plan(actor).Score : double.NaN;

    public override int Cost(InitiativeActor actor) => Plan(actor).Kind?.CostAt(HallSize.Small) ?? 0;

    public override string Subject(InitiativeActor actor) => Plan(actor).Kind?.Key ?? "";

    public override string Why(InitiativeActor actor)
    {
        HallPlan plan = Plan(actor);
        if (plan.Kind == null) return "";
        NamedArgument goods = WorldIndustry.FamilyLabel(plan.Kind.Family).Named("GOODS");
        string has = plan.Spares.Length > 0 ? "PhobosIndustry_WhySpares".Translate(WorldIndustry.FamilyLabel(plan.Spares).Named("INPUT")).Resolve()
            : "PhobosIndustry_WhyNear".Translate().Resolve();
        Settlement? buyer = plan.Buyer.Length > 0 ? WorldIndustry.SettlementOf(plan.Buyer) : null;
        // A town the colony never heard of is not named (AL5).
        string wants = plan.Buyer.Length == 0 ? "PhobosIndustry_WhyOwnShort".Translate(goods).Resolve()
            : buyer != null && LivingEconomy.Known(buyer) ? "PhobosIndustry_WhyBuyer".Translate(buyer.LabelCap.Named("TOWN"), goods).Resolve()
            : "PhobosIndustry_WhyNeighbour".Translate(goods).Resolve();
        return "PhobosIndustry_WhyBoth".Translate(has.Named("HAS"), wants.Named("WANTS")).Resolve() + Gift(actor, Cost(actor));
    }

    public override string WhyNot(InitiativeActor actor)
    {
        HallPlan plan = Plan(actor);
        if (plan.Kind == null) return "";
        NamedArgument hall = Find.ActiveLanguageWorker.WithIndefiniteArticle(Label(plan.Kind.Key)).Named("HALL");
        if (plan.Score >= def.line) return "PhobosIndustry_WouldBuild".Translate(hall).Resolve();
        if (plan.Inputs < plan.Market && plan.Lacks.Length > 0)
            return "PhobosIndustry_WouldBuildLacks".Translate(hall, WorldIndustry.FamilyLabel(plan.Lacks).Named("INPUT")).Resolve();
        return plan.Market < 0.5 ? "PhobosIndustry_WouldBuildNoBuyer".Translate(hall, WorldIndustry.FamilyLabel(plan.Kind.Family).Named("GOODS")).Resolve() : "";
    }

    public override bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) =>
        TownHolders.OfOthers(actor.Town) == null && PhobosHallKindDef.Of(work.subject) != null;

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (!finished || actor is not { } town || Book is not { } book) return;
        book.Open(town.Id, work.subject, work.reason);
        if (book.Of(town.Id, work.subject) is { } hall) HallNews.Opened(town.Town, hall);
    }
}

/// <summary>Makes a hall larger that met its inputs and sold its goods three quadrums running.</summary>
sealed class GrowHallWorker : HallWorker
{
    static HallState? Which(InitiativeActor actor)
    {
        List<HallState> halls = HallScores.States(actor);
        int at = HallRule.Grow(halls, HallScores.Figures);
        return at < 0 ? null : halls[at];
    }

    public override double Score(InitiativeActor actor) => MayAct(actor) && Which(actor) != null ? GrowScore : double.NaN;

    public override int Cost(InitiativeActor actor) => Which(actor) is { } hall ? PhobosHallKindDef.Of(hall.Kind)?.CostAt(hall.Size + 1) ?? 0 : 0;

    public override int Level(InitiativeActor actor) => Which(actor) is { } hall ? (int)hall.Size + 1 : 0;

    public override string Subject(InitiativeActor actor) => Which(actor)?.Kind ?? "";

    public override string Why(InitiativeActor actor) => "PhobosIndustry_WhyGrow".Translate().Resolve() + Gift(actor, Cost(actor));

    public override string WhyNot(InitiativeActor actor) => Which(actor) is not { } hall ? ""
        : "PhobosIndustry_WouldGrow".Translate(Label(hall.Kind).Named("HALL"), HallNews.SizeLabel(hall.Size + 1).Named("SIZE")).Resolve();

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (!finished || actor is not { } town || Book?.Of(town.Id, work.subject) is not { } hall || hall.State.Size >= HallSize.Large) return;
        hall.State.Size++;
        HallNews.Grew(town.Town, hall, work.reason);
    }
}

/// <summary>Closes a hall whose inputs were hardly met, or whose goods hardly sold, three quadrums running (the owner, card wi3-close-line).</summary>
sealed class CloseHallWorker : HallWorker
{
    static (HallState Hall, HallClosing Why)? Which(InitiativeActor actor)
    {
        List<HallState> halls = HallScores.States(actor);
        (int at, HallClosing why) = HallRule.Close(halls, HallScores.Figures);
        return at < 0 ? null : (halls[at], why);
    }

    public override double Score(InitiativeActor actor) => MayAct(actor) && Which(actor) != null ? CloseScore : double.NaN;

    public override string Subject(InitiativeActor actor) => Which(actor)?.Hall.Kind ?? "";

    public override string Why(InitiativeActor actor)
    {
        if (Which(actor) is not { } found) return "";
        if (found.Why == HallClosing.Unsold)
            return "PhobosIndustry_WhyUnsold".Translate(WorldIndustry.FamilyLabel(PhobosHallKindDef.Of(found.Hall.Kind)?.Family ?? "").Named("GOODS")).Resolve();
        return found.Hall.Lacks.Length == 0 ? "PhobosIndustry_WhyIdle".Translate().Resolve()
            : "PhobosIndustry_WhyShort".Translate(WorldIndustry.FamilyLabel(found.Hall.Lacks).Named("INPUT")).Resolve();
    }

    public override void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished)
    {
        if (!finished || actor is not { } town || Book is not { } book || book.Of(town.Id, work.subject) is not { } hall) return;
        book.Close(town.Id, work.subject);
        HallNews.Closed(town.Town, hall, work.reason, "by itself");
    }
}

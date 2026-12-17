using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

public class WorldObjectCompProperties_PhobosPowerLines : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosPowerLines() => compClass = typeof(WorldObjectComp_PhobosPowerLines);
}

/// <summary>Puts the lines' buttons on a caravan and on a home, and a caravan's work on its line of text (Framework 0.455.0). It saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosPowerLines : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (parent.Faction != Faction.OfPlayer || Find.WorldSelector.SingleSelectedObject != parent) yield break;
        // Framework 0.497.2: shown before the research too, greyed out with it, and Plan shown before any power place stands (phobos-modkit rules/designs.md, "What is possible stays in view").
        if (parent is Caravan { IsPlayerControlled: true } founder && PowerStations.Kinds.Count > 0) yield return PowerStationFounding.Button(founder);
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) yield break;
        if (!lines.InUse)
        {
            if (PowerStations.Kinds.Count == 0) yield break;
            yield return LineButtons.PlanBeforeAny(lines, parent.Tile);
            yield break;
        }
        if (parent is Caravan caravan)
        {
            foreach (Gizmo gizmo in LineButtons.ForCaravan(lines, caravan)) yield return gizmo;
            yield break;
        }
        yield return LineButtons.Plan(lines, parent.Tile);
        yield return LineButtons.Open();
    }

    public override string CompInspectStringExtra() =>
        parent is Caravan caravan && WorldComponent_PhobosPowerLines.Current is { Jobs.Count: > 0 } lines && LineWork.JobOf(lines, caravan) is { } job ? LineButtons.JobText(lines, job) : "";
}

/// <summary>The buttons of power lines. Presentation only: <see cref="LineWork"/>, <see cref="LineRoutes"/> and <see cref="PowerTowns"/> decide.</summary>
public static class LineButtons
{
    public static Command_Action Open() => new()
    {
        defaultLabel = "PhobosLine_Open".Translate(),
        defaultDesc = "PhobosLine_OpenDesc".Translate(),
        icon = LineTextures.Window,
        action = Window_PhobosPowerLines.Open,
    };

    public static Command_Action Plan(WorldComponent_PhobosPowerLines lines, PlanetTile from)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosLine_Plan".Translate(),
            defaultDesc = "PhobosLine_PlanDesc".Translate(),
            icon = LineTextures.Plan,
            action = () => LinePlanner.Begin(lines, from),
        };
        if (!WorldPlaces.OnSurface(from)) command.Disable("PhobosLine_NoGround".Translate());
        return command;
    }

    /// <summary>Plan, greyed out, before any power place stands: it says what comes first (Framework 0.497.2).</summary>
    public static Command_Action PlanBeforeAny(WorldComponent_PhobosPowerLines lines, PlanetTile from)
    {
        Command_Action command = Plan(lines, from);
        command.Disable(PowerStationFounding.ResearchRefusal() ?? "PhobosLine_NoStationYet".Translate().Resolve());
        return command;
    }

    static Texture2D Icon(LineWorkKind kind) => kind switch { LineWorkKind.Lay => LineTextures.Lay, LineWorkKind.Mend => LineTextures.Mend, LineWorkKind.Tend => LineTextures.Tend, _ => LineTextures.TakeDown };

    public static IEnumerable<Gizmo> ForCaravan(WorldComponent_PhobosPowerLines lines, Caravan caravan)
    {
        LineJob? busy = LineWork.JobOf(lines, caravan);
        if (busy != null)
            yield return new Command_Action
            {
                defaultLabel = "PhobosLine_Stop".Translate(),
                defaultDesc = "PhobosLine_StopDesc".Translate(),
                icon = LineTextures.Stop,
                action = () => LineWork.Stop(lines, caravan),
            };
        foreach (LineWorkKind kind in LineWork.Open(lines))
        {
            if (busy?.kind == kind) continue;
            var command = new Command_Action
            {
                defaultLabel = ("PhobosLine_Work" + kind).Translate(),
                defaultDesc = ("PhobosLine_Work" + kind + "Desc").Translate(),
                icon = Icon(kind),
                action = () => LineWork.Begin(lines, caravan, kind),
            };
            if (LineWork.Refusal(lines, caravan, kind) is { } why)
            {
                // Going over a line is offered only where one is at hand: on any other tile it would be one more grey button.
                if (kind == LineWorkKind.Tend) continue;
                command.Disable(why);
            }
            yield return command;
        }
        yield return Plan(lines, caravan.Tile);
        yield return Open();
        if (Find.WorldObjects.SettlementAt(caravan.Tile) is not { } town) yield break;
        if (!PowerTowns.Buys(town))
        {
            // Framework 0.497.2: a town that buys no power says so, where the offer would be.
            var none = new Command_Action
            {
                defaultLabel = "PhobosLine_Offer".Translate(),
                defaultDesc = "PhobosLine_OfferDesc".Translate(),
                icon = LineTextures.Contract,
                action = () => { },
            };
            none.Disable("PhobosLine_TownBuysNone".Translate(town.LabelCap.Named("TOWN")).Resolve());
            yield return none;
            yield break;
        }
        if (PowerTowns.ContractOf(lines, town) is { } contract)
        {
            var collect = new Command_Action
            {
                defaultLabel = "PhobosLine_Collect".Translate(),
                defaultDesc = "PhobosLine_CollectDesc".Translate(contract.owed.ToString("0").Named("SILVER")),
                icon = LineTextures.Collect,
                action = () => PowerTowns.Collect(lines, caravan, contract),
            };
            if (contract.owed < 1f) collect.Disable("PhobosLine_NothingOwed".Translate());
            yield return collect;
        }
        else
            yield return new Command_Action
            {
                defaultLabel = "PhobosLine_Offer".Translate(),
                defaultDesc = "PhobosLine_OfferDesc".Translate(),
                icon = LineTextures.Contract,
                action = () => Find.WindowStack.Add(new FloatMenu(Offers(lines, town))),
            };
    }

    /// <summary>What a town can be offered: all it wants, half of it or a quarter.</summary>
    public static List<FloatMenuOption> Offers(WorldComponent_PhobosPowerLines lines, Settlement town)
    {
        if (PowerTowns.TalkRefusal(town) is { } why) return new List<FloatMenuOption> { new(why, null) };
        int wants = PowerTowns.WantsWatts(town);
        return new[] { wants, Round(wants / 2f), Round(wants / 4f) }.Distinct().Select(watts => new FloatMenuOption("PhobosLine_OfferOf".Translate(LineText.Watts(watts).Named("WATTS"),
            Rules.PowerContractRule.Pay(watts, 1, PowerTowns.PriceOf(town)).ToString("0.#").Named("SILVER")), () => PowerTowns.Agree(lines, town, watts))).ToList();
    }

    static int Round(float watts) => Mathf.Max(250, Mathf.RoundToInt(watts / 250f) * 250);

    public static string JobText(WorldComponent_PhobosPowerLines lines, LineJob job)
    {
        if (job.caravan!.Tile != job.stand) return "PhobosLine_JobGoing".Translate(("PhobosLine_Work" + job.kind).Translate().Named("WORK")).Resolve();
        if (job.heldUp != null) return "PhobosLine_JobHeld".Translate(job.heldUp.Named("REASON")).Resolve();
        float share = lines.Between(job.a, job.b) is { } span ? Mathf.Clamp01(job.done / LineWork.HoursOf(job.kind, span)) : 0f;
        return ("PhobosLine_Job" + job.kind).Translate(share.ToStringPercent().Named("SHARE"), lines.Spans.Count(one => LineWork.Wants(job, one)).Named("LEFT")).Resolve();
    }
}

/// <summary>
/// Founding a place that only makes power, as the player does it (Framework 0.457.0, RP11): which, what it would make here and what it takes, before anything is paid. <see cref="PowerStations"/> decides.
/// </summary>
public static class PowerStationFounding
{
    public static Command_Action Button(Caravan caravan)
    {
        var command = new Command_Action
        {
            defaultLabel = "PhobosPowerStation_Found".Translate(),
            defaultDesc = "PhobosPowerStation_FoundDesc".Translate(),
            icon = LineTextures.Found,
            action = () => Find.WindowStack.Add(new FloatMenu(PowerStations.Kinds.Select(def => Option(caravan, def)).ToList())),
        };
        if (ResearchRefusal() is { } research) command.Disable(research);
        else if (!CaravanTravel.Halted(caravan)) command.Disable("PhobosPowerStation_Moving".Translate());
        return command;
    }

    /// <summary>Before any kind of power place is researched, which research comes first; null once one is (Framework 0.497.2).</summary>
    public static string? ResearchRefusal() =>
        PowerStations.Offered ? null
        : PowerStations.Kinds.Select(static def => def.GetModExtension<PhobosPowerStationExtension>().research).FirstOrDefault(static research => research is { IsFinished: false }) is { } first
            ? "PhobosPowerStation_FoundResearch".Translate(first.LabelCap.Named("PROJECT")).Resolve() : null;

    static FloatMenuOption Option(Caravan caravan, WorldObjectDef def) => PowerStations.FoundRefusal(caravan, def) is { } why ? new FloatMenuOption(def.LabelCap + ": " + why, null)
        : new FloatMenuOption(def.LabelCap + " (" + def.GetModExtension<PhobosPowerStationExtension>().stages[0].CostText + ")", () => Confirm(caravan, def));

    static void Confirm(Caravan caravan, WorldObjectDef def)
    {
        var kind = def.GetModExtension<PhobosPowerStationExtension>();
        string text = "PhobosPowerStation_FoundConfirm".Translate(def.label.Named("KIND"), caravan.LabelCap.Named("CARAVAN")).Resolve()
            + "\n\n" + "PhobosPowerStation_FoundMakes".Translate(LineText.Watts(Round(PowerStations.Average(kind, caravan.Tile))).Named("AVERAGE"),
                LineText.Watts(Round(PowerStations.Most(kind, caravan.Tile))).Named("MOST")).Resolve()
            + (Find.WorldGrid[caravan.Tile] is { } land && kind.BetterAt(land).Label is { } good ? " " + "PhobosPowerStation_FoundGood".Translate(good.Named("FEATURE")).Resolve() : "")
            + "\n\n" + "PhobosPowerStation_FoundStages".Translate().Resolve() + SiteBuild.StagesText(kind.stages)
            + "\n\n" + "PhobosPowerStation_FoundLine".Translate().Resolve();
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(text, () => PowerStations.Found(caravan, def)));
    }

    static float Round(float watts) => Mathf.Round(watts / 100f) * 100f;
}

/// <summary>
/// Planning a line on the world map (Framework 0.455.0; RP1; the owner's card: "Plan a route, then lay it"): the route to the tile under the mouse is drawn with what it takes; a click says the whole of it, with
/// each kind of wire, and lets the player plan it, or go on from there to steer it. Presentation only.
/// </summary>
public static class LinePlanner
{
    static readonly List<PlanetTile> settled = new();
    static PlanetTile lookedAt = PlanetTile.Invalid;
    static List<PlanetTile>? leg;
    static string label = "";

    public static void Begin(WorldComponent_PhobosPowerLines lines, PlanetTile from)
    {
        settled.Clear();
        settled.Add(from);
        Pick(lines);
    }

    /// <summary>The best route to a place from the nearest home or line of the colony's, with nothing to pick.</summary>
    public static void PlanTo(WorldComponent_PhobosPowerLines lines, PlanetTile to)
    {
        List<PlanetTile> starts = lines.Spans.Where(static span => span.built).SelectMany(static span => new[] { span.a, span.b }).Concat(lines.Transformers.Select(static one => one.Tile))
            .Where(tile => WorldPlaces.SameLayer(tile, to)).Distinct().OrderBy(tile => WorldPlaces.TilesApart(tile, to)).ToList();
        if (starts.Count == 0 || LineRoutes.Between(starts[0], to) is not { } way)
        {
            Messages.Message("PhobosLine_NoRoute".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Show(lines, way);
    }

    static void Pick(WorldComponent_PhobosPowerLines lines)
    {
        (lookedAt, leg) = (PlanetTile.Invalid, null);
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target => Picked(lines, target), canTargetTiles: true, mouseAttachment: LineTextures.Plan, closeWorldTabWhenFinished: false, onUpdate: Draw,
            extraLabelGetter: target => Look(lines, target.Tile), canSelectTarget: null, originForClosest: null, showCancelButton: true);
    }

    static string Look(WorldComponent_PhobosPowerLines lines, PlanetTile tile)
    {
        if (tile == lookedAt) return label;
        (lookedAt, leg, label) = (tile, null, "");
        if (!tile.Valid || tile == settled[settled.Count - 1]) return label;
        leg = LineRoutes.Between(settled[settled.Count - 1], tile);
        if (leg == null) return label = "PhobosLine_NoRoute".Translate().Resolve();
        PhobosPowerWireDef wire = PhobosPowerWireDef.All[0];
        RouteFigures figures = LineRoutes.Figures(lines, settled.Concat(leg.Skip(1)).ToList(), wire);
        return label = "PhobosLine_LookAt".Translate(figures.Tiles.Named("TILES"), LineText.Cost(figures.Cost).Named("COST")).Resolve();
    }

    static void Draw()
    {
        Draw(settled);
        if (leg != null) Draw(leg);
    }

    static void Draw(List<PlanetTile> way)
    {
        for (int i = 1; i < way.Count; i++)
        {
            Vector3 a = Find.WorldGrid.GetTileCenter(way[i - 1]), b = Find.WorldGrid.GetTileCenter(way[i]);
            KitGlobe.Segment(a + a.normalized * 0.08f, b + b.normalized * 0.08f, LineTextures.Choosing, 1.2f);
        }
    }

    static bool Picked(WorldComponent_PhobosPowerLines lines, GlobalTargetInfo target)
    {
        Look(lines, target.Tile);
        if (leg == null)
        {
            Messages.Message("PhobosLine_NoRoute".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        settled.AddRange(leg.Skip(1));
        Show(lines, settled.ToList());
        return true;
    }

    /// <summary>The whole route in words, and what can be done with it.</summary>
    static void Show(WorldComponent_PhobosPowerLines lines, List<PlanetTile> route)
    {
        List<(PhobosPowerWireDef Wire, RouteFigures Figures)> wires = PhobosPowerWireDef.All.Select(wire => (wire, LineRoutes.Figures(lines, route, wire))).ToList();
        RouteFigures first = wires[0].Figures;
        double volts = PhobosPowerLineRulesDef.Current.volts;
        var text = new System.Text.StringBuilder("PhobosLine_Route".Translate(PowerLinePlaces.Name(route[0]).Named("FROM"), PowerLinePlaces.Name(route[route.Count - 1]).Named("TO"),
            first.Tiles.Named("TILES"), WorldPlaces.DistanceText(route.Count - 1).Named("DISTANCE"), (first.Hours / HandsDay).ToString("0.#").Named("DAYS")).Resolve());
        foreach ((PhobosPowerWireDef wire, RouteFigures figures) in wires)
            if (!wire.carriesPower)
                text.Append("\n\n").Append("PhobosLine_RouteWireNoPower".Translate(wire.LabelCap.Named("WIRE"), LineText.Cost(figures.Cost).Named("COST")).Resolve());
            else
                text.Append("\n\n").Append("PhobosLine_RouteWire".Translate(wire.LabelCap.Named("WIRE"), LineText.Cost(figures.Cost).Named("COST"),
                    new[] { 1000, 5000, 20000 }.Select(sent => LineText.Watts(sent) + " → " + LineText.Watts((float)Rules.PowerLineRule.Arrives(sent, figures.Ohms, volts))).ToCommaList().Named("ARRIVES")).Resolve());
        if (first.Neutral.Count > 0) text.Append("\n\n").Append("PhobosLine_RouteAsk".Translate(first.Neutral.Select(static town => (string)town.LabelCap).ToCommaList(useAnd: true).Named("TOWNS"),
            (-PhobosPowerLineRulesDef.Current.crossedGoodwill).Named("GOODWILL")).Resolve());
        if (first.Hostile.Count > 0) text.Append("\n\n").Append("PhobosLine_RouteHostile".Translate(first.Hostile.Select(static town => (string)town.LabelCap).ToCommaList(useAnd: true).Named("TOWNS")).Resolve());
        var node = new DiaNode(text.ToString());
        if (first.Tiles > 0)
            foreach ((PhobosPowerWireDef wire, RouteFigures _) in wires)
                node.options.Add(new DiaOption("PhobosLine_RoutePlan".Translate(wire.label.Named("WIRE"))) { resolveTree = true, action = () => Plan(lines, route, wire) });
        node.options.Add(new DiaOption("PhobosLine_RouteGoOn".Translate())
        {
            resolveTree = true,
            action = () =>
            {
                settled.Clear();
                settled.AddRange(route);
                Pick(lines);
            },
        });
        node.options.Add(new DiaOption("PhobosLine_RouteDrop".Translate()) { resolveTree = true });
        Find.WindowStack.Add(new Dialog_NodeTree(node, delayInteractivity: false, radioMode: false, "PhobosLine_RouteTitle".Translate()));
    }

    /// <summary>What three builders of middling skill do in a day, in hours: they sleep eight, and the caravan has its own chores.</summary>
    const float HandsDay = 3f * 12f;

    static void Plan(WorldComponent_PhobosPowerLines lines, List<PlanetTile> route, PhobosPowerWireDef wire)
    {
        int planned = lines.Plan(route, wire);
        Messages.Message("PhobosLine_Planned".Translate(planned.Named("TILES")), new GlobalTargetInfo(route[0]), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("framework.power-line", null, "planned")) Seen.Note("framework.power-line", null, planned + " stretches of " + wire.label, "planned");
        if (PowerTowns.ToAsk(lines).Count > 0) Window_PhobosPowerLines.Open();
    }
}

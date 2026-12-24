using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldLines;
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
        if (LineButtons.PlanCable(lines, parent.Tile) is { } cable) yield return cable;
        yield return LineButtons.Open();
    }

    public override string CompInspectStringExtra() =>
        parent is Caravan caravan && WorldComponent_PhobosPowerLines.Current is { } lines
            ? lines.Works.JobOf(caravan) is { } job ? lines.Works.JobText(job) : lines.Cable.JobOf(caravan) is { } atSea ? lines.Cable.JobText(atSea) : "" : "";
}

/// <summary>The buttons of power lines. Presentation only: <see cref="PowerLineWorks"/> and <see cref="PowerTowns"/> decide.</summary>
public static class LineButtons
{
    public static Command_Action Open() => new()
    {
        defaultLabel = "PhobosLine_Open".Translate(),
        defaultDesc = "PhobosLine_OpenDesc".Translate(),
        icon = LineTextures.Window,
        action = Window_PhobosPowerLines.Open,
    };

    public static Command_Action Plan(WorldComponent_PhobosPowerLines lines, PlanetTile from) => WorldLineButtons.Plan(lines.Works, from);

    /// <summary>Plans an undersea cable (Framework 0.895.0): only at the sea or beside it, and where there are boats in the game to lay one. Anywhere else it would be one more grey button.</summary>
    public static Command_Action? PlanCable(WorldComponent_PhobosPowerLines lines, PlanetTile from) =>
        CaravanMachines.AnyBoats && WorldLineRoutes.CanEnd(lines.Cable.Kind, from) ? WorldLineButtons.Plan(lines.Cable, from) : null;

    /// <summary>Plan, greyed out, before any power place stands: it says what comes first (Framework 0.497.2).</summary>
    public static Command_Action PlanBeforeAny(WorldComponent_PhobosPowerLines lines, PlanetTile from) =>
        WorldLineButtons.Plan(lines.Works, from, PowerStationFounding.ResearchRefusal() ?? "PhobosLine_NoStationYet".Translate().Resolve());

    public static IEnumerable<Gizmo> ForCaravan(WorldComponent_PhobosPowerLines lines, Caravan caravan)
    {
        foreach (Gizmo gizmo in WorldLineButtons.ForCaravan(lines.Works, caravan)) yield return gizmo;
        foreach (Gizmo gizmo in WorldLineButtons.ForCaravan(lines.Cable, caravan)) yield return gizmo;
        yield return Plan(lines, caravan.Tile);
        if (PlanCable(lines, caravan.Tile) is { } cable) yield return cable;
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

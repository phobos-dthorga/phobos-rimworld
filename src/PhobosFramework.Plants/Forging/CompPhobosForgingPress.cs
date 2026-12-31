using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Buildings;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>On a forging press: its covered cooling pit, and the reheating furnace it needs beside it.</summary>
public class CompProperties_PhobosForgingPress : CompProperties
{
    public CompProperties_PhobosForgingPress() => compClass = typeof(CompPhobosForgingPress);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!typeof(Building_PhobosWorkTable).IsAssignableFrom(parentDef.thingClass)) yield return parentDef.defName + ": a forging press is a " + typeof(Building_PhobosWorkTable).FullName;
        if (parentDef.tickerType != TickerType.Rare) yield return parentDef.defName + ": its cooling pit is looked at on rare ticks";
    }
}

/// <summary>Forgings of one job, cooling in the pit until their hour.</summary>
public sealed class CoolingForging : IExposable
{
    public Thing? thing;
    public int readyTick;

    public void ExposeData()
    {
        Scribe_Deep.Look(ref thing, "PhobosThing");
        Scribe_Values.Look(ref readyTick, "PhobosReady");
    }

    public float Kilograms => thing == null ? 0f : thing.GetStatValue(StatDefOf.Mass) * thing.stackCount;
}

/// <summary>
/// A forging press (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM312 to HM315): a work table whose pieces are heated in a furnace
/// standing against it, and which lays what it presses in its own covered pit to cool. They come out by themselves, beside it. Its bills wait for the furnace and for room.
/// <para>Cost: a look at the cells round it once an hour of play at most while its bills are asked about, and the pit's few pieces on rare ticks.</para>
/// </summary>
public class CompPhobosForgingPress : ThingComp, IPhobosBillGate, IPhobosWorkUse
{
    /// <summary>How long what stands beside it is remembered, ticks, and how long after the last blow it still counts as worked.</summary>
    const int LookTicks = 120, WorkedTicks = 300;

    List<CoolingForging> pit = new();
    [Unsaved]
    int lookedTick = -LookTicks, workedTick = -WorkedTicks;
    [Unsaved]
    CompPhobosReheatingFurnace? furnace;

    public bool WorkedNow => Find.TickManager.TicksGame - workedTick < WorkedTicks;
    public float InPit => pit.Sum(static piece => piece.Kilograms);

    /// <summary>The furnace standing against it, whether it burns or not.</summary>
    CompPhobosReheatingFurnace? Furnace
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - lookedTick < LookTicks && furnace is not { parent.Spawned: false }) return furnace;
            lookedTick = now;
            return furnace = Beside<CompPhobosReheatingFurnace>(parent);
        }
    }

    /// <summary>The first thing standing against another that has this comp.</summary>
    internal static T? Beside<T>(Thing at) where T : ThingComp
    {
        if (!at.Spawned) return null;
        T? found = null;
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(at))
        {
            if (!cell.InBounds(at.Map) || (cell.GetEdifice(at.Map) as ThingWithComps)?.GetComp<T>() is not { } comp) continue;
            found = comp;
            // One that is ready before one that is not, where two stand by.
            if (comp is not CompPhobosReheatingFurnace { Hot: false }) return comp;
        }
        return found;
    }

    public bool AllowsBills => Furnace is { Hot: true } && ForgingRule.RoomInPit(InPit);

    public void WorkUsed() => workedTick = Find.TickManager.TicksGame;

    /// <summary>Lays what a job made in the pit, marked as forged by whoever made it.</summary>
    internal void Lay(Pawn smith, List<Thing> made)
    {
        var laid = made.Select(static thing => new CoolingForging { thing = thing }).ToList();
        float kilograms = laid.Sum(static piece => piece.Kilograms), hours = ForgingRule.CoolingHours(kilograms);
        bool pickled = PhobosPicklingExtension.Pickle(parent, kilograms);
        ForgeMark mark = ForgedRule.Of((smith.skills?.GetSkill(SkillDefOf.Crafting).Level ?? 0) + (pickled ? PhobosPicklingExtension.SkillWorth : 0));
        foreach (CoolingForging piece in laid)
        {
            piece.readyTick = Find.TickManager.TicksGame + (int)(hours * GenDate.TicksPerHour);
            if ((piece.thing as ThingWithComps)?.GetComp<CompPhobosForged>() is { } forged) forged.mark = mark;
            pit.Add(piece);
        }
        if (laid.Count > 0 && Seen.Wants("chemistry.forging", parent, "laid"))
            Seen.Note("chemistry.forging", parent, laid[0].thing!.LabelCap, "laid", new[] { new KeyValuePair<string, double>("kilograms", kilograms), new KeyValuePair<string, double>("hours", hours) });
    }

    /// <summary>How many of a thing lie in the pits of a map's presses: a bill that keeps so many counts them, or it would press again while they cool.</summary>
    internal static int Cooling(Map map, ThingDef def)
    {
        int count = 0;
        foreach (Building_PhobosWorkTable table in map.listerBuildings.AllBuildingsColonistOfClass<Building_PhobosWorkTable>())
        {
            if (table.GetComp<CompPhobosForgingPress>() is not { } press) continue;
            foreach (CoolingForging piece in press.pit)
                if (piece.thing?.def == def) count += piece.thing.stackCount;
        }
        return count;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        for (int i = pit.Count - 1; i >= 0; i--)
        {
            CoolingForging piece = pit[i];
            if (piece.thing != null && Find.TickManager.TicksGame < piece.readyTick) continue;
            pit.RemoveAt(i);
            if (piece.thing == null || !SetDown(piece.thing, parent.Map)) continue;
            Messages.Message("PhobosForging_Cooled".Translate(piece.thing.LabelCap.Named("PIECE")), piece.thing, MessageTypeDefOf.SilentInput, historical: false);
            if (Seen.Wants("chemistry.forging", parent, "cooled")) Seen.Note("chemistry.forging", parent, piece.thing.LabelCap, "cooled");
        }
    }

    /// <summary>Beside it: a piece with no room to lie waits in the pit for the next look.</summary>
    bool SetDown(Thing thing, Map map)
    {
        if (GenPlace.TryPlaceThing(thing, parent.def.hasInteractionCell && parent.Spawned ? parent.InteractionCell : parent.Position, map, ThingPlaceMode.Near)) return true;
        pit.Add(new CoolingForging { thing = thing, readyTick = 0 });
        return false;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode == DestroyMode.Vanish || previousMap == null) return;
        // Hot or not, the steel is not lost with the press.
        foreach (CoolingForging piece in pit)
            if (piece.thing != null) GenPlace.TryPlaceThing(piece.thing, parent.Position, previousMap, ThingPlaceMode.Near);
        pit.Clear();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref pit, "PhobosForging_pit", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        pit ??= new List<CoolingForging>();
        pit.RemoveAll(static piece => piece?.thing == null);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        var text = new StringBuilder();
        void Line(string line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        if (Furnace == null) Line("PhobosForging_NoFurnace".Translate().Resolve());
        else if (!Furnace.Hot) Line("PhobosForging_ColdFurnace".Translate(Furnace.parent.LabelShort.Named("FURNACE")).Resolve());
        else if (!ForgingRule.RoomInPit(InPit)) Line("PhobosForging_PitFull".Translate().Resolve());
        else if (parent.GetComp<CompPhobosBillCrew>()?.Feeder() is { job.bill: { } bill } at) Line(StepLine(at, bill));
        if (pit.Count > 0)
        {
            CoolingForging next = pit.MinBy(static piece => piece.readyTick)!;
            float hours = Math.Max(0f, (next.readyTick - Find.TickManager.TicksGame) / (float)GenDate.TicksPerHour);
            Line("PhobosForging_Pit".Translate(InPit.ToString("0").Named("KILOGRAMS"), next.thing!.LabelCap.Named("PIECE"), hours.ToString("0.0").Named("HOURS")).Resolve());
        }
        return text.ToString();
    }

    static string StepLine(JobDriver_DoBill at, Bill bill)
    {
        float all = bill.recipe.WorkAmountTotal(at.job.GetTarget(TargetIndex.B).Thing);
        NamedArgument what = bill.recipe.ProducedThingDef.label.Named("PIECE");
        return (ForgingRule.Step(all <= 0f ? 1f : 1f - at.workLeft / all) switch
        {
            ForgingStep.Heating => "PhobosForging_Heating".Translate(what),
            ForgingStep.Pressing => "PhobosForging_Pressing".Translate(what),
            ForgingStep.HeatingAgain => "PhobosForging_HeatingAgain".Translate(what),
            _ => "PhobosForging_Finishing".Translate(what),
        }).Resolve();
    }
}

/// <summary>On the furnace that heats a press's pieces: how little it draws while nobody works the press, and the heat it gives the room while they do.</summary>
public class CompProperties_PhobosReheatingFurnace : CompProperties
{
    /// <summary>The share of its power that keeps it warm.</summary>
    public float idleShare = 0.08f;
    /// <summary>Heat into its room each rare tick while the press is worked.</summary>
    public float heat = 40f;

    public CompProperties_PhobosReheatingFurnace() => compClass = typeof(CompPhobosReheatingFurnace);
}

/// <summary>
/// A reheating furnace (Framework 0.1045.0, HM312). It keeps itself warm on little and draws its full power while a press against it is worked.
/// <para>Cost: one look on rare ticks.</para>
/// </summary>
public class CompPhobosReheatingFurnace : ThingComp
{
    [Unsaved]
    CompPowerTrader? power;

    CompProperties_PhobosReheatingFurnace Props => (CompProperties_PhobosReheatingFurnace)props;
    CompPowerTrader? Power => power ??= parent.GetComp<CompPowerTrader>();

    /// <summary>Whether a piece can be heated in it now.</summary>
    public bool Hot => parent.Spawned && Power is not { PowerOn: false };

    /// <summary>Whether somebody works the press it stands against.</summary>
    public bool AtWork => Hot && CompPhobosForgingPress.Beside<CompPhobosForgingPress>(parent) is { WorkedNow: true };

    public override void CompTickRare()
    {
        base.CompTickRare();
        bool work = AtWork;
        if (Power is { } trader) trader.PowerOutput = -trader.Props.PowerConsumption * (work ? 1f : Props.idleShare);
        if (work) GenTemperature.PushHeat(parent, Props.heat);
    }

    public override string CompInspectStringExtra() => !parent.Spawned ? ""
        : CompPhobosForgingPress.Beside<CompPhobosForgingPress>(parent) == null ? "PhobosForging_NoPress".Translate().Resolve()
        : AtWork ? "PhobosForging_FurnaceWorks".Translate().Resolve() : Hot ? "PhobosForging_FurnaceWarm".Translate().Resolve() : "";
}

/// <summary>A bill at the press that keeps so many of a thing counts those still cooling.</summary>
public class RecipeWorkerCounter_PhobosForging : RecipeWorkerCounter
{
    public override int CountProducts(Bill_Production bill) => base.CountProducts(bill) + CompPhobosForgingPress.Cooling(bill.Map, recipe.products[0].thingDef);
}

/// <summary>
/// What is pressed goes to the press's pit and not into the smith's arms (Framework 0.1045.0, HM314). The game makes a recipe's goods in one place and hands them to whoever
/// made them, with nothing a work table is asked; a recipe with no products would lose its name on an unfinished piece. So a postfix takes the goods where the table is a press.
/// <para>Cost: a type check for each recipe finished.</para>
/// </summary>
[HarmonyPatch(typeof(GenRecipe), nameof(GenRecipe.MakeRecipeProducts))]
static class ForgingsToThePit
{
    static void Postfix(Pawn worker, IBillGiver billGiver, ref IEnumerable<Thing> __result)
    {
        if (billGiver is not Building_PhobosWorkTable table || table.GetComp<CompPhobosForgingPress>() is not { } press) return;
        press.Lay(worker, __result.ToList());
        __result = Enumerable.Empty<Thing>();
    }
}

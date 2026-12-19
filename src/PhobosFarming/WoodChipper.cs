using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Items;
using Phobos.Framework.Machines;
using Phobos.Framework.Sounds;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Phobos.Farming;

[DefOf]
public static class ThingDefOf_Farming
{
    public static ThingDef? PhobosFarming_WoodChips;

    static ThingDefOf_Farming() => DefOfHelper.EnsureInitializedInCtor(typeof(ThingDefOf_Farming));
}

/// <summary>The wood chipper's figures and sounds (Farming 0.14.0). Every figure is authored [A].</summary>
public class PhobosChipperExtension : DefModExtension
{
    /// <summary>What the motor draws while nobody feeds it, watts; it draws the building's own figure while it bites.</summary>
    public float idleWatts = 40f;
    /// <summary>Ticks between the bites a colonist feeding it hears.</summary>
    public int biteEveryTicks = 90;
    /// <summary>What the feed rollers pull through at each look, from the hoppers beside it, logs.</summary>
    public int rollerLogsPerLook = 3;
    /// <summary>The bill the feed rollers follow: what they take from a hopper, and what comes out of the chute.</summary>
    public RecipeDef? rollerRecipe;
    public SoundDef? workingSound;
    public SoundDef? biteSound;
}

/// <summary>
/// A wood chipper (Farming 0.14.0; docs/development/colony-gazette.md, GZ22): a work table that turns logs into wood chips, which burn in anything that burns logs and
/// cover a field as mulch. An electric motor drives it; the engine upgrade drives it from its own chemfuel instead, so it works far from the power lines; the feed
/// rollers upgrade pulls logs from the hoppers beside it with nobody at it. It is loud (<see cref="CompPhobosLoud"/>).
/// </summary>
/// <remarks>
/// The game asks a work table through <see cref="IBillGiver"/> whether its bills may run, so re-implementing that here lets the engine stand in for the power, with
/// no Harmony. One colonist feeds it at a time: a chipper has one feed tray, so its bills are one pair of hands (the many-hands rule's exception).
/// </remarks>
public class Building_PhobosChipper : Building_WorkTable, IBillGiver, Phobos.Framework.Effects.IFxWork
{
    /// <summary>Its brown haze shows while it runs (Farming 0.22.0, FX7; the haze is its Def's work look).</summary>
    float Phobos.Framework.Effects.IFxWork.WorkShare => 1f;

    /// <summary>
    /// Chips and sawdust thrown from its chute at each bite (Farming 0.22.0, FX7 of docs/development/more-effects.md), toward the chute's side,
    /// so it is seen working and which way it throws. A sign of work. The same handful whatever the wood: a simplification, as the game holds
    /// no hardness for a log.
    /// </summary>
    void Chips()
    {
        Phobos.Framework.Effects.PhobosBuildingFxRulesDef fx = Phobos.Framework.Effects.PhobosBuildingFxRulesDef.Rules;
        Phobos.Framework.Effects.FxEmission chip = Phobos.Framework.Effects.FxEmission.Of(FleckDefOf.DustPuff, 0f, 0.35f);
        chip.colour = fx.chips;
        chip.speed = 1.6f;
        chip.towards = ChuteOffset.RotatedBy(Rotation).ToVector3().AngleFlat();
        chip.spread = 0.2f;
        chip.rank = Phobos.Framework.Effects.FxRank.Work;
        Vector3 chute = (Position.ToVector3Shifted() + ChuteCell.ToVector3Shifted()) / 2f;
        Phobos.Framework.Effects.BuildingFx.BurstAt(this, chute, chip, fx.chipsPerBite);
        if (Seen.Wants("farming.chipper-chips", this)) Seen.Note("farming.chipper-chips", this, null, EngineFitted ? "engine" : "electric");
    }

    public const string EngineGrant = "ChipperEngine";
    public const string FeedRollersGrant = "ChipperFeedRollers";
    const int WorkingWindowTicks = 300;

    CompPowerTrader? power;
    CompPhobosChipperFuel? fuel;
    CompPhobosBuildingUpgrades? upgrades;
    CompBreakdownable? breakdown;
    CompFlickable? flick;
    CompPhobosLoud? loud;
    CompPhobosMachine? machine;
    int lastWorkTick = -99999, lastBiteTick = -99999;
    readonly SustainedSound running = new();

    PhobosChipperExtension Figures => def.GetModExtension<PhobosChipperExtension>() ?? Fallback;
    static readonly PhobosChipperExtension Fallback = new();

    public bool EngineFitted => upgrades?.Grants(EngineGrant) == true;
    public bool FeedRollersFitted => upgrades?.Grants(FeedRollersGrant) == true;
    bool Broken => breakdown?.BrokenDown == true;
    bool SwitchedOn => flick == null || flick.SwitchIsOn;

    /// <summary>Whether something turns its drum now: the engine while it has fuel, or else the motor while the power is on.</summary>
    public bool Driven => SwitchedOn && !Broken && (EngineFitted ? fuel is { HasFuel: true } : power is { PowerOn: true });

    /// <summary>Whether it has bitten wood in the last few seconds, by a colonist's hand or its rollers.</summary>
    public bool WorkingNow => Find.TickManager.TicksGame - lastWorkTick <= WorkingWindowTicks;

    bool IBillGiver.CurrentlyUsableForBills() => Driven;

    // Fuel is fetched by the bill work giver (WorkGiver_PhobosChipperBills) before a bill starts, as for any fuelled table.
    bool IBillGiver.UsableForBillsAfterFueling() => SwitchedOn && !Broken && (EngineFitted || power is { PowerOn: true });

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        power = GetComp<CompPowerTrader>();
        fuel = GetComp<CompPhobosChipperFuel>();
        upgrades = GetComp<CompPhobosBuildingUpgrades>();
        breakdown = GetComp<CompBreakdownable>();
        flick = GetComp<CompFlickable>();
        loud = GetComp<CompPhobosLoud>();
        machine = GetComp<CompPhobosMachine>();
        fuel?.Sync(dropLeftover: false);
        SyncPower();
    }

    protected override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) SyncPower();
    }

    /// <summary>
    /// What the motor draws: its working figure while it bites, a little at rest, and nothing with the engine fitted. An engine-driven chipper away from the wires
    /// counts as powered, so the game's "needs power" mark stays off it; nothing else ever sets an unwired building's power.
    /// </summary>
    void SyncPower()
    {
        if (power == null) return;
        float wanted = EngineFitted ? 0f : -(WorkingNow ? power.Props.PowerConsumption : Figures.idleWatts);
        if (power.PowerOutput != wanted) power.PowerOutput = wanted;
        if (power.PowerNet != null) return;
        bool on = EngineFitted && SwitchedOn && !Broken;
        if (power.PowerOn != on) power.PowerOn = on;
    }

    public override void UsedThisTick()
    {
        // The game's own only burns the fuel; the engine's fuel burns only while the engine is fitted.
        if (EngineFitted) fuel?.Notify_UsedThisTick();
        int now = Find.TickManager.TicksGame;
        Working(now);
        // Farming 0.16.0: a tick of a colonist's work wears the blades (the shared machine model).
        machine?.Worked();
        if (now - lastBiteTick >= Figures.biteEveryTicks)
        {
            lastBiteTick = now;
            Figures.biteSound?.PlayOneShot(new TargetInfo(Position, Map));
            Chips();
        }
    }

    void Working(int now)
    {
        bool starting = !WorkingNow;
        lastWorkTick = now;
        if (starting)
        {
            running.Set(Figures.workingSound, true, this);
            SyncPower();
            Seen.Note("farming.chipper-runs", this, null, EngineFitted ? "engine" : "electric");
        }
        loud?.Running();
    }

    public override void TickRare()
    {
        base.TickRare();
        if (FeedRollersFitted && Driven && !WorkingNow) Roll();
        if (!WorkingNow) running.End();
        SyncPower();
    }

    // ---- The feed rollers ----

    /// <summary>The cell the chips fall on from the chute, top right facing north; it turns with the chipper as its work spot does (Farming 0.16.2).</summary>
    IntVec3 ChuteCell => Position + ChuteOffset.RotatedBy(Rotation);

    static readonly IntVec3 ChuteOffset = new(1, 0, 2);

    IEnumerable<Building> Hoppers()
    {
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(this))
        {
            if (cell.InBounds(Map) && cell.GetEdifice(Map) is { def.building.isHopper: true } hopper) yield return hopper;
        }
    }

    /// <summary>Pulls logs from the hoppers beside it, and drops their chips from the chute. It stands back while a colonist feeds it by hand.</summary>
    void Roll()
    {
        if (Figures.rollerRecipe is not { products.Count: > 0 } recipe) return;
        // Farming 0.16.0: dull blades pull fewer logs through, as they slow a colonist's work (the machine's work speed).
        int left = Mathf.Max(1, Mathf.RoundToInt(Figures.rollerLogsPerLook * (machine?.WorkSpeedFactor ?? 1f))), taken = 0;
        foreach (Building hopper in Hoppers())
        {
            int spent = Stacks.Spend(hopper.Position.GetThingList(Map).Where(thing => thing.def.category == ThingCategory.Item && recipe.fixedIngredientFilter.Allows(thing)), left);
            left -= spent;
            taken += spent;
            if (left <= 0) break;
        }
        if (taken == 0) return;
        ThingDefCountClass product = recipe.products[0];
        int per = Mathf.Max(1, Mathf.RoundToInt(recipe.ingredients.FirstOrDefault()?.GetBaseCount() ?? 1f));
        int made = Mathf.Max(1, Mathf.RoundToInt((float)taken * product.count / per));
        Thing chips = ThingMaker.MakeThing(product.thingDef);
        chips.stackCount = made;
        GenPlace.TryPlaceThing(chips, ChuteCell.InBounds(Map) ? ChuteCell : Position, Map, ThingPlaceMode.Near);
        if (EngineFitted) fuel?.ConsumeFuel(fuel.Props.fuelConsumptionRate / GenDate.TicksPerDay * GenTicks.TickRareInterval);
        Working(Find.TickManager.TicksGame);
        machine?.Worked(GenTicks.TickRareInterval);
        Figures.biteSound?.PlayOneShot(new TargetInfo(Position, Map));
        Chips();
        if (Seen.Wants("farming.chipper-rolls", this))
            Seen.Note("farming.chipper-rolls", this, $"{taken} logs to {made} {product.thingDef.label}", EngineFitted ? "engine" : "electric",
                new[] { new KeyValuePair<string, double>("logs", taken), new KeyValuePair<string, double>("chips", made) });
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        var lines = new List<string>();
        if (!text.NullOrEmpty()) lines.Add(text);
        lines.Add((EngineFitted ? "PhobosFarming_ChipperByEngine" : "PhobosFarming_ChipperByMotor").Translate().Resolve());
        if (FeedRollersFitted && !Hoppers().Any()) lines.Add("PhobosFarming_ChipperNoHopper".Translate().Resolve());
        return string.Join("\n", lines);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        running.End();
        base.DeSpawn(mode);
    }
}

/// <summary>
/// A chipper's power comp (Farming 0.14.0): while the engine drives it, it says so in place of the wires' figures, so an engine-driven chipper away from the
/// wires is not reported as cut off.
/// </summary>
public class CompPhobosChipperPower : CompPowerTrader
{
    public override string CompInspectStringExtra() =>
        parent is Building_PhobosChipper { EngineFitted: true } && PowerNet == null ? "" : base.CompInspectStringExtra();
}

/// <summary>
/// The chipper engine's fuel tank (Farming 0.14.0): the game's own fuel comp, which colonists fill as they fill any other, holding fuel only while the engine is
/// fitted. Without it the tank asks for nothing and shows nothing, and an engine taken off gives back what was left in it.
/// </summary>
public class CompPhobosChipperFuel : CompRefuelable
{
    bool Fitted => parent is Building_PhobosChipper { EngineFitted: true };

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) Sync(dropLeftover: true);
    }

    /// <summary>Asks for a full tank while the engine is fitted, and for none without it; an engine taken off leaves its fuel beside the chipper.</summary>
    public void Sync(bool dropLeftover)
    {
        if (Fitted)
        {
            if (TargetFuelLevel < 1f) TargetFuelLevel = Props.fuelCapacity;
            return;
        }
        TargetFuelLevel = 0f;
        if (!dropLeftover || Fuel <= 0f || !parent.Spawned) return;
        int count = Mathf.FloorToInt(Fuel / Props.FuelMultiplierCurrentDifficulty);
        if (Props.fuelFilter.AnyAllowedDef is { } what)
        {
            while (count > 0)
            {
                Thing thing = ThingMaker.MakeThing(what);
                thing.stackCount = Mathf.Min(count, what.stackLimit);
                count -= thing.stackCount;
                GenPlace.TryPlaceThing(thing, parent.Position, parent.Map, ThingPlaceMode.Near);
            }
        }
        ConsumeFuel(Fuel);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra() => Fitted ? base.CompGetGizmosExtra() : Enumerable.Empty<Gizmo>();

    public override void PostDraw()
    {
        if (Fitted) base.PostDraw();
    }

    public override string CompInspectStringExtra() => Fitted ? base.CompInspectStringExtra() : "";
}

/// <summary>
/// The chipper's bills (Farming 0.14.0): the game's own bill work, except that a chipper with no engine is never sent to fetch fuel. The game sends a colonist for
/// fuel whenever a table with a fuel tank has none, and a chipper's tank stays empty while its motor is electric.
/// </summary>
public class WorkGiver_PhobosChipperBills : WorkGiver_DoBill
{
    static readonly Func<WorkGiver_DoBill, Pawn, IBillGiver, bool, Job> StartOrResume =
        AccessTools.MethodDelegate<Func<WorkGiver_DoBill, Pawn, IBillGiver, bool, Job>>(AccessTools.Method("RimWorld.WorkGiver_DoBill:StartOrResumeBillJob"));

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (thing is not Building_PhobosChipper { EngineFitted: false } chipper) return base.JobOnThing(pawn, thing, forced);
        // The game's own checks, in its order, without the fuel.
        IBillGiver giver = chipper;
        if (!ThingIsUsableBillGiver(thing) || !giver.BillStack.AnyShouldDoNow || !giver.UsableForBillsAfterFueling() || !pawn.CanReserve(thing, 1, -1, null, forced)
            || thing.IsBurning()) return null;
        if (thing.def.hasInteractionCell && !pawn.CanReserveSittableOrSpot(thing.InteractionCell, thing, forced)) return null;
        giver.BillStack.RemoveIncompletableBills();
        return StartOrResume(this, pawn, giver, forced);
    }
}

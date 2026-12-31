using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Gases;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What a map's ground has been given to keep, at one place: a substance that never goes away by itself. <b>Saved</b>: never rename its keys.</summary>
public class GroundLoss : IExposable
{
    public IntVec3 cell;
    public string substance = "";
    /// <summary>The first quadrum anything was lost here, counted from the start of the game's calendar, and the grams of each quadrum from then on.</summary>
    public int firstQuadrum;
    public List<float> grams = new();

    public double Total => grams.Sum(static each => (double)each);

    public void Add(int quadrum, double lost)
    {
        if (grams.Count == 0) firstQuadrum = quadrum;
        while (grams.Count <= quadrum - firstQuadrum) grams.Add(0f);
        grams[Math.Max(0, quadrum - firstQuadrum)] += (float)lost;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref cell, "cell");
        Scribe_Values.Look(ref substance, "substance", "");
        Scribe_Values.Look(ref firstQuadrum, "firstQuadrum");
        Scribe_Collections.Look(ref grams, "grams", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) grams ??= new List<float>();
    }
}

/// <summary>
/// The tally of what a map's works lost to its ground (Framework 0.1056.0; docs/development/machines-and-chemistry/cell-hall.md, HM173, HM174 and HM176): by place and by quadrum, kept when the
/// machine is pulled down. It does nothing yet. The ground model, once it is built, starts its plumes from it.
/// </summary>
public class MapComponent_PhobosGroundTally : MapComponent
{
    const int TicksPerQuadrum = GenDate.TicksPerDay * 15;

    List<GroundLoss> losses = new();

    public MapComponent_PhobosGroundTally(Map map) : base(map) { }

    public static MapComponent_PhobosGroundTally? For(Map map) => map.GetComponent<MapComponent_PhobosGroundTally>();

    public void Lose(IntVec3 cell, string substance, double grams)
    {
        if (grams <= 0) return;
        GroundLoss? at = At(cell, substance);
        if (at == null) losses.Add(at = new GroundLoss { cell = cell, substance = substance });
        at.Add(Find.TickManager.TicksAbs / TicksPerQuadrum, grams);
    }

    public GroundLoss? At(IntVec3 cell, string substance) => losses.Find(each => each.cell == cell && each.substance == substance);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref losses, "PhobosGround_losses", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        losses ??= new List<GroundLoss>();
        losses.RemoveAll(static each => each == null);
    }
}

/// <summary>On a hall of mercury cells: what it loses, what its air does, and to whom (Framework 0.1056.0, HM169 to HM173).</summary>
public class CompProperties_PhobosMercuryHall : CompProperties
{
    /// <summary>The device whose chlorine the loss is counted by, and the vessel that must be warm for the air to hold vapour.</summary>
    [NoTranslate] public string device = "stack", vessel = "cells", product = "PhobosMatter_Chlorine";
    /// <summary>The part that is its mercury, and those that keep the mercury in.</summary>
    [NoTranslate] public string pool = "mercury";
    [NoTranslate] public List<string> keptBy = new();
    /// <summary>What it is lost as.</summary>
    [NoTranslate] public string substance = "PhobosMatter_Mercury";
    /// <summary>The kilograms between a full pool and one that works no more, and what soaks away when a hall is destroyed.</summary>
    public float poolKilograms = 2f, spillKilograms = 10f;
    /// <summary>What it gives whoever stands by it, how much an hour, and how near.</summary>
    public HediffDef? gives;
    public float perHour = 0.01f;
    public int reach = 2;

    public CompProperties_PhobosMercuryHall() => compClass = typeof(CompPhobosMercuryHall);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null) yield return "PhobosMercuryHall: it is on a building with no plant";
        else if (plant.Device(device) < 0 || plant.Vessel(vessel) < 0 || plant.Part(pool) < 0 || !plant.substances.Contains(product) || keptBy.Count == 0 || keptBy.Exists(part => plant.Part(part) < 0))
            yield return "PhobosMercuryHall: its device, vessel, product, pool or keptBy is not the plant's";
        if (gives == null || poolKilograms <= 0f || perHour < 0f) yield return "PhobosMercuryHall: it gives no condition, or holds no mercury";
    }
}

/// <summary>
/// Counts a mercury hall's loss into the map's tally and takes it out of its pool, and gives whoever stands by the cells what they breathe.
/// <para>Cost: one look every 250 ticks for each hall: the people on its map, and a line of sight for those within two cells.</para>
/// </summary>
public sealed class CompPhobosMercuryHall : ThingComp, ISteadyLook, IPlantHarmsWorkers
{
    /// <summary>Cells colder than this give the air next to nothing, °C.</summary>
    const double ColdBelow = 30;

    int lookedTick = -1;
    float todayGrams, yesterdayGrams;
    int day = -1;

    CompProperties_PhobosMercuryHall Props => (CompProperties_PhobosMercuryHall)props;
    CompPhobosPlant? Plant => parent.GetComp<CompPhobosPlant>();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!respawningAfterLoad || lookedTick < 0) lookedTick = Find.TickManager.TicksGame;
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        // Broken open, not taken down: a good part of what lies in the cells is never found again.
        if (mode == DestroyMode.KillFinalize) MapComponent_PhobosGroundTally.For(map)?.Lose(parent.Position, Props.substance, Props.spillKilograms * 1000);
        base.PostDeSpawn(map, mode);
    }

    /// <summary>How well the parts that keep the mercury in are kept, 0 to 1.</summary>
    double Kept(PlantRun run) => Props.keptBy.Average(part => run.HealthOf(run.Spec.Part(part)));

    public void SteadyLook()
    {
        int now = Find.TickManager.TicksGame;
        double hours = (now - lookedTick) / (double)GenDate.TicksPerHour;
        lookedTick = now;
        if (hours <= 0 || !parent.Spawned || Plant?.Run is not { } run) return;
        double chlorine = PlantReading.FlowPerDay(run, run.Spec.Device(Props.device), run.SubstanceOf(Props.product)) * hours / 24;
        double grams = MercuryRule.GramsLost(chlorine, Kept(run));
        if (day != GenDate.DaysPassed) (yesterdayGrams, todayGrams, day) = (day == GenDate.DaysPassed - 1 ? todayGrams : 0f, 0f, GenDate.DaysPassed);
        if (grams > 0)
        {
            todayGrams += (float)grams;
            int pool = run.Spec.Part(Props.pool);
            run.SetHealth(pool, Math.Max(0, run.HealthOf(pool) - grams / (Props.poolKilograms * 1000)));
            MapComponent_PhobosGroundTally.For(parent.Map)?.Lose(parent.Position, Props.substance, grams);
            if (Seen.Wants("chemistry.mercury-lost", parent))
                Seen.Note("chemistry.mercury-lost", parent, null, null, new[] { new KeyValuePair<string, double>("gramsPerTonne", MercuryRule.GramsPerTonne(Kept(run))), new KeyValuePair<string, double>("grams", grams) });
        }
        if (PlantSpec.Celsius(run.VesselOf(Props.vessel).Kelvin) >= ColdBelow) Breathe(hours, chlorine > 0);
    }

    void Breathe(double hours, bool working)
    {
        CellRect hall = parent.OccupiedRect();
        IReadOnlyList<Pawn> people = parent.Map.mapPawns.AllPawnsSpawned;
        for (int i = people.Count - 1; i >= 0; i--)
        {
            Pawn pawn = people[i];
            if (!hall.ExpandedBy(Props.reach).Contains(pawn.Position) || !pawn.RaceProps.IsFlesh || pawn.IsMutant && !pawn.mutant.Def.breathesAir) continue;
            if (!GenSight.LineOfSight(pawn.Position, hall.ClosestCellTo(pawn.Position), parent.Map, CellRect.SingleCell(pawn.Position), hall)) continue;
            // An ordinary mask lets mercury's vapour through; a sealed helmet does not.
            double adds = MercuryRule.Adds(Props.perHour, hours, working, MaskFactor.Unfiltered(pawn), pawn.GetStatValue(StatDefOf.ToxicResistance));
            if (adds <= 0) continue;
            Hediff had = pawn.health.GetOrAddHediff(Props.gives);
            float before = had.Severity;
            had.Severity += (float)adds;
            Told(pawn, before, had.Severity);
        }
    }

    void Told(Pawn pawn, float before, float now)
    {
        foreach ((float at, string how) in new[] { (MercuryRule.Tremor, "tremor"), (MercuryRule.Shakes, "shakes"), (MercuryRule.Severe, "severe") })
        {
            if (before >= at || now < at) continue;
            if (Seen.Wants("chemistry.mercury-ill", pawn, how)) Seen.Note("chemistry.mercury-ill", pawn, pawn.LabelShort, how, new[] { new KeyValuePair<string, double>("severity", now) });
            if (PawnUtility.ShouldSendNotificationAbout(pawn) || pawn.IsPrisonerOfColony)
                Messages.Message(("PhobosMercury_" + how).Translate(pawn.LabelShortCap.Named("NAME"), parent.LabelShort.Named("HALL")), pawn, MessageTypeDefOf.NegativeHealthEvent);
        }
    }

    public string? StateOf(Pawn pawn) => pawn.health.hediffSet.GetFirstHediffOfDef(Props.gives)?.CurStage?.label;
    public bool ShowsOn(Pawn pawn) => pawn.health.hediffSet.GetFirstHediffOfDef(Props.gives) is { } had && had.Severity >= MercuryRule.Tremor;

    public override string CompInspectStringExtra()
    {
        double all = parent.Spawned ? MapComponent_PhobosGroundTally.For(parent.Map)?.At(parent.Position, Props.substance)?.Total ?? 0 : 0;
        return "PhobosMercury_Lost".Translate(((float)all).ToString(all < 1000 ? "0" : "#,0").Named("ALL"), yesterdayGrams.ToString("0.#").Named("YESTERDAY")).Resolve();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosMercury_looked", -1);
        Scribe_Values.Look(ref todayGrams, "PhobosMercury_today");
        Scribe_Values.Look(ref yesterdayGrams, "PhobosMercury_yesterday");
        Scribe_Values.Look(ref day, "PhobosMercury_day", -1);
    }
}

/// <summary>A hall of mercury cells is on the build menu only while the player's setting lets it be (HM175). One that stands already goes on.</summary>
public class PlaceWorker_PhobosMercuryCells : PlaceWorker
{
    public override bool IsBuildDesignatorVisible(BuildableDef def) => FrameworkMod.Settings.mercuryCellsMayBeBuilt;
}

/// <summary>On the condition mercury gives: tells how long it takes to go, away from the cells.</summary>
public class HediffCompProperties_PhobosMercury : HediffCompProperties
{
    public float clearsPerDay = 0.005f;
    public HediffCompProperties_PhobosMercury() => compClass = typeof(HediffComp_PhobosMercury);
}

public class HediffComp_PhobosMercury : HediffComp
{
    public override string? CompTipStringExtra =>
        "PhobosMercury_Clears".Translate(Mathf.Max(1, MercuryRule.DaysToClear(parent.Severity, ((HediffCompProperties_PhobosMercury)props).clearsPerDay)).Named("DAYS")).Resolve();
}

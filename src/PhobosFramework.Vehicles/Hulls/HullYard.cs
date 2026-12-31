using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

// A hull's last stages and her sea trials (Framework 0.933.0; YD5's stage 5 and YD9 of docs/development/strategic-submarine-yard.md, slices
// sub-yd-s3.2 and sub-yd-s3.3). Her frame gives way to her vehicle once her fixed pieces stand (YD6), and what is left of her build is worked round
// the vehicle, lying in the drained dock, by the same builders' jobs. The dock holds its flooding until that work stands (the owner's card
// yd-flood-before-machinery). Afloat she is fitting out, until her trials are done; then she is in commission.
// Nothing here names a submarine. A hull that was never on a yard's blocks (a boat of another faction's, one in a save made before this, one a
// developer spawned) is complete and in commission from the start: only the frame's own maker (StagedVehicles) starts her build.

/// <summary>Where a hull stands between her blocks and her first patrol.</summary>
public enum HullStanding
{
    /// <summary>Her last stages are still being worked, in the dock.</summary>
    Building,
    /// <summary>Built, and fitting out until her sea trials are done.</summary>
    FittingOut,
    InCommission,
    /// <summary>In the dock for her long overhaul (Framework 0.935.0, YD21).</summary>
    Overhaul,
}

/// <summary>The stages of a hull's build that are worked round her once she is a vehicle, and what her sea trials ask. Every figure is authored [A].</summary>
public class CompProperties_PhobosHullYard : VehicleCompProperties, IPhobosStages
{
    public List<PhobosMapStage> stages = new();
    IReadOnlyList<PhobosMapStage> IPhobosStages.BuildStages => stages;
    /// <summary>How many stages stood before these, on her frame: for the player's count. Left out, they are counted from her frame at start-up (DockContract).</summary>
    public int stagesBefore;
    /// <summary>One builder for each this many cells of her length, and never more than <see cref="mostHands"/> at once (YD7).</summary>
    public int cellsPerHand = 4, mostHands = 12;
    /// <summary>The pace the owning mod's setting sets; written there, read here, as her frame's is.</summary>
    public float workScale = 1f;
    /// <summary>The hours sealed below with her plant and air plant running that her trials ask for; 0 for a class with no trials, as a ship that cannot dive must have.</summary>
    public float trialSealedHours = SeaTrialRule.SealedHours;
    /// <summary>The tale her commissioning leaves, told by whoever commands her; none by default.</summary>
    public TaleDef? commissionedTale;

    // ---- Keeping her (Framework 0.935.0, YD17 to YD23) ----

    /// <summary>The stages of her long overhaul in the dock; none for a class that has none.</summary>
    public List<PhobosMapStage> overhaul = new();
    /// <summary>The reading her dives tire, and how many dives to her test depth bring it to its end.</summary>
    public string? fatigueQuantity;
    public float fatigueCycles = 25f;
    /// <summary>Whether her dives tire her; the owning mod's setting writes it here, as it does the pace of her stages.</summary>
    public bool divesTire = true;
    /// <summary>The reading her days at sea age, and how many bring it to its end: for a boat other people keep, whose age is worked out.</summary>
    public string? ageQuantity;
    public float ageSeaDays = 240f;
    /// <summary>The days at sea that wear out a system of a boat other people keep.</summary>
    public float keptWearsOutDays = 60f;
    /// <summary>How long at sea counts as a patrol to come home from, and as a long one.</summary>
    public float patrolHours = 72f, longPatrolHours = 360f;
    /// <summary>The memory everyone aboard keeps of coming home; its second stage is for a long patrol. None by default.</summary>
    public ThoughtDef? homeThought;

    public CompProperties_PhobosHullYard() => compClass = typeof(CompPhobosHullYard);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (stages.Count > 0)
            foreach (string error in Phobos.Framework.WorldMap.SiteStage.Errors(stages.Cast<Phobos.Framework.WorldMap.SiteStage>().ToList())) yield return error;
        if (overhaul.Count > 0)
            foreach (string error in Phobos.Framework.WorldMap.SiteStage.Errors(overhaul.Cast<Phobos.Framework.WorldMap.SiteStage>().ToList())) yield return "overhaul: " + error;
        if (trialSealedHours > 0f && parentDef.GetCompProperties<CompProperties_PhobosSubmersible>() == null) 
            yield return "its sea trials ask for hours sealed below, and it cannot dive: write <trialSealedHours>0</trialSealedHours>";
    }
}

/// <summary>A hull's unfinished stages and her trials. Every default is a finished hull in commission, so an older save's boat stays as she was.</summary>
public partial class CompPhobosHullYard : VehicleComp, IPhobosNoticedWork, IBuildingWorkHands
{
    bool building, trials;
    int begun = -1; // the tick her frame was laid down; none in an older save
    List<int> rungsReached = new();
    float sealedHours;
    bool budgetsHeld;
    Floating floating = Floating.NotKept;
    readonly StagedWork work;

    public CompPhobosHullYard()
    {
        work = new StagedWork(() => Props.stages, () => Props.workScale, () => Props.stagesBefore);
        overhaul = new StagedWork(() => Props.overhaul, () => Props.workScale);
    }

    public CompProperties_PhobosHullYard Props => (CompProperties_PhobosHullYard)props;
    public StagedWork StageWork => Current;
    public HullStanding Standing => building ? HullStanding.Building : overhauling ? HullStanding.Overhaul : trials ? HullStanding.FittingOut : HullStanding.InCommission;
    public float SealedHours => sealedHours;
    public bool BudgetsHeld => budgetsHeld;
    public IReadOnlyList<int> RungsReached => rungsReached;

    // ---- Whether she has ever floated (Framework 0.1052.0; slice dl-s4, DL23 of docs/development/boats-and-submarines/dock-looks.md) ----

    /// <summary>Whether a hull built in a dock has been afloat; what a save made before this was kept does not say.</summary>
    enum Floating
    {
        NotKept,
        Never,
        Yes,
    }

    /// <summary>
    /// Whether she has ever been afloat. A hull of an older save is held never to have been while she is being built, and while she lies in a drained dock with none of her trials
    /// begun: one that had been out and came back before her first dive is asked about once more, which costs nothing.
    /// </summary>
    public bool HasFloated => floating switch
    {
        Floating.Yes => true,
        Floating.Never => false,
        _ => !(building || (trials && rungsReached.Count == 0 && sealedHours <= 0f && HullYards.InDryDock(Vehicle))),
    };

    /// <summary>Those who built her, by their numbers (<see cref="Phobos.Framework.Identity.Persons.Of"/>), until she first floats; none of those who worked at her before that was kept.</summary>
    public IReadOnlyList<int> Builders => work.Builders;

    /// <summary>The water has her for the first time.</summary>
    internal void Floats() => floating = Floating.Yes;

    /// <summary>She has just come off her blocks as a vehicle: her last stages wait, and her trials after them.</summary>
    internal void Begin()
    {
        building = Props.stages.Count > 0;
        trials = Props.trialSealedHours > 0f;
        floating = Floating.Never;
        work.Restart();
        rungsReached.Clear();
        sealedHours = 0f;
        budgetsHeld = false;
    }

    // ---- Her stages, as the builders' jobs see them ----

    ThingWithComps IBuildingWork.Building => parent;
    // As others see her (Framework 0.937.0, YD29): her long overhaul is no secret worth telling, her building is.
    public bool BeingBuilt => building;
    public int StagesStanding => work.NumberDone;
    public List<(ThingDef What, int Count)> StillWanted() => building ? work.StillWanted() : new List<(ThingDef, int)>();
    public int BegunTick => begun;
    public void CarriesOn(int begunTick) => begun = begunTick;
    public void CarriesOnTheOtherWay() => work.GoTheOtherWay();
    public void BuiltBefore(IReadOnlyList<int> builders) => work.WorkedBefore(builders);
    public int Hands => ManyHandsRule.ByLength(Mathf.Max(parent.def.size.x, parent.def.size.z), Props.cellsPerHand, Props.mostHands);
    public List<(ThingDef what, int count)> Missing() => AtWork ? Current.Missing() : new List<(ThingDef, int)>();
    public bool ReadyForWork => AtWork && parent.Spawned && Current.Ready;
    public int SkillNeeded => Current.SkillNeeded;
    public float Progress => Current.Share;
    public void Brought(ThingDef what, int count) => Current.Brought(what, count);

    public bool Work(Pawn pawn, float amount)
    {
        if (!AtWork) return true;
        // She is drawn as a vehicle by now, so no ring of hers grows here: only the welding shows (Framework 0.1051.0).
        if (building) work.WorkedBy(pawn);
        if (Current.Stage is { welded: true }) Phobos.Framework.Effects.BuildingFx.Weld(parent, pawn);
        if (!Current.Work(amount)) return false;
        FinishStage();
        return true;
    }

    /// <summary>The stage under way stands. Also the dev button's.</summary>
    public void FinishStage()
    {
        if (overhauling)
        {
            if (overhaul.FinishStage() is not { } renewed) return;
            Messages.Message(overhaul.StoodMessage(Vehicle.LabelShort, renewed, last: false), parent, MessageTypeDefOf.PositiveEvent);
            if (overhaul.AllBuilt) EndOverhaul();
            return;
        }
        if (!building || work.FinishStage() is not { } stage) return;
        if (work.AllBuilt)
        {
            building = false;
            // What no stage used is set down, not lost with the work's own record.
            if (parent.Spawned) BuildingWorks.PutDown(work.TakeBrought(), parent.Position, parent.Map);
        }
        string name = Vehicle.LabelShort;
        NamedArgument vehicle = name.Named("VEHICLE"), last = stage.label.Named("STAGE");
        // A ship with no sea trials is told nothing of them (Framework 0.945.0).
        Messages.Message(building ? work.StoodMessage(name, stage, last: false)
                : trials ? "PhobosHullYard_Built".Translate(vehicle, last).Resolve() : "PhobosHullYard_BuiltNoTrials".Translate(vehicle, last).Resolve(),
            parent, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("vehicles.hull-yard.stage", parent, work.NumberDone.ToString()))
            Seen.Note("vehicles.hull-yard.stage", parent, stage.label, work.NumberDone.ToString(), new[]
                { new KeyValuePair<string, double>("stage", work.NumberDone), new KeyValuePair<string, double>("stages", work.NumberOfAll) });
    }

    /// <summary>
    /// A hit on her while her last stages are worked (Framework 0.946.0; YD10): it takes work off the stage under way, as it did on her frame, and none of
    /// her own parts, so what is built stays built and a half-built hull is never wrecked. True when the hit was taken here. One that does no harm by itself
    /// (an EMP, foam on a fire) is left to Vehicle Framework.
    /// </summary>
    internal bool TakesHit(DamageInfo dinfo)
    {
        if (!building || dinfo.Def is not { harmsHealth: true } || dinfo.Amount <= 0f) return false;
        float lost = work.Hit(dinfo.Amount);
        if (lost <= 0f) return true;
        work.TellHit(parent, lost);
        if (Seen.Wants("vehicles.hull-yard.hit", parent))
            Seen.Note("vehicles.hull-yard.hit", parent, work.Stage?.label, values: new[]
                { new KeyValuePair<string, double>("damage", dinfo.Amount), new KeyValuePair<string, double>("lost", lost), new KeyValuePair<string, double>("left", work.Share) });
        return true;
    }

    // ---- Her trials ----

    /// <summary>Whether any of her trials is still to be done and she is in a state to do it.</summary>
    public bool OnTrials => trials && !building;

    /// <summary>She lies at a rung of her ladder: that much of her trials is done.</summary>
    internal void Reached(int rung)
    {
        if (!OnTrials || rung <= 0 || rungsReached.Contains(rung)) return;
        rungsReached.Add(rung);
        if (Seen.Wants("vehicles.hull-yard.trial-depth", parent, rung.ToString()))
            Seen.Note("vehicles.hull-yard.trial-depth", parent, null, rung.ToString(), new[] { new KeyValuePair<string, double>("rung", rung) });
        TrySettle();
    }

    /// <summary>The time since the last look at her below, asked as her dive is brought up to date, on a map or in a caravan.</summary>
    internal void Look(CompPhobosSubmersible sub, float hours)
    {
        LookAtPatrol(hours);
        if (!OnTrials) return;
        if (!sub.MovingRungs) Reached(sub.Rung);
        if (!OnTrials) return;
        TrialLook look = HullYards.Read(Vehicle, sub);
        float before = sealedHours;
        sealedHours = SeaTrialRule.HoursAfter(sealedHours, hours, look, Props.trialSealedHours);
        if (sealedHours >= Props.trialSealedHours && before < Props.trialSealedHours && Seen.Wants("vehicles.hull-yard.trial-sealed", parent))
            Seen.Note("vehicles.hull-yard.trial-sealed", parent, null, null, new[] { new KeyValuePair<string, double>("hours", sealedHours) });
        if (!budgetsHeld && SeaTrialRule.BudgetsHold(look))
        {
            budgetsHeld = true;
            Seen.Note("vehicles.hull-yard.trial-budgets", parent);
        }
        TrySettle();
    }

    void TrySettle()
    {
        if (!OnTrials || Submersibles.CompOf(Vehicle) is not { } sub) return;
        if (SeaTrialRule.Done(sub.RungCount, rungsReached, sealedHours, budgetsHeld, Props.trialSealedHours)) Commission();
    }

    /// <summary>Her trials are done: she is in commission, by letter and by the tale the colony's paper prints. Also the dev button's.</summary>
    public void Commission()
    {
        if (!trials) return;
        trials = false;
        if (Vehicle.Faction == Faction.OfPlayer)
        {
            NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
            VehicleCaravan? caravan = Vehicle.Spawned ? null : Vehicle.GetVehicleCaravan();
            Find.LetterStack.ReceiveLetter("PhobosHullYard_CommissionedLabel".Translate(name), "PhobosHullYard_CommissionedText".Translate(name, Vehicle.def.label.Named("KIND")),
                LetterDefOf.PositiveEvent, caravan != null ? new LookTargets(caravan) : new LookTargets(Vehicle));
            Pawn? teller = Vehicle.AllPawnsAboard.Concat(HullRooms.Of(Vehicle) is { } rooms ? HullRooms.People(rooms).Select(static p => p.Pawn) : Enumerable.Empty<Pawn>())
                .FirstOrDefault(static pawn => pawn.IsColonist);
            if (Props.commissionedTale is { } tale && teller != null) TaleRecorder.RecordTale(tale, teller);
        }
        Seen.Note("vehicles.hull-yard.commissioned", parent);
        VehicleSystemsMod.Logger.Debug($"{Vehicle.LabelShort} is in commission.");
        HullYards.TellCommissioned(Vehicle);
    }

    // ---- Being on the map, and saved ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (Props.stages.Count > 0 || Props.overhaul.Count > 0) MapRegistry<IBuildingWork>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<IBuildingWork>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // Lost or broken up: what others knew of her building goes with her (Framework 0.937.0). A boat that only leaves the map is never destroyed.
        NoticedWorks.Gone(parent);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref building, "PhobosHullYard_Building");
        Scribe_Values.Look(ref trials, "PhobosHullYard_Trials");
        Scribe_Values.Look(ref floating, "PhobosHullYard_Floated", Floating.NotKept);
        if (Scribe.mode != LoadSaveMode.Saving || floating != Floating.Yes) work.ExposeBuilders("PhobosHullYard");
        if (Scribe.mode != LoadSaveMode.Saving || building)
        {
            work.Expose("PhobosHullYard");
            Scribe_Values.Look(ref begun, "PhobosHullYard_Begun", -1);
        }
        if (Scribe.mode != LoadSaveMode.Saving || trials)
        {
            Scribe_Collections.Look(ref rungsReached, "PhobosHullYard_Rungs", LookMode.Value);
            Scribe_Values.Look(ref sealedHours, "PhobosHullYard_SealedHours");
            Scribe_Values.Look(ref budgetsHeld, "PhobosHullYard_BudgetsHeld");
        }
        ExposeUpkeep();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        rungsReached ??= new List<int>();
        // A Def that lost her last stages leaves nothing to build.
        if (building && work.AllBuilt) building = false;
    }

    // ---- What the player sees ----

    /// <summary>Why she will not move now: an unfinished hull has no motors.</summary>
    public string? MoveRefusal => building ? "PhobosHullYard_RefuseMove".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
        : overhauling ? "PhobosHullYard_OverhaulUnderWay".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    public override AcceptanceReport CanMove(FloatMenuContext context) => MoveRefusal is { } refused ? refused : base.CanMove(context);

    public override string CompInspectStringExtra() => string.Join("\n", Lines());

    /// <summary>Her last stages, or what her trials still want; nothing once she is in commission.</summary>
    public IEnumerable<string> Lines()
    {
        if (AtWork)
        {
            if (overhauling) yield return "PhobosHullYard_InOverhaul".Translate().Resolve();
            foreach (string line in Current.InspectLines(Hands)) yield return line;
            if (building && NoticedWorks.InspectLine(parent) is { } known) yield return known;
            yield break;
        }
        if (!trials || Vehicle.Faction != Faction.OfPlayer || Submersibles.CompOf(Vehicle) is not { } sub) yield break;
        var left = new List<string>();
        List<int> rungs = SeaTrialRule.RungsLeft(sub.RungCount, rungsReached);
        if (rungs.Count > 0) left.Add("PhobosHullYard_TrialDepths".Translate(rungs.Select(sub.RungLabel).ToCommaList(useAnd: true).Named("DEPTHS")).Resolve());
        if (sealedHours < Props.trialSealedHours)
            left.Add("PhobosHullYard_TrialSealed".Translate(sealedHours.ToString("0.#").Named("DONE"), Props.trialSealedHours.ToString("0.#").Named("ALL")).Resolve());
        if (!budgetsHeld) left.Add("PhobosHullYard_TrialBudgets".Translate().Resolve());
        yield return "PhobosHullYard_FittingOut".Translate().Resolve();
        foreach (string line in left) yield return "  - " + line;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (building && work.WayButton(parent) is { } way) yield return way;
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (AtWork) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = FinishStage };
        else if (trials) yield return new Command_Action { defaultLabel = "DEV: Finish her trials", action = Commission };
        if (Systems != null) yield return new Command_Action { defaultLabel = "DEV: A month's patrol", action = DevPatrol };
    }
}

/// <summary>What the rest of the game asks of a hull's standing.</summary>
public static class HullYards
{
    /// <summary>A hull has finished her trials: for whatever counts boats in commission.</summary>
    public static event Action<VehiclePawn>? Commissioned;

    internal static void TellCommissioned(VehiclePawn vehicle) => Commissioned?.Invoke(vehicle);

    public static CompPhobosHullYard? Of(Thing? thing) => (thing as ThingWithComps)?.GetComp<CompPhobosHullYard>();

    /// <summary>Where she stands: in commission, for any hull with no yard work of ours.</summary>
    public static HullStanding Standing(VehiclePawn vehicle) => Of(vehicle)?.Standing ?? HullStanding.InCommission;

    /// <summary>Whether she is at sea: in a caravan, or on a map under the surface or under way.</summary>
    public static bool AtSea(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned) return vehicle.GetVehicleCaravan() != null;
        return Submersibles.CompOf(vehicle) is { } sub ? sub.Down || sub.UnderWay : vehicle.vehiclePather is { Moving: true };
    }

    /// <summary>Whether there is water under her: true anywhere but on dry ground, such as a drained dock's floor.</summary>
    public static bool InWater(VehiclePawn vehicle) => !vehicle.Spawned || vehicle.Position.GetTerrain(vehicle.Map).IsWater;

    /// <summary>Whether she stands in a dry dock with the water out, where what lies below her waterline can be worked on.</summary>
    public static bool InDryDock(VehiclePawn vehicle) => vehicle.Spawned && !InWater(vehicle) && HullRooms.InDock(vehicle);

    public static bool InCommission(VehiclePawn vehicle) => Standing(vehicle) == HullStanding.InCommission;

    /// <summary>What her trials read of her now, from her rooms' last census: her plant (open rooms and shut), her air and her five budgets.</summary>
    internal static TrialLook Read(VehiclePawn vehicle, CompPhobosSubmersible sub)
    {
        int rung = sub.MovingRungs ? -1 : sub.Rung;
        if (rung <= 0 || HullRooms.Of(vehicle) is not { Budgets: { } budgets } rooms) return new TrialLook(rung, false, false, false, false, false);
        double plant = HullReserves.PlantNow(rooms, sub);
        return new TrialLook(rung,
            PlantRuns: plant > 0,
            AirServes: budgets.Breathers <= budgets.AirServesPeople,
            WeightAndLevel: budgets.Dive is HullDive.Free or HullDive.Slow,
            PowerCovers: budgets.PowerDrawnWatts <= Math.Max(budgets.PowerMadeWatts, plant),
            CoolingHolds: budgets.CoolingShare <= 1 && budgets.PlantHeldShare >= 1);
    }
}

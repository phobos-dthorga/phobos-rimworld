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
}

/// <summary>The stages of a hull's build that are worked round her once she is a vehicle, and what her sea trials ask. Every figure is authored [A].</summary>
public class CompProperties_PhobosHullYard : VehicleCompProperties, IPhobosStages
{
    public List<PhobosMapStage> stages = new();
    IReadOnlyList<PhobosMapStage> IPhobosStages.BuildStages => stages;
    /// <summary>How many stages stood before these, on her frame: for the player's count.</summary>
    public int stagesBefore;
    /// <summary>One builder for each this many cells of her length, and never more than <see cref="mostHands"/> at once (YD7).</summary>
    public int cellsPerHand = 4, mostHands = 12;
    /// <summary>The pace the owning mod's setting sets; written there, read here, as her frame's is.</summary>
    public float workScale = 1f;
    /// <summary>The hours sealed below with her plant and air plant running that her trials ask for; 0 for a class with no trials.</summary>
    public float trialSealedHours = SeaTrialRule.SealedHours;
    /// <summary>The tale her commissioning leaves, told by whoever commands her; none by default.</summary>
    public TaleDef? commissionedTale;

    public CompProperties_PhobosHullYard() => compClass = typeof(CompPhobosHullYard);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (stages.Count > 0)
            foreach (string error in Phobos.Framework.WorldMap.SiteStage.Errors(stages.Cast<Phobos.Framework.WorldMap.SiteStage>().ToList())) yield return error;
        if (trialSealedHours > 0f && parentDef.GetCompProperties<CompProperties_PhobosSubmersible>() == null) yield return "sea trials need CompProperties_PhobosSubmersible";
    }
}

/// <summary>A hull's unfinished stages and her trials. Every default is a finished hull in commission, so an older save's boat stays as she was.</summary>
public class CompPhobosHullYard : VehicleComp, IBuildingWork, IBuildingWorkHands
{
    bool building, trials;
    List<int> rungsReached = new();
    float sealedHours;
    bool budgetsHeld;
    readonly StagedWork work;

    public CompPhobosHullYard() => work = new StagedWork(() => Props.stages, () => Props.workScale, () => Props.stagesBefore);

    public CompProperties_PhobosHullYard Props => (CompProperties_PhobosHullYard)props;
    public StagedWork StageWork => work;
    public HullStanding Standing => building ? HullStanding.Building : trials ? HullStanding.FittingOut : HullStanding.InCommission;
    public float SealedHours => sealedHours;
    public bool BudgetsHeld => budgetsHeld;
    public IReadOnlyList<int> RungsReached => rungsReached;

    /// <summary>She has just come off her blocks as a vehicle: her last stages wait, and her trials after them.</summary>
    internal void Begin()
    {
        building = Props.stages.Count > 0;
        trials = Props.trialSealedHours > 0f;
        work.Restart();
        rungsReached.Clear();
        sealedHours = 0f;
        budgetsHeld = false;
    }

    // ---- Her stages, as the builders' jobs see them ----

    ThingWithComps IBuildingWork.Building => parent;
    public int Hands => ManyHandsRule.ByLength(Mathf.Max(parent.def.size.x, parent.def.size.z), Props.cellsPerHand, Props.mostHands);
    public List<(ThingDef what, int count)> Missing() => building ? work.Missing() : new List<(ThingDef, int)>();
    public bool ReadyForWork => building && parent.Spawned && work.Ready;
    public int SkillNeeded => work.SkillNeeded;
    public float Progress => work.Share;
    public void Brought(ThingDef what, int count) => work.Brought(what, count);

    public bool Work(Pawn pawn, float amount)
    {
        if (!building) return true;
        if (!work.Work(amount)) return false;
        FinishStage();
        return true;
    }

    /// <summary>The stage under way stands. Also the dev button's.</summary>
    public void FinishStage()
    {
        if (!building || work.FinishStage() is not { } stage) return;
        if (work.AllBuilt)
        {
            building = false;
            // What no stage used is set down, not lost with the work's own record.
            if (parent.Spawned) BuildingWorks.PutDown(work.TakeBrought(), parent.Position, parent.Map);
        }
        string name = Vehicle.LabelShort;
        Messages.Message(building ? work.StoodMessage(name, stage, last: false) : "PhobosHullYard_Built".Translate(name.Named("VEHICLE"), stage.label.Named("STAGE")).Resolve(),
            parent, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("vehicles.hull-yard.stage", parent, work.NumberDone.ToString()))
            Seen.Note("vehicles.hull-yard.stage", parent, stage.label, work.NumberDone.ToString(), new[]
                { new KeyValuePair<string, double>("stage", work.NumberDone), new KeyValuePair<string, double>("stages", work.NumberOfAll) });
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
        if (Props.stages.Count > 0) MapRegistry<IBuildingWork>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<IBuildingWork>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref building, "PhobosHullYard_Building");
        Scribe_Values.Look(ref trials, "PhobosHullYard_Trials");
        if (Scribe.mode != LoadSaveMode.Saving || building) work.Expose("PhobosHullYard");
        if (Scribe.mode != LoadSaveMode.Saving || trials)
        {
            Scribe_Collections.Look(ref rungsReached, "PhobosHullYard_Rungs", LookMode.Value);
            Scribe_Values.Look(ref sealedHours, "PhobosHullYard_SealedHours");
            Scribe_Values.Look(ref budgetsHeld, "PhobosHullYard_BudgetsHeld");
        }
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        rungsReached ??= new List<int>();
        // A Def that lost her last stages leaves nothing to build.
        if (building && work.AllBuilt) building = false;
    }

    // ---- What the player sees ----

    /// <summary>Why she will not move now: an unfinished hull has no motors.</summary>
    public string? MoveRefusal => building ? "PhobosHullYard_RefuseMove".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    public override AcceptanceReport CanMove(FloatMenuContext context) => MoveRefusal is { } refused ? refused : base.CanMove(context);

    public override string CompInspectStringExtra() => string.Join("\n", Lines());

    /// <summary>Her last stages, or what her trials still want; nothing once she is in commission.</summary>
    public IEnumerable<string> Lines()
    {
        if (building)
        {
            foreach (string line in work.InspectLines(Hands)) yield return line;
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
        if (!DebugSettings.ShowDevGizmos) yield break;
        if (building) yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = FinishStage };
        else if (trials) yield return new Command_Action { defaultLabel = "DEV: Finish her trials", action = Commission };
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

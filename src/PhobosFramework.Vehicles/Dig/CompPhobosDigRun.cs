using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle's digging by order, configured in its Def (Framework 0.787.0; docs/development/vehicle-excavator.md, job 2).</summary>
public class CompProperties_PhobosDigRun : VehicleCompProperties
{
    /// <summary>How long a drive may stand still before it counts as stuck, in ticks. Authored, as the other runs'.</summary>
    public int stuckTicks = 600;
    /// <summary>How many drives in a row that reach no place to dig from end the run. Authored.</summary>
    public int failedDrivesToGiveUp = 4;
    /// <summary>Whether enemies threatening the map end the run.</summary>
    public bool stopForEnemies = true;
    /// <summary>How often it digs while at work, in ticks: about once a second [A]. Its house turns every tick between.</summary>
    public int digTicks = 60;
    /// <summary>How hard the digging works the engine, 0 to 1 [A].</summary>
    public float engineDemand = 0.6f;
    /// <summary>The upgrade whose grade control lets any driver dig true, at no less than an ordinary hand's pace. Null: none.</summary>
    public string? gradeControlNode;
    /// <summary>The order button's picture.</summary>
    public string orderIconPath = "Phobos/VehicleSystems/Arm/Dig";

    public CompProperties_PhobosDigRun() => compClass = typeof(CompPhobosDigRun);
}

/// <summary>What a dig run is doing. Saved by name: append only.</summary>
public enum DigPhase
{
    Idle,
    /// <summary>Driving to a place from which marked ground is in the arm's reach.</summary>
    ToStand,
    /// <summary>Parked, digging every marked order in reach.</summary>
    Digging,
}

/// <summary>Why a dig run ended. Saved by name: append only.</summary>
public enum DigEnd
{
    None,
    /// <summary>Nothing marked is left that it can dig.</summary>
    Done,
    /// <summary>Marked ground is left, but it found no way to stand within reach of it.</summary>
    NoWay,
    Orders,
    EngineOff,
    Threat,
    Stopped,
    /// <summary>Its tool is worn out, or gone.</summary>
    Tool,
    /// <summary>Its hydraulics cannot work: dry, or resting.</summary>
    Hydraulics,
    /// <summary>Nobody is at the levers.</summary>
    NoDriver,
}

/// <summary>
/// A machine digging by order (Framework 0.787.0; docs/development/vehicle-excavator.md, "2. Dig ground", slice F1). The orders are the game's own:
/// a frame or blueprint of anything the digging list names (a grave, a dock basin, any mod's dug terrain), placed as always. The run drives to a
/// place from which some are in the arm's reach, turns the house to each and adds its work to the order, finishing it with its driver as the
/// builder, so the game makes what was ordered and nothing that was dug needs to know a machine exists. People may dig beside it: it reserves
/// nothing. It reads each cell's ground: the tool's rate there, its wear and the hydraulic oil's dirt all take that reading (the owner's card
/// wm-ground-wear). It asks the machine whether it can work and how fast (its hydraulics' power to work, its tool's sharpness), never whether
/// an engine runs. One driver at the levers: the digging is one pair of hands; renewing its tool and servicing it are shared work elsewhere.
/// </summary>
public class CompPhobosDigRun : CompPhobosVehicleRun, IVehicleEngineDemand
{
    const string SavePrefix = "PhobosDigRun";

    DigPhase phase;
    bool waiting;
    Thing? target;
    int finished;
    float workDone;

    // Derived, never saved: what it last dug in, for the engine and the oil; and the orders it could not stand by this run.
    PhobosGroundKindDef? groundNow;
    int lastDugTick = -99999;
    readonly HashSet<int> outOfReach = new();

    public CompProperties_PhobosDigRun Props => (CompProperties_PhobosDigRun)props;

    public override bool Running => phase != DigPhase.Idle;

    protected override bool WaitingForDriver => waiting;

    protected override int StuckTicks => Props.stuckTicks;

    CompPhobosToolArm? Arm => Vehicle.GetComp<CompPhobosToolArm>();

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    /// <summary>Whether its bucket dug in the last few seconds: what its engine and hydraulics work for.</summary>
    public bool Digging => phase == DigPhase.Digging && Find.TickManager.TicksGame - lastDugTick <= Props.digTicks * 2;

    // ---- What it asks of the engine and the hydraulics (IVehicleEngineDemand) ----

    public bool WantsEngine => phase == DigPhase.Digging;

    public float EngineDemand => Digging ? Props.engineDemand : 0.15f;

    public bool WorksHydraulics => Digging;

    public float GroundDust => Digging ? groundNow?.dust ?? 1f : 1f;

    // ---- What it may dig ----

    /// <summary>Whether this is an order it may dig now: the player's, not forbidden, built by digging, with nothing left to bring.</summary>
    static bool Diggable(Thing thing)
    {
        if (thing.Destroyed || !thing.Spawned || thing.Faction != Faction.OfPlayer || thing.IsForbidden(Faction.OfPlayer)) return false;
        if (thing is Frame frame) return Digging_IsDug(frame.def.entityDefToBuild) && frame.IsCompleted();
        if (thing is Blueprint_Build blueprint) return Digging_IsDug(blueprint.def.entityDefToBuild) && blueprint.TotalMaterialCost().Count == 0;
        return false;
    }

    static bool Digging_IsDug(BuildableDef? def) => Phobos.Framework.Machines.Digging.IsDug(def);

    /// <summary>Every order on the map it may dig, from the game's own lists of frames and blueprints.</summary>
    static IEnumerable<Thing> Orders(Map map)
    {
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
        {
            if (Diggable(thing)) yield return thing;
        }
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
        {
            if (Diggable(thing)) yield return thing;
        }
    }

    /// <summary>The cell of an order nearest a point: where the bucket goes in.</summary>
    static IntVec3 NearestCell(Thing order, Vector3 from)
    {
        IntVec3 best = order.Position;
        float bestDistance = float.MaxValue;
        foreach (IntVec3 cell in order.OccupiedRect())
        {
            float dx = cell.x + 0.5f - from.x, dz = cell.z + 0.5f - from.z;
            float d = dx * dx + dz * dz;
            if (d < bestDistance)
            {
                bestDistance = d;
                best = cell;
            }
        }
        return best;
    }

    /// <summary>Why it cannot dig at all now, or null: its tool, its hydraulics. Asked of the machine: can it work, never is an engine on.</summary>
    string? CannotWork()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (Arm is not { } arm || arm.Tool == null) return "PhobosDigRun_NoTool".Translate(name).Resolve();
        if (arm.ToolFigures is not { purpose: ToolPurpose.Digging }) return "PhobosDigRun_NotADiggingTool".Translate(name, arm.Tool.LabelNoCount.Named("TOOL")).Resolve();
        if (arm.Sharpness <= 0f) return "PhobosDigRun_ToolWornOut".Translate(name, arm.Tool.LabelNoCount.Named("TOOL")).Resolve();
        return Systems?.HydraulicRefusal();
    }

    /// <summary>Why a run cannot start, or null.</summary>
    string? CannotStart(bool needsDriver)
    {
        if (!Vehicle.Spawned) return "PhobosDigRun_NotOnMap".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (CannotWork() is { } refused) return refused;
        if (Props.stopForEnemies && GenHostility.AnyHostileActiveThreatToPlayer(Vehicle.Map)) return "PhobosGather_EnemiesNear".Translate().Resolve();
        if (!Orders(Vehicle.Map).Any()) return "PhobosDigRun_NothingMarked".Translate().Resolve();
        if (VehicleAutoDrive.CannotDrive(Vehicle, needsDriver) is { } cannot) return cannot;
        return null;
    }

    // ---- Orders ----

    public void Order()
    {
        if (Running) return;
        StartOrWaitForDriver(Start, () => CannotStart(needsDriver: false), () =>
        {
            waiting = true;
            CallForDriver("PhobosDigRun_OrderLabel".Translate().Resolve().UncapitalizeFirst(), "dig");
        });
    }

    void Start()
    {
        if (Running) return;
        StopWaiting(false);
        if (CannotStart(needsDriver: true) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!TakeOver()) return;
        failedDrives = 0;
        finished = 0;
        target = null;
        outOfReach.Clear();
        int count = Orders(Vehicle.Map).Count();
        Messages.Message("PhobosDigRun_Started".Translate(Vehicle.LabelShort.Named("VEHICLE"), count.Named("COUNT")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("vehicles.dig-run.start", Vehicle)) Seen.Note("vehicles.dig-run.start", Vehicle, values: new List<KeyValuePair<string, double>> { new("orders", count) });
        NextStand();
    }

    void StopWaiting(bool say)
    {
        if (!waiting) return;
        waiting = false;
        CallOffDriver(say);
    }

    public void Stop() => End(DigEnd.Stopped);

    // ---- Choosing where to stand ----

    /// <summary>Digs on where it stands if any order is in reach; otherwise drives to the nearest order it can stand within reach of.</summary>
    void NextStand()
    {
        CompPhobosToolArm? arm = Arm;
        if (arm == null)
        {
            End(DigEnd.Tool);
            return;
        }
        List<Thing> orders = Orders(Vehicle.Map).ToList();
        if (orders.Count == 0)
        {
            End(DigEnd.Done);
            return;
        }
        if (orders.Any(o => arm.Reaches(NearestCell(o, arm.Pivot))))
        {
            phase = DigPhase.Digging;
            return;
        }
        // Where its body may not stand: on ground still marked to dig, or the dug pit fills under it.
        var marked = new HashSet<IntVec3>();
        foreach (Thing order in orders)
        {
            foreach (IntVec3 cell in order.OccupiedRect()) marked.Add(cell);
        }
        IntVec3 from = Vehicle.Position;
        int ring = Mathf.Max(1, Mathf.FloorToInt(arm.Reach - 0.5f));
        foreach (Thing order in orders.Where(o => !outOfReach.Contains(o.thingIDNumber)).OrderBy(o => o.Position.DistanceToSquared(from)).Take(12))
        {
            for (int r = ring; r >= 2; r--)
            {
                if (!VehicleAutoDrive.TryFindStandCell(Vehicle, order.Position, r, farthestFirst: false,
                        c => !BodyOnMarked(c, marked) && arm.Reaches(NearestCell(order, c.ToVector3Shifted()), c.ToVector3Shifted()), out IntVec3 stand))
                {
                    continue;
                }
                if (stand == from)
                {
                    phase = DigPhase.Digging;
                    return;
                }
                if (!BeginDrive(stand)) continue;
                phase = DigPhase.ToStand;
                return;
            }
            outOfReach.Add(order.thingIDNumber);
        }
        End(outOfReach.Count > 0 ? DigEnd.NoWay : DigEnd.Done);
    }

    bool BodyOnMarked(IntVec3 centre, HashSet<IntVec3> marked)
    {
        foreach (IntVec3 cell in Vehicle.VehicleRect(centre, Vehicle.Rotation))
        {
            if (marked.Contains(cell)) return true;
        }
        return false;
    }

    // ---- The ticks ----

    public override void CompTick()
    {
        base.CompTick();
        if (phase != DigPhase.Digging || !Vehicle.Spawned) return;
        // The house turns smoothly between digs: one small sum a tick, and only while digging.
        if (target is { Spawned: true } && Arm is { } arm) arm.TurnTo(NearestCell(target, arm.Pivot), 1);
        if (Vehicle.IsHashIntervalTick(Props.digTicks)) DigTick();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!Vehicle.Spawned) return;
        if (phase == DigPhase.Idle)
        {
            if (waiting && Vehicle.HasEnoughOperators) Start();
            return;
        }
        if (Vehicle.Faction != Faction.OfPlayer)
        {
            End(DigEnd.Orders);
            return;
        }
        if (Props.stopForEnemies && GenHostility.AnyHostileActiveThreatToPlayer(Vehicle.Map))
        {
            End(DigEnd.Threat);
            return;
        }
        if (phase != DigPhase.ToStand) return;
        DriveWatch drive = WatchDrive();
        if (drive == DriveWatch.EngineOff)
        {
            End(DigEnd.EngineOff);
            return;
        }
        if (drive == DriveWatch.OtherOrders)
        {
            End(DigEnd.Orders);
            return;
        }
        if (drive == DriveWatch.OnWay) return;
        if (drive != DriveWatch.Arrived)
        {
            HaltDrive();
            if (++failedDrives >= Props.failedDrivesToGiveUp)
            {
                End(DigEnd.NoWay);
                return;
            }
        }
        else
        {
            failedDrives = 0;
        }
        NextStand();
    }

    /// <summary>One dig: the nearest order in reach, by the ground under it, at the machine's power to work and the tool's sharpness.</summary>
    void DigTick()
    {
        if (CannotWork() is { } refused)
        {
            End(Arm?.Tool == null || Arm.Sharpness <= 0f ? DigEnd.Tool : DigEnd.Hydraulics, refused);
            return;
        }
        if (VehicleStory.Driver(Vehicle) is not { } driver)
        {
            End(DigEnd.NoDriver);
            return;
        }
        CompPhobosToolArm arm = Arm!;
        if (target == null || !Diggable(target) || !arm.Reaches(NearestCell(target, arm.Pivot))) target = NextInReach(arm);
        if (target == null)
        {
            NextStand();
            return;
        }
        IntVec3 cell = NearestCell(target, arm.Pivot);
        if (!arm.TurnTo(cell, 0)) return;
        groundNow = Phobos.Framework.Machines.Digging.KindAt(cell, Vehicle.Map);
        PhobosToolExtension figures = arm.ToolFigures!;
        float rate = figures.RateOn(groundNow);
        if (rate <= 0f)
        {
            // Ground its tool cannot work: passed over this run, said once.
            Messages.Message("PhobosDigRun_GroundTooHard".Translate(Vehicle.LabelShort.Named("VEHICLE"), (groundNow?.label ?? "").Named("GROUND")).Resolve(),
                new TargetInfo(cell, Vehicle.Map), MessageTypeDefOf.RejectInput, historical: false);
            outOfReach.Add(target.thingIDNumber);
            target = null;
            return;
        }
        bool grade = Props.gradeControlNode != null && VehicleUpgrades.Unlocked(Vehicle, Props.gradeControlNode);
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.ConstructionSpeed), grade);
        double power = Systems?.PowerToWorkEach ?? 1f;
        double work = DigRule.Work(Props.digTicks, rate, pace, power, arm.Sharpness);
        if (work <= 0) return;
        lastDugTick = Find.TickManager.TicksGame;
        // Wear for the time the bucket worked, at the pace it worked, on this ground (ToolWearRule by hardness).
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        driver.skills?.Learn(SkillDefOf.Construction, 0.25f * Props.digTicks);
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
        AddWork(driver, (float)work);
    }

    /// <summary>The order in reach nearest the way the house points, so it works along a trench rather than to and fro.</summary>
    Thing? NextInReach(CompPhobosToolArm arm)
    {
        Vector3 pivot = arm.Pivot;
        Thing? best = null;
        double bestTurn = double.MaxValue;
        foreach (Thing order in Orders(Vehicle.Map))
        {
            if (outOfReach.Contains(order.thingIDNumber)) continue;
            IntVec3 cell = NearestCell(order, pivot);
            if (!arm.Reaches(cell, pivot)) continue;
            double turn = System.Math.Abs(DigRule.Difference(arm.Heading, DigRule.Heading(cell.x + 0.5f - pivot.x, cell.z + 0.5f - pivot.z)));
            if (turn < bestTurn)
            {
                bestTurn = turn;
                best = order;
            }
        }
        return best;
    }

    /// <summary>Adds work to the order in hand: a blueprint becomes its frame first, as a builder's first touch makes it; a finished frame is
    /// completed with the driver as its builder, so the game makes the grave or lays the basin as it would for a builder.</summary>
    void AddWork(Pawn driver, float work)
    {
        if (target is Blueprint_Build blueprint)
        {
            if (GenConstruct.FirstBlockingThing(blueprint, driver) != null)
            {
                outOfReach.Add(blueprint.thingIDNumber);
                target = null;
                return;
            }
            if (!blueprint.TryReplaceWithSolidThing(driver, out Thing created, out _) || created is not Frame made)
            {
                target = null;
                return;
            }
            target = made;
        }
        if (target is not Frame frame) return;
        if (frame.Stuff != null) work *= frame.Stuff.GetStatValueAbstract(StatDefOf.ConstructionSpeedFactor);
        frame.workDone += work;
        workDone += work;
        if (frame.workDone < frame.WorkToBuild) return;
        BuildableDef built = frame.def.entityDefToBuild;
        frame.CompleteConstruction(driver);
        finished++;
        target = null;
        if (Seen.Wants("vehicles.dig-finished", Vehicle, built.defName))
        {
            Seen.Note("vehicles.dig-finished", Vehicle, built.defName, variant: built.defName,
                values: new List<KeyValuePair<string, double>> { new("rate", frame.WorkToBuild > 0 ? work / Props.digTicks / DigRule.BuilderWorkPerTick : 0) });
        }
    }

    // ---- The end ----

    void End(DigEnd why, string? reason = null)
    {
        if (phase == DigPhase.Idle) return;
        DigPhase was = phase;
        phase = DigPhase.Idle;
        target = null;
        groundNow = null;
        VehicleWorkSounds.Loop(Vehicle, "Dig", false);
        if (was == DigPhase.ToStand && standCell.IsValid && Vehicle.Spawned) HaltDrive();
        HandBack(why is not (DigEnd.Orders or DigEnd.EngineOff or DigEnd.Threat));
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        string because = reason ?? why switch
        {
            DigEnd.Done => "PhobosDigRun_EndDone".Translate().Resolve(),
            DigEnd.NoWay => "PhobosDigRun_EndNoWay".Translate().Resolve(),
            DigEnd.Orders => "PhobosGather_EndOrders".Translate(name).Resolve(),
            DigEnd.EngineOff => "PhobosGather_EndEngineOff".Translate().Resolve(),
            DigEnd.Threat => "PhobosGather_EndThreat".Translate().Resolve(),
            DigEnd.Stopped => "PhobosDigRun_EndStopped".Translate().Resolve(),
            DigEnd.NoDriver => "PhobosDigRun_EndNoDriver".Translate().Resolve(),
            _ => "PhobosDigRun_EndCannotWork".Translate().Resolve(),
        };
        Messages.Message("PhobosDigRun_Ended".Translate(name, finished.Named("COUNT"), because.Named("REASON")).Resolve(), Vehicle,
            why == DigEnd.Done ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("vehicles.dig-run.end", Vehicle, why.ToString()))
        {
            Seen.Note("vehicles.dig-run.end", Vehicle, why.ToString(), variant: why.ToString(),
                values: new List<KeyValuePair<string, double>> { new("finished", finished), new("work", workDone) });
        }
        workDone = 0f;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        StopWaiting(false);
        if (Running)
        {
            phase = DigPhase.Idle;
            target = null;
        }
        base.PostDeSpawn(map, mode);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        ExposeRun(SavePrefix);
        Scribe_Values.Look(ref phase, SavePrefix + "Phase");
        Scribe_Values.Look(ref waiting, SavePrefix + "Waiting");
        Scribe_References.Look(ref target, SavePrefix + "Target");
        Scribe_Values.Look(ref finished, SavePrefix + "Finished");
        Scribe_Values.Look(ref workDone, SavePrefix + "WorkDone");
        if (Scribe.mode == LoadSaveMode.PostLoadInit && waiting) DriverCalls.Call(Vehicle.MapHeld, this, true);
    }

    public override string CompInspectStringExtra()
    {
        return phase switch
        {
            DigPhase.ToStand => "PhobosDigRun_LineToStand".Translate().Resolve(),
            DigPhase.Digging when target is Frame frame => "PhobosDigRun_LineDigging".Translate(frame.def.entityDefToBuild.label.Named("WHAT"),
                ((float)DigRule.Progress(frame.workDone, frame.WorkToBuild)).ToStringPercent().Named("DONE"), (groundNow?.label ?? "").Named("GROUND")).Resolve(),
            DigPhase.Digging => "PhobosDigRun_LineReaching".Translate().Resolve(),
            _ => waiting ? "PhobosDriverCall_Line".Translate("PhobosDigRun_OrderLabel".Translate().Resolve().UncapitalizeFirst().Named("WHAT")).Resolve() : null!,
        };
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        var order = new Command_Action
        {
            defaultLabel = Running ? "PhobosDigRun_GizmoStop".Translate().Resolve() : waiting ? "PhobosDriverCall_StopWaiting".Translate().Resolve()
                : "PhobosDigRun_OrderLabel".Translate().Resolve(),
            defaultDesc = "PhobosDigRun_OrderDesc".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() + "\n\n" + DriverCalls.WaitsLine,
            icon = SystemIcons.For(Props.orderIconPath),
            action = () =>
            {
                if (Running) Stop();
                else if (waiting) StopWaiting(true);
                else Order();
            },
        };
        if (!Running && !waiting && CannotStart(needsDriver: false) is { } refused) order.Disable(refused);
        yield return order;
    }
}

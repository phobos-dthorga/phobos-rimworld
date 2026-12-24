using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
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
    /// <summary>How far round a fresh yield is looked for after a face comes down, in cells (Framework 0.796.0): the game sets it down beside the
    /// cell, or a little further when that is full [A].</summary>
    public float yieldSearchRadius = 3f;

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
/// An order a dig run works (Framework 0.813.0, slice F3): a thing (a dug frame or blueprint, a marked rock face, a building marked to deconstruct,
/// a loose thing to lift) or one cell of floor marked for removal, and the kind of work it is.
/// </summary>
public readonly struct DigOrder
{
    public readonly Thing? Thing;
    public readonly IntVec3 Cell;
    public readonly ToolWork Work;

    DigOrder(Thing? thing, IntVec3 cell, ToolWork work)
    {
        Thing = thing;
        Cell = cell;
        Work = work;
    }

    public static DigOrder Of(Thing thing, ToolWork work) => new(thing, IntVec3.Invalid, work);

    public static DigOrder FloorAt(IntVec3 cell) => new(null, cell, ToolWork.Floor);

    public static readonly DigOrder None = new(null, IntVec3.Invalid, ToolWork.Dug);

    public bool IsValid => Thing != null || Cell.IsValid;

    public IntVec3 Position => Thing?.Position ?? Cell;

    /// <summary>The cells it covers: the thing's, or its one cell.</summary>
    public CellRect Rect => Thing != null ? Thing.OccupiedRect() : CellRect.SingleCell(Cell);

    public bool Same(DigOrder other) => Work == other.Work && Thing == other.Thing && Cell == other.Cell;
}

/// <summary>
/// A machine digging by order (Framework 0.787.0; docs/development/vehicle-excavator.md, "2. Dig ground", slice F1), quarrying (Framework 0.796.0,
/// "1. Quarry rock and load tippers", slice F2), and demolishing and clearing (Framework 0.813.0, "3. Demolish and clear", slice F3). The orders
/// are the game's own: a frame or blueprint of anything the digging list names (a grave, a dock basin, any mod's dug terrain), rock marked with
/// Mine or Mine Vein, buildings marked to deconstruct, and floors marked for removal; and, for a tool that gathers, loose rock lying in reach (the
/// owner's card fossor-loose-rock). The run drives to a place from which some are in the arm's reach, turns the house to each and works it, each
/// as the game's own job would: a dug order takes its work as a builder's; a rock face the game's mining damage and its last blow; a building the
/// game's deconstruction, with a builder's refunds; a floor the game's removal. A tool that keeps what it digs (a bucket) then swings what fell
/// into a stopped tipper in reach, within the balance rule's safe lift and the truck's room; otherwise, or with no truck, it lies where it fell.
/// With a quick coupler and a tool rack it changes to a racked tool that works the order in hand and the one on the arm cannot, or works it at
/// least twice as fast. People may work beside it: it reserves nothing. It asks the machine whether it can work and how fast, never whether an
/// engine runs. One driver at the levers: the digging is one pair of hands.
/// </summary>
public partial class CompPhobosDigRun : CompPhobosVehicleRun, IVehicleEngineDemand
{
    const string SavePrefix = "PhobosDigRun";

    DigPhase phase;
    bool waiting;
    Thing? target;
    // Framework 0.813.0: a floor cell in hand, what kind of work the order in hand is, and the work done on an order that holds none of its own (a
    // building coming down, a floor coming up), saved with it.
    IntVec3 targetCell = IntVec3.Invalid;
    ToolWork targetWork;
    float orderWorkDone;
    int finished;
    float workDone;

    // Derived, never saved: what it last dug in, for the engine and the oil; and the orders it could not stand by this run.
    PhobosGroundKindDef? groundNow;
    int lastDugTick = -99999;
    readonly HashSet<int> outOfReach = new();
    readonly HashSet<IntVec3> cellsOutOfReach = new();
    // Not saved: remainders under one hit point of a rock face's damage and of its yield, carried from blow to blow so nothing is rounded by
    // chance. At most a hit point's worth is lost at a load.
    double blowOwed, yieldOwed;
    // Not saved, a cache: the bucketful on its way to a truck, and the truck. At a load it simply lies where it fell, as with no truck.
    readonly List<(Thing Thing, int Count)> bucket = new();
    VehiclePawn? bucketTruck;
    IntVec3 bucketCell = IntVec3.Invalid;
    // Not saved: what was said once this run, so a long face does not repeat it.
    bool toldTooFar;
    int loadedThisRun;
    float loadedKilograms;

    public CompProperties_PhobosDigRun Props => (CompProperties_PhobosDigRun)props;

    public override bool Running => phase != DigPhase.Idle;

    protected override bool WaitingForDriver => waiting;

    protected override int StuckTicks => Props.stuckTicks;

    CompPhobosToolArm? Arm => Vehicle.GetComp<CompPhobosToolArm>();

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    /// <summary>The order in hand, or none.</summary>
    DigOrder Current
    {
        get
        {
            if (targetWork == ToolWork.Floor) return targetCell.IsValid ? DigOrder.FloorAt(targetCell) : DigOrder.None;
            return target != null ? DigOrder.Of(target, targetWork) : DigOrder.None;
        }
        set
        {
            if (!value.Same(Current)) orderWorkDone = 0f;
            target = value.Thing;
            targetCell = value.Thing == null ? value.Cell : IntVec3.Invalid;
            targetWork = value.Work;
        }
    }

    /// <summary>Whether its tool worked in the last few seconds: what its engine and hydraulics work for.</summary>
    public bool Digging => phase == DigPhase.Digging && Find.TickManager.TicksGame - lastDugTick <= Props.digTicks * 2;

    /// <summary>How much more its tool heats the hydraulic oil while it works (Framework 0.796.0): a breaker's hammering; read by Input_ToolHeat.</summary>
    public float ToolHeat => Digging ? Arm?.ToolFigures?.oilHeat ?? 0f : 0f;

    // ---- What it asks of the engine and the hydraulics (IVehicleEngineDemand) ----

    public bool WantsEngine => phase == DigPhase.Digging;

    public float EngineDemand => Digging ? Props.engineDemand : 0.15f;

    public bool WorksHydraulics => Digging;

    public float GroundDust => Digging ? groundNow?.dust ?? 1f : 1f;

    // ---- Why it cannot work or start ----

    /// <summary>Why it cannot work at all now, or null: its tool, its circuit, its hydraulics. Asked of the machine: can it work, never is an engine on.</summary>
    string? CannotWork()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (Arm is not { } arm || arm.Tool == null) return "PhobosDigRun_NoTool".Translate(name).Resolve();
        if (arm.ToolFigures is not { WorksAnything: true })
            return "PhobosDigRun_NotADiggingTool".Translate(name, arm.Tool.LabelNoCount.Named("TOOL")).Resolve();
        if (arm.Sharpness <= 0f) return "PhobosDigRun_ToolWornOut".Translate(name, arm.Tool.LabelNoCount.Named("TOOL")).Resolve();
        if (arm.PoweredRefusal() is { } unpowered) return unpowered;
        return Systems?.HydraulicRefusal();
    }

    /// <summary>Why it has nothing to do with the tool it holds: every order marked wants another tool.</summary>
    string ToolFitsNothing() => "PhobosDigRun_ToolFitsNothing".Translate(Vehicle.LabelShort.Named("VEHICLE"),
        (Arm?.Tool?.LabelNoCount ?? "").Named("TOOL")).Resolve();

    /// <summary>Why a run cannot start, or null.</summary>
    string? CannotStart(bool needsDriver)
    {
        if (!Vehicle.Spawned) return "PhobosDigRun_NotOnMap".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (CannotWork() is { } refused) return refused;
        if (Props.stopForEnemies && GenHostility.AnyHostileActiveThreatToPlayer(Vehicle.Map)) return "PhobosGather_EnemiesNear".Translate().Resolve();
        CompPhobosToolArm arm = Arm!;
        bool loose = GatherInReach(arm, arm.ToolFigures!).IsValid;
        if (!Orders(Vehicle.Map).Any() && !loose) return "PhobosDigRun_NothingMarked".Translate().Resolve();
        if (!loose && !AnyToolFitsAnOrder(arm)) return ToolFitsNothing();
        if (VehicleAutoDrive.CannotDrive(Vehicle, needsDriver) is { } cannot) return cannot;
        return null;
    }

    /// <summary>Whether the tool on the arm, or one in its rack it can change to from the seat, works some marked order.</summary>
    bool AnyToolFitsAnOrder(CompPhobosToolArm arm)
    {
        foreach (PhobosToolExtension figures in ToolsAboard(arm))
        {
            if (Orders(Vehicle.Map).Any(o => ToolWorks(figures, o))) return true;
        }
        return false;
    }

    /// <summary>The figures of the tool on the arm, then of each racked tool it could change to from the seat.</summary>
    static IEnumerable<PhobosToolExtension> ToolsAboard(CompPhobosToolArm arm)
    {
        if (arm.ToolFigures is { } held) yield return held;
        if (!arm.HasQuickCoupler) yield break;
        foreach (Thing racked in arm.RackTools)
        {
            if (racked.def.GetModExtension<PhobosToolExtension>() is { } figures) yield return figures;
        }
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
        Current = DigOrder.None;
        outOfReach.Clear();
        cellsOutOfReach.Clear();
        ClearBucket();
        toldTooFar = false;
        loadedThisRun = 0;
        loadedKilograms = 0f;
        List<DigOrder> orders = Orders(Vehicle.Map).ToList();
        Messages.Message("PhobosDigRun_Started".Translate(Vehicle.LabelShort.Named("VEHICLE"), orders.Count.Named("COUNT")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
        WarnOfRoof(orders);
        if (Seen.Wants("vehicles.dig-run.start", Vehicle)) Seen.Note("vehicles.dig-run.start", Vehicle, values: new List<KeyValuePair<string, double>> { new("orders", orders.Count) });
        NextStand();
    }

    /// <summary>Warns, once at the start, of marked rock under a mountain's roof: mining out its support brings a roof down for a machine as for a
    /// pick. It does not stop the player (the design's "Thick mountain roof can still come down").</summary>
    void WarnOfRoof(List<DigOrder> orders)
    {
        Map map = Vehicle.Map;
        int underRoof = 0;
        Thing? first = null;
        foreach (DigOrder order in orders)
        {
            if (order.Work != ToolWork.Rock || map.roofGrid.RoofAt(order.Position) is not { isThickRoof: true }) continue;
            underRoof++;
            first ??= order.Thing;
        }
        if (first == null) return;
        Messages.Message("PhobosDigRun_RoofWarning".Translate(Vehicle.LabelShort.Named("VEHICLE"), underRoof.Named("COUNT")).Resolve(),
            new TargetInfo(first.Position, map), MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("vehicles.quarry-roof-warning", Vehicle))
            Seen.Note("vehicles.quarry-roof-warning", Vehicle, values: new List<KeyValuePair<string, double>> { new("cells", underRoof) });
    }

    void StopWaiting(bool say)
    {
        if (!waiting) return;
        waiting = false;
        CallOffDriver(say);
    }

    public void Stop() => End(DigEnd.Stopped);

    // ---- Choosing where to stand ----

    bool Passed(DigOrder order) => order.Thing != null ? outOfReach.Contains(order.Thing.thingIDNumber) : cellsOutOfReach.Contains(order.Cell);

    void Pass(DigOrder order)
    {
        if (order.Thing != null) outOfReach.Add(order.Thing.thingIDNumber);
        else cellsOutOfReach.Add(order.Cell);
    }

    bool AnyPassed => outOfReach.Count > 0 || cellsOutOfReach.Count > 0;

    /// <summary>Digs on where it stands if any order is in reach; otherwise changes to a racked tool that has work, or drives to the nearest order
    /// it can stand within reach of.</summary>
    void NextStand()
    {
        CompPhobosToolArm? arm = Arm;
        if (arm?.ToolFigures is not { } figures)
        {
            End(DigEnd.Tool);
            return;
        }
        // Only what its tool can work: a breaker passes graves by, and a bucket stone it cannot bite.
        List<DigOrder> orders = Orders(Vehicle.Map).Where(o => !Passed(o) && ToolWorks(figures, o)).ToList();
        if (orders.Count == 0)
        {
            // A racked tool with work anywhere: change to it here, from the seat, and look again once it is on.
            if (ChangeToRackedToolFor(arm, inReachOnly: false)) return;
            if (GatherInReach(arm, figures).IsValid)
            {
                phase = DigPhase.Digging;
                return;
            }
            if (!AnyPassed && Orders(Vehicle.Map).Any()) End(DigEnd.Tool, ToolFitsNothing());
            else End(AnyPassed ? DigEnd.NoWay : DigEnd.Done);
            return;
        }
        if (orders.Any(o => arm.Reaches(NearestCell(o, arm.Pivot))) || GatherInReach(arm, figures).IsValid)
        {
            phase = DigPhase.Digging;
            return;
        }
        // Where its body may not stand: on ground still marked to dig, or the dug pit fills under it. Rock stands in its own way.
        var marked = new HashSet<IntVec3>();
        foreach (DigOrder order in orders)
        {
            foreach (IntVec3 cell in order.Rect) marked.Add(cell);
        }
        IntVec3 from = Vehicle.Position;
        int ring = Mathf.Max(1, Mathf.FloorToInt(arm.Reach - 0.5f));
        foreach (DigOrder order in orders.OrderBy(o => o.Position.DistanceToSquared(from)).Take(12))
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
            Pass(order);
        }
        End(AnyPassed ? DigEnd.NoWay : DigEnd.Done);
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
        if (phase != DigPhase.Digging || !Vehicle.Spawned)
        {
            Quiet();
            return;
        }
        // Timed while digging (Framework 0.841.0, slice ms-s6): the house's turn and each dig.
        using (PhobosTiming.Measure(DiggingTiming)) DigWork();
    }

    /// <summary>The dev-mode timing's label for a working machine's digging (Framework 0.841.0).</summary>
    public const string DiggingTiming = "digging";

    void DigWork()
    {
        // The house turns smoothly between digs: one small sum a tick, and only while digging; towards the truck while a bucketful is on its way.
        if (Arm is { } arm)
        {
            IntVec3 aim = bucketCell;
            if (!aim.IsValid && Current is { IsValid: true } order && StillWanted(order, arm.ToolFigures)) aim = NearestCell(order, arm.Pivot);
            double left = 0;
            if (aim.IsValid)
            {
                left = arm.DegreesTo(aim);
                arm.TurnTo(aim, 1);
            }
            Sounds(arm, left);
        }
        if (Vehicle.IsHashIntervalTick(Props.digTicks)) DigTick();
    }

    /// <summary>Whether it is in its digging phase, the work the timing counts (Framework 0.841.0).</summary>
    public bool InDigPhase => phase == DigPhase.Digging;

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

    /// <summary>One dig: a bucketful swung into its truck first, then the order in hand or the nearest in reach, by its ground, at the machine's
    /// power to work and the tool's sharpness. While its driver changes the tool from the seat, it waits.</summary>
    void DigTick()
    {
        CompPhobosToolArm arm = Arm!;
        if (arm.WantedTool != null && arm.QuickSwapPossible) return;
        if (CannotWork() is { } refused)
        {
            End(arm.Tool == null || arm.Sharpness <= 0f ? DigEnd.Tool : DigEnd.Hydraulics, refused);
            return;
        }
        if (VehicleStory.Driver(Vehicle) is not { } driver)
        {
            End(DigEnd.NoDriver);
            return;
        }
        if (bucketCell.IsValid)
        {
            // The house swings to the truck before the bucket opens over its body.
            if (!arm.TurnTo(bucketCell, 0)) return;
            EmptyBucket(arm);
            return;
        }
        PhobosToolExtension figures = arm.ToolFigures!;
        DigOrder order = Current;
        if (!order.IsValid || !StillWanted(order, figures) || !arm.Reaches(NearestCell(order, arm.Pivot)))
        {
            order = NextInReach(arm, figures);
            Current = order;
        }
        if (!order.IsValid)
        {
            // Nothing in reach for this tool: a racked tool with work in reach first, then the next place to stand.
            if (ChangeToRackedToolFor(arm, inReachOnly: true)) return;
            NextStand();
            return;
        }
        // A racked tool that works this order and the arm's cannot, or twice as fast: change to it first.
        if (ChangeToBetterTool(arm, figures, order)) return;
        IntVec3 cell = NearestCell(order, arm.Pivot);
        if (!arm.TurnTo(cell, 0)) return;
        groundNow = GroundOf(order);
        bool grade = Props.gradeControlNode != null && VehicleUpgrades.Unlocked(Vehicle, Props.gradeControlNode);
        double power = Systems?.PowerToWorkEach ?? 1f;
        if (order.Work == ToolWork.Gather)
        {
            Grab(driver, order.Thing!, arm, figures, power);
            return;
        }
        float rate = figures.RateOn(groundNow);
        if (rate <= 0f)
        {
            // Ground its tool cannot work: passed over this run, said once.
            Messages.Message("PhobosDigRun_GroundTooHard".Translate(Vehicle.LabelShort.Named("VEHICLE"), (groundNow?.label ?? "").Named("GROUND")).Resolve(),
                new TargetInfo(cell, Vehicle.Map), MessageTypeDefOf.RejectInput, historical: false);
            Pass(order);
            Current = DigOrder.None;
            return;
        }
        switch (order.Work)
        {
            case ToolWork.Rock:
                Quarry(driver, (Mineable)order.Thing!, arm, figures, rate, grade, power);
                return;
            case ToolWork.Demolish:
                Demolish(driver, (Building)order.Thing!, arm, figures, rate, grade, power);
                return;
            case ToolWork.Floor:
                TearUpFloor(driver, order.Cell, arm, figures, rate, grade, power);
                return;
        }
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.ConstructionSpeed), grade);
        double work = DigRule.Work(Props.digTicks, rate, pace, power, arm.Sharpness);
        if (work <= 0) return;
        Worked();
        // Wear for the time the bucket worked, at the pace it worked, on this ground (ToolWearRule by hardness).
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        driver.skills?.Learn(SkillDefOf.Construction, 0.25f * Props.digTicks);
        AddWork(driver, (float)work);
    }

    /// <summary>The order in reach nearest the way the house points, so it works along a trench or a face rather than to and fro; with none, loose
    /// rock in reach for a truck beside it, if its tool gathers.</summary>
    DigOrder NextInReach(CompPhobosToolArm arm, PhobosToolExtension figures)
    {
        Vector3 pivot = arm.Pivot;
        DigOrder best = DigOrder.None;
        double bestTurn = double.MaxValue;
        foreach (DigOrder order in Orders(Vehicle.Map))
        {
            if (Passed(order)) continue;
            IntVec3 cell = NearestCell(order, pivot);
            if (!arm.Reaches(cell, pivot) || !ToolWorks(figures, order)) continue;
            double turn = System.Math.Abs(DigRule.Difference(arm.Heading, DigRule.Heading(cell.x + 0.5f - pivot.x, cell.z + 0.5f - pivot.z)));
            if (turn < bestTurn)
            {
                bestTurn = turn;
                best = order;
            }
        }
        return best.IsValid ? best : GatherInReach(arm, figures);
    }

    /// <summary>Adds work to the order in hand: a blueprint becomes its frame first, as a builder's first touch makes it; a finished frame is
    /// completed with the driver as its builder, so the game makes the grave or lays the basin as it would for a builder.</summary>
    void AddWork(Pawn driver, float work)
    {
        if (target is Blueprint_Build blueprint)
        {
            if (GenConstruct.FirstBlockingThing(blueprint, driver) != null)
            {
                Pass(Current);
                Current = DigOrder.None;
                return;
            }
            if (!blueprint.TryReplaceWithSolidThing(driver, out Thing created, out _) || created is not Frame made)
            {
                Current = DigOrder.None;
                return;
            }
            Current = DigOrder.Of(made, ToolWork.Dug);
        }
        if (target is not Frame frame) return;
        if (frame.Stuff != null) work *= frame.Stuff.GetStatValueAbstract(StatDefOf.ConstructionSpeedFactor);
        frame.workDone += work;
        workDone += work;
        if (frame.workDone < frame.WorkToBuild) return;
        BuildableDef built = frame.def.entityDefToBuild;
        frame.CompleteConstruction(driver);
        finished++;
        Current = DigOrder.None;
        if (Seen.Wants("vehicles.dig-finished", Vehicle, built.defName))
        {
            Seen.Note("vehicles.dig-finished", Vehicle, built.defName, variant: built.defName,
                values: new List<KeyValuePair<string, double>> { new("rate", frame.WorkToBuild > 0 ? work / Props.digTicks / DigRule.BuilderWorkPerTick : 0) });
        }
    }

    // ---- Quarrying (Framework 0.796.0, slice F2) ----

    /// <summary>
    /// One blow at a marked rock face, as the game's own mining: the damage a miner's pick would do, times the tool's rate on this rock and the
    /// driver's mining pace, its power to work and its sharpness. Each blow tells the rock its share of the yield in the game's terms, scaled by the
    /// machine's loss; the last blow destroys it as a miner's does (DestroyMined), so the game sets the yield down, writes the records and finds
    /// struck ore. A bucket then lifts what fell for the nearest stopped tipper in reach.
    /// </summary>
    void Quarry(Pawn driver, Mineable rock, CompPhobosToolArm arm, PhobosToolExtension figures, float rate, bool grade, double power)
    {
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.MiningSpeed), grade);
        double blow = QuarryRule.MiningDamage(Props.digTicks, rate, pace, power, arm.Sharpness, rock.def.building?.isNaturalRock ?? false);
        if (blow <= 0) return;
        Worked();
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        // The game's own mining skill gain for a miner at work, over the same ticks.
        driver.skills?.Learn(SkillDefOf.Mining, 0.07f * Props.digTicks);
        blowOwed += blow;
        int whole = (int)blowOwed;
        if (whole <= 0) return;
        blowOwed -= whole;
        int left = rock.HitPoints;
        yieldOwed += QuarryRule.YieldDamage(whole, left);
        if (!QuarryRule.Finishes(whole, left))
        {
            int yieldWhole = (int)yieldOwed;
            yieldOwed -= yieldWhole;
            if (yieldWhole > 0) rock.Notify_TookMiningDamage(yieldWhole, driver);
            rock.HitPoints = left - whole;
            return;
        }
        BringDown(driver, rock, figures);
    }

    /// <summary>The last blow, as the game's own (JobDriver_Mine): the yield told, the face destroyed by its miner, a vein's marks spread to the
    /// next cells, struck ore found, the cell counted to the driver; then the fresh yield lifted for a truck, if the tool keeps what it digs.</summary>
    void BringDown(Pawn driver, Mineable rock, PhobosToolExtension figures)
    {
        Map map = rock.Map;
        IntVec3 cell = rock.Position;
        ThingDef rockDef = rock.def;
        ThingDef? yieldDef = rockDef.building?.mineableThing;
        bool vein = map.designationManager.DesignationAt(cell, DesignationDefOf.MineVein) != null;
        Dictionary<Thing, int>? before = figures.loadsWhatItDigs ? StacksNear(map, CellRect.SingleCell(cell)) : null;
        int yieldLast = (int)System.Math.Round(yieldOwed);
        yieldOwed = 0;
        blowOwed = 0;
        rock.Notify_TookMiningDamage(yieldLast, driver);
        rock.HitPoints = 0;
        rock.DestroyMined(driver);
        if (vein)
        {
            foreach (IntVec3 next in GenAdj.AdjacentCells) Designator_MineVein.FloodFillDesignations(cell + next, map, rockDef);
        }
        map.mineStrikeManager.CheckStruckOre(cell, rockDef, driver);
        driver.records.Increment(RecordDefOf.CellsMined);
        if (MineStrikeManager.MineableIsVeryValuable(rockDef) && yieldDef != null) TaleRecorder.RecordTale(TaleDefOf.MinedValuable, driver, yieldDef);
        finished++;
        Current = DigOrder.None;
        int fell = before != null ? LiftWhatFell(map, CellRect.SingleCell(cell), before) : 0;
        if (Seen.Wants("vehicles.quarry-mined", Vehicle, rockDef.defName))
        {
            Seen.Note("vehicles.quarry-mined", Vehicle, rockDef.defName, variant: figures.purpose.ToString(),
                values: new List<KeyValuePair<string, double>> { new("yield", fell), new("share", QuarryRule.MachineYieldShare) });
        }
    }

    /// <summary>The stacks that can be hauled lying round some cells, and how many each holds: read before and after a face, a wall or a floor
    /// comes away, to tell what fell.</summary>
    Dictionary<Thing, int> StacksNear(Map map, CellRect cells)
    {
        var near = new Dictionary<Thing, int>();
        float radius = Props.yieldSearchRadius + Mathf.Max(cells.Width, cells.Height) / 2f;
        foreach (Thing thing in GenRadial.RadialDistinctThingsAround(cells.CenterCell, map, radius, useCenter: true))
        {
            if (thing.Spawned && thing.def.EverHaulable && thing.def.category == ThingCategory.Item) near[thing] = thing.stackCount;
        }
        return near;
    }

    /// <summary>Puts what fell since <paramref name="before"/> into the bucket and aims at the truck in reach; returns how many fell.</summary>
    int LiftWhatFell(Map map, CellRect cells, Dictionary<Thing, int> before)
    {
        int fell = 0;
        foreach (KeyValuePair<Thing, int> lot in StacksNear(map, cells))
        {
            int added = lot.Value - (before.TryGetValue(lot.Key, out int had) ? had : 0);
            if (added <= 0) continue;
            bucket.Add((lot.Key, added));
            fell += added;
        }
        if (bucket.Count > 0) AimAtTruck();
        return fell;
    }

    /// <summary>The stopped tipper in reach with most room, and the cell of it nearest the house; null with none.</summary>
    VehiclePawn? TruckInReach(CompPhobosToolArm arm, out IntVec3 at)
    {
        Vector3 pivot = arm.Pivot;
        VehiclePawn? best = null;
        at = IntVec3.Invalid;
        float bestRoom = 0f;
        foreach (VehiclePawn truck in MapVehicles.Of(Vehicle.Map, Vehicle.Faction))
        {
            if (truck == Vehicle || truck.GetComp<CompPhobosTipper>() is not { TakesALoadFromAbove: true } tipper) continue;
            IntVec3 cell = NearestCell(truck, pivot);
            if (!arm.Reaches(cell, pivot) || tipper.GatherRoomKilograms <= bestRoom) continue;
            best = truck;
            at = cell;
            bestRoom = tipper.GatherRoomKilograms;
        }
        return best;
    }

    /// <summary>The stopped tipper in reach with most room, for the bucketful; none, and the bucketful stays where it fell.</summary>
    void AimAtTruck()
    {
        IntVec3 at = IntVec3.Invalid;
        VehiclePawn? best = Arm is { } arm ? TruckInReach(arm, out at) : null;
        if (best == null)
        {
            ClearBucket();
            return;
        }
        bucketTruck = best;
        bucketCell = at;
    }

    /// <summary>
    /// Swings the bucketful into the truck: the balance rule's safe lift at that reach and turn, beyond the tool's own weight, and the truck's
    /// room bound how much goes in (QuarryRule.CountIntoTruck, the grab's own rule), through Vehicle Framework's own cargo call. Past the chart,
    /// nothing is lifted and it says so once. What is left lies where it fell.
    /// </summary>
    void EmptyBucket(CompPhobosToolArm arm)
    {
        VehiclePawn? truck = bucketTruck;
        CompPhobosTipper? tipper = truck?.GetComp<CompPhobosTipper>();
        if (truck == null || tipper is not { TakesALoadFromAbove: true } || !arm.Reaches(bucketCell))
        {
            ClearBucket();
            return;
        }
        double kilograms = 0;
        foreach ((Thing thing, int count) in bucket)
        {
            if (thing.Spawned) kilograms += System.Math.Min(count, thing.stackCount) * thing.GetStatValue(StatDefOf.Mass);
        }
        double safe = arm.SafeLiftInto(bucketCell, kilograms, out BalanceVerdict verdict);
        if (verdict == BalanceVerdict.CannotLift)
        {
            if (!toldTooFar)
            {
                toldTooFar = true;
                Messages.Message("PhobosDigRun_TooFarToLift".Translate(Vehicle.LabelShort.Named("VEHICLE"), truck.LabelShort.Named("TRUCK")).Resolve(),
                    new LookTargets(Vehicle, truck), MessageTypeDefOf.CautionInput, historical: false);
            }
            NoteLoad(truck, 0, 0, verdict);
            PassBucket();
            ClearBucket();
            return;
        }
        int units = 0;
        float moved = 0f;
        foreach ((Thing thing, int count) in bucket)
        {
            if (!thing.Spawned || safe <= 0) continue;
            float unit = thing.GetStatValue(StatDefOf.Mass);
            int n = QuarryRule.CountIntoTruck(System.Math.Min(count, thing.stackCount), unit, safe, tipper.GatherRoomKilograms);
            if (n <= 0) continue;
            int put = truck.AddOrTransfer(thing, n);
            units += put;
            moved += put * unit;
            safe -= put * unit;
        }
        if (units > 0)
        {
            loadedThisRun += units;
            loadedKilograms += moved;
            VehicleWorkSounds.Play(truck, "Slide");
        }
        NoteLoad(truck, units, moved, verdict);
        ClearBucket();
    }

    void NoteLoad(VehiclePawn truck, int units, float kilograms, BalanceVerdict verdict)
    {
        if (!Seen.Wants("vehicles.quarry-loaded", Vehicle, verdict.ToString())) return;
        Seen.Note("vehicles.quarry-loaded", Vehicle, truck.def.defName, variant: verdict.ToString(),
            values: new List<KeyValuePair<string, double>> { new("units", units), new("kg", kilograms) });
    }

    void ClearBucket()
    {
        bucket.Clear();
        bucketTruck = null;
        bucketCell = IntVec3.Invalid;
    }

    // ---- The end ----

    void End(DigEnd why, string? reason = null)
    {
        if (phase == DigPhase.Idle) return;
        DigPhase was = phase;
        phase = DigPhase.Idle;
        Current = DigOrder.None;
        groundNow = null;
        ClearBucket();
        Quiet();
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
        string said = "PhobosDigRun_Ended".Translate(name, finished.Named("COUNT"), because.Named("REASON")).Resolve();
        if (loadedThisRun > 0) said += " " + "PhobosDigRun_EndedLoaded".Translate(loadedThisRun.Named("COUNT"), loadedKilograms.ToString("N0").Named("MASS")).Resolve();
        Messages.Message(said, Vehicle, why == DigEnd.Done ? MessageTypeDefOf.TaskCompletion : MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("vehicles.dig-run.end", Vehicle, why.ToString()))
        {
            Seen.Note("vehicles.dig-run.end", Vehicle, why.ToString(), variant: why.ToString(),
                values: new List<KeyValuePair<string, double>> { new("finished", finished), new("work", workDone), new("loaded", loadedThisRun) });
        }
        workDone = 0f;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        StopWaiting(false);
        if (Running)
        {
            phase = DigPhase.Idle;
            Current = DigOrder.None;
            ClearBucket();
            Quiet();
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
        Scribe_Values.Look(ref targetCell, SavePrefix + "TargetCell", IntVec3.Invalid);
        Scribe_Values.Look(ref targetWork, SavePrefix + "TargetWork");
        Scribe_Values.Look(ref orderWorkDone, SavePrefix + "OrderWork");
        Scribe_Values.Look(ref finished, SavePrefix + "Finished");
        Scribe_Values.Look(ref workDone, SavePrefix + "WorkDone");
        Scribe_Values.Look(ref loadedThisRun, SavePrefix + "Loaded");
        Scribe_Values.Look(ref loadedKilograms, SavePrefix + "LoadedKg");
        // A save from before F3 holds a thing in hand and no kind of work: the kind is the thing's own.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && target != null && targetWork == ToolWork.Dug && target is Mineable) targetWork = ToolWork.Rock;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // The call for a driver is not saved with the map: one waiting when the game was saved calls again, as a field run's does. Here,
        // not as the save is read (Framework 0.802.1): the machine is on no map yet then, so the call went nowhere and nobody ever came.
        if (waiting) DriverCalls.Call(Vehicle.Map, this, true);
    }

    public override string CompInspectStringExtra()
    {
        if (phase == DigPhase.Digging && Arm is { WantedTool: { } want, QuickSwapPossible: true })
            return "PhobosDigRun_LineChangingTool".Translate(want.LabelNoCount.Named("TOOL")).Resolve();
        DigOrder order = Current;
        return phase switch
        {
            DigPhase.ToStand => "PhobosDigRun_LineToStand".Translate().Resolve(),
            DigPhase.Digging when bucketTruck != null => "PhobosDigRun_LineLoading".Translate(bucketTruck.LabelShort.Named("TRUCK")).Resolve(),
            DigPhase.Digging when target is Frame frame => "PhobosDigRun_LineDigging".Translate(frame.def.entityDefToBuild.label.Named("WHAT"),
                ((float)DigRule.Progress(frame.workDone, frame.WorkToBuild)).ToStringPercent().Named("DONE"), (groundNow?.label ?? "").Named("GROUND")).Resolve(),
            DigPhase.Digging when order.Work == ToolWork.Rock && target is Mineable rock => "PhobosDigRun_LineQuarrying".Translate(rock.def.label.Named("WHAT"),
                ((float)DigRule.Progress(rock.MaxHitPoints - rock.HitPoints, rock.MaxHitPoints)).ToStringPercent().Named("DONE")).Resolve(),
            DigPhase.Digging when order.Work == ToolWork.Demolish && target is Building building => "PhobosDigRun_LineDemolishing".Translate(
                building.LabelShort.Named("WHAT"), ((float)DigRule.Progress(orderWorkDone, DemolishWork(building))).ToStringPercent().Named("DONE")).Resolve(),
            DigPhase.Digging when order.Work == ToolWork.Floor && targetCell.IsValid => "PhobosDigRun_LineFloor".Translate(
                (Vehicle.Map.terrainGrid.TerrainAt(targetCell)?.label ?? "").Named("WHAT"),
                ((float)DigRule.Progress(orderWorkDone, DigRule.FloorRemovalWork)).ToStringPercent().Named("DONE")).Resolve(),
            DigPhase.Digging when order.Work == ToolWork.Gather && target != null => "PhobosDigRun_LineGathering".Translate(target.LabelShort.Named("WHAT")).Resolve(),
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

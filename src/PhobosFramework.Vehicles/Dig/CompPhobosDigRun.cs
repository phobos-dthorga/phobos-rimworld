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
/// A machine digging by order (Framework 0.787.0; docs/development/vehicle-excavator.md, "2. Dig ground", slice F1), and quarrying (Framework
/// 0.796.0, "1. Quarry rock and load tippers", slice F2). The orders are the game's own: a frame or blueprint of anything the digging list names
/// (a grave, a dock basin, any mod's dug terrain), and rock marked with Mine or Mine Vein. The run drives to a place from which some are in the
/// arm's reach, turns the house to each and works it: a dug order takes its work as a builder's, finished with its driver as the builder; a rock
/// face takes the game's own mining damage, and its last blow is the game's own, so the yield, struck-ore letters and records come out as for a
/// pick, at the driver's own mining yield times the machine's share (QuarryRule.MachineYieldShare, the owner's choice of a machine loss). A tool
/// that keeps what it digs (a bucket) then swings it into a stopped tipper in reach, within the balance rule's safe lift and the truck's room
/// (GrabRule's count); otherwise, or with no truck, it lies where it fell. People may dig or mine beside it: it reserves nothing. It asks the
/// machine whether it can work and how fast, never whether an engine runs. One driver at the levers: the digging is one pair of hands.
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

    /// <summary>Whether its tool worked in the last few seconds: what its engine and hydraulics work for.</summary>
    public bool Digging => phase == DigPhase.Digging && Find.TickManager.TicksGame - lastDugTick <= Props.digTicks * 2;

    /// <summary>How much more its tool heats the hydraulic oil while it works (Framework 0.796.0): a breaker's hammering; read by Input_ToolHeat.</summary>
    public float ToolHeat => Digging ? Arm?.ToolFigures?.oilHeat ?? 0f : 0f;

    // ---- What it asks of the engine and the hydraulics (IVehicleEngineDemand) ----

    public bool WantsEngine => phase == DigPhase.Digging;

    public float EngineDemand => Digging ? Props.engineDemand : 0.15f;

    public bool WorksHydraulics => Digging;

    public float GroundDust => Digging ? groundNow?.dust ?? 1f : 1f;

    // ---- What it may dig ----

    /// <summary>Whether this is an order it may work now: the player's dug order with nothing left to bring, or rock marked to mine.</summary>
    static bool Diggable(Thing thing)
    {
        if (thing.Destroyed || !thing.Spawned) return false;
        if (thing is Mineable rock) return Marked(rock);
        if (thing.Faction != Faction.OfPlayer || thing.IsForbidden(Faction.OfPlayer)) return false;
        if (thing is Frame frame) return Digging_IsDug(frame.def.entityDefToBuild) && frame.IsCompleted();
        if (thing is Blueprint_Build blueprint) return Digging_IsDug(blueprint.def.entityDefToBuild) && blueprint.TotalMaterialCost().Count == 0;
        return false;
    }

    /// <summary>Whether a rock is marked with the game's Mine or Mine Vein order.</summary>
    static bool Marked(Mineable rock)
    {
        DesignationManager marks = rock.Map.designationManager;
        return marks.DesignationAt(rock.Position, DesignationDefOf.Mine) != null || marks.DesignationAt(rock.Position, DesignationDefOf.MineVein) != null;
    }

    static bool Digging_IsDug(BuildableDef? def) => Phobos.Framework.Machines.Digging.IsDug(def);

    /// <summary>Every order on the map it may work, from the game's own lists of frames, blueprints and mining marks.</summary>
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
        foreach (Thing rock in MarkedRock(map, DesignationDefOf.Mine)) yield return rock;
        foreach (Thing rock in MarkedRock(map, DesignationDefOf.MineVein)) yield return rock;
    }

    static IEnumerable<Thing> MarkedRock(Map map, DesignationDef mark)
    {
        foreach (Designation designation in map.designationManager.SpawnedDesignationsOfDef(mark))
        {
            if (designation.target.Cell.GetFirstMineable(map) is { Spawned: true } rock) yield return rock;
        }
    }

    /// <summary>The kind of ground an order is: a rock face by its rock, a dug order by the terrain under it.</summary>
    static PhobosGroundKindDef? GroundOf(Thing order, IntVec3 cell) =>
        order is Mineable rock ? Phobos.Framework.Machines.Digging.KindOfMineable(rock.def) : Phobos.Framework.Machines.Digging.KindAt(cell, order.Map);

    /// <summary>Whether its tool can work this order at all: a dug order wants a digging tool; a rock face any tool with a rate on its rock.</summary>
    static bool ToolWorks(PhobosToolExtension figures, Thing order, IntVec3 cell)
    {
        if (order is not Mineable && figures.purpose != ToolPurpose.Digging) return false;
        return figures.RateOn(GroundOf(order, cell)) > 0f;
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

    /// <summary>Why it cannot work at all now, or null: its tool, its circuit, its hydraulics. Asked of the machine: can it work, never is an engine on.</summary>
    string? CannotWork()
    {
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        if (Arm is not { } arm || arm.Tool == null) return "PhobosDigRun_NoTool".Translate(name).Resolve();
        if (arm.ToolFigures is not { purpose: ToolPurpose.Digging or ToolPurpose.Breaking })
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
        if (!Orders(Vehicle.Map).Any()) return "PhobosDigRun_NothingMarked".Translate().Resolve();
        if (Arm?.ToolFigures is { } figures && !Orders(Vehicle.Map).Any(o => ToolWorks(figures, o, o.Position))) return ToolFitsNothing();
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
        ClearBucket();
        toldTooFar = false;
        loadedThisRun = 0;
        loadedKilograms = 0f;
        List<Thing> orders = Orders(Vehicle.Map).ToList();
        Messages.Message("PhobosDigRun_Started".Translate(Vehicle.LabelShort.Named("VEHICLE"), orders.Count.Named("COUNT")).Resolve(), Vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
        WarnOfRoof(orders);
        if (Seen.Wants("vehicles.dig-run.start", Vehicle)) Seen.Note("vehicles.dig-run.start", Vehicle, values: new List<KeyValuePair<string, double>> { new("orders", orders.Count) });
        NextStand();
    }

    /// <summary>Warns, once at the start, of marked rock under a mountain's roof: mining out its support brings a roof down for a machine as for a
    /// pick. It does not stop the player (the design's "Thick mountain roof can still come down").</summary>
    void WarnOfRoof(List<Thing> orders)
    {
        Map map = Vehicle.Map;
        int underRoof = 0;
        Thing? first = null;
        foreach (Thing order in orders)
        {
            if (order is not Mineable || map.roofGrid.RoofAt(order.Position) is not { isThickRoof: true }) continue;
            underRoof++;
            first ??= order;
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

    /// <summary>Digs on where it stands if any order is in reach; otherwise drives to the nearest order it can stand within reach of.</summary>
    void NextStand()
    {
        CompPhobosToolArm? arm = Arm;
        if (arm?.ToolFigures is not { } figures)
        {
            End(DigEnd.Tool);
            return;
        }
        // Only what its tool can work: a breaker passes graves by, and a bucket stone it cannot bite.
        List<Thing> orders = Orders(Vehicle.Map).Where(o => !outOfReach.Contains(o.thingIDNumber) && ToolWorks(figures, o, o.Position)).ToList();
        if (orders.Count == 0)
        {
            if (outOfReach.Count == 0 && Orders(Vehicle.Map).Any()) End(DigEnd.Tool, ToolFitsNothing());
            else End(outOfReach.Count > 0 ? DigEnd.NoWay : DigEnd.Done);
            return;
        }
        if (orders.Any(o => arm.Reaches(NearestCell(o, arm.Pivot))))
        {
            phase = DigPhase.Digging;
            return;
        }
        // Where its body may not stand: on ground still marked to dig, or the dug pit fills under it. Rock stands in its own way.
        var marked = new HashSet<IntVec3>();
        foreach (Thing order in orders)
        {
            foreach (IntVec3 cell in order.OccupiedRect()) marked.Add(cell);
        }
        IntVec3 from = Vehicle.Position;
        int ring = Mathf.Max(1, Mathf.FloorToInt(arm.Reach - 0.5f));
        foreach (Thing order in orders.OrderBy(o => o.Position.DistanceToSquared(from)).Take(12))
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
        // The house turns smoothly between digs: one small sum a tick, and only while digging; towards the truck while a bucketful is on its way.
        if (Arm is { } arm)
        {
            if (bucketCell.IsValid) arm.TurnTo(bucketCell, 1);
            else if (target is { Spawned: true }) arm.TurnTo(NearestCell(target, arm.Pivot), 1);
        }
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

    /// <summary>One dig: a bucketful swung into its truck first, then the nearest order in reach, by its ground, at the machine's power to work
    /// and the tool's sharpness.</summary>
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
        if (bucketCell.IsValid)
        {
            // The house swings to the truck before the bucket opens over its body.
            if (!arm.TurnTo(bucketCell, 0)) return;
            EmptyBucket(arm);
            return;
        }
        PhobosToolExtension figures = arm.ToolFigures!;
        if (target == null || !Diggable(target) || !arm.Reaches(NearestCell(target, arm.Pivot))) target = NextInReach(arm, figures);
        if (target == null)
        {
            NextStand();
            return;
        }
        IntVec3 cell = NearestCell(target, arm.Pivot);
        if (!arm.TurnTo(cell, 0)) return;
        groundNow = GroundOf(target, cell);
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
        double power = Systems?.PowerToWorkEach ?? 1f;
        if (target is Mineable rock)
        {
            Quarry(driver, rock, arm, figures, rate, grade, power);
            return;
        }
        double pace = DigRule.DriverPace(driver.GetStatValue(StatDefOf.ConstructionSpeed), grade);
        double work = DigRule.Work(Props.digTicks, rate, pace, power, arm.Sharpness);
        if (work <= 0) return;
        lastDugTick = Find.TickManager.TicksGame;
        // Wear for the time the bucket worked, at the pace it worked, on this ground (ToolWearRule by hardness).
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        driver.skills?.Learn(SkillDefOf.Construction, 0.25f * Props.digTicks);
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
        AddWork(driver, (float)work);
    }

    /// <summary>The order in reach nearest the way the house points, so it works along a trench or a face rather than to and fro.</summary>
    Thing? NextInReach(CompPhobosToolArm arm, PhobosToolExtension figures)
    {
        Vector3 pivot = arm.Pivot;
        Thing? best = null;
        double bestTurn = double.MaxValue;
        foreach (Thing order in Orders(Vehicle.Map))
        {
            if (outOfReach.Contains(order.thingIDNumber)) continue;
            IntVec3 cell = NearestCell(order, pivot);
            if (!arm.Reaches(cell, pivot) || !ToolWorks(figures, order, cell)) continue;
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
        lastDugTick = Find.TickManager.TicksGame;
        arm.Wear(Props.digTicks / (double)GenDate.TicksPerHour, pace * power, groundNow);
        // The game's own mining skill gain for a miner at work, over the same ticks.
        driver.skills?.Learn(SkillDefOf.Mining, 0.07f * Props.digTicks);
        VehicleWorkSounds.Loop(Vehicle, "Dig", true);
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
        Dictionary<Thing, int>? before = figures.loadsWhatItDigs && yieldDef != null ? YieldNear(map, cell, yieldDef) : null;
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
        target = null;
        int fell = 0;
        if (before != null)
        {
            foreach (KeyValuePair<Thing, int> lot in YieldNear(map, cell, yieldDef!))
            {
                int added = lot.Value - (before.TryGetValue(lot.Key, out int had) ? had : 0);
                if (added <= 0) continue;
                bucket.Add((lot.Key, added));
                fell += added;
            }
            if (bucket.Count > 0) AimAtTruck();
        }
        if (Seen.Wants("vehicles.quarry-mined", Vehicle, rockDef.defName))
        {
            Seen.Note("vehicles.quarry-mined", Vehicle, rockDef.defName, variant: figures.purpose.ToString(),
                values: new List<KeyValuePair<string, double>> { new("yield", fell), new("share", QuarryRule.MachineYieldShare) });
        }
    }

    /// <summary>The stacks of a yield lying round a cell, and how many each holds: read before and after a face comes down, to tell what fell.</summary>
    Dictionary<Thing, int> YieldNear(Map map, IntVec3 cell, ThingDef yieldDef)
    {
        var near = new Dictionary<Thing, int>();
        foreach (Thing thing in GenRadial.RadialDistinctThingsAround(cell, map, Props.yieldSearchRadius, useCenter: true))
        {
            if (thing.def == yieldDef && thing.Spawned) near[thing] = thing.stackCount;
        }
        return near;
    }

    /// <summary>The stopped tipper in reach with most room, and the cell of it nearest the house; none, and the bucketful stays where it fell.</summary>
    void AimAtTruck()
    {
        CompPhobosToolArm? arm = Arm;
        if (arm == null)
        {
            ClearBucket();
            return;
        }
        Vector3 pivot = arm.Pivot;
        VehiclePawn? best = null;
        IntVec3 bestCell = IntVec3.Invalid;
        float bestRoom = 0f;
        foreach (VehiclePawn truck in MapVehicles.Of(Vehicle.Map, Vehicle.Faction))
        {
            if (truck == Vehicle || truck.GetComp<CompPhobosTipper>() is not { TakesALoadFromAbove: true } tipper) continue;
            IntVec3 cell = NearestCell(truck, pivot);
            if (!arm.Reaches(cell, pivot) || tipper.GatherRoomKilograms <= bestRoom) continue;
            best = truck;
            bestCell = cell;
            bestRoom = tipper.GatherRoomKilograms;
        }
        if (best == null)
        {
            ClearBucket();
            return;
        }
        bucketTruck = best;
        bucketCell = bestCell;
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
        target = null;
        groundNow = null;
        ClearBucket();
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
            target = null;
            ClearBucket();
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
        Scribe_Values.Look(ref loadedThisRun, SavePrefix + "Loaded");
        Scribe_Values.Look(ref loadedKilograms, SavePrefix + "LoadedKg");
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
        return phase switch
        {
            DigPhase.ToStand => "PhobosDigRun_LineToStand".Translate().Resolve(),
            DigPhase.Digging when bucketTruck != null => "PhobosDigRun_LineLoading".Translate(bucketTruck.LabelShort.Named("TRUCK")).Resolve(),
            DigPhase.Digging when target is Frame frame => "PhobosDigRun_LineDigging".Translate(frame.def.entityDefToBuild.label.Named("WHAT"),
                ((float)DigRule.Progress(frame.workDone, frame.WorkToBuild)).ToStringPercent().Named("DONE"), (groundNow?.label ?? "").Named("GROUND")).Resolve(),
            DigPhase.Digging when target is Mineable rock => "PhobosDigRun_LineQuarrying".Translate(rock.def.label.Named("WHAT"),
                ((float)DigRule.Progress(rock.MaxHitPoints - rock.HitPoints, rock.MaxHitPoints)).ToStringPercent().Named("DONE")).Resolve(),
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

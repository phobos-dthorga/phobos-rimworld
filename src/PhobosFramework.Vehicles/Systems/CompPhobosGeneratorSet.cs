using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Machines;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

[DefOf]
public static class GeneratorDefOf
{
    public static VehicleStatDef Phobos_GeneratorOutput = null!;
    public static VehicleStatDef Phobos_GeneratorBuffer = null!;
    public static VehicleStatDef Phobos_CableReach = null!;
    public static VehicleStatDef Phobos_RigStability = null!;
    public static VehicleStatDef Phobos_RigControl = null!;
    public static VehicleStatDef Phobos_HeatRecovery = null!;
    public static VehicleStatDef Phobos_ServiceLeadReach = null!;
    /// <summary>Watts of the output won back from the exhaust, which burn no fuel (Framework 0.377.0; the exhaust turbo-generator).</summary>
    public static VehicleStatDef Phobos_RecoveredWatts = null!;

    static GeneratorDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GeneratorDefOf));
}

/// <summary>Makes a truck a generator set: set up beside a grid (or over power conduits), it feeds the grid from its engine through a cable
/// end, with a battery buffer, recovered heat and a service lead to another vehicle. Goes on the VehicleDef, which needs
/// <c>Phobos_GeneratorOutput</c> (the power it makes; <c>baseWatts</c> only scales the fuel), <c>Phobos_RigStability</c> and
/// <c>Phobos_RigControl</c> in its <c>vehicleStats</c>. It burns fuel on its own curve, never the engine model's.</summary>
public class CompProperties_PhobosGeneratorSet : VehicleCompProperties
{
    /// <summary>The small building set down on the grid when the truck sets up, which carries its power: use the Framework's
    /// <c>Phobos_GeneratorStub</c>. Required.</summary>
    public ThingDef? cableEndDef;
    /// <summary>Authored; see docs/development/vehicle-generator-set.md for how these sit against the game's own generator.</summary>
    public float baseWatts = 1200f;
    public float outputFloorWatts = 240f;
    public float idleFuelPerDay = 1.5f;
    public float fullFuelPerDay = 9f;
    /// <summary>Heat per second for each watt recovered: the game's own heater gives 21 a second for 175 W.</summary>
    public float heatPerSecondPerWatt = 21f / 175f;
    /// <summary>Recovered heat stops when the room reaches this, the game's heater's own default target.</summary>
    public float heatTargetCelsius = 21f;
    public float stabilityFloor = 0.5f;
    public float controlFloor = 0.5f;
    /// <summary>Parts without which no power is made, whatever the average says.</summary>
    public List<string> vitalParts = new();
    /// <summary>Part without which the cable cannot be run out.</summary>
    public string reelPart = "CableReel";
    public GraphicDataOverlay? setUpOverlay;
    /// <summary>Loops at the truck while it is set up and its engine runs; null for silence.</summary>
    public SoundDef? runningSound;

    public CompProperties_PhobosGeneratorSet() => compClass = typeof(CompPhobosGeneratorSet);
}

/// <summary>The power comp of the cable end. Its output is set by the truck on the rare tick, so the building itself never ticks.</summary>
public sealed class CompPhobosGeneratorStub : CompPowerPlant
{
    public void SetOutput(float watts) => PowerOutput = watts;
}

/// <summary>
/// A generator truck (docs/development/vehicle-generator-set.md). The game's power code takes only buildings, so setting up spawns a cable end, a small building of ours on the
/// net, and the truck sets its output each rare tick from its fuel, its health and what the net draws. Gizmos read this and call its service methods.
/// </summary>
public class CompPhobosGeneratorSet : CompPhobosSetUp, IVehicleEngineDemand, IVehicleBatteryDrive
{
    const float DaysPerRareTick = GenTicks.TickRareInterval / (float)GenDate.TicksPerDay;

    Building? cableEnd;
    /// <summary>The power conduits laid beneath the set when it is set up to join through them (Framework 0.107.0; owner, 13 Nov 2026), the game's own hidden
    /// conduit since 0.108.1 (visible ones laid before are swapped at the next look), taken up when it packs up. Empty when the cable end was run out instead.</summary>
    PipeUnderlay conduits = new();
    float buffer;
    /// <summary>The vehicle the service lead runs to (Framework 0.101.0), or null.</summary>
    VehiclePawn? leadTo;
    /// <summary>The player's switch: drive on the battery buffer with the engine off (Framework 0.104.0, the hybrid).</summary>
    bool batteryDriveOn;
    // Derived, never saved: the buffer's size (a stat, read on the rare tick so the per-tick questions stay cheap), where the set stood at the
    // last rare tick (the cells moved on the battery are counted from it), and whether it was on the battery then.
    float capacityCached = -1f;
    IntVec3 lastCell = IntVec3.Invalid;
    bool wasOnBattery;

    // Derived on the rare tick, never saved.
    bool running;
    float load;
    float outputWatts;
    string? fault;
    HeatState heat;
    float leadWatts;
    /// <summary>The ground jammer's watts this rare tick (Framework 0.227.0): it jams only while it gets all it asks.</summary>
    float jammerWatts;
    /// <summary>What the jammer mast jams, the player's switch (Framework 0.355.0, EW11). Radar for a set from before it, as it was.</summary>
    GroundJamMode jamMode = GroundJamMode.Radar;

    enum HeatState { None, Warming, WarmEnough, Outdoors }
    readonly SustainedSound runningLoop = new();

    public CompProperties_PhobosGeneratorSet Props => (CompProperties_PhobosGeneratorSet)props;
    protected override string DeployedSaveKey => "PhobosGeneratorDeployed";
    protected override GraphicDataOverlay? SetUpLook => Props.setUpOverlay;
    protected override string SetUpRefusal => "PhobosVehicleSystems_GenSetUpRefusal".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    public bool WantsEngine => deployed && running && !stalled;
    public float EngineDemand => load;
    /// <summary>The generator set keeps its own fuel curve (owner, 18 Nov 2026): the engine model never burns for it.</summary>
    public bool FuelFromModel => false;

    /// <summary>It turns a shaft, not the hydraulics (Framework 0.784.0).</summary>
    public bool WorksHydraulics => false;
    public int CableReach => (int)Vehicle.GetStatValue(GeneratorDefOf.Phobos_CableReach);
    float BufferCapacity => Vehicle.GetStatValue(GeneratorDefOf.Phobos_GeneratorBuffer);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref cableEnd, "PhobosGeneratorCableEnd");
        Scribe_Deep.Look(ref conduits, "PhobosGeneratorConduits");
        conduits ??= new PipeUnderlay();
        Scribe_Values.Look(ref buffer, "PhobosGeneratorBuffer");
        Scribe_References.Look(ref leadTo, "PhobosServiceLeadTo");
        Scribe_Values.Look(ref batteryDriveOn, "PhobosGeneratorBatteryDrive");
        Scribe_Values.Look(ref jamMode, "PhobosGeneratorJamMode", GroundJamMode.Radar);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            if (deployed) ShowSetUp(true);
        });
        if (leadTo != null) ServiceLeads.Note(leadTo, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // Leaving the map, for a caravan or a launch, or being destroyed, takes the cable with it.
        ClearSetUp();
        base.PostDeSpawn(map, mode);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        capacityCached = BufferCapacity;
        if (deployed) UpdatePower();
        else BatteryStep();
        if (leadTo != null) KeepLead();
    }

    // ---- The hybrid: driving on the battery buffer (Framework 0.104.0; owner, 12 Nov 2026) ----

    float Capacity => capacityCached >= 0f ? capacityCached : capacityCached = BufferCapacity;
    public bool BufferFitted => Capacity > 0f;
    public float BufferCharge => buffer;
    public bool BatteryDriveOn => batteryDriveOn;
    bool TankEmpty => Vehicle.CompFueledTravel is { EmptyTank: true };
    public bool CanCreep => !deployed && BufferFitted && BatteryDriveRule.CanCreep(buffer, Rules.batteryDriveWattDaysPerCell);
    /// <summary>On the battery: switched to it, or out of fuel with charge left. A set-up set never drives.</summary>
    public bool OnBattery => CanCreep && (batteryDriveOn || TankEmpty);
    public float SpeedFactor => Rules.batteryDriveSpeedFactor;
    /// <summary>The cells the buffer's charge carries the set now.</summary>
    public int CellsLeft => (int)BatteryDriveRule.CellsLeft(buffer, Rules.batteryDriveWattDaysPerCell);

    /// <summary>The player's switch. Says what it did, and why it cannot drive on the battery now if it cannot.</summary>
    public void SetBatteryDrive(bool on)
    {
        batteryDriveOn = on;
        if (!on)
        {
            Tell("PhobosVehicleSystems_BatteryDriveOff".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
            return;
        }
        Tell(CanCreep
            ? "PhobosVehicleSystems_BatteryDriveOn".Translate(Vehicle.LabelShort.Named("VEHICLE"), CellsLeft.Named("CELLS")).Resolve()
            : "PhobosVehicleSystems_BatteryDriveOnFlat".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
    }

    /// <summary>On the rare tick while not set up: the cells moved on the battery spend it; the running engine fills it.</summary>
    void BatteryStep()
    {
        if (!BufferFitted || !Vehicle.Spawned)
        {
            lastCell = IntVec3.Invalid;
            wasOnBattery = false;
            return;
        }
        bool on = OnBattery;
        if (on && lastCell.IsValid && Vehicle.Position != lastCell)
        {
            buffer = BatteryDriveRule.Drain(buffer, lastCell.DistanceTo(Vehicle.Position), Rules.batteryDriveWattDaysPerCell);
        }
        else if (!on && CompPhobosVehicleSystems.Of(Vehicle) is { EngineRunning: true } && !TankEmpty)
        {
            buffer = BatteryDriveRule.Charge(buffer, Capacity, Rules.batteryDriveChargeWatts, DaysPerRareTick);
        }
        bool nowOn = OnBattery;
        if (wasOnBattery && !nowOn && !BatteryDriveRule.CanCreep(buffer, Rules.batteryDriveWattDaysPerCell))
        {
            // Just ran flat: with fuel the engine takes over (the next draft starts it); without, the set stops where it is.
            if (TankEmpty)
            {
                if (Vehicle.Drafted) Vehicle.ignition.Drafted = false;
                Tell("PhobosVehicleSystems_BatteryDriveFlatStopped".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NegativeEvent);
                Seen.Note("vehicles.battery-drive", Vehicle, "flat, stopped", "flat-stopped");
            }
            else
            {
                Tell("PhobosVehicleSystems_BatteryDriveFlatEngine".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.CautionInput);
                Seen.Note("vehicles.battery-drive", Vehicle, "flat, the engine takes over", "engine");
            }
        }
        // Seen in play (Framework 0.293.0, row 72): moving on the battery alone, and what follows when it runs flat (above).
        if (nowOn) Seen.Note("vehicles.battery-drive", Vehicle, "moving on the battery", "moving");
        wasOnBattery = nowOn;
        lastCell = Vehicle.Position;
    }

    // ---- Services the gizmos call ----

    /// <summary>Why it cannot set up now, or null.</summary>
    public string? CannotDeploy()
    {
        if (!Vehicle.Spawned) return "PhobosVehicleSystems_GenNotOnMap".Translate().Resolve();
        if (CrewAndEngineRefusal() is { } crew) return crew;
        if (StillMoving) return "PhobosVehicleSystems_GenStopFirst".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Vehicle.GetStatValue(GeneratorDefOf.Phobos_RigStability) < Props.stabilityFloor) return "PhobosVehicleSystems_GenOutriggers".Translate().Resolve();
        if (Vehicle.GetStatValue(GeneratorDefOf.Phobos_RigControl) < Props.controlFloor) return "PhobosVehicleSystems_GenControls".Translate().Resolve();
        VehicleComponent? reel = Vehicle.statHandler.GetComponent(Props.reelPart);
        if (reel != null && reel.Health <= 0f) return "PhobosVehicleSystems_GenReelGone".Translate().Resolve();
        return null;
    }

    /// <summary>Whether the cable end can be put down on this cell.</summary>
    public bool CanPlaceCableAt(IntVec3 cell) => CellClearFor(cell, CableReach);

    /// <summary>Every cell the cable can reach, for the outline while choosing.</summary>
    public List<IntVec3> CableCells()
    {
        CellRect around = Vehicle.OccupiedRect().ExpandedBy(System.Math.Max(1, CableReach)).ClipInsideMap(Vehicle.Map);
        return around.Cells.Where(CanPlaceCableAt).ToList();
    }

    /// <summary>The best adjacent cell for a short cable: beside a conduit if one is there, or else invalid if none is clear.</summary>
    public IntVec3 BestCableCell() => BestAdjacentCell();

    public void SetUp(IntVec3 cell)
    {
        string? refused = CannotDeploy();
        if (refused == null && !CanPlaceCableAt(cell)) refused = "PhobosVehicleSystems_GenNoCell".Translate().Resolve();
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        PlaceCableEnd(cell);
        Tell("PhobosVehicleSystems_GenSetUp".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.SilentInput);
    }

    // ---- Joining through conduits beneath it (Framework 0.107.0; owner, 13 Nov 2026: an option beside the cable end; hidden conduits from 0.108.1) ----

    /// <summary>
    /// The cell under the set for its junction box when it joins through conduits beneath it: one with no conduit or building on it, beside a conduit outside the
    /// set if there is one (so the join is plain to see), else under its middle, else any free one. Invalid if every cell is taken.
    /// </summary>
    IntVec3 JunctionCellBeneath()
    {
        Map map = Vehicle.Map;
        CellRect footprint = Vehicle.OccupiedRect();
        bool Free(IntVec3 c) => c.InBounds(map) && c.GetTransmitter(map) == null && c.GetEdifice(map) == null;
        IntVec3 best = IntVec3.Invalid;
        foreach (IntVec3 cell in footprint)
        {
            if (!Free(cell)) continue;
            foreach (IntVec3 side in GenAdj.CardinalDirections)
            {
                IntVec3 outside = cell + side;
                if (!footprint.Contains(outside) && outside.InBounds(map) && outside.GetTransmitter(map) != null) return cell;
            }
            if (!best.IsValid || cell == Vehicle.Position) best = cell;
        }
        return best;
    }

    /// <summary>Why it cannot set up to join through conduits beneath it now, or null.</summary>
    public string? CannotSetUpBeneath()
    {
        if (CannotDeploy() is { } refused) return refused;
        return JunctionCellBeneath().IsValid ? null : "PhobosVehicleSystems_GenBeneathNoCell".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>Sets up with its junction box under it and the game's power conduit laid across the rest of its footprint, so a conduit touching any side
    /// joins its power, as a building on a conduit run does. The conduits are taken up when it packs up.</summary>
    public void SetUpBeneath()
    {
        if (CannotSetUpBeneath() is { } refused)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        Map map = Vehicle.Map;
        PlaceCableEnd(JunctionCellBeneath());
        conduits.Fill(Vehicle.OccupiedRect(), map, cell => cell.GetTransmitter(map) != null, VehicleConduits.MakeConduit);
        UpdatePower();
        Tell("PhobosVehicleSystems_GenSetUpBeneath".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.SilentInput);
    }

    void PlaceCableEnd(IntVec3 cell)
    {
        Thing placed = ThingMaker.MakeThing(Props.cableEndDef);
        placed.SetFaction(Vehicle.Faction);
        cableEnd = (Building)GenSpawn.Spawn(placed, cell, Vehicle.Map);
        deployed = true;
        ShowSetUp(true);
        VehicleWorkSounds.Play(Vehicle, "SetUp");
        UpdatePower();
    }

    public void PackUp()
    {
        ClearSetUp();
        VehicleWorkSounds.Play(Vehicle, "PackUp", "SetUp");
        Tell("PhobosVehicleSystems_GenPackedUp".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.SilentInput);
    }

    // ---- The work ----

    void ClearSetUp()
    {
        if (leadTo != null) TakeInLead("PhobosVehicleSystems_LeadPackedUp".Translate(Vehicle.LabelShort.Named("SOURCE")).Resolve());
        deployed = false;
        running = false;
        load = 0f;
        outputWatts = 0f;
        fault = null;
        runningLoop.End();
        ShowSetUp(false);
        if (cableEnd is { Destroyed: false }) cableEnd.Destroy(DestroyMode.Vanish);
        cableEnd = null;
        conduits.Clear();
    }

    /// <summary>What it can offer now, and if nothing, why.</summary>
    float Offered(out string? why)
    {
        why = null;
        // Its engine stopped under it (ran dry or switched off): nothing is made until someone aboard starts it again. The battery buffer still
        // holds the grid up meanwhile, as it does when the engine cannot run.
        if (stalled)
        {
            why = StalledLine;
            return 0f;
        }
        foreach (string key in Props.vitalParts)
        {
            VehicleComponent? part = Vehicle.statHandler.GetComponent(key);
            if (part == null || part.Health > 0f) continue;
            why = "PhobosVehicleSystems_GenPartDead".Translate(part.props.label.Named("PART")).Resolve();
            return 0f;
        }
        if (Vehicle.CompFueledTravel is { EmptyTank: true })
        {
            why = "PhobosVehicleSystems_GenNoFuel".Translate().Resolve();
            return 0f;
        }
        float watts = Vehicle.GetStatValue(GeneratorDefOf.Phobos_GeneratorOutput);
        if (watts >= Props.outputFloorWatts) return watts;
        why = "PhobosVehicleSystems_GenTooDamaged".Translate().Resolve();
        return 0f;
    }

    void UpdatePower()
    {
        if (cableEnd is not { Destroyed: false, Spawned: true })
        {
            ClearSetUp();
            Tell("PhobosVehicleSystems_GenCableLost".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.NegativeEvent);
            return;
        }
        // Visible conduits laid by 0.107.0 or 0.108.0 become hidden ones (nothing to do once they are).
        conduits.Renew(VehicleConduits.Conduit, VehicleConduits.MakeConduit);
        using (PhobosTiming.Measure("vehicle generator set"))
        {
            CompPhobosGeneratorStub? stub = cableEnd.GetComp<CompPhobosGeneratorStub>();
            if (stub == null) return;
            float offered = Offered(out fault);
            ReadNet(stub.PowerNet, stub, out float need, out bool batteriesHaveRoom);
            // Full-output fuel follows the watts on offer, so a bigger or a damaged generator keeps the same watts per chemfuel. Framework
            // 0.377.0: less the watts won back from the exhaust (the turbo-generator upgrade), which burn none; at part load they scale with
            // the rest, as the exhaust's heat does (an approximation).
            float recovered = UnityEngine.Mathf.Clamp(Vehicle.GetStatValue(GeneratorDefOf.Phobos_RecoveredWatts), 0f, offered);
            float full = Props.fullFuelPerDay * (offered - recovered) / Props.baseWatts;
            // A service lead takes its watts off the top; the camp's grid gets the rest (Framework 0.101.0). The ground jammer's go first
            // (Framework 0.227.0): both draw on the same output and fuel.
            float wantJammer = JammerFitted && jamMode != GroundJamMode.Off ? Rules.groundJammerWatts : 0f;
            float wantLead = leadTo != null ? Rules.serviceLeadWatts : 0f;
            LeadStep withLead = GeneratorRule.StepWithLead(offered, wantJammer + wantLead, need, batteriesHaveRoom, buffer, BufferCapacity,
                DaysPerRareTick, Props.idleFuelPerDay, full);
            GeneratorStep step = withLead.Camp;
            jammerWatts = System.Math.Min(wantJammer, withLead.LeadWatts);
            leadWatts = withLead.LeadWatts - jammerWatts;
            stub.SetOutput(step.OutputWatts);
            buffer = step.Buffer;
            load = step.Load;
            outputWatts = step.OutputWatts;
            running = offered > 0f;
            // Seen in play (Framework 0.301.0, rows 11 and 81): the set feeding the camp's grid, with or without anyone aboard.
            if (step.OutputWatts > 0f)
            {
                string aboard = Vehicle.AllPawnsAboard.Count == 0 ? "unattended" : "crewed";
                if (Seen.Wants("vehicles.generator-set.feeding", Vehicle, aboard))
                    Seen.Note("vehicles.generator-set.feeding", Vehicle, null, aboard, new[] { new KeyValuePair<string, double>("watts", step.OutputWatts) });
            }
            runningLoop.Set(Props.runningSound, running, Vehicle);
            float used = WorkFuel(step.FuelUsed, DaysPerRareTick);
            if (used > 0f) BurnWorkFuel(used);
            RecoverHeat();
        }
    }

    /// <summary>With an exhaust heat exchanger fitted, warms the room the cable end stands in, in step with the watts being made, until
    /// the room reaches the game's heater's target. Outdoors, the heat goes to waste.</summary>
    void RecoverHeat()
    {
        heat = HeatState.None;
        float share = Vehicle.GetStatValue(GeneratorDefOf.Phobos_HeatRecovery);
        if (share <= 0f || cableEnd == null || !running) return;
        Room? room = cableEnd.Position.GetRoom(cableEnd.Map);
        if (room == null || room.UsesOutdoorTemperature)
        {
            heat = HeatState.Outdoors;
            return;
        }
        double perSecond = HeatRecoveryRule.HeatPerSecond(outputWatts, share, Props.heatPerSecondPerWatt, room.Temperature, Props.heatTargetCelsius);
        if (perSecond <= 0)
        {
            heat = HeatState.WarmEnough;
            return;
        }
        heat = HeatState.Warming;
        GenTemperature.PushHeat(cableEnd.Position, cableEnd.Map, (float)perSecond * GenTicks.TickRareInterval / GenTicks.TicksPerRealSecond);
    }

    /// <summary>What the net wants from this set, and whether its batteries have room, from the power-net ledger (Framework 0.722.1,
    /// machine systems MS7): the same one sum a look the generator hall and shedding read, in place of a pass of its own. The set's own
    /// output, as the ledger summed it, comes off the net's supply (<see cref="PowerLedgerRule.NeedFromOthers"/>): the set changes it only
    /// here, once a look, so the sum holds what the stub gives now.</summary>
    static void ReadNet(PowerNet? net, CompPhobosGeneratorStub own, out float need, out bool batteriesHaveRoom)
    {
        need = 0f;
        batteriesHaveRoom = false;
        if (PowerNetLedger.Read(net) is not { } sums) return;
        double ownOutput = own.PowerOn ? System.Math.Max(0f, own.PowerOutput) : 0;
        need = (float)PowerLedgerRule.NeedFromOthers(sums, ownOutput);
        batteriesHaveRoom = sums.BatteriesHaveRoom;
    }

    void Tell(string text, MessageTypeDef type) => VehicleNotices.Tell(Vehicle, text, type);

    // ---- The service lead (Framework 0.101.0; docs/development/vehicle-upgrades-round-two.md) ----

    static PhobosVehicleRulesDef Rules => PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>();

    public int LeadReach => (int)Vehicle.GetStatValue(GeneratorDefOf.Phobos_ServiceLeadReach);
    public VehiclePawn? LeadTo => leadTo;
    /// <summary>Whether the lead is in and the set is giving it power now: what makes the vehicle at its end count as on shore power.</summary>
    public bool LeadLive => leadTo != null && deployed && running && leadWatts > 0f;

    // ---- The ground jammer (Framework 0.227.0; owner, 22 Nov 2026: the Busbar; docs/development/ea6b-prowler.md, step 4) ----

    /// <summary>The upgrade node that fits the jammer mast.</summary>
    public const string JammerNode = "GroundJammer";

    public bool JammerFitted => VehicleUpgrades.Unlocked(Vehicle, JammerNode);

    /// <summary>Jamming now: fitted, switched on, set up and running, and given all the watts it asks.</summary>
    public bool JammerLive => JammerFitted && jamMode != GroundJamMode.Off && deployed && running && jammerWatts >= Rules.groundJammerWatts - 0.5f;

    /// <summary>What the mast jams (Framework 0.355.0, EW11).</summary>
    public GroundJamMode JamMode => jamMode;

    /// <summary>The share of its power that jams radar, by the switch: all of it, none, or the rules' share when it jams both.</summary>
    float RadarShare => jamMode switch
    {
        GroundJamMode.Radar => 1f,
        GroundJamMode.Both => Rules.groundJammerBothRadarShare,
        _ => 0f,
    };

    /// <summary>How far its radar field reaches now, in cells: the rules' figure, widened by any jamming fittings, and narrowed with the square
    /// root of the share of its power that jams radar (Framework 0.355.0). 0 when it jams radios only.</summary>
    public float JammerRadius => Rules.groundJammerRadius * UnityEngine.Mathf.Sqrt(RadarShare)
        * (Vehicle.GetComp<CompPhobosVehicleSystems>() is { Usable: true } systems ? systems.Fittings.JamRadiusFactor : 1f);

    /// <summary>The watts it sends out across the radio bands now (Framework 0.355.0, EW1 and EW11): its draw, less what is lost as heat, times
    /// the share that jams radios. 0 when it is not jamming or jams radar only.</summary>
    public float JammerRadioWatts => JammerLive ? Rules.groundJammerWatts * Rules.groundJammerRadioEfficiency * (1f - RadarShare) : 0f;

    /// <summary>The player's switch (Framework 0.355.0): says what it did, and starts or stops the draw at once.</summary>
    public void SetJamMode(GroundJamMode mode)
    {
        jamMode = mode;
        string label = ("PhobosJam_Mode" + mode).Translate().Resolve();
        Tell(mode == GroundJamMode.Off
            ? "PhobosJam_ModeSetOff".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
            : "PhobosJam_ModeSet".Translate(Vehicle.LabelShort.Named("VEHICLE"), label.Named("MODE")).Resolve(), MessageTypeDefOf.SilentInput);
        // Seen in play (Framework 0.355.0, row 706): the switch set to each of its four.
        string variant = mode.ToString();
        if (Seen.Wants("vehicles.jammer-mode", Vehicle, variant)) Seen.Note("vehicles.jammer-mode", Vehicle, variant, variant);
        if (deployed) UpdatePower();
    }

    /// <summary>Why the set cannot run its lead now, or null.</summary>
    public string? LeadRefusal()
    {
        if (LeadReach <= 0) return "PhobosVehicleSystems_LeadNone".Translate().Resolve();
        if (!deployed) return "PhobosVehicleSystems_LeadNotSetUp".Translate(Vehicle.LabelShort.Named("SOURCE")).Resolve();
        if (!running) return fault ?? "PhobosVehicleSystems_LeadNotRunning".Translate(Vehicle.LabelShort.Named("SOURCE")).Resolve();
        return null;
    }

    bool InReach(VehiclePawn target) => Vehicle.OccupiedRect().ExpandedBy(LeadReach).Overlaps(target.OccupiedRect());

    /// <summary>Why the lead cannot run to this vehicle, or null.</summary>
    public string? LeadRefusalFor(VehiclePawn target)
    {
        NamedArgument name = target.LabelShort.Named("VEHICLE");
        if (target == Vehicle) return "PhobosVehicleSystems_LeadNotItself".Translate().Resolve();
        if (target.Faction != Faction.OfPlayer) return "PhobosVehicleSystems_LeadNotOurs".Translate(name).Resolve();
        if (!target.Spawned || target.Map != Vehicle.Map) return "PhobosVehicleSystems_LeadNotHere".Translate(name).Resolve();
        if (target.GetComp<CompPhobosVehicleSystems>()?.HasLeadBattery() != true) return "PhobosVehicleSystems_LeadNoBattery".Translate(name).Resolve();
        if (ServiceLeads.SourceFor(target) is { } other && other != this) return "PhobosVehicleSystems_LeadTaken".Translate(name, other.Vehicle.LabelShort.Named("SOURCE")).Resolve();
        if (!VehicleMotion.AtRest(target)) return "PhobosVehicleSystems_LeadMoving".Translate(name).Resolve();
        if (!InReach(target)) return "PhobosVehicleSystems_LeadTooFar".Translate(name, LeadReach.Named("CELLS")).Resolve();
        return null;
    }

    /// <summary>Plugs the lead into a vehicle; a start follows at once if its battery is too low to start.</summary>
    public void RunLead(VehiclePawn target)
    {
        if ((LeadRefusal() ?? LeadRefusalFor(target)) is { } refused)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        if (leadTo != null && leadTo != target) TakeInLead(null);
        leadTo = target;
        ServiceLeads.Note(target, this);
        VehicleWorkSounds.Play(Vehicle, "SetUp");
        Messages.Message("PhobosVehicleSystems_LeadRun".Translate(Vehicle.LabelShort.Named("SOURCE"), target.LabelShort.Named("VEHICLE")),
            new LookTargets(Vehicle, target), MessageTypeDefOf.TaskCompletion, historical: false);
        UpdatePower();
        KeepLead();
    }

    /// <summary>Takes the lead in, adding why when <paramref name="why"/> is given (the player's own order needs no reason).</summary>
    public void TakeInLead(string? why)
    {
        VehiclePawn? target = leadTo;
        leadTo = null;
        leadWatts = 0f;
        if (target == null) return;
        ServiceLeads.Forget(target, this);
        string line = "PhobosVehicleSystems_LeadTakenIn".Translate(Vehicle.LabelShort.Named("SOURCE"), target.LabelShort.Named("VEHICLE")).Resolve();
        Messages.Message(why == null ? line : line + " " + why, new LookTargets(Vehicle, target),
            why == null ? MessageTypeDefOf.SilentInput : MessageTypeDefOf.CautionInput, historical: false);
    }

    /// <summary>On the rare tick: the lead comes out if its vehicle has gone or moved off, and gives a start when that vehicle needs one.</summary>
    void KeepLead()
    {
        if (leadTo == null) return;
        if (leadTo.Destroyed || !leadTo.Spawned || leadTo.Map != Vehicle.Map || LeadReach <= 0 || !InReach(leadTo))
        {
            TakeInLead("PhobosVehicleSystems_LeadOutOfReach".Translate(leadTo.LabelShort.Named("VEHICLE")).Resolve());
            return;
        }
        if (!LeadLive) return;
        CompPhobosVehicleSystems? systems = leadTo.GetComp<CompPhobosVehicleSystems>();
        if (systems?.JumpStartNeed() != null) systems.ReceiveLeadStart(Vehicle);
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (leadTo is { Spawned: true } target && Vehicle.Spawned) GenDraw.DrawLineBetween(((Thing)Vehicle).DrawPos, ((Thing)target).DrawPos, SimpleColor.Orange);
    }

    public override string? CompInspectStringExtra()
    {
        if (!deployed) return BatteryLine();
        var lines = new List<string>();
        if (fault != null) lines.Add(fault);
        else lines.Add("PhobosVehicleSystems_GenOutputLine".Translate(outputWatts.ToString("N0").Named("WATTS"), load.ToStringPercent().Named("LOAD")).Resolve());
        if (heat == HeatState.Warming) lines.Add("PhobosVehicleSystems_GenHeatWarming".Translate().Resolve());
        else if (heat == HeatState.WarmEnough) lines.Add("PhobosVehicleSystems_GenHeatWarm".Translate().Resolve());
        else if (heat == HeatState.Outdoors) lines.Add("PhobosVehicleSystems_GenHeatOutdoors".Translate().Resolve());
        if (leadTo != null)
        {
            lines.Add(LeadLive
                ? "PhobosVehicleSystems_LeadLine".Translate(leadTo.LabelShort.Named("VEHICLE"), leadWatts.ToString("N0").Named("WATTS")).Resolve()
                : "PhobosVehicleSystems_LeadLineIdle".Translate(leadTo.LabelShort.Named("VEHICLE")).Resolve());
        }
        if (JammerFitted) lines.Add(JammerLine());
        if (BufferCapacity > 0f) lines.Add("PhobosVehicleSystems_GenBufferLine".Translate(buffer.ToString("N0").Named("CHARGE"), BufferCapacity.ToString("N0").Named("CAPACITY")).Resolve());
        return string.Join("\n", lines);
    }

    /// <summary>The jammer mast's inspect line: what it jams now, or that it is off, or what it waits for (Framework 0.355.0, by the switch).</summary>
    string JammerLine()
    {
        if (jamMode == GroundJamMode.Off) return "PhobosJam_GroundJammerOff".Translate().Resolve();
        if (!JammerLive) return "PhobosJam_GroundJammerShort".Translate(Rules.groundJammerWatts.ToString("N0").Named("WATTS")).Resolve();
        NamedArgument cells = JammerRadius.ToString("0").Named("CELLS");
        NamedArgument watts = jammerWatts.ToString("N0").Named("WATTS");
        NamedArgument sent = JammerRadioWatts.ToString("N0").Named("SENT");
        return jamMode switch
        {
            GroundJamMode.Radios => "PhobosJam_GroundJammerLineRadios".Translate(sent, watts).Resolve(),
            GroundJamMode.Both => "PhobosJam_GroundJammerLineBoth".Translate(cells, sent, watts).Resolve(),
            _ => "PhobosJam_GroundJammerLine".Translate(cells, watts).Resolve(),
        };
    }

    /// <summary>What the battery buffer can do for the set while it is packed up, or null without one.</summary>
    string? BatteryLine()
    {
        if (!BufferFitted) return null;
        if (OnBattery) return "PhobosVehicleSystems_BatteryDriveLine".Translate(CellsLeft.Named("CELLS")).Resolve();
        if (TankEmpty)
        {
            return CanCreep
                ? "PhobosVehicleSystems_BatteryDriveNoFuel".Translate(CellsLeft.Named("CELLS")).Resolve()
                : "PhobosVehicleSystems_BatteryDriveNoFuelFlat".Translate().Resolve();
        }
        return "PhobosVehicleSystems_GenBufferLine".Translate(buffer.ToString("N0").Named("CHARGE"), Capacity.ToString("N0").Named("CAPACITY")).Resolve();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        yield return GeneratorGizmos.SetUpButton(this);
        if (BufferFitted) yield return GeneratorGizmos.BatteryDriveButton(this).In(BarFamilyDefOf.PhobosBar_Switches, "gen.battery");
        if (LeadReach > 0 || leadTo != null) yield return GeneratorGizmos.LeadButton(this).In(BarFamilyDefOf.PhobosBar_Gear, "gen.lead");
        if (JammerFitted) yield return GeneratorGizmos.JammerButton(this).In(BarFamilyDefOf.PhobosBar_Gear, "gen.jammer");
    }
}

/// <summary>What the Busbar's jammer mast jams (Framework 0.355.0; docs/development/electronic-warfare.md, EW11). Saved by name.</summary>
public enum GroundJamMode
{
    Off,
    Radar,
    Radios,
    Both,
}

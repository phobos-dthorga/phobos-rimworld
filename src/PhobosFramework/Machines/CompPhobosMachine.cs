using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A machine's walk-in inside, as the machine's own service reads it (Framework 0.954.0, slice fh-s2.2): a comp on the same building. The
/// vehicle part's <c>CompPhobosWalkIn</c> is one, so a machine asks its inside without the core naming that part.
/// </summary>
public interface IPhobosMachineInside
{
    /// <summary>Whether a team may work on its large repair now, by the player's choice of who switches it off.</summary>
    bool MayWork { get; }
}

/// <summary>
/// A building of ours that carries the shared machine model (Framework 0.629.0; docs/development/machine-systems.md, slice 2, MS4): its
/// systems' readings move by their flows, take stages and do what the stages say, exactly as a vehicle's do, on the building's rare tick.
/// It is the model's host for a building; what only a building has (the work done at it, its power, its fuel, a builder's service) is
/// read through <see cref="BuildingContext"/> and the building inputs.
/// </summary>
/// <remarks>
/// A look comes once every 250 ticks: the game spreads rare-ticking things across them. An idle machine whose readings hold steady rests
/// (<see cref="MachineRest"/>, shared with vehicles) and costs a few comparisons until something changes. Since Framework 0.631.0 (slice 2b)
/// it may also: carry parts by role (<see cref="MachinePart"/>, the kit's <see cref="IMachinePartKit"/> saying which), set its own draw from
/// a reading (MS6), stop while a stage says so, switch itself off before its net's batteries run flat (MS8, <see cref="MachineShedding"/>),
/// send its stages' messages and letters (<see cref="IMachineNotices"/>), keep its readings' last two days for its tab's graphs (MS11), and be
/// named by the "Machine needs seeing to" alert (MS10). Since Framework 0.722.0 (slice 3) it may give power to its net and burn its fuel by
/// the share of it used, read from the power-net ledger (MS7): <c>CompPhobosMachine.Generator.cs</c>. Since Framework 0.812.0 (slice 4, MS12) it is one
/// kind of building machine (<see cref="IBuildingMachine"/>), as a Chemistry works is: its log is the building's one log, which a works on the same
/// building writes to as well. Since Framework 0.831.0 a works' readings are one of its systems (<c>PlantReadingsWorker</c>, given at start-up): their stages
/// carry the model's effects, and a works alone has a machine comp of its own, looked at by the works (<see cref="LookFor"/>).
/// </remarks>
public partial class CompPhobosMachine : ThingComp, IMachineHost, IMachineStageWatcher, IMachineNotices, IBuildingMachine, Buildings.IPhobosWorkUse, ITrippable
{
    /// <summary>The longest step the integrator takes, in hours (as the vehicles' default, 1.5 minutes).</summary>
    const double StepHoursUsed = 0.025;
    /// <summary>The most hours a look catches up after the building was away (as the vehicles').</summary>
    const double MaxCatchUpHours = 24;
    /// <summary>Lines the log keeps, and how soon the same event again is one line (agent defaults).</summary>
    const int LogLines = 40, LogSameGapTicks = GenDate.TicksPerHour;
    /// <summary>How long the same message, and the same letter, wait before they are sent again [A: the vehicles' defaults].</summary>
    const float MessageCooldown = 6f, LetterCooldown = 48f;
    /// <summary>How many hours of each shown reading the tab's graphs keep [A]: two days, hourly. Saved with the game (the owner's card,
    /// 14 Dec 2026), as a vehicle's and a plant's are.</summary>
    public const int HistoryHours = 48;

    public CompProperties_PhobosMachine Props => (CompProperties_PhobosMachine)props;

    List<MachineSystemState>? states;
    readonly List<BuildingContext> reading = new();
    readonly List<BuildingContext> staging = new();
    Dictionary<string, float> savedValues = new();
    int lastUpdateTick = -1;
    int workedTicks;
    int lastWorkedTick = -99999;
    float workedShare;
    float workSpeed = 1f;
    bool stoppedByStage;
    bool updating;
    readonly MachineRest rest = new();
    MachineService? service;
    List<MachinePart> parts = new();
    MachinePartWork? partWork;
    IMachinePartKit? partKit;
    bool partKitFound;
    int shedDepth;
    bool shed;
    /// <summary>Whether it is off because its map is rigged for quiet (SF7), not for charge; worked out at each look, not saved.</summary>
    bool quieted;
    /// <summary>Each system whose readings held no figures yet when it was made or loaded, by its place in <see cref="States"/>; not saved.</summary>
    readonly List<bool> notReady = new();

    bool keepOn;
    bool lastPowered;
    Dictionary<string, int> lastNotice = new();
    Dictionary<string, HistoryRing>? history;
    int lastHistoryHour = -1;
    /// <summary>The graphs as saved, each one compact string (HistoryCodec), until EnsureStates knows their ranges and reads them back (the owner's
    /// card machine-graphs-after-load, 14 Dec 2026: "Save them, as vehicles' and plants' are").</summary>
    Dictionary<string, string>? savedHistory;

    /// <summary>What happened to it: its stages, and its services.</summary>
    public readonly MachineLog<MachineLine> Log = new(LogLines, 0, LogSameGapTicks);
    MachineLog<MachineLine> ITrippable.Log => Log;

    CompPowerTrader? power;
    CompRefuelable? fuel;
    CompFlickable? flick;
    /// <summary>Whether a hard hit has tripped it, for a generator that may (a cache of its own comp, not saved).</summary>
    CompPhobosTrip? trip;
    /// <summary>How loud it is while it runs, or null (a cache of its own comp, not saved).</summary>
    Phobos.Framework.Sounds.CompPhobosLoud? loud;
    /// <summary>Its inside's comp, or null (a cache of its own comp, not saved).</summary>
    IPhobosMachineInside? walkIn;
    bool walkInFound;
    /// <summary>Its upgrades' comp, or null (a cache of its own comp, not saved).</summary>
    CompPhobosBuildingUpgrades? upgrades;
    bool upgradesFound;

    /// <summary>The building's upgrades, whose factors and floors move its systems' parameters (Framework 0.795.0), or null for none.</summary>
    public CompPhobosBuildingUpgrades? Upgrades
    {
        get
        {
            if (upgradesFound) return upgrades;
            upgradesFound = true;
            return upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        }
    }

    /// <summary>Its inside, for a walk-in machine (Framework 0.723.0; docs/development/walk-in-machines.md, WR1), or null.</summary>
    public IPhobosMachineInside? WalkIn
    {
        get
        {
            if (walkInFound) return walkIn;
            walkInFound = true;
            foreach (ThingComp comp in parent.AllComps)
            {
                if (comp is IPhobosMachineInside inside) return walkIn = inside;
            }
            return null;
        }
    }

    public IReadOnlyList<MachineSystemState> States
    {
        get
        {
            EnsureStates();
            return states!;
        }
    }

    /// <summary>The context a system of this machine is read through (its window's lines), by its place in <see cref="States"/>.</summary>
    public MachineContext ContextOf(int system)
    {
        EnsureStates();
        return reading[system];
    }

    /// <summary>Its system that works in steps (<see cref="SteppedWorker"/>, Framework 0.903.0), to start, read or abandon a run through; null without one.</summary>
    public MachineContext? Steps
    {
        get
        {
            EnsureStates();
            for (int s = 0; s < states!.Count; s++)
            {
                if (states[s].Spec.Worker is SteppedWorker) return reading[s];
            }
            return null;
        }
    }

    /// <summary>The service a builder is wanted for, or null.</summary>
    public MachineService? Service => service;

    /// <summary>Whether a system's card is shown on the Machine tab now, by its place in <see cref="States"/> (Framework 0.795.0).</summary>
    public bool Shown(int system)
    {
        EnsureStates();
        return states![system].Spec.Worker.Shown(reading[system]);
    }

    /// <summary>Whether its Machine tab has anything to show: a system shown, parts to fit, or a log (Framework 0.795.0).</summary>
    public bool AnythingShown
    {
        get
        {
            EnsureStates();
            for (int s = 0; s < states!.Count; s++)
            {
                if (states[s].Spec.Worker.Shown(reading[s])) return true;
            }
            return PartKit != null || Log.lines.Count > 0;
        }
    }

    // ---- What a building reads (MS5) ----

    /// <summary>The share of the time since the last look someone (or something) worked at it, 0 to 1.</summary>
    public float WorkedShare => workedShare;

    /// <summary>Whether it was worked at in the last look's span.</summary>
    public bool WorkingNow => Find.TickManager.TicksGame - lastWorkedTick <= GenTicks.TickRareInterval + 50;

    public bool PowerOn => power is { PowerOn: true };

    public bool SwitchedOn => flick == null || flick.SwitchIsOn;

    /// <summary>Whether it is meant to be running: switched on, and with power where it needs it.</summary>
    public bool Running => SwitchedOn && (power == null || power.PowerOn);

    /// <summary>Its fuel as a share of its tank, or 0 without one.</summary>
    public float FuelShare => fuel is { Props.fuelCapacity: > 0f } ? fuel.Fuel / fuel.Props.fuelCapacity : 0f;

    // ---- What a building does (MS6) ----

    /// <summary>How fast work goes at it, from the stages in force (<see cref="Effect_WorkSpeed"/>) and its speed reading: 1 at its best,
    /// nought while it is stopped.</summary>
    public float WorkSpeedFactor => workSpeed;

    /// <summary>Whether it is stopped: by a stage (<see cref="Effect_StopMachine"/>), switched off to save its net's batteries, or tripped by a hard hit aboard
    /// a ship (Framework 0.994.0, SA11).</summary>
    public bool Stopped => stoppedByStage || shed || Tripped;

    /// <summary>Whether a hard hit has tripped it (<see cref="MachineTrips"/>).</summary>
    public bool Tripped => trip is { Tripped: true };

    /// <summary>A generator is at work while it gives power. A works beside it answers for itself.</summary>
    bool ITrippable.AtWork => Generating;

    void ITrippable.TripChanged(bool tripped)
    {
        RecacheStageEffects();
        rest.Break();
    }

    /// <summary>Whether it switched itself off to keep its net's batteries from running flat (MS8).</summary>
    public bool Shed => shed;

    /// <summary>Whether the player told it to keep running however low the batteries fall (MS8: their order is obeyed, with the warning).</summary>
    public bool KeepOn => keepOn;

    /// <summary>
    /// The building's own code says it was worked at: a tick of a colonist's work, or a span its own machinery did (a chipper's feed
    /// rollers). It is then looked at fully, never rested.
    /// </summary>
    public void Worked(int ticks = 1)
    {
        if (ticks <= 0) return;
        if (workedTicks == 0) rest.Break();
        workedTicks += ticks;
        lastWorkedTick = Find.TickManager.TicksGame;
    }

    /// <summary>A tick of work at one of our work tables (<see cref="Buildings.Building_PhobosWorkTable"/>, Framework 0.900.0): it wears with no code of its own.</summary>
    void Buildings.IPhobosWorkUse.WorkUsed() => Worked();

    /// <summary>What its power comp carries now, in watts, given or drawn alike (Framework 0.900.0): a line's transformer; nought while its power is off.</summary>
    public float WattsCarried => power is { PowerOn: true } ? Mathf.Abs(power.PowerOutput) : 0f;

    // ---- Life ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        fuel = parent.GetComp<CompRefuelable>();
        flick = parent.GetComp<CompFlickable>();
        loud = parent.GetComp<Phobos.Framework.Sounds.CompPhobosLoud>();
        trip = parent.GetComp<CompPhobosTrip>();
        EnsureStates();
        MapRegistry<CompPhobosMachine>.Add(parent.Map, this);
        MapRegistry<IBuildingMachine>.Add(parent.Map, this);
        SettleSignals();
        if (HasServices) MapRegistry<IBuildingWork>.Add(parent.Map, service ??= new MachineService(this));
        if (PartKit != null) MapRegistry<IBuildingWork>.Add(parent.Map, partWork ??= new MachinePartWork(this));
        SetDraw();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosMachine>.Remove(map, this);
        MapRegistry<IBuildingMachine>.Remove(map, this);
        EndSignals();
        if (partWork != null) MapRegistry<IBuildingWork>.Remove(map, partWork);
        if (service == null) return;
        MapRegistry<IBuildingWork>.Remove(map, service);
        // Lifted to be set down again, a service under way goes along (Framework 0.959.0).
        if (!BuildingWorks.GoesAlong(parent)) service.StopWork(map);
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // A machine taken down gives back its parts, as a building gives back its materials; one destroyed loses them.
        if (previousMap == null || mode is not (DestroyMode.Deconstruct or DestroyMode.Cancel or DestroyMode.Refund)) return;
        foreach (MachinePart part in parts)
        {
            if (part.def != null) PutDown(part.def, part.wear, parent.Position, previousMap);
        }
        parts.Clear();
        // An item already brought to be fitted was used up as it was handed over: the order is all that is left of it, so it comes back too (it was lost).
        if (partWork == null) return;
        foreach (MachinePartOrder order in partWork.orders)
        {
            if (order is { fit: { } fit, brought: true }) PutDown(fit, order.broughtWear, parent.Position, previousMap);
        }
        partWork.orders.Clear();
    }

    bool HasServices
    {
        get
        {
            foreach (PhobosBuildingSystemDef system in Props.systems)
            {
                if (system.services.Count > 0) return true;
            }
            return false;
        }
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!Props.lookedBySibling) Look();
    }

    /// <summary>
    /// Its look, called by the building's other comp that looks at it (Framework 0.831.0, <see cref="CompProperties_PhobosMachine.lookedBySibling"/>): a
    /// Chemistry works, at the end of its own look. <paramref name="still"/> is that comp's word that nothing its readings mirror has moved, so the machine
    /// may rest; otherwise it is looked at fully.
    /// </summary>
    public void LookFor(bool still)
    {
        if (!still) rest.Break();
        Look();
    }

    /// <summary>Something a system mirrors has moved (a day tank's readings on a generator hall, Framework 0.831.0): its next look is a full one.</summary>
    public void Wake() => rest.Break();

    /// <summary>
    /// An upgrade fitted or taken off (Framework 0.795.0): one that moves a parameter changes what its systems read, so the machine is looked at
    /// fully at once, its derived readings worked out again, and it is not left resting on figures that no longer hold.
    /// </summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal != CompPhobosBuildingUpgrades.ChangedSignal || states == null) return;
        rest.Break();
        for (int s = 0; s < states.Count; s++) states[s].Spec.Worker.UpdateDerived(reading[s]);
        if (Upgrades is { } fitted && Seen.Wants("machines.upgrade-moves", parent))
        {
            foreach (PhobosBuildingUpgradeDef def in fitted.Fitted)
            {
                if (!def.MovesParameters) continue;
                Seen.Note("machines.upgrade-moves", parent, def.defName, parent.def.defName);
                break;
            }
        }
        if (parent.Spawned) UpdateNow();
    }

    public override void CompTick()
    {
        base.CompTick();
        // A building that ticks every tick: the same look, spread across 250 ticks by its id.
        if (!Props.lookedBySibling && parent.IsHashIntervalTick(GenTicks.TickRareInterval)) Look();
    }

    string? timingLabel;   // not saved: made again from its Def at the first look after a load

    /// <summary>The dev-mode timing's label for its look (Framework 0.841.0, slice ms-s6): "machine look / " and its kind, made once.</summary>
    public string TimingLabel => timingLabel ??= MachineTiming.LookLabel(Props.costKind, parent.def.defName);

    void Look()
    {
        if (!parent.Spawned) return;
        using (PhobosTiming.Measure(TimingLabel))
        {
            bool powered = PowerOn;
            // A generator giving power never rests: its fuel is burned at its looks (Framework 0.722.0).
            bool still = workedTicks == 0 && powered == lastPowered && !(IsGenerator && Generating);
            lastPowered = powered;
            // A generator giving power is heard while it runs (Framework 0.723.0): the hall's Def gave it a loudness from 0.722.0, which nothing
            // told it was running, so nobody heard it.
            if (Generating) loud?.Running();
            if (Props.stack) Stack();
            // FX15 (Framework 0.811.0, slice fx-s2): a small amber lamp while it is off to keep its net's charge, renewed here so a resting
            // machine keeps it lit. Not for the quiet order, which the player gave.
            if (shed && !quieted) Effects.BuildingFx.ShedLamp(parent, ShedLampKey);
            if (rest.MaySkip(parent, still, Ambient, fuel?.Fuel ?? 0f)) return;
            UpdateNow();
        }
    }

    static readonly object ShedLampKey = new();

    void EnsureStates()
    {
        if (states != null) return;
        states = new List<MachineSystemState>();
        foreach (PhobosBuildingSystemDef system in Props.systems)
        {
            var state = new MachineSystemState(system, system.Parameters);
            var context = new BuildingContext(this, state);
            system.Worker.Initialise(context);
            for (int i = 0; i < state.values.Length; i++)
            {
                if (savedValues.TryGetValue(ValueKey(state, i), out float saved)) state.values[i] = SystemIntegrator.Clamp(saved, state.min[i], state.max[i]);
            }
            system.Worker.UpdateDerived(context);
            ReadSavedHistory(state);
            // The stages the readings give, taken quietly: only a change after this is an event. A system whose readings hold no figures yet (a
            // Chemistry works not looked at since the load) takes them quietly at its first walk once they do (Framework 0.831.0).
            bool ready = system.Worker.Ready(context);
            for (int i = 0; i < state.values.Length; i++) state.stage[i] = ready ? MachineStages.StageOf(state, i, true) : -1;
            notReady.Add(!ready);
            states.Add(state);
            reading.Add(context);
            staging.Add(new BuildingContext(this, state));
        }
        if (lastUpdateTick < 0 && Current.Game != null) lastUpdateTick = Find.TickManager.TicksGame;
        savedHistory = null;
        RecacheStageEffects();
    }

    /// <summary>Reads a system's saved graphs back; one missing or unreadable comes back empty.</summary>
    void ReadSavedHistory(MachineSystemState state)
    {
        if (savedHistory == null) return;
        for (int q = 0; q < state.values.Length; q++)
        {
            QuantitySpec quantity = state.Spec.quantities[q];
            string key = ValueKey(state, q);
            if (quantity.hidden || !savedHistory.TryGetValue(key, out string? text)) continue;
            history ??= new Dictionary<string, HistoryRing>();
            history[key] = HistoryCodec.Decode(text, HistoryHours, quantity.min, quantity.max);
        }
    }

    /// <summary>The graphs to save: those kept since spawning, or those loaded and never read back, as they were.</summary>
    Dictionary<string, string>? HistoryToSave()
    {
        if (states == null || history == null) return savedHistory;
        var texts = new Dictionary<string, string>();
        foreach (MachineSystemState state in states)
        {
            for (int q = 0; q < state.values.Length; q++)
            {
                QuantitySpec quantity = state.Spec.quantities[q];
                if (history.TryGetValue(ValueKey(state, q), out HistoryRing? ring) && ring.Count > 0)
                    texts[ValueKey(state, q)] = HistoryCodec.Encode(ring, quantity.min, quantity.max);
            }
        }
        return texts;
    }

    /// <summary>Catches its systems up to now: flows, stages and their effects, then its draw, its batteries' watch and its service.</summary>
    public void UpdateNow()
    {
        if (updating || Current.Game == null) return;
        updating = true;
        try
        {
            EnsureStates();
            int now = Find.TickManager.TicksGame;
            double hours = ElapsedRule.Hours(now, lastUpdateTick, MaxCatchUpHours);
            if (hours <= 0) return;
            int ticks = Mathf.Max(1, now - lastUpdateTick);
            workedShare = Mathf.Clamp01((float)workedTicks / ticks);
            workedTicks = 0;
            lastUpdateTick = now;
            for (int s = 0; s < states!.Count; s++) states[s].Spec.Worker.Advance(reading[s], hours);
            for (int s = 0; s < states.Count; s++)
            {
                BuildingContext context = staging[s];
                if (notReady[s])
                {
                    if (!states[s].Spec.Worker.Ready(context)) continue;
                    notReady[s] = false;
                    for (int i = 0; i < states[s].values.Length; i++) states[s].stage[i] = MachineStages.StageOf(states[s], i, true);
                }
                context.StageKey = "";
                context.StageFalling = true;
                MachineStages.Evaluate(states[s], context, (float)hours, true, this);
            }
            RecacheStageEffects();
            WatchBatteries();
            SetDraw();
            RunGenerator(hours);
            KeepHistory();
            service?.Look();
            bool sideRests = workedShare <= 0f && (service == null || !service.Wanted) && (partWork == null || partWork.orders.Count == 0);
            for (int s = 0; s < states.Count && sideRests; s++) sideRests = !states[s].Spec.Worker.Busy(reading[s]);
            rest.Settle(sideRests, states, hours, parent, Ambient, fuel?.Fuel ?? 0f);
        }
        finally
        {
            updating = false;
        }
    }

    /// <summary>What the stages in force do to the machine as a whole: its work speed, and whether one stops it.</summary>
    void RecacheStageEffects()
    {
        float factor = 1f, output = 1f;
        bool stop = false;
        for (int s = 0; s < states!.Count; s++)
        {
            MachineSystemState state = states[s];
            for (int q = 0; q < state.values.Length; q++)
            {
                if (state.CurrentStage(q) is not { } stage) continue;
                foreach (MachineEffect effect in stage.effects)
                {
                    if (!effect.Active(reading[s])) continue;
                    if (effect is Effect_WorkSpeed speed) factor *= speed.factor;
                    else if (effect is Effect_PowerOutput given) output *= given.factor;
                    else if (effect is Effect_StopMachine) stop = true;
                }
            }
        }
        stoppedByStage = stop;
        outputFactor = Mathf.Max(0f, output);
        if (!FiguresOnly && !Props.speedQuantity.NullOrEmpty() && TryGetQuantity(Props.speedQuantity!, out float share)) factor *= Mathf.Clamp01(share);
        workSpeed = Stopped ? 0f : Mathf.Max(0f, factor);
    }

    // ---- Its own draw (MS6) and shedding before flat (MS8) ----

    /// <summary>What it draws now, in watts, by its draw reading: nought while stopped or shed; null when it leaves its draw to its power comp.</summary>
    public float? OwnDraw
    {
        get
        {
            if (Props.drawQuantity.NullOrEmpty()) return null;
            if (Stopped || !SwitchedOn) return 0f;
            return TryGetQuantity(Props.drawQuantity!, out float watts) ? Mathf.Max(0f, watts) : 0f;
        }
    }

    /// <summary>Sets the power comp's draw to its own, while it has power (the game sets it again whenever the power comes back).</summary>
    void SetDraw()
    {
        if (power is not { PowerOn: true } || OwnDraw is not { } watts) return;
        power.PowerOutput = -watts;
    }

    void WatchBatteries()
    {
        bool was = shed, wasQuiet = quieted;
        quieted = Props.quietRank > 0 && !Props.drawQuantity.NullOrEmpty() && !keepOn && SwitchedOn && parent.Spawned && QuietOrders.IsQuiet(parent.Map);
        if (Props.shedRank <= 0 || Props.drawQuantity.NullOrEmpty() || keepOn || !SwitchedOn
            || MachineShedding.Batteries(power?.PowerNet) is not { } batteries)
        {
            shedDepth = 0;
            shed = false;
        }
        else
        {
            shedDepth = MachineShedding.Depth(batteries.share, batteries.charging, shedDepth);
            shed = ChargeReserveRule.IsOut(Props.shedRank, shedDepth);
        }
        shed |= quieted;
        if (shed == was && quieted == wasQuiet) return;
        RecacheStageEffects();
        rest.Break();
        Log.Record(new MachineLine(Find.TickManager.TicksGame, "", "", shed ? MachineLine.ShedStage : MachineLine.BackStage), Find.TickManager.TicksGame);
        // FX15: its amber lamp from the moment it is shed, out the moment it comes back (another faction's machine shows it too).
        if (shed && !quieted)
        {
            Effects.BuildingFx.ShedLamp(parent, ShedLampKey);
            if (Seen.Wants("framework.shed-lamp", parent)) Seen.Note("framework.shed-lamp", parent, Props.shedRank.ToString(), parent.def.defName);
        }
        else Effects.BuildingFx.DropLamp(parent, ShedLampKey);
        if (!shed || parent.Faction != Faction.OfPlayer) return;
        if (quieted)
        {
            if (MayNotify("quiet", MessageCooldown))
                Messages.Message("PhobosFramework_MachineQuietMessage".Translate(parent.LabelShort.Named("MACHINE")), parent, MessageTypeDefOf.SilentInput);
            if (Seen.Wants("machines.quiet", parent)) Seen.Note("machines.quiet", parent, Props.quietRank.ToString());
            return;
        }
        if (MayNotify("shed", MessageCooldown))
            Messages.Message("PhobosFramework_MachineShedMessage".Translate(parent.LabelShort.Named("MACHINE")), parent, MessageTypeDefOf.CautionInput);
        if (Seen.Wants("machines.shed", parent)) Seen.Note("machines.shed", parent, Props.shedRank.ToString());
    }

    /// <summary>The player's order: keep running however low the batteries fall, or let it switch itself off again (MS8).</summary>
    public void SetKeepOn(bool on)
    {
        keepOn = on;
        rest.Break();
        UpdateNow();
    }

    // ---- Parts by role (slice 2b) ----

    /// <summary>The kit that says which parts this machine takes: the first of its systems' workers that answers, or null for none.</summary>
    public IMachinePartKit? PartKit
    {
        get
        {
            if (partKitFound) return partKit;
            partKitFound = true;
            foreach (PhobosBuildingSystemDef system in Props.systems)
            {
                if (system.Worker is IMachinePartKit kit)
                {
                    partKit = kit;
                    break;
                }
            }
            return partKit;
        }
    }

    /// <summary>The parts fitted, in the order they went in.</summary>
    public IReadOnlyList<MachinePart> Parts => parts;

    /// <summary>The orders to fit or take out parts, the first at work; none without a kit.</summary>
    public IReadOnlyList<MachinePartOrder> PartOrders => partWork?.orders ?? (IReadOnlyList<MachinePartOrder>)System.Array.Empty<MachinePartOrder>();

    /// <summary>The parts as they will be once every order is done: those fitted, less those ordered out, with those ordered in.</summary>
    public List<ThingDef> PartsAfterOrders()
    {
        var after = new List<ThingDef>();
        foreach (MachinePart part in parts)
        {
            if (part.def != null) after.Add(part.def);
        }
        foreach (MachinePartOrder order in PartOrders)
        {
            if (order.fit != null) after.Add(order.fit);
            else if (order.takeOut != null) after.Remove(order.takeOut);
        }
        return after;
    }

    /// <summary>Why this item may not be ordered in, or null when it may (the kit's own answer).</summary>
    public string? FitRefusal(ThingDef item)
    {
        if (PartKit is not { } kit) return "PhobosFramework_MachinePartsNone".Translate().Resolve();
        if (kit.RoleOf(item) == null) return "PhobosFramework_MachinePartNotOne".Translate(item.label.Named("PART")).Resolve();
        return kit.Refusal(this, item, PartsAfterOrders());
    }

    /// <summary>Orders an item fitted, if the kit allows it now: a builder brings one and fits it. Returns the refusal, or null once ordered.</summary>
    public string? OrderFit(ThingDef item)
    {
        if (FitRefusal(item) is { } refused) return refused;
        partWork!.orders.Add(new MachinePartOrder { fit = item, role = PartKit!.RoleOf(item)! });
        rest.Break();
        return null;
    }

    /// <summary>Orders a fitted part taken out: a builder takes it out and puts it down beside the machine.</summary>
    public void OrderTakeOut(int index)
    {
        if (partWork == null || index < 0 || index >= parts.Count || parts[index].def == null) return;
        partWork.orders.Add(new MachinePartOrder { takeOut = parts[index].def, role = parts[index].role });
        rest.Break();
    }

    /// <summary>Drops an order, putting down an item already brought for it.</summary>
    public void CancelOrder(int index) => partWork?.Cancel(index, parent.MapHeld);

    /// <summary>A builder fitted a part (<see cref="MachinePartWork"/>).</summary>
    internal void FitPart(ThingDef item, string role, float wear)
    {
        parts.Add(new MachinePart(item, role, wear));
        Log.Record(new MachineLine(Find.TickManager.TicksGame, item.defName, role, MachineLine.FittedStage), Find.TickManager.TicksGame);
        if (Seen.Wants("machines.part-fitted", parent, role)) Seen.Note("machines.part-fitted", parent, item.defName, role);
        rest.Break();
        UpdateNow();
        DrawPartsAgain();
    }

    /// <summary>A builder took a part out: the most worn of that kind, put down beside the machine with its wear in its hit points.</summary>
    internal void TakeOutPart(ThingDef item, string role)
    {
        int found = -1;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].def == item && parts[i].role == role && (found < 0 || parts[i].wear > parts[found].wear)) found = i;
        }
        if (found < 0) return;
        MachinePart part = parts[found];
        parts.RemoveAt(found);
        Log.Record(new MachineLine(Find.TickManager.TicksGame, item.defName, role, MachineLine.TakenOutStage), Find.TickManager.TicksGame);
        PutDownItem(item, part.wear);
        rest.Break();
        UpdateNow();
        DrawPartsAgain();
    }

    /// <summary>
    /// A part is lost where it stands, nothing put down (Framework 0.656.0: a machine mind that leaves the part it lived in). The first part of the role
    /// whose item matches; whether one was found.
    /// </summary>
    public bool LosePart(string role, System.Func<ThingDef, bool>? which = null)
    {
        int found = parts.FindIndex(part => part.def != null && part.role == role && (which == null || which(part.def)));
        if (found < 0) return false;
        ThingDef item = parts[found].def!;
        parts.RemoveAt(found);
        Log.Record(new MachineLine(Find.TickManager.TicksGame, item.defName, role, MachineLine.TakenOutStage), Find.TickManager.TicksGame);
        rest.Break();
        UpdateNow();
        DrawPartsAgain();
        return true;
    }

    // ---- Drawn by how full it is (Framework 0.633.0) ----

    PhobosMachineFillLooksExtension? FillLooks => parent.def.GetModExtension<PhobosMachineFillLooksExtension>();

    /// <summary>How many parts its kit takes in all, across every role; nought without a kit.</summary>
    public int SlotCount
    {
        get
        {
            if (PartKit is not { } kit) return 0;
            int slots = 0;
            foreach (string role in kit.Roles(parent.def)) slots += kit.SlotsFor(parent.def, role);
            return slots;
        }
    }

    /// <summary>Which of its fill pictures these parts make, or -1 for a machine without them.</summary>
    public int FillStep(int fitted) => FillLooks is { } looks ? looks.StepFor(fitted, SlotCount) : -1;

    /// <summary>The fill picture for a step, for the parts window; null for a machine without them.</summary>
    public (Material material, Vector2 size)? FillPicture(int step) =>
        FillLooks is { } looks && step >= 0 ? (looks.MaterialFor(step), looks.drawSize) : null;

    void DrawPartsAgain()
    {
        if (FillLooks != null && parent.Spawned) parent.Map.mapDrawer.MapMeshDirty(parent.Position, MapMeshFlagDefOf.Things);
        foreach (ThingComp comp in parent.AllComps)
        {
            if (comp is IMachinePartsWatcher watcher) watcher.PartsChanged();
        }
    }

    /// <summary>A machine drawn by how full it is shows that picture in place of its own.</summary>
    public override bool DontDrawParent() => FillLooks != null;

    /// <summary>Its fill picture, into the map's mesh with the building: nothing is drawn each frame.</summary>
    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (FillLooks is not { } looks) return;
        int step = looks.StepFor(parts.Count, SlotCount);
        Vector3 at = parent.DrawPos + looks.drawOffset;
        at.y = parent.DrawPos.y;
        Printer_Plane.PrintPlane(layer, at, looks.drawSize, looks.MaterialFor(step));
        if (Seen.Wants("machines.fill-look", parent, step.ToString())) Seen.Note("machines.fill-look", parent, looks.texPath + step, step.ToString());
    }

    /// <summary>Puts an item down beside the machine with this much wear; one worn through is thrown away.</summary>
    internal void PutDownItem(ThingDef item, float wear)
    {
        if (parent.MapHeld is { } map) PutDown(item, wear, parent.PositionHeld, map);
    }

    static void PutDown(ThingDef item, float wear, IntVec3 at, Map map)
    {
        if (wear >= 1f) return;
        Thing thing = ThingMaker.MakeThing(item, GenStuff.DefaultStuffFor(item));
        if (thing.def.useHitPoints) thing.HitPoints = Mathf.Max(1, Mathf.RoundToInt(thing.MaxHitPoints * (1f - Mathf.Clamp01(wear))));
        GenPlace.TryPlaceThing(thing, at, map, ThingPlaceMode.Near);
    }

    // ---- Graphs (MS11) ----

    /// <summary>The last two days of a shown reading, hourly, or null before its first hour; saved with the game.</summary>
    /// <remarks>A system that keeps its own graphs (a Chemistry works', a sample each look) gives its own (Framework 0.831.0).</remarks>
    public HistoryRing? HistoryOf(MachineSystemState state, int quantity)
    {
        if (state.Spec.Worker.KeepsOwnHistory)
        {
            int system = SystemOf(state);
            return system >= 0 ? state.Spec.Worker.History(reading[system], quantity) : null;
        }
        return history != null && history.TryGetValue(ValueKey(state, quantity), out HistoryRing? ring) ? ring : null;
    }

    /// <summary>A reading in words, as its system words it where it has its own (a Chemistry works', Framework 0.831.0), else the model's.</summary>
    public string ReadingWords(MachineSystemState state, int quantity)
    {
        int system = SystemOf(state);
        double value = state.values[quantity];
        return (system >= 0 ? state.Spec.Worker.Words(reading[system], quantity, value) : null) ?? MachineWords.Reading(state.Spec.quantities[quantity], value);
    }

    int SystemOf(MachineSystemState state)
    {
        EnsureStates();
        return states!.IndexOf(state);
    }

    void KeepHistory()
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (hour == lastHistoryHour) return;
        lastHistoryHour = hour;
        history ??= new Dictionary<string, HistoryRing>();
        foreach (MachineSystemState state in states!)
        {
            if (state.Spec.Worker.KeepsOwnHistory) continue;
            for (int q = 0; q < state.values.Length; q++)
            {
                if (state.Spec.quantities[q].hidden) continue;
                string key = ValueKey(state, q);
                if (!history.TryGetValue(key, out HistoryRing? ring)) history[key] = ring = new HistoryRing(HistoryHours);
                ring.Push((float)state.values[q]);
            }
        }
    }

    // ---- The alert (MS10) ----

    /// <summary>
    /// What needs seeing to now, a sentence for each, for "Machine needs seeing to": a stage that stops or harms it; a warning stage that
    /// says something (its message's words, said by the alert while it holds); being off to save the batteries. A machine switched off by the
    /// player is left out. Nothing: an empty list.
    /// </summary>
    public void Troubles(List<string> into)
    {
        if (!SwitchedOn || parent.Faction != Faction.OfPlayer) return;
        EnsureStates();
        string label = parent.LabelShort;
        foreach (MachineSystemState state in states!)
        {
            for (int q = 0; q < state.values.Length; q++)
            {
                if (state.CurrentStage(q) is not { } stage) continue;
                string? sentence = null;
                foreach (MachineEffect effect in stage.effects)
                {
                    if (effect is Effect_Message { message: not "" } said)
                    {
                        sentence = MachineAttention.Words(said.message, label, state.Spec.label).Resolve();
                        break;
                    }
                }
                if (sentence == null && stage.Severe)
                {
                    string reading = (state.Spec.quantities[q].detailLabel ?? state.Spec.quantities[q].label).CapitalizeFirst();
                    sentence = "PhobosFramework_MachineTroubleStage".Translate(reading.Named("READING"), stage.label.Named("STAGE")).Resolve();
                }
                if (sentence != null && !into.Contains(sentence)) into.Add(sentence);
            }
        }
        if (quieted || QuietOrders.IsHeldOff(parent)) into.Add("PhobosFramework_MachineQuietLine".Translate().Resolve());
        else if (shed) into.Add("PhobosFramework_MachineShedLine".Translate().Resolve());
    }

    // ---- As a building machine (IBuildingMachine, Framework 0.812.0) ----

    public ThingWithComps Building => parent;

    /// <summary>Every line of the building's log is one it can say, a works' excepted, which the works says first (<see cref="MachineLogWords.Of(ThingWithComps, MachineLine)"/>).</summary>
    public bool Says(MachineLine line, out string? words)
    {
        words = MachineLogWords.Of(this, line);
        return true;
    }

    void IMachineStageWatcher.StageChanged(MachineSystemState state, int q, StageSpec? old, StageSpec? entered, int index)
    {
        if (!state.staged) return;
        int system = SystemOf(state);
        if (system >= 0 && state.Spec.Worker.StageChanged(reading[system], q, entered, index)) return;
        Log.Record(new MachineLine(Find.TickManager.TicksGame, state.Spec.defName, state.Spec.quantities[q].name, index), Find.TickManager.TicksGame);
        if (entered is { Recorded: true } && Seen.On)
        {
            string key = "machines.stage." + state.Spec.quantities[q].name;
            Seen.Note(key, parent, entered.label, entered.label);
        }
    }

    /// <summary>A builder's service set a reading back: recorded in the log, and the machine looked at again.</summary>
    internal void Serviced(MachineSystemState state, int quantity, float value)
    {
        state.values[quantity] = SystemIntegrator.Clamp(value, state.min[quantity], state.max[quantity]);
        Log.Record(new MachineLine(Find.TickManager.TicksGame, state.Spec.defName, state.Spec.quantities[quantity].name, MachineLine.ServicedStage), Find.TickManager.TicksGame);
        rest.Break();
        UpdateNow();
    }

    // ---- Messages and letters (IMachineNotices) ----

    public bool MayNotify(string key, float cooldownHours)
    {
        int now = Find.TickManager.TicksGame;
        if (lastNotice.TryGetValue(key, out int last) && now - last < cooldownHours * ElapsedRule.TicksPerHour) return false;
        lastNotice[key] = now;
        return true;
    }

    float IMachineNotices.MessageCooldownHours => MessageCooldown;

    float IMachineNotices.LetterCooldownHours => LetterCooldown;

    /// <summary>A building's messages have one wording: heat round it is its room's, not a passing fire's.</summary>
    string IMachineNotices.Words(string plain, string hotAir) => plain;

    void IMachineNotices.SaidByAlert(MachineContext context)
    {
        if (Seen.Wants("machines.alert-says", parent, context.StageKey)) Seen.Note("machines.alert-says", parent, context.StageKey, context.StageKey);
    }

    // ---- The host (MS3) ----

    Thing IMachineHost.Thing => parent;

    public float Ambient => parent.Spawned ? parent.AmbientTemperature : 21f;

    public bool TryGetQuantity(string name, out float value)
    {
        if (Locate(name, out MachineSystemState? state, out int index))
        {
            value = (float)state!.values[index];
            return true;
        }
        value = 0f;
        return false;
    }

    public void AddToQuantity(string name, float amount)
    {
        if (!Locate(name, out MachineSystemState? state, out int index)) return;
        state!.values[index] = SystemIntegrator.Clamp(state.values[index] + amount, state.min[index], state.max[index]);
        rest.Break();
    }

    public void SetQuantity(string name, float value)
    {
        if (!Locate(name, out MachineSystemState? state, out int index)) return;
        state!.values[index] = SystemIntegrator.Clamp(value, state.min[index], state.max[index]);
        rest.Break();
    }

    bool Locate(string name, out MachineSystemState? found, out int index)
    {
        EnsureStates();
        foreach (MachineSystemState state in states!)
        {
            index = state.Spec.QuantityIndex(name);
            if (index < 0) continue;
            found = state;
            return true;
        }
        found = null;
        index = -1;
        return false;
    }

    // A building's parts by role (slice 2b): a role's health is its parts' average soundness, its work their average share given; with none
    // of the role, the fallback, as a vehicle without such a part reads. Wear to a role is taken from its most worn part, as a share of its
    // life: a building part has no hit points of its own (the points asked for are a vehicle's).
    float IMachineHost.PartHealthShare(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (MachinePart part in parts)
        {
            if (part.role != role) continue;
            sum += part.Health;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    float IMachineHost.RoleEfficiency(string role, float missing)
    {
        float sum = 0f;
        int count = 0;
        foreach (MachinePart part in parts)
        {
            if (part.role != role) continue;
            sum += part.working;
            count++;
        }
        return count == 0 ? missing : sum / count;
    }

    void IMachineHost.WearRole(string role, float amount, float shareOfHealth)
    {
        MachinePart? worst = null;
        foreach (MachinePart part in parts)
        {
            if (part.role == role && (worst == null || part.wear > worst.wear)) worst = part;
        }
        if (worst == null || shareOfHealth <= 0f) return;
        worst.wear = Mathf.Clamp01(worst.wear + shareOfHealth);
        rest.Break();
    }

    /// <summary>A building's systems read no vehicle setting; a setting named in its XML is off.</summary>
    bool IMachineHost.FlagOn(string setting) => false;

    public bool FiguresOnly => MachineFiguresOnly.On;

    double IMachineHost.StepHours => StepHoursUsed;

    // ---- Saving ----

    static string ValueKey(MachineSystemState state, int quantity) => state.Spec.defName + "/" + state.Spec.quantities[quantity].name;

    public override void PostExposeData()
    {
        base.PostExposeData();
        if (Scribe.mode == LoadSaveMode.Saving && states != null)
        {
            savedValues = new Dictionary<string, float>();
            foreach (MachineSystemState state in states)
            {
                for (int i = 0; i < state.values.Length; i++)
                {
                    if (!state.Spec.quantities[i].Derived) savedValues[ValueKey(state, i)] = (float)state.values[i];
                }
            }
        }
        Scribe_Collections.Look(ref savedValues, "PhobosMachine_Values", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref lastUpdateTick, "PhobosMachine_LastUpdate", -1);
        Scribe_Values.Look(ref workedTicks, "PhobosMachine_WorkedTicks");
        Scribe_Values.Look(ref lastWorkedTick, "PhobosMachine_LastWorked", -99999);
        Scribe_Collections.Look(ref Log.lines, "PhobosMachine_Log", LookMode.Deep);
        Scribe_Collections.Look(ref parts, "PhobosMachine_Parts", LookMode.Deep);
        Scribe_Values.Look(ref shedDepth, "PhobosMachine_ShedDepth");
        Scribe_Values.Look(ref shed, "PhobosMachine_Shed");
        Scribe_Values.Look(ref keepOn, "PhobosMachine_KeepOn");
        Scribe_Collections.Look(ref lastNotice, "PhobosMachine_LastNotice", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.Saving) savedHistory = HistoryToSave();
        Scribe_Collections.Look(ref savedHistory, "PhobosMachine_History", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref lastHistoryHour, "PhobosMachine_HistoryHour", -1);
        if (Scribe.mode == LoadSaveMode.Saving && states != null) savedHistory = null;
        if (HasServices)
        {
            service ??= new MachineService(this);
            Scribe_Deep.Look(ref service, "PhobosMachine_Service", this);
            service ??= new MachineService(this);
        }
        if (PartKit != null)
        {
            partWork ??= new MachinePartWork(this);
            Scribe_Deep.Look(ref partWork, "PhobosMachine_PartWork", this);
            partWork ??= new MachinePartWork(this);
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            savedValues ??= new Dictionary<string, float>();
            lastNotice ??= new Dictionary<string, int>();
            Log.lines ??= new List<MachineLine>();
            Log.lines.RemoveAll(line => line == null);
            parts ??= new List<MachinePart>();
            // A part whose item a removed mod took with it is dropped, said in the log, never a red error.
            parts.RemoveAll(part => part?.def == null);
        }
    }

    // ---- What the player reads ----

    /// <summary>The one thing it waits for, or why it is not running: switched off to save the batteries, a system's own line, a service.</summary>
    public string? WaitsFor()
    {
        EnsureStates();
        if (quieted || QuietOrders.IsHeldOff(parent)) return "PhobosFramework_MachineQuietLine".Translate().Resolve();
        if (trip?.Line is { } tripped) return tripped;
        if (shed) return "PhobosFramework_MachineShedLine".Translate().Resolve();
        for (int s = 0; s < states!.Count; s++)
        {
            if (states[s].Spec.Worker.Line(reading[s]) is { } line) return line;
        }
        return service?.Line();
    }

    public override string CompInspectStringExtra()
    {
        EnsureStates();
        var text = new StringBuilder();
        GeneratorLine(text);
        foreach (MachineSystemState state in states!)
        {
            for (int q = 0; q < state.values.Length; q++)
            {
                QuantitySpec quantity = state.Spec.quantities[q];
                if (quantity.hidden || !quantity.inspectLine) continue;
                if (text.Length > 0) text.Append('\n');
                text.Append(quantity.label.CapitalizeFirst()).Append(": ").Append(ReadingWords(state, q));
                if (state.CurrentStage(q) is { label.Length: > 0 } stage) text.Append(" (").Append(stage.label).Append(')');
            }
        }
        if (WaitsFor() is { } line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        return text.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Props.shedRank <= 0 || Props.drawQuantity.NullOrEmpty()) yield break;
        // The player's order over shedding (MS8): the game's own power-switch picture, as its switches use.
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosFramework_MachineKeepOn".Translate(),
            defaultDesc = "PhobosFramework_MachineKeepOnDesc".Translate(),
            icon = KeepOnIcon.Texture,
            isActive = () => keepOn,
            toggleAction = () => SetKeepOn(!keepOn),
        };
    }

    static readonly CachedTexture KeepOnIcon = new("UI/Commands/DesirePower");
}

/// <summary>What a building's inputs, conditions and effects read: the shared context, with the building's comp.</summary>
public class BuildingContext : MachineContext
{
    public readonly CompPhobosMachine Comp;

    public BuildingContext(CompPhobosMachine comp, MachineSystemState machine) : base(comp, machine) => Comp = comp;

    /// <summary>
    /// A parameter as the building's fitted upgrades leave it (Framework 0.795.0; the finishing plan's step 2): their factors and floors, in a
    /// vehicle fitting's words, on what the system declares. A parameter the system does not declare reads nought, as a vehicle's does.
    /// </summary>
    public override float Parameter(string name)
    {
        if (!Machine.Parameters.TryGetValue(name, out double value)) return 0f;
        return Comp.Upgrades is { } upgrades ? upgrades.Parameter(Machine.Spec.defName, name, (float)value) : (float)value;
    }
}

/// <summary>
/// Whether the player chose figures only (Framework 0.629.0; the owner's card of 12 Dec 2026, "Cover buildings too"): the vehicles' setting
/// "Figures only, no consequences", read by our buildings' machines too. The vehicles fill it; without them there is no such setting.
/// </summary>
public static class MachineFiguresOnly
{
    public static System.Func<bool>? Source;

    public static bool On => Source?.Invoke() ?? false;
}

/// <summary>One line of a building machine's log: a reading entering a stage, a service done, a part fitted or taken out, or the machine
/// switching itself off for its batteries and back (Framework 0.629.0; parts and shedding 0.631.0).</summary>
public sealed class MachineLine : IExposable, IMachineLogLine<MachineLine>
{
    /// <summary>The stage a line records for a builder's service.</summary>
    public const int ServicedStage = -2;
    /// <summary>A part fitted: <see cref="system"/> holds the item's defName, <see cref="quantity"/> its role.</summary>
    public const int FittedStage = -3;
    /// <summary>A part taken out, as <see cref="FittedStage"/>.</summary>
    public const int TakenOutStage = -4;
    /// <summary>Switched itself off to save its net's batteries.</summary>
    public const int ShedStage = -5;
    /// <summary>Back on once the batteries charged again.</summary>
    public const int BackStage = -6;
    /// <summary>Tripped by a hard hit aboard a ship; reset by a builder; back by itself after a day (Framework 0.994.0, SA11 and SA12).</summary>
    public const int TrippedStage = -7, ResetStage = -8, CameBackStage = -9;

    int tick;
    public string system = "";
    public string quantity = "";
    /// <summary>The stage entered (-1: none), or one of the kinds of line above.</summary>
    public int stage;

    public MachineLine() { }

    public MachineLine(int tick, string system, string quantity, int stage)
    {
        this.tick = tick;
        this.system = system;
        this.quantity = quantity;
        this.stage = stage;
    }

    public int Tick => tick;

    public bool Same(MachineLine other) => other.system == system && other.quantity == quantity && other.stage == stage;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref system, "system", "");
        Scribe_Values.Look(ref quantity, "quantity", "");
        Scribe_Values.Look(ref stage, "stage", -1);
    }
}

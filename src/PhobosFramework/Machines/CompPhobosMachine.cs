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
/// A building of ours that carries the shared machine model (Framework 0.629.0; docs/development/machine-systems.md, slice 2, MS4): its
/// systems' readings move by their flows, take stages and do what the stages say, exactly as a vehicle's do, on the building's rare tick.
/// It is the model's host for a building; what only a building has (the work done at it, its power, its fuel, a builder's service) is
/// read through <see cref="BuildingContext"/> and the building inputs.
/// </summary>
/// <remarks>
/// A look comes once every 250 ticks: the game spreads rare-ticking things across them. An idle machine whose readings hold steady rests
/// (<see cref="MachineRest"/>, shared with vehicles) and costs a few comparisons until something changes. A building has no parts of its
/// own yet: a part's health or work reads its fallback, and part wear does nothing.
/// </remarks>
public class CompPhobosMachine : ThingComp, IMachineHost, IMachineStageWatcher
{
    /// <summary>The longest step the integrator takes, in hours (as the vehicles' default, 1.5 minutes).</summary>
    const double StepHoursUsed = 0.025;
    /// <summary>The most hours a look catches up after the building was away (as the vehicles').</summary>
    const double MaxCatchUpHours = 24;
    /// <summary>Lines the log keeps, and how soon the same event again is one line (agent defaults).</summary>
    const int LogLines = 40, LogSameGapTicks = GenDate.TicksPerHour;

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
    bool updating;
    readonly MachineRest rest = new();
    MachineService? service;

    /// <summary>What happened to it: its stages, and its services.</summary>
    public readonly MachineLog<MachineLine> Log = new(LogLines, 0, LogSameGapTicks);

    CompPowerTrader? power;
    CompRefuelable? fuel;
    CompFlickable? flick;

    public IReadOnlyList<MachineSystemState> States
    {
        get
        {
            EnsureStates();
            return states!;
        }
    }

    /// <summary>The service a builder is wanted for, or null.</summary>
    public MachineService? Service => service;

    // ---- What a building reads (MS5) ----

    /// <summary>The share of the time since the last look someone (or something) worked at it, 0 to 1.</summary>
    public float WorkedShare => workedShare;

    /// <summary>Whether it was worked at in the last look's span.</summary>
    public bool WorkingNow => Find.TickManager.TicksGame - lastWorkedTick <= GenTicks.TickRareInterval + 50;

    public bool PowerOn => power is { PowerOn: true };

    public bool SwitchedOn => flick == null || flick.SwitchIsOn;

    /// <summary>Its fuel as a share of its tank, or 0 without one.</summary>
    public float FuelShare => fuel is { Props.fuelCapacity: > 0f } ? fuel.Fuel / fuel.Props.fuelCapacity : 0f;

    // ---- What a building does (MS6) ----

    /// <summary>How fast work goes at it, from the stages in force (<see cref="Effect_WorkSpeed"/>): 1 at its best.</summary>
    public float WorkSpeedFactor => workSpeed;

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

    // ---- Life ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        fuel = parent.GetComp<CompRefuelable>();
        flick = parent.GetComp<CompFlickable>();
        EnsureStates();
        if (HasServices) MapRegistry<IBuildingWork>.Add(parent.Map, service ??= new MachineService(this));
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        if (service == null) return;
        MapRegistry<IBuildingWork>.Remove(map, service);
        service.StopWork(map);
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
        Look();
    }

    public override void CompTick()
    {
        base.CompTick();
        // A building that ticks every tick: the same look, spread across 250 ticks by its id.
        if (parent.IsHashIntervalTick(GenTicks.TickRareInterval)) Look();
    }

    void Look()
    {
        if (!parent.Spawned) return;
        using (PhobosTiming.Measure("machine rare tick"))
        {
            if (rest.MaySkip(parent, workedTicks == 0, Ambient, fuel?.Fuel ?? 0f)) return;
            UpdateNow();
        }
    }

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
            // The stages the readings give, taken quietly: only a change after this is an event.
            for (int i = 0; i < state.values.Length; i++) state.stage[i] = MachineStages.StageOf(state, i, true);
            states.Add(state);
            reading.Add(context);
            staging.Add(new BuildingContext(this, state));
        }
        if (lastUpdateTick < 0 && Current.Game != null) lastUpdateTick = Find.TickManager.TicksGame;
        RecacheWorkSpeed();
    }

    /// <summary>Catches its systems up to now: flows, stages and their effects, then its service.</summary>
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
                context.StageKey = "";
                context.StageFalling = true;
                MachineStages.Evaluate(states[s], context, (float)hours, true, this);
            }
            RecacheWorkSpeed();
            service?.Look();
            rest.Settle(workedShare <= 0f && (service == null || !service.Wanted), states, hours, parent, Ambient, fuel?.Fuel ?? 0f);
        }
        finally
        {
            updating = false;
        }
    }

    void RecacheWorkSpeed()
    {
        float factor = 1f;
        for (int s = 0; s < states!.Count; s++)
        {
            MachineSystemState state = states[s];
            for (int q = 0; q < state.values.Length; q++)
            {
                if (state.CurrentStage(q) is not { } stage) continue;
                foreach (MachineEffect effect in stage.effects)
                {
                    if (effect is Effect_WorkSpeed speed && effect.Active(reading[s])) factor *= speed.factor;
                }
            }
        }
        workSpeed = Mathf.Max(0f, factor);
    }

    void IMachineStageWatcher.StageChanged(MachineSystemState state, int q, StageSpec? old, StageSpec? entered, int index)
    {
        if (!state.staged) return;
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

    // A building has no parts of its own yet (machine-systems.md, MS4): a part's health and work read their fallback.
    float IMachineHost.PartHealthShare(string role, float missing) => missing;
    float IMachineHost.RoleEfficiency(string role, float missing) => missing;
    void IMachineHost.WearRole(string role, float amount, float shareOfHealth) { }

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
        if (HasServices)
        {
            service ??= new MachineService(this);
            Scribe_Deep.Look(ref service, "PhobosMachine_Service", this);
            service ??= new MachineService(this);
        }
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            savedValues ??= new Dictionary<string, float>();
            Log.lines ??= new List<MachineLine>();
            Log.lines.RemoveAll(line => line == null);
        }
    }

    // ---- What the player reads ----

    public override string CompInspectStringExtra()
    {
        EnsureStates();
        var text = new StringBuilder();
        foreach (MachineSystemState state in states!)
        {
            for (int q = 0; q < state.values.Length; q++)
            {
                QuantitySpec quantity = state.Spec.quantities[q];
                if (quantity.hidden) continue;
                if (text.Length > 0) text.Append('\n');
                text.Append(quantity.label.CapitalizeFirst()).Append(": ").Append(MachineWords.Reading(quantity, state.values[q]));
                if (state.CurrentStage(q) is { label.Length: > 0 } stage) text.Append(" (").Append(stage.label).Append(')');
            }
        }
        if (service?.Line() is { } line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        return text.ToString();
    }
}

/// <summary>What a building's inputs, conditions and effects read: the shared context, with the building's comp.</summary>
public class BuildingContext : MachineContext
{
    public readonly CompPhobosMachine Comp;

    public BuildingContext(CompPhobosMachine comp, MachineSystemState machine) : base(comp, machine) => Comp = comp;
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

/// <summary>One line of a building machine's log: a reading entering a stage, or a service done (Framework 0.629.0).</summary>
public sealed class MachineLine : IExposable, IMachineLogLine<MachineLine>
{
    /// <summary>The stage a line records for a builder's service.</summary>
    public const int ServicedStage = -2;

    int tick;
    public string system = "";
    public string quantity = "";
    /// <summary>The stage entered (-1: none), or <see cref="ServicedStage"/>.</summary>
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

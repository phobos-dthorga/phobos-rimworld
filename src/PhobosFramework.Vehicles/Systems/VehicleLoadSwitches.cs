using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The electrical loads: which a vehicle has, which are switched on, shorted or switched by themselves (lights at dusk, near
/// people), and whether each runs. The switches themselves are saved by the comp. Split out of
/// <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file); the comp holds one and
/// forwards what other code reads.
/// </summary>
internal sealed class VehicleLoadSwitches
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleLoadSwitches(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>
    /// Every electrical load on this vehicle: its loadout's, then those the fittings on standing parts bring (Framework 0.129.0, vehicle
    /// accessories: a fridge, a power outlet). A fitting's load never replaces a loadout's of the same name. Rebuilt at each look and whenever
    /// the fittings change; derived, never saved.
    /// </summary>
    public IReadOnlyList<ElectricalLoadSpec> Loads
    {
        get
        {
            if (loadsCache != null) return loadsCache;
            var list = new List<ElectricalLoadSpec>();
            if (comp.Props.loadout != null) list.AddRange(comp.Props.loadout.loads);
            foreach (PhobosVehicleFittingDef def in comp.Fittings.FittedDefs())
            {
                foreach (ElectricalLoadSpec load in def.loads)
                {
                    if (!list.Exists(l => l.name == load.name)) list.Add(load);
                }
            }
            // What it tows may bring loads through the trailer's lead (Framework 0.216.0: a packed cold box). The rules Def lists them; each
            // one's own "available" says whether this tow has it.
            if (comp.Hitch is { Trailer: not null })
            {
                foreach (ElectricalLoadSpec load in CompPhobosVehicleSystems.Rules.towLoads)
                {
                    if (!list.Exists(l => l.name == load.name)) list.Add(load);
                }
            }
            // What its camp sets out may draw on it (Framework 0.231.0: camp lights on a pole). Every vehicle that can camp has them listed;
            // each one's own "available" says whether its camp has any out.
            if (comp.Vehicle.GetComp<CompPhobosCamp>() != null)
            {
                foreach (ElectricalLoadSpec load in CompPhobosVehicleSystems.Rules.campLoads)
                {
                    if (!list.Exists(l => l.name == load.name)) list.Add(load);
                }
            }
            loadsCache = list;
            return list;
        }
    }

    internal List<ElectricalLoadSpec>? loadsCache;

    /// <summary>Whether a load of the loadout is on: switched on by the player when it has a switch, and its own condition holds.</summary>
    public bool SwitchOn(string name)
    {
        ElectricalLoadSpec? load = LoadNamed(name);
        return load != null && IsOn(load);
    }

    /// <summary>The load of this name, the loadout's or a fitting's, or null.</summary>
    public ElectricalLoadSpec? LoadNamed(string name)
    {
        IReadOnlyList<ElectricalLoadSpec> loads = Loads;
        for (int i = 0; i < loads.Count; i++)
        {
            if (loads[i].name == name) return loads[i];
        }
        return null;
    }

    public bool LoadActive(string name)
    {
        if (comp.states == null || comp.states.Count == 0) return false;
        foreach (ElectricalLoadSpec load in Loads)
        {
            if (load.name != name) continue;
            if (load.toggle && !IsOn(load)) return false;
            if (!AutoHolds(load)) return false;
            if (IsShorted(load)) return false;
            if (comp.AccessoryPower.OnHouseBattery(load))
            {
                if (!comp.AccessoryPower.HouseBatteryRuns) return false;
            }
            else if (comp.Reserve.KeptForStart(load)) return false;
            else if (ElectricsRule.IsShed(load.shedOrder, comp.AccessoryPower.ShedDepth)) return false;
            // Check C1 (Framework 0.129.1): a flat battery with nothing else to carry the loads powers none of them.
            else if (!Powered(load)) return false;
            var context = comp.ReadingContext(comp.states[0]);
            if (load.available != null && !load.available.Holds(context)) return false;
            return load.when == null || load.when.Holds(context);
        }
        return false;
    }

    /// <summary>What one load is doing now, for the Systems tab (Framework 0.117.0). Reads the same rules as <see cref="LoadActive"/>.</summary>
    public LoadState StateOf(ElectricalLoadSpec load)
    {
        if (comp.states == null || comp.states.Count == 0) return LoadState.Idle;
        var context = comp.ReadingContext(comp.states[0]);
        if (load.available != null && !load.available.Holds(context)) return LoadState.NotFitted;
        if (load.toggle && !IsOn(load)) return LoadState.SwitchedOff;
        if (IsShorted(load)) return LoadState.Shorted;
        // Switched on, but its automatic rule does not want it yet (Framework 0.171.0): standing by, as for its own "when".
        if (!AutoHolds(load)) return LoadState.Idle;
        // A camp load on a house battery stops at its cut-off instead of being shed (Framework 0.129.0).
        if (comp.AccessoryPower.OnHouseBattery(load))
        {
            if (!comp.AccessoryPower.HouseBatteryRuns) return LoadState.NoPower;
            return load.when != null && !load.when.Holds(context) ? LoadState.Idle : LoadState.Running;
        }
        // Framework 0.276.3: out to keep enough in the starting battery to start the engine (camp lights with no house battery).
        if (comp.Reserve.KeptForStart(load)) return LoadState.KeptForStart;
        if (ElectricsRule.IsShed(load.shedOrder, comp.AccessoryPower.ShedDepth)) return LoadState.Shed;
        // Check C1 (Framework 0.129.1): the same rule as LoadActive, so the tab and the load agree; before, the tab called a load dead on a
        // flat battery even while the alternator carried it, and the load ran on regardless.
        if (!Powered(load)) return LoadState.NoPower;
        return load.when != null && !load.when.Holds(context) ? LoadState.Idle : LoadState.Running;
    }

    /// <summary>
    /// Whether a load could run now if its work began (Framework 0.115.0, W4): it is fitted, switched on, not shed, and it has power (since
    /// 0.129.1 the one rule, <see cref="LoadsPowered"/>; a camp load, its house battery). Unlike <see cref="LoadActive"/> it does not ask the load's own "when" (a winch's load runs only while it pulls). A vehicle whose
    /// loadout has no such load is not refused: the load is not modelled there.
    /// </summary>
    public bool LoadCouldRun(string name)
    {
        ElectricalLoadSpec? load = LoadNamed(name);
        if (load == null) return true;
        if (comp.states == null || comp.states.Count == 0) return true;
        if (load.toggle && !IsOn(load)) return false;
        if (!LoadAvailable(load)) return false;
        if (IsShorted(load)) return false;
        if (comp.AccessoryPower.OnHouseBattery(load)) return comp.AccessoryPower.HouseBatteryRuns;
        if (comp.Reserve.KeptForStart(load)) return false;
        if (ElectricsRule.IsShed(load.shedOrder, comp.AccessoryPower.ShedDepth)) return false;
        return Powered(load);
    }

    /// <summary>Whether this load has the power it needs: <see cref="LoadsPowered"/>, or none needed for a load that draws nothing (Framework
    /// 0.376.0: a steam locomotive's firebox warmth, which a ruined turbo-generator must not put out).</summary>
    bool Powered(ElectricalLoadSpec load) => load.amps <= 0f || comp.AccessoryPower.LoadsPowered;

    /// <summary>Whether this vehicle has the load fitted (its <c>available</c> condition), so its switch shows.</summary>
    public bool LoadAvailable(ElectricalLoadSpec load) =>
        load.available == null || comp.states == null || comp.states.Count == 0 || load.available.Holds(comp.ReadingContext(comp.states[0]));

    // ---- Loads ----

    /// <summary>The loads a hit to the wiring has shorted now, by name (cross-links G12, Framework 0.123.0): worked out from the conditions in
    /// force at each update and whenever a condition changes. Derived, never saved: the same parts give the same circuits (WiringRule).</summary>
    readonly HashSet<string> shortedLoads = new();
    readonly List<string> shortedBefore = new();
    bool shortsLookedOnce;

    /// <summary>Whether a hit to the wiring has shorted this load.</summary>
    public bool IsShorted(ElectricalLoadSpec load) => shortedLoads.Count > 0 && shortedLoads.Contains(load.name);

    internal void RefreshShortedLoads()
    {
        shortedBefore.Clear();
        shortedBefore.AddRange(shortedLoads);
        shortedLoads.Clear();
        PhobosVehicleLoadoutDef? loadout = comp.Props.loadout;
        if (comp.conditions != null && comp.conditions.Count > 0 && loadout != null && comp.states != null && comp.states.Count > 0)
        {
            List<ElectricalLoadSpec>? candidates = null;
            foreach (VehicleCondition condition in comp.conditions.All)
            {
                StageSpec? stage = condition.CurrentStage;
                if (stage == null) continue;
                SystemContext? context = comp.conditions.ContextFor(condition);
                if (context == null) continue;
                int howMany = 0;
                foreach (MachineEffect shared in stage.effects)
                {
                    // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                    if (shared is not VehicleSystemEffect effect) continue;
                    if (effect.Active(context)) howMany += effect.ShortedLoads;
                }
                if (howMany <= 0) continue;
                candidates ??= Loads.Where(l => l.toggle && LoadAvailable(l)).ToList();
                int seed = Gen.HashCombineInt(comp.Vehicle.thingIDNumber, GenText.StableStringHash(condition.partKey));
                foreach (int index in WiringRule.Pick(seed, candidates.Count, howMany)) shortedLoads.Add(candidates[index].name);
            }
        }
        if (!shortsLookedOnce)
        {
            // The first look after a load: the circuits a save left shorted are no news.
            shortsLookedOnce = true;
            return;
        }
        if (comp.Vehicle.Faction != Faction.OfPlayer || loadout == null) return;
        List<string> fresh = Loads.Where(l => shortedLoads.Contains(l.name) && !shortedBefore.Contains(l.name)).Select(l => l.label).ToList();
        if (fresh.Count == 0) return;
        Messages.Message("PhobosVehicleSystems_MsgWiringShorted".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), fresh.ToCommaList(useAnd: true).Named("LOADS")),
            comp.Vehicle, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("vehicles.wiring-shorted", comp.Vehicle)) Seen.Note("vehicles.wiring-shorted", comp.Vehicle, string.Join(", ", fresh));
    }

    /// <summary>
    /// Where the load's switch stands, as its button shows it. For a load that switches itself (<see cref="Automatic"/>), whether it may
    /// switch itself on at all on this vehicle (on unless the player switched it off); otherwise whether it is switched on.
    /// </summary>
    public bool IsOn(ElectricalLoadSpec load)
    {
        if (Automatic(load)) return !comp.loadSwitches.TryGetValue(AutoKey(load), out bool allowed) || allowed;
        return comp.loadSwitches.TryGetValue(load.name, out bool on) ? on : load.defaultOn;
    }

    /// <summary>Whether a load of this name is fitted and switched on (or has no switch), whether or not it runs now (Framework 0.289.0).</summary>
    public bool LoadSwitchedOn(string name) => LoadNamed(name) is { } load && LoadAvailable(load) && (!load.toggle || IsOn(load));

    /// <summary>Whether this load switches itself now (Framework 0.171.0): it has an automatic rule and the player's setting is on.</summary>
    public bool Automatic(ElectricalLoadSpec load) => load.autoOn != null && VehicleSystemsMod.Settings.autoLights;

    /// <summary>The saved key of an automatic load's "may switch itself on" button: kept apart from the hand switch, so a lamp switched off by
    /// hand before the setting came is not kept dark by it.</summary>
    static string AutoKey(ElectricalLoadSpec load) => "auto:" + load.name;

    /// <summary>Whether a switched-on load is also wanted by its automatic rule (always, for a load switched by hand). Read from the cache
    /// <see cref="RefreshAutoSwitches"/> fills once per look, so buttons and tabs never compute it.</summary>
    internal bool AutoHolds(ElectricalLoadSpec load) => !Automatic(load) || autoWanted.Contains(load.name);

    /// <summary>The automatic loads whose rule holds at the last look. Derived, never saved.</summary>
    readonly HashSet<string> autoWanted = new();

    /// <summary>Works out which automatic loads their rules want on now (Framework 0.171.0). Once per look, from <see cref="RefreshCaches"/>.</summary>
    internal void RefreshAutoSwitches()
    {
        autoWantedBefore.Clear();
        autoWantedBefore.UnionWith(autoWanted);
        autoWanted.Clear();
        if (!VehicleSystemsMod.Settings.autoLights || comp.states == null || comp.states.Count == 0 || comp.Tier != DetailTier.Full) return;
        var context = comp.ReadingContext(comp.states[0]);
        foreach (ElectricalLoadSpec load in Loads)
        {
            if (load.autoOn == null || !load.autoOn.Holds(context)) continue;
            autoWanted.Add(load.name);
            if (!autoWantedBefore.Contains(load.name) && IsOn(load) && SeenInPlay.On) Seen.Note("vehicles.lights-auto", comp.Vehicle, load.name, variant: load.name);
        }
    }

    readonly HashSet<string> autoWantedBefore = new();

    public void SetSwitch(ElectricalLoadSpec load, bool on)
    {
        // A switch is a change from outside the look: a resting vehicle is looked at fully next time, so a load switched on is felt at once.
        comp.BreakRest();
        if (on) comp.Reserve.OverrideReserve(load);
        comp.loadSwitches[Automatic(load) ? AutoKey(load) : load.name] = on;
        if (comp.states != null && comp.states.Count > 0) comp.loadAmps = comp.EngineLoads.SumLoads(comp.ReadingContext(comp.states[0]));
        // The light follows the switch at once, not at the next rare tick (Framework 0.171.0).
        if (load.beam != null) comp.Beams.Update();
        if (load.name == WorkLamps.LoadName) comp.Lamps.Update();
        if (load.name == Searchlight.LoadName) comp.Spot.Update();
    }
}

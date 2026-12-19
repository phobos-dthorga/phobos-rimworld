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
/// Vehicle accessories' power (Framework 0.129.0; docs/development/vehicle-accessories.md, the power budget): the house battery, the
/// outlet, the fridge, whether the loads have power and which are shed when the charge runs low. Split out of
/// <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's card rv-systems-file); the comp holds one and
/// forwards what other code reads.
/// </summary>
internal sealed class VehicleAccessoryPower
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleAccessoryPower(CompPhobosVehicleSystems comp) => this.comp = comp;

    internal const string HouseChargeQuantity = "houseCharge";

    /// <summary>What the camp loads draw from the house battery now, in amps (0 without one). Derived, never saved.</summary>
    public float CampLoadAmps { get; internal set; }

    /// <summary>Whether a house battery is fitted on a standing part.</summary>
    public bool HouseBatteryFitted => comp.Fittings.Grants(CompPhobosVehicleSystems.HouseBatteryGrant);

    /// <summary>Whether this load draws on the house battery: a camp load, with one fitted.</summary>
    internal bool OnHouseBattery(ElectricalLoadSpec load) => load.campLoad && HouseBatteryFitted;

    /// <summary>Whether the house battery is above its low-voltage cut-off (true while its reading is unknown).</summary>
    internal bool HouseBatteryRuns => !comp.TryGetQuantity(HouseChargeQuantity, out float house) || CampRule.HouseBatteryRuns(house, HouseCutoff());

    const string HouseCutoffParameter = "houseCutoff";

    /// <summary>
    /// The fitted house battery's low-voltage cut-off, as a share of its charge (Framework 0.333.0; the owner's card of 27 Nov 2026, "both, as
    /// two fittings"): its own system's <c>houseCutoff</c>, half for lead-acid and a tenth for lithium, or the rules Def's figure for a house
    /// battery system that names none.
    /// </summary>
    double HouseCutoff()
    {
        if (comp.states != null)
        {
            foreach (SystemState state in comp.states)
            {
                if (!comp.Enabled(state) || !state.system.parameters.ContainsKey(HouseCutoffParameter) || state.Def.QuantityIndex(HouseChargeQuantity) < 0) continue;
                return comp.ReadingContext(state).Parameter(HouseCutoffParameter);
            }
        }
        return CompPhobosVehicleSystems.Rules.houseBatteryCutoff;
    }

    /// <summary>The watts the power outlet gives the camp now (Framework 0.129.0, Y1). Derived, never saved.</summary>
    public float OutletWatts { get; internal set; }

    /// <summary>Whether the outlet turned the meter round at the last look, so the grid neither carries the loads nor charges the battery.</summary>
    public bool OutletGiving { get; internal set; }

    /// <summary>Whether a load runs now: fitted, switched on, not shed, and its battery above flat (the Systems tab's "running").</summary>
    internal bool LoadRuns(string name) => comp.Switches.LoadNamed(name) is { } load && comp.Switches.StateOf(load) == LoadState.Running;

    /// <summary>Whether a load of this name runs now, for what depends on it beyond this vehicle (a cold box in tow).</summary>
    public bool LoadRunning(string name) => LoadRuns(name);

    /// <summary>Whether a power outlet is fitted and switched on: its conduit stays down while the engine idles.</summary>
    public bool OutletWanted
    {
        get
        {
            if (!comp.Fittings.Grants(CampOutlet.Grant)) return false;
            ElectricalLoadSpec? load = comp.Switches.LoadNamed(CampOutlet.LoadName);
            return load != null && comp.Switches.IsOn(load);
        }
    }

    /// <summary>The cargo food the fridge keeps cold now, by its rule (Framework 0.129.0, Y7). Derived at each look, never saved.</summary>
    readonly HashSet<Thing> chilled = new HashSet<Thing>();
    bool fridgeHadPower;

    /// <summary>The temperature the fridge keeps this cargo thing at, or null when it keeps it at nothing.</summary>
    public float? ChilledTemperature(Thing thing) =>
        chilled.Count > 0 && chilled.Contains(thing) ? (float)CampRule.FridgeTemperature(CompPhobosVehicleSystems.Rules.fridgeDegrees, CargoAir) : null;

    /// <summary>
    /// The air in the cargo space (Framework 0.707.0, RC6): the weather's, warmed by any radioisotope generator lying loose in it. The
    /// fridge works against it.
    /// </summary>
    public float CargoAir => (float)CarriedRadioisotopeRule.CargoCelsius(comp.Ambient, comp.CarriedGenerators.Supply.LooseHeat);

    /// <summary>
    /// The temperature this cargo thing is kept at, or null to leave it to the weather (Framework 0.707.0): the fridge's for the food it keeps,
    /// else the cargo's warmed air while a loose radioisotope generator lies in it (RC6). People and animals carried as cargo are left to the
    /// game. Cost: asked for every held thing the game looks at; with nothing loose it is one comparison past a kept list.
    /// </summary>
    public float? CargoTemperature(Thing thing)
    {
        if (ChilledTemperature(thing) is { } chilledTo) return chilledTo;
        if (thing is Pawn || !comp.Usable) return null;
        double loose = comp.CarriedGenerators.Supply.LooseHeat;
        if (loose <= 0) return null;
        return (float)CarriedRadioisotopeRule.CargoCelsius(comp.Ambient, loose);
    }

    /// <summary>Chooses the food the fridge keeps cold while it runs, and says once when it loses power with food aboard.</summary>
    internal void UpdateFridge()
    {
        bool fitted = comp.Fittings.Grants(CampFridge.Grant);
        bool running = fitted && LoadRuns(CampFridge.LoadName);
        if (fitted && fridgeHadPower && !running && chilled.Count > 0 && comp.Vehicle.Faction == Faction.OfPlayer && comp.Switches.SwitchOn(CampFridge.LoadName))
        {
            Messages.Message("PhobosVehicleSystems_MsgFridgeNoPower".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), comp.Vehicle, MessageTypeDefOf.CautionInput);
        }
        fridgeHadPower = running;
        chilled.Clear();
        if (!running) return;
        CampFridge.Choose(comp.Vehicle, CompPhobosVehicleSystems.Rules.fridgeKilograms, chilled);
        if (chilled.Count > 0 && Seen.Wants("vehicles.fridge-chilling", comp.Vehicle)) Seen.Note("vehicles.fridge-chilling", comp.Vehicle, chilled.Count + " stacks");
    }

    /// <summary>The labels of the switched loads running now (lights, heaters), from the last sum. Derived, never saved.</summary>
    internal readonly List<string> switchedLoadsOn = new List<string>();
    /// <summary>The labels of the loads switched on but shed to save the battery, from the last sum. Derived, never saved.</summary>
    internal readonly List<string> shedLoads = new List<string>();
    /// <summary>The labels of the loads switched on but dead on a flat battery (check C1, Framework 0.129.1), from the last sum. Derived, never saved.</summary>
    internal readonly List<string> deadLoads = new List<string>();

    /// <summary>
    /// How many ranks of loads are shed to save the battery now (cross-links G16 and avionics A6, Framework 0.106.0;
    /// ElectricsRule.ShedDepth): 0 while the charging keeps up. Derived at each update from the generator's parts, the charge and the
    /// battery's trend at the last look, never saved.
    /// </summary>
    public int ShedDepth { get; private set; }
    int shedDepthNotified;
    bool shedLookedOnce;
    internal int? shedRanks;

    internal void UpdateShedding()
    {
        shedRanks ??= comp.Switches.Loads.Count == 0 ? 0 : comp.Switches.Loads.Max(l => l.shedOrder);
        if (shedRanks.Value == 0 || !comp.TryGetQuantity("charge", out float charge))
        {
            ShedDepth = 0;
            return;
        }
        ShedDepth = ElectricsRule.ShedDepth(comp.EngineRunning, GeneratorShare(), charge, comp.Reserve.Electrics.Trend == ElectricalTrend.RunningDown, ShedDepth,
            shedRanks.Value, CompPhobosVehicleSystems.Rules.shedGeneratorLost, CompPhobosVehicleSystems.Rules.shedLowCharge, CompPhobosVehicleSystems.Rules.shedRecoveredCharge);
    }

    /// <summary>The generator's working share: the alternator's efficiency times its drive belt's, 1 when sound or not modelled.</summary>
    internal float GeneratorShare() => comp.PartEfficiency(VehicleEngineLoads.AlternatorRole, 1f) * comp.EngineLoads.DriveShare(VehicleEngineLoads.BeltRole);

    /// <summary>Whether the vehicle's loads have power now (check C1, Framework 0.129.1; <see cref="ElectricsRule.LoadsPowered"/>): the one
    /// answer every load, switch, weapon drive and fitting reads. Derived at each update, never saved; true until the first.</summary>
    public bool LoadsPowered { get; private set; } = true;
    bool powerWasOn = true;
    bool powerLookedOnce;

    /// <summary>A system parameter saying the vehicle's electrics are a generator with no battery (Framework 0.376.0: a steam locomotive's
    /// turbo-generator), so its loads have power only in steam.</summary>
    const string GeneratorOnlyParameter = "generatorOnly";

    bool? generatorOnly;

    /// <summary>Whether any of the design's systems says its electrics are generator-only; read once, from the resolved systems.</summary>
    internal bool GeneratorOnly => generatorOnly ??= comp.Props.systems.Any(s => s.parameters.TryGetValue(GeneratorOnlyParameter, out double v) && v > 0);

    internal void UpdatePower()
    {
        bool hasBattery = comp.TryGetQuantity("charge", out float charge);
        LoadsPowered = ElectricsRule.LoadsPowered(comp.EngineRunning, GeneratorShare(), comp.HookUp.GridCarriesLoads, hasBattery, charge,
            PhobosRulesDef.Current<PhobosKnockOutRulesDef>().batteryFlatBelow, LoadsPowered, CompPhobosVehicleSystems.Rules.shedGeneratorLost, CompPhobosVehicleSystems.Rules.flatRecoveryFactor,
            GeneratorOnly);
    }

    /// <summary>One message when a flat battery puts the switched-on loads out, for the player's vehicles; none at the first look after a load.</summary>
    internal void NotifyPower()
    {
        bool was = powerWasOn;
        powerWasOn = LoadsPowered;
        if (!powerLookedOnce)
        {
            powerLookedOnce = true;
            return;
        }
        if (was == LoadsPowered || LoadsPowered || deadLoads.Count == 0 || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        string loads = deadLoads.ToCommaList(useAnd: true);
        Seen.Note("vehicles.battery-dead", comp.Vehicle, loads);
        VehicleNotices.Send("PhobosVehicleSystems_MsgBatteryDead".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), loads.Named("LOADS")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>One message when shedding starts and one when it ends, for the player's vehicles; none at the first look after a load.</summary>
    internal void NotifyShedding()
    {
        bool shedding = ShedDepth > 0;
        bool was = shedDepthNotified > 0;
        shedDepthNotified = ShedDepth;
        if (!shedLookedOnce)
        {
            shedLookedOnce = true;
            return;
        }
        if (shedding == was || comp.Vehicle?.Faction != Faction.OfPlayer) return;
        if (shedding && shedLoads.Count > 0)
        {
            VehicleNotices.Send("PhobosVehicleSystems_MsgLoadsShed".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"),
                shedLoads.ToCommaList(useAnd: true).Named("LOADS")).Resolve(), comp.Vehicle, MessageTypeDefOf.NegativeEvent);
        }
        else if (!shedding)
        {
            VehicleNotices.Send("PhobosVehicleSystems_MsgLoadsRestored".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), comp.Vehicle,
                MessageTypeDefOf.PositiveEvent);
            // Seen in play (Framework 0.298.0, row 77): every shed load back on once charging works again.
            Seen.Note("vehicles.loads-restored", comp.Vehicle);
        }
    }
}

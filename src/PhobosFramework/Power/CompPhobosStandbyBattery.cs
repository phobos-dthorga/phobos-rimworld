using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Power;

/// <summary>
/// A standby battery a building can be fitted with (Framework 0.389.0): which upgrade figures name its chemistry and its solar panel.
/// </summary>
public class CompProperties_PhobosStandbyBattery : CompProperties
{
    /// <summary>The upgrade figure that names the fitted chemistry by its <see cref="PhobosBatteryChemistryDef.upgradeLevel"/>.</summary>
    public string chemistryFigure = CompPhobosStandbyBattery.ChemistryFigure;
    /// <summary>The upgrade figure that gives a solar panel's rated watts.</summary>
    public string solarFigure = CompPhobosStandbyBattery.SolarFigure;
    /// <summary>The share of a panel's watts its charge controller puts into the battery (the vehicles' panel's 0.85).</summary>
    public float solarControllerEfficiency = 0.85f;
    /// <summary>The upgrade figure that gives the watts of a source that never rests, a radioisotope cell (0.440.0).</summary>
    public string steadyFigure = CompPhobosStandbyBattery.SteadyFigure;
    /// <summary>The heat such a source gives its room, whatever it is doing, in the game's units a second (a heater at full gives 21). Authored.</summary>
    public float steadyHeatPerSecond = 5f;
    /// <summary>The cells the dust of such a source lies in if its capsule cracks (0.441.1); 0 for a source with no capsule to crack.</summary>
    public int steadyDustCells = 2;

    public CompProperties_PhobosStandbyBattery() => compClass = typeof(CompPhobosStandbyBattery);
}

/// <summary>
/// A building's standby battery (Framework 0.389.0; docs/development/radio-hf-upgrades.md, the owner's cards of 30 Nov 2026: a station
/// battery "as lifelike as our vehicle sim code is", both chemistries, wear and freezing, and an off-grid solar panel). The vehicles' house
/// battery model (<see cref="StorageBatteryRule"/>, figures from a <see cref="PhobosBatteryChemistryDef"/>), fitted through a building
/// upgrade. <b>Its building drives it</b>: the building's own comp calls <see cref="Step"/> on its rare tick with its load and whether the
/// grid carries it, and adds <see cref="ChargerWallWatts"/> to the draw it writes into its power comp; nothing here ticks by itself. For a
/// next consumer: those two calls, and asking <see cref="Supplies"/> wherever it decides whether it works without the grid. First used by
/// D'thorga Radio Framework's stations.
/// </summary>
public class CompPhobosStandbyBattery : ThingComp
{
    /// <summary>The upgrade figures, as the radio's upgrades name them.</summary>
    public const string ChemistryFigure = "standbyBattery", SolarFigure = "standbySolarWatts", SteadyFigure = "standbySteadyWatts";

    BatteryState state = BatteryState.New;
    int level;
    bool warnedLow, warnedFreezing, warnedWorn, onBattery;
    /// <summary>It cut out and waits for some charge before it gives power again (0.440.0).</summary>
    bool recovering;
    float chargerWallWatts, gridWatts;
    /// <summary>The steady source's watts, read again when an upgrade changes; below 0 for not read yet.</summary>
    float steadyWatts = -1f;
    RadioisotopeCapsule? capsule;
    bool capsuleCracked;

    RadioisotopeCapsule Capsule => capsule ??= new RadioisotopeCapsule(parent);
    bool HasCapsule => Props.steadyDustCells > 0 && SteadyWatts > 0f;

    public CompProperties_PhobosStandbyBattery Props => (CompProperties_PhobosStandbyBattery)props;

    /// <summary>The fitted chemistry, or null with no battery.</summary>
    public PhobosBatteryChemistryDef? Chemistry => PhobosBatteryChemistryDef.ForLevel(level);

    /// <summary>Whether a battery is fitted and gives power now: above its cut-off, not cracked, and not waiting for some charge after cutting out.</summary>
    public bool Supplies => !recovering && Chemistry is { } def && StorageBatteryRule.Supplies(state, def.Chemistry);

    /// <summary>The watts of its steady source, 0 for none (0.440.0).</summary>
    public float SteadyWatts => steadyWatts >= 0f ? steadyWatts : steadyWatts = parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Figure(Props.steadyFigure, 0f) ?? 0f;

    /// <summary>Whether the building works with no grid (0.440.0): its battery gives power, or its steady source alone is enough for the most it ever draws.</summary>
    public bool Carries(float mostWatts) => Supplies || SteadySourceRule.Carries(mostWatts, SteadyWatts);

    /// <summary>What the building takes from the grid, in watts, as the last <see cref="Step"/> worked it out: its draw less its steady source's, and the charger's.</summary>
    public float GridWatts => gridWatts;

    public BatteryState State => state;

    public static CompPhobosStandbyBattery? For(Thing thing) => thing.TryGetComp<CompPhobosStandbyBattery>();

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!respawningAfterLoad) Refresh();
    }

    public override void ReceiveCompSignal(string signal)
    {
        if (signal != CompPhobosBuildingUpgrades.ChangedSignal) return;
        steadyWatts = -1f;
        Refresh();
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PostPreApplyDamage(ref dinfo, out absorbed);
        if (HasCapsule) Capsule.BlowComing(dinfo);
    }

    /// <summary>A cell that cracks in a building still standing is lost from it, and another may be fitted.</summary>
    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (!HasCapsule || !Capsule.CracksFromBlow()) return;
        BuildingUpgrades.LoseSetting(parent.GetComp<CompPhobosBuildingUpgrades>(), Props.steadyFigure);
        OpenCapsule(parent.Map);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        capsuleCracked = HasCapsule && Capsule.CracksAtTheEnd(mode);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (capsuleCracked && previousMap != null) OpenCapsule(previousMap);
    }

    void OpenCapsule(Map map) => Capsule.Open(map, RadioisotopeDefOf.PhobosFramework_Filth_RadioisotopeDust, Props.steadyDustCells,
        "PhobosFramework_CellCrackedText".Translate(parent.LabelNoCount.Named("THING")), "cell");

    /// <summary>Reads the fitted chemistry; a new one (fitted, changed or taken off) starts as a new battery, charged as it comes.</summary>
    void Refresh()
    {
        int now = (int)(parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Figure(Props.chemistryFigure, 0f) ?? 0f);
        if (now == level) return;
        level = now;
        state = BatteryState.New;
        warnedLow = warnedFreezing = warnedWorn = onBattery = recovering = false;
        chargerWallWatts = 0f;
    }

    /// <summary>The panel's watts into the charge controller now: its rating times the map's daylight, as the game's solar generator reads it.</summary>
    float SolarWatts()
    {
        float rated = parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Figure(Props.solarFigure, 0f) ?? 0f;
        if (rated <= 0f || !parent.Spawned) return 0f;
        return rated * parent.Map.skyManager.CurSkyGlow * Props.solarControllerEfficiency;
    }

    /// <summary>
    /// One step, from the building's rare tick: <paramref name="drawWatts"/> is what the building draws now (0 while it is off), and
    /// <paramref name="offGrid"/> whether it runs on this comp; <paramref name="gridCarries"/> runs the charger; <paramref name="wear"/> and
    /// <paramref name="freeze"/> are the consumer's settings. Tells the player when it takes over, runs low, cuts out, freezes, cracks or wears.
    /// </summary>
    public void Step(float hours, float drawWatts, bool offGrid, bool gridCarries, bool wear, bool freeze)
    {
        (double shortWatts, double spare) = SteadySourceRule.Split(drawWatts, SteadyWatts);
        gridWatts = (float)shortWatts;
        if (SteadyWatts > 0f && parent.Spawned)
        {
            GenTemperature.PushHeat(parent, Props.steadyHeatPerSecond * hours * GenDate.TicksPerHour / GenTicks.TicksPerRealSecond);
            if (drawWatts > 0f && offGrid && Seen.Wants("framework.standby-battery.steady", parent, shortWatts > 0 ? "with battery" : "alone"))
                Seen.Note("framework.standby-battery.steady", parent, SteadyWatts.ToString("0") + " W", shortWatts > 0 ? "with battery" : "alone");
        }
        if (Chemistry is not { } def || !parent.Spawned)
        {
            chargerWallWatts = 0f;
            return;
        }
        float loadWatts = offGrid ? (float)shortWatts : 0f;
        BatteryChemistry chemistry = def.Chemistry;
        float celsius = parent.AmbientTemperature;
        double offered = gridCarries ? def.ChargerStoredWatts : 0;
        double solar = SolarWatts();
        // What the cell has to spare goes in as the panel's does.
        double own = solar + spare;
        double stored = StorageBatteryRule.StoredWatts(chemistry, state, offered, celsius);
        chargerWallWatts = (float)(stored / Mathf.Max(0.01f, def.chargerEfficiency));
        gridWatts += chargerWallWatts;
        bool supplied = Supplies;
        double capacityBefore = state.Capacity;

        state = StorageBatteryRule.Step(state, new BatteryStep(hours, loadWatts, offered, own, def.NominalWattHours, celsius, wear, freeze), chemistry);

        if (stored > 0 && Seen.Wants("framework.standby-battery.charging", parent)) Seen.Note("framework.standby-battery.charging", parent, null, def.defName);
        if (solar > 0 && Seen.Wants("framework.standby-battery.solar", parent)) Seen.Note("framework.standby-battery.solar", parent);
        if (gridCarries && offered > 0 && stored <= 0 && state.Charge < 1 && StorageBatteryRule.ColdChargeShare(chemistry, celsius) <= 0
            && Seen.Wants("framework.standby-battery.cold-no-charge", parent)) Seen.Note("framework.standby-battery.cold-no-charge", parent);
        Notices(def, chemistry, loadWatts, supplied, capacityBefore, celsius, freeze);
    }

    void Notices(PhobosBatteryChemistryDef def, BatteryChemistry chemistry, float loadWatts, bool supplied, double capacityBefore, float celsius,
        bool freeze)
    {
        string building = parent.LabelShort;
        if (!StorageBatteryRule.Supplies(state, chemistry)) recovering = true;
        else if (state.Charge >= SteadySourceRule.RestartShare(chemistry)) recovering = false;
        bool supplies = Supplies;
        // Taking over from the grid, once an outage.
        if (loadWatts > 0f && supplies && !onBattery)
        {
            onBattery = true;
            double hours = StorageBatteryRule.HoursLeft(chemistry, state, loadWatts, def.NominalWattHours);
            Messages.Message("PhobosStandbyBattery_MsgOnBattery".Translate(building.Named("BUILDING"), hours.ToString("0.#").Named("HOURS")).Resolve(),
                parent, MessageTypeDefOf.NeutralEvent);
            if (Seen.Wants("framework.standby-battery.supplies", parent)) Seen.Note("framework.standby-battery.supplies", parent, hours.ToString("0.#") + " h", def.defName);
        }
        if (loadWatts <= 0f) onBattery = false;
        if (StorageBatteryRule.Low(state, chemistry) && !warnedLow && loadWatts > 0f)
        {
            warnedLow = true;
            Messages.Message("PhobosStandbyBattery_MsgLow".Translate(building.Named("BUILDING")).Resolve(), parent, MessageTypeDefOf.CautionInput);
        }
        if (state.Charge >= chemistry.LowShare + 0.1) warnedLow = false;
        if (supplied && !supplies && !state.Cracked)
        {
            Messages.Message("PhobosStandbyBattery_MsgCutOut".Translate(building.Named("BUILDING")).Resolve(), parent, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("framework.standby-battery.cut-out", parent)) Seen.Note("framework.standby-battery.cut-out", parent, null, def.defName);
        }
        bool freezing = freeze && StorageBatteryRule.Freezing(chemistry, celsius, state.Charge);
        if (freezing && !warnedFreezing)
        {
            warnedFreezing = true;
            Messages.Message("PhobosStandbyBattery_MsgFreezing".Translate(building.Named("BUILDING")).Resolve(), parent, MessageTypeDefOf.ThreatSmall);
            if (Seen.Wants("framework.standby-battery.freezing", parent)) Seen.Note("framework.standby-battery.freezing", parent, celsius.ToString("0") + " °C");
        }
        if (!freezing) warnedFreezing = false;
        if (state.Cracked)
        {
            Messages.Message("PhobosStandbyBattery_MsgCracked".Translate(building.Named("BUILDING")).Resolve(), parent, MessageTypeDefOf.NegativeEvent);
            if (Seen.Wants("framework.standby-battery.cracked", parent)) Seen.Note("framework.standby-battery.cracked", parent);
            if (parent.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades) BuildingUpgrades.LoseSetting(upgrades, Props.chemistryFigure);
            return;
        }
        // Worn below four-fifths: once, as the vehicles' battery says it.
        if (state.Capacity < 0.8 && capacityBefore >= 0.8 && !warnedWorn)
        {
            warnedWorn = true;
            Messages.Message("PhobosStandbyBattery_MsgWorn".Translate(building.Named("BUILDING"), ((float)state.Capacity).ToStringPercent().Named("SHARE")).Resolve(),
                parent, MessageTypeDefOf.CautionInput);
            if (Seen.Wants("framework.standby-battery.worn", parent)) Seen.Note("framework.standby-battery.worn", parent, ((float)state.Capacity).ToStringPercent());
        }
    }

    public override string? CompInspectStringExtra()
    {
        string? cell = SteadyWatts > 0f ? "PhobosStandbyBattery_InspectSteady".Translate(SteadyWatts.ToString("0").Named("WATTS")).Resolve() : null;
        if (Chemistry is not { } def) return cell;
        BatteryChemistry chemistry = def.Chemistry;
        string line = "PhobosStandbyBattery_Inspect".Translate(def.LabelCap.Named("KIND"), ((float)state.Charge).ToStringPercent().Named("CHARGE")).Resolve();
        if (!Supplies) line += " " + "PhobosStandbyBattery_InspectCutOut".Translate().Resolve();
        else if (onBattery) line += " " + "PhobosStandbyBattery_InspectOnBattery".Translate().Resolve();
        else if (chargerWallWatts > 0f) line += " " + "PhobosStandbyBattery_InspectCharging".Translate().Resolve();
        if (state.Capacity < 0.995) line += " " + "PhobosStandbyBattery_InspectWorn".Translate(((float)state.Capacity).ToStringPercent().Named("SHARE")).Resolve();
        return cell == null ? line : line + "\n" + cell;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        double charge = state.Charge, capacity = state.Capacity, crack = state.Crack;
        Scribe_Values.Look(ref level, "PhobosStandbyBattery_Level", 0);
        Scribe_Values.Look(ref charge, "PhobosStandbyBattery_Charge", 1);
        Scribe_Values.Look(ref capacity, "PhobosStandbyBattery_Capacity", 1);
        Scribe_Values.Look(ref crack, "PhobosStandbyBattery_Crack", 0);
        Scribe_Values.Look(ref warnedWorn, "PhobosStandbyBattery_WarnedWorn", false);
        Scribe_Values.Look(ref recovering, "PhobosStandbyBattery_Recovering", false);
        Scribe_Values.Look(ref onBattery, "PhobosStandbyBattery_OnBattery", false);
        Scribe_Values.Look(ref warnedLow, "PhobosStandbyBattery_WarnedLow", false);
        Scribe_Values.Look(ref warnedFreezing, "PhobosStandbyBattery_WarnedFreezing", false);
        if (Scribe.mode == LoadSaveMode.LoadingVars) state = new BatteryState(charge, capacity, crack);
    }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Power;

/// <summary>
/// A storage battery's chemistry (Framework 0.389.0; docs/development/radio-hf-upgrades.md): its size, cut-off, charger, self-discharge,
/// cold, frost and wear, read by <see cref="StorageBatteryRule"/>. Lead-acid and lithium carry the vehicles' house battery figures
/// (docs/development/house-battery.md); <c>tests/test_battery_chemistry_matches_vehicles.py</c> holds them to the vehicles' system XML,
/// so the two never drift. A standby battery is fitted by a building upgrade setting <see cref="CompPhobosStandbyBattery"/>'s figure to
/// this Def's <see cref="upgradeLevel"/>.
/// </summary>
public class PhobosBatteryChemistryDef : Def
{
    /// <summary>The value a building upgrade sets the standby battery's figure to for this chemistry (1 lead-acid, 2 lithium): the
    /// framework keeps the largest fitted, so a better chemistry has a larger number.</summary>
    public int upgradeLevel;
    /// <summary>Its size: ampere-hours at its nominal volts (100 Ah at 12 V, 1,200 watt-hours).</summary>
    public float ampHours = 100f, volts = 12f;
    /// <summary>The charger's current into it, in amps, and the share of what the charger draws that reaches it (authored: 10 A, 0.85).</summary>
    public float chargerAmps = 10f, chargerEfficiency = 0.85f;
    public float cutoff = 0.5f, lowWarning = 0.6f, taperFrom = 0.8f, selfDischargePerHour;
    /// <summary>No charge below the first temperature, all of it from the second (lithium: 0 and 2 °C); both far below anything when
    /// it charges in any cold.</summary>
    public float chargeStopCelsius = -273f, chargeFullCelsius = -273f;
    public bool freezes;
    public SimpleCurve? frostByCelsius, frostByCharge;
    public float frostThreshold = 0.05f, crackPerHour = 0.08f;
    public bool wears;
    public float cycleWearPerCapacity;
    public SimpleCurve? depthMultiplier;
    public float sulfationPerHour;
    public SimpleCurve? sulfationByCharge;
    public float leastCapacity = 0.2f;

    private BatteryChemistry? chemistry;

    /// <summary>Its nominal energy, in watt-hours.</summary>
    public float NominalWattHours => ampHours * volts;

    /// <summary>What the charger puts in on an empty battery, in watts, at its volts.</summary>
    public float ChargerStoredWatts => chargerAmps * volts;

    /// <summary>The figures as the rule reads them, made once.</summary>
    public BatteryChemistry Chemistry => chemistry ??= new BatteryChemistry
    {
        CutoffShare = cutoff, LowShare = lowWarning, TaperFrom = taperFrom, SelfDischargePerHour = selfDischargePerHour,
        ChargeStopCelsius = chargeStopCelsius, ChargeFullCelsius = chargeFullCelsius,
        Freezes = freezes, FrostByCelsius = Points(frostByCelsius), FrostByCharge = Points(frostByCharge),
        FrostThreshold = frostThreshold, CrackPerHour = crackPerHour,
        Wears = wears, CycleWearPerCapacity = cycleWearPerCapacity, DepthMultiplier = Points(depthMultiplier),
        SulfationPerHour = sulfationPerHour, SulfationByCharge = Points(sulfationByCharge), LeastCapacity = leastCapacity,
    };

    static (double x, double y)[] Points(SimpleCurve? curve) =>
        curve == null ? System.Array.Empty<(double, double)>() : curve.Points.Select(p => ((double)p.x, (double)p.y)).ToArray();

    /// <summary>The chemistry a figure names, or null for none fitted.</summary>
    public static PhobosBatteryChemistryDef? ForLevel(float level)
    {
        if (level < 1f) return null;
        int wanted = (int)level;
        return DefDatabase<PhobosBatteryChemistryDef>.AllDefsListForReading.FirstOrDefault(def => def.upgradeLevel == wanted);
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (upgradeLevel < 1) yield return $"{defName}: upgradeLevel must be 1 or more";
        if (ampHours <= 0 || volts <= 0) yield return $"{defName}: ampHours and volts must be positive";
        if (cutoff < 0 || cutoff >= 1 || lowWarning < cutoff) yield return $"{defName}: cutoff must be 0 to below 1, and lowWarning at or above it";
        if (freezes && (frostByCelsius == null || frostByCharge == null)) yield return $"{defName}: a battery that freezes needs frostByCelsius and frostByCharge";
        if (DefDatabase<PhobosBatteryChemistryDef>.AllDefsListForReading.Any(other => other != this && other.upgradeLevel == upgradeLevel))
            yield return $"{defName}: another battery chemistry has upgradeLevel {upgradeLevel}";
    }
}

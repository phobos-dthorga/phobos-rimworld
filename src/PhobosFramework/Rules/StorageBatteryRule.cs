using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A battery's chemistry as <see cref="StorageBatteryRule"/> reads it (Framework 0.389.0; docs/development/radio-hf-upgrades.md, the owner's
/// card of 30 Nov 2026: a station battery "as lifelike as our vehicle sim code is"). Every figure is the vehicles' house battery's, from the
/// same chemistry Def (<c>PhobosBatteryChemistryDef</c>), which a gate test holds to the vehicles' own system XML. Shares are 0 to 1 of the
/// charge; curves are (x, y) points read in straight lines between them and held at their ends.
/// </summary>
public sealed class BatteryChemistry
{
    /// <summary>Below this share of its charge it stops giving power, to spare itself (lead-acid half, lithium a tenth).</summary>
    public double CutoffShare;
    /// <summary>Below this share it is low, worth a warning (a tenth above the cut-off).</summary>
    public double LowShare;
    /// <summary>Above this share the charger eases off, to nothing at full.</summary>
    public double TaperFrom = 0.8;
    /// <summary>The share of its charge it loses standing, an hour (lead-acid about 5 % a month, lithium about 3 %).</summary>
    public double SelfDischargePerHour;
    /// <summary>Below this temperature it takes no charge, and it takes all of it from <see cref="ChargeFullCelsius"/> (lithium: 0 and 2 °C).
    /// Far below anything (the default) for a battery that charges in any cold.</summary>
    public double ChargeStopCelsius = -273, ChargeFullCelsius = -273;
    /// <summary>Whether it freezes run down in the cold (lead-acid).</summary>
    public bool Freezes;
    /// <summary>How cold-soaked it is by the temperature (°C to 0..1) and by how empty it is (charge to 0..1); it freezes where their product
    /// reaches <see cref="FrostThreshold"/>, and cracks at <see cref="CrackPerHour"/> (whole at 1) while it does.</summary>
    public (double x, double y)[] FrostByCelsius = Array.Empty<(double, double)>(), FrostByCharge = Array.Empty<(double, double)>();
    public double FrostThreshold = 0.05, CrackPerHour = 0.08;
    /// <summary>Whether drawing it deep and leaving it run down wear its capacity (lead-acid).</summary>
    public bool Wears;
    /// <summary>Capacity lost for each whole capacity drawn, at shallow depths, times <see cref="DepthMultiplier"/> by the charge.</summary>
    public double CycleWearPerCapacity;
    public (double x, double y)[] DepthMultiplier = Array.Empty<(double, double)>();
    /// <summary>Capacity lost an hour while it sits run down, times <see cref="SulfationByCharge"/> by the charge.</summary>
    public double SulfationPerHour;
    public (double x, double y)[] SulfationByCharge = Array.Empty<(double, double)>();
    /// <summary>The least a worn battery still holds of its first capacity.</summary>
    public double LeastCapacity = 0.2;
}

/// <summary>A battery as it stands: its charge (0 to 1), what it still holds against new (its capacity, 0.2 to 1), and how far it has
/// cracked from freezing (0, whole at 1).</summary>
public readonly record struct BatteryState(double Charge, double Capacity, double Crack)
{
    public static readonly BatteryState New = new(1, 1, 0);
    public bool Cracked => Crack >= 1;
}

/// <summary>
/// One step of a battery's life: how long, what it gives and takes, in watts, the room's temperature and the player's two settings. The
/// charger and the solar panel are what they would put in on an empty battery; the rule eases them by the taper and the cold.
/// </summary>
public readonly record struct BatteryStep(double Hours, double LoadWatts, double ChargerWatts, double SolarWatts, double NominalWattHours,
    double Celsius, bool Wear, bool Freeze);

/// <summary>
/// A storage battery's charge, wear and frost, game-free (Framework 0.389.0): the same model as the vehicles' house battery
/// (docs/development/house-battery.md), for anything else that keeps one, first a radio station's standby battery. It holds no figures:
/// they come in a <see cref="BatteryChemistry"/>.
/// </summary>
public static class StorageBatteryRule
{
    /// <summary>Whether it gives power now: not cracked, and above its cut-off.</summary>
    public static bool Supplies(BatteryState state, BatteryChemistry chemistry) => !state.Cracked && state.Charge > chemistry.CutoffShare;

    /// <summary>Whether it is low: giving power, but below its warning share.</summary>
    public static bool Low(BatteryState state, BatteryChemistry chemistry) => Supplies(state, chemistry) && state.Charge < chemistry.LowShare;

    /// <summary>The share of the charger's rate it takes in this cold: none below its stop, all from its full temperature, a straight
    /// line between.</summary>
    public static double ColdChargeShare(BatteryChemistry chemistry, double celsius)
    {
        if (celsius >= chemistry.ChargeFullCelsius) return 1;
        if (celsius <= chemistry.ChargeStopCelsius) return 0;
        return (celsius - chemistry.ChargeStopCelsius) / (chemistry.ChargeFullCelsius - chemistry.ChargeStopCelsius);
    }

    /// <summary>The share of the charger's rate a battery this full takes: all up to its taper, falling to none at full.</summary>
    public static double TaperShare(BatteryChemistry chemistry, double charge) => BatteryChargeRule.Taper(charge, chemistry.TaperFrom, 0);

    /// <summary>The watts going into the battery now from a charger or panel offering <paramref name="offeredWatts"/>.</summary>
    public static double StoredWatts(BatteryChemistry chemistry, BatteryState state, double offeredWatts, double celsius) =>
        state.Cracked || state.Charge >= 1 ? 0 : Math.Max(0, offeredWatts) * TaperShare(chemistry, state.Charge) * ColdChargeShare(chemistry, celsius);

    /// <summary>How cold-soaked it is now, 0 to 1: the product of the cold and how empty it is; 0 for a battery that never freezes.</summary>
    public static double Frost(BatteryChemistry chemistry, double celsius, double charge) =>
        chemistry.Freezes ? Curve(chemistry.FrostByCelsius, celsius) * Curve(chemistry.FrostByCharge, charge) : 0;

    /// <summary>Whether it is freezing now: its frost at or past its threshold.</summary>
    public static bool Freezing(BatteryChemistry chemistry, double celsius, double charge) =>
        chemistry.Freezes && Frost(chemistry, celsius, charge) >= chemistry.FrostThreshold;

    /// <summary>Hours it can carry a load before its cut-off, at what it holds now; endless with no load.</summary>
    public static double HoursLeft(BatteryChemistry chemistry, BatteryState state, double loadWatts, double nominalWattHours)
    {
        if (!Supplies(state, chemistry)) return 0;
        if (loadWatts <= 0) return double.PositiveInfinity;
        return (state.Charge - chemistry.CutoffShare) * nominalWattHours * state.Capacity / loadWatts;
    }

    /// <summary>
    /// The battery after one step. It gives its load only while it <see cref="Supplies"/> (the caller passes no load when the grid carries
    /// it); it takes the charger's and the panel's watts eased by the taper and the cold; it loses its self-discharge; a worn battery's flows
    /// run faster by what it has lost; with <c>Wear</c>, deep drains and sitting run down wear its capacity; with <c>Freeze</c>, a run-down
    /// battery in deep cold cracks. Energy in and out is in watt-hours of its nominal size times its capacity.
    /// </summary>
    public static BatteryState Step(BatteryState state, in BatteryStep step, BatteryChemistry chemistry)
    {
        if (state.Cracked || step.Hours <= 0 || step.NominalWattHours <= 0) return state;
        double held = step.NominalWattHours * Math.Max(chemistry.LeastCapacity, state.Capacity);
        double load = Supplies(state, chemistry) ? Math.Max(0, step.LoadWatts) : 0;
        double into = StoredWatts(chemistry, state, step.ChargerWatts + step.SolarWatts, step.Celsius);
        double charge = state.Charge + (into - load) * step.Hours / held - chemistry.SelfDischargePerHour * step.Hours;
        charge = Math.Max(0, Math.Min(1, charge));

        double capacity = state.Capacity;
        if (chemistry.Wears && step.Wear)
        {
            double drawn = load * step.Hours / step.NominalWattHours;
            capacity -= chemistry.CycleWearPerCapacity * drawn * Curve(chemistry.DepthMultiplier, state.Charge);
            capacity -= chemistry.SulfationPerHour * step.Hours * Curve(chemistry.SulfationByCharge, state.Charge);
            capacity = Math.Max(chemistry.LeastCapacity, capacity);
        }

        double crack = state.Crack;
        if (step.Freeze && Freezing(chemistry, step.Celsius, charge)) crack = Math.Min(1, crack + chemistry.CrackPerHour * step.Hours);
        return new BatteryState(charge, capacity, crack);
    }

    /// <summary>A curve read in straight lines between its points, held at its ends; 1 for a curve with no points.</summary>
    public static double Curve((double x, double y)[] points, double x)
    {
        if (points.Length == 0) return 1;
        if (x <= points[0].x) return points[0].y;
        for (int i = 1; i < points.Length; i++)
        {
            if (x > points[i].x) continue;
            var (x0, y0) = points[i - 1];
            var (x1, y1) = points[i];
            return x1 <= x0 ? y1 : y0 + (y1 - y0) * (x - x0) / (x1 - x0);
        }
        return points[points.Length - 1].y;
    }
}

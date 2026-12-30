using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A store kept hot by a heater of its own (Framework 0.744.0; docs/development/tank-farm.md, TF5): an asphalt tank, whose asphalt runs only while it is hot. Every
/// figure is authored, a gameplay figure for the owner to revise; how they are used is in <see cref="HeatedStoreRule"/>.
/// </summary>
public class HeatingSpec
{
    /// <summary>The heater's rating, kilowatts: what it draws while it warms the store.</summary>
    public double kilowatts = 2;
    /// <summary>What its thermostat holds the store at, °C.</summary>
    public double setCelsius = 150;
    /// <summary>Below this, °C, what the store holds no longer runs: nothing is drawn off, and a hole lets nothing out.</summary>
    public double flowsCelsius = 100;
    /// <summary>The heat lost through its lagging, watts for each kelvin it is above the air round it.</summary>
    public double lossWattsPerKelvin = 12;
}

/// <summary>
/// The heat of a store with a heater of its own (Framework 0.744.0; docs/development/tank-farm.md, TF5). A store in the plant model keeps the weather's heat
/// (<see cref="ProcessPlant"/>); this one keeps its own: its heater warms it at its rating until its thermostat's setting, then draws only what the lagging loses,
/// and without power it cools towards the air. Both follow Newton's law of cooling [C], worked out exactly over a look so a long look and many short ones agree:
/// the heat held is what is in it and its walls, the loss is the lagging's watts a kelvin. What comes in cold is mixed in by its heat. Game-free.
/// </summary>
public static class HeatedStoreRule
{
    /// <summary>Less than this, joules a kelvin, is taken as this: an empty store still has walls, and a sum over nothing is no sum.</summary>
    const double LeastHeld = 1000;
    /// <summary>Within this of its setting, kelvin, the thermostat holds it.</summary>
    const double Close = 0.05;

    /// <summary>
    /// How many times its rating a heated store's heater may be made, the steps the settings window offers (Framework 0.748.0; the owner's card
    /// tf-asphalt-heater of 17 Dec 2026, "A setting": 2 kW by default, up to 10 kW). The steps between are authored [A].
    /// </summary>
    public static readonly float[] HeaterSteps = { 1f, 2f, 3f, 5f };

    /// <summary>A heater's watts at the player's step: its rating times the step, never less than its rating.</summary>
    public static double HeaterWatts(double ratedKilowatts, double times) => Math.Max(0, ratedKilowatts) * 1000 * Math.Max(1, times);

    /// <summary>
    /// The store's heat after these seconds, from <paramref name="kelvin"/>, with the air at <paramref name="airKelvin"/>. <paramref name="heaterWatts"/> is the
    /// heater's rating while it has power, 0 without. <paramref name="meanWatts"/> is what the heater drew on average over them.
    /// </summary>
    public static double Step(double kelvin, double airKelvin, double joulesPerKelvin, double heaterWatts, double lossWattsPerKelvin, double setKelvin, double seconds,
        out double meanWatts)
    {
        meanWatts = 0;
        if (seconds <= 0) return kelvin;
        double held = Math.Max(LeastHeld, joulesPerKelvin), loss = Math.Max(1e-9, lossWattsPerKelvin), tau = held / loss;
        double holding = HoldingWatts(airKelvin, lossWattsPerKelvin, setKelvin);
        // Without power, or held above its setting, the heater is off and the store goes towards the air.
        if (heaterWatts <= 0) return Towards(airKelvin, kelvin, seconds, tau);
        if (kelvin > setKelvin + Close)
        {
            // Hotter than its setting: it cools to it with the heater off, and is then held there if the heater can, or goes on towards what the heater can keep.
            if (setKelvin <= airKelvin) return Towards(airKelvin, kelvin, seconds, tau);
            double toSet = tau * Math.Log((kelvin - airKelvin) / (setKelvin - airKelvin));
            if (seconds <= toSet) return Towards(airKelvin, kelvin, seconds, tau);
            double after = Step(setKelvin, airKelvin, joulesPerKelvin, heaterWatts, lossWattsPerKelvin, setKelvin, seconds - toSet, out double rest);
            meanWatts = rest * (seconds - toSet) / seconds;
            return after;
        }
        // At or below its setting, the heater warms it towards what it could keep at full rating, and stops at the setting.
        double most = airKelvin + heaterWatts / loss;
        if (most <= setKelvin + Close)
        {
            meanWatts = heaterWatts;
            return Towards(most, kelvin, seconds, tau);
        }
        if (kelvin >= setKelvin - Close)
        {
            meanWatts = holding;
            return setKelvin;
        }
        double reach = tau * Math.Log((most - kelvin) / (most - setKelvin));
        if (seconds <= reach)
        {
            meanWatts = heaterWatts;
            return Towards(most, kelvin, seconds, tau);
        }
        meanWatts = (heaterWatts * reach + holding * (seconds - reach)) / seconds;
        return setKelvin;
    }

    /// <summary>
    /// The heat a store gave the air round it over one <see cref="Step"/>, joules (Framework 0.771.0; docs/development/tank-farm.md, TF9, the owner's card
    /// tf9-room-heat, "Lines and the tank both"): what its heater put in, less what it kept, so the sum is whole. Negative where the air was hotter and warmed it.
    /// </summary>
    public static double Lost(double kelvinBefore, double kelvinAfter, double joulesPerKelvin, double meanWatts, double seconds) =>
        seconds <= 0 ? 0 : Math.Max(0, meanWatts) * seconds + Math.Max(LeastHeld, joulesPerKelvin) * (kelvinBefore - kelvinAfter);

    /// <summary>What the heater draws to hold the store at its setting: what the lagging loses there.</summary>
    public static double HoldingWatts(double airKelvin, double lossWattsPerKelvin, double setKelvin) => Math.Max(0, lossWattsPerKelvin * (setKelvin - airKelvin));

    /// <summary>What the heater asks of the grid now: all its rating while the store is below its setting, then what holding it takes, never more than its rating.</summary>
    public static double Wants(double kelvin, double airKelvin, double heaterWatts, double lossWattsPerKelvin, double setKelvin) =>
        heaterWatts <= 0 ? 0 : kelvin < setKelvin - Close ? heaterWatts : Math.Min(heaterWatts, HoldingWatts(airKelvin, lossWattsPerKelvin, setKelvin));

    /// <summary>What it asks of a heat main now (Framework 0.1027.0): as <see cref="Wants"/>, but nothing while it is hotter than the main can hold it.</summary>
    public static double AsksMain(double kelvin, double airKelvin, double coilWatts, double lossWattsPerKelvin, double setKelvin) =>
        kelvin > setKelvin + Close ? 0 : Wants(kelvin, airKelvin, coilWatts, lossWattsPerKelvin, setKelvin);

    /// <summary>The heat of the store once something has come in at its own heat: what each brings, by its heat held, as two liquids poured together.</summary>
    public static double Mix(double kelvin, double joulesPerKelvin, double addedJoulesPerKelvin, double addedKelvin)
    {
        double all = Math.Max(0, joulesPerKelvin) + Math.Max(0, addedJoulesPerKelvin);
        return all <= 0 ? kelvin : (Math.Max(0, joulesPerKelvin) * kelvin + Math.Max(0, addedJoulesPerKelvin) * addedKelvin) / all;
    }

    /// <summary>Whether what it holds runs at this heat.</summary>
    public static bool Runs(double kelvin, double flowsKelvin) => kelvin >= flowsKelvin;

    /// <summary>
    /// Hours until the store is as warm as <paramref name="targetKelvin"/>, warming at the heater's rating; 0 if it is already, and infinity where the heater could
    /// never get it there (the air too cold, or no power).
    /// </summary>
    public static double HoursToWarm(double kelvin, double targetKelvin, double airKelvin, double joulesPerKelvin, double heaterWatts, double lossWattsPerKelvin)
    {
        if (kelvin >= targetKelvin) return 0;
        double loss = Math.Max(1e-9, lossWattsPerKelvin), most = airKelvin + Math.Max(0, heaterWatts) / loss;
        if (most <= targetKelvin) return double.PositiveInfinity;
        return Math.Max(LeastHeld, joulesPerKelvin) / loss * Math.Log((most - kelvin) / (most - targetKelvin)) / 3600;
    }

    /// <summary>Hours until the store, left without heat, cools to <paramref name="targetKelvin"/>; 0 if it is there already, and infinity where the air is warmer.</summary>
    public static double HoursToCool(double kelvin, double targetKelvin, double airKelvin, double joulesPerKelvin, double lossWattsPerKelvin)
    {
        if (kelvin <= targetKelvin) return 0;
        if (targetKelvin <= airKelvin) return double.PositiveInfinity;
        return Math.Max(LeastHeld, joulesPerKelvin) / Math.Max(1e-9, lossWattsPerKelvin) * Math.Log((kelvin - airKelvin) / (targetKelvin - airKelvin)) / 3600;
    }

    /// <summary>The problems with a store's heating figures, or none.</summary>
    public static string? Problem(VesselSpec vessel)
    {
        if (vessel.heating is not { } spec) return null;
        if (!vessel.store) return "is no store, so its heater has nothing of its own to keep hot";
        if (spec.kilowatts <= 0) return "has a heater of no rating";
        if (spec.lossWattsPerKelvin <= 0) return "loses no heat through its lagging, so it would never cool";
        if (spec.flowsCelsius >= spec.setCelsius) return "runs only above the heat its thermostat holds it at";
        return null;
    }

    /// <summary>Where <paramref name="kelvin"/> has come to after these seconds going towards <paramref name="goal"/> (the air, or the most the heater can keep), at this time constant.</summary>
    static double Towards(double goal, double kelvin, double seconds, double tau) => goal + (kelvin - goal) * Math.Exp(-seconds / tau);
}

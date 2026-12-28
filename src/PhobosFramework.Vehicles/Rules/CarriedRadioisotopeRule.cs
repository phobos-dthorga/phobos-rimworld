using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One packed radioisotope generator being carried: what it makes now and whether it is small enough for a cradle.</summary>
/// <param name="Watts">Its power now, in watts, with its age (0 once cracked).</param>
/// <param name="Heat">Its heat now, in the game's units a second (a heater gives 21), with its age (0 once cracked).</param>
/// <param name="FitsCradle">Whether it fits a vehicle's cradle: the 1-by-1 sizes only.</param>
public readonly record struct CarriedGenerator(double Watts, double Heat, bool FitsCradle);

/// <summary>What the generators a vehicle or a caravan carries give, split between those in cradles and those loose in the cargo.</summary>
public readonly record struct CarriedSupply(double CradleWatts, double CradleHeat, double LooseWatts, double LooseHeat, int Cradled, int Loose)
{
    /// <summary>Nothing carried, or nothing that still gives anything.</summary>
    public static readonly CarriedSupply None = new(0, 0, 0, 0, 0, 0);

    /// <summary>Every watt carried, cradled and loose: both charge a battery.</summary>
    public double Watts => CradleWatts + LooseWatts;

    /// <summary>Every unit of heat carried, cradled and loose.</summary>
    public double Heat => CradleHeat + LooseHeat;

    /// <summary>Whether anything carried gives power or heat.</summary>
    public bool Any => Cradled + Loose > 0;
}

/// <summary>
/// A radioisotope generator that works where it is carried (Framework 0.707.0; docs/development/rtg-carried.md, RC1 to RC8; the owner's cards of
/// 15 Dec 2026). Loose in a vehicle's cargo it gives power, warms the cargo and gives a small dose to the people aboard; in a cradle it gives
/// power and warms the engine, the batteries and the cab, and its shielding stops the dose. Its power and heat are its own figures with its age
/// (<see cref="RadioisotopeRule.Left"/>); every conversion here is authored. Game-free.
/// </summary>
public static class CarriedRadioisotopeRule
{
    /// <summary>
    /// Degrees Celsius a loose generator warms the cargo space it lies in, for each unit of its heat (authored: a 150 W one, 10.5 units, keeps
    /// the cargo about 10 degrees above the air outside; a real one sheds 2 to 3 kW of heat, so this errs low for a small, leaky cargo space).
    /// </summary>
    public const double CargoDegreesPerHeat = 1.0;

    /// <summary>
    /// Degrees Celsius a cradled generator warms the batteries beside it, for each unit of its heat (authored: a 150 W one keeps them about
    /// 16 degrees above the air).
    /// </summary>
    public const double BatteryDegreesPerHeat = 1.5;

    /// <summary>
    /// The cradle's flap closes the warm air off from the batteries at this temperature (authored), so it warms them in the cold but never above
    /// this; it does not cool them when the air is warmer.
    /// </summary>
    public const double BatteryFlapCelsius = 20;

    /// <summary>
    /// Grays an hour to each person aboard, for each watt carried loose (authored, no figure cited: 0.0002 Gy an hour for a 150 W one, about
    /// a fiftieth of a gray a quadrum for someone who lives aboard). Real sealed plutonium-238 gives a small dose near it, mostly gamma and
    /// neutrons; our uranium fuel is a game simplification. None through a cradle's shielding.
    /// </summary>
    public const double GraysPerHourPerLooseWatt = 0.0002 / 150.0;

    /// <summary>
    /// Degrees a caravan's night camp is warmed for each unit of heat its carried generators give (RC14, Framework 0.708.0; authored): half a degree,
    /// so a 300 W one (a heater's 21) warms a camp by about ten degrees. Outdoors most of the heat is lost; people sleeping round it, under
    /// a tarp, keep some of it.
    /// </summary>
    public const double CampDegreesPerHeat = 0.5;

    /// <summary>The most carried generators warm a camp, in degrees, however many there are (authored): heat in the open goes up and away.</summary>
    public const double CampMostWarmer = 15;

    /// <summary>A camp is never warmed above this, °C (authored): the generators keep the night off, they do not make a summer camp hotter.</summary>
    public const double CampWarmTo = 20;

    /// <summary>
    /// Splits what is carried between the cradles and the cargo: the strongest generators that fit a cradle fill the <paramref name="cradles"/>,
    /// the rest lie loose. A generator that gives nothing (cracked, or spent) counts nowhere and takes no cradle.
    /// </summary>
    public static CarriedSupply Split(IReadOnlyList<CarriedGenerator> carried, int cradles)
    {
        if (carried == null || carried.Count == 0) return CarriedSupply.None;
        double cradleWatts = 0, cradleHeat = 0, looseWatts = 0, looseHeat = 0;
        int cradled = 0, loose = 0;
        // The cradles take the strongest that fit: pick them by heat, which is what a cradle is for, without sorting the list.
        bool[]? taken = null;
        for (int slot = 0; slot < cradles; slot++)
        {
            int best = -1;
            for (int i = 0; i < carried.Count; i++)
            {
                CarriedGenerator generator = carried[i];
                if (!generator.FitsCradle || !Gives(generator) || (taken != null && taken[i])) continue;
                if (best < 0 || generator.Heat > carried[best].Heat) best = i;
            }
            if (best < 0) break;
            taken ??= new bool[carried.Count];
            taken[best] = true;
            cradleWatts += carried[best].Watts;
            cradleHeat += carried[best].Heat;
            cradled++;
        }
        for (int i = 0; i < carried.Count; i++)
        {
            CarriedGenerator generator = carried[i];
            if (!Gives(generator) || (taken != null && taken[i])) continue;
            looseWatts += Math.Max(0, generator.Watts);
            looseHeat += Math.Max(0, generator.Heat);
            loose++;
        }
        return new CarriedSupply(cradleWatts, cradleHeat, looseWatts, looseHeat, cradled, loose);
    }

    static bool Gives(CarriedGenerator generator) => generator.Watts > 0 || generator.Heat > 0;

    /// <summary>The cargo space's temperature with loose generators lying in it: the air, warmed by their heat.</summary>
    public static double CargoCelsius(double airCelsius, double looseHeat) => airCelsius + Math.Max(0, looseHeat) * CargoDegreesPerHeat;

    /// <summary>
    /// The batteries' temperature beside cradled generators: the air, warmed by their heat up to the flap's mark; never cooler than the air.
    /// </summary>
    public static double BatteryCelsius(double airCelsius, double cradleHeat)
    {
        if (cradleHeat <= 0 || airCelsius >= BatteryFlapCelsius) return airCelsius;
        return Math.Min(BatteryFlapCelsius, airCelsius + cradleHeat * BatteryDegreesPerHeat);
    }

    /// <summary>
    /// The temperature at a caravan's night camp with carried generators giving <paramref name="heat"/>: the air, warmed by
    /// <see cref="CampDegreesPerHeat"/> a unit up to <see cref="CampMostWarmer"/>, never above <see cref="CampWarmTo"/>, and never cooled.
    /// </summary>
    public static double CampCelsius(double airCelsius, double heat)
    {
        if (heat <= 0 || airCelsius >= CampWarmTo) return airCelsius;
        return Math.Min(CampWarmTo, airCelsius + Math.Min(CampMostWarmer, heat * CampDegreesPerHeat));
    }

    /// <summary>The dose in grays to one person aboard for <paramref name="hours"/> beside loose generators giving <paramref name="looseWatts"/>.</summary>
    public static double LooseDose(double looseWatts, double hours) =>
        looseWatts <= 0 || hours <= 0 ? 0 : looseWatts * GraysPerHourPerLooseWatt * hours;
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>What a sealed place's air plant can do in an hour, in people: oxygen made and carbon dioxide taken out, each on its own.</summary>
/// <param name="OxygenPeople">People whose oxygen the running machines make (electrolysers).</param>
/// <param name="CarbonDioxidePeople">People whose carbon dioxide the running machines take out (scrubbers).</param>
public readonly record struct AirMade(double OxygenPeople, double CarbonDioxidePeople)
{
    /// <summary>People the air serves: the lesser of the two, since a person needs both [I].</summary>
    public double Served => Math.Min(OxygenPeople, CarbonDioxidePeople);
}

/// <summary>How a sealed place's air came out of some hours: person-hours each way met by the machines, by candles and canisters, and short.</summary>
public readonly record struct AirSpell(double CandleKgBurnt, double CanisterKgUsed, double OxygenShortPersonHours, double CarbonDioxideShortPersonHours)
{
    /// <summary>The worse of the two shortfalls: what stale air grows from.</summary>
    public double ShortPersonHours => Math.Max(OxygenShortPersonHours, CarbonDioxideShortPersonHours);
}

/// <summary>
/// Air, water and the bad day, game-free (Framework 0.734.0; docs/development/strategic-submarine-plant.md, SP5 to SP12; the hub's SB28 to
/// SB30). Our stale air stays the one figure for a person's air (the rule in src/AGENTS.md: no model of gases by pressure); these sums say
/// how many people a sealed place's machines and stores keep out of it. <b>The body's figures are a source's; the machines' are worked from
/// chemistry and labelled where a figure is the agent's.</b>
/// </summary>
public static class AirPlantRule
{
    /// <summary>Oxygen one person uses in a day, in kg [S: NASA's life-support requirements, 0.84 kg a person-day on average, a range of
    /// 0.49 to 1.25 by work].</summary>
    public const double OxygenKgPerPersonDay = 0.84;

    /// <summary>Carbon dioxide one person breathes out in a day, in kg [S: the same list, 1 kg a person-day on average].</summary>
    public const double CarbonDioxideKgPerPersonDay = 1.0;

    /// <summary>Water split for each kg of oxygen [I: 2 H2O to O2, 36 g of water for 32 g of oxygen].</summary>
    public const double WaterKgPerKgOxygen = 36.0 / 32.0;

    /// <summary>Energy an electrolyser takes for each kg of oxygen, in kWh [I: 286 kJ a mole of water at the thermoneutral voltage is
    /// 4.97 kWh a kg of oxygen; at a stack efficiency of about 70% [A], 7].</summary>
    public const double ElectrolysisKwhPerKgOxygen = 7.0;

    /// <summary>Energy an amine scrubber takes to drive off each kg of carbon dioxide, in kWh [I: about 4 MJ a kg, the figure quoted for
    /// industrial amine regeneration, so 1.1].</summary>
    public const double ScrubbingKwhPerKgCarbonDioxide = 1.1;

    /// <summary>Oxygen a chlorate candle gives, in person-hours a kg of candle [S: Wikipedia, "Chemical oxygen generator": about 6.5;
    /// a secondary source. Stoichiometry gives 12.9 for pure sodium chlorate (0.45 kg O2 a kg), less the iron the candle burns].</summary>
    public const double CandlePersonHoursPerKg = 6.5;

    /// <summary>Carbon dioxide lithium hydroxide takes up, kg a kg, in theory [I: 2 LiOH (47.9 g) to one CO2 (44 g)].</summary>
    public const double LithiumHydroxideTheoretical = 44.0 / 47.9;

    /// <summary>The share of that a canister reaches in use [A: a bed of granules is never wholly spent].</summary>
    public const double LithiumHydroxideUse = 0.8;

    /// <summary>Fresh water a person uses in a day aboard, in litres [A: drinking and cooking, about 3.5 by NASA's list, and rationed washing].</summary>
    public const double WaterLitresPerPersonDay = 25.0;

    /// <summary>Energy a still takes for each litre of fresh water, in Wh [I: vapour-compression distillers run at roughly 10 to 20 kWh a
    /// cubic metre; 15 taken. Boiling without recovering the heat would take about 630].</summary>
    public const double StillWhPerLitre = 15.0;

    /// <summary>The watts an electrolyser draws for the oxygen of this many people.</summary>
    public static double ElectrolyserWatts(double people) => Clean(people) * OxygenKgPerPersonDay * ElectrolysisKwhPerKgOxygen * 1000.0 / 24.0;

    /// <summary>The litres of water a day an electrolyser splits for this many people.</summary>
    public static double ElectrolyserLitresPerDay(double people) => Clean(people) * OxygenKgPerPersonDay * WaterKgPerKgOxygen;

    /// <summary>The watts a scrubber draws for the carbon dioxide of this many people.</summary>
    public static double ScrubberWatts(double people) => Clean(people) * CarbonDioxideKgPerPersonDay * ScrubbingKwhPerKgCarbonDioxide * 1000.0 / 24.0;

    /// <summary>The watts a still draws to make this many litres a day.</summary>
    public static double StillWatts(double litresPerDay) => Clean(litresPerDay) * StillWhPerLitre / 24.0;

    /// <summary>Person-hours of carbon dioxide a kg of lithium hydroxide takes up.</summary>
    public static double CanisterPersonHoursPerKg => LithiumHydroxideTheoretical * LithiumHydroxideUse / (CarbonDioxideKgPerPersonDay / 24.0);

    /// <summary>
    /// The water a place needs in a day: its people's, and what its electrolysers split. With less made, the electrolysers get what is
    /// left after the people [A: people drink first], and make oxygen for that share: the one tie between water and air.
    /// </summary>
    public static double ElectrolyserWaterShare(double stillLitresPerDay, double people, double electrolyserLitresPerDay, double tankLitres = 0.0)
    {
        // While the tanks hold water, the shortfall is drawn from them (SP11), so the electrolysers work in full until they run dry.
        if (Clean(tankLitres) > 0.0) return 1.0;
        double left = Clean(stillLitresPerDay) - Clean(people) * WaterLitresPerPersonDay;
        if (Clean(electrolyserLitresPerDay) <= 0.0) return 1.0;
        return Math.Max(0.0, Math.Min(1.0, left / electrolyserLitresPerDay));
    }

    /// <summary>Days of fresh water: null while the stills make as much as is used; else the tank over the shortfall.</summary>
    public static double? WaterDays(double tankLitres, double madeLitresPerDay, double usedLitresPerDay)
    {
        double shortfall = Clean(usedLitresPerDay) - Clean(madeLitresPerDay);
        return shortfall <= 0.0 ? null : Clean(tankLitres) / shortfall;
    }

    /// <summary>
    /// A sealed place's air over some hours with <paramref name="breathing"/> people: the machines serve what they serve, then chlorate candles
    /// make up the oxygen and lithium hydroxide the carbon dioxide, each kg by its figure, burnt only as needed; what neither covers is short.
    /// </summary>
    public static AirSpell Spell(double breathing, AirMade made, double hours, double candleKg, double canisterKg)
    {
        hours = Clean(hours);
        double oxygenShort = Math.Max(0.0, Clean(breathing) - Clean(made.OxygenPeople)) * hours;
        double co2Short = Math.Max(0.0, Clean(breathing) - Clean(made.CarbonDioxidePeople)) * hours;
        double candleHours = Clean(candleKg) * CandlePersonHoursPerKg;
        double canisterHours = Clean(canisterKg) * CanisterPersonHoursPerKg;
        double fromCandles = Math.Min(oxygenShort, candleHours);
        double fromCanisters = Math.Min(co2Short, canisterHours);
        return new AirSpell(fromCandles / CandlePersonHoursPerKg, canisterHours <= 0.0 ? 0.0 : fromCanisters / CanisterPersonHoursPerKg,
            oxygenShort - fromCandles, co2Short - fromCanisters);
    }

    /// <summary>
    /// Days the candles and canisters last at today's shortfall, each: null for one not drawn on. The figure the air monitor shows and the
    /// rescuers' clock (SB64) will read.
    /// </summary>
    public static (double? candleDays, double? canisterDays) BadDayDays(double breathing, AirMade made, double candleKg, double canisterKg)
    {
        double oxygenShort = Math.Max(0.0, Clean(breathing) - Clean(made.OxygenPeople));
        double co2Short = Math.Max(0.0, Clean(breathing) - Clean(made.CarbonDioxidePeople));
        double? candles = oxygenShort <= 0.0 ? null : Clean(candleKg) * CandlePersonHoursPerKg / oxygenShort / 24.0;
        double? canisters = co2Short <= 0.0 ? null : Clean(canisterKg) * CanisterPersonHoursPerKg / co2Short / 24.0;
        return (candles, canisters);
    }

    /// <summary>
    /// How fast stale air grows on each person when the air falls short, an hour: the whole rate when nothing is made, and that share of it
    /// that is short otherwise [A: the submersibles' own rate, shared out].
    /// </summary>
    public static double StaleAirPerHour(double breathing, double shortPersonHoursPerHour, double fullRate)
    {
        if (Clean(breathing) <= 0.0) return 0.0;
        return Clean(fullRate) * Math.Min(1.0, Clean(shortPersonHoursPerHour) / breathing);
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}

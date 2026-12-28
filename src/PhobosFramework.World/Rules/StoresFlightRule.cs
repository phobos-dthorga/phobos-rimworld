using System;

namespace Phobos.Framework.Rules;

/// <summary>What an aircraft is, for a flight not yet begun: its weight without fuel or stores, its tank, how it reaches and how it leaves.</summary>
/// <param name="DryKg">With its people and cargo, and nothing in the tank or on a station.</param>
/// <param name="RangeConstantKm">Its range constant (<see cref="WorldRangeRule"/>); 0 or less where its burn does not follow its weight.</param>
/// <param name="KgPerKm">What it burns a kilometre where it has no constant.</param>
/// <param name="ReachMargin">The fuel kept back: 1.15 keeps 15 %.</param>
/// <param name="LandsRolling">Whether it can come down onto a strip.</param>
/// <param name="Dumps">Whether it can let fuel go in the air.</param>
/// <param name="KeepKg">The fuel it must keep to land with.</param>
public readonly record struct StoresCraft(double DryKg, double RangeConstantKm, double KgPerKm, double ReachMargin, double TankKg, TakeoffCraft TakeOff, bool PrefersRoll,
    bool LandsRolling, bool Dumps, double KeepKg);

/// <summary>The air it leaves in and comes home to: its hover margin for a weight in each, and what bars a take-off.</summary>
public readonly record struct StoresAir(Func<double, double> MarginHere, Func<double, double> MarginHome, bool EnginesOut, bool LiftOut, bool PastLimitAllowed, bool AfterburnerAllowed);

/// <summary>How it can come down at home at a weight.</summary>
public enum HomeLanding
{
    StraightDown,
    /// <summary>Straight down once it is rid of fuel it can spare.</summary>
    OnceLighter,
    Rolling,
    /// <summary>Not at all as things stand: too heavy to hover, and it never rolls.</summary>
    None,
}

/// <summary>A landing at home: the weight, how, and how far under the hover's limit it is (below 0: over it), kilograms; not a number where its
/// hover is not judged.</summary>
public readonly record struct HomeAt(double Kg, HomeLanding How, double SpareKg);

/// <summary>Everything the load screen says of a flight.</summary>
/// <param name="LeavesKg">Its weight as it leaves.</param>
/// <param name="TakeOff">How it leaves, a clear strip ahead taken as given; or why it cannot.</param>
/// <param name="ReachKm">How far out it can go and come back, everything brought home and the fuel kept back.</param>
/// <param name="Gets">Whether that is as far as was asked.</param>
/// <param name="Released">At home with what leaves it gone.</param>
/// <param name="Kept">At home with everything brought back.</param>
/// <param name="LeastFuelKg">The least fuel for the distance; not a number where a full tank is too little.</param>
public readonly record struct StoresAnswer(double LeavesKg, double MostKg, TakeoffAnswer TakeOff, double DistanceKm, double ReachKm, bool Gets, HomeAt Released, HomeAt Kept, double LeastFuelKg,
    StoresSum Aboard)
{
    /// <summary>Whether anything on it is meant to leave it, so the two ways home differ.</summary>
    public bool Leaves => Kept.Kg - Released.Kg > 0.5;
}

/// <summary>
/// What a choice of stores, fuel and distance comes to (Framework 0.929.0; docs/development/vehicle-f35b-stores.md, "The load screen"), game-free: how it
/// leaves, how far it reaches, and how it can land at home with its bombs used and with them brought back. It adds no sum of its own: take-off is
/// <see cref="TakeoffWayRule"/>'s, reach <see cref="WorldRangeRule"/>'s, and landing <see cref="HeavyLanding"/>'s, so the screen says what the flight does.
/// Every case of the record's table is a test.
/// </summary>
public static class StoresFlightRule
{
    /// <param name="fuelKg">The fuel it leaves with.</param>
    /// <param name="kilometres">How far away the place is.</param>
    /// <param name="full">What hangs on it as it leaves.</param>
    /// <param name="after">What still hangs on it once everything meant to leave has left.</param>
    public static StoresAnswer Of(in StoresCraft craft, in StoresAir air, double fuelKg, double kilometres, StoresSum full, StoresSum after)
    {
        double leaves = craft.DryKg + full.Kilograms + fuelKg;
        double reach = OutAndBack(craft, leaves, fuelKg, full.OutsideLoss);
        double released = Math.Max(0, full.Kilograms - after.Kilograms);
        double there = leaves - Burnt(craft, leaves, kilometres, full.OutsideLoss);
        double homeKept = there - Burnt(craft, there, kilometres, full.OutsideLoss);
        double homeReleased = there - released - Burnt(craft, there - released, kilometres, after.OutsideLoss);
        double dryKept = craft.DryKg + full.Kilograms;
        return new StoresAnswer(leaves, craft.TakeOff.MostKg, TakeOff(craft, air, leaves), kilometres, reach, reach >= kilometres,
            Home(craft, air, homeReleased, homeReleased - craft.DryKg - after.Kilograms), Home(craft, air, homeKept, homeKept - dryKept),
            LeastFuel(craft, dryKept, kilometres, full.OutsideLoss), full);
    }

    static TakeoffAnswer TakeOff(in StoresCraft craft, in StoresAir air, double kilograms)
    {
        var now = new TakeoffNow(air.MarginHere(kilograms), kilograms, air.EnginesOut, air.LiftOut, air.PastLimitAllowed, air.AfterburnerAllowed);
        TakeoffAnswer up = TakeoffWayRule.StraightUp(craft.TakeOff, now), roll = TakeoffWayRule.ShortRoll(craft.TakeOff, now), runway = TakeoffWayRule.RunwayRoll(craft.TakeOff, now);
        // Light enough to go straight up is worth saying even of one that likes to roll: any clear spot will do for it.
        return up.Can ? up : TakeoffWayRule.Usual(craft.PrefersRoll, up, roll, runway, rollStripClear: true);
    }

    static HomeAt Home(in StoresCraft craft, in StoresAir air, double kilograms, double fuelLeftKg)
    {
        HomeLanding heavy = craft.LandsRolling ? HomeLanding.Rolling : HomeLanding.None;
        if (!craft.TakeOff.Hovers) return new HomeAt(kilograms, heavy, double.NaN);
        double margin = air.MarginHome(kilograms);
        if (double.IsNaN(margin)) return new HomeAt(kilograms, HomeLanding.StraightDown, double.NaN);
        // The most it could hold there, less what it weighs: thrust carries weight in a straight line, a rotor to the power 2/3 of its margin.
        double spare = kilograms * (craft.TakeOff.ByThrust ? margin : Math.Pow(Math.Max(0, margin), 2.0 / 3.0)) - kilograms;
        if (margin >= 1 || air.PastLimitAllowed) return new HomeAt(kilograms, HomeLanding.StraightDown, spare);
        var over = new HeavyLanding(HeavyLanding.OverKilograms(margin, kilograms, craft.TakeOff.ByThrust), 1, fuelLeftKg, craft.KeepKg, 0, craft.Dumps ? 1 : 0);
        return new HomeAt(kilograms, over.FuelIsEnough ? HomeLanding.OnceLighter : heavy, spare);
    }

    static double Burnt(in StoresCraft craft, double weightKg, double kilometres, double loss) =>
        craft.RangeConstantKm > 0 ? WorldRangeRule.Burnt(weightKg, kilometres, craft.RangeConstantKm, loss) : Math.Max(0, craft.KgPerKm * kilometres * (1 + loss));

    static double OutAndBack(in StoresCraft craft, double weightKg, double fuelKg, double loss)
    {
        if (craft.RangeConstantKm > 0) return WorldRangeRule.OutAndBack(weightKg, fuelKg, craft.RangeConstantKm, loss, craft.ReachMargin);
        return craft.KgPerKm <= 0 ? 0 : fuelKg / Math.Max(1, craft.ReachMargin) / (craft.KgPerKm * (1 + loss)) / 2;
    }

    static double LeastFuel(in StoresCraft craft, double dryKg, double kilometres, double loss)
    {
        if (craft.RangeConstantKm > 0) return WorldRangeRule.LeastFuel(dryKg, kilometres, craft.RangeConstantKm, loss, craft.ReachMargin, craft.TankKg);
        double needed = 2 * kilometres * craft.KgPerKm * (1 + loss) * Math.Max(1, craft.ReachMargin);
        return needed <= craft.TankKg ? needed : double.NaN;
    }
}

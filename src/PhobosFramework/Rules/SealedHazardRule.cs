using System;

namespace Phobos.Framework.Rules;

/// <summary>How far a sealed room's hydrogen has come, as a share of the point where it can catch.</summary>
public enum HydrogenLevel
{
    /// <summary>Below the warning.</summary>
    Clear,
    /// <summary>At or past the warning: the monitor and the alert say so.</summary>
    Warning,
    /// <summary>At the point where it can catch: a spark in the room sets it off.</summary>
    Catches,
}

/// <summary>
/// What a plant can do to a sealed hull (Framework 0.832.0; docs/development/strategic-submarine-plant.md, SP22 to SP27, the hub's SB27), game-free:
/// hydrogen from batteries on charge, the burner taking it and carbon monoxide out, the warning, and what sets it off. Every step is a sum of
/// what is in the room, never a roll (the shared rule on honest data). Every figure is a gameplay figure, authored [A] unless its comment says
/// otherwise: the record says what each stands for and why it was chosen.
/// </summary>
public static class SealedHazardRule
{
    /// <summary>
    /// The share of full charge from which a battery on charge starts to give off hydrogen [A]. Lead-acid batteries gas mostly near the end of a
    /// charge [S, in outline: the hub's sources on batteries aboard]; the game's batteries name no chemistry, so this stands for all of them.
    /// </summary>
    public const double GassingFrom = 0.8;

    /// <summary>The share of the charge going in that goes to gas at full charge, rising in a straight line from <see cref="GassingFrom"/> [A].</summary>
    public const double GassingShareAtFull = 0.3;

    /// <summary>
    /// Grams of hydrogen for each watt-hour of charge that goes to gas [A]: a gameplay figure, chosen so that a plant room of about a hundred
    /// cells, with a bank charging at a kilowatt near full, reaches the warning in some hours and the point where it catches in about a day,
    /// with no burner running.
    /// </summary>
    public const double GramsPerGassingWattHour = 0.1;

    /// <summary>Grams of hydrogen one running burner takes out an hour [A]: twice what the bank above gives at its worst, so one burner keeps up.</summary>
    public const double BurnerHydrogenGramsPerHour = 60;

    /// <summary>Grams of carbon monoxide one running burner takes out an hour [A]: a small fire's worth, so a burner clears a fire's air slowly.</summary>
    public const double BurnerCarbonMonoxideGramsPerHour = 30;

    /// <summary>The share of the point where it catches at which the warning comes [A: a quarter, as battery-room alarms are commonly set; not checked].</summary>
    public const double WarningShare = 0.25;

    /// <summary>The reach of what a room's hydrogen does when it catches, in cells, at the least and the most [A].</summary>
    public const double ReachAtLeast = 1.9, ReachAtMost = 5.9;

    /// <summary>The room's hydrogen, in the gas engine's cells of gas, that gives the most reach [A].</summary>
    public const double CellsForMostReach = 120;

    /// <summary>The share of the charge going in that goes to gas, at this share of full charge.</summary>
    public static double GassingShare(double chargeShare)
    {
        double share = Clean(chargeShare);
        if (share <= GassingFrom) return 0;
        return Math.Min(1, (share - GassingFrom) / (1 - GassingFrom)) * GassingShareAtFull;
    }

    /// <summary>Grams of hydrogen from a battery that took in this many watt-hours of charge at this share of full.</summary>
    public static double HydrogenGrams(double chargedWattHours, double chargeShare) =>
        Clean(chargedWattHours) * GassingShare(chargeShare) * GramsPerGassingWattHour;

    /// <summary>What running burners take out over some hours, in grams of hydrogen and of carbon monoxide.</summary>
    public static (double Hydrogen, double CarbonMonoxide) BurnersTake(int burners, double hours)
    {
        double each = Math.Max(0, burners) * Clean(hours);
        return (each * BurnerHydrogenGramsPerHour, each * BurnerCarbonMonoxideGramsPerHour);
    }

    /// <summary>The share of a gas a room keeps after something takes some of it out: 1 when nothing is taken, 0 when all of it is.</summary>
    public static double Kept(double heldCells, double takenCells)
    {
        double held = Clean(heldCells);
        if (held <= 0) return 0;
        return Math.Max(0, held - Clean(takenCells)) / held;
    }

    /// <summary>How far a room's hydrogen has come, by its share of the point where it catches (the gas engine's full room).</summary>
    public static HydrogenLevel Level(double share)
    {
        double s = Clean(share);
        if (s >= 1) return HydrogenLevel.Catches;
        return s >= WarningShare ? HydrogenLevel.Warning : HydrogenLevel.Clear;
    }

    /// <summary>Whether it catches now: at the point where it can, with a spark in the room (a running machine or a fire). No roll.</summary>
    public static bool Ignites(double share, bool spark) => spark && Level(share) == HydrogenLevel.Catches;

    /// <summary>How far it reaches when it catches, by how much the room held, in cells of gas.</summary>
    public static double Reach(double heldCells)
    {
        double t = Math.Min(1, Math.Sqrt(Clean(heldCells) / CellsForMostReach));
        return ReachAtLeast + t * (ReachAtMost - ReachAtLeast);
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0 ? 0 : value;
}

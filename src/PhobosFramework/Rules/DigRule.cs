using System;

namespace Phobos.Framework.Rules;

// Framework 0.787.0 (docs/development/vehicle-excavator.md, "2. Dig ground", slice F1): how fast a machine digs an order, where its arm can
// reach and which way its house turns. Game-free, so a fixed crane, a wheeled sister or a next game can use it. The game side brings the ground's
// rate for the tool, the driver's pace, the machine's power to work and the tool's sharpness.

/// <summary>Which of an arm's pictures shows: drawn in, at its working length, or reaching out (the design's way round "an arm cannot lift").</summary>
public enum ArmPose
{
    /// <summary>Drawn in close to the house.</summary>
    Tucked,
    /// <summary>At its ordinary working length.</summary>
    Working,
    /// <summary>Reaching as far as it goes.</summary>
    Stretched,
}

/// <summary>How a digging machine works an order, game-free (Framework 0.787.0, slice F1 of the Fossor).</summary>
public static class DigRule
{
    /// <summary>The work an ordinary builder adds to a frame each tick, at a construction speed of 1: the game's own 1.7 (read in its
    /// JobDriver_ConstructFinishFrame, 18 Dec 2026). A machine's rate is counted against it, so "12 times a builder" means 12 times this.</summary>
    public const double BuilderWorkPerTick = 1.7;

    /// <summary>How close to its target the house must point before the bucket bites, in degrees [A].</summary>
    public const double AimTolerance = 6.0;

    /// <summary>
    /// The work a machine adds to an order over this many ticks: a builder's rate, times the ground's rate for its tool (12 for a bucket in soil),
    /// the driver's pace (a construction speed, 1 for an ordinary hand), its power to work (0 to 1) and its tool's sharpness (0 to 1). Never
    /// negative: no ticks, no rate or no power is no work.
    /// </summary>
    public static double Work(double ticks, double groundRate, double driverPace, double powerToWork, double sharpness)
    {
        if (ticks <= 0 || groundRate <= 0 || driverPace <= 0 || powerToWork <= 0 || sharpness <= 0) return 0;
        return BuilderWorkPerTick * ticks * groundRate * driverPace * Math.Min(1, powerToWork) * Math.Min(1, sharpness);
    }

    /// <summary>The driver's pace at the levers: their own construction speed, or no less than an ordinary hand's with a machine that needs no
    /// skill to dig true (the grade control upgrade).</summary>
    public static double DriverPace(double constructionSpeed, bool gradeControl) =>
        gradeControl ? Math.Max(1, constructionSpeed) : Math.Max(0, constructionSpeed);

    /// <summary>Whether a cell's middle this far from the house's turning point, in cells east and north, is within the arm's reach.</summary>
    public static bool InReach(double dx, double dz, double reach) => reach > 0 && dx * dx + dz * dz <= reach * reach;

    /// <summary>Which picture of the arm shows for a target this far from the turning point: tucked up to <paramref name="tucked"/>, working up to
    /// <paramref name="working"/>, stretched beyond.</summary>
    public static ArmPose Pose(double distance, double tucked, double working) =>
        distance <= tucked ? ArmPose.Tucked : distance <= working ? ArmPose.Working : ArmPose.Stretched;

    /// <summary>How far out the bucket sits for each picture of the arm, in cells from the turning point.</summary>
    public static double ToolDistance(ArmPose pose, double tucked, double working, double stretched) => pose switch
    {
        ArmPose.Tucked => tucked,
        ArmPose.Working => working,
        _ => stretched,
    };

    /// <summary>The way to a point this far east and north, in the game's degrees: clockwise seen from above, north at 0, from 0 to 360.</summary>
    public static double Heading(double dx, double dz)
    {
        if (dx == 0 && dz == 0) return 0;
        double degrees = Math.Atan2(dx, dz) * 180.0 / Math.PI;
        return Normalise(degrees);
    }

    /// <summary>An angle brought into 0 to 360.</summary>
    public static double Normalise(double degrees)
    {
        double turned = degrees % 360.0;
        return turned < 0 ? turned + 360.0 : turned;
    }

    /// <summary>How far, and which way, from one heading to another by the shorter way: -180 to 180, positive clockwise.</summary>
    public static double Difference(double from, double to)
    {
        double d = Normalise(to - from);
        return d > 180.0 ? d - 360.0 : d;
    }

    /// <summary>A house's heading after turning towards a target for this long at this speed, by the shorter way, stopping on it.</summary>
    public static double TurnToward(double current, double target, double degreesPerTick, double ticks)
    {
        double step = Math.Max(0, degreesPerTick) * Math.Max(0, ticks);
        double d = Difference(current, target);
        if (Math.Abs(d) <= step) return Normalise(target);
        return Normalise(current + Math.Sign(d) * step);
    }

    /// <summary>Whether the house points close enough to its target for the bucket to bite.</summary>
    public static bool Aimed(double current, double target) => Math.Abs(Difference(current, target)) <= AimTolerance;

    /// <summary>How far the house must have to turn before its turning is heard, in degrees [A]: a nudge along a trench is not a slew.</summary>
    public const double SlewHeardFrom = 15.0;

    /// <summary>Whether the house's turning is heard with this many degrees left: it starts on a real swing and, once heard, lasts until the house
    /// points at its work.</summary>
    public static bool SlewHeard(bool heardNow, double degreesLeft) => degreesLeft > (heardNow ? AimTolerance : SlewHeardFrom);

    // ---- Demolishing and clearing (Framework 0.813.0, slice F3: docs/development/vehicle-excavator.md, "3. Demolish and clear") ----

    /// <summary>The fewest and most work a deconstruction takes: the game's own (read in its JobDriver_Deconstruct, 20 Dec 2026), so a machine
    /// knocking a wall down owes the same work a builder would, at its own rate.</summary>
    public const double DeconstructWorkMin = 20, DeconstructWorkMax = 3000;

    /// <summary>The work of tearing up one cell of floor: the game's own 200 (its JobDriver_RemoveFloor, read 20 Dec 2026).</summary>
    public const double FloorRemovalWork = 200;

    /// <summary>The work a building marked to deconstruct takes, from its work to build, as the game counts it.</summary>
    public static double DeconstructWork(double workToBuild) => Math.Clamp(workToBuild, DeconstructWorkMin, DeconstructWorkMax);

    /// <summary>How many times faster a racked tool must work an order before the machine stops to change to it [A]: a quick change costs a few
    /// minutes, so a small gain is not worth it.</summary>
    public const double BetterToolFactor = 2;

    /// <summary>Whether a machine with a quick coupler should change to another tool for an order: the tool on the arm cannot work it and the other
    /// can, or the other works it at least <see cref="BetterToolFactor"/> times as fast.</summary>
    public static bool BetterTool(double rateNow, double rateOther) =>
        rateOther > 0 && (rateNow <= 0 || rateOther >= rateNow * BetterToolFactor);

    /// <summary>Whether a change from the seat started at one tick is done at another, after this many ticks.</summary>
    public static bool QuickSwapDone(int startedTick, int nowTick, int swapTicks) => startedTick >= 0 && nowTick - startedTick >= Math.Max(0, swapTicks);

    /// <summary>The share of an order's work done, 0 to 1, for a progress line.</summary>
    public static double Progress(double done, double total) => total > 0 ? Math.Clamp(done / total, 0, 1) : 1;
}

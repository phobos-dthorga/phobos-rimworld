using System;

namespace Phobos.Framework.Computing;

/// <summary>Where a part is in its life (CK8): it warns, then slows, then fails.</summary>
public enum PartState
{
    /// <summary>Sound.</summary>
    Sound,
    /// <summary>Worn: it still works fully, and the colony is warned.</summary>
    Worn,
    /// <summary>Near its end: it gives less than its whole.</summary>
    Slowing,
    /// <summary>Failed: it gives and draws nothing until it is replaced.</summary>
    Failed,
}

/// <summary>
/// Wear for computer parts, game-free (Framework 0.624.0; docs/development/computers-kit.md, CK8). A part wears by the hours its machine
/// runs, twice as fast while it runs hot (<see cref="RunsHot"/>: chips above the slowing point, disks past their rating) [authored], and is moved only when its machine is settled, never
/// every tick. Through its life it warns at <see cref="WarnsAtShare"/>, slows at <see cref="SlowsAtShare"/> to <see cref="SlowedWorking"/>
/// of what it gives, and fails at its whole life. Every share here is the agent's [A], for the owner to revise; each part's life is its
/// own figure. A failed disk's files are lost with it, with no setting, by the owner's card of 10 Dec 2026: the files come with slice 6.
/// </summary>
/// <remarks>For the next game: a caller needs only hours run, whether the parts ran hot, and each part's life.</remarks>
public static class PartWearRule
{
    /// <summary>How much faster a part wears while its parts run above the slowing point (CK8: twice).</summary>
    public const double HotWearFactor = 2;

    /// <summary>The share of its life at which a part warns [A].</summary>
    public const double WarnsAtShare = 0.8;

    /// <summary>The share of its life at which a part slows [A].</summary>
    public const double SlowsAtShare = 0.9;

    /// <summary>What a slowing part still gives of its whole [A].</summary>
    public const double SlowedWorking = 0.75;

    /// <summary>
    /// How much warmer than the room a disk runs in its case's airflow [authored] (the owner's card of 12 Dec 2026, "Disks follow the room"):
    /// disks sit apart from the chips' cooler, so they take the room's temperature and a little, not the parts' temperature.
    /// </summary>
    public const double DiskRiseC = 10;

    /// <summary>The temperature up to which disk makers rate a disk in use (Backblaze's survey of makers' figures: 0 or 5 to 60 °C).</summary>
    public const double DiskRatedC = 60;

    /// <summary>A disk's temperature in a room (it never slows its machine: only the chips do).</summary>
    public static double DiskTemperature(double roomC) => roomC + DiskRiseC;

    /// <summary>
    /// Whether a part of <paramref name="role"/> wears at the hot rate: a disk past its rating, by the room (Google's study of 100,000 disks, FAST
    /// 2007, found little more failure with heat below that); every other part above the chips' slowing point, by the parts' temperature.
    /// </summary>
    public static bool RunsHot(PartRole role, double roomC, double partC, double slowsFromC) =>
        role == PartRole.Storage ? DiskTemperature(roomC) > DiskRatedC : partC > slowsFromC;

    /// <summary>Hours of wear after <paramref name="hoursRun"/> more, hot or not; never fewer than before.</summary>
    public static double Worn(double wornHours, double hoursRun, bool hot) =>
        Math.Max(0, wornHours) + Math.Max(0, hoursRun) * (hot ? HotWearFactor : 1);

    /// <summary>Where a part stands with <paramref name="wornHours"/> of a life of <paramref name="lifeHours"/>. No life given: it never wears out.</summary>
    public static PartState State(double wornHours, double lifeHours)
    {
        if (lifeHours <= 0 || double.IsNaN(lifeHours)) return PartState.Sound;
        var share = Math.Max(0, wornHours) / lifeHours;
        return share >= 1 ? PartState.Failed
            : share >= SlowsAtShare ? PartState.Slowing
            : share >= WarnsAtShare ? PartState.Worn
            : PartState.Sound;
    }

    /// <summary>What a part in this state still gives of its whole (<see cref="FittedPart.Working"/>).</summary>
    public static double Working(PartState state) => state switch
    {
        PartState.Failed => 0,
        PartState.Slowing => SlowedWorking,
        _ => 1,
    };

    /// <summary>Hours of running left before a part's state next changes, at the rate it wears now; nought once failed, infinite with no life.</summary>
    public static double HoursToNextState(double wornHours, double lifeHours, bool hot)
    {
        if (lifeHours <= 0 || double.IsNaN(lifeHours)) return double.PositiveInfinity;
        var share = Math.Max(0, wornHours) / lifeHours;
        var next = share < WarnsAtShare ? WarnsAtShare : share < SlowsAtShare ? SlowsAtShare : share < 1 ? 1 : double.NaN;
        if (double.IsNaN(next)) return 0;
        return (next - share) * lifeHours / (hot ? HotWearFactor : 1);
    }
}

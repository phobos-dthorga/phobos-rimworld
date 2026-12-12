using System;

namespace Phobos.Framework.Computing;

/// <summary>
/// How fast a computer part wears, game-free (Framework 0.624.0 as PartWearRule; renamed and held to the shared machine model in 0.631.0,
/// the owner's rule of 12 Dec 2026; docs/development/computers-kit.md, CK8). A part wears by the hours its machine runs, twice as fast while it
/// runs hot (<see cref="RunsHot"/>: chips above the slowing point, disks past their rating) [authored], as a share of its own life. What
/// that wear does (a warning at 80%, three quarters of its work from 90%, nothing at its whole life) is no longer here: it is the stages of
/// the computer system's wear reading, in its Def, and the two wear settings scale the wear as they scale every machine's
/// (<see cref="Machines.MachineWear"/>).
/// </summary>
/// <remarks>For the next game: a caller needs only hours run, whether the parts ran hot, and each part's life.</remarks>
public static class ComputerWearRule
{
    /// <summary>How much faster a part wears while it runs hot (CK8: twice).</summary>
    public const double HotWearFactor = 2;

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

    /// <summary>The share of its life a part of <paramref name="lifeHours"/> wears in <paramref name="hoursRun"/> hours, hot or not; nought with no life (it never wears out).</summary>
    public static double WornShare(double hoursRun, double lifeHours, bool hot)
    {
        if (lifeHours <= 0 || double.IsNaN(lifeHours) || hoursRun <= 0) return 0;
        return hoursRun * (hot ? HotWearFactor : 1) / lifeHours;
    }
}

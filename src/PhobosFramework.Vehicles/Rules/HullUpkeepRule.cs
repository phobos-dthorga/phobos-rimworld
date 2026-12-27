using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Keeping a hull (Part three of docs/development/strategic-submarine-yard.md, YD17 to YD23), game-free: how much a dive tires her, how long a refit of
/// one worn system takes, how deep she may go with worn seals, what shore power she may take from a grid without emptying it, and how worn a
/// boat other people keep is. Every figure is authored [A]: no yard's or navy's figure was opened.
/// </summary>
public static class HullUpkeepRule
{
    /// <summary>The least share of a service's work a refit takes, however little is worn: someone still has to open it up and look.</summary>
    public const double LeastWorkShare = 0.1;

    /// <summary>What a dive just under the surface weighs against one to her test depth.</summary>
    public const double ShallowDive = 0.25;

    /// <summary>
    /// How hard the sea presses at this share of her test depth, as fatigue counts it: 0 at the surface, <see cref="ShallowDive"/> just under it, 1 at
    /// her test depth. It grows by the square, so a deep dive costs far more than a shallow one.
    /// </summary>
    public static double DiveWeight(double depthShare)
    {
        if (double.IsNaN(depthShare) || depthShare <= 0) return 0;
        double share = Math.Min(1, depthShare);
        return ShallowDive + (1 - ShallowDive) * share * share;
    }

    /// <summary>
    /// What one change of depth adds to her fatigue, where 1 is the end of what her last inspection allows: only going deeper counts, so a dive and
    /// the coming up after it are one cycle however many steps she takes. <paramref name="cycles"/> dives to her test depth make 1.
    /// </summary>
    public static double CycleCost(double fromShare, double toShare, double cycles) =>
        cycles <= 0 ? 0 : Math.Max(0, DiveWeight(toShare) - DiveWeight(fromShare)) / cycles;

    /// <summary>The work of a service by how worn its system is: all of it for one worn out, never less than <see cref="LeastWorkShare"/>.</summary>
    public static double RefitWork(double full, double wear) => full * Math.Clamp(double.IsNaN(wear) ? 1 : wear, LeastWorkShare, 1);

    /// <summary>What a service leaves of the wear: nothing on a young hull, and this share of her age on an old one, until her overhaul. Never more than there
    /// was: a system less worn than her age would leave it stays as it is.</summary>
    public static double RestoredTo(double wear, double value, double age, double ageShare) =>
        Math.Min(double.IsNaN(wear) ? double.MaxValue : wear, Math.Max(value, Math.Max(0, age) * Math.Max(0, ageShare)));

    /// <summary>Whether a service would take off enough to be worth opening the system up: at least this much of its wear, on a hull of this age.</summary>
    public static bool WorthRefit(double wear, double least, double value, double age, double ageShare) =>
        wear - RestoredTo(wear, value, age, ageShare) >= least - 1e-6;

    /// <summary>The deepest rung worn seals and a hull past her inspection leave her: never shallower than her first rung below the surface.</summary>
    public static int DeepestAfterLoss(int deepest, int rungsLost) => deepest <= 0 ? 0 : Math.Max(1, deepest - Math.Max(0, rungsLost));

    /// <summary>
    /// The watt-days of shore power she may take in this time: no more than her lead carries, than her batteries have room for, and than the grid can
    /// spare. A grid spares what it makes above its own use, and what its batteries hold above <paramref name="keepShare"/> of their fill, so
    /// she never leaves the colony dark.
    /// </summary>
    public static double ShoreTake(double hours, double leadWatts, double roomWattDays, double surplusWatts, double gridStored, double gridFull, double keepShare)
    {
        if (hours <= 0 || leadWatts <= 0 || roomWattDays <= 0) return 0;
        double days = hours / 24;
        double spare = Math.Max(0, surplusWatts) * days + Math.Max(0, gridStored - gridFull * Math.Clamp(keepShare, 0, 1));
        return Math.Max(0, Math.Min(Math.Min(leadWatts * days, roomWattDays), spare));
    }

    /// <summary>How much of what she takes comes out of the grid's batteries: all but what the grid was making that its batteries had no room for.</summary>
    public static double FromGridBatteries(double take, double hours, double surplusWatts, double gridStored, double gridFull)
    {
        double wasted = gridStored >= gridFull ? Math.Max(0, surplusWatts) * Math.Max(0, hours) / 24 : 0;
        return Math.Clamp(take - wasted, 0, Math.Max(0, gridStored));
    }

    /// <summary>
    /// How worn a system is on a boat someone else keeps: she goes out for <paramref name="patrolDays"/>, comes home for a refit of half as long, and
    /// goes again, so her wear climbs with each patrol and falls with each refit. Worked out from her age alone, so asking twice gives the same.
    /// </summary>
    public static double KeptWear(double ageDays, double patrolDays, double wearsOutDays)
    {
        if (ageDays <= 0 || patrolDays <= 0 || wearsOutDays <= 0) return 0;
        double round = patrolDays * 1.5, into = ageDays % round;
        double days = into <= patrolDays ? into : patrolDays * (1 - (into - patrolDays) / (round - patrolDays));
        return Math.Clamp(days / wearsOutDays, 0, 1);
    }

    /// <summary>The days a boat of this age has been at sea, kept as <see cref="KeptWear"/> says: two in every three.</summary>
    public static double SeaDays(double ageDays) => Math.Max(0, ageDays) * 2 / 3;
}

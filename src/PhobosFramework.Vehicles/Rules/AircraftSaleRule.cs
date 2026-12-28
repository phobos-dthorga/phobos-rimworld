using System;

namespace Phobos.Framework.Rules;

/// <summary>What a bought machine still waits for before its seller sends it.</summary>
public enum DeliveryWait
{
    /// <summary>Nothing: it is sent now.</summary>
    None,
    /// <summary>Its day has not come.</summary>
    Time,
    /// <summary>The seller has turned against the buyer: the sale is off, and what was paid is gone.</summary>
    Enemies,
    /// <summary>It has waited for the buyer as long as was agreed: the sale is off, and what was paid is gone.</summary>
    TooLong,
    /// <summary>Fighting at the buyer's home.</summary>
    Danger,
    /// <summary>No pad or strip clear to land on.</summary>
    Ground,
    /// <summary>The rest of the price is not there.</summary>
    Silver,
}

/// <summary>
/// A machine sold whole and delivered (D'thorga Framework; docs/development/vehicle-f35b.md, JK19 and JK23): what a seller asks for it, how much of
/// that is paid when, how worn it comes, and what its delivery waits for. No dice: the hours on an offered machine follow from who offers it and when,
/// so the figure shown before the silver is paid is the figure that comes. Game-free.
/// </summary>
public static class AircraftSaleRule
{
    /// <summary>The price, in whole tens of silver.</summary>
    public static int Price(double value, double factor)
    {
        double asked = Math.Max(0, value) * Math.Max(0, factor);
        return double.IsNaN(asked) || double.IsInfinity(asked) ? 0 : (int)(Math.Round(asked / 10, MidpointRounding.AwayFromZero) * 10);
    }

    /// <summary>What is paid as it is ordered; the rest is <see cref="Balance"/>. The odd silver goes with the first half.</summary>
    public static int Deposit(int price, double share) => (int)Math.Ceiling(Math.Max(0, price) * Math.Min(1, Math.Max(0, share)));

    /// <summary>What is paid as it arrives.</summary>
    public static int Balance(int price, int deposit) => Math.Max(0, price - Math.Max(0, deposit));

    /// <summary>A figure between two others, by a seed: the same for the same seed (0 up to, not including, 1 by the golden ratio).</summary>
    public static double Between(double least, double most, int seed)
    {
        double at = (uint)seed * 0.6180339887498949;
        return least + (Math.Max(least, most) - least) * (at - Math.Floor(at));
    }

    /// <summary>The share of a part's health its hours have worn away, of a life in hours; never the whole of it.</summary>
    public static double WornShare(double hours, double lifeHours) =>
        hours <= 0 || lifeHours <= 0 ? 0 : Math.Min(MostWorn, hours / lifeHours);

    /// <summary>The most a part of a machine sold as working is worn (authored).</summary>
    public const double MostWorn = 0.6;

    /// <summary>
    /// What it waits for now, the worst first: a sale that is off is said before one that waits, and what the buyer cannot help before what they can.
    /// </summary>
    /// <param name="now">The time, and the due time and the last day it waits until, in the same unit.</param>
    public static DeliveryWait Waits(long now, long due, long until, bool enemies, bool danger, bool ground, bool silver)
    {
        if (enemies) return DeliveryWait.Enemies;
        if (now < due) return DeliveryWait.Time;
        if (danger || !ground || !silver)
        {
            if (now >= until) return DeliveryWait.TooLong;
            return danger ? DeliveryWait.Danger : !ground ? DeliveryWait.Ground : DeliveryWait.Silver;
        }
        return DeliveryWait.None;
    }

    /// <summary>Whether the sale is over for good.</summary>
    public static bool Off(DeliveryWait wait) => wait is DeliveryWait.Enemies or DeliveryWait.TooLong;
}

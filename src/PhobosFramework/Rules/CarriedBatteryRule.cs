using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The battery of a thing somebody carries (a laptop, later a pocket terminal), game-free (Framework 0.565.0;
/// docs/development/radio-pocket-computers.md, PT3). Charge is a share, nothing to whole. Use drains it at a set number of hours from
/// full to flat; charging fills it at a set number of hours from flat to full; neither passes its end. Under the shared rule "stored
/// charge is never flattened by surprise" (phobos-modkit rules/designs.md) a thing warns at <c>warnShare</c> and shuts itself at
/// <c>floorShare</c>, keeping that much so it can be opened again to save its work: it is never run to nothing.
/// </summary>
/// <remarks>For the next game: a caller needs only hours of use, hours to charge, and the two shares.</remarks>
public static class CarriedBatteryRule
{
    /// <summary>The share after some hours of use at <paramref name="hoursFullToFlat"/>; never below nought. No hours or no figure: unchanged.</summary>
    public static double Used(double share, double hours, double hoursFullToFlat)
    {
        if (hours <= 0 || hoursFullToFlat <= 0) return Clamp(share);
        return Math.Max(0, Clamp(share) - hours / hoursFullToFlat);
    }

    /// <summary>The share after some hours of charging at <paramref name="hoursFlatToFull"/>; never above whole. No hours or no figure: unchanged.</summary>
    public static double Charged(double share, double hours, double hoursFlatToFull)
    {
        if (hours <= 0 || hoursFlatToFull <= 0) return Clamp(share);
        return Math.Min(1, Clamp(share) + hours / hoursFlatToFull);
    }

    /// <summary>Whether it may be switched on: above its floor.</summary>
    public static bool MayRun(double share, double floorShare) => Clamp(share) > floorShare + 1e-9;

    /// <summary>Whether it should warn: at or below the warning share, still above the floor.</summary>
    public static bool Warns(double share, double warnShare, double floorShare) => Clamp(share) <= warnShare + 1e-9 && MayRun(share, floorShare);

    /// <summary>Hours of use left before the floor, at <paramref name="hoursFullToFlat"/>; nought at or below it.</summary>
    public static double HoursLeft(double share, double floorShare, double hoursFullToFlat) =>
        hoursFullToFlat <= 0 ? 0 : Math.Max(0, Clamp(share) - floorShare) * hoursFullToFlat;

    static double Clamp(double share) => double.IsNaN(share) ? 0 : Math.Max(0, Math.Min(1, share));
}

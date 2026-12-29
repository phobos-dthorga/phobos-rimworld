using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Whether a weapon reaches something above or below it (D'thorga Framework 0.998.0; GP3 of docs/development/aircraft-protection.md, the owner's card
/// gp-height-reach: "Yes, with Combat Extended only"). Its range must cover the straight line between the two, not the distance along the ground. One
/// sum, never a roll, the same up and down. All in cells. Game-free.
/// </summary>
public static class HeightReachRule
{
    /// <summary>The straight line to something so far along the ground and so far above or below.</summary>
    public static double Slant(double ground, double height) => Math.Sqrt(ground * ground + height * height);

    /// <summary>Whether a range covers that line.</summary>
    public static bool Reaches(double range, double ground, double height) => range > 0 && range * range >= ground * ground + height * height;

    /// <summary>How far along the ground a range still reaches across so much height: 0 where it never covers the height itself.</summary>
    public static double GroundReach(double range, double height) => range > Math.Abs(height) ? Math.Sqrt(range * range - height * height) : 0;

    /// <summary>Whether it could reach from anywhere at all, directly beneath included. One that could not is not worth walking towards.</summary>
    public static bool EverReaches(double range, double height) => range > Math.Abs(height);
}

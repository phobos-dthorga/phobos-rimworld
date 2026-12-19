using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// The arithmetic of the second round of vehicles' and aircraft's looks (Framework 0.808.0 and 0.809.0; docs/development/more-effects.md, slices
/// fx-s4 and fx-s5): which way an indicator points, when a vehicle stands broken down, how bright a landing light's pool is, how thick an
/// engine's smoke trail, when wingtip vortices show. Game-free; every threshold is passed in from the vehicle effects rules Def.
/// </summary>
public static class VehicleSignalRule
{
    /// <summary>The bearing from one point to another, degrees clockwise from north (the game's angles: x east, z north).</summary>
    public static double Bearing(double dx, double dz) => dx == 0 && dz == 0 ? double.NaN : Math.Atan2(dx, dz) * 180.0 / Math.PI;

    /// <summary>The turn from one heading to another, degrees, -180 to 180: right is positive.</summary>
    public static double Turn(double fromDegrees, double toDegrees)
    {
        double d = (toDegrees - fromDegrees) % 360.0;
        if (d > 180) d -= 360;
        else if (d <= -180) d += 360;
        return d;
    }

    /// <summary>
    /// Which indicator flashes (FX29): 1 the right, -1 the left, 0 none. One lights once the way ahead turns <paramref name="onDegrees"/> or
    /// more from the heading, and stays lit while the turn is still more than <paramref name="offDegrees"/> the same way, so it goes out as the
    /// vehicle straightens up, as a real one cancels. No way ahead (NaN) puts it out.
    /// </summary>
    public static int IndicatorSide(double headingDegrees, double aheadBearing, int wasSide, double onDegrees, double offDegrees)
    {
        if (double.IsNaN(aheadBearing) || double.IsNaN(headingDegrees)) return 0;
        double turn = Turn(headingDegrees, aheadBearing);
        if (Math.Abs(turn) >= onDegrees) return Math.Sign(turn);
        if (wasSide != 0 && Math.Sign(turn) == wasSide && Math.Abs(turn) > offDegrees) return wasSide;
        return 0;
    }

    /// <summary>
    /// Whether a land vehicle stands broken down, for its hazard lamps (FX28): it cannot move for a fault, or its tank is dry, or its engine will
    /// not start with someone aboard trying; never a trailer, and never under a roof (a workshop, where nobody needs warning). A vehicle that
    /// only will not start, parked with nobody aboard, is not broken down: it was never on its way anywhere.
    /// </summary>
    public static bool BrokenDown(bool cannotMove, bool tankDry, bool wontStart, bool crewed, bool roofed, bool trailer)
    {
        if (trailer || roofed) return false;
        return cannotMove || tankDry || (wontStart && crewed);
    }

    /// <summary>
    /// How bright the landing lights' pool on the ground is (FX24), 0 to 1: only while taking off or landing, full on the ground, fading
    /// straight to nothing at <paramref name="belowMetres"/>.
    /// </summary>
    public static double LandingPool(bool nearGround, double heightMetres, double belowMetres)
    {
        if (!nearGround || belowMetres <= 0 || heightMetres >= belowMetres) return 0;
        return 1 - Math.Max(0, heightMetres) / belowMetres;
    }

    /// <summary>
    /// An engine's smoke trail in the air, puffs an hour (FX25): <paramref name="burningPerHour"/> and more with the fire's size for a burning
    /// engine; <paramref name="failedPerHour"/> for a failed one; none for a sound one. On the ground none: the fault's own signs show there.
    /// </summary>
    public static double EngineSmoke(bool airborne, bool failed, bool burning, double fireSize, double failedPerHour, double burningPerHour, double perFireSize)
    {
        if (!airborne) return 0;
        if (burning) return Math.Max(0, burningPerHour) + Math.Max(0, perFireSize) * Math.Max(0, fireSize);
        return failed ? Math.Max(0, failedPerHour) : 0;
    }

    /// <summary>
    /// How strongly wingtip vortices show (FX27), 0 to 1: in air at least <paramref name="fromHumidity"/> humid, rising to full in saturated air,
    /// while the aircraft is near the ground taking off or landing (low and slow, the wing working hardest), below <paramref name="belowMetres"/>.
    /// </summary>
    public static double Vortices(double humidity, double fromHumidity, bool nearGround, double heightMetres, double belowMetres)
    {
        if (!nearGround || heightMetres > belowMetres || fromHumidity >= 1 || humidity < fromHumidity) return 0;
        return Math.Clamp((humidity - fromHumidity) / (1 - fromHumidity), 0, 1);
    }

    /// <summary>The engines newly lit since the last look (FX26), as a range of indices: from <paramref name="litBefore"/> up to (not including)
    /// <paramref name="litNow"/>; none when fewer are lit than before.</summary>
    public static (int from, int to) NewlyLit(int litBefore, int litNow) => litNow > litBefore ? (Math.Max(0, litBefore), litNow) : (0, 0);
}

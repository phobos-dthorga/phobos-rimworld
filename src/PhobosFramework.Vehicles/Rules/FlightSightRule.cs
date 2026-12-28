namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// What a gun on an aircraft in the air can see and how high its shot starts (Framework 0.966.0; the owner's report of 29 Dec 2026: the C-27J's
/// side gun never fired). Vehicle Framework and Combat Extended both take a turret to stand on the ground, so a gunship circling 60 metres up
/// could not see over a wall, and its shells left at chest height and met one. From the air a target is in plain sight unless a roof covers it.
/// Never less than the ground's own answer: whatever could be seen or hit from the cell beneath still can. Game-free.
/// </summary>
public static class FlightSightRule
{
    /// <summary>Whether a target is seen: along the ground as ever, or from the air with nothing over it and no smoke round it.</summary>
    public static bool Sees(bool alongTheGround, bool airborne, bool roofed, bool obscured) => alongTheGround || airborne && !roofed && !obscured;

    /// <summary>How tall a wall stands under Combat Extended, cells.</summary>
    public const float WallHeight = 2f;
    /// <summary>The middle of a standing person, cells: where a shot is aimed [authored, near Combat Extended's own].</summary>
    public const float AimedAt = 0.8f;
    /// <summary>How far short of its target a shot from the air still clears a wall, cells [authored].</summary>
    public const float ClearsWallWithin = 2f;
    /// <summary>
    /// The most a shot starts at, cells [authored]: Combat Extended draws a shell north of its place by its height, so one from an aircraft's
    /// true 40 cells would be drawn most of the way across the screen.
    /// </summary>
    public const float MostHeight = 12f;

    /// <summary>
    /// The height a shot starts at, cells: high enough to come down over a wall two cells short of its target, never above the aircraft, never
    /// above what draws well, never below the gun's own figure. The gun's own figure too for a target beneath a roof: it was seen along the
    /// ground, and from above the roof would shield it.
    /// </summary>
    public static float ShotHeight(float gunHeight, float flightHeight, float distance, bool targetRoofed)
    {
        if (targetRoofed) return gunHeight;
        float clears = AimedAt + (WallHeight - AimedAt) * distance / ClearsWallWithin;
        return System.Math.Max(gunHeight, System.Math.Min(clears, System.Math.Min(flightHeight, MostHeight)));
    }

    /// <summary>
    /// How far off the nose something lies, degrees, -180 to 180: below nought to the left. Headings run clockwise from north, as the game's do.
    /// </summary>
    public static double OffNose(double heading, double dx, double dz)
    {
        double off = (System.Math.Atan2(dx, dz) * 180 / System.Math.PI - heading) % 360;
        return off > 180 ? off - 360 : off < -180 ? off + 360 : off;
    }
}

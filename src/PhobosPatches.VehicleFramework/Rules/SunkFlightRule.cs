namespace Phobos.VehicleFrameworkPatches.Rules;

/// <summary>
/// Whether a point on the world map lies beneath the ground, and how to put it back (Patches 0.66.2). Every real place on the globe is a
/// tile's centre or between two of them, so it stands at about its layer's radius from the planet's middle. A point well inside that was
/// never a real place: it came from mixing a real place with one not yet worked out, which reads as the planet's middle. Game-free.
/// </summary>
public static class SunkFlightRule
{
    /// <summary>
    /// The least share of its layer's radius a real place stands at [authored]: 0.98. A caravan drawn between two neighbouring tiles dips
    /// under the globe's curve by far less than a hundredth of the radius; an aircraft sunk by the fault is under by its whole share flown.
    /// </summary>
    public const double LeastShare = 0.98;

    /// <summary>Below this length a point has lost its direction too, and cannot be put back along it.</summary>
    public const double LeastLength = 0.0001;

    /// <summary>Whether a point this far from the middle (squared) is beneath ground whose radius (squared) is given. Never with no radius.</summary>
    public static bool Sunk(double sqrLength, double sqrRadius) => sqrRadius > 0.0 && sqrLength < sqrRadius * LeastShare * LeastShare;

    /// <summary>
    /// What to multiply a sunk point by to stand it on the ground again, along its own direction; 0 where the direction is lost, and the
    /// caller must use a known place instead.
    /// </summary>
    public static double Lift(double length, double radius) => length < LeastLength || radius <= 0.0 ? 0.0 : radius / length;
}

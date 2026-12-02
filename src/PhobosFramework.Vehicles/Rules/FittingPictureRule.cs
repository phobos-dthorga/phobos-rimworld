namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Where a fitting's picture sits on a vehicle (Framework 0.418.0; the shared rule that an upgrade and the picture agree). Game-free. A place is given in cells
/// from the vehicle's middle as it faces north: to its right, and toward its front.
/// </summary>
public static class FittingPictureRule
{
    /// <summary>How far from the middle the picture sits where nobody has placed it, as a share of the vehicle's length.</summary>
    public const float DefaultShare = 0.26f;

    /// <summary>The place turned with the vehicle: 0 north, 1 east, 2 south, 3 west, in cells to the right and up the screen.</summary>
    public static (float X, float Z) Turned(float right, float front, int facing) => facing switch
    {
        1 => (front, -right),
        2 => (-right, -front),
        3 => (-front, right),
        _ => (right, front),
    };

    /// <summary>The place on a vehicle nobody has placed it on, on its middle line: behind the middle on one with a gun on top, whose turret stands there or
    /// ahead of it, and ahead of it on any other, where the cab roof is.</summary>
    public static float DefaultFront(int lengthCells, bool hasTurret) => (hasTurret ? -1f : 1f) * lengthCells * DefaultShare;
}

using System.Collections.Generic;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>
/// How much larger a boat is drawn while the water lifts her off a dock's floor (Framework 0.1052.0; DL26 of docs/development/boats-and-submarines/dock-looks.md): set each
/// frame by her dock's look and read by <see cref="FlightLook"/>, which grows whatever Vehicle Framework draws of her about her centre. Empty at every other time, and
/// never saved. Main thread only.
/// </summary>
static class HullLift
{
    static readonly Dictionary<VehiclePawn, float> grown = new();

    /// <summary>Her size against her own, 1 for every boat that is not lifting.</summary>
    public static float Of(VehiclePawn hull) => grown.Count > 0 && grown.TryGetValue(hull, out float size) ? size : 1f;

    public static void Set(VehiclePawn hull, float size)
    {
        if (size <= 1f || !hull.Spawned) grown.Remove(hull);
        else grown[hull] = size;
    }

    public static void Drop(VehiclePawn hull) => grown.Remove(hull);
}

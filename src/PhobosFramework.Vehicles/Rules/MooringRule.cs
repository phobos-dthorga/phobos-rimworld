using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Whether a berth holds a hull. Never saved.</summary>
public enum MooringFit
{
    /// <summary>She fits the berth: she is moored while she lies in it.</summary>
    Holds,
    /// <summary>Longer than the berth.</summary>
    TooLong,
    /// <summary>As long as it takes, but wider.</summary>
    TooWide,
}

/// <summary>
/// Mooring a boat at a post (working boats, WB16 and WB46; docs/development/working-boats.md). Game-free. A hull is moored while she lies, stopped, on some cell of a
/// berth that holds her: tied up anywhere along it, as a boat is on a real jetty, not parked on its exact cells. A berth holds a hull no longer and no wider than its
/// own figures, read whichever way round she lies.
/// </summary>
public static class MooringRule
{
    /// <summary>A hull's length and beam in cells from her two sides: the longer is her length.</summary>
    public static (int length, int beam) Hull(int sizeX, int sizeZ) => (Math.Max(sizeX, sizeZ), Math.Min(sizeX, sizeZ));

    /// <summary>Whether a berth of this length and beam holds the hull; a longer hull is named before a wider one.</summary>
    public static MooringFit Fit(int hullLength, int hullBeam, int berthLength, int berthBeam)
    {
        if (hullLength > berthLength) return MooringFit.TooLong;
        return hullBeam > berthBeam ? MooringFit.TooWide : MooringFit.Holds;
    }

    /// <summary>Whether she is moored: stopped, lying on the berth, and held by it.</summary>
    public static bool Moored(bool stopped, bool onBerth, MooringFit fit) => stopped && onBerth && fit == MooringFit.Holds;
}

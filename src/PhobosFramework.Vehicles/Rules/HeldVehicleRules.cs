namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// When a vehicle's pictures are shown (Framework 0.898.1; docs/development/vehicle-low-loader.md, LL17): on the map, or carried and drawn by
/// what carries it. The one answer for every comp that lays pictures over a body, so a carried machine is never drawn as its bare tracks.
/// </summary>
public static class CarriedRule
{
    /// <summary>Whether a vehicle's pictures are due now.</summary>
    /// <param name="onMap">It stands on a map.</param>
    /// <param name="drawnByCarrier">What carries it is drawing it at this moment.</param>
    public static bool Shown(bool onMap, bool drawnByCarrier) => onMap || drawnByCarrier;

    /// <summary>Whether its pictures must be laid now: only for a carried vehicle, once a carry, since leaving the map took them off.</summary>
    public static bool LayNow(bool onMap, bool drawnByCarrier, bool laid) => !onMap && drawnByCarrier && !laid;
}

/// <summary>
/// People inside a vehicle that another one tows, slings or carries (Framework 0.898.1; docs/development/vehicle-low-loader.md, LL18; the
/// owner's answer of 24 Dec 2026, <c>ll-riders</c>: they are part of the convoy, and get down after about five hours standing).
/// </summary>
public static class HeldRiderRule
{
    /// <summary>How long they have waited: counted only while the carrier stands still on a map's ground, and from nothing again whenever it
    /// moves, flies or leaves.</summary>
    public static int Idle(int idle, int elapsed, bool onMap, bool standing) => onMap && standing ? System.Math.Max(0, idle) + System.Math.Max(0, elapsed) : 0;

    /// <summary>Whether they get down by themselves now.</summary>
    /// <param name="limit">Vehicle Framework's own wait before an idle crew gets down, in ticks.</param>
    public static bool GetDown(int idle, int limit) => limit > 0 && idle >= limit;

    /// <summary>Whether a convoy goes on after a death: while somebody who owns it is left, in a vehicle of its own or in one it tows or carries.</summary>
    public static bool ConvoyGoesOn(bool ownerInItsVehicles, bool ownerInHeldVehicles) => ownerInItsVehicles || ownerInHeldVehicles;

    /// <summary>Whether somebody has to come forward out of a towed or carried vehicle, nobody being left in the convoy's own.</summary>
    public static bool ComeForward(bool ownerInItsVehicles, bool ownerInHeldVehicles) => !ownerInItsVehicles && ownerInHeldVehicles;
}

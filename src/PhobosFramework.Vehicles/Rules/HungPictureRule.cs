using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Where the pictures of what hangs at one station of an aircraft sit (Framework 0.1003.0; docs/development/vehicle-f35b-stores.md, JW1, JW13). Game-free.
/// Places are in cells from the aircraft's middle as it faces north: to its right, and toward its nose.
/// </summary>
public static class HungPictureRule
{
    /// <summary>The most pictures one station shows: a rack holds more, but the rest hang beneath those (authored).</summary>
    public const int MostSideBySide = 4;

    /// <summary>One place for each picture of a rack: side by side, evenly about the station.</summary>
    /// <param name="count">How many hang there.</param>
    /// <param name="width">How far apart they hang, cells: how wide one is, where the station says nothing.</param>
    public static List<(float Right, float Front)> Places(float aside, float along, int count, float width)
    {
        int shown = Math.Max(0, Math.Min(MostSideBySide, count));
        var places = new List<(float Right, float Front)>(shown);
        for (int i = 0; i < shown; i++) places.Add((aside + (i - (shown - 1) / 2f) * width, along));
        return places;
    }

    /// <summary>Whether what hangs there can be seen from above at all. What lies in a bay cannot: the aircraft is over it, its doors open or shut.</summary>
    public static bool Seen(bool outside, int count) => outside && count > 0;
}

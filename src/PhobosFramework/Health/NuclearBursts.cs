using System;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// A nuclear burst on a map, told to whoever listens (Framework 0.526.0; docs/development/nuclear-pulse-and-radio.md, PU1; the owner's cards of
/// 7 Dec 2026). Every nuclear burst on a map already passes through <see cref="RadiationBursts.Burst"/>, which tells it here first, whether or
/// not the radiation setting is on: a burst's pulse does not wait on the dose. D'thorga Radio Framework listens, to knock radios off the air for
/// a while; Framework keeps nothing. A burst with no map (a strategic warhead landing on the world) is told through
/// <see cref="SkyBlackouts"/> instead, when it is large enough.
/// </summary>
public static class NuclearBursts
{
    /// <summary>A nuclear burst on <c>map</c> at <c>centre</c>; the string names its weapon, for the log.</summary>
    public static event Action<Map, IntVec3, string>? Happened;

    /// <summary>Tells a burst. Never throws: a listener's fault is logged, and the blast carries on.</summary>
    public static void Tell(Map? map, IntVec3 centre, string source)
    {
        if (map == null || Happened == null) return;
        try
        {
            Happened(map, centre, source);
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("A nuclear burst's pulse (" + source + ") failed; its blast carries on. " + error);
        }
    }
}

using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>
/// Whether a place can hear the navigation signal that satellites send: what a satellite-guided bomb finds its spot by (Framework 0.919.0;
/// docs/development/aircraft-attack-runs.md, AR24). Until something takes it away it is there everywhere, as other people's satellites send it.
/// <b>What takes it away registers here once, at start-up</b> (a jammer over a map; one day, a sky with no such satellites left).
/// </summary>
public static class NavigationSignal
{
    static readonly List<Func<Map, bool>> losses = new();

    /// <summary>A dev action's switch, for trying things without the signal. Not saved.</summary>
    public static bool CutForTesting;

    /// <summary>Registers something that may take the signal away: called with a map, it answers whether it is gone there now. Asked up to four
    /// times a second while a satellite-guided bomb is falling, so answer from what is already worked out.</summary>
    public static void RegisterLoss(Func<Map, bool> gone)
    {
        if (gone != null && !losses.Contains(gone)) losses.Add(gone);
    }

    /// <summary>Whether the signal is heard on this map now.</summary>
    public static bool On(Map map)
    {
        if (CutForTesting) return false;
        for (int i = 0; i < losses.Count; i++)
        {
            if (losses[i](map)) return false;
        }
        return true;
    }
}

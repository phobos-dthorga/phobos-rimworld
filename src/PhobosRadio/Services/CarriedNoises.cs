using System;
using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Radio noise made by something that is no building and may move (Radio 0.564.0; docs/development/electronic-warfare.md, EW25): who makes it, where,
/// how loud at one metre in 12.5 kHz at the noise rules' reference frequency, and whether it is on the move.
/// </summary>
public readonly record struct CarriedNoise(Thing Source, IntVec3 Cell, double DbmAt1m, NoiseKind Kind, bool Moving);

/// <summary>
/// Where the radio's core learns of such noise, without knowing what a vehicle is: the Vehicle Framework tie-in registers running petrol engines, and
/// another mod may register its own. A source is asked once for each noise snapshot (<see cref="NoiseService.Snapshot"/>), so it must be cheap; one
/// that throws is dropped, and said so once.
/// </summary>
public static class CarriedNoises
{
    static readonly List<Action<Map, List<CarriedNoise>>> sources = new();

    public static void Register(Action<Map, List<CarriedNoise>> source) => sources.Add(source);

    internal static void Collect(Map map, List<CarriedNoise> into)
    {
        for (int i = sources.Count - 1; i >= 0; i--)
        {
            try
            {
                sources[i](map, into);
            }
            catch (Exception error)
            {
                sources.RemoveAt(i);
                RadioMod.Logger.Error("a source of carried radio noise failed, so it is left out until the game restarts: " + error);
            }
        }
    }
}

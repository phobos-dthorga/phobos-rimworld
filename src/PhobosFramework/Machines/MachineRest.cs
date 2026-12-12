using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A machine at rest (performance U1: Framework 0.625.0 for vehicles; lifted into the core in 0.628.0 so buildings share it; docs/development/
/// performance-savings.md). Most machines stand idle most of the time, and their model's look changes nothing. One whose last full look found
/// it at rest skips up to <see cref="MaxRestLooks"/> looks while nothing it stands in changes; the integrator then catches the hours up in one
/// go, exactly for its flows, which change nothing worth a look while it rests. Each side says what "at rest" is for it (a vehicle: engine
/// off, not moving; a building: nobody at work at it); this keeps what the rest is measured against.
/// </summary>
public sealed class MachineRest
{
    /// <summary>The most looks in a row a resting machine skips (agent default): it is looked at fully at least once every 1,000 ticks.</summary>
    public const int MaxRestLooks = 3;
    /// <summary>How far a reading may drift in an hour, as a share of its range, and the machine still rest (agent default): a battery losing
    /// a few per cent a month rests; a radiator cooling, a battery charging, anything a person would watch, does not.</summary>
    public const double DriftPerHour = 1e-3;
    /// <summary>How far the air may change, in degrees, before a resting machine is looked at again (agent default).</summary>
    public const float AmbientChange = 0.5f;

    bool atRest;
    int skips;
    Map? map;
    IntVec3 cell;
    int hour;
    float ambient;
    float fuel;

    /// <summary>Whether the last full look found it at rest.</summary>
    public bool AtRest => atRest;

    /// <summary>
    /// Whether this look may be skipped: the last full look found it at rest, the side says it is still (<paramref name="still"/>), and
    /// nothing it stands in has changed since: the same map, cell and hour, the same fuel, the air within <see cref="AmbientChange"/>.
    /// Costs a few comparisons.
    /// </summary>
    public bool MaySkip(Thing thing, bool still, float ambientNow, float fuelNow)
    {
        bool rests = atRest && skips < MaxRestLooks && still && thing.Spawned && thing.Map == map && thing.Position == cell
            && GenLocalDate.HourOfDay(thing) == hour && fuelNow == fuel && Mathf.Abs(ambientNow - ambient) < AmbientChange;
        if (!rests)
        {
            skips = 0;
            return false;
        }
        skips++;
        return true;
    }

    /// <summary>
    /// After a full look: whether it rests (the side's own word, <paramref name="sideRests"/>, and every reading steady with no stage at work),
    /// and what it rests in.
    /// </summary>
    public void Settle<TState>(bool sideRests, IReadOnlyList<TState> states, double hours, Thing thing, float ambientNow, float fuelNow)
        where TState : MachineSystemState
    {
        bool rests = sideRests && thing.Spawned;
        for (int s = 0; s < states.Count; s++)
        {
            MachineSystemState state = states[s];
            int count = state.values.Length;
            if (state.lastLook == null || state.lastLook.Length != count)
            {
                state.lastLook = new double[count];
                rests = false;
            }
            for (int q = 0; q < count; q++)
            {
                if (rests && (state.CurrentStage(q) is { effects.Count: > 0 } || !Steady(state, q, hours))) rests = false;
                state.lastLook[q] = state.values[q];
            }
        }
        atRest = rests;
        if (!rests) return;
        map = thing.Map;
        cell = thing.Position;
        hour = GenLocalDate.HourOfDay(thing);
        ambient = ambientNow;
        fuel = fuelNow;
    }

    static bool Steady(MachineSystemState state, int q, double hours)
    {
        double range = state.max[q] - state.min[q];
        if (range <= 0 || hours <= 0) return true;
        return System.Math.Abs(state.values[q] - state.lastLook![q]) / range <= DriftPerHour * hours;
    }

    /// <summary>Something changed the machine from outside its look (a quantity set, a fitting, an event): it is looked at fully next time.</summary>
    public void Break() => atRest = false;
}

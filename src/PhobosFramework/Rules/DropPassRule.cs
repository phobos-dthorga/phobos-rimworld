using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Loads of one kind let go one after another on a pass: how many, and where along the line the first and the last leave, cells from
/// the release point (behind it where negative).</summary>
public readonly record struct DropStick(ParachuteLoad Kind, int Count, double First, double Last)
{
    public double Middle => (First + Last) / 2;
}

/// <summary>
/// A drop pass ordered on the placer (AR42; docs/development/aircraft-attack-runs.md): people leave first, then cargo bundles, then vehicles,
/// each kind evenly spaced at her speed, and the whole is moved along the line so that the middle of the main kind leaves over the release
/// point. The preview draws these sticks and the aircraft lets go by them. Game-free and tested.
/// </summary>
public static class DropPassRule
{
    /// <summary>The straight she flies on the line before the first load leaves, cells (authored).</summary>
    public const double LeadInCells = 10;

    /// <summary>How far past where the last load should have left she still lets go what is late, cells (authored).</summary>
    public const double LateCells = 30;

    /// <summary>The sticks of a pass, in the order they leave. The main kind is the first there is of people, bundles and vehicles.</summary>
    public static List<DropStick> Sticks(int people, double secondsPerPerson, int bundles, double secondsPerBundle, int vehicles, double secondsPerVehicle, double speed)
    {
        var sticks = new List<DropStick>();
        double at = 0;
        void Add(ParachuteLoad kind, int count, double seconds)
        {
            if (count <= 0) return;
            double last = at + (count - 1) * Math.Max(0, seconds) * Math.Max(0, speed);
            sticks.Add(new DropStick(kind, count, at, last));
            at = last;
        }
        Add(ParachuteLoad.Person, people, secondsPerPerson);
        Add(ParachuteLoad.Bundle, bundles, secondsPerBundle);
        Add(ParachuteLoad.Vehicle, vehicles, secondsPerVehicle);
        if (sticks.Count == 0) return sticks;
        double middle = sticks[0].Middle;
        for (int i = 0; i < sticks.Count; i++) sticks[i] = sticks[i] with { First = sticks[i].First - middle, Last = sticks[i].Last - middle };
        return sticks;
    }

    /// <summary>
    /// Where she must be on the line, and straight, for her lead-in to end as the first load leaves her ramp, which is so many cells behind
    /// her middle.
    /// </summary>
    public static FlightPose JoinPoint(FlightPose release, double firstLeaves, double rampBehind) => release.Ahead(firstLeaves + rampBehind - LeadInCells);

    /// <summary>How far her ramp is along the line from the release point, when she is so far along her way.</summary>
    public static double RampAlong(RunPath path, double along, double firstLeaves) => along - path.Length - LeadInCells + firstLeaves;
}

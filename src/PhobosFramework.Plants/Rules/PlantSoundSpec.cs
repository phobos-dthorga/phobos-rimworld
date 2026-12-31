using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

// What a plant sounds like, as plain data (Framework 0.435.0; docs/development/building-systems.md, "What a machine sounds like"): which sounds go on while it works, and which
// moments have one.

public enum PlantSoundKind
{
    /// <summary>It goes on while any of its devices works, louder the harder they do.</summary>
    Works,
    /// <summary>Once every so many hours of full work of its devices.</summary>
    NowAndThen,
    /// <summary>When one of its devices begins to work: a relief valve that opens.</summary>
    Begins,
    /// <summary>Each time its vessel has come to hold so much more or less.</summary>
    Fills,
    /// <summary>When the machine cuts out: the electricity fails while it works, or a reading comes to its worst stage.</summary>
    Trips,
    /// <summary>When somebody lets out what it holds.</summary>
    LetOut,
}

public class PlantSoundSpec
{
    public PlantSoundKind kind;
    /// <summary>The devices it goes by.</summary>
    public List<string> devices = new();
    /// <summary>The vessel it goes by.</summary>
    public string vessel = "";
    /// <summary>Now and then: the hours of full work from one to the next.</summary>
    public double everyHours = 1;
    /// <summary>Fills: the share of the vessel from one to the next.</summary>
    public double step = 0.1;
    /// <summary>A moment that comes again within this many hours is not sounded again.</summary>
    public double restHours = 1;

    bool ByDevices => kind is PlantSoundKind.Works or PlantSoundKind.NowAndThen or PlantSoundKind.Begins;

    /// <summary>What is wrong with it, in words for whoever wrote it.</summary>
    public IEnumerable<string> Problems(PlantSpec plant)
    {
        string who = "the sound for " + kind;
        if (ByDevices != devices.Count > 0) yield return who + (ByDevices ? " names no device" : " names devices it does not go by");
        foreach (string device in devices)
        {
            if (plant.DevicesAt(device).Count == 0) yield return who + " goes by " + device + ", which is no device of the plant";
        }
        if (kind == PlantSoundKind.Fills != (vessel != "")) yield return who + (vessel == "" ? " names no vessel" : " names a vessel it does not go by");
        if (vessel != "" && plant.Vessel(vessel) < 0) yield return who + " goes by " + vessel + ", which is no vessel of the plant";
        if (everyHours <= 0 || step <= 0 || restHours < 0) yield return who + " has a time or a share that is not one";
    }
}

/// <summary>
/// Which of a plant's sounds are to be heard, from what it has done since it was last looked at. Nothing of it is saved: a plant just loaded begins no moment that had
/// already begun.
/// </summary>
public sealed class PlantSoundRun
{
    /// <summary>The least work that is heard at all: pumps idling on what trickles in make no sound.</summary>
    const double Least = 0.01;
    const double Unknown = double.NaN;

    readonly PlantRun run;
    readonly IReadOnlyList<PlantSoundSpec> specs;
    /// <summary>For each sound: the work done towards the next, what its device did or its vessel held when last looked at or sounded, and the hours since it sounded.</summary>
    readonly double[] done, was, since;
    readonly int[][] devices;

    /// <param name="start">0 to 1: how far a sound that comes now and then is on its way, so that two machines alike do not sound as one.</param>
    public PlantSoundRun(PlantRun run, IReadOnlyList<PlantSoundSpec> specs, double start)
    {
        this.run = run;
        this.specs = specs;
        done = new double[specs.Count];
        was = new double[specs.Count];
        since = new double[specs.Count];
        devices = new int[specs.Count][];
        for (int i = 0; i < specs.Count; i++)
        {
            done[i] = start;
            was[i] = Unknown;
            since[i] = double.PositiveInfinity;
            devices[i] = specs[i].devices.SelectMany(run.Spec.DevicesAt).ToArray();
        }
    }

    /// <summary>How hard what a sound goes by works now, 0 to 1. A valve is open as far as it can be, so a worn seal's leak grows with the wear.</summary>
    public double Work(int sound)
    {
        double most = 0;
        foreach (int device in devices[sound])
        {
            ProcessDevice d = run.Plant.Devices[device];
            most = Math.Max(most, run.Duty(device) * (d.Kind == ProcessDeviceKind.Valve ? Math.Clamp(d.Working, 0, 1) : 1));
        }
        return most < Least ? 0 : most;
    }

    /// <summary>Whether any of its devices that need electricity was at work when last looked at.</summary>
    public bool PoweredWork()
    {
        for (int i = 0; i < run.Plant.Devices.Count; i++)
        {
            if (PlantRun.NeedsPower(run.Spec.devices[i]) && run.Duty(i) >= Least) return true;
        }
        return false;
    }

    /// <summary>Whether what a sound goes by stops with the electricity.</summary>
    public bool StopsWithPower(int sound)
    {
        foreach (int device in devices[sound])
        {
            if (!PlantRun.NeedsPower(run.Spec.devices[device])) return false;
        }
        return devices[sound].Length > 0;
    }

    /// <summary>The moments to sound after the plant has gone on for some hours, added to the list.</summary>
    public void Look(double hours, List<int> sounded)
    {
        for (int i = 0; i < specs.Count; i++)
        {
            since[i] += hours;
            PlantSoundSpec spec = specs[i];
            switch (spec.kind)
            {
                case PlantSoundKind.NowAndThen:
                    done[i] += Work(i) * hours / spec.everyHours;
                    if (done[i] < 1) break;
                    done[i] %= 1;
                    sounded.Add(i);
                    break;
                case PlantSoundKind.Begins:
                    double work = Work(i);
                    if (was[i] == 0 && work > 0 && Rested(i)) sounded.Add(i);
                    was[i] = work;
                    break;
                case PlantSoundKind.Fills:
                    double full = PlantReading.Full(run.VesselOf(spec.vessel));
                    if (double.IsNaN(was[i])) was[i] = full;
                    if (Math.Abs(full - was[i]) < spec.step) break;
                    was[i] = full;
                    if (Rested(i)) sounded.Add(i);
                    break;
            }
        }
    }

    /// <summary>The sounds of a moment the machine itself does not see coming, added to the list: it trips, or is let out.</summary>
    public void Moment(PlantSoundKind kind, List<int> sounded)
    {
        for (int i = 0; i < specs.Count; i++)
        {
            if (specs[i].kind == kind && Rested(i)) sounded.Add(i);
            // Emptied at a stroke: that is the sound of it, and the vessel's own does not follow.
            if (kind == PlantSoundKind.LetOut && specs[i].kind == PlantSoundKind.Fills) was[i] = Unknown;
        }
    }

    bool Rested(int sound)
    {
        if (since[sound] < specs[sound].restHours) return false;
        since[sound] = 0;
        return true;
    }
}

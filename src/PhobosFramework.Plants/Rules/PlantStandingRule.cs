using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a plant is doing or what stops it, and the store that is about, by its place; -1 for none.</summary>
public readonly record struct PlantStanding(PlantCause Cause, int Vessel = -1);

/// <summary>
/// Whether a plant works, and if not, why (Framework 0.1025.0; docs/development/machines-and-chemistry/running-a-works.md, HM330 and HM338). It works while
/// something comes into a store it makes into; a fire kept in, or a bed kept hot with nothing to feed it, makes nothing and is no work. Game-free.
/// </summary>
public static class PlantStandingRule
{
    /// <summary>A store this near full, or this near empty, as a share of its room, is full or empty.</summary>
    const double FullShare = 0.99, EmptyShare = 0.005;
    /// <summary>Less than this many kilograms an hour is nothing made.</summary>
    const double LeastMade = 1e-4;
    /// <summary>Less than this many kilowatts is no heat given.</summary>
    const double LeastHeat = 1e-3;

    /// <summary>The stores a plant's own devices make into, and those they draw from, each once.</summary>
    public static (int[] products, int[] feeds) StoresOf(PlantSpec spec)
    {
        var products = new List<int>();
        var feeds = new List<int>();
        void Note(List<int> into, string vessel)
        {
            int at = vessel == "" || vessel == PlantSpec.OpenAir ? -1 : spec.Vessel(vessel);
            if (at >= 0 && spec.vessels[at].store && !into.Contains(at) && !(into == products && spec.vessels[at].circulates)) into.Add(at);
        }
        foreach (DeviceSpec device in spec.devices)
        {
            // A wall or a valve on a store is no making: it lets heat or a full store's gas go.
            if (device.kind is ProcessDeviceKind.Wall) continue;
            Note(feeds, device.feed);
            Note(feeds, device.kind is ProcessDeviceKind.Valve ? "" : device.from);
            Note(products, device.to);
            foreach (OutletSpec outlet in device.outlets) Note(products, outlet.vessel);
        }
        return (products.ToArray(), feeds.ToArray());
    }

    /// <summary>
    /// How a plant stands now, after it was worked out for <paramref name="hours"/>.
    /// </summary>
    /// <param name="powered">It has its electricity, or needs none.</param>
    /// <param name="stopped">A stage of its readings or a hard hit stops it.</param>
    public static PlantStanding Of(PlantRun run, double hours, bool powered, bool stopped)
    {
        if (run.Plant.Devices.Count == 0) return new PlantStanding(PlantCause.None);
        if (run.Stopped) return new PlantStanding(PlantCause.Turnaround);
        // A plant that makes only heat works while its main gives some: a fire kept in with nobody asking is no work (HM117). A turbine works while it makes
        // electricity, and a cooling tower while it takes heat (HM123, HM128).
        int heat = run.HeatProduct, turbine = run.Turbine, sheds = run.Sheds;
        if (turbine >= 0 ? run.Electricity > LeastHeat : sheds >= 0 ? run.HeatTaken > LeastHeat * hours : heat >= 0 ? run.HeatGiven > LeastHeat * hours : run.Made > LeastMade * hours) return new PlantStanding(PlantCause.Working);
        if (stopped) return new PlantStanding(PlantCause.Broken);
        if (run.EasedOff) return new PlantStanding(powered ? PlantCause.SparesBatteries : PlantCause.NoPower);
        if (run.ShutOff) return new PlantStanding(PlantCause.SwitchedOff);
        if (!powered) return new PlantStanding(PlantCause.NoPower);
        if (run.Batch is { } batch)
        {
            // Its arc waits for power to spare (HM306).
            if (run is { WantsArc: true, Struck: false }) return new PlantStanding(PlantCause.NoPower);
            // A batch under way works through all its steps, though only the last gives anything.
            if (batch is { Now: not null, Waiting: null }) return new PlantStanding(PlantCause.Working);
            if (batch.Waiting is { } need)
            {
                string vessel = run.Spec.readings[run.Spec.Reading(need.reading)].vessel;
                int at = vessel == "" ? -1 : run.Spec.Vessel(vessel);
                // Too much of something, and no store it makes into: what a batch made lies in its own vessel until somebody takes it (Framework 0.1069.0).
                return new PlantStanding(Array.IndexOf(run.Products, at) >= 0 || double.IsNaN(need.atLeast) ? PlantCause.Full : PlantCause.NoFeed, at);
            }
            if (run.NoMoreBatches) return new PlantStanding(PlantCause.SwitchedOff);
            if (batch.WaitsToBegin) return new PlantStanding(PlantCause.Hands);
        }
        if (run.Uncalled) return new PlantStanding(PlantCause.NotCalled);
        if (run.WantsLighting()) return new PlantStanding(PlantCause.Hands);
        foreach (int product in run.Products)
        {
            // A store that stops its own works a little short of its brim is as full as it gets.
            double enough = StopsSomething(run, product) ? ProcessPlant.FullEnough : FullShare;
            if (PlantReading.Full(run.Plant.Vessels[product]) >= enough) return new PlantStanding(PlantCause.Full, product);
        }
        foreach (int feed in run.Feeds)
        {
            if (Drawn(run, feed) && Bare(run.Plant.Vessels[feed]) && !OthersBurn(run, feed)) return new PlantStanding(PlantCause.NoFeed, feed);
        }
        for (int p = 0; p < run.Health.Length; p++)
        {
            if (run.HealthOf(p) <= 0) return new PlantStanding(PlantCause.Broken);
        }
        if (sheds >= 0) return new PlantStanding(PlantCause.NoHeat);
        if (turbine >= 0) return new PlantStanding(WhyStill(run, run.Plant.Devices[turbine]));
        return new PlantStanding(heat >= 0 && Rests(run, heat) ? PlantCause.NoTakers : PlantCause.Warming);
    }

    /// <summary>Whether a device of the plant stops once this store is as good as full.</summary>
    static bool StopsSomething(PlantRun run, int store)
    {
        foreach (ProcessDevice device in run.Plant.Devices)
        {
            if (device.StopsFull == store) return true;
        }
        return false;
    }

    /// <summary>Why a sound turbine that is switched on makes nothing: what it leaves its heat in is full of it, or its steam is not hot enough yet, or none comes.</summary>
    static PlantCause WhyStill(PlantRun run, ProcessDevice turbine)
    {
        if (run.Plant.Vessels[turbine.To].Kelvin >= turbine.SetKelvin - 1) return PlantCause.NoTakers;
        return run.HeatTaken > 0 ? PlantCause.Warming : PlantCause.NoHeat;
    }

    /// <summary>Whether a main nobody asks is as hot as its fire keeps it meanwhile: hot enough to give, or banked.</summary>
    static bool Rests(PlantRun run, int main)
    {
        ProcessDevice device = run.Plant.Devices[main];
        double kelvin = run.Plant.Vessels[device.From].Kelvin;
        if (HeatMainRule.Ready(kelvin, device)) return true;
        if (device.Wanted) return false;
        foreach (ProcessDevice fire in run.Plant.Devices)
        {
            if (fire.Kind == ProcessDeviceKind.Burner && fire.Follows == main && fire.Working > 0 && fire.Rating > 0 && kelvin >= fire.RestBelow - ProcessDevice.WatchBand) return true;
        }
        return false;
    }

    /// <summary>Whether a store is only fuel, and another fire of the plant is in with fuel of its own.</summary>
    static bool OthersBurn(PlantRun run, int store)
    {
        bool others = false;
        foreach (ProcessDevice device in run.Plant.Devices)
        {
            if ((device.From == store || device.Feed == store) && device.Kind != ProcessDeviceKind.Burner) return false;
            others |= device is { Kind: ProcessDeviceKind.Burner, Lit: true, Working: > 0, Rating: > 0 } && device.From != store && !Bare(run.Plant.Vessels[device.From]);
        }
        return others;
    }

    /// <summary>Whether some device that is there and not switched off draws on a store: the lime kiln's oil burner draws on nothing until it is fitted.</summary>
    static bool Drawn(PlantRun run, int store)
    {
        foreach (ProcessDevice device in run.Plant.Devices)
        {
            if ((device.From == store || device.Feed == store) && device.Working > 0 && device.Rating > 0 && device.Kind is not (ProcessDeviceKind.Wall or ProcessDeviceKind.Valve)) return true;
        }
        return false;
    }

    static bool Bare(ProcessVessel store) => store.AllMoles() <= (double.IsInfinity(store.Room) ? 0 : store.Room) * EmptyShare;
}

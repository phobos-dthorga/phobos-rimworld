using System;

namespace Phobos.Framework.Rules;

/// <summary>Reads a plant as its gauges would (<see cref="ReadingSpec"/>): every figure comes from the plant itself, none is kept beside it. Game-free.</summary>
public static class PlantReading
{
    const double Day = 24, Nothing = 1e-9;

    public static double Read(PlantRun run, ReadingSpec reading)
    {
        ProcessPlant plant = run.Plant;
        ProcessVessel? vessel = reading.vessel == "" ? null : run.VesselOf(reading.vessel);
        int device = reading.device == "" ? -1 : run.Spec.Device(reading.device), substance = reading.substance == "" ? -1 : run.SubstanceOf(reading.substance);
        int reaction = reading.reaction == "" ? -1 : run.Spec.reactions.IndexOf(reading.reaction);
        switch (reading.kind)
        {
            case PlantReadingKind.Celsius:
                return vessel!.Kelvin - PlantSpec.ZeroCelsius;
            case PlantReadingKind.Bar:
                return vessel!.Bar();
            case PlantReadingKind.Kilograms:
                return Kilograms(vessel!, substance);
            case PlantReadingKind.Full:
                return 100 * Full(vessel!);
            case PlantReadingKind.GasShare:
                return 100 * vessel!.GasShare(substance);
            case PlantReadingKind.MostGasShare:
                return 100 * MostGasShare(plant.Reactions[reaction], vessel!, substance);
            case PlantReadingKind.MassShare:
                double all = Condensed(vessel!);
                return all <= Nothing ? 0 : 100 * Kilograms(vessel!, substance) / all;
            case PlantReadingKind.Converted:
                double made = vessel!.Moles[run.SubstanceOf(reading.second)], both = made + vessel.Moles[substance];
                return both <= Nothing ? 0 : 100 * made / both;
            case PlantReadingKind.FlowPerDay:
                return FlowPerDay(run, device, substance);
            case PlantReadingKind.MadePerDay:
                return Day * plant.Speeds[run.Spec.Vessel(reading.vessel), reaction] * plant.Substances[substance].Kilograms(Count(plant.Reactions[reaction], substance));
            case PlantReadingKind.Kilowatts:
                if (device < 0) return plant.Kilowatts();
                ProcessDevice read = plant.Devices[device];
                return read.Kind switch
                {
                    ProcessDeviceKind.Main => Math.Abs(read.MainKilowatts),
                    ProcessDeviceKind.Turbine => read.MadeKilowatts,
                    _ => read.Kilowatts,
                };
            case PlantReadingKind.KilowattHoursPerKilogram:
                double perHour = FlowPerDay(run, device, substance) / Day;
                return perHour <= Nothing ? 0 : plant.Devices[device].Kilowatts / perHour;
            case PlantReadingKind.HoldsBar:
                return Math.Exp(plant.Reactions[reaction].LogEquilibrium(vessel!.Kelvin));
            case PlantReadingKind.HeatKept:
                double given = 0, kept = 0;
                // Without a burner of its own it reads every fire of the plant: of several fuels one burns.
                for (int d = 0; d < plant.Devices.Count; d++)
                {
                    if (plant.Devices[d].Kind != ProcessDeviceKind.Burner || (device >= 0 && d != device)) continue;
                    given += BurnedKilowatts(plant, plant.Devices[d]);
                    kept += plant.Devices[d].HeatKilowatts;
                }
                return given <= Nothing ? 0 : 100 * Math.Clamp(kept / given, 0, 1);
            case PlantReadingKind.Turned:
                NuclearStep step = plant.Reactions[reaction].Nuclear!;
                return 100 * Math.Min(1, step.Turned(vessel!) / step.Turns);
            case PlantReadingKind.Step:
                return run.Batch?.AtOfAll ?? 0;
            case PlantReadingKind.Fouled:
                return 100 * FoulingRule.Dirt(run.Runs);
            case PlantReadingKind.Neutrons:
                return 100 * run.Neutrons / run.Spec.devices[device].rating;
            case PlantReadingKind.Activity:
                return 100 * vessel!.CatalystActivity;
            case PlantReadingKind.Washing:
                return run.Batch?.NeedsWash == true ? 100 : 0;
            default:
                return 0;
        }
    }

    /// <summary>The kilowatts of fuel a burner burned over the last step.</summary>
    public static double BurnedKilowatts(ProcessPlant plant, ProcessDevice burner) =>
        burner.Flow * -plant.Reactions[burner.Reaction].Heat(Substance.Standard) / 1000 / ProcessPlant.KilojoulesPerKilowattHour;

    /// <summary>How full it is: a store of its room, any other of solids and liquids.</summary>
    public static double Full(ProcessVessel vessel)
    {
        if (vessel.Store) return double.IsInfinity(vessel.Room) ? 0 : vessel.AllMoles() / vessel.Room;
        return Math.Min(1, vessel.Filled());
    }

    /// <summary>The kilograms of one thing in a vessel, or of everything.</summary>
    public static double Kilograms(ProcessVessel vessel, int substance)
    {
        if (substance >= 0) return vessel.Substances[substance].Kilograms(vessel.Moles[substance]);
        double all = 0;
        for (int i = 0; i < vessel.Moles.Length; i++) all += vessel.Substances[i].Kilograms(vessel.Moles[i]);
        return all;
    }

    /// <summary>The kilograms of liquid and solid in a vessel.</summary>
    static double Condensed(ProcessVessel vessel)
    {
        double all = 0;
        for (int i = 0; i < vessel.Moles.Length; i++)
        {
            if (vessel.Substances[i].Phase != MatterPhase.Gas) all += vessel.Substances[i].Kilograms(vessel.Moles[i]);
        }
        return all;
    }

    static double Count(Reaction reaction, int substance)
    {
        double count = 0;
        foreach (ReactionTerm term in reaction.Terms)
        {
            if (term.Substance == substance) count += term.Count;
        }
        return count;
    }

    /// <summary>Kilograms a day of one thing, or of everything, through a device. A mover's flow is shared out as what it draws from is made up now.</summary>
    public static double FlowPerDay(PlantRun run, int device, int substance)
    {
        ProcessPlant plant = run.Plant;
        ProcessDevice d = plant.Devices[device];
        if (d.Flow <= 0) return 0;
        double kilograms = 0;
        if (d.Reaction >= 0)
        {
            foreach (ReactionTerm term in plant.Reactions[d.Reaction].Terms)
            {
                if (term.Substance == substance || (substance < 0 && term.Count > 0)) kilograms += plant.Substances[term.Substance].Kilograms(Math.Abs(term.Count) * d.Flow);
            }
            return Day * kilograms;
        }
        double there = 0;
        for (int i = 0; i < plant.Substances.Count; i++)
        {
            double drawn = Drawn(plant, d, i);
            there += drawn;
            if (substance < 0 || i == substance) kilograms += plant.Substances[i].Kilograms(d.Flow * drawn);
        }
        return there <= 0 ? 0 : Day * kilograms / there;
    }

    static double Drawn(ProcessPlant plant, ProcessDevice device, int substance)
    {
        bool takes = device.Only == null ? plant.Substances[substance].Phase == MatterPhase.Gas : Array.IndexOf(device.Only, substance) >= 0;
        return !takes ? 0 : device.From == ProcessDevice.Air ? plant.Air[substance] : plant.Vessels[device.From].Moles[substance];
    }

    /// <summary>The share of a vessel's gas a substance would come to were one reaction left to finish at this heat.</summary>
    static double MostGasShare(Reaction reaction, ProcessVessel vessel, int substance)
    {
        var copy = new ProcessVessel(vessel.Key, vessel.Substances, vessel.Litres, 0, vessel.Kelvin);
        vessel.Moles.CopyTo(copy.Moles, 0);
        double extent = ReactionRule.ToEquilibrium(reaction, copy, reaction.LogEquilibrium(vessel.Kelvin));
        foreach (ReactionTerm term in reaction.Terms) copy.Moles[term.Substance] = Math.Max(0, copy.Moles[term.Substance] + term.Count * extent);
        return copy.GasShare(substance);
    }
}

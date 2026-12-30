using System;
using System.Collections.Generic;

using Phobos.Framework.Rules;

namespace Phobos.Framework.Computing;

/// <summary>How a network card joins (CK6): by data cable; wireless and the power net come with the kit's slice 9.</summary>
public enum DataLinkKind
{
    Cable,
}

/// <summary>What a thing on the data network is: a computer, a switch that carries cable on or stops it, a way out to the rest of the world, or a machine of a works
/// (Framework 0.1036.0), which computers on it read and run and which needs no card of its own.</summary>
public enum DataDeviceKind
{
    Machine,
    Switch,
    Gateway,
    Works,
}

/// <summary>
/// One thing on the data network, for the rule: the cells it stands on, what it is, whether it joins at all (a computer with a cable card, a
/// switch with power, a way out always), and the fastest its port runs, in megabits a second.
/// </summary>
public readonly record struct DataDevice(IReadOnlyList<PipeCell> Cells, DataDeviceKind Kind, bool Joins, double MbitPerSecond);

/// <summary>Why a thing is on no network.</summary>
public enum DataDeviceFault
{
    None,
    /// <summary>A computer with no cable card.</summary>
    NoCard,
    /// <summary>No cable touches it.</summary>
    NoCable,
    /// <summary>A switch without power; or a thing that nothing but such a switch touches.</summary>
    SwitchOff,
}

/// <summary>The figures a data network is worked out with. [authored]: docs/development/computers-kit.md, CK19 to CK21.</summary>
public readonly record struct DataNetFigures(double CableMbitPerSecond)
{
    /// <summary>A gigabit a second, as copper Ethernet carries (IEEE 802.3ab).</summary>
    public static readonly DataNetFigures Cable = new(1000);
}

/// <summary>One run of cable, however long: its cells, those of the switches that carry it on among them, and the things that touch it.</summary>
public sealed class DataRun
{
    public readonly List<PipeCell> Cells = new();
    /// <summary>The things touching it, by their place in the list given; those that do not join are among them.</summary>
    public readonly List<int> Devices = new();
}

/// <summary>Things that reach one another.</summary>
public sealed class DataNetwork
{
    public readonly List<int> Devices = new();
    public readonly List<int> Runs = new();
    /// <summary>The slowest hop anywhere on it, cable or card, in megabits a second.</summary>
    public double SlowestMbitPerSecond = double.PositiveInfinity;
    public int Machines;
    public int Switches;
    public int Gateways;
    /// <summary>Machines of a works.</summary>
    public int Works;
}

/// <summary>What the rule worked out: the runs, the networks, and for each thing its network (or -1) and why not. Cable under a switch without power is in no run.</summary>
public sealed class DataNetResult
{
    public readonly List<DataRun> Runs = new();
    public readonly List<DataNetwork> Networks = new();
    public readonly Dictionary<PipeCell, int> RunOf = new();
    public int[] NetworkOf = Array.Empty<int>();
    public DataDeviceFault[] Why = Array.Empty<DataDeviceFault>();
}

/// <summary>
/// Which things on a map's data cable reach one another (Framework 0.637.0; docs/development/computers-kit.md, CK19 to CK21). Since 0.915.0 it follows the
/// game's own power conduits (the owner's direction of 28 Dec 2026: "just like vanilla power conduits in ALL respects"): cable joins side by side into runs
/// (<see cref="CellGroupsRule"/>) of any length, and a run joins everything that touches it, lying under it or beside it, however many. A switch is what the
/// game's power switch is: with power its cells carry the cable on, and without it nothing passes there, not even along cable laid beneath it. A computer joins
/// only with a cable card, and one touching two runs joins them. Worked out again only when something changes; nothing about it is saved. Game-free.
/// </summary>
public static class DataNetRule
{
    public static DataNetResult Work(HashSet<PipeCell> cable, IReadOnlyList<DataDevice> devices, DataNetFigures figures)
    {
        var result = new DataNetResult();
        // A switch carries the cable over its own cells, or stops it there.
        var carries = new HashSet<PipeCell>(cable);
        var stopped = new HashSet<PipeCell>();
        foreach (DataDevice device in devices)
        {
            if (device.Kind != DataDeviceKind.Switch) continue;
            foreach (PipeCell cell in device.Cells)
            {
                if (device.Joins) carries.Add(cell);
                else stopped.Add(cell);
            }
        }
        carries.ExceptWith(stopped);
        (List<List<PipeCell>> groups, Dictionary<PipeCell, int> groupOf) = CellGroupsRule.Groups(carries);
        foreach (List<PipeCell> group in groups)
        {
            var run = new DataRun();
            run.Cells.AddRange(group);
            result.Runs.Add(run);
        }
        foreach (KeyValuePair<PipeCell, int> cell in groupOf) result.RunOf[cell.Key] = cell.Value;

        // What each thing touches.
        var touches = new List<List<int>>(devices.Count);
        for (int d = 0; d < devices.Count; d++)
        {
            var mine = new List<int>();
            foreach (PipeCell cell in devices[d].Cells)
            {
                Touch(result, cell, mine);
                for (int side = 0; side < 4; side++) Touch(result, cell.Beside(side), mine);
            }
            touches.Add(mine);
            foreach (int run in mine) result.Runs[run].Devices.Add(d);
        }

        // Things joined by the runs they touch.
        var parent = new int[devices.Count];
        for (int d = 0; d < parent.Length; d++) parent[d] = d;
        int Root(int d)
        {
            while (parent[d] != d) d = parent[d] = parent[parent[d]];
            return d;
        }
        var why = new DataDeviceFault[devices.Count];
        for (int d = 0; d < devices.Count; d++)
        {
            DataDevice device = devices[d];
            if (!device.Joins)
            {
                why[d] = device.Kind == DataDeviceKind.Switch ? DataDeviceFault.SwitchOff : DataDeviceFault.NoCard;
                continue;
            }
            if (touches[d].Count == 0)
            {
                why[d] = TouchesAny(device, stopped) ? DataDeviceFault.SwitchOff : DataDeviceFault.NoCable;
                continue;
            }
            foreach (int r in touches[d])
            {
                foreach (int other in result.Runs[r].Devices)
                {
                    if (devices[other].Joins) parent[Root(other)] = Root(d);
                }
            }
        }

        // The networks, numbered in the order their first thing was given.
        result.NetworkOf = new int[devices.Count];
        var numberOf = new Dictionary<int, int>();
        for (int d = 0; d < devices.Count; d++)
        {
            result.NetworkOf[d] = -1;
            if (why[d] != DataDeviceFault.None) continue;
            int root = Root(d);
            if (!numberOf.TryGetValue(root, out int number))
            {
                number = result.Networks.Count;
                numberOf[root] = number;
                result.Networks.Add(new DataNetwork());
            }
            result.NetworkOf[d] = number;
            DataNetwork network = result.Networks[number];
            network.Devices.Add(d);
            network.SlowestMbitPerSecond = Math.Min(network.SlowestMbitPerSecond, devices[d].MbitPerSecond);
            switch (devices[d].Kind)
            {
                case DataDeviceKind.Machine: network.Machines++; break;
                case DataDeviceKind.Switch: network.Switches++; break;
                case DataDeviceKind.Works: network.Works++; break;
                default: network.Gateways++; break;
            }
            foreach (int r in touches[d])
            {
                if (network.Runs.Contains(r)) continue;
                network.Runs.Add(r);
                network.SlowestMbitPerSecond = Math.Min(network.SlowestMbitPerSecond, figures.CableMbitPerSecond);
            }
        }
        result.Why = why;
        return result;
    }

    static bool TouchesAny(DataDevice device, HashSet<PipeCell> cells)
    {
        foreach (PipeCell cell in device.Cells)
        {
            if (cells.Contains(cell)) return true;
            for (int side = 0; side < 4; side++)
            {
                if (cells.Contains(cell.Beside(side))) return true;
            }
        }
        return false;
    }

    static void Touch(DataNetResult result, PipeCell cell, List<int> into)
    {
        if (result.RunOf.TryGetValue(cell, out int run) && !into.Contains(run)) into.Add(run);
    }
}

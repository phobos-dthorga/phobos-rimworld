using System;
using System.Collections.Generic;

using Phobos.Framework.Rules;

namespace Phobos.Framework.Computing;

/// <summary>How a network card joins (CK6): by data cable; wireless and the power net come with the kit's slice 9.</summary>
public enum DataLinkKind
{
    Cable,
}

/// <summary>What a thing on the data network is: a computer, a switch that joins runs, or a way out to the rest of the world.</summary>
public enum DataDeviceKind
{
    Machine,
    Switch,
    Gateway,
}

/// <summary>
/// One thing on the data network, for the rule: the cells it stands on, what it is, whether it joins at all (a computer with a cable card, a
/// switch with power, a way out always), and the fastest its port runs, in megabits a second.
/// </summary>
public readonly record struct DataDevice(IReadOnlyList<PipeCell> Cells, DataDeviceKind Kind, bool Joins, double MbitPerSecond);

/// <summary>Why a run of cable joins nothing: it is longer than a run may be, or three or more things share it with no switch to join them.</summary>
public enum DataRunFault
{
    None,
    TooLong,
    NeedsSwitch,
    SwitchOff,
}

/// <summary>Why a thing is on no network.</summary>
public enum DataDeviceFault
{
    None,
    /// <summary>A computer with no cable card.</summary>
    NoCard,
    /// <summary>No cable touches it.</summary>
    NoCable,
    /// <summary>Every run it touches is longer than a run may be.</summary>
    RunTooLong,
    /// <summary>Every run it touches is shared by three or more things, with no switch on it.</summary>
    NeedsSwitch,
    /// <summary>A switch without power; or every run it touches waits on such a switch.</summary>
    SwitchOff,
}

/// <summary>The figures a data network is worked out with. [authored]: docs/development/computers-kit.md, CK19 to CK21.</summary>
public readonly record struct DataNetFigures(int MostCellsARun, double CableMbitPerSecond)
{
    /// <summary>A run of a hundred cells at most, then a switch; a gigabit a second, as copper Ethernet carries (IEEE 802.3ab).</summary>
    public static readonly DataNetFigures Cable = new(100, 1000);
}

/// <summary>One run of cable: its cells, the things that touch it and why it joins nothing, if it does not.</summary>
public sealed class DataRun
{
    public readonly List<PipeCell> Cells = new();
    /// <summary>The things touching it, by their place in the list given; those that do not join are among them.</summary>
    public readonly List<int> Devices = new();
    public DataRunFault Fault;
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
}

/// <summary>What the rule worked out: the runs, the networks, and for each thing its network (or -1) and why not.</summary>
public sealed class DataNetResult
{
    public readonly List<DataRun> Runs = new();
    public readonly List<DataNetwork> Networks = new();
    public readonly Dictionary<PipeCell, int> RunOf = new();
    public int[] NetworkOf = Array.Empty<int>();
    public DataDeviceFault[] Why = Array.Empty<DataDeviceFault>();
}

/// <summary>
/// Which things on a map's data cable reach one another (Framework 0.637.0; docs/development/computers-kit.md, CK19 to CK21). Cable joins side by
/// side into runs (<see cref="CellGroupsRule"/>). A thing touches a run that lies under it or beside it. A run joins the things that touch it
/// when it is no longer than a run may be and, where three or more share it, a switch with power is one of them: cable joins two things, a
/// switch joins many [A]. A switch with power joins every run it touches into one network; without power it joins nothing, so its runs fall
/// apart. A computer joins only with a cable card. Worked out again only when something changes; nothing about it is saved. Game-free.
/// </summary>
public static class DataNetRule
{
    public static DataNetResult Work(HashSet<PipeCell> cable, IReadOnlyList<DataDevice> devices, DataNetFigures figures)
    {
        var result = new DataNetResult();
        (List<List<PipeCell>> groups, Dictionary<PipeCell, int> groupOf) = CellGroupsRule.Groups(cable);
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

        // Which runs work.
        foreach (DataRun run in result.Runs)
        {
            if (run.Cells.Count > figures.MostCellsARun)
            {
                run.Fault = DataRunFault.TooLong;
                continue;
            }
            int joining = 0;
            bool hub = false, deadHub = false;
            foreach (int d in run.Devices)
            {
                DataDevice device = devices[d];
                if (device.Kind == DataDeviceKind.Switch)
                {
                    if (device.Joins) hub = true;
                    else deadHub = true;
                }
                if (device.Joins) joining++;
            }
            if (joining > 2 && !hub) run.Fault = deadHub ? DataRunFault.SwitchOff : DataRunFault.NeedsSwitch;
        }

        // Things joined by the runs that work.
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
                why[d] = DataDeviceFault.NoCable;
                continue;
            }
            DataRunFault worst = DataRunFault.None;
            bool any = false;
            foreach (int r in touches[d])
            {
                DataRun run = result.Runs[r];
                if (run.Fault != DataRunFault.None)
                {
                    if (worst == DataRunFault.None) worst = run.Fault;
                    continue;
                }
                any = true;
                foreach (int other in run.Devices)
                {
                    if (devices[other].Joins) parent[Root(other)] = Root(d);
                }
            }
            if (!any)
            {
                why[d] = worst switch
                {
                    DataRunFault.TooLong => DataDeviceFault.RunTooLong,
                    DataRunFault.SwitchOff => DataDeviceFault.SwitchOff,
                    _ => DataDeviceFault.NeedsSwitch,
                };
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
                default: network.Gateways++; break;
            }
            foreach (int r in touches[d])
            {
                if (result.Runs[r].Fault != DataRunFault.None || network.Runs.Contains(r)) continue;
                network.Runs.Add(r);
                network.SlowestMbitPerSecond = Math.Min(network.SlowestMbitPerSecond, figures.CableMbitPerSecond);
            }
        }
        result.Why = why;
        return result;
    }

    static void Touch(DataNetResult result, PipeCell cell, List<int> into)
    {
        if (result.RunOf.TryGetValue(cell, out int run) && !into.Contains(run)) into.Add(run);
    }
}

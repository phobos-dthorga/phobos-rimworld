using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A cell of the ground.</summary>
public readonly record struct PipeCell(int X, int Z)
{
    public PipeCell Beside(int side) => side switch { 0 => new(X, Z + 1), 1 => new(X + 1, Z), 2 => new(X, Z - 1), _ => new(X - 1, Z) };
}

/// <summary>A machine's port: the cell of the machine it is on, the cell it looks out at, and the gas it is for; "" for one that takes whatever comes.</summary>
public readonly record struct PipePort(PipeCell At, PipeCell Faces, string Gas);

/// <summary>Pipes and ports that are joined: one run, with one gas.</summary>
public sealed class PipeRun
{
    public readonly List<PipeCell> Cells = new();
    /// <summary>The ports on it, by their place in the list that was given.</summary>
    public readonly List<int> Ports = new();
    /// <summary>Its gas, named by its ports; "" while it has none.</summary>
    public string Gas = "";
    /// <summary>A second gas that has come to the same run. Nothing flows while there is one.</summary>
    public string Clash = "";
    /// <summary>The machines that joined parts of it through themselves (Framework 0.852.1), by the hosts that were given.</summary>
    public readonly HashSet<int> Through = new();

    internal void Take(string gas)
    {
        if (gas == "" || gas == Gas) return;
        if (Gas == "") Gas = gas;
        else if (Clash == "") Clash = gas;
    }
}

/// <summary>
/// Which pipes and ports are joined, and which gas each run carries (Framework 0.425.0; docs/development/chemistry.md, CH2). Pipes join side by side. A port joins a pipe on the
/// cell it looks out at, or a port that looks straight back at it, so two machines side by side need no pipe. A run holds nothing: its gas is its ports' gas, so nothing
/// about it is saved, and one that is broken falls cleanly in two. Game-free.
/// </summary>
public static class PipeNetRule
{
    /// <param name="open">Whether two cells side by side can be joined at all; null for always.</param>
    /// <param name="hosts">The machine each port is on, by its place in <paramref name="ports"/>: a run then passes through a machine from one side to another
    /// (Framework 0.852.1). Null where no machine passes anything on. All ports given are taken to be for one good, as the map gives them.</param>
    public static List<PipeRun> Runs(HashSet<PipeCell> pipes, IReadOnlyList<PipePort> ports, Func<PipeCell, PipeCell, bool>? open = null, IReadOnlyList<int>? hosts = null)
    {
        var runs = new List<PipeRun>();
        var of = new Dictionary<PipeCell, PipeRun>();
        (List<List<PipeCell>> groups, Dictionary<PipeCell, int> groupOf) = CellGroupsRule.Groups(pipes, open);
        foreach (List<PipeCell> group in groups)
        {
            var run = new PipeRun();
            run.Cells.AddRange(group);
            runs.Add(run);
        }
        foreach (KeyValuePair<PipeCell, int> cell in groupOf) of[cell.Key] = runs[cell.Value];
        // A port on each edge cell of a building (Framework 0.760.0) makes many more of them, so those that may meet another port are found by their cells, not by
        // going through them all for each.
        var looking = new Dictionary<(PipeCell at, PipeCell faces), List<int>>();
        for (int i = 0; i < ports.Count; i++)
        {
            PipePort port = ports[i];
            if (open?.Invoke(port.At, port.Faces) == false) continue;
            if (of.TryGetValue(port.Faces, out PipeRun? run))
            {
                run.Ports.Add(i);
                run.Take(port.Gas);
                continue;
            }
            // Two ports that look straight at each other: one short run with no pipe in it, noted once.
            if (looking.TryGetValue((port.Faces, port.At), out List<int>? facing))
            {
                foreach (int j in facing)
                {
                    var touching = new PipeRun();
                    touching.Ports.Add(j);
                    touching.Ports.Add(i);
                    touching.Take(ports[j].Gas);
                    touching.Take(port.Gas);
                    runs.Add(touching);
                }
            }
            if (!looking.TryGetValue((port.At, port.Faces), out List<int>? mine)) looking[(port.At, port.Faces)] = mine = new List<int>();
            mine.Add(i);
        }
        return hosts == null ? runs : ThroughHosts(runs, ports, hosts);
    }

    /// <summary>
    /// Joins the runs that meet one machine into one (Framework 0.852.1; the owner's rule of 9 Nov 2026, "a pipe touching any side connects and a run passes
    /// through"): its footprint is its own pipe, so what comes in at one side goes on out of another. Runs that share no machine stay apart.
    /// </summary>
    static List<PipeRun> ThroughHosts(List<PipeRun> runs, IReadOnlyList<PipePort> ports, IReadOnlyList<int> hosts)
    {
        var into = new int[runs.Count];
        for (int r = 0; r < into.Length; r++) into[r] = r;
        int Root(int r)
        {
            while (into[r] != r) r = into[r] = into[into[r]];
            return r;
        }
        var firstOf = new Dictionary<int, int>();
        var through = new HashSet<int>();
        for (int r = 0; r < runs.Count; r++)
        {
            foreach (int port in runs[r].Ports)
            {
                if (!firstOf.TryGetValue(hosts[port], out int first))
                {
                    firstOf[hosts[port]] = r;
                    continue;
                }
                if (first != r) through.Add(hosts[port]);
                int a = Root(first), b = Root(r);
                // The earlier run takes the later one in, so the order they come out in never depends on the ports.
                if (a != b) into[Math.Max(a, b)] = Math.Min(a, b);
            }
        }
        var joined = new List<PipeRun>();
        var seen = new Dictionary<PipeRun, HashSet<int>>();
        for (int r = 0; r < runs.Count; r++)
        {
            PipeRun whole = runs[Root(r)], part = runs[r];
            if (whole == part)
            {
                joined.Add(whole);
                seen[whole] = new HashSet<int>(whole.Ports);
            }
            else
            {
                whole.Cells.AddRange(part.Cells);
                foreach (int port in part.Ports)
                {
                    if (seen[whole].Add(port)) whole.Ports.Add(port);
                }
                whole.Take(part.Gas);
                whole.Take(part.Clash);
            }
        }
        foreach (int host in through) runs[Root(firstOf[host])].Through.Add(host);
        return joined;
    }

    /// <summary>
    /// Where a building of these cells meets the cells around it (Framework 0.760.0): each edge cell and each cell beside it outside the building, a corner
    /// twice. The whole underside is laid with the building's pipe, as the game's own conduits are, so a pipe on any of them joins it.
    /// </summary>
    public static IEnumerable<(PipeCell at, PipeCell faces)> Edges(int minX, int minZ, int maxX, int maxZ)
    {
        for (int x = minX; x <= maxX; x++)
        {
            yield return (new PipeCell(x, maxZ), new PipeCell(x, maxZ + 1));
            yield return (new PipeCell(x, minZ), new PipeCell(x, minZ - 1));
        }
        for (int z = minZ; z <= maxZ; z++)
        {
            yield return (new PipeCell(maxX, z), new PipeCell(maxX + 1, z));
            yield return (new PipeCell(minX, z), new PipeCell(minX - 1, z));
        }
    }

    /// <summary>
    /// Which of a building's ports on one pipe an edge joins, where it has more than one there (Framework 0.760.0): the one for the good already on what the edge
    /// faces; where that has none yet, the building's first that gives, or else its first. -1 where the good there is none of its ports', so it stands apart.
    /// </summary>
    /// <param name="goods">The good each port is for now, "" for an empty holder.</param>
    /// <param name="gives">Whether each port gives.</param>
    /// <param name="there">The good on the pipe or port the edge faces, "" for none yet.</param>
    public static int PortForEdge(IReadOnlyList<string> goods, IReadOnlyList<bool> gives, string there)
    {
        if (there != "")
        {
            int empty = -1;
            for (int i = 0; i < goods.Count; i++)
            {
                if (goods[i] == there) return i;
                if (goods[i] == "" && empty < 0) empty = i;
            }
            return empty;
        }
        for (int i = 0; i < gives.Count; i++)
        {
            if (gives[i]) return i;
        }
        return goods.Count > 0 ? 0 : -1;
    }

    /// <summary>Less than this in a store is nothing, moles: a litre or so, which the next gas sweeps out with it.</summary>
    public const double Dregs = 0.05;

    public static bool HoldsAnything(ProcessVessel store) => store.AllMoles() > Dregs;

    /// <summary>Whether all a store holds is of these substances, but for dregs.</summary>
    public static bool IsAll(ProcessVessel store, IReadOnlyList<string> substances)
    {
        double others = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            bool one = false;
            for (int s = 0; s < substances.Count; s++) one |= substances[s] == store.Substances[i].Key;
            if (!one) others += store.Moles[i];
        }
        return others <= Dregs;
    }

    /// <summary>The first two different gases a new piece would bring together, or null where it may be laid.</summary>
    public static (string one, string other)? WouldClash(IEnumerable<string> gases)
    {
        string first = "";
        foreach (string gas in gases)
        {
            if (gas == "" || gas == first) continue;
            if (first != "") return (first, gas);
            first = gas;
        }
        return null;
    }
}

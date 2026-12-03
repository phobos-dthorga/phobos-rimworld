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
    public static List<PipeRun> Runs(HashSet<PipeCell> pipes, IReadOnlyList<PipePort> ports, Func<PipeCell, PipeCell, bool>? open = null)
    {
        var runs = new List<PipeRun>();
        var of = new Dictionary<PipeCell, PipeRun>();
        var waiting = new Stack<PipeCell>();
        foreach (PipeCell start in pipes)
        {
            if (of.ContainsKey(start)) continue;
            var run = new PipeRun();
            runs.Add(run);
            of[start] = run;
            waiting.Push(start);
            while (waiting.Count > 0)
            {
                PipeCell cell = waiting.Pop();
                run.Cells.Add(cell);
                for (int side = 0; side < 4; side++)
                {
                    PipeCell next = cell.Beside(side);
                    if (of.ContainsKey(next) || !pipes.Contains(next) || open?.Invoke(cell, next) == false) continue;
                    of[next] = run;
                    waiting.Push(next);
                }
            }
        }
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
            for (int j = i + 1; j < ports.Count; j++)
            {
                if (ports[j].At != port.Faces || ports[j].Faces != port.At) continue;
                var touching = new PipeRun();
                touching.Ports.Add(i);
                touching.Ports.Add(j);
                touching.Take(port.Gas);
                touching.Take(ports[j].Gas);
                runs.Add(touching);
            }
        }
        return runs;
    }

    /// <summary>Less than this in a store is nothing, moles: a litre or so, which the next gas sweeps out with it.</summary>
    const double Dregs = 0.05;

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

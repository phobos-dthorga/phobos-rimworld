using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a machine's port does with the pipe it is joined to.</summary>
public enum PortRole
{
    /// <summary>It only takes from the pipe.</summary>
    Takes,
    /// <summary>It only puts into it.</summary>
    Gives,
    /// <summary>A holder: it takes what is spare and gives it back.</summary>
    Holds,
}

/// <summary>
/// How the stores joined by one run of pipe share what they hold, at one look (docs/development/chemistry.md, CH2): first what is made goes to those who want it, as
/// full as each other; what is still spare goes to the holders; then the holders fill what is still wanted. A pipe holds nothing and has no pressure of its
/// own, so a long run is as good as a short one: a simplification, on purpose. What is moved keeps its mixture, so argon in the nitrogen arrives with it. Game-free.
/// </summary>
public static class PipeRunRule
{
    /// <summary>Shares the stores of one run out. Returns the moles moved.</summary>
    public static double Share(IReadOnlyList<(ProcessVessel store, PortRole role)> run) => Share(run, null);

    /// <summary>
    /// Shares the stores of one run out, each store giving only the substances it is told to (Framework 0.743.0; docs/development/tank-farm.md, TF3): a still's
    /// kerosene drum sends its kerosene down the liquid pipe and keeps the off-cut, as its hatch fills flasks with kerosene alone. Returns the moles moved.
    /// </summary>
    /// <param name="only">For each store, by its place in <paramref name="run"/>, the substances it may give; null, or a null entry, for all it holds.</param>
    public static double Share(IReadOnlyList<(ProcessVessel store, PortRole role)> run, IReadOnlyList<IReadOnlyCollection<string>?>? only) =>
        Level(run, only, PortRole.Gives, PortRole.Takes) + Level(run, only, PortRole.Gives, PortRole.Holds) + Level(run, only, PortRole.Holds, PortRole.Takes);

    static IReadOnlyCollection<string>? OnlyOf(IReadOnlyList<IReadOnlyCollection<string>?>? only, int k) => only != null && k < only.Count ? only[k] : null;

    static bool May(IReadOnlyCollection<string>? only, string substance)
    {
        if (only == null) return true;
        foreach (string one in only)
        {
            if (one == substance) return true;
        }
        return false;
    }

    /// <summary>What a store may give: all it holds, or only its own substances.</summary>
    static double Givable(ProcessVessel store, IReadOnlyCollection<string>? only)
    {
        if (only == null) return store.AllMoles();
        double moles = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (May(only, store.Substances[i].Key)) moles += store.Moles[i];
        }
        return moles;
    }

    /// <summary>Moves from one kind to another until each side is as full as the other, and never the other way.</summary>
    static double Level(IReadOnlyList<(ProcessVessel store, PortRole role)> run, IReadOnlyList<IReadOnlyCollection<string>?>? only, PortRole from, PortRole to)
    {
        double held = 0, room = 0;
        for (int k = 0; k < run.Count; k++)
        {
            (ProcessVessel store, PortRole role) = run[k];
            if (role != from && role != to) continue;
            held += role == from ? Givable(store, OnlyOf(only, k)) : store.AllMoles();
            room += store.Room;
        }
        if (room <= 0 || double.IsInfinity(room) || held <= 0) return 0;
        double share = held / room, offered = 0, wanted = 0;
        for (int k = 0; k < run.Count; k++)
        {
            (ProcessVessel store, PortRole role) = run[k];
            if (role == from) offered += Math.Max(0, Givable(store, OnlyOf(only, k)) - share * store.Room);
            else if (role == to) wanted += Math.Max(0, share * store.Room - store.AllMoles());
        }
        double moved = Math.Min(offered, wanted);
        if (moved <= 1e-9) return 0;
        // Each plant has its own list of substances, so what is in the pipe is kept by name. Every port on a run must know every substance of the run's good.
        var mixture = new Dictionary<string, double>(StringComparer.Ordinal);
        for (int k = 0; k < run.Count; k++)
        {
            (ProcessVessel store, PortRole role) = run[k];
            IReadOnlyCollection<string>? mine = OnlyOf(only, k);
            double givable = role == from ? Givable(store, mine) : 0;
            double spare = role == from ? Math.Max(0, givable - share * store.Room) : 0;
            if (spare <= 0) continue;
            double taken = spare * moved / offered / givable;
            for (int i = 0; i < store.Moles.Length; i++)
            {
                if (!May(mine, store.Substances[i].Key)) continue;
                double moles = store.Moles[i] * taken;
                if (moles <= 0) continue;
                store.Moles[i] -= moles;
                mixture[store.Substances[i].Key] = mixture.GetValueOrDefault(store.Substances[i].Key) + moles;
            }
        }
        foreach ((ProcessVessel store, PortRole role) in run)
        {
            double lacking = role == to ? Math.Max(0, share * store.Room - store.AllMoles()) : 0;
            if (lacking <= 0) continue;
            for (int i = 0; i < store.Moles.Length; i++) store.Moles[i] += mixture.GetValueOrDefault(store.Substances[i].Key) * lacking / wanted;
        }
        return moved;
    }
}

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
    public static double Share(IReadOnlyList<(ProcessVessel store, PortRole role)> run) =>
        Level(run, PortRole.Gives, PortRole.Takes) + Level(run, PortRole.Gives, PortRole.Holds) + Level(run, PortRole.Holds, PortRole.Takes);

    /// <summary>Moves from one kind to another until each side is as full as the other, and never the other way.</summary>
    static double Level(IReadOnlyList<(ProcessVessel store, PortRole role)> run, PortRole from, PortRole to)
    {
        double held = 0, room = 0;
        foreach ((ProcessVessel store, PortRole role) in run)
        {
            if (role != from && role != to) continue;
            held += store.AllMoles();
            room += store.Room;
        }
        if (room <= 0 || double.IsInfinity(room) || held <= 0) return 0;
        double share = held / room, offered = 0, wanted = 0;
        foreach ((ProcessVessel store, PortRole role) in run)
        {
            if (role == from) offered += Math.Max(0, store.AllMoles() - share * store.Room);
            else if (role == to) wanted += Math.Max(0, share * store.Room - store.AllMoles());
        }
        double moved = Math.Min(offered, wanted);
        if (moved <= 1e-9) return 0;
        // Each plant has its own list of substances, so what is in the pipe is kept by name. Every port on a run must know every substance of the run's gas.
        var mixture = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach ((ProcessVessel store, PortRole role) in run)
        {
            double spare = role == from ? Math.Max(0, store.AllMoles() - share * store.Room) : 0;
            if (spare <= 0) continue;
            double taken = spare * moved / offered / store.AllMoles();
            for (int i = 0; i < store.Moles.Length; i++)
            {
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

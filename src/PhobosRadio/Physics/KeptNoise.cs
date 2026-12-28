using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Phobos.Radio.Physics;

/// <summary>
/// One noise source as a kept sum sees it (Radio 0.580.0): where it stands, its power at one metre, its reach in cells, its kind, and whether
/// a radio on its own cell is spared it (<c>CarriedNoise</c>). Two that are equal add the same at every cell.
/// </summary>
public readonly record struct NoiseReach(int X, int Z, double MilliwattsAt1m, int RadiusCells, NoiseKind Kind, bool Carried)
{
    /// <summary>Whether it could add anything at a cell: inside its reach, as <see cref="NoiseFloor.ReachingMilliwatts"/> gives nothing past it.</summary>
    public bool Reaches(int x, int z)
    {
        double dx = X - x, dz = Z - z;
        return dx * dx + dz * dz < (double)RadiusCells * RadiusCells;
    }
}

/// <summary>
/// The machines' noise at the cells radios and antennas stand at, kept from one snapshot of the map's sources to the next (Radio 0.580.0;
/// docs/development/performance-savings.md, round six). The radio net asks for the noise at both ends of every link it keeps, each round,
/// and a round begins with a new snapshot: until now that threw every kept sum away, so each round summed every source again at every end,
/// though most machines hum on as they were. Here a new snapshot throws away only the cells a source that changed can reach, the old source or
/// the new, and the cells nobody asked about since the snapshot before.
/// <para><b>The sums do not move</b>: a kept sum is one that every source reaching its cell made, and none of those changed. Only the order
/// the sources were added in may differ from a fresh sum's, which is the last bit of a double and no physics.</para>
/// <para>Cost: at each snapshot one pass over the sources (a dictionary entry each) and one over the kept cells, each against the few changed
/// sources; nothing at an ask but the lookup it always was. Game-free.</para>
/// </summary>
public sealed class KeptNoise
{
    readonly Dictionary<(int X, int Z), (LocalNoise Noise, int Asked)> held = new();
    readonly List<NoiseReach> last = new();
    readonly Dictionary<NoiseReach, int> counts = new();
    readonly List<NoiseReach> changed = new();
    readonly List<(int X, int Z)> stale = new();
    float fade = float.NaN;
    int round;

    /// <summary>How many cells are kept.</summary>
    public int Count => held.Count;

    /// <summary>Throws every kept sum away: the scale changed, or there are too many to be worth keeping.</summary>
    public void Clear() => held.Clear();

    /// <summary>The kept sum at a cell, where there is one; asking marks it as still in use.</summary>
    public bool TryGet(int x, int z, out LocalNoise noise)
    {
        ref (LocalNoise Noise, int Asked) entry = ref CollectionsMarshal.GetValueRefOrNullRef(held, (x, z));
        if (System.Runtime.CompilerServices.Unsafe.IsNullRef(ref entry))
        {
            noise = default;
            return false;
        }
        entry.Asked = round;
        noise = entry.Noise;
        return true;
    }

    /// <summary>Keeps a sum worked out from the sources last given to <see cref="Sources"/>.</summary>
    public void Set(int x, int z, in LocalNoise noise) => held[(x, z)] = (noise, round);

    /// <summary>
    /// A new snapshot's sources, all of them, with the share of a source's reach its fade begins at. Keeps the sums no changed source reaches
    /// and that were asked about since the snapshot before; the number thrown away.
    /// </summary>
    public int Sources(IReadOnlyList<NoiseReach> now, float fadeStartFraction)
    {
        int before = held.Count;
        if (before > 0)
        {
            // The fade is part of every sum: a new one leaves nothing standing.
            if (fadeStartFraction != fade) held.Clear();
            else Drop(now);
        }
        fade = fadeStartFraction;
        last.Clear();
        for (int i = 0; i < now.Count; i++) last.Add(now[i]);
        round++;
        return before - held.Count;
    }

    void Drop(IReadOnlyList<NoiseReach> now)
    {
        // What changed, as a count of each source: two alike are two, so one of a pair going is seen.
        counts.Clear();
        changed.Clear();
        foreach (NoiseReach was in last) counts[was] = counts.TryGetValue(was, out int had) ? had + 1 : 1;
        for (int i = 0; i < now.Count; i++)
        {
            if (counts.TryGetValue(now[i], out int left) && left > 0) counts[now[i]] = left - 1;
            else changed.Add(now[i]);
        }
        foreach (KeyValuePair<NoiseReach, int> gone in counts)
            if (gone.Value > 0) changed.Add(gone.Key);
        stale.Clear();
        foreach (KeyValuePair<(int X, int Z), (LocalNoise Noise, int Asked)> cell in held)
        {
            if (cell.Value.Asked != round || Reached(cell.Key.X, cell.Key.Z)) stale.Add(cell.Key);
        }
        foreach ((int X, int Z) cell in stale) held.Remove(cell);
    }

    bool Reached(int x, int z)
    {
        for (int i = 0; i < changed.Count; i++)
            if (changed[i].Reaches(x, z)) return true;
        return false;
    }
}

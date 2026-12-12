using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A line a machine's log keeps: when it happened, and whether another line is the same event (for the gap within which a repeat is one line).</summary>
public interface IMachineLogLine<in TLine>
{
    int Tick { get; }
    bool Same(TLine other);
}

/// <summary>
/// What has happened to a machine, a vehicle's or a building's (Framework 0.625.0; docs/development/machine-systems.md, MS10: the vehicles'
/// VehicleEventLog and the plants' PlantLog kept their lines and limits apart before). The lines are kept oldest first, by name rather
/// than in words, so they read in the player's language whenever they are shown. Each kind of machine keeps its own limits: how many lines,
/// how old, and how soon the same event again is one line. Recording is a list append on an event that already happens, never per tick.
/// Game-free; each side saves the lines its own way, unchanged from before.
/// </summary>
public sealed class MachineLog<TLine> where TLine : IMachineLogLine<TLine>
{
    /// <summary>The most lines kept.</summary>
    public readonly int MostLines;
    /// <summary>Lines older than this are dropped as the next is recorded; 0 keeps them however old.</summary>
    public readonly int MaxAgeTicks;
    /// <summary>The same event again within this many ticks is not recorded; 0 records every one.</summary>
    public readonly int SameGapTicks;

    /// <summary>The lines, oldest first. Public as a field for the side that saves them (a Scribe list needs the field itself).</summary>
    public List<TLine> lines = new();

    public MachineLog(int mostLines, int maxAgeTicks = 0, int sameGapTicks = 0)
    {
        MostLines = mostLines;
        MaxAgeTicks = maxAgeTicks;
        SameGapTicks = sameGapTicks;
    }

    public IReadOnlyList<TLine> Lines => lines;

    public int Count => lines.Count;

    /// <summary>
    /// Keeps a line unless the same event stands within the gap; then drops what is too old or beyond the count, oldest first. Whether the
    /// line was kept.
    /// </summary>
    public bool Record(TLine line, int now)
    {
        if (SameGapTicks > 0)
        {
            int? lastSame = null;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                if (!lines[i].Same(line)) continue;
                lastSame = lines[i].Tick;
                break;
            }
            if (EventMarkRule.TooSoon(lastSame, now, SameGapTicks)) return false;
        }
        lines.Add(line);
        Trim(now);
        return true;
    }

    /// <summary>Drops the lines beyond the limits, oldest first, as at <paramref name="now"/>.</summary>
    public void Trim(int now)
    {
        int drop = 0;
        if (MaxAgeTicks > 0)
        {
            while (drop < lines.Count && now - lines[drop].Tick > MaxAgeTicks) drop++;
        }
        int left = lines.Count - drop;
        if (left > MostLines) drop += left - MostLines;
        if (drop > 0) lines.RemoveRange(0, drop);
    }

    /// <summary>Puts back lines read from a save, oldest first, keeping no more than the count allows (the newest of them).</summary>
    public void Load(IEnumerable<TLine> read)
    {
        lines.Clear();
        lines.AddRange(read);
        if (lines.Count > MostLines) lines.RemoveRange(0, lines.Count - MostLines);
    }

    public void Clear() => lines.Clear();
}

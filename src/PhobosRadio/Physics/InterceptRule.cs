using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>One call as the limits count it: when its log last heard something, how many calls the log holds, and whether anything in it still waits to be read.</summary>
public readonly record struct InterceptLogSize(int LastHeard, int Calls, bool Unread);

/// <summary>
/// What a heard call becomes, game-free (docs/development/signals-intelligence-files.md; slice si-s2): how big its recording is, when a net has a name, what a listener understands
/// at once, and which logs go when a home has too many. No dice: a call is heard or not by the link sum, and read or not by how it is kept.
/// </summary>
public static class InterceptRule
{
    /// <summary>What a second of a recorded call takes, in bits: good speech, as a field recorder keeps it [authored].</summary>
    public const double BitsPerSecond = 16000.0;

    /// <summary>What the page of notes with each log takes, in bits, so that even an empty one is a file [authored].</summary>
    public const double NotesBits = 16000.0;

    public static double Bits(double seconds) => NotesBits + Math.Max(0.0, seconds) * BitsPerSecond;

    /// <summary>Whether a net is known by name: enough of its calls were heard, or one was read (the owner's card si-desk-names: "After five of its calls, or one file read").</summary>
    public static bool Named(int calls, int read, int needed) => read > 0 || calls >= needed;

    /// <summary>Whether whoever listened understood a call as it was heard: somebody was there, and it was in clear (the owner's card si-desk-clear). The first level of protection is 0.</summary>
    public static bool ReadAtOnce(bool listened, int protection) => listened && protection <= 0;

    /// <summary>How long a log takes to read, in hours: finding the place, and each call twice over.</summary>
    public static double ReadHours(int calls, double hoursALog, double minutesACall) => hoursALog + Math.Max(0, calls) * minutesACall / 60.0;

    /// <summary>Which of the ears that made a call out files it: the one with the most to spare. -1 with none.</summary>
    public static int Best(IReadOnlyList<double> margins)
    {
        int best = -1;
        for (int i = 0; i < margins.Count; i++)
            if (!double.IsNaN(margins[i]) && !double.IsNegativeInfinity(margins[i]) && (best < 0 || margins[i] > margins[best])) best = i;
        return best;
    }

    /// <summary>
    /// Which of a home's logs go, by their places in the list: those nothing was added to for so long, then, while there are too many logs or too many calls in them, the oldest first,
    /// those with nothing left to read before the rest. The newest is never let go.
    /// </summary>
    public static List<int> Forgotten(IReadOnlyList<InterceptLogSize> logs, int now, int keepTicks, int mostLogs, int mostCalls)
    {
        var gone = new List<int>();
        var kept = new List<int>();
        int calls = 0;
        for (int i = 0; i < logs.Count; i++)
        {
            if (now - logs[i].LastHeard > keepTicks)
            {
                gone.Add(i);
                continue;
            }
            kept.Add(i);
            calls += logs[i].Calls;
        }
        kept.Sort((a, b) => logs[a].Unread != logs[b].Unread ? logs[a].Unread.CompareTo(logs[b].Unread)
            : logs[a].LastHeard != logs[b].LastHeard ? logs[a].LastHeard.CompareTo(logs[b].LastHeard) : a.CompareTo(b));
        int newest = -1;
        foreach (int i in kept)
            if (newest < 0 || logs[i].LastHeard >= logs[newest].LastHeard) newest = i;
        int left = kept.Count;
        foreach (int i in kept)
        {
            if (left <= mostLogs && calls <= mostCalls) break;
            if (i == newest) continue;
            gone.Add(i);
            left--;
            calls -= logs[i].Calls;
        }
        gone.Sort();
        return gone;
    }

    /// <summary>
    /// Whether a raid is going badly enough for its people to call home (NR10): a share of those who came were lost in the fighting, and somebody is still there to call.
    /// </summary>
    public static bool GoesBadly(int came, int lost, double share) => came > 0 && lost < came && lost >= share * came;
}

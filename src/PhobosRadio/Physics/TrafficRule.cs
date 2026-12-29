using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>What sort of end a message has (docs/development/signals-intelligence-ledger.md, SI1). Saved by name: never rename one.</summary>
public enum TrafficEnd
{
    None,
    /// <summary>A town, by its world object's number.</summary>
    Town,
    /// <summary>A party on the road, by its world object's number.</summary>
    Party,
    /// <summary>A ship at sea, by her world object's number.</summary>
    Ship,
    /// <summary>An aircraft in the air, by its flight's number.</summary>
    Flight,
    /// <summary>The people of a raid, by the number of the plan it was, or -1.</summary>
    Raid,
    /// <summary>A home of the colony's, by its map's unique number.</summary>
    Home,
    /// <summary>A town's fighters or scouts away from its radio room, by the town's number.</summary>
    Force,
    /// <summary>A camp (Radio 0.609.0), by its world object's number.</summary>
    Camp,
    /// <summary>Raiders on the road (Radio 0.609.0), by their world object's number.</summary>
    Column,
}

/// <summary>What sort of event is behind a message. <b>Hidden</b>: nothing shows it until the message is read (SI7). Saved by name: never rename one.</summary>
public enum TrafficEvent
{
    None,
    /// <summary>A plan of attack, by its number.</summary>
    Plan,
    /// <summary>A flight, by its number.</summary>
    Flight,
    /// <summary>A trip on the road or at sea, by its world object's number.</summary>
    Trip,
    /// <summary>A deal between two towns, by the number its keys make.</summary>
    Deal,
}

/// <summary>One end of a message as plain numbers and words: what sort, which one, its name then, and its faction's number (-1 for none).</summary>
public readonly record struct TrafficParty(TrafficEnd Sort, int Number, string Name, int Faction)
{
    public static readonly TrafficParty Nobody = new(TrafficEnd.None, -1, "", -1);
}

/// <summary>
/// A net: who talks on it and what about. Between two ends of one faction <see cref="Other"/> is that faction again; between two factions the lower number
/// comes first, so either end's message falls on the same net. Worked out, never saved.
/// </summary>
public readonly record struct TrafficNet(int Faction, int Other, string Word)
{
    /// <summary>A number of the net's own, the same in every game with the same numbers and after every load.</summary>
    public uint Key => TrafficRule.Mix(TrafficRule.Mix(TrafficRule.Mix(TrafficRule.Start, (uint)Faction), (uint)Other), Word);
}

/// <summary>
/// One line of the ledger, game-free: a <b>call</b> (sent once, so many messages) or a <b>run</b> (so many messages a day until something ends it). A run is why
/// nothing ticks: a gathering may last two weeks, and every message in it is worked out from its number when somebody asks.
/// </summary>
public class TrafficEntry
{
    /// <summary>Its own number, never used twice: every time in a run comes from it.</summary>
    public int id;
    /// <summary>The tick the first message was sent, and the tick a run ended; <see cref="TrafficRule.Open"/> while it goes on. A call ends as it is sent.</summary>
    public int sent, until;
    /// <summary>How many messages: in all for a call, a day for a run.</summary>
    public int messages = 1;
    public bool run;
    /// <summary>A run that ended with a last message, sent as it ended: a flight that arrived.</summary>
    public bool signedOff;
    /// <summary>How long each message is, in seconds of the world's own time.</summary>
    public float seconds = 30f;
    /// <summary>The faction it was sent by, which the list's limits count by.</summary>
    public int faction = -1;

    public bool IsOpen => run && until == TrafficRule.Open;
}

/// <summary>
/// The ledger of traffic's sums, game-free (docs/development/signals-intelligence-ledger.md; slice si-s1): when a run's messages go, which entries are
/// forgotten, which net a message is on and where in a band the net sits. No dice: every time comes from the entry's number, so it is the same after every load.
/// </summary>
public static class TrafficRule
{
    /// <summary>The end of a run that still goes on.</summary>
    public const int Open = -1;

    internal const uint Start = 2166136261u;

    internal static uint Mix(uint h, uint value)
    {
        for (int i = 0; i < 4; i++)
        {
            h ^= value & 0xFF;
            h *= 16777619u;
            value >>= 8;
        }
        return h;
    }

    internal static uint Mix(uint h, string words)
    {
        foreach (char each in words)
        {
            h ^= each;
            h *= 16777619u;
        }
        h ^= 0xFF;
        return h * 16777619u;
    }

    /// <summary>A share from 0 up to 1 made from two numbers: always the same for the same two.</summary>
    public static double Share(uint a, uint b)
    {
        // A last stir, as FNV's low bits follow its last byte closely.
        uint h = Mix(Mix(Start, a), b);
        h ^= h >> 15;
        h *= 2246822519u;
        h ^= h >> 13;
        return h / 4294967296.0;
    }

    /// <summary>A number for a deal, from its towns, its goods and the quadrum it was struck in: the same after every load.</summary>
    public static int DealNumber(string buyer, string seller, string goods, int struck) =>
        (int)(Mix(Mix(Mix(Mix(Start, buyer), seller), goods), (uint)struck) & 0x7FFFFFFF);

    /// <summary>
    /// The ticks an entry's messages go at within <paramref name="from"/> (counted) and <paramref name="to"/> (not counted), the earliest first. A run's first goes as it
    /// begins; each after it falls somewhere in a slot of its own, a day over the messages a day wide, so a net is neither a clock nor a burst. An open run goes on for as long as is asked.
    /// </summary>
    public static IEnumerable<int> Times(TrafficEntry entry, int from, int to, int ticksPerDay)
    {
        if (!entry.run)
        {
            // A call of several messages: one after another, a few minutes apart.
            for (int i = 0; i < entry.messages; i++)
            {
                int at = entry.sent + i * (ticksPerDay / 288);
                if (at >= from && at < to) yield return at;
            }
            yield break;
        }
        int end = entry.IsOpen ? int.MaxValue : entry.until;
        if (entry.sent >= from && entry.sent < to && entry.sent <= end) yield return entry.sent;
        if (entry.messages > 0)
        {
            double slot = ticksPerDay / (double)entry.messages;
            for (long k = Math.Max(0L, (long)((from - entry.sent) / slot) - 1); ; k++)
            {
                long at = entry.sent + (long)((k + Share((uint)entry.id, (uint)k)) * slot);
                if (at >= to || at >= end) break;
                if (at < from || at <= entry.sent) continue;
                yield return (int)at;
            }
        }
        if (entry.signedOff && !entry.IsOpen && entry.until > entry.sent && entry.until >= from && entry.until < to) yield return entry.until;
    }

    /// <summary>How many messages an entry sent within those ticks.</summary>
    public static int Count(TrafficEntry entry, int from, int to, int ticksPerDay)
    {
        int count = 0;
        foreach (int _ in Times(entry, from, to, ticksPerDay)) count++;
        return count;
    }

    /// <summary>The ticks a deal's calls go at in one quadrum it runs: more in the quadrum it was struck, each in a slot of its own.</summary>
    /// <param name="deal">The deal's number (<see cref="DealNumber"/>).</param>
    /// <param name="quadrum">The quadrum asked about, and <paramref name="begins"/> the tick it began at.</param>
    public static IEnumerable<int> DealTimes(int deal, int quadrum, int begins, int calls, int ticksPerQuadrum)
    {
        double slot = calls > 0 ? ticksPerQuadrum / (double)calls : 0.0;
        for (int i = 0; i < calls; i++) yield return begins + (int)((i + Share((uint)deal, (uint)(quadrum * 31 + i))) * slot);
    }

    /// <summary>
    /// Which of the entries go as a new one is written: those over so many ticks old, then a faction's oldest beyond its limit. A run that still goes on never goes.
    /// </summary>
    /// <param name="faction">The faction the new entry is of; only its own entries are counted against the limit.</param>
    public static List<T> Forgotten<T>(IReadOnlyList<T> entries, int faction, int limit, int keepTicks, int now) where T : TrafficEntry
    {
        var gone = new List<T>();
        var kept = new List<T>();
        foreach (T entry in entries)
        {
            if (!entry.IsOpen && now - Math.Max(entry.sent, entry.until) > keepTicks) gone.Add(entry);
            else if (entry.faction == faction) kept.Add(entry);
        }
        int over = kept.Count - limit;
        if (over <= 0) return gone;
        kept.RemoveAll(static entry => entry.IsOpen);
        kept.Sort(static (a, b) => a.sent != b.sent ? a.sent.CompareTo(b.sent) : a.id.CompareTo(b.id));
        gone.AddRange(kept.GetRange(0, Math.Min(over, kept.Count)));
        return gone;
    }

    /// <summary>The net two ends of these factions talk on, by its word. An end of no faction, or none, is the sender's own net.</summary>
    public static TrafficNet NetOf(int sender, int receiver, string word) =>
        receiver < 0 || receiver == sender ? new TrafficNet(sender, sender, word) : new TrafficNet(Math.Min(sender, receiver), Math.Max(sender, receiver), word);

    /// <summary>Where in a band a net sits, in MHz, on a channel of its own: the same for as long as the net is. A listener who found it once finds it there again.</summary>
    public static double FrequencyMHz(TrafficNet net, double lowMHz, double highMHz, double channelHz)
    {
        if (highMHz <= lowMHz) return lowMHz;
        double step = Math.Max(channelHz, 1.0) / 1e6;
        int channels = Math.Max(1, (int)((highMHz - lowMHz) / step));
        int at = Math.Min(channels - 1, (int)(Share(net.Key, (uint)Math.Round(lowMHz * 1000.0)) * channels));
        return lowMHz + (at + 0.5) * step;
    }

    /// <summary>
    /// The band a net takes for a part of the day (SI1; the owner's card si-net-band): the one that carries on the most of the looks taken, and of those that carry alike the one with the most to
    /// spare. -1 where none ever carries.
    /// </summary>
    /// <param name="margins">For each band, the margin in dB at each look; not a number, or below nought, where it does not carry.</param>
    public static int BestBand(IReadOnlyList<IReadOnlyList<double>> margins)
    {
        int best = -1, most = 0;
        double spare = 0.0;
        for (int band = 0; band < margins.Count; band++)
        {
            int carries = 0;
            double sum = 0.0;
            foreach (double margin in margins[band])
            {
                if (!(margin >= 0.0)) continue;
                carries++;
                // Beyond 30 dB nobody is the better for more.
                sum += Math.Min(margin, 30.0);
            }
            if (carries == 0 || carries < most || carries == most && sum <= spare) continue;
            (best, most, spare) = (band, carries, sum);
        }
        return best;
    }

    /// <summary>The level of protection an entry takes: the lower of what its kind asks for and the most its faction can do, by their places in the order.</summary>
    public static int Protection(int asked, int able) => Math.Max(0, Math.Min(asked, able));
}

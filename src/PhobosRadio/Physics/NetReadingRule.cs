using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>What the calls of a net say about it (docs/development/signals-intelligence-desk.md, SI28). Saved by name: never rename one.</summary>
public enum NetReading
{
    /// <summary>Too few hours listened, or too few calls heard, to say anything.</summary>
    TooEarly,
    Usual,
    /// <summary>At least twice the calls that would be usual.</summary>
    Busy,
    /// <summary>At most half of them.</summary>
    Quiet,
    /// <summary>None at all, where several were due.</summary>
    Silent,
    /// <summary>Never heard before, on air that was listened to for a good while.</summary>
    New,
}

/// <summary>A net as the listeners' own record has it: calls heard lately and before that, and the hours somebody listened where it could be heard, lately and before that.</summary>
public readonly record struct NetCounts(int Recent, int Earlier, double RecentHours, double EarlierHours);

/// <summary>What a net's record says: the reading, how often luck alone would give it, and how many calls would have been usual lately.</summary>
public readonly record struct NetRead(NetReading What, double Chance, double Due);

/// <summary>Whether a change is told, and how.</summary>
public enum NetTelling
{
    Nothing,
    /// <summary>Back to usual: nobody is told, and the next change is news again.</summary>
    Settled,
    /// <summary>A line of the day's one report.</summary>
    Line,
    /// <summary>A net that carries orders: told at once.</summary>
    AtOnce,
}

/// <summary>
/// The one rule for reading traffic, game-free (docs/development/signals-intelligence-desk.md, SI28; slice si-s3): how a net's calls lately compare with what it usually sends, from the calls
/// that were heard and the hours that were listened, and from nothing else. No words of any call are needed, and there are no dice.
/// <para>The sum: were a net as busy lately as before, each of its calls would fall in the late hours with the chance q, the late hours' share of all the hours listened. So the number that did is
/// a binomial one, and how often luck alone gives so many, or so few, is its tail. It takes calls as sent apart from one another, which real operators' are not quite [a simplification].</para>
/// </summary>
public static class NetReadingRule
{
    /// <summary>The time the record is kept by: four parts to a day, in ticks.</summary>
    public const int SlotTicks = 15000;
    /// <summary>How many of the parts count as lately (the one under way among them), and how many are kept in all: a day, and a quadrum.</summary>
    public const int RecentSlots = 4, KeptSlots = 60;

    const double TicksPerHour = 2500.0;

    /// <summary>Busy from this many times the usual, quiet at this share of it [authored].</summary>
    public const double BusyTimes = 2.0, QuietShare = 0.5;
    /// <summary>The fewest calls that make a net busy or new, and how many must have been due before their absence, or their number, says anything [authored].</summary>
    public const int LeastBusy = 3;
    public const double DueToMiss = 3.0, DueToCompare = 2.5;
    /// <summary>The fewest hours listened before the late ones, for there to be a usual [authored].</summary>
    public const double LeastEarlierHours = 12.0;

    public static int SlotOf(int tick) => tick >= 0 ? tick / SlotTicks : (tick - SlotTicks + 1) / SlotTicks;

    /// <summary>The first part of the day that counts as lately.</summary>
    public static int RecentFrom(int now) => SlotOf(now) - RecentSlots + 1;

    /// <summary>The oldest part still kept.</summary>
    public static int KeptFrom(int now) => SlotOf(now) - KeptSlots + 1;

    // ---- What was listened to, in words the record keeps ----

    /// <summary>Everything but shortwave: a station, a tall mast.</summary>
    public const string Near = "near";
    const char ByWord = '|', ByNet = '=';

    /// <summary>One band with only calls of one sort written down.</summary>
    public static string BandAndWord(string band, string word) => word.Length == 0 ? band : band + ByWord + word;

    /// <summary>One net, followed from band to band.</summary>
    public static string OneNet(TrafficNet net) => ByNet + net.Faction.ToString() + "/" + net.Other + "/" + net.Word;

    /// <summary>Whether listening so could have heard a net that has been heard on these bands.</summary>
    public static bool Covers(string what, IReadOnlyList<string> bands, TrafficNet net)
    {
        if (what.Length > 0 && what[0] == ByNet) return what == OneNet(net);
        int cut = what.IndexOf(ByWord);
        if (cut >= 0 && what.Substring(cut + 1) != net.Word) return false;
        string band = cut >= 0 ? what.Substring(0, cut) : what;
        for (int i = 0; i < bands.Count; i++)
            if (bands[i] == band) return true;
        return false;
    }

    /// <summary>
    /// The hours somebody listened where a net could be heard, lately and before that, from the parts of days kept. Two ways of listening at once count no more than the time that passed.
    /// </summary>
    /// <param name="listened">Part of a day, what was listened to, and for how many ticks.</param>
    public static (double Recent, double Earlier) Hours(IEnumerable<(int Slot, string What, int Ticks)> listened, IReadOnlyList<string> bands, TrafficNet net, int now)
    {
        var parts = new Dictionary<int, int>();
        int kept = KeptFrom(now), lately = RecentFrom(now);
        foreach ((int slot, string what, int ticks) in listened)
        {
            if (slot < kept || !Covers(what, bands, net)) continue;
            parts.TryGetValue(slot, out int had);
            parts[slot] = Math.Min(SlotTicks, had + ticks);
        }
        double recent = 0.0, earlier = 0.0;
        foreach (KeyValuePair<int, int> part in parts)
            if (part.Key >= lately) recent += part.Value;
            else earlier += part.Value;
        return (recent / TicksPerHour, earlier / TicksPerHour);
    }

    // ---- The sum ----

    /// <summary>The chance of <paramref name="k"/> or more out of <paramref name="n"/>, each with the chance <paramref name="q"/>.</summary>
    public static double AtLeast(int n, int k, double q) => k <= 0 ? 1.0 : k > n ? 0.0 : Math.Min(1.0, Sum(n, k, n, q));

    /// <summary>The chance of <paramref name="k"/> or fewer.</summary>
    public static double AtMost(int n, int k, double q) => k < 0 ? 0.0 : k >= n ? 1.0 : Math.Min(1.0, Sum(n, 0, k, q));

    static double Sum(int n, int from, int to, double q)
    {
        if (q <= 0.0) return from == 0 ? 1.0 : 0.0;
        if (q >= 1.0) return to >= n ? 1.0 : 0.0;
        double sum = 0.0, logQ = Math.Log(q), logP = Math.Log(1.0 - q), choose = 0.0;
        // By logarithms, so that hundreds of calls neither overflow nor vanish.
        for (int i = 0; i <= to; i++)
        {
            if (i > 0) choose += Math.Log(n - i + 1) - Math.Log(i);
            if (i >= from) sum += Math.Exp(choose + i * logQ + (n - i) * logP);
        }
        return sum;
    }

    /// <summary>What a net's record says of it.</summary>
    public static NetRead Read(NetCounts seen)
    {
        double hours = seen.RecentHours + seen.EarlierHours;
        if (seen.EarlierHours < LeastEarlierHours || seen.RecentHours <= 0.0) return new NetRead(NetReading.TooEarly, 1.0, 0.0);
        double due = seen.Earlier / seen.EarlierHours * seen.RecentHours, q = seen.RecentHours / hours;
        int all = seen.Recent + seen.Earlier;
        if (seen.Recent >= LeastBusy && seen.Recent >= BusyTimes * due)
            return new NetRead(seen.Earlier == 0 ? NetReading.New : NetReading.Busy, AtLeast(all, seen.Recent, q), due);
        if (seen.Recent == 0 && due >= DueToMiss) return new NetRead(NetReading.Silent, AtMost(all, 0, q), due);
        if (due < DueToCompare) return new NetRead(NetReading.TooEarly, 1.0, due);
        return seen.Recent <= QuietShare * due ? new NetRead(NetReading.Quiet, AtMost(all, seen.Recent, q), due) : new NetRead(NetReading.Usual, 1.0, due);
    }

    /// <summary>
    /// What is told of a reading (the owner's card si-desk-sure): a change that luck alone gives less often than <paramref name="line"/> is a line of the day's report, and one of a net that
    /// carries orders is told at once from <paramref name="orders"/>. What was told already is never told again until the net has been usual in between.
    /// </summary>
    /// <param name="told">What was told of it last, or <see cref="NetReading.Usual"/>.</param>
    public static NetTelling Tell(NetRead read, NetReading told, bool carriesOrders, double line, double orders)
    {
        // A side that was busy and says next to nothing again has settled, though too little is due to call it usual. Silence ends only when it is heard.
        if (read.What == NetReading.TooEarly) return told is NetReading.Busy or NetReading.New && read.Due > 0.0 ? NetTelling.Settled : NetTelling.Nothing;
        if (read.What == NetReading.Usual) return told == NetReading.Usual ? NetTelling.Nothing : NetTelling.Settled;
        // A net that was new and is still as busy is no second piece of news.
        if (read.What == told || told == NetReading.New && read.What == NetReading.Busy) return NetTelling.Nothing;
        if (carriesOrders && read.What != NetReading.Quiet) return read.Chance < orders ? NetTelling.AtOnce : NetTelling.Nothing;
        return read.Chance < line ? NetTelling.Line : NetTelling.Nothing;
    }

    /// <summary>Whether a net first heard at a tick is still new to the colony: within so many ticks of its first call.</summary>
    public static bool StillNew(int first, int now, int forTicks) => first <= now && now - first <= forTicks;

    // ---- The desk's own ear ----

    /// <summary>The place in a list of bands that somebody going through them all is on at a tick: so long on each, then the next, round and round. -1 with none.</summary>
    public static int ScanAt(int tick, int bands, int dwellTicks, int startsAt)
    {
        if (bands <= 0) return -1;
        int step = (tick - startsAt) / dwellTicks;
        return (step % bands + bands) % bands;
    }

    /// <summary>Whether an hour of the day is within a watch's hours; from and to alike mean the whole day.</summary>
    public static bool InHours(double hour, int from, int to) => from == to || (from < to ? hour >= from && hour < to : hour >= from || hour < to);

    /// <summary>How many lists of numbers a side's station reads out in a day (NS2; the owner's card N1, "By real events"): a few always, more for each war it fights and each attack it plans.</summary>
    public static int NumberLists(int wars, int plans, int usual, int perWar, int perPlan, int most) => Math.Min(most, usual + Math.Max(0, wars) * perWar + Math.Max(0, plans) * perPlan);
}

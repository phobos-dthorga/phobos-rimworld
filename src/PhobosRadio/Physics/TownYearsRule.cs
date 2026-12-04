using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>What happened in a town, as its strip of years shows it (Radio 0.214.0).</summary>
public enum TownDid
{
    /// <summary>A part of its radio was silent, from a day to a day.</summary>
    Silent,
    /// <summary>It bought a part by itself, with the colony's help, or had it from the colony.</summary>
    Bought,
    Helped,
    Given,
    /// <summary>New owners took a part away.</summary>
    Taken,
    /// <summary>It has other owners.</summary>
    Owners,
    /// <summary>Something came down on it from the air.</summary>
    Struck,
    /// <summary>The colony gave it something worth so much silver; its trade with the colony put so much by; somebody of the colony's mended its radio.</summary>
    Gift,
    Trade,
    Mended,
}

/// <summary>One thing on a town's strip of years: when, by game days (both the same for what did not last), whether the colony knows, and what it is about: a part's Def name, a name, or an amount.</summary>
public readonly record struct TownLineDid(TownDid Kind, int Day, int Until, bool Known, string About);

/// <summary>How far along a town's savings were, in hundredths of what it saved for: a figure every <see cref="TownYearsRule.Step"/> days from a day on; -1 where the colony did not know.</summary>
public sealed record TownLineCurve(int First, IReadOnlyList<int> Shares);

/// <summary>
/// What a town's strip of years keeps (Radio 0.214.0; docs/development/history-views.md, HV3), and how it stands in the town's line of the save: "did Silent 812-830* HF, Gift 905* 340; curve 810 0 4 9 14".
/// Game-free.
/// </summary>
public static class TownYearsRule
{
    /// <summary>Days between two figures of the savings, how many are kept (six years), and how many things of one town (authored).</summary>
    public const int Step = 5, MostShares = 72, MostDid = 60;

    static bool OfPart(TownDid kind) => kind is TownDid.Silent or TownDid.Bought or TownDid.Helped or TownDid.Given or TownDid.Taken;

    static bool Small(TownDid kind) => kind is TownDid.Gift or TownDid.Trade;

    /// <summary>
    /// Adds what happened, in its order of time. Gifts, and trade, within <see cref="Step"/> days are one. Over the limit the oldest gift or trade goes, and the oldest of all only where there is none.
    /// </summary>
    public static void Add(List<TownLineDid> did, TownLineDid one)
    {
        if (Small(one.Kind))
        {
            int at = did.FindLastIndex(each => each.Kind == one.Kind);
            if (at >= 0 && one.Day - did[at].Day < Step)
            {
                did[at] = did[at] with { About = Text(Amount(did[at].About) + Amount(one.About)) };
                return;
            }
        }
        int place = did.Count;
        while (place > 0 && did[place - 1].Day > one.Day) place--;
        did.Insert(place, one);
        if (did.Count <= MostDid) return;
        int small = did.FindIndex(static each => Small(each.Kind));
        did.RemoveAt(small >= 0 ? small : 0);
    }

    public static int Amount(string about) => int.TryParse(about, NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) ? amount : 0;

    /// <summary>The colony has found out about a part, or (with null) about everything.</summary>
    public static bool Learn(List<TownLineDid> did, string? part)
    {
        bool any = false;
        for (int i = 0; i < did.Count; i++)
        {
            if (did[i].Known || part != null && did[i].About != part) continue;
            did[i] = did[i] with { Known = true };
            any = true;
        }
        return any;
    }

    /// <summary>The savings with today's figure, if one is due; the same as before if none is. <paramref name="share"/> is null while the colony does not know.</summary>
    public static TownLineCurve? Add(TownLineCurve? curve, int today, double? share)
    {
        int now = share is { } along ? (int)Math.Round(Math.Clamp(along, 0.0, 1.0) * 100.0) : -1;
        if (curve == null || curve.Shares.Count == 0) return now < 0 ? null : new TownLineCurve(today, new[] { now });
        int place = (today - curve.First) / Step;
        if (today < curve.First || place < curve.Shares.Count) return curve;
        List<int> shares = curve.Shares.ToList();
        // Days nobody looked at are a gap; after longer than is kept it begins again.
        if (place >= shares.Count + MostShares) return now < 0 ? null : new TownLineCurve(today, new[] { now });
        while (shares.Count < place) shares.Add(-1);
        shares.Add(now);
        int over = Math.Max(0, shares.Count - MostShares), first = curve.First + over * Step;
        shares.RemoveRange(0, over);
        return shares.TrueForAll(static each => each < 0) ? null : new TownLineCurve(first, shares);
    }

    // ---- In the save ----

    public static string Write(IReadOnlyList<TownLineDid> did) => string.Join(", ", did.Select(static each =>
        each.Kind + " " + Text(each.Day) + (each.Until > each.Day ? "-" + Text(each.Until) : "") + (each.Known ? "*" : "")
        + (each.About.Length == 0 ? "" : " " + (OfPart(each.Kind) ? TownLineRule.ShortPart(each.About) : TownLineRule.Clean(each.About)))));

    public static List<TownLineDid> Read(string text)
    {
        var did = new List<TownLineDid>();
        foreach (string each in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            string[] words = each.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2 || !Enum.TryParse(words[0], out TownDid kind) || !Enum.IsDefined(kind)) continue;
            string[] days = words[1].TrimEnd('*').Split('-');
            if (!Number(days[0], out int day)) continue;
            int until = days.Length > 1 && Number(days[1], out int last) ? last : day;
            string about = words.Length > 2 ? words[2] : "";
            did.Add(new TownLineDid(kind, day, until, words[1].EndsWith('*'), about.Length > 0 && OfPart(kind) ? TownLineRule.FullPart(about) : about));
        }
        return did;
    }

    public static string Write(TownLineCurve curve) => Text(curve.First) + string.Concat(curve.Shares.Select(static each => " " + (each < 0 ? "-" : Text(each))));

    public static TownLineCurve? ReadCurve(string text)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words.Length < 2 || !Number(words[0], out int first) ? null
            : new TownLineCurve(first, words.Skip(1).Select(static word => Number(word, out int share) ? Math.Clamp(share, 0, 100) : -1).ToList());
    }

    static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    static bool Number(string text, out int number) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    // ---- On the strip ----

    /// <summary>The day the strip begins: at least a year ago, at most ten, and a little before the first thing on it.</summary>
    public static int From(int today, IEnumerable<int> days)
    {
        int first = days.DefaultIfEmpty(today).Min(), year = (int)TownChangeRule.DaysPerYear;
        return Math.Max(today - 10 * year, Math.Min(today - year, first - Math.Max(2, (today - first) / 40)));
    }

    /// <summary>How many days apart the strip's upright lines are, so there are few enough to read.</summary>
    public static int Every(int days) => days <= 90 ? 15 : days <= 180 ? 30 : days <= 420 ? 60 : days <= 840 ? 120 : 300;
}

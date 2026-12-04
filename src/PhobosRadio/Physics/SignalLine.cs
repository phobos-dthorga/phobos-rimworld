using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Radio.Physics;

/// <summary>What a signal was in one hour: whether anybody looked, and by how much it was heard, in dB over what it needed. Not a number where nothing got through.</summary>
public readonly record struct SignalHour(bool Looked, double MarginDb)
{
    public bool Heard => Looked && !double.IsNaN(MarginDb);
}

/// <summary>How often a signal was heard in one hour of the day: on so many of the days somebody looked, and by how much on those it was heard.</summary>
public readonly record struct SignalOfDay(int Looked, int Heard, double MarginDb)
{
    public double Share => Looked == 0 ? 0.0 : Heard / (double)Looked;
}

/// <summary>
/// How well something was heard, hour by hour, over the last <see cref="Keep"/> hours (Radio 0.215.0; docs/development/history-views.md, HV4). One letter an hour in the save, in steps of
/// <see cref="StepDb"/>: "19488 A--.Cdd". An hour nobody looked in stays one: it is never taken for a silence. Game-free.
/// </summary>
public sealed class SignalLine
{
    /// <summary>How many hours are kept: a season (authored). What a letter is worth, and what the first one stands for (authored).</summary>
    public const int Keep = 15 * 24;
    public const double StepDb = 2.0, LeastDb = -30.0;
    /// <summary>For so many hours what was last heard still stands where nobody looked again: a home asks after each faction in turn, not all of them each hour.</summary>
    public const int Stands = 2;

    const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
    const char NotLooked = '.', Silent = '-';

    readonly List<char> hours = new();

    /// <summary>The last hour that was looked in; the first that is kept.</summary>
    public int Last { get; private set; }
    public int First => Last - hours.Count + 1;
    public int Count => hours.Count;

    /// <summary>
    /// What was heard in an hour, with how many dB to spare, or null for nothing. The best of an hour stays. An hour before the last is left out. True where something changed.
    /// </summary>
    public bool Add(int hour, double? marginDb)
    {
        char now = marginDb is { } db && !double.IsNaN(db) ? Letter(db) : Silent;
        if (hours.Count == 0)
        {
            hours.Add(now);
            Last = hour;
            return true;
        }
        if (hour < Last) return false;
        if (hour == Last)
        {
            char was = hours[hours.Count - 1];
            if (Rank(now) <= Rank(was)) return false;
            hours[hours.Count - 1] = now;
            return true;
        }
        if (hour - Last >= Keep) hours.Clear();
        else for (int missed = Last + 1; missed < hour; missed++) hours.Add(NotLooked);
        hours.Add(now);
        Last = hour;
        if (hours.Count > Keep) hours.RemoveRange(0, hours.Count - Keep);
        return true;
    }

    /// <summary>What it was in an hour. One nobody looked in has what was last known, for <see cref="Stands"/> hours.</summary>
    public SignalHour At(int hour)
    {
        for (int at = hour; at >= hour - Stands; at--)
        {
            if (at < First || at > Last || hours.Count == 0) continue;
            char letter = hours[at - First];
            if (letter != NotLooked) return new SignalHour(true, letter == Silent ? double.NaN : LeastDb + StepDb * Letters.IndexOf(letter));
        }
        return new SignalHour(false, double.NaN);
    }

    /// <summary>The hours of the day, each with how often it was heard then; <paramref name="hourOfDay"/> says which of them an hour was where the listener is.</summary>
    public SignalOfDay[] ByHourOfDay(Func<int, int> hourOfDay)
    {
        var looked = new int[24];
        var heard = new int[24];
        var sum = new double[24];
        for (int i = 0; i < hours.Count; i++)
        {
            SignalHour at = hours[i] == NotLooked ? default : At(First + i);
            if (!at.Looked) continue;
            int hour = hourOfDay(First + i);
            if (hour is < 0 or > 23) continue;
            looked[hour]++;
            if (!at.Heard) continue;
            heard[hour]++;
            sum[hour] += at.MarginDb;
        }
        var days = new SignalOfDay[24];
        for (int hour = 0; hour < 24; hour++) days[hour] = new SignalOfDay(looked[hour], heard[hour], heard[hour] == 0 ? double.NaN : sum[hour] / heard[hour]);
        return days;
    }

    /// <summary>The share of the hours somebody looked in that it was heard in, since an hour.</summary>
    public double ShareHeard(int since)
    {
        int looked = 0, heard = 0;
        for (int i = Math.Max(0, since - First); i < hours.Count; i++)
        {
            if (hours[i] == NotLooked) continue;
            looked++;
            if (hours[i] != Silent) heard++;
        }
        return looked == 0 ? 0.0 : heard / (double)looked;
    }

    public string Write()
    {
        var text = new StringBuilder(Last.ToString(CultureInfo.InvariantCulture)).Append(' ');
        foreach (char letter in hours) text.Append(letter);
        return text.ToString();
    }

    /// <summary>The same read back; null for what is none.</summary>
    public static SignalLine? Read(string? text)
    {
        int gap = text?.IndexOf(' ') ?? -1;
        if (gap <= 0 || !int.TryParse(text!.Substring(0, gap), NumberStyles.Integer, CultureInfo.InvariantCulture, out int last)) return null;
        var line = new SignalLine { Last = last };
        for (int i = gap + 1; i < text.Length; i++)
            line.hours.Add(text[i] == Silent || Letters.IndexOf(text[i]) >= 0 ? text[i] : NotLooked);
        if (line.hours.Count > Keep) line.hours.RemoveRange(0, line.hours.Count - Keep);
        return line.hours.Count == 0 ? null : line;
    }

    static char Letter(double db) => Letters[(int)Math.Max(0, Math.Min(Letters.Length - 1, Math.Round((db - LeastDb) / StepDb)))];

    static int Rank(char letter) => letter switch { NotLooked => -2, Silent => -1, _ => Letters.IndexOf(letter) };
}

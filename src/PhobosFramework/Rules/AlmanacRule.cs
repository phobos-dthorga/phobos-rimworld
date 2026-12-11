using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>One place's quadrum as the almanac hears of it: who, whether the colony had heard of it, how far from its usual, and why.</summary>
public readonly record struct AlmanacPlace(string Key, string Name, bool Heard, double Gap, double Lost, EconomyCause Cause, int BoomRun);

/// <summary>A town or faction named in the year's almanac: who, whether heard of, in which quadrum of the year (0 to 3), its figure and its cause.</summary>
public sealed record AlmanacMention(string Name, bool Heard, int Quadrum, double Figure, EconomyCause Cause);

/// <summary>
/// A home's frost calendar as the almanac keeps it at the year's end (PC2): its last whole season-year's last spring frost and first autumn frost, and the usual
/// of each, as days of the game's year (0 to 59; -1 for none), with the season it usually has and the years learned. Words are written from it at display.
/// </summary>
public sealed record AlmanacFrost(string Home, FrostSeason Season, int Spring, int Autumn, int UsualSpring, int UsualAutumn, int SeasonDays, int Years);

/// <summary>
/// One game year of the living economy, as its almanac tells it (AL1, AL2, AL5; docs/development/living-economy-next.md). Gathered a quadrum at a time
/// by <see cref="AlmanacRule.Note"/> and named at the year's end by <see cref="AlmanacRule.Name"/>. Saved as one readable line.
/// </summary>
public sealed class AlmanacYear
{
    public int year;
    /// <summary>The quadrums noted so far, 0 to 4; the year is closed at 4.</summary>
    public int quadrums;
    /// <summary>What the rule named the year by (None: a quiet year), and the player's own name for it, if they gave one (the owner's card: renamable).</summary>
    public EconomyCause name;
    public string rename = "";
    /// <summary>Output above (+) or below (-) the usual, in silver, summed over every town-quadrum by its cause: what names the year.</summary>
    public readonly double[] weights = new double[Enum.GetValues(typeof(EconomyCause)).Length];
    /// <summary>The world's quadrums in hard times and in good; the world's output summed over the year.</summary>
    public int worldHard, worldGood;
    public double worldOutput;
    public AlmanacMention? worst, best, longestBoom;
    /// <summary>Factions whose times turned, oldest first, each with the verdict it turned to as its figure.</summary>
    public readonly List<AlmanacMention> turned = new();
    public int fallen, frostTowns, nuclearTowns;
    /// <summary>
    /// The year's picture (AL6): the world's output, its usual and its verdict in each quadrum of the year, 0 to 3. An output below nought is a quadrum not
    /// measured (the year began after it, or it has not come yet).
    /// </summary>
    public readonly double[] output = { -1, -1, -1, -1 }, usual = { -1, -1, -1, -1 };
    public readonly EconomyVerdict[] verdicts = new EconomyVerdict[AlmanacRule.QuadrumsAYear];
    /// <summary>The colony's homes' frost calendars as they stood when the year was told (PC2, Radio 0.383.0): a twelfth field of its line.</summary>
    public readonly List<AlmanacFrost> frosts = new();

    public string Title => rename.Length > 0 ? rename : name.ToString();

    public string ToLine()
    {
        var line = new StringBuilder();
        line.Append(year.ToString(CultureInfo.InvariantCulture)).Append('|').Append(quadrums).Append('|').Append((int)name).Append('|').Append(Clean(rename));
        line.Append('|').Append(string.Join(";", weights.Select(N)));
        line.Append('|').Append(worldHard).Append(';').Append(worldGood).Append(';').Append(N(worldOutput)).Append(';').Append(fallen).Append(';')
            .Append(frostTowns).Append(';').Append(nuclearTowns);
        line.Append('|').Append(Mention(worst)).Append('|').Append(Mention(best)).Append('|').Append(Mention(longestBoom));
        line.Append('|').Append(string.Join("^", turned.Select(Mention)));
        line.Append('|').Append(string.Join(";", output.Select(N).Concat(usual.Select(N)).Concat(verdicts.Select(static v => ((int)v).ToString(CultureInfo.InvariantCulture)))));
        line.Append('|').Append(string.Join("^", frosts.Select(static f => string.Join(";", Clean(f.Home), (int)f.Season, f.Spring, f.Autumn, f.UsualSpring, f.UsualAutumn,
            f.SeasonDays, f.Years))));
        return line.ToString();
    }

    public static AlmanacYear? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        string[] f = line!.Split('|');
        if (f.Length < 10 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)) return null;
        var y = new AlmanacYear { year = year, quadrums = Math.Clamp(I(f[1]), 0, AlmanacRule.QuadrumsAYear), rename = f[3] };
        y.name = (EconomyCause)Math.Clamp(I(f[2]), 0, y.weights.Length - 1);
        string[] w = f[4].Split(';');
        for (int i = 0; i < Math.Min(w.Length, y.weights.Length); i++) y.weights[i] = D(w[i]);
        string[] s = f[5].Split(';');
        if (s.Length >= 6) (y.worldHard, y.worldGood, y.worldOutput, y.fallen, y.frostTowns, y.nuclearTowns) = (I(s[0]), I(s[1]), D(s[2]), I(s[3]), I(s[4]), I(s[5]));
        (y.worst, y.best, y.longestBoom) = (ReadMention(f[6]), ReadMention(f[7]), ReadMention(f[8]));
        foreach (string each in f[9].Split('^'))
            if (ReadMention(each) is { } turned) y.turned.Add(turned);
        // The picture's figures, since Radio 0.380.0: a year written before keeps its quadrums unmeasured.
        string[] p = f.Length > 10 ? f[10].Split(';') : Array.Empty<string>();
        if (p.Length >= 3 * AlmanacRule.QuadrumsAYear)
            for (int q = 0; q < AlmanacRule.QuadrumsAYear; q++)
                (y.output[q], y.usual[q], y.verdicts[q]) = (D(p[q]), D(p[AlmanacRule.QuadrumsAYear + q]),
                    (EconomyVerdict)Math.Clamp(I(p[2 * AlmanacRule.QuadrumsAYear + q]), 0, Enum.GetValues(typeof(EconomyVerdict)).Length - 1));
        // The homes' frost calendars, since Radio 0.383.0.
        if (f.Length > 11)
            foreach (string each in f[11].Split('^'))
                if (each.Split(';') is { Length: >= 8 } h && h[0].Length > 0)
                    y.frosts.Add(new AlmanacFrost(h[0], (FrostSeason)Math.Clamp(I(h[1]), 0, Enum.GetValues(typeof(FrostSeason)).Length - 1), Day(h[2]), Day(h[3]), Day(h[4]),
                        Day(h[5]), Math.Max(0, I(h[6])), Math.Max(0, I(h[7]))));
        return y;
    }

    static string Mention(AlmanacMention? m) => m == null ? "" : string.Join(";", Clean(m.Name), m.Heard ? "1" : "0", m.Quadrum.ToString(CultureInfo.InvariantCulture), N(m.Figure), ((int)m.Cause).ToString(CultureInfo.InvariantCulture));

    static AlmanacMention? ReadMention(string text)
    {
        string[] p = text.Split(';');
        return p.Length < 5 || p[0].Length == 0 ? null
            : new AlmanacMention(p[0], p[1] == "1", I(p[2]), D(p[3]), (EconomyCause)Math.Clamp(I(p[4]), 0, Enum.GetValues(typeof(EconomyCause)).Length - 1));
    }

    /// <summary>A name kept in a line: the line's own marks taken out.</summary>
    static string Clean(string text) => text.Replace('|', '/').Replace(';', ',').Replace('^', ' ');

    static string N(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
    static int Day(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int day) && day >= 0 && day < FrostCalendarRule.DaysAYear ? day : -1;
    static int I(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    static double D(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0;
}

/// <summary>
/// The almanac's arithmetic, game-free (AL1, AL2; docs/development/living-economy-next.md, the owner's answers of 10 Dec 2026). <b>No dice</b>: every line
/// is a measured figure, and the year is named by the cause that moved the most silver, world-wide. Ties go to the earlier cause in the enum's order.
/// </summary>
public static class AlmanacRule
{
    public const int QuadrumsAYear = 4;
    /// <summary>Years kept by default (the owner's answer: the last 20); since Framework 0.616.0 the player's setting chooses, from
    /// <see cref="YearsKeptPresets"/> (the owner's card of 11 Dec 2026). The colony gazette's archive follows the same number.</summary>
    public const int YearsKept = 20;
    /// <summary>The years a player may choose to keep [A].</summary>
    public static readonly int[] YearsKeptPresets = { 10, 20, 40, 100 };
    /// <summary>A year whose largest cause moved less than this share of the world's output is a quiet year [A].</summary>
    public const double QuietShare = 0.005;

    /// <summary>
    /// One quadrum of the year noted: the world's verdict and output, every town measured (its gap and the silver it lost or gained against its usual,
    /// by cause), the factions that turned, and towns fallen and struck. The places' heard flags are kept, so a far town the colony never heard of is
    /// told as one (AL5). <paramref name="worldUsual"/> is the world's usual output, for the year's picture (AL6).
    /// </summary>
    public static void Note(AlmanacYear y, EconomyVerdict world, double worldOutput, IEnumerable<AlmanacPlace> towns,
        IEnumerable<(string Name, bool Heard, EconomyVerdict To)> turned, int fallen, double worldUsual = 0)
    {
        int q = y.quadrums;
        if (q < QuadrumsAYear) (y.output[q], y.usual[q], y.verdicts[q]) = (Math.Max(0, worldOutput), Math.Max(0, worldUsual), world);
        if (world == EconomyVerdict.Recession) y.worldHard++;
        else if (world == EconomyVerdict.Boom) y.worldGood++;
        y.worldOutput += Math.Max(0, worldOutput);
        foreach (AlmanacPlace town in towns)
        {
            if (town.Cause != EconomyCause.None) y.weights[(int)town.Cause] += town.Lost;
            if (town.Cause == EconomyCause.Frost) y.frostTowns++;
            if (town.Cause == EconomyCause.Nuclear) y.nuclearTowns++;
            if (y.worst == null || town.Gap < y.worst.Figure) y.worst = new(town.Name, town.Heard, q, town.Gap, town.Cause);
            if (y.best == null || town.Gap > y.best.Figure) y.best = new(town.Name, town.Heard, q, town.Gap, town.Cause);
            if (town.BoomRun > 0 && (y.longestBoom == null || town.BoomRun > y.longestBoom.Figure))
                y.longestBoom = new(town.Name, town.Heard, q, town.BoomRun, town.Cause);
        }
        foreach ((string name, bool heard, EconomyVerdict to) in turned) y.turned.Add(new(name, heard, q, (int)to, EconomyCause.None));
        y.fallen += Math.Max(0, fallen);
        y.quadrums = Math.Min(QuadrumsAYear, q + 1);
        if (y.quadrums == QuadrumsAYear) y.name = Name(y);
    }

    /// <summary>The cause the year is named by: the one that moved the most silver either way, or None for a quiet year.</summary>
    public static EconomyCause Name(AlmanacYear y)
    {
        int found = 0;
        for (int i = 1; i < y.weights.Length; i++)
            if (Math.Abs(y.weights[i]) > Math.Abs(y.weights[found]) || found == 0 && y.weights[i] != 0) found = i;
        return found == 0 || Math.Abs(y.weights[found]) < QuietShare * Math.Max(1.0, y.worldOutput) ? EconomyCause.None : (EconomyCause)found;
    }

    /// <summary>A closed year added to the kept ones, newest last, the oldest let go past <paramref name="kept"/> years (at least one).</summary>
    public static void Keep(List<AlmanacYear> years, AlmanacYear closed, int kept = YearsKept)
    {
        years.Add(closed);
        while (years.Count > Math.Max(1, kept)) years.RemoveAt(0);
    }
}

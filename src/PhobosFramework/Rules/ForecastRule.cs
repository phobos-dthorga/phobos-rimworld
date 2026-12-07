using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a sky means to somebody outdoors, mildest first.</summary>
public enum SkyKind
{
    Fair,
    Cloud,
    Fog,
    Dust,
    Rain,
    Snow,
    Storm,
}

/// <summary>One weather as a rule sees it: how long it lasts, the temperatures it can be in, and how common it is here now (the game's own figures).</summary>
public sealed class SkySort
{
    public string id = "";
    public SkyKind kind;
    public int shortest, longest;
    public double coldest = double.MinValue, warmest = double.MaxValue;
    /// <summary>Whether it can follow itself.</summary>
    public bool repeatable;
    /// <summary>How common it is, unscaled; none is never chosen.</summary>
    public double odd;
    /// <summary>It is not chosen before this tick: storms in a colony's first days, and rain for a while after a flashstorm.</summary>
    public int notBefore;

    public bool Bears(double temperature) => temperature >= coldest && temperature <= warmest;
}

/// <summary>A weather and its time. Where it was chosen, the temperature it was chosen at.</summary>
public sealed class HeldSky
{
    public string id = "";
    /// <summary>When it begins, and the length rolled for it. It ends sooner where the temperature leaves its range (<see cref="SkyPlace.Ends"/>).</summary>
    public int begins, lasts, ends;
    public double degrees;
    /// <summary>The tick it was chosen for: <see cref="begins"/> may move after that.</summary>
    public int chosenFor;
}

/// <summary>A place's weather for a while: its sorts by the odds they have now, and its temperature at any time.</summary>
public sealed class SkyPlace
{
    public readonly IReadOnlyDictionary<string, SkySort> Sorts;
    public readonly Func<int, double> TemperatureAt;
    readonly List<SkySort> likely = new();

    public SkyPlace(IReadOnlyDictionary<string, SkySort> sorts, Func<int, double> temperatureAt)
    {
        Sorts = sorts;
        TemperatureAt = temperatureAt;
        foreach (SkySort sort in sorts.Values)
            if (sort.odd > 0) likely.Add(sort);
    }

    /// <summary>When a weather ends, as the game would end it: at its length, or past a quarter of it once the temperature leaves its range. Looked at by the hour, and then to the
    /// tick, as what may follow hangs on the temperature at that very moment: just below freezing it is too cold for rain and still too warm for snow.</summary>
    /// <param name="age">How long it has lasted already. The hours gone by are not judged: the game has, and it lives.</param>
    public int Ends(SkySort sort, int begins, int lasts, int age = 0)
    {
        if (sort.coldest <= -900 && sort.warmest >= 900) return begins + lasts;
        int first = (int)(lasts * ForecastRule.CutShare), bears = -1;
        // The same hours of it each time, so that a short dip below freezing is not seen at one look and missed at the next.
        if (age > first) (first, bears) = (first + (age - first + ForecastRule.TicksPerHour - 1) / ForecastRule.TicksPerHour * ForecastRule.TicksPerHour, age - 1);
        for (int at = first; at < lasts; bears = at, at += ForecastRule.TicksPerHour)
        {
            if (sort.Bears(TemperatureAt(begins + at))) continue;
            if (bears < 0) return begins + at;
            while (at - bears > 1)
            {
                int middle = (bears + at) / 2;
                if (sort.Bears(TemperatureAt(begins + middle))) bears = middle;
                else at = middle;
            }
            return begins + at;
        }
        return begins + lasts;
    }

    /// <summary>The game's own choice of the weather after another: by the odds, among those that can be in that temperature and may follow it. <paramref name="roll"/> gives 0 to 1.</summary>
    public HeldSky? Next(string last, int begins, Func<double> roll)
    {
        double degrees = TemperatureAt(begins), all = 0;
        foreach (SkySort sort in likely)
            if (MayFollow(sort, last, degrees, begins)) all += sort.odd;
        if (all <= 0) return null;
        double left = roll() * all;
        SkySort? chosen = null;
        foreach (SkySort sort in likely)
        {
            if (!MayFollow(sort, last, degrees, begins)) continue;
            chosen = sort;
            left -= sort.odd;
            if (left < 0) break;
        }
        int lasts = Math.Max(ForecastRule.TicksPerHour / 5, chosen!.shortest + (int)((chosen.longest - chosen.shortest) * roll()));
        return new HeldSky { id = chosen.id, begins = begins, lasts = lasts, ends = Ends(chosen, begins, lasts), degrees = degrees, chosenFor = begins };
    }

    static bool MayFollow(SkySort sort, string last, double degrees, int at) => (sort.repeatable || sort.id != last) && MayBegin(sort, degrees, at);

    static bool MayBegin(SkySort sort, double degrees, int at) => at >= sort.notBefore && sort.Bears(degrees);

    /// <summary>Adds weathers one after another until <paramref name="until"/>. The first follows <paramref name="last"/> at <paramref name="from"/>.</summary>
    public void Extend(List<HeldSky> held, int from, string last, int until, Func<double> roll)
    {
        if (held.Count > 0) (from, last) = (held[^1].ends, held[^1].id);
        // Never more than this many, whatever lengths a mod gives its weathers.
        while (from < until && held.Count < 60 && Next(last, from, roll) is { } next)
        {
            held.Add(next);
            (from, last) = (next.ends, next.id);
        }
    }

    /// <summary>Moves what is held to follow on from another end of the weather there is now. The weathers stay as they were chosen.</summary>
    public void FollowOn(List<HeldSky> held, int from)
    {
        foreach (HeldSky sky in held)
        {
            sky.begins = from;
            from = sky.ends = Ends(Sorts[sky.id], from, sky.lasts);
        }
    }

    /// <summary>Lets go of the first weather that would no longer be chosen from the same ones, and of all after it: where they begin hangs on how long those before them
    /// last, so letting go of the earlier ones too would favour some. Returns where it stopped, or -1 where all still stand.</summary>
    public int LetGo(List<HeldSky> held)
    {
        int first = held.FindIndex(sky => !SameChoice(sky, TemperatureAt(sky.begins)));
        if (first >= 0) held.RemoveRange(first, held.Count - first);
        return first;
    }

    /// <summary>Whether a weather chosen early would still have been chosen from the same ones: the temperature and the time it begins at let in and keep out the same
    /// sorts. Judged by the choice and never by the weather itself, so letting go favours none.</summary>
    public bool SameChoice(HeldSky sky, double degrees)
    {
        foreach (SkySort sort in likely)
            if (MayBegin(sort, degrees, sky.begins) != MayBegin(sort, sky.degrees, sky.chosenFor)) return false;
        return true;
    }

    /// <summary>The odds as they are, adding up to 1, to tell later whether they have changed (<see cref="ForecastRule.Apart"/>).</summary>
    public Dictionary<string, double> Odds()
    {
        double all = 0;
        foreach (SkySort sort in likely) all += sort.odd;
        var odds = new Dictionary<string, double>();
        foreach (SkySort sort in likely) odds[sort.id] = sort.odd / all;
        return odds;
    }
}

/// <summary>
/// What a station sees of the weathers to come: the true ones up to some point, and from there others that might as well have been. Where it loses the thread is rolled
/// once for each change of the weather and moves further off as time brings the true ones nearer, so a forecast grows surer until the sky changes.
/// </summary>
public sealed class SkyView
{
    /// <summary>0 to 1: the first weather that begins where the station's skill is no more than this is the first it has wrong, if only by chance.</summary>
    public double blind = 1;
    /// <summary>How many of the true ones it has, and what it sees after them.</summary>
    public int shared = -1;
    public List<HeldSky> guessed = new();

    public void Lose(double roll)
    {
        blind = roll;
        shared = -1;
    }

    /// <summary>What was held from this one on is gone: it looks again at the rest, no better and no worse than it did.</summary>
    public void Changed(int from)
    {
        if (from < shared) shared = -1;
    }

    /// <summary>Looks again: more of the true ones where they have come near enough, and guesses out to <paramref name="until"/>.</summary>
    public void Look(List<HeldSky> held, int now, string nowId, int nowEnds, int until, double[] skills, SkyPlace place, Func<double> roll)
    {
        int sees = 0;
        while (sees < held.Count && blind < ForecastRule.SkillAt(skills, held[sees].begins, now)) sees++;
        int from = sees == 0 ? nowEnds : held[sees - 1].ends;
        // A guess moves with the weather before it by less than an hour, as a cold snap comes on; by more, it is made anew. So is one the temperature no longer allows.
        if (sees != shared || guessed.Count > 0 && Math.Abs(guessed[0].begins - from) > ForecastRule.TicksPerHour) guessed.Clear();
        place.FollowOn(guessed, from);
        place.LetGo(guessed);
        shared = sees;
        place.Extend(guessed, from, sees == 0 ? nowId : held[sees - 1].id, until, roll);
    }

    /// <summary>All it sees, in order.</summary>
    public List<HeldSky> All(List<HeldSky> held)
    {
        var all = new List<HeldSky>(held.GetRange(0, Math.Min(Math.Max(0, shared), held.Count)));
        all.AddRange(guessed);
        return all;
    }
}

/// <summary>What many plays of the days ahead came to (<see cref="ForecastRule.Play"/>).</summary>
public sealed class SkyChances
{
    /// <summary>For each hour ahead, the share of plays in which each kind of sky was overhead.</summary>
    public double[][] Hours = Array.Empty<double[]>();
    /// <summary>For each span asked about, the share in which rain, snow or a storm came at some time in it.</summary>
    public double[] Wet = Array.Empty<double>();
}

/// <summary>
/// The next few weathers, chosen early and told with honest odds (Framework 0.451.0; docs/development/weather-station.md, WX1). Game-free.
/// <para>It works as a weather service's ensemble does. A station sees the weathers to come rightly up to some point, and its skill is the chance that it has not yet lost the
/// thread so far ahead. What it states comes of playing the days ahead many times over: each play follows what the station sees until it loses the thread, and goes on from
/// there by the place's ordinary odds. The share of plays with rain is the chance of rain, and it is the true one given what the station sees: 70% comes about seven times in
/// ten. The tests play thousands of forecasts to check it.</para>
/// </summary>
public static class ForecastRule
{
    public const int TicksPerHour = 2500, TicksPerDay = 60000;
    /// <summary>A fire or a temperature the weather cannot bear leaves it this share of its length (the game's own).</summary>
    public const double CutShare = 0.25;
    /// <summary>The days ahead at which a table of skills is written; before the first its figure holds, and after the last there is none.</summary>
    static readonly double[] SkillDays = { 0.25, 1, 2, 3 };

    /// <summary>Skills at the next change, a day, two and three ahead. Authored, every one.</summary>
    public static readonly double[] Barometer = { 0.55, 0.20, 0, 0 };
    public static readonly double[] FullStation = { 0.75, 0.50, 0.25, 0 };

    /// <summary>
    /// What help from afar can do (Framework 0.528.0; docs/development/radio-mail-answers.md, MA33), authored, every one: **the weather chart by HF** sees the whole
    /// region, so it holds further ahead than a barometer but tells the hour of a change less well; **a neighbour's readings**, from upwind, are a day's warning, best at
    /// a day ahead. Each is the most it gives, straight upwind or with a clean chart.
    /// </summary>
    public static readonly double[] Chart = { 0.45, 0.40, 0.30, 0.15 };
    public static readonly double[] Neighbour = { 0.30, 0.40, 0.15, 0 };

    /// <summary>Help counts where it sees further than the station: the better of the two at each distance ahead. A simplification: sources that agree are not counted twice.</summary>
    public static double[] Best(double[] skills, double[] help)
    {
        var best = new double[skills.Length];
        for (int i = 0; i < best.Length; i++) best[i] = Math.Max(skills[i], i < help.Length ? help[i] : 0);
        return best;
    }

    /// <summary>A table of skills at a share of its worth, 0 to 1.</summary>
    public static double[] Scaled(double[] skills, double share)
    {
        share = Math.Clamp(share, 0, 1);
        var scaled = new double[skills.Length];
        for (int i = 0; i < scaled.Length; i++) scaled[i] = skills[i] * share;
        return scaled;
    }

    /// <summary>What a station of these parts can do: the screen counts by how well it stands and how lately it was read, and for two thirds without a barometer (authored).</summary>
    public static double[] Skills(bool barometer, double screen)
    {
        screen = Math.Clamp(screen, 0, 1);
        var skills = new double[SkillDays.Length];
        for (int i = 0; i < skills.Length; i++)
        {
            double least = barometer ? Barometer[i] : 0, most = barometer ? FullStation[i] : FullStation[i] * 2 / 3;
            skills[i] = least + (most - least) * screen;
        }
        return skills;
    }

    public static double Skill(double[] skills, double daysAhead)
    {
        if (daysAhead <= SkillDays[0]) return skills[0];
        for (int i = 1; i < SkillDays.Length; i++)
            if (daysAhead <= SkillDays[i])
                return skills[i - 1] + (skills[i] - skills[i - 1]) * (daysAhead - SkillDays[i - 1]) / (SkillDays[i] - SkillDays[i - 1]);
        return 0;
    }

    public static double SkillAt(double[] skills, int at, int now) => Skill(skills, (at - now) / (double)TicksPerDay);

    /// <summary>How far apart two sets of odds are, 0 (the same) to 1 (nothing in common). What is held gives way when the place's odds have changed by more than
    /// <see cref="GivesWay"/>.</summary>
    public static double Apart(Dictionary<string, double> one, Dictionary<string, double> other)
    {
        double apart = 0;
        foreach (KeyValuePair<string, double> pair in one) apart += Math.Abs(pair.Value - other.GetValueOrDefault(pair.Key));
        foreach (KeyValuePair<string, double> pair in other)
            if (!one.ContainsKey(pair.Key)) apart += pair.Value;
        return apart / 2;
    }

    public const double GivesWay = 0.05;

    // ---- Telling ----

    /// <summary>How many times the days ahead are played (authored): the odds are within a few points of their true figure.</summary>
    public const int Plays = 200;

    /// <summary>Plays the days ahead many times from what a station sees.</summary>
    /// <param name="seen">All the station sees, in order, the first beginning as the weather there is now ends.</param>
    /// <param name="spans">The spans to give a chance of rain or snow for.</param>
    /// <param name="roll">Gives 0 to 1. Not the game's own dice.</param>
    public static SkyChances Play(int now, string nowId, int nowEnds, List<HeldSky> seen, double[] skills, SkyPlace place, int hours, IReadOnlyList<(int From, int To)> spans, Func<double> roll,
        int plays = Plays)
    {
        var chances = new SkyChances { Hours = new double[hours][], Wet = new double[spans.Count] };
        for (int hour = 0; hour < hours; hour++) chances.Hours[hour] = new double[KindCount];
        int until = now + hours * TicksPerHour;
        foreach ((int _, int to) in spans) until = Math.Max(until, to);
        var wet = new bool[spans.Count];
        for (int play = 0; play < plays; play++)
        {
            // Spread evenly, not rolled: how far this play follows what the station sees.
            double blind = (play + 0.5) / plays;
            Array.Clear(wet, 0, wet.Length);
            SkyKind kind = place.Sorts[nowId].kind;
            int from = now, to = nowEnds, next = 0;
            string id = nowId;
            bool follows = true;
            while (true)
            {
                for (int hour = Math.Max(0, (from - now + TicksPerHour - 1) / TicksPerHour); hour < hours && now + hour * TicksPerHour < to; hour++) chances.Hours[hour][(int)kind] += 1.0 / plays;
                if (Wet(kind))
                    for (int span = 0; span < wet.Length; span++) wet[span] |= from < spans[span].To && to > spans[span].From;
                if (to >= until) break;
                from = to;
                follows = follows && next < seen.Count && blind < SkillAt(skills, seen[next].begins, now);
                HeldSky? sky = follows ? seen[next++] : place.Next(id, from, roll);
                if (sky == null) to = until;
                else (to, id, kind) = (Math.Max(from + 1, sky.ends), sky.id, place.Sorts[sky.id].kind);
            }
            for (int span = 0; span < wet.Length; span++)
                if (wet[span]) chances.Wet[span] += 1.0 / plays;
        }
        return chances;
    }

    public static readonly int KindCount = Enum.GetValues(typeof(SkyKind)).Length;

    public static bool Wet(SkyKind kind) => kind is SkyKind.Rain or SkyKind.Snow or SkyKind.Storm;

    /// <summary>The hours' chances smoothed with those round them, the more the further off and the less the skill: nobody knows to the hour when the rain comes.</summary>
    public static double[][] Smoothed(double[][] hours, double skillADay)
    {
        var smooth = new double[hours.Length][];
        for (int hour = 0; hour < hours.Length; hour++)
        {
            int wide = Math.Min(5, (int)(hour / (3 + 10 * skillADay))), first = Math.Max(0, hour - wide), last = Math.Min(hours.Length - 1, hour + wide);
            // As many to either side, so the ends do not lean.
            wide = Math.Min(hour - first, last - hour);
            smooth[hour] = new double[KindCount];
            for (int at = hour - wide; at <= hour + wide; at++)
                for (int kind = 0; kind < KindCount; kind++) smooth[hour][kind] += hours[at][kind] / (2 * wide + 1);
        }
        return smooth;
    }

    /// <summary>The hours in which the next change comes, always true unless something unforeseen hurries it: wider the further off and the less the skill, and leaning
    /// to one side by <paramref name="lean"/> (0 to 1), so that the middle of it tells nothing.</summary>
    public static (int Soonest, int Latest) ChangeBetween(int ticksLeft, double skill, double lean)
    {
        double hours = Math.Max(0, ticksLeft) / (double)TicksPerHour, wide = hours * (1 - skill) * 0.8 + 1;
        return ((int)Math.Floor(Math.Max(0, hours - wide * lean)), (int)Math.Ceiling(hours + wide * (1 - lean)));
    }

    // ---- The glass ----

    public enum Glass { Fair, Changing, Stormy }

    /// <summary>What a barometer's needle says: the kind it takes the next weather for, if that comes within half a day.</summary>
    public static Glass Reads(SkyKind now, SkyKind next, int ticksLeft)
    {
        if (ticksLeft > TicksPerDay / 2) return now == SkyKind.Storm ? Glass.Stormy : Wet(now) ? Glass.Changing : Glass.Fair;
        return next == SkyKind.Storm ? Glass.Stormy : Wet(next) == Wet(now) && !Wet(now) ? Glass.Fair : Glass.Changing;
    }

    // ---- Frost ----

    /// <summary>The share of a crop that loses its leaves at a temperature: each plant at a figure of its own, spread evenly between <paramref name="first"/> and
    /// <paramref name="last"/> degrees below the lowest it grows at (the game's -10 and -18).</summary>
    public static double FrostShare(double temperature, double lowestGrowth, double first = -10, double last = -18) =>
        Math.Clamp((lowestGrowth + first - temperature) / (first - last), 0, 1);

    // ---- The screen's place ----

    /// <summary>How truly a screen reads, 0 to 1: by how open the ground round it is. Half shut in, it is worth nothing; a hot thing near takes away a third (authored).</summary>
    public static double Siting(double openShare, bool hotNear) => Math.Clamp((openShare - 0.5) / 0.45, 0, 1) * (hotNear ? 2 / 3.0 : 1);

    /// <summary>How many degrees too warm it reads beside a hot thing (authored).</summary>
    public const double HotNearError = 2;

    /// <summary>How many mornings' readings make a full record (authored): one is lost for each morning missed.</summary>
    public const int FullRecord = 3;

    // ---- How often it was right ----

    /// <summary>A forecast judged: whether what it thought likelier is what came.</summary>
    public static bool Right(double chance, bool came) => chance >= 0.5 == came;
}

using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The figures two partners share a piece of work by (Framework 0.411.0; the repository's docs/development/radio-data-links.md, "Joint research: the
/// figures"). All authored, and all but the times are shares of the work's own cost, so they need no tuning for work of another size. A rules Def may hold
/// one, so each can be changed in XML.
/// </summary>
public class JointWorkFigures
{
    /// <summary>How much the partner adds for each point of work sent to them.</summary>
    public float share = 0.4f;
    /// <summary>How much more, with a partner who knows you well.</summary>
    public float trustShare = 0.15f;
    /// <summary>How much more when the work is of a kind the partner is good at, and again when it is what they are taken up with now (Framework 0.412.0).</summary>
    public float fieldShare = 0.15f;
    public float interestShare = 0.05f;
    /// <summary>How many whole projects' worth of work, sent over time, make a partner who knows you well.</summary>
    public float trustProjects = 3f;
    /// <summary>The most of a project the partner does, over all its rounds.</summary>
    public float most = 0.4f;
    /// <summary>The least of a project one round carries.</summary>
    public float least = 0.1f;
    /// <summary>How big a round is for each point of work in it, and its least and its most, in kilobytes each way.</summary>
    public float kilobytesPerPoint = 50f;
    public float leastKilobytes = 1000f;
    public float mostKilobytes = 64000f;
    /// <summary>How long the partner works on the smallest round, and on one of <see cref="longRound"/> of the project or more, in hours.</summary>
    public float partnerLeastHours = 8f;
    public float partnerMostHours = 36f;
    public float longRound = 0.4f;
    /// <summary>How long reading their answer in takes, in hours of work.</summary>
    public float readHours = 0.5f;
    /// <summary>What they ask back, as a part of the work their answer saved.</summary>
    public float askPart = 0.15f;
    /// <summary>The least time a log they asked for is kept, in hours, however soon the next round could go (Framework 0.414.0).</summary>
    public float watchLeastHours = 6f;
    /// <summary>How much better a person of theirs is in their own skill for each project finished together in their field, and at most, in levels.</summary>
    public int helperLevels = 2;
    public int helperMostLevels = 4;
    /// <summary>The most work one round holds when it is read out by voice, and how much of it is read in an hour, either way (Framework 0.417.0).</summary>
    public float voiceMostWork = 400f;
    public float voicePointsPerHour = 100f;
    /// <summary>How often a partner's answer finds that the two sets of figures do not agree, and what the next round gains once the work has been run again (Framework 0.419.0).</summary>
    public float disagreeChance = 0.15f;
    public float nextShare = 0.15f;
    /// <summary>What a partner who asked for help of their own asks, in hours at the bench, and what giving it is worth in trust, in projects' worth of work.</summary>
    public float favourHours = 4f;
    public float favourTrust = 0.25f;
    /// <summary>How long a partner waits for a sign of life before they write to ask, and how long after that before they close the file, in days.</summary>
    public float quietWarnDays = 15f;
    public float quietCloseDays = 10f;
    /// <summary>How many times as long one waits who is used to slow roads.</summary>
    public float quietPatient = 2f;
    /// <summary>The trust a closed file costs, in projects' worth of work.</summary>
    public float quietTrust = 0.25f;
}

/// <summary>What a partner who has heard nothing does about it (Framework 0.419.0).</summary>
public enum JointQuiet { Waits, Asks, Closes }

/// <summary>What a project would take alone and together, in hours, and how much of it the partner would do.</summary>
public readonly record struct JointWorkPlan(double HoursAlone, double HoursTogether, double PartnerPoints, int Rounds)
{
    /// <summary>The part of the time saved: 0.25 is a quarter sooner. Below nought it would be slower.</summary>
    public double Saves => HoursAlone <= 0 ? 0 : 1 - HoursTogether / HoursAlone;
}

/// <summary>
/// Work shared with a partner far away, in rounds (Framework 0.411.0): what is sent is work really done, the partner adds a share of it, never more than a
/// set part of the whole, and asks a little back. Nothing is bought or sold, so there is no price to work round. Game-free: points, hours and kilobytes.
/// </summary>
public static class JointWorkRule
{
    /// <summary>How well the partner knows you, from 0 to 1, by how many projects' worth of work has gone to them.</summary>
    public static double Trust(double projectsSent, JointWorkFigures figures) =>
        figures.trustProjects <= 0 ? 1 : Math.Clamp(projectsSent / figures.trustProjects, 0, 1);

    /// <summary>What being good at it, and being taken up with it now, put on top of a partner's share (Framework 0.412.0).</summary>
    public static double Extra(bool goodAt, bool interested, JointWorkFigures figures) => (goodAt ? figures.fieldShare : 0) + (interested ? figures.interestShare : 0);

    /// <summary>How much they add for each point of work sent, with <see cref="Extra"/> on top.</summary>
    public static double Share(double trust, JointWorkFigures figures, double extra = 0) => figures.share + figures.trustShare * Math.Clamp(trust, 0, 1) + extra;

    /// <summary>
    /// The work of one's own in a project since it was last looked at: what the project gained, and never more than what one's people are known to have done
    /// in that time (<paramref name="done"/>; null where nothing keeps count of it). Progress from anywhere else is never sent as work.
    /// </summary>
    public static double Measured(double gained, double? done) => Math.Max(0, done is { } known ? Math.Min(gained, known) : gained);

    /// <summary>How much of the work gathered fits in one round: by <paramref name="most"/> where what carries it has a limit of its own (Framework 0.417.0), else by its size.</summary>
    public static double RoundWork(double gathered, JointWorkFigures figures, double? most = null) =>
        most is { } limit ? Math.Min(gathered, limit) : figures.kilobytesPerPoint <= 0 ? gathered : Math.Min(gathered, figures.mostKilobytes / figures.kilobytesPerPoint);

    /// <summary>The least work that makes a round.</summary>
    public static double LeastWork(double cost, JointWorkFigures figures, double? most = null) => Math.Min(figures.least * cost, RoundWork(double.MaxValue, figures, most));

    /// <summary>How long a round, or the notes on it, takes to read out by voice, in hours: never less than one, since somebody has to say who is calling (Framework 0.417.0).</summary>
    public static double VoiceHours(double work, JointWorkFigures figures) => figures.voicePointsPerHour <= 0 ? 1 : Math.Max(1, work / figures.voicePointsPerHour);

    /// <summary>How big a round is, in kilobytes, each way.</summary>
    public static double Kilobytes(double work, JointWorkFigures figures) =>
        Math.Clamp(work * figures.kilobytesPerPoint, figures.leastKilobytes, figures.mostKilobytes);

    /// <summary>How long the partner works on a round, in hours: longer for a larger part of the project.</summary>
    public static double PartnerHours(double work, double cost, JointWorkFigures figures)
    {
        double part = cost <= 0 ? 0 : work / cost, span = figures.longRound - figures.least;
        double along = span <= 0 ? 1 : Math.Clamp((part - figures.least) / span, 0, 1);
        return figures.partnerLeastHours + (figures.partnerMostHours - figures.partnerLeastHours) * along;
    }

    /// <summary>What the partner may still add to a project: up to their most, and never past its end.</summary>
    public static double Room(double cost, double progress, double given, JointWorkFigures figures) =>
        Math.Max(0, Math.Min(figures.most * cost - given, cost - progress));

    /// <summary>What they ask back for an answer worth so many points, in points of work on something of theirs.</summary>
    public static double Ask(double worth, JointWorkFigures figures) => Math.Max(0, worth) * figures.askPart;

    /// <summary>How long the bench takes to gather the least a round needs, in hours of the day's own clock (Framework 0.414.0); nought with nobody at it.</summary>
    public static double GatherHours(double cost, double gathered, double pointsPerHour, double benchHoursADay, JointWorkFigures figures)
    {
        double hourly = pointsPerHour * benchHoursADay / 24;
        return hourly <= 0 ? 0 : Math.Max(0, LeastWork(cost, figures) - gathered) / hourly;
    }

    /// <summary>
    /// How long a log they asked for is kept (Framework 0.414.0): as long as that kind of log runs, but no longer than the bench takes to gather the next round anyway,
    /// so that keeping it holds nothing up; and never less than <see cref="JointWorkFigures.watchLeastHours"/>. With no round to gather for, all of it.
    /// </summary>
    public static double WatchHours(double wanted, double? gatherHours, JointWorkFigures figures) =>
        gatherHours is { } gather ? Math.Clamp(gather, Math.Min(figures.watchLeastHours, wanted), wanted) : wanted;

    /// <summary>
    /// How many pieces make a sample (Framework 0.414.0): as many as are worth the sum given, at least one and at most <paramref name="most"/>. Nought when a single
    /// piece is worth more than that, or when it would take more than half of what there is.
    /// </summary>
    public static int SampleCount(int have, double price, double worth, int most)
    {
        if (price > worth || most < 1) return 0;
        int count = price <= 0 ? most : Math.Clamp((int)Math.Floor(worth / price), 1, most);
        return count * 2 > have ? 0 : count;
    }

    /// <summary>How many levels better a person of theirs is, by the projects finished together in their field (Framework 0.414.0).</summary>
    public static int HelperLevels(int finished, JointWorkFigures figures) => Math.Clamp(finished * figures.helperLevels, 0, figures.helperMostLevels);

    /// <summary>
    /// Whether a partner's answer finds that the figures do not agree (Framework 0.419.0): now and then, by <paramref name="roll"/> (0 to 1), and only where a next round is to
    /// come that could gain by it. Never in the first round with them, and never twice running.
    /// </summary>
    public static bool Disagrees(int rounds, bool lastTime, double roomAfter, double roll, JointWorkFigures figures) =>
        rounds > 1 && !lastTime && roomAfter > 0 && roll < figures.disagreeChance;

    /// <summary>What a partner does who has heard nothing for so many days (Framework 0.419.0). They always ask before they close the file, however long it has been.</summary>
    public static JointQuiet Quiet(double days, double? sinceAsked, bool patient, JointWorkFigures figures)
    {
        double times = patient ? Math.Max(1, figures.quietPatient) : 1;
        if (sinceAsked is { } since) return since >= figures.quietCloseDays * times ? JointQuiet.Closes : JointQuiet.Waits;
        return days >= figures.quietWarnDays * times ? JointQuiet.Asks : JointQuiet.Waits;
    }

    /// <summary>The days left before a partner who has asked closes the file.</summary>
    public static double QuietLeft(double sinceAsked, bool patient, JointWorkFigures figures) => Math.Max(0, figures.quietCloseDays * (patient ? Math.Max(1, figures.quietPatient) : 1) - sinceAsked);

    /// <summary>Projects' worth of work a partner remembers after they closed a file: a little less, also for one who had long known all there is to know.</summary>
    public static double AfterQuiet(double projectsSent, JointWorkFigures figures) => Math.Max(0, Math.Min(projectsSent, figures.trustProjects) - figures.quietTrust);

    /// <summary>
    /// What a project would take alone and together, an hour at a time, with rounds sent as soon as they can be. <paramref name="pointsPerHour"/> is at the
    /// bench and <paramref name="benchHoursADay"/> the hours a day someone is at it; <paramref name="away"/> says how many hours a round is gone for, the
    /// partner's own included, by its work, or null when none can get through; <paramref name="extra"/> is <see cref="Extra"/>'s, and <paramref name="most"/> what a round
    /// may hold where what carries it has a limit of its own. Null when nobody is at the bench at all.
    /// </summary>
    public static JointWorkPlan? Plan(double cost, double progress, double given, double trust, double pointsPerHour, double benchHoursADay, Func<double, double?> away,
        JointWorkFigures figures, double extra = 0, double? most = null)
    {
        const int MostHours = 24 * 600;
        double left = cost - progress, hourly = pointsPerHour * benchHoursADay / 24;
        if (left <= 0 || hourly <= 0) return null;
        double alone = left / hourly, share = Share(trust, figures, extra), gathered = 0, partner = 0, busy = 0, outUntil = -1, worth = 0;
        int rounds = 0;
        for (int hour = 0; hour < MostHours; hour++)
        {
            if (outUntil >= 0 && hour >= outUntil)
            {
                // Read in, and what they asked for done, before the bench goes back to the project.
                double gain = Math.Min(worth, Room(cost, progress, given + partner, figures));
                progress += gain;
                partner += gain;
                busy += figures.readHours * pointsPerHour + Ask(worth, figures);
                outUntil = -1;
            }
            double work = hourly, other = Math.Min(work, busy);
            busy -= other;
            work = Math.Min(work - other, cost - progress);
            if (progress + work >= cost - 1e-9) return new JointWorkPlan(alone, hour + (other + work) / hourly, partner, rounds);
            progress += work;
            gathered += work;
            if (outUntil >= 0 || busy > 0 || gathered < LeastWork(cost, figures, most) || Room(cost, progress, given + partner, figures) <= 0) continue;
            double round = RoundWork(gathered, figures, most);
            if (away(round) is not { } hours) continue;
            gathered -= round;
            worth = round * share;
            outUntil = hour + 1 + hours;
            rounds++;
        }
        return new JointWorkPlan(alone, MostHours, partner, rounds);
    }
}

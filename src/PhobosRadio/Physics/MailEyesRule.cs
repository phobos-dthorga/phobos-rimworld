using System;

namespace Phobos.Radio.Physics;

/// <summary>How far a hop carries past whoever it is for: a narrow beam or somebody's hands, a satellite's footprint, or a radio that anybody may tune to.</summary>
public enum MailAir { Narrow, Satellite, Open }

/// <summary>
/// Others reading the colony's mail, letters that are not what they say, and whoever looks at one closely (Radio 0.197.0; docs/development/radio-mail.md, ML27, ML28 and ML34).
/// Game-free. <b>Every figure is authored.</b>
/// </summary>
public static class MailEyesRule
{
    /// <summary>The chance that one who can hear a hop happens to listen, writes it down and can read it.</summary>
    public const double OneListener = 0.15;
    /// <summary>How much of that is left where only a satellite's footprint is shared.</summary>
    public const double SatelliteShare = 0.5;
    /// <summary>However many there are, only so many have somebody at the set.</summary>
    public const int MostListeners = 3;

    /// <summary>The chance that a hop is read by anybody, by how it crosses and how many enemies hear it.</summary>
    public static double ReadChance(MailAir air, int listeners)
    {
        double one = air switch { MailAir.Open => OneListener, MailAir.Satellite => OneListener * SatelliteShare, _ => 0 };
        return 1 - Math.Pow(1 - one, Math.Clamp(listeners, 0, MostListeners));
    }

    // ---- What they do about it ----

    /// <summary>How long they take to get to a road, in hours, and how long after it was written a report still says where a caravan is.</summary>
    public const int RoadHoursLeast = 3, RoadHoursOver = 22;
    /// <summary>The fewest days between two ambushes for what was read on the road.</summary>
    public const int RoadEveryDays = 8;
    /// <summary>How long they go by what they read of a home, in days: people come and go.</summary>
    public const int HomeKnownDays = 20;
    /// <summary>The days between two ambushes for a report read, as a share of the days between two of the game's own in the same country: about one in twenty days there, so
    /// about even odds in the hours a report is fresh. They know where to look, and for how long.</summary>
    public const float AmbushDaysShare = 0.05f;

    /// <summary>Whether enough time has gone by for them to get there, and not so much that the report says nothing any more.</summary>
    public static bool Fresh(double hours) => hours >= RoadHoursLeast && hours <= RoadHoursOver;

    /// <summary>How far from where a report was written they look, in tiles.</summary>
    public const double LooksTiles = 10;

    /// <summary>
    /// How strongly a report read from a home draws people who live by raiding, 0 to 1: it says how many live there, and whether anything is wrong. Nothing for a home with many
    /// hands and no trouble.
    /// </summary>
    public static double HomeDraw(int people, bool trouble) => Math.Clamp((people <= FewestHands ? 0.6 : people <= FewHands ? 0.35 : 0) + (trouble ? 0.2 : 0), 0, 1);

    /// <summary>How many living at a home are few enough to say so, and how many are very few.</summary>
    public const int FewHands = 8, FewestHands = 4;

    /// <summary>
    /// Whether they find a caravan they have read of: near where it wrote from, or farther on the way it said it was going. One that has turned aside, or had said nothing of
    /// where it was going and has gone on, is not where they look.
    /// </summary>
    /// <param name="fromThere">How far it is now from where it wrote, in tiles.</param>
    /// <param name="leftThen">How far it had to go then; null where it did not say where.</param>
    /// <param name="leftNow">How far it is now from there.</param>
    public static bool Finds(double fromThere, double? leftThen, double leftNow) =>
        fromThere <= LooksTiles || leftThen is { } then && leftNow < then && fromThere + leftNow <= then + LooksTiles;

    // ---- False letters ----

    /// <summary>How many of the letters that ask the colony to meet somebody are false, with false letters on.</summary>
    public const double FalseShare = 0.4;

    /// <summary>The chance that somebody who looks at a false letter closely finds what is wrong with it, by Intellectual (0 to 20): never sure, and never hopeless.</summary>
    public static double NoticeChance(int intellectual) => Math.Clamp(0.25 + 0.035 * intellectual, 0.25, 0.95);
}

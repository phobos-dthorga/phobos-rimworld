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

    /// <summary>How long they take to get to a road, in hours, and to a home, in days; and how long they then wait for somebody to come by, in hours.</summary>
    public const int RoadHoursLeast = 3, RoadHoursMost = 10, HomeHoursLeast = 24, HomeHoursMost = 72, WaitHours = 12;
    /// <summary>The fewest days between two attacks for what was read: on the road, and at home.</summary>
    public const int RoadEveryDays = 8, HomeEveryDays = 20;
    /// <summary>They come with whoever is at hand, not with all they have.</summary>
    public const double HomeStrength = 0.75;
    /// <summary>How far from where a report was written they look, in tiles.</summary>
    public const double LooksTiles = 10;

    /// <summary>The chance that a report read from a home brings them to it: it says how many live there, and whether anything is wrong.</summary>
    public static double HomeChance(int people, bool trouble) => Math.Clamp((people <= 4 ? 0.6 : people <= 8 ? 0.35 : 0.15) + (trouble ? 0.2 : 0), 0, 0.8);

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

using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a part that turns is moved on from one drawn frame to the next (Framework 0.416.1; the owner, 3 Dec 2026: the radars turned in jumps of about 60
/// degrees). Game-free. It goes by the time a frame took, never by game ticks: at the game's third speed six ticks pass between two frames, and twelve when
/// the frame rate drops, so 8 degrees a tick was 48 to 96 degrees a frame.
/// </summary>
public static class TurnRule
{
    /// <summary>The longest a frame counts for, in seconds: after a hitch a part goes on from where it was rather than leaping.</summary>
    public const double LongestFrameSeconds = 0.05;

    /// <summary>The quickest anything is drawn turning, in degrees a second: 4 degrees a frame at 60 frames a second [authored, for looks].</summary>
    public const double TopDegreesPerSecond = 240;

    /// <summary>How long a frame counts for: none while the game is paused.</summary>
    public static double FrameSeconds(double seconds, bool paused) => paused || !(seconds > 0) ? 0 : Math.Min(seconds, LongestFrameSeconds);

    /// <summary>The angle after turning steadily for a while, 0 to 360.</summary>
    public static double Spin(double angle, double turnsPerMinute, double seconds) =>
        Wrap(angle + Math.Clamp(turnsPerMinute * 6.0, -TopDegreesPerSecond, TopDegreesPerSecond) * seconds);

    /// <summary>The angle after turning toward another the short way, at most this fast, 0 to 360. It never passes it.</summary>
    public static double Toward(double angle, double wanted, double degreesPerSecond, double seconds)
    {
        double off = Off(angle, wanted), most = Math.Clamp(degreesPerSecond, 0, TopDegreesPerSecond) * seconds;
        return Wrap(Math.Abs(off) <= most ? wanted : angle + Math.Sign(off) * most);
    }

    /// <summary>How far one angle is from another the short way, -180 to 180: above 0 is clockwise.</summary>
    public static double Off(double angle, double wanted)
    {
        double off = Wrap(wanted - angle);
        return off > 180 ? off - 360 : off;
    }

    static double Wrap(double angle)
    {
        double wrapped = angle % 360.0;
        return wrapped < 0 ? wrapped + 360.0 : wrapped;
    }
}

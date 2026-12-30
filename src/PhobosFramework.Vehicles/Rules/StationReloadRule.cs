namespace Phobos.Framework.Rules;

/// <summary>
/// Loading a station again in flight (Framework 0.1014.0; docs/development/aircraft/vehicle-ac130u.md, GS38), game-free, with tests: one at a time, each taking so
/// long, and one that was broken off begun again from the start.
/// </summary>
public static class StationReloadRule
{
    /// <summary>
    /// One look. <paramref name="due"/> is the tick the one in hand is in, below 0 with none in hand; <paramref name="mayWork"/> says there is room, a spare and
    /// somebody able. Gives the tick the one in hand is now in, and whether one went in at this look; the next is then in hand already.
    /// </summary>
    public static (int Due, bool Loaded) Look(int due, int now, bool mayWork, int ticksEach)
    {
        if (!mayWork) return (-1, false);
        if (due < 0) return (now + ticksEach, false);
        return now >= due ? (now + ticksEach, true) : (due, false);
    }
}

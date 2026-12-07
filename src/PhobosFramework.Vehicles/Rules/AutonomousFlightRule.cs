namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Where a crewless aircraft in flight stands with its control link home (UA4).</summary>
public enum FlightLink
{
    /// <summary>Its orders get through: it flies its leg.</summary>
    Linked,
    /// <summary>The link has just gone: it flies on while the delay runs, in case it comes back.</summary>
    Waiting,
    /// <summary>The delay ran out: it circles where it is, waiting for the link.</summary>
    Loitering,
    /// <summary>The loiter ran out (or its fuel did): it flies home.</summary>
    GoingHome,
}

/// <summary>
/// A crewless aircraft's control link (UA4, Framework 0.545.0; docs/development/autonomous-aircraft.md), mirroring the trucks'
/// <see cref="RemoteControlRule"/>: a short delay before acting on a lost link, then a loiter where it is (the owner's card of 8 Dec 2026: one
/// game hour by default, cut short by bingo fuel, which the hold's own fuel check does), then home. A link that returns at any point takes it
/// back to its leg. Real procedures plan lost link this way: NASA Ames found one to eight minutes before acting, and ICAO's RPAS concept
/// makes "lost C2 link" a planned state. Game-free and tested.
/// </summary>
public static class AutonomousFlightRule
{
    /// <summary>The state after this look. <paramref name="lostFor"/> is how long the link has been gone, in ticks (0 when it is not).</summary>
    public static FlightLink Next(FlightLink state, bool linked, int lostFor, int delayTicks, int loiterTicks)
    {
        if (linked) return FlightLink.Linked;
        return state switch
        {
            FlightLink.Linked => delayTicks <= 0 ? Loiter(lostFor, delayTicks, loiterTicks) : FlightLink.Waiting,
            FlightLink.Waiting => lostFor >= delayTicks ? Loiter(lostFor, delayTicks, loiterTicks) : FlightLink.Waiting,
            FlightLink.Loitering => Loiter(lostFor, delayTicks, loiterTicks),
            _ => FlightLink.GoingHome,
        };
    }

    static FlightLink Loiter(int lostFor, int delayTicks, int loiterTicks) =>
        lostFor >= delayTicks + loiterTicks ? FlightLink.GoingHome : FlightLink.Loitering;

    /// <summary>Whether the link came back to an aircraft that had left its leg: it takes the leg up again.</summary>
    public static bool Resumes(FlightLink before, FlightLink after) =>
        after == FlightLink.Linked && before is FlightLink.Loitering or FlightLink.GoingHome;
}

using System;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// Whether a boat's home is silent (Framework 0.755.0; docs/development/strategic-submarine-tubes.md, TB17): what her crew heard by radio is D'thorga
/// Signals and Society's to know, so it says here (its <c>GameComponent_PhobosHomeHeard</c>). Without that mod nobody hears anything, and no
/// standing order is ever opened.
/// </summary>
public static class StandingOrders
{
    /// <summary>Whether this hull has heard nothing from home for so many game hours. Null without D'thorga Signals and Society.</summary>
    public static Func<Thing, double, bool>? HomeSilent;

    /// <summary>Whether her home has been silent long enough to open her order (<see cref="Rules.StandingOrderRule.SilentHours"/>).</summary>
    public static bool Silent(Thing hull) => HomeSilent?.Invoke(hull, Rules.StandingOrderRule.SilentHours) == true;
}

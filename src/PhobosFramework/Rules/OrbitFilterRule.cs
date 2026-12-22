using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>How a thing in orbit is drawn under a filter.</summary>
public enum OrbitShow
{
    /// <summary>Not drawn.</summary>
    Hidden,
    /// <summary>Drawn faint: it never rises over the place looked at.</summary>
    Faint,
    /// <summary>Drawn, with a track and a footprint where those are on.</summary>
    Shown,
    /// <summary>The one the player has selected: always drawn, with its track and its footprint.</summary>
    Picked,
}

/// <summary>What a filter asks of one thing in orbit.</summary>
/// <param name="Ours">Whether it is the player's.</param>
/// <param name="Kind">Its kind's name; empty for one with none, which no kind's switch hides.</param>
/// <param name="Dead">Whether its battery has failed.</param>
/// <param name="Picked">Whether the player has selected it.</param>
/// <param name="RisesThere">Whether it ever rises over the place looked at. Only read while <see cref="OrbitFilter.FaintElsewhere"/> is on.</param>
public readonly record struct OrbitFact(bool Ours, string Kind, bool Dead, bool Picked, bool RisesThere);

/// <summary>A choice of what in orbit is shown.</summary>
/// <param name="Ours">The player's are shown.</param>
/// <param name="Others">Other factions' are shown.</param>
/// <param name="Dead">Those whose battery has failed are shown.</param>
/// <param name="FaintElsewhere">Those that never rise over the place looked at are drawn faint.</param>
/// <param name="HiddenKinds">The kinds of the player's that are hidden: hidden rather than shown, so a new kind always appears.</param>
public sealed record OrbitFilter(bool Ours, bool Others, bool Dead, bool FaintElsewhere, IReadOnlyCollection<string> HiddenKinds);

/// <summary>
/// Which things in orbit a screen shows, and how (Framework 0.851.0; LC51 to LC55 in docs/development/launch-control.md), game-free, with tests. A
/// filter changes what is drawn, never what is counted for cover.
/// </summary>
public static class OrbitFilterRule
{
    /// <summary>How one is drawn. The selected one is always whole; a kind's switch is for the player's own alone.</summary>
    public static OrbitShow Of(OrbitFact fact, OrbitFilter filter)
    {
        if (fact.Picked) return OrbitShow.Picked;
        if (!(fact.Ours ? filter.Ours : filter.Others)) return OrbitShow.Hidden;
        if (fact.Dead && !filter.Dead) return OrbitShow.Hidden;
        if (fact.Ours && fact.Kind.Length > 0)
            foreach (string hidden in filter.HiddenKinds)
                if (hidden == fact.Kind) return OrbitShow.Hidden;
        return filter.FaintElsewhere && !fact.RisesThere ? OrbitShow.Faint : OrbitShow.Shown;
    }

    /// <summary>Whether its track, or its footprint, is drawn on a map where those are switched <paramref name="on"/> or off.</summary>
    public static bool Line(OrbitShow show, bool on) => show == OrbitShow.Picked || (on && show != OrbitShow.Hidden);
}

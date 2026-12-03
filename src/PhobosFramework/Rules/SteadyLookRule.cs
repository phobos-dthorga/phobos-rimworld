namespace Phobos.Framework.Rules;

/// <summary>Which of a list's things a map looks at on a tick, so that each has its turn once a round and no tick does them all
/// (Framework 0.420.0, MapComponent_PhobosSteadyLooks).</summary>
public static class SteadyLookRule
{
    /// <summary>Ticks in a round: the game's own rare tick, about six in-game minutes.</summary>
    public const int Round = 250;

    /// <summary>The first place in the list whose turn this tick is; the others follow every <see cref="Round"/> places.</summary>
    public static int First(int tick) => ((tick % Round) + Round) % Round;
}

using RimWorld;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// The game's clock and letter stack, read safely while no game exists (Framework 0.659.1). <c>Find.TickManager</c> is
/// <c>Current.Game.tickManager</c> with no null check, so <c>Find.TickManager?.TicksGame</c> throws before its <c>?.</c> is reached
/// whenever <c>Current.Game</c> is null: on the main menu, and while a new <c>Game</c> is building its components. Radio 0.450.1's
/// satellite mail component failed to start on every new or loaded game that way. The code guard "game-clock-while-no-game"
/// (<c>config/code-guards.json</c>) refuses the pattern for every unguarded <c>Find</c> getter.
/// </summary>
public static class GameNow
{
    /// <summary>The game's ticks since this colony began, or <paramref name="none"/> while there is no game.</summary>
    public static int Ticks(int none = 0) => Current.Game?.tickManager?.TicksGame ?? none;

    /// <summary>The game's absolute ticks, or <paramref name="none"/> while there is no game.</summary>
    public static int TicksAbs(int none = 0) => Current.Game?.tickManager?.TicksAbs ?? none;

    /// <summary>The letter stack, or null while there is no game.</summary>
    public static LetterStack? Letters => Current.Game?.letterStack;
}

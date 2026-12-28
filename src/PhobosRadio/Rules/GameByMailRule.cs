using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A board game played by letter, game-free (Framework 0.527.0; docs/development/radio-mail-answers.md, MA45). Each letter carries one move. Where the game stands is a number,
/// above nought for the side that started it and below for the other, at most <see cref="Widest"/> either way. A move gains a point for its mover at even odds between equals, the
/// better player a little likelier (<see cref="PerLevel"/> a level of difference, between <see cref="Least"/> and <see cref="Most"/>), and loses one otherwise. After
/// <see cref="Moves"/> moves whoever is ahead has won; level, it is a draw. Every figure is authored, a gameplay choice: a game of about a season's letters, which skill helps
/// without deciding.
/// </summary>
public static class GameByMailRule
{
    /// <summary>Moves in a game, a letter each (authored).</summary>
    public const int Moves = 12;
    /// <summary>How far ahead either side can get (authored).</summary>
    public const int Widest = 5;
    /// <summary>What a level of difference adds to the mover's odds of a good move, and the odds' bounds (authored).</summary>
    public const double PerLevel = 0.03, Least = 0.2, Most = 0.8;

    /// <summary>The odds that a move goes the mover's way.</summary>
    public static double Odds(int moverLevel, int otherLevel) => Math.Max(Least, Math.Min(Most, 0.5 + PerLevel * (moverLevel - otherLevel)));

    /// <summary>Where it stands after a move by the starting side (<paramref name="byFirst"/>) or the other, with a roll from 0 to 1.</summary>
    public static int Step(int standing, bool byFirst, int moverLevel, int otherLevel, double roll)
    {
        int towardMover = roll < Odds(moverLevel, otherLevel) ? 1 : -1;
        return Math.Max(-Widest, Math.Min(Widest, standing + (byFirst ? towardMover : -towardMover)));
    }

    /// <summary>Whether the game is over after this many moves.</summary>
    public static bool Over(int moves) => moves >= Moves;

    /// <summary>1 when the starting side won, -1 when the other did, 0 for a draw.</summary>
    public static int Outcome(int standing) => Math.Sign(standing);
}

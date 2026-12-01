using System;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// Derived state kept for one game only (Framework 0.399.0; docs/development/code-tidy-2026-12-01.md, round two: nine static lists and tables
/// each wrote out their own "static Game? game; Check()"). Ask <see cref="Check"/> before each use: the first ask in another game than the
/// last runs the reset once, so nothing kept from one game reaches the next. Lazy on purpose: a list that things fill as they spawn during a
/// load must not be emptied after the load (a game component's LoadedGame comes after the spawns). Never saved.
/// <para>Cost: one comparison per ask.</para>
/// </summary>
public sealed class PerGame
{
    readonly Action reset;
    Game? game;

    /// <param name="reset">Empties what this guards: called once in each new game, at its first ask.</param>
    public PerGame(Action reset) => this.reset = reset;

    /// <summary>Runs the reset if another game is running than at the last ask.</summary>
    public void Check()
    {
        if (game == Current.Game) return;
        reset();
        game = Current.Game;
    }
}

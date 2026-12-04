using System.Runtime.CompilerServices;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// A map's or a game's own component, found once and then remembered (Framework 0.449.1; docs/development/performance-savings.md, the
/// constant lag). The game's <c>GetComponent</c> walks every component on the list, and a large mod list puts hundreds there, so a question
/// asked for each step, shot or person must not go through it each time.
/// <para>
/// Nothing is remembered while a game is still loading, as the game fills the list twice then, and a component that is missing is looked for
/// again each time. A map or game that goes away takes its entry with it. Safe from any thread. Never saved.
/// </para>
/// </summary>
public static class RememberedPart
{
    /// <summary>The map's component of exactly this class, or null with no map or none on it.</summary>
    public static T? Of<T>(Map? map) where T : MapComponent
    {
        if (map == null) return null;
        if (OnMaps<T>.Known.TryGetValue(map, out T? known)) return known;
        T? found = map.GetComponent<T>();
        if (found != null && Current.ProgramState == ProgramState.Playing) OnMaps<T>.Known.AddOrUpdate(map, found);
        return found;
    }

    /// <summary>The game's component of exactly this class, or null with no game or none in it.</summary>
    public static T? Of<T>(Game? game) where T : GameComponent
    {
        if (game == null) return null;
        if (InGames<T>.Known.TryGetValue(game, out T? known)) return known;
        T? found = game.GetComponent<T>();
        if (found != null && Current.ProgramState == ProgramState.Playing) InGames<T>.Known.AddOrUpdate(game, found);
        return found;
    }

    static class OnMaps<T> where T : MapComponent
    {
        internal static readonly ConditionalWeakTable<Map, T> Known = new();
    }

    static class InGames<T> where T : GameComponent
    {
        internal static readonly ConditionalWeakTable<Game, T> Known = new();
    }
}

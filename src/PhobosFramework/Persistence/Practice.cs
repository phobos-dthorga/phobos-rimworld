using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Persistence;

/// <summary>
/// Each person's hours of practice at each kind of thing (Framework 0.190.0; docs/development/vehicle-emergent-play.md, EM11): a kind is
/// any string a mod chooses, such as "vehicle/" and a vehicle's defName. Kept by the person's load ID, their first body's where they have moved to another (<see cref="Persons"/>, Framework 0.1032.0), so a person who has died or left
/// keeps their hours without the save holding a reference to them. Read with <see cref="Practice"/>. A few dozen entries in an ordinary
/// colony; nothing here runs on a tick.
/// </summary>
public sealed class GameComponent_PhobosPractice : GameComponent
{
    Dictionary<string, float> hours = new();

    public GameComponent_PhobosPractice(Game game) { }

    /// <summary>The record of the game in play, or null before a game exists.</summary>
    public static GameComponent_PhobosPractice? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosPractice>();

    static string Key(Pawn pawn, string kind) => Persons.LoadIdOf(pawn) + "|" + kind;

    public float HoursOf(Pawn pawn, string kind) => hours.TryGetValue(Key(pawn, kind), out float value) ? value : 0f;

    public void Add(Pawn pawn, string kind, float more)
    {
        if (more > 0f) Add(Key(pawn, kind), more);
    }

    void Add(string key, float more)
    {
        hours[key] = (hours.TryGetValue(key, out float value) ? value : 0f) + more;
    }

    /// <summary>
    /// Gives <paramref name="to"/> every hour <paramref name="from"/> has, of every kind, on top of its own: a copy of a person remembers what they
    /// practised (Framework 0.473.0; docs/development/identity-keepsakes-and-duplicates.md, DU2). Returns how many kinds were copied.
    /// </summary>
    public int CopyAll(Pawn from, Pawn to) => CopyAll(Persons.LoadIdOf(from), Persons.LoadIdOf(to));

    /// <summary>The same by the load IDs the hours are kept under (<see cref="Persons.LoadIdOf"/>), for a mind copied with no body (Framework 0.1065.0).</summary>
    public int CopyAll(string from, string to)
    {
        string prefix = from + "|";
        var found = new List<(string Kind, float Hours)>();
        foreach (KeyValuePair<string, float> each in hours)
            if (each.Key.StartsWith(prefix, System.StringComparison.Ordinal)) found.Add((each.Key.Substring(prefix.Length), each.Value));
        foreach ((string kind, float more) in found) Add(to + "|" + kind, more);
        return found.Count;
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref hours, "PhobosPractice_Hours", LookMode.Value, LookMode.Value);
        hours ??= new Dictionary<string, float>();
    }
}

/// <summary>A person's practice at a kind of thing: hours, and the share of the gain they give (<see cref="PracticeRule"/>).</summary>
public static class Practice
{
    public static float Hours(Pawn pawn, string kind) => GameComponent_PhobosPractice.Current?.HoursOf(pawn, kind) ?? 0f;

    public static float Share(Pawn pawn, string kind) => (float)PracticeRule.Share(Hours(pawn, kind));

    public static void Add(Pawn pawn, string kind, float hours) => GameComponent_PhobosPractice.Current?.Add(pawn, kind, hours);

    /// <summary>Gives <paramref name="to"/> all of <paramref name="from"/>'s hours, of every kind (a copy of a person, DU2).</summary>
    public static int CopyAll(Pawn from, Pawn to) => GameComponent_PhobosPractice.Current?.CopyAll(from, to) ?? 0;

    /// <summary>The same by load IDs (<see cref="Persons.LoadIdOf"/>).</summary>
    public static int CopyAll(string from, string to) => GameComponent_PhobosPractice.Current?.CopyAll(from, to) ?? 0;
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>Who moved: the person's number, the body they left where it is known, the one they live in now, and the person who has no body because of
/// it (<see cref="PersonTable.Nobody"/> for nobody).</summary>
public readonly record struct PersonMove(int Person, Pawn? From, Pawn To, int Displaced);

/// <summary>What a mod that keeps minds outside bodies answers for us: whether this person's mind is kept somewhere now.</summary>
public interface IPersonAnswerer
{
    bool Holds(int person);
}

/// <summary>
/// Who a body is (Framework 0.1032.0; docs/development/other-mods/altered-carbon-plans.md, SV84 to SV89): the one place our mods ask, so that a person's
/// records follow the mind into a new body. With nobody ever moved, as in every game without a mod that moves minds, each answer is the body's own number
/// and text, and nothing is saved.
/// <para>Ask by what a record is about: hours, letters and a licence are the person's (<see cref="Of"/>, <see cref="LoadIdOf"/>); wounds, a bed and a
/// "searched" mark are the body's, and keep the pawn's own number.</para>
/// <para>Cost: one look in a table that is nearly always empty, and none where it is.</para>
/// </summary>
public static class Persons
{
    static PersonTable? Table => IdentityCards.Kept?.persons;

    /// <summary>Whether nobody has ever moved in this game, so every answer is the body's own.</summary>
    public static bool Empty => Table is not { Empty: false };

    /// <summary>The mod that keeps minds outside bodies, where one is in the list; null otherwise.</summary>
    public static IPersonAnswerer? Answerer { get; set; }

    /// <summary>Somebody lives in another body from now on. Raised once a move, never when a body is only borrowed.</summary>
    public static event Action<PersonMove>? Moved;

    /// <summary>The number of the person awake in this body: whoever borrows it, else whoever lives in it.</summary>
    public static int Of(Pawn body) => Table is { Empty: false } table ? table.Of(body.thingIDNumber) : body.thingIDNumber;

    /// <summary>The number of the person who lives in this body, whoever is borrowing it.</summary>
    public static int SettledOf(Pawn body) => Table is { Empty: false } table ? table.SettledOf(body.thingIDNumber) : body.thingIDNumber;

    /// <summary>The text the person awake in this body has in the saves: their first body's <see cref="Thing.ThingID"/>.</summary>
    public static string TextOf(Pawn body) => Table is { Empty: false } table ? table.TextOf(table.Of(body.thingIDNumber), body.ThingID) : body.ThingID;

    /// <summary>The text a person a record holds has in the saves, whoever is awake in the body it holds; "" where nothing is left that says it.</summary>
    public static string TextOf(int person, Pawn? held) => Table is { Empty: false } table ? table.TextOf(person, held?.ThingID ?? "") : held?.ThingID ?? "";

    /// <summary>The load ID the person awake in this body has in the saves: their first body's.</summary>
    public static string LoadIdOf(Pawn body) => Table is { Empty: false } ? "Thing_" + TextOf(body) : body.GetUniqueLoadID();

    /// <summary>Whether two bodies are one person now.</summary>
    public static bool Same(Pawn? one, Pawn? other) => one == other || one != null && other != null && Of(one) == Of(other);

    /// <summary>Whether this body is that person now.</summary>
    public static bool Is(Pawn? body, int person) => body != null && Of(body) == person;

    /// <summary>Whether whoever lived in this body lives elsewhere now: an old shell, never to be listed as them.</summary>
    public static bool LeftBehind(Pawn body) => Table is { Empty: false } table && table.LeftBehind(body.thingIDNumber);

    /// <summary>That person's body in <paramref name="list"/>, the one they are awake in before the one they rest in, never an old shell; null if none.</summary>
    public static Pawn? Among(IEnumerable<Pawn> list, int person)
    {
        Pawn? resting = null;
        foreach (Pawn body in list)
        {
            if (Of(body) != person || LeftBehind(body) && SettledOf(body) == person) continue;
            if (SettledOf(body) != person) return body;
            resting ??= body;
            if (Empty) return resting;
        }
        return resting;
    }

    /// <summary>As <see cref="Among"/>, by the load ID a record holds.</summary>
    public static Pawn? AmongLoadIds(IEnumerable<Pawn> list, string loadId)
    {
        Pawn? resting = null;
        foreach (Pawn body in list)
        {
            if (LoadIdOf(body) != loadId || LeftBehind(body) && SettledOf(body) == Of(body)) continue;
            if (SettledOf(body) != Of(body)) return body;
            resting ??= body;
            if (Empty) return resting;
        }
        return resting;
    }

    /// <summary>As <see cref="Among"/>, by the text a record holds (<see cref="TextOf"/>).</summary>
    public static Pawn? AmongTexts(IEnumerable<Pawn> list, string text) => text.Length == 0 ? null : AmongLoadIds(list, "Thing_" + text);

    /// <summary>A list with each person in it once: the body they are awake in before the one they rest in, and no old shell (SV93).</summary>
    public static IEnumerable<Pawn> Once(IEnumerable<Pawn> list)
    {
        if (Empty) return list;
        List<Pawn> all = list.ToList();
        var away = new HashSet<int>(all.Where(static body => Of(body) != SettledOf(body)).Select(Of));
        return all.Where(body => Of(body) != SettledOf(body) || !LeftBehind(body) && !away.Contains(Of(body)));
    }

    /// <summary>
    /// Living, kept or gone (SV88). <paramref name="body"/> is the body the record holds, which a move repoints. With no mod that keeps minds, somebody
    /// whose body is dead or no longer known is gone, as they always were.
    /// </summary>
    public static PersonState StateOf(int person, Pawn? body) =>
        PersonTable.State(body is { Dead: false, Discarded: false } && SettledOf(body) == person && !LeftBehind(body), Answerer?.Holds(person) == true);

    /// <summary>
    /// A person lives in this body from now on: for the tie-in with a mod that moves minds, and nobody else. Tells every record that asked to be told.
    /// </summary>
    public static void Move(int person, Pawn? from, Pawn to, string text)
    {
        if (IdentityCards.Kept is not { } kept) return;
        int before = kept.persons.BodyOf(person);
        // Read off the bodies while each still answers with whoever is leaving it.
        if (from != null) Duplicates.Remember(kept, from);
        Duplicates.Remember(kept, to);
        int displaced = kept.persons.Move(person, to.thingIDNumber, text, to.ThingID);
        if (before == kept.persons.BodyOf(person)) return;
        IdentityCards.Changed();
        var move = new PersonMove(person, from, to, displaced);
        Tell(Correspondence.Correspondences.Follow, move);
        Tell(static each => Settling.GameComponent_PhobosHeldMemories.Current?.Follow(each), move);
        if (Moved == null) return;
        foreach (Delegate told in Moved.GetInvocationList()) Tell((Action<PersonMove>)told, move);
    }

    /// <summary>Each is told on its own, so a fault in one record never keeps the others from hearing of it.</summary>
    static void Tell(Action<PersonMove> told, PersonMove move)
    {
        try { told(move); }
        catch (Exception error) { Log.Error("[D'thorga Framework] A record could not follow " + move.To.LabelShort + " into a new body (" + told.Method.DeclaringType?.Name + "): " + error); }
    }

    /// <summary>
    /// A person is awake in a far body for a while. <paramref name="text"/> is their first body's text in the saves, as for <see cref="Move"/>.
    /// <paramref name="livesIn"/> is the body they live in, null where they have none; it is not saved, so a tie-in says it again once a game is loaded.
    /// </summary>
    public static void Borrow(Pawn far, int person, string text, Pawn? livesIn)
    {
        if (IdentityCards.Kept is not { } kept) return;
        if (livesIn != null) kept.awayFrom[far.thingIDNumber] = livesIn;
        else kept.awayFrom.Remove(far.thingIDNumber);
        if (kept.persons.Borrow(person, far.thingIDNumber, text)) IdentityCards.Changed();
    }

    /// <summary>The far body is its own again.</summary>
    public static void GiveBack(Pawn far)
    {
        if (IdentityCards.Kept is not { } kept) return;
        kept.awayFrom.Remove(far.thingIDNumber);
        if (kept.persons.GiveBack(far.thingIDNumber)) IdentityCards.Changed();
    }

    /// <summary>The body the person awake in this one lives in: this one, but for somebody away in a far body, and null for one of those who has none of their own. What
    /// lasts is held against it.</summary>
    public static Pawn? Home(Pawn body) => Of(body) == SettledOf(body) ? body : IdentityCards.Kept is { } kept && kept.awayFrom.TryGetValue(body.thingIDNumber, out Pawn? lives) ? lives : null;

    // ---- For a record that holds a person: the pawn it always held, and their number beside it ----

    /// <summary>The number of the person a record holds: what it stored, or the pawn's own where it stored none, as every record from before did.</summary>
    public static int NumberOf(Pawn? held, int stored) => stored >= 0 ? stored : held?.thingIDNumber ?? PersonTable.Nobody;

    /// <summary>
    /// Saves that number beside the pawn, and only where the pawn does not say it already: where they moved, or where nothing but a kept mind is left
    /// of them and their body may be forgotten. So a game in which nobody moved is saved as before.
    /// </summary>
    public static void LookNumber(ref int stored, Pawn? held, string key)
    {
        int number = PersonTable.Nobody;
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            number = NumberOf(held, stored);
            if (held != null && number == held.thingIDNumber && StateOf(number, held) != PersonState.Kept) number = PersonTable.Nobody;
        }
        Scribe_Values.Look(ref number, key, PersonTable.Nobody);
        if (Scribe.mode == LoadSaveMode.LoadingVars) stored = number;
    }

    /// <summary>The table's part of the save: a key is written only where it holds something, so a game in which nobody moved is saved as before.</summary>
    internal static void Expose(this PersonTable table)
    {
        Look(ref table.Settled, "PhobosPersonsSettled");
        Look(ref table.Borrowed, "PhobosPersonsBorrowed");
        Look(ref table.Bodies, "PhobosPersonsBodies");
        Look(ref table.Texts, "PhobosPersonsTexts");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        if (table.Mend() is > 0 and int gone) Log.Message("[D'thorga Framework] " + gone + " entries of who lives in which body said nothing and were dropped.");
    }

    /// <summary>A dictionary by number, its key left out of the save while it is empty.</summary>
    internal static void Look<T>(ref Dictionary<int, T> part, string key)
    {
        if (Scribe.mode == LoadSaveMode.Saving && part.Count == 0) return;
        Dictionary<int, T>? read = part;
        Scribe_Collections.Look(ref read, key, LookMode.Value, LookMode.Value);
        part = read ?? new Dictionary<int, T>();
    }
}

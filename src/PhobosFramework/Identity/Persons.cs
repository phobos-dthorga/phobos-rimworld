using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>Who moved: the person's number, the body they left where it is known, the one they live in now, and the person who has no body because of
/// it (<see cref="PersonTable.Nobody"/> for nobody), with the name they had, for by now the body has the other's (Framework 0.1065.0).</summary>
public readonly record struct PersonMove(int Person, Pawn? From, Pawn To, int Displaced, string DisplacedName = "");

/// <summary>
/// What a mod that keeps minds outside bodies answers for us: whether this person has no living body of their own and their mind is kept somewhere all the
/// same. No for somebody who lives, even with a copy of their mind kept beside them.
/// </summary>
public interface IPersonAnswerer
{
    /// <param name="leaving">A dead body that is being destroyed at this moment: a mind still inside it goes with it, and does not count (Framework 0.1065.0).</param>
    bool Holds(int person, Pawn? leaving = null);

    /// <summary>The thing that holds their mind (Framework 0.1066.0): the stack itself, or the dead body it is still in. Null for somebody who lives, and where it is nowhere.</summary>
    Thing? StackOf(int person);

    /// <summary>The number of a kept copy of them (Framework 0.1066.0), a person of its own, or null where there is none.</summary>
    int? CopyOf(int person);

    /// <summary>A game has just begun or been loaded (Framework 0.1065.0): say again who is awake in a far body, for which body they live in is not saved.</summary>
    void Loaded();
}

/// <summary>
/// Who a body is (Framework 0.1032.0; docs/development/other-mods/altered-carbon-plans.md, SV84 to SV89): the one place our mods ask, so that a person's
/// records follow the mind into a new body. With nobody ever moved, as in every game without a mod that moves minds, each answer is the body's own number
/// and text, and nothing is saved.
/// <para>Ask by what a record is about: hours, letters and a licence are the person's (<see cref="Of"/>, <see cref="LoadIdOf"/>); wounds, a bed and a
/// "searched" mark are the body's, and keep the pawn's own number.</para>
/// <para>Cost: one look in a table that is nearly always empty, and none where it is.</para>
/// </summary>
public static partial class Persons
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

    /// <summary>The number of the person who lives in the body of this number, for a record that holds no pawn (Framework 0.1065.0).</summary>
    public static int PersonOfBody(int body) => Table is { Empty: false } table ? table.SettledOf(body) : body;

    /// <summary>The text that person has in the saves. <paramref name="own"/> is what the body itself is called there.</summary>
    public static string TextOfBody(int body, string own) => Table is { Empty: false } table ? table.TextOf(table.SettledOf(body), own) : own;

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
    public static PersonState StateOf(int person, Pawn? body)
    {
        bool living = body is { Dead: false, Discarded: false } && SettledOf(body) == person && !LeftBehind(body);
        return PersonTable.State(living, !living && Kept(person));
    }

    /// <summary>Whether this person has no body, and their mind is kept somewhere all the same.</summary>
    /// <param name="leaving">As for <see cref="IPersonAnswerer.Holds"/>.</param>
    public static bool Kept(int person, Pawn? leaving = null) => Answerer?.Holds(person, leaving) == true;

    /// <summary>What holds the mind of somebody with no living body: a stack, or the dead body it is still in; null where it is nowhere, or nothing keeps minds.</summary>
    public static Thing? StackOf(int person) => Answerer?.StackOf(person);

    /// <summary>A kept copy of somebody with no living body: the number of the person who would wake from it. Null where there is none.</summary>
    public static int? CopyOf(int person) => Answerer?.CopyOf(person);

    /// <summary>
    /// Asked of the body a record holds (Framework 0.1033.0): whether the person who lived in it is not in it and not dead either, for they live elsewhere or
    /// their mind is kept. The body may be dead, or alive and empty: nobody answers in it. False in every game where no mind can move, so a death is a
    /// death there.
    /// </summary>
    public static bool Outlives(Pawn body) => (Answerer != null || !Empty) && (LeftBehind(body) || Kept(SettledOf(body)));

    /// <summary>
    /// Whether a saved reference to this body must be written though it is dead or gone from the map, for the person outlives it: what
    /// <c>Scribe_References.Look</c> asks as <c>saveDestroyedThings</c>. False where no mind can move, so such a game is saved as before.
    /// </summary>
    public static bool SavesDead(Pawn? held) => held is { Discarded: false } body && Outlives(body);

    /// <summary>
    /// Does something about a death once it is sure that the person died, and not only their body: at once where no mind can move; else as the tick ends, for a
    /// mind is taken out of a body as it dies and is only then kept. Nothing is done for somebody who outlives it, now or later.
    /// </summary>
    public static void WhenGone(Pawn body, Action ifGone)
    {
        if (IsStandIn(body)) return;
        if (Answerer == null && Empty || IdentityCards.Kept is not { } kept) ifGone();
        else if (!LeftBehind(body)) kept.deaths.Add((body, ifGone));
    }

    /// <summary>What waited for the end of a tick is settled: each on its own, so a fault in one never keeps the others from it.</summary>
    internal static void SettleDeaths(GameComponent_PhobosIdentity kept)
    {
        if (kept.deaths.Count == 0) return;
        List<(Pawn Body, Action IfGone)> due = kept.deaths.ToList();
        kept.deaths.Clear();
        foreach ((Pawn body, Action ifGone) in due)
        {
            if (!body.Dead) continue;
            if (Outlives(body))
            {
                // Told later, if their mind is lost too (Framework 0.1065.0).
                if (!LeftBehind(body)) kept.owed[SettledOf(body)] = body.LabelShortCap;
                continue;
            }
            try { ifGone(); }
            catch (Exception error) { Log.Error("[D'thorga Framework] News of a death could not be told: " + error); }
        }
    }

    /// <summary>
    /// A person lives in this body from now on: for the tie-in with a mod that moves minds, and nobody else. Tells every record that asked to be told.
    /// </summary>
    /// <param name="displacedName">What whoever lived in the body until now was called (Framework 0.1065.0): by the time a move is known it has the other's name.</param>
    /// <param name="tellDisplaced">They were one of the colony's: if nothing keeps them, their death is told under that name.</param>
    /// <param name="toDie">The body was made up for them to die in, for what kept their mind is destroyed: nothing that waited for them is given back.</param>
    public static void Move(int person, Pawn? from, Pawn to, string text, string displacedName = "", bool tellDisplaced = false, bool toDie = false)
    {
        if (IdentityCards.Kept is not { } kept) return;
        int before = kept.persons.BodyOf(person);
        // Read off the bodies while each still answers with whoever is leaving it.
        if (from != null) Duplicates.Remember(kept, from);
        Duplicates.Remember(kept, to);
        if (from != null) Health.CareFollows.Remember(kept, from);
        Health.CareFollows.Remember(kept, to);
        int displaced = kept.persons.Move(person, to.thingIDNumber, text, to.ThingID);
        if (before == kept.persons.BodyOf(person)) return;
        kept.owed.Remove(person);
        if (toDie)
        {
            kept.places.Remove(person);
            kept.care.Remove(person);
            kept.copiesAsleep.Remove(person);
        }
        kept.lastBody[person] = to;
        if (displaced != PersonTable.Nobody)
        {
            kept.lastBody.Remove(displaced);
            if (tellDisplaced && displacedName.Length > 0) kept.owed[displaced] = displacedName;
        }
        IdentityCards.Changed();
        var move = new PersonMove(person, from, to, displaced, displacedName);
        Tell(Correspondence.Correspondences.Follow, move);
        Tell(static each => Settling.GameComponent_PhobosHeldMemories.Current?.Follow(each), move);
        Tell(Health.CareFollows.Follow, move);
        if (Moved != null)
            foreach (Delegate told in Moved.GetInvocationList()) Tell((Action<PersonMove>)told, move);
        // Whatever nobody asked back is for something that is no more.
        kept.places.Remove(person);
        Duplicates.Woke(kept, person, to);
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

    /// <summary>
    /// The body in which whoever lives in this one is awake: this one, but for a colonist away in a far body. Null while somebody else is awake in it and they
    /// themselves are awake nowhere. What reaches a person, as a letter, a grief or an order does, goes to it.
    /// </summary>
    public static Pawn? AwakeBody(Pawn livesIn)
    {
        if (Empty) return livesIn;
        return Among(RimWorld.PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists, SettledOf(livesIn)) ?? (Of(livesIn) == SettledOf(livesIn) ? livesIn : null);
    }

    /// <summary>
    /// For a record that holds one pawn and is told of a move: whom it should hold now. The new body, where it held the one who moved, in any body they had;
    /// null where it held somebody who has no body any more, for the pawn is another person now; else what it held.
    /// </summary>
    public static Pawn? After(PersonMove move, Pawn? held) =>
        held == null ? null : held == move.To ? move.Displaced == PersonTable.Nobody ? held : null : SettledOf(held) == move.Person ? move.To : held;

    /// <summary>A list that names people: whoever moved is named in their new body, and whoever has none any more is left out.</summary>
    public static void Change(List<Pawn> people, PersonMove move)
    {
        for (int i = people.Count - 1; i >= 0; i--)
        {
            if (After(move, people[i]) is { } now) people[i] = now;
            else people.RemoveAt(i);
        }
    }

    /// <summary>As the list, for a set.</summary>
    public static void Change(HashSet<Pawn> people, PersonMove move)
    {
        bool theirs = people.Any(held => held != move.To && SettledOf(held) == move.Person);
        if (theirs) people.RemoveWhere(held => held != move.To && SettledOf(held) == move.Person);
        if (theirs) people.Add(move.To);
        else if (move.Displaced != PersonTable.Nobody) people.Remove(move.To);
    }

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

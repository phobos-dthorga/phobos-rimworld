using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>Somebody whose death was held back while their mind was kept, and who is lost now after all: their number, their text in the saves, the name they had,
/// and their last body where one is still known.</summary>
public readonly record struct PersonLost(int Person, string Text, string Name, Pawn? Body);

/// <summary>
/// What is kept for people who have no body for now (Framework 0.1065.0; docs/development/other-mods/altered-carbon-plans.md, step 11): whose death has not been told
/// yet, and which places wait for them, as a watch or a captain's chair. All of it is empty, and in no save, in a game where no mind can move.
/// <para>Cost: one look a game hour while anybody is kept, and none otherwise.</para>
/// </summary>
public static partial class Persons
{
    static readonly ConditionalWeakTable<Pawn, object> standIns = new();

    /// <summary>Somebody is lost for good whose death was held back while their mind was kept. Raised once for each, within a game hour. Never for somebody whose
    /// mind was put in a body to die there: that body's death is told as any other.</summary>
    public static event Action<PersonLost>? Gone;

    /// <summary>This pawn is a body another mod made up for an instant to stand for somebody, who lives on elsewhere: nothing is told of its death.</summary>
    public static void StandIn(Pawn pawn) => standIns.GetValue(pawn, static _ => new object());

    static bool IsStandIn(Pawn pawn) => standIns.TryGetValue(pawn, out _);

    static bool LivesIn(Pawn body, int person) => body is { Dead: false, Destroyed: false, Discarded: false } && SettledOf(body) == person && !LeftBehind(body);

    /// <summary>The living body this person has anywhere in the game, or null: a look through everybody, so never ask it each tick.</summary>
    public static Pawn? LivingBody(int person)
    {
        if (IdentityCards.Kept is { } kept && kept.lastBody.TryGetValue(person, out Pawn? last) && LivesIn(last, person)) return last;
        foreach (Pawn body in PawnsFinder.AllMapsWorldAndTemporary_Alive)
            if (LivesIn(body, person)) return body;
        return null;
    }

    /// <summary>Takes out of <paramref name="people"/> whoever has a living body, in one look through everybody.</summary>
    public static void WithoutTheLiving(HashSet<int> people)
    {
        if (people.Count == 0) return;
        if (IdentityCards.Kept is { } kept)
            foreach (KeyValuePair<int, Pawn> last in kept.lastBody)
                if (LivesIn(last.Value, last.Key)) people.Remove(last.Key);
        foreach (Pawn body in PawnsFinder.AllMapsWorldAndTemporary_Alive)
            if (SettledOf(body) is var person && people.Contains(person) && LivesIn(body, person)) people.Remove(person);
    }

    /// <summary>Whoever lives in this body has left it, and it goes on living with nobody in it. For the tie-in with a mod that moves minds.</summary>
    public static void Leave(Pawn body)
    {
        if (IdentityCards.Kept is not { } kept) return;
        Duplicates.Remember(kept, body);
        Health.CareFollows.Remember(kept, body);
        int person = SettledOf(body);
        if (!kept.persons.Leave(body.thingIDNumber, body.ThingID)) return;
        kept.lastBody.Remove(person);
        IdentityCards.Changed();
    }

    /// <summary>A body with a mind in it that may outlive it is dying: what belongs to the person and is written on the body is read off it now.</summary>
    public static void Dying(Pawn body)
    {
        if (IdentityCards.Kept is not { } kept || LeftBehind(body)) return;
        Duplicates.Remember(kept, body);
        Health.CareFollows.Remember(kept, body);
    }

    /// <summary>Every far body but these is its own again: for a tie-in, once a game is loaded.</summary>
    public static void OnlyBorrowed(ICollection<int> farBodies)
    {
        if (IdentityCards.Kept is not { } kept) return;
        foreach (int far in kept.persons.Borrowed.Keys.Where(far => !farBodies.Contains(far)).ToList())
        {
            kept.awayFrom.Remove(far);
            if (kept.persons.GiveBack(far)) IdentityCards.Changed();
        }
    }

    /// <summary>The name of whoever is awake in this body, for a list of people: with a word that their own rests at home where they are away in a far one.</summary>
    public static string NameFor(Pawn body) => Of(body) == SettledOf(body) || Home(body) == null ? body.LabelShortCap
        : "PhobosIdentity_RestsAtHome".Translate(body.LabelShortCap.Named("NAME")).Resolve();

    // ---- Places that wait for somebody ----

    /// <summary>A place somebody has lost with their body is theirs again when they wake in another: a watch, a captaincy. <paramref name="place"/> is the record's own
    /// word for it, with no semicolon in it.</summary>
    public static void KeepPlace(int person, string place)
    {
        if (IdentityCards.Kept is not { } kept || PlacesOf(kept, person).Contains(place)) return;
        kept.places[person] = kept.places.TryGetValue(person, out string? has) ? has + ";" + place : place;
    }

    /// <summary>Whether that place waited for them; it waits no longer.</summary>
    public static bool TakePlace(int person, string place)
    {
        if (IdentityCards.Kept is not { } kept) return false;
        List<string> left = PlacesOf(kept, person);
        if (!left.Remove(place)) return false;
        if (left.Count == 0) kept.places.Remove(person);
        else kept.places[person] = string.Join(";", left);
        return true;
    }

    static List<string> PlacesOf(GameComponent_PhobosIdentity kept, int person) => kept.places.TryGetValue(person, out string? has) ? has.Split(';').ToList() : new List<string>();

    // ---- Once a game hour ----

    /// <summary>Whether anybody is waited for.</summary>
    internal static bool Waits(GameComponent_PhobosIdentity kept) => kept.owed.Count > 0 || kept.places.Count > 0 || kept.care.Count > 0;

    /// <summary>Whoever was kept and is kept no more: awake again and nothing is due, or lost, and it is told now.</summary>
    internal static void LookForLost(GameComponent_PhobosIdentity kept)
    {
        var waitedFor = new HashSet<int>(kept.owed.Keys.Concat(kept.places.Keys).Concat(kept.care.Keys).Where(static person => !Kept(person)));
        if (waitedFor.Count == 0) return;
        var lost = new HashSet<int>(waitedFor);
        WithoutTheLiving(lost);
        foreach (int person in waitedFor)
        {
            kept.care.Remove(person);
            kept.places.Remove(person);
            if (!kept.owed.Remove(person, out string? name) || !lost.Contains(person)) continue;
            Pawn? body = LastBody(person);
            var told = new PersonLost(person, kept.persons.TextOf(person, body?.ThingID ?? ""), name, body);
            bool heard = true;
            foreach (Action<PersonLost> each in Gone?.GetInvocationList().Cast<Action<PersonLost>>() ?? Array.Empty<Action<PersonLost>>())
                try { each(told); }
                catch (Exception error)
                {
                    heard = false;
                    Log.Error("[D'thorga Framework] News of a lost mind could not be told (" + each.Method.DeclaringType?.Name + "): " + error);
                }
            if (Seen.WantsResult("framework.mind-lost", heard, body)) Seen.Result("framework.mind-lost", heard, body, name);
        }
    }

    static Pawn? LastBody(int person)
    {
        foreach (Map map in Find.Maps)
            foreach (Thing each in map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse))
                if (each is Corpse { InnerPawn: { } inside } && SettledOf(inside) == person && !LeftBehind(inside)) return inside;
        foreach (Pawn each in Find.WorldPawns.AllPawnsDead)
            if (SettledOf(each) == person && !LeftBehind(each)) return each;
        return null;
    }

    /// <summary>A game has begun or been loaded. With nothing that moves minds any more, nobody is in a far body.</summary>
    internal static void Loaded()
    {
        if (Answerer == null) OnlyBorrowed(Array.Empty<int>());
        else Answerer.Loaded();
    }
}

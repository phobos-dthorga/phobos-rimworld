using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.Tapes;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The one place in this mod that hears of somebody living in another body now (Radio 0.623.0; docs/development/other-mods/altered-carbon-plans.md, SV89): it tells
/// each record that keeps the pawn itself. What keeps a number or a text needs no telling.
/// <para>Cost: nothing until somebody moves; then a look at each of those short lists, once.</para>
/// </summary>
public static class PeopleFollow
{
    public static void Listen()
    {
        Persons.Moved += Moved;
        Persons.Gone += Lost;
    }

    /// <summary>Somebody is lost whose death was held back while their mind was kept (Radio 0.636.0): it is told now, as it would have been then.</summary>
    static void Lost(PersonLost lost)
    {
        TapeRegistry.Died(lost.Text);
        if (lost.Body is { } body) LifeNews.Happened(LifeEvent.Death, body);
        else Gazette.Died(lost.Person, lost.Name);
    }

    static void Moved(PersonMove move)
    {
        Tell(RadioFriends.Follow, move);
        Tell(RadioPenFriends.Follow, move);
        Tell(TapeRegistry.Follow, move);
        Tell(RadioSilentKey.Follow, move);
        Tell(WatchRoster.Follow, move);
        Tell(RadioGuests.Follow, move);
        Tell(FactionDoctors.Follow, move);
        Tell(PeopleMet.Follow, move);
        Tell(WorldPost.Follow, move);
        Tell(RoadPost.Follow, move);
        Tell(LastHeard.Follow, move);
        Tell(MailedTherapy.Follow, move);
        Tell(SeaLetters.Follow, move);
        Tell(VlfTimetable.Follow, move);
        Tell(ClientStates.Follow, move);
        Tell(Betting.Follow, move);
    }

    static void Tell(Action<PersonMove> told, PersonMove move)
    {
        try { told(move); }
        catch (Exception error) { Log.Error("[D'thorga Radio Framework] " + told.Method.DeclaringType?.Name + " could not follow somebody into a new body: " + error); }
    }

    // ---- What is held for each colonist by their body ----

    /// <summary>What is held for whoever is awake in this body: by the body they live in, or by number where they have none or had none until now.</summary>
    internal static T? Held<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside, Pawn colonist) where T : class =>
        (Persons.Home(colonist) is { } home ? held.GetValueOrDefault(home) : null) ?? (aside.Count == 0 ? null : aside.GetValueOrDefault(Persons.Of(colonist)));

    /// <summary>Holds it for them, in the same place.</summary>
    internal static void Hold<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside, Pawn colonist, T what) where T : class
    {
        aside.Remove(Persons.Of(colonist));
        if (Persons.Home(colonist) is { } home) held[home] = what;
        else aside[Persons.Of(colonist)] = what;
    }

    /// <summary>
    /// Everything held, each with the body its person is awake in now: for whatever reaches somebody, as a letter or a grief does. Whoever is awake nowhere, or
    /// whose body somebody else is awake in, is left out until they are. A list of its own, so the record may change meanwhile.
    /// </summary>
    internal static List<(Pawn Body, T What)> Awake<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside) where T : class
    {
        if (Persons.Empty) return held.Select(static pair => (pair.Key, pair.Value)).ToList();
        var all = new List<(Pawn, T)>();
        foreach (KeyValuePair<Pawn, T> pair in held)
            if (Persons.AwakeBody(pair.Key) is { } awake) all.Add((awake, pair.Value));
        List<Pawn> living = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
        foreach (KeyValuePair<int, T> pair in aside)
            if (Persons.Among(living, pair.Key) is { } body) all.Add((body, pair.Value));
        return all;
    }

    /// <summary>It is held for nobody any more.</summary>
    internal static void Drop<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside, T what) where T : class
    {
        held.RemoveAll(pair => pair.Value == what);
        if (aside.Count > 0) aside.RemoveAll(pair => pair.Value == what);
    }

    /// <summary>
    /// What is held for each person moves with them. <paramref name="aside"/> holds it by number for whoever has no body: their old one may be somebody
    /// else's by now, and the game forgets a dead one in time.
    /// </summary>
    internal static void Change<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside, PersonMove move) where T : class
    {
        if (move.Displaced != PersonTable.Nobody && held.Remove(move.To, out T? theirs)) aside[move.Displaced] = theirs;
        T? own = null;
        foreach (Pawn body in held.Keys.Where(body => body != move.To && Persons.SettledOf(body) == move.Person).ToList()) held.Remove(body, out own);
        if (aside.Remove(move.Person, out T? kept)) own ??= kept;
        if (own != null) held.TryAdd(move.To, own);
    }

    /// <summary>
    /// The hourly tidying before a record lets its dead go: whoever is kept is put aside by number. What is aside for somebody who is kept no more is theirs
    /// again where they woke in their own body, and is handed to <paramref name="over"/> where they are gone. Does nothing where no mind can move.
    /// </summary>
    internal static void SetAside<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside, Action<T>? over = null) where T : class
    {
        PutAside(held, aside);
        if (aside.Count == 0) return;
        foreach (int person in aside.Keys.Where(static person => !Persons.Kept(person)).ToList())
        {
            if (!aside.Remove(person, out T? theirs)) continue;
            Pawn? body = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction.FirstOrDefault(each => Persons.SettledOf(each) == person && !Persons.LeftBehind(each));
            if (body == null || !held.TryAdd(body, theirs)) over?.Invoke(theirs);
        }
    }

    /// <summary>Whoever is kept is put aside by number: each hour, and before a save, for the game writes no dead body as a key.</summary>
    internal static void PutAside<T>(Dictionary<Pawn, T> held, Dictionary<int, T> aside) where T : class
    {
        if (Persons.Answerer == null) return;
        foreach (Pawn body in held.Keys.Where(static body => !Persons.LeftBehind(body) && Persons.Kept(Persons.SettledOf(body))).ToList())
            if (held.Remove(body, out T? theirs)) aside[Persons.SettledOf(body)] = theirs;
    }

    /// <summary>What is aside, in the save only where there is any: so a game in which nobody moved is saved as before.</summary>
    internal static void Look<T>(ref Dictionary<int, T> aside, string key) where T : class, IExposable
    {
        if (Scribe.mode == LoadSaveMode.Saving && aside.Count == 0) return;
        Dictionary<int, T>? read = aside;
        Scribe_Collections.Look(ref read, key, LookMode.Value, LookMode.Deep);
        aside = read ?? new Dictionary<int, T>();
    }
}

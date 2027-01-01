using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Where a person is: a living body holds them; none does, but something keeps their mind; or neither (SV88).</summary>
public enum PersonState { Living, Kept, Gone }

/// <summary>
/// Which person is in which body, where a mind can move (Framework 0.1032.0; docs/development/other-mods/altered-carbon-plans.md, SV84 to SV88). A
/// person's number is the number of the first body we knew them in, so while nobody has ever moved the table is empty and every answer is the body's
/// own number.
/// <para>Two layers, kept apart. <b>Settled</b>: who lives in a body, until they move again. <b>Borrowed</b>: who is awake in a far body for a while,
/// laid over the top. With one layer, the far body's own person would look gone while somebody else borrows it, and their letters would end.</para>
/// <para>Game-free: bodies and persons are numbers, and a person's first name in the saves is a text.</para>
/// </summary>
public sealed class PersonTable
{
    /// <summary>No body, or no person: what <see cref="BodyOf"/> says of somebody displaced, and <see cref="Move"/> where nobody was.</summary>
    public const int Nobody = -1;

    /// <summary>Body to the person living in it, where that is not the body's own number.</summary>
    public Dictionary<int, int> Settled = new();
    /// <summary>Far body to the person awake in it for now.</summary>
    public Dictionary<int, int> Borrowed = new();
    /// <summary>Person to the body they live in now, or <see cref="Nobody"/>; no entry means the body with their own number.</summary>
    public Dictionary<int, int> Bodies = new();
    /// <summary>Person to the text their first body had in the saves, kept from their first move or their first time in a far body on.</summary>
    public Dictionary<int, string> Texts = new();

    public bool Empty => Settled.Count == 0 && Borrowed.Count == 0 && Bodies.Count == 0;

    /// <summary>The person in this body now: whoever borrows it, else whoever lives in it.</summary>
    public int Of(int body) => Borrowed.TryGetValue(body, out int far) ? far : SettledOf(body);

    /// <summary>The person who lives in this body, whoever may be borrowing it. A body somebody has left still answers with them.</summary>
    public int SettledOf(int body) => Settled.TryGetValue(body, out int person) ? person : body;

    /// <summary>The body this person lives in, or <see cref="Nobody"/> once they were displaced from it.</summary>
    public int BodyOf(int person) => Bodies.TryGetValue(person, out int body) ? body : person;

    /// <summary>Whether whoever lived in this body lives elsewhere now, or was displaced from it: an old shell.</summary>
    public bool LeftBehind(int body) => BodyOf(SettledOf(body)) != body;

    /// <summary>The text this person has in the saves: their first body's, or <paramref name="own"/> where they never moved.</summary>
    public string TextOf(int person, string own) => Texts.TryGetValue(person, out string? text) ? text : own;

    /// <summary>
    /// A person lives in this body from now on. <paramref name="text"/> is what they are called in the saves, used at their first move only;
    /// <paramref name="bodyText"/> is what the body is called there, kept for whoever is displaced from their first one. Returns who was living there and has no body now, or <see cref="Nobody"/>: an empty shell displaces nobody, and nor does somebody moving to where they are.
    /// </summary>
    public int Move(int person, int to, string text, string bodyText)
    {
        if (person == Nobody || to == Nobody) return Nobody;
        int before = SettledOf(to);
        bool wasTheirs = before == person || LeftBehind(to);
        if (before == person && BodyOf(person) == to) return Nobody;
        if (!Texts.ContainsKey(person)) Texts[person] = text;
        if (person == to) Settled.Remove(to);
        else Settled[to] = person;
        if (!wasTheirs)
        {
            Bodies[before] = Nobody;
            if (before == to && !Texts.ContainsKey(before)) Texts[before] = bodyText;
        }
        // Home again in their first body: no entry, as before they ever left.
        if (person == to) Bodies.Remove(person);
        else Bodies[person] = to;
        return wasTheirs ? Nobody : before;
    }

    /// <summary>
    /// Somebody is awake in a far body for a while. <paramref name="text"/> is what they are called in the saves, or the far body would answer with its
    /// own text beside their number. Borrowing the body they live in is nothing. Says whether anything changed.
    /// </summary>
    public bool Borrow(int person, int far, string text)
    {
        if (person == Nobody || far == Nobody || SettledOf(far) == person || Borrowed.TryGetValue(far, out int now) && now == person) return false;
        if (!Texts.ContainsKey(person)) Texts[person] = text;
        Borrowed[far] = person;
        return true;
    }

    /// <summary>
    /// Whoever lives in this body has left it and lives nowhere now, as where their mind was taken out of a body that goes on living (Framework 0.1065.0).
    /// <paramref name="bodyText"/> is what the body is called in the saves. Says whether anybody was there.
    /// </summary>
    public bool Leave(int body, string bodyText)
    {
        if (body == Nobody || LeftBehind(body)) return false;
        int person = SettledOf(body);
        if (!Texts.ContainsKey(person)) Texts[person] = bodyText;
        Bodies[person] = Nobody;
        return true;
    }

    /// <summary>The far body is its own again. Never touches who lives where.</summary>
    public bool GiveBack(int far) => Borrowed.Remove(far);

    /// <summary>
    /// Mends what a save could hold after a mod was taken out or a file was edited: an entry that says nothing, and a person said to live in a body that is
    /// settled by somebody else. Returns how many entries went.
    /// </summary>
    public int Mend()
    {
        int gone = 0;
        foreach (int body in new List<int>(Settled.Keys))
            if (Settled[body] == body) { Settled.Remove(body); gone++; }
        foreach (int person in new List<int>(Bodies.Keys))
        {
            int body = Bodies[person];
            if (body == Nobody || SettledOf(body) == person) continue;
            Bodies[person] = Nobody;
            gone++;
        }
        return gone;
    }

    /// <summary>Living, kept or gone, from whether a living body holds them and whether anything keeps their mind.</summary>
    public static PersonState State(bool living, bool held) => living ? PersonState.Living : held ? PersonState.Kept : PersonState.Gone;
}

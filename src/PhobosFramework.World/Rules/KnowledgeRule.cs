using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Who knows something (FA97 in docs/development/faction-attacks.md). Saved by name: never rename one.</summary>
public enum KnowerKind
{
    /// <summary>A faction, by its load ID.</summary>
    Faction,
    /// <summary>A town, by its world object ID.</summary>
    Town,
    /// <summary>A site that is no town (a camp, a station), by its world object ID.</summary>
    Site,
    /// <summary>The player's colony; its number is 0.</summary>
    Colony,
}

/// <summary>What is known of (FA97). Saved by name: never rename one.</summary>
public enum SubjectKind
{
    /// <summary>A thing, by its ID number.</summary>
    Thing,
    /// <summary>A world object, by its ID.</summary>
    WorldObject,
    /// <summary>A map, by its unique ID (the number a save's reference to the map is made of).</summary>
    Map,
    /// <summary>A world tile, by its number.</summary>
    Tile,
    /// <summary>A kind of thing, by a number its way of learning gives meaning to.</summary>
    Kind,
    /// <summary>A plan of attack, by its number in the operations' ledger (Framework 0.714.0; FA32).</summary>
    Plan,
}

/// <summary>Who knows, as a kind and a number.</summary>
public readonly record struct Knower(KnowerKind Kind, int Id)
{
    /// <summary>The player's colony.</summary>
    public static Knower Colony => new(KnowerKind.Colony, 0);
}

/// <summary>What is known of, as a kind and a number.</summary>
public readonly record struct Subject(SubjectKind Kind, int Id);

/// <summary>What a newer fact of the same knower, subject and way does to the one held (FA98).</summary>
public enum NewerFact
{
    /// <summary>It takes the older one's place, when learned and all (a newer picture).</summary>
    Replace,
    /// <summary>It moves the older one's end on, and the older one's date of learning stands (heard again).</summary>
    Extend,
}

/// <summary>
/// One fact of the knowledge kit, game-free (Framework 0.700.0; FA21 and FA97 in docs/development/faction-attacks.md): who knows, of what, how
/// they learned it (the defName of a way of learning), since when, until when, how sure, and a small detail (the things a picture held, as ID
/// numbers). All plain numbers, so a thing or a faction gone leaves nothing to resolve. The world side saves a class derived from it.
/// </summary>
public class KnownFact
{
    public KnowerKind knowerKind;
    public int knower;
    public SubjectKind subjectKind;
    public int subject;
    /// <summary>The way of learning's defName; kept as a word, so a fact whose mod is gone stays untouched.</summary>
    public string way = "";
    /// <summary>The tick it was learned.</summary>
    public int learned;
    /// <summary>The tick it ends at; <see cref="KnowledgeRule.Never"/> when it lasts until replaced or forgotten.</summary>
    public int until = KnowledgeRule.Never;
    /// <summary>How sure the knower is, from none to wholly (1).</summary>
    public float sure = 1f;
    /// <summary>Plain numbers the way gives meaning to; empty for most.</summary>
    public List<int> detail = new();
    /// <summary>For a lasting fact made from another (Framework 0.970.0; WM1): the way it came by, as a word. Empty for most.</summary>
    public string from = "";

    public Knower Knower => new(knowerKind, knower);

    public Subject Subject => new(subjectKind, subject);
}

/// <summary>
/// The knowledge kit's rule, game-free (Framework 0.700.0; FA96 to FA104 in docs/development/faction-attacks.md): whether a fact still holds at a
/// tick, what a newer fact does to an older one, and which go first when a knower holds too many. Only what the first three stores need (radars
/// heard, satellite pictures, found emitters); the half-lives and stages of FA98 wait for a store that uses them.
/// <para>Cost: a walk of the list given, on each note; nothing between.</para>
/// </summary>
public static class KnowledgeRule
{
    /// <summary>The end of a fact that lasts until replaced or forgotten.</summary>
    public const int Never = -1;

    /// <summary>Whether a fact still holds at this tick: one that never ends always does; one that ends holds until its tick, not at it.</summary>
    public static bool Holds(KnownFact fact, int now) => fact.until == Never || now < fact.until;

    /// <summary>Whether two facts are of the same knower, subject and way.</summary>
    public static bool Same(KnownFact a, KnownFact b) =>
        a.knowerKind == b.knowerKind && a.knower == b.knower && a.subjectKind == b.subjectKind && a.subject == b.subject && a.way == b.way;

    /// <summary>
    /// Keeps a fact in <paramref name="facts"/>. With <paramref name="dropEnded"/>, first forgets every fact of the same way that has ended.
    /// A fact of the same knower, subject and way already held is then replaced, or has its end moved on to the new one's (<see cref="NewerFact"/>).
    /// True when this is news: no fact of the same knower, subject and way held at <paramref name="now"/>.
    /// </summary>
    /// <returns>The fact now held: <paramref name="fresh"/>, or the older one it extended.</returns>
    public static T Note<T>(List<T> facts, T fresh, NewerFact newer, bool dropEnded, int now, out bool news) where T : KnownFact
    {
        if (dropEnded) facts.RemoveAll(one => one.way == fresh.way && !Holds(one, now));
        int at = facts.FindIndex(one => Same(one, fresh));
        news = at < 0 || !Holds(facts[at], now);
        if (at < 0)
        {
            facts.Add(fresh);
            return fresh;
        }
        if (newer == NewerFact.Extend)
        {
            T held = facts[at];
            // Known again after it had ended: it is learned anew.
            if (news) held.learned = fresh.learned;
            held.until = fresh.until;
            held.sure = fresh.sure;
            held.detail = fresh.detail;
            held.from = fresh.from;
            return held;
        }
        facts[at] = fresh;
        return fresh;
    }

    /// <summary>
    /// The facts a knower holds beyond <paramref name="cap"/>, in the order they go: those that have ended first, then the longest known. None with a
    /// cap of none or less (no cap), or with no more than the cap held.
    /// </summary>
    public static List<T> OverCap<T>(IEnumerable<T> held, int cap, int now) where T : KnownFact
    {
        var all = new List<T>(held);
        var over = new List<T>();
        if (cap <= 0 || all.Count <= cap) return over;
        all.Sort((a, b) =>
        {
            int ended = Holds(a, now).CompareTo(Holds(b, now));
            return ended != 0 ? ended : a.learned.CompareTo(b.learned);
        });
        over.AddRange(all.GetRange(0, all.Count - cap));
        return over;
    }

    /// <summary>
    /// What one knower knew, another knows from now on (Framework 0.1002.0; SI35 in docs/development/signals-intelligence-ledger.md): for a knower that had two
    /// names. Where both held the same fact by the same way, the newer stays; facts learned by different ways are never merged, as each way is a source of
    /// its own. Doing it twice changes nothing. The number renamed or dropped.
    /// </summary>
    public static int Rename<T>(List<T> facts, Knower from, Knower to) where T : KnownFact
    {
        if (from == to) return 0;
        int changed = 0;
        for (int i = facts.Count - 1; i >= 0; i--)
        {
            T fact = facts[i];
            if (fact.Knower != from) continue;
            changed++;
            int other = facts.FindIndex(one => one.Knower == to && one.Subject == fact.Subject && one.way == fact.way);
            if (other >= 0 && facts[other].learned >= fact.learned)
            {
                facts.RemoveAt(i);
                continue;
            }
            (fact.knowerKind, fact.knower) = (to.Kind, to.Id);
            if (other < 0) continue;
            facts.RemoveAt(other);
            if (other < i) i--;
        }
        return changed;
    }

    /// <summary>Whether a fact was learned within <paramref name="ticks"/> of <paramref name="now"/> (a picture's days of use), the edge counting.</summary>
    public static bool LearnedWithin(KnownFact fact, int ticks, int now) => fact.learned >= now - ticks;

    /// <summary>The ticks a way's lasting in hours comes to; <see cref="Never"/> for none or less.</summary>
    public static int Lasting(float hours, int ticksPerHour) => hours > 0f ? (int)Math.Round(hours * ticksPerHour) : Never;
}

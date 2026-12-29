using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Knowledge;

/// <summary>A fact of the knowledge kit as a save holds it (<see cref="KnownFact"/>): plain numbers and words, under keys that never change.</summary>
public sealed class PhobosKnownFact : KnownFact, IExposable
{
    public void ExposeData()
    {
        Scribe_Values.Look(ref knowerKind, "PhobosKnowerKind");
        Scribe_Values.Look(ref knower, "PhobosKnower");
        Scribe_Values.Look(ref subjectKind, "PhobosSubjectKind");
        Scribe_Values.Look(ref subject, "PhobosSubject");
        string? named = way;
        Scribe_Values.Look(ref named, "PhobosWay");
        way = named ?? "";
        Scribe_Values.Look(ref learned, "PhobosLearned");
        Scribe_Values.Look(ref until, "PhobosUntil", KnowledgeRule.Never);
        Scribe_Values.Look(ref sure, "PhobosSure", 1f);
        Scribe_Collections.Look(ref detail, "PhobosDetail", LookMode.Value);
        // Written only where it says something (Framework 0.970.0), so most facts take no more room than before.
        string? came = from.NullOrEmpty() ? null : from;
        Scribe_Values.Look(ref came, "PhobosFrom");
        from = came ?? "";
        if (Scribe.mode == LoadSaveMode.PostLoadInit) detail ??= new List<int>();
    }
}

/// <summary>The numbers the kit names knowers and subjects by, from the game's own.</summary>
public static class Known
{
    /// <summary>
    /// A faction as a knower. <b>The player's is the colony</b> (Framework 0.1002.0; SI35 in docs/development/signals-intelligence-ledger.md): one knower has one
    /// name, whichever sensor learned the fact. Every knower that is a faction is made here (the code guard "faction-knower").
    /// </summary>
    public static Knower Of(Faction faction) => faction.IsPlayer ? Knower.Colony : new(KnowerKind.Faction, faction.loadID);

    public static Subject Of(Thing thing) => new(SubjectKind.Thing, thing.thingIDNumber);

    /// <summary>A map by its unique ID: the number the game's own reference to a map is made of ("Map_" and it), so as lasting as that reference.</summary>
    public static Subject Of(Map map) => new(SubjectKind.Map, map.uniqueID);

    public static Subject Of(WorldObject place) => new(SubjectKind.WorldObject, place.ID);

    /// <summary>The faction a fact's knower is, while it is in the game: the player's for what the colony knows; null for a town, a site or a faction gone.</summary>
    public static Faction? FactionOf(KnownFact fact)
    {
        if (fact.Knower == Knower.Colony) return Faction.OfPlayerSilentFail;
        if (fact.knowerKind != KnowerKind.Faction) return null;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
            if (faction.loadID == fact.knower) return faction;
        return null;
    }

    /// <summary>The map of this unique ID while it is loaded; null otherwise.</summary>
    public static Map? MapOf(int uniqueID)
    {
        foreach (Map map in Find.Maps)
            if (map.uniqueID == uniqueID) return map;
        return null;
    }
}

/// <summary>
/// The knowledge kit (Framework 0.700.0; FA21, FA96 to FA104 in docs/development/faction-attacks.md): one store of who knows what, since when and
/// how they learned it, for any mod. A store writes a fact when something is learned (a radar heard, a picture from orbit, an emitter fixed) and
/// asks when it needs to know; the sensing that leads to a fact stays with the store (FA100). Facts are plain numbers, so a thing, a map or a
/// faction that is gone leaves nothing to resolve: a number that finds nothing is simply not there.
/// <para>In the core, which always loads, so a save never names a class that can vanish (as <c>GameComponent_PhobosPartStore</c>). Its names are
/// not promised to modders yet.</para>
/// <para>Cost: nothing ticks. A note walks the facts once and keeps the index by subject up to date; an ask by subject looks it up. Only a
/// forgetting by match lets the index go, to be worked out again at the next ask.</para>
/// </summary>
public sealed class GameComponent_PhobosKnowledge : GameComponent
{
    List<PhobosKnownFact> facts = new();

    /// <summary>The facts by subject; a cache, built on the first ask and kept up to date by each note, never saved.</summary>
    Dictionary<Subject, List<PhobosKnownFact>>? bySubject;

    /// <summary>The game's component, kept once found: a cache, not saved.</summary>
    static GameComponent_PhobosKnowledge? kept;
    static Game? keptFor;

    public GameComponent_PhobosKnowledge(Game game) { }

    /// <summary>The kit of the game in play; null before a game exists.</summary>
    public static GameComponent_PhobosKnowledge? Current
    {
        get
        {
            Game? game = Verse.Current.Game;
            if (game == null) return null;
            if (game != keptFor || kept == null)
            {
                kept = game.GetComponent<GameComponent_PhobosKnowledge>();
                keptFor = game;
            }
            return kept;
        }
    }

    /// <summary>Every fact held, ended or not.</summary>
    public IReadOnlyList<PhobosKnownFact> Facts => facts;

    /// <summary>
    /// Notes what a knower learned of a subject, by a way. <paramref name="until"/> is the tick it ends at, <see cref="KnowledgeRule.Never"/> for
    /// none, or null for the way's own lasting. True when this is news: the knower did not know it by this way already. <paramref name="from"/>: for a lasting
    /// fact made from another, the way that one was learned by.
    /// </summary>
    public bool Note(Knower knower, Subject subject, PhobosWayOfLearningDef way, int learned, int? until = null, IEnumerable<int>? detail = null, float sure = 1f, string from = "")
    {
        int now = Find.TickManager.TicksGame;
        var fresh = new PhobosKnownFact
        {
            knowerKind = knower.Kind, knower = knower.Id, subjectKind = subject.Kind, subject = subject.Id, way = way.defName, learned = learned, sure = sure, from = from,
            until = until ?? (way.LastingTicks == KnowledgeRule.Never ? KnowledgeRule.Never : learned + way.LastingTicks),
        };
        if (detail != null) fresh.detail.AddRange(detail);
        // The index is kept up to date in place (fault-read of 16 Dec 2026, G7): emptied at every note, it was built again whole at the next ask,
        // an hourly hitch that grew with vessels times listeners. The way's ended facts go first, out of the index too, then the rule keeps the fact.
        if (way.forgetWhenEnded) facts.RemoveAll(one => one.way == fresh.way && !KnowledgeRule.Holds(one, now) && Unindexed(one));
        PhobosKnownFact? before = Fact(knower, subject, way);
        PhobosKnownFact held = KnowledgeRule.Note(facts, fresh, way.newer, dropEnded: false, now, out bool news);
        if (held != before)
        {
            if (before != null) Unindexed(before);
            Indexed(held);
        }
        if (way.capPerKnower > 0)
            foreach (PhobosKnownFact over in KnowledgeRule.OverCap(facts.FindAll(one => one.way == way.defName && one.Knower == knower), way.capPerKnower, now))
                if (facts.Remove(over)) Unindexed(over);
        return news;
    }

    /// <summary>Takes a fact out of the index, if the index is built. Always true, so it can stand in a removal's test.</summary>
    bool Unindexed(PhobosKnownFact fact)
    {
        if (bySubject != null && bySubject.TryGetValue(fact.Subject, out List<PhobosKnownFact>? of) && of.Remove(fact) && of.Count == 0) bySubject.Remove(fact.Subject);
        return true;
    }

    /// <summary>Puts a fact into the index, if the index is built.</summary>
    void Indexed(PhobosKnownFact fact)
    {
        if (bySubject == null) return;
        if (!bySubject.TryGetValue(fact.Subject, out List<PhobosKnownFact>? of)) bySubject[fact.Subject] = of = new List<PhobosKnownFact>();
        of.Add(fact);
    }

    /// <summary>The fact a knower holds of a subject by a way, ended or not; null when there is none.</summary>
    public PhobosKnownFact? Fact(Knower knower, Subject subject, PhobosWayOfLearningDef way)
    {
        if (facts.Count == 0 || !Index().TryGetValue(subject, out List<PhobosKnownFact>? of)) return null;
        foreach (PhobosKnownFact fact in of)
            if (fact.way == way.defName && fact.Knower == knower) return fact;
        return null;
    }

    /// <summary>The fact a knower holds of a subject by a way, while it holds; null otherwise.</summary>
    public PhobosKnownFact? Known(Knower knower, Subject subject, PhobosWayOfLearningDef way) =>
        Fact(knower, subject, way) is { } fact && KnowledgeRule.Holds(fact, Find.TickManager.TicksGame) ? fact : null;

    /// <summary>Whether a knower knows of a subject by a way now.</summary>
    public bool Knows(Knower knower, Subject subject, PhobosWayOfLearningDef way) => Known(knower, subject, way) != null;

    /// <summary>The first fact of a subject by a way, whoever holds it, ended or not; null when there is none. For a way only one knower holds a
    /// subject by at a time (an emitter's fix).</summary>
    public PhobosKnownFact? AnyOf(Subject subject, PhobosWayOfLearningDef way)
    {
        if (facts.Count == 0 || !Index().TryGetValue(subject, out List<PhobosKnownFact>? of)) return null;
        foreach (PhobosKnownFact fact in of)
            if (fact.way == way.defName) return fact;
        return null;
    }

    /// <summary>Who knows of a subject now, by any way.</summary>
    public IEnumerable<PhobosKnownFact> About(Subject subject)
    {
        if (facts.Count == 0 || !Index().TryGetValue(subject, out List<PhobosKnownFact>? of)) yield break;
        int now = Find.TickManager.TicksGame;
        foreach (PhobosKnownFact fact in of)
            if (KnowledgeRule.Holds(fact, now)) yield return fact;
    }

    /// <summary>What a knower knows now, by one way or (null) by any.</summary>
    public IEnumerable<PhobosKnownFact> KnownBy(Knower knower, PhobosWayOfLearningDef? way = null)
    {
        int now = Find.TickManager.TicksGame;
        foreach (PhobosKnownFact fact in facts)
            if (fact.Knower == knower && (way == null || fact.way == way.defName) && KnowledgeRule.Holds(fact, now)) yield return fact;
    }

    /// <summary>Forgets what anyone knows of a subject by a way. The number forgotten.</summary>
    public int Forget(Subject subject, PhobosWayOfLearningDef way) => ForgetWhere(way, fact => fact.Subject == subject);

    /// <summary>Forgets what anyone knows of a subject, by every way (Framework 0.714.0): for a subject that is gone for good, such as a plan dropped from
    /// its ledger. The number forgotten.</summary>
    public int ForgetAll(Subject subject)
    {
        int gone = facts.RemoveAll(fact => fact.Subject == subject);
        if (gone > 0) bySubject?.Remove(subject);
        return gone;
    }

    /// <summary>What anyone knows of one subject, they know of another from now on (Framework 0.937.0): a thing that became another, such as a frame its
    /// finished vessel. The number moved.</summary>
    public int Move(Subject from, Subject to)
    {
        if (from == to) return 0;
        int moved = 0;
        foreach (PhobosKnownFact fact in facts)
        {
            if (fact.Subject != from) continue;
            (fact.subjectKind, fact.subject) = (to.Kind, to.Id);
            moved++;
        }
        if (moved > 0) bySubject = null;
        return moved;
    }

    /// <summary>Forgets every fact of a way that matches. The number forgotten.</summary>
    public int ForgetWhere(PhobosWayOfLearningDef way, Predicate<PhobosKnownFact> match)
    {
        int gone = facts.RemoveAll(fact => fact.way == way.defName && match(fact));
        if (gone > 0) bySubject = null;
        return gone;
    }

    Dictionary<Subject, List<PhobosKnownFact>> Index()
    {
        if (bySubject != null) return bySubject;
        bySubject = new Dictionary<Subject, List<PhobosKnownFact>>();
        foreach (PhobosKnownFact fact in facts)
        {
            if (!bySubject.TryGetValue(fact.Subject, out List<PhobosKnownFact>? of)) bySubject[fact.Subject] = of = new List<PhobosKnownFact>();
            of.Add(fact);
        }
        return bySubject;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref facts, "PhobosKnowledge_Facts", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        facts ??= new List<PhobosKnownFact>();
        facts.RemoveAll(static fact => fact == null);
        // Framework 0.1002.0 (SI35): what was filed under the player's faction is the colony's. Safe to do at every load.
        if (Faction.OfPlayerSilentFail is { } player) KnowledgeRule.Rename(facts, new Knower(KnowerKind.Faction, player.loadID), Knower.Colony);
        bySubject = null;
    }
}

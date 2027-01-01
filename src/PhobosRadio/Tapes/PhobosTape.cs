using System;
using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Items;
using Phobos.Framework.Persistence;
using RimWorld;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Tapes;

/// <summary>A book that nobody reads: a tape, or what holds tapes. The one test the reading patch makes (<see cref="TapeReading"/>).</summary>
public interface IPhobosNotRead
{
}

/// <summary>How one hearing of a tape went, for the kind's worker.</summary>
/// <param name="Kind">What it counts as: a voice, or pictures where there was a screen (<see cref="Rules.KinTapeRule.Kind"/>).</param>
/// <param name="Worth">What the recording is worth now, from how often it has been played (<see cref="Rules.TapeWearRule.Worth"/>).</param>
/// <param name="HeardBefore">Whether this listener has heard this recording before.</param>
/// <param name="Violent">Whether the listener is in a violent state.</param>
/// <param name="Ordered">Whether the player asked for it.</param>
public readonly record struct TapeHearing(float Kind, float Worth, bool HeardBefore, bool Violent, bool Ordered);

/// <summary>
/// A kind of tape (Framework 0.466.0; docs/development/radio-care-mail.md, CL11): a colonist's voice for somebody dear, a counsellor's answer, and whatever another mod adds. The
/// Framework knows nothing of what a kind is for: its worker says what a hearing does.
/// </summary>
public class PhobosTapeKindDef : Def
{
    public Type workerClass = typeof(PhobosTapeWorker);
    /// <summary>The colour of its case and its spine.</summary>
    public Color color = new(0.55f, 0.6f, 0.66f);
    /// <summary>The thing made for it; the Framework's own tape when none is named.</summary>
    public ThingDef? thing;

    [Unsaved] PhobosTapeWorker? worker;

    public PhobosTapeWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(PhobosTapeWorker), this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<PhobosTapeWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        if (thing != null && !typeof(PhobosTape).IsAssignableFrom(thing.thingClass)) yield return $"{thing.defName} is not a tape (its class is not a PhobosTape)";
    }
}

/// <summary>What a kind of tape does. The plain one does nothing: a tape that is only kept.</summary>
public class PhobosTapeWorker
{
    public PhobosTapeKindDef Def = null!;

    /// <summary>Why this tape cannot be played to this listener, or null where it can.</summary>
    public virtual string? Refusal(PhobosTape tape, Pawn listener) => null;

    /// <summary>Whether it may be played with nobody ordering it. Never the voice of somebody who has died (the radio station's BR26).</summary>
    public virtual bool PlaysByItself(PhobosTape tape, Pawn listener) => Rules.KinTapeRule.PlaysByItself(tape.SpeakerDied);

    /// <summary>The listener has heard it through.</summary>
    public virtual void Played(PhobosTape tape, Pawn listener, TapeHearing hearing) { }
}

[DefOf]
public static class TapeDefOf
{
    public static ThingDef Phobos_Tape = null!;
    public static ThingDef Phobos_TapeWallet = null!;

    static TapeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TapeDefOf));
}

/// <summary>
/// A tape (Framework 0.466.0; docs/development/radio-care-mail.md, CL11; the radio station's BR25 to BR27 and BR30): somebody's voice, or their voice and moving pictures, recorded for
/// somebody. It is a book to the game, so it stands on the game's shelves and is hauled as books are, and nobody reads it (<see cref="TapeReading"/>). It is played, on something that plays
/// tapes. It goes stale with playing and never breaks; fire and weather destroy it as they would a book.
/// <para>Cost: nothing while it stands. It never ticks.</para>
/// </summary>
public class PhobosTape : Book, IPhobosNotRead
{
    PhobosTapeKindDef? kind;
    /// <summary>What tells one recording from another: copies of one share it, and so share its wear.</summary>
    string key = "";
    Pawn? speaker, listener;
    string speakerName = "?", listenerName = "?", speakerId = "", listenerId = "";
    /// <summary>Whether the speaker is known to have died, and when that was first seen, as a tick since the world began; -1 while not.</summary>
    bool speakerDied;
    long diedAt = -1;
    long madeAt;
    bool pictures;
    /// <summary>How well it was made, 0 to 1: its kind's worker says what that means.</summary>
    float strength;
    /// <summary>What the listener thought of the speaker when it was made: all there is to go by once the speaker is gone from the world.</summary>
    int opinionThen;

    public PhobosTapeKindDef? Kind => kind;
    public string Key => key;
    public Pawn? Speaker => speaker is { Discarded: false } ? speaker : null;
    public Pawn? Listener => listener is { Discarded: false } ? listener : null;
    public string SpeakerName => speakerName;
    public string ListenerName => listenerName;
    public string SpeakerId => speakerId;
    public string ListenerId => listenerId;
    public long MadeAt => madeAt;
    public bool Pictures => pictures;
    public float Strength => strength;
    public int OpinionThen => opinionThen;

    /// <summary>Whether the speaker has died. Looked at when asked, and remembered from then on, as the game may let a dead person go altogether.</summary>
    public bool SpeakerDied
    {
        get
        {
            // Somebody whose mind is kept, or who lives in another body, has not died with this one.
            if (!speakerDied && speaker is { Dead: true } gone && !Persons.Outlives(gone))
            {
                speakerDied = true;
                diedAt = GenTicks.TicksAbs - (gone.Corpse?.Age ?? 0);
            }
            return speakerDied;
        }
    }

    /// <summary>Days since the speaker's death was first known; 0 for one who has not died.</summary>
    public float DaysSinceDeath => SpeakerDied && diedAt >= 0 ? Math.Max(0f, (GenTicks.TicksAbs - diedAt) / (float)GenDate.TicksPerDay) : 0f;

    /// <summary>Whether it is for this person, whatever body they are in.</summary>
    public bool IsFor(Pawn pawn) => Persons.Empty && listener == pawn || (listenerId.Length > 0 ? listenerId == Persons.TextOf(pawn) : listener == pawn);

    /// <summary>Whoever speaks on it or whom it is for lives in another body now. Their names and texts stand as they were.</summary>
    internal void Follow(PersonMove move) => (speaker, listener) = (Persons.After(move, speaker), Persons.After(move, listener));

    /// <summary>The speaker is known to have died now, by another way than their body (Radio 0.636.0).</summary>
    internal void Died(string speakerText)
    {
        if (speakerDied || speakerText.Length == 0 || speakerId != speakerText) return;
        speakerDied = true;
        diedAt = GenTicks.TicksAbs;
    }

    public override Color DrawColor => kind?.color ?? base.DrawColor;
    public override bool IsReadable => false;

    /// <summary>A new tape. Its title and words are the maker's own.</summary>
    /// <param name="key">What tells this recording from any other; a copy is made with <see cref="Copy"/>.</param>
    public static PhobosTape Make(PhobosTapeKindDef kind, string key, Pawn? speaker, string speakerName, Pawn? listener, string listenerName, string title, string words, bool pictures,
        float strength)
    {
        var tape = (PhobosTape)ThingMaker.MakeThing(kind.thing ?? TapeDefOf.Phobos_Tape);
        tape.kind = kind;
        tape.key = key;
        tape.speaker = speaker;
        tape.speakerName = speakerName;
        tape.speakerId = speaker == null ? "" : Persons.TextOf(speaker);
        tape.listener = listener;
        tape.listenerName = listenerName;
        tape.listenerId = listener == null ? "" : Persons.TextOf(listener);
        tape.madeAt = GenTicks.TicksAbs;
        tape.pictures = pictures;
        tape.strength = Mathf.Clamp01(strength);
        tape.opinionThen = speaker != null && listener?.relations != null ? listener.relations.OpinionOf(speaker) : 0;
        BookWords.Set(tape, title, words);
        TapeRegistry.Add(tape);
        TapeReading.Need();
        return tape;
    }

    /// <summary>Another tape of the same recording: it shares the wear.</summary>
    public PhobosTape Copy()
    {
        var copy = (PhobosTape)ThingMaker.MakeThing(def);
        (copy.kind, copy.key, copy.speaker, copy.speakerName, copy.speakerId, copy.listener, copy.listenerName, copy.listenerId) = (kind, key, speaker, speakerName, speakerId, listener, listenerName, listenerId);
        (copy.speakerDied, copy.diedAt, copy.madeAt, copy.pictures, copy.strength, copy.opinionThen) = (speakerDied, diedAt, madeAt, pictures, strength, opinionThen);
        BookWords.Set(copy, Title, FlavorUI);
        TapeRegistry.Add(copy);
        return copy;
    }

    /// <summary>This copy is less good than what it was copied from (Radio 0.635.0; files-and-sizes.md, DF6): it was sent small.</summary>
    internal void Weaken(float share) => strength = Mathf.Clamp01(strength * share);

    /// <summary>A tape's words are its maker's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) { }

    /// <summary>Nobody reads a tape, so the game's "read now" is left out; what can be done with one is whatever was added to <see cref="PhobosTapes"/>.</summary>
    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
    {
        foreach (ThingComp comp in AllComps)
            foreach (FloatMenuOption option in comp.CompFloatMenuOptions(selPawn)) yield return option;
        foreach (FloatMenuOption option in PhobosTapes.MenuFor(this, selPawn))
        {
            option.iconThing = this;
            yield return option;
        }
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (PhobosTapes.Gizmo(MapHeld) is { } tapes) yield return tapes;
    }

    public override string GetInspectString()
    {
        string own = base.GetInspectString();
        string line = "PhobosTapes_InspectFreshness".Translate(TapeWear.Worth(key).ToStringPercent().Named("WORTH")).Resolve();
        return own.NullOrEmpty() ? line : own + "\n" + line;
    }

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        TapeRegistry.Remove(this);
        base.Destroy(mode);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            // Somebody the game has let go altogether cannot be found again when the save is loaded: what is known of them is kept in words.
            _ = SpeakerDied;
            if (speaker is { Discarded: true }) speaker = null;
            if (listener is { Discarded: true }) listener = null;
        }
        Scribe_Defs.Look(ref kind, "PhobosTape_Kind");
        Scribe_Values.Look(ref key, "PhobosTape_Key", "");
        Scribe_References.Look(ref speaker, "PhobosTape_Speaker");
        Scribe_References.Look(ref listener, "PhobosTape_Listener");
        Scribe_Values.Look(ref speakerName, "PhobosTape_SpeakerName", "?");
        Scribe_Values.Look(ref listenerName, "PhobosTape_ListenerName", "?");
        Scribe_Values.Look(ref speakerId, "PhobosTape_SpeakerId", "");
        Scribe_Values.Look(ref listenerId, "PhobosTape_ListenerId", "");
        Scribe_Values.Look(ref speakerDied, "PhobosTape_SpeakerDied");
        Scribe_Values.Look(ref diedAt, "PhobosTape_DiedAt", -1);
        Scribe_Values.Look(ref madeAt, "PhobosTape_MadeAt");
        Scribe_Values.Look(ref pictures, "PhobosTape_Pictures");
        Scribe_Values.Look(ref strength, "PhobosTape_Strength");
        Scribe_Values.Look(ref opinionThen, "PhobosTape_OpinionThen");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        TapeRegistry.Add(this);
        TapeReading.Need();
    }
}

/// <summary>
/// Who has a tape made for them (Framework 0.466.0): the short list that anything watching for a bad day goes by, so that nobody else is ever looked at. It changes when a tape is made,
/// loaded or destroyed, never by searching. Never saved: each tape says so itself.
/// <para>Cost: one dictionary write when a tape comes or goes.</para>
/// </summary>
public static class TapeRegistry
{
    static readonly Dictionary<Pawn, int> tapesFor = new();
    static readonly HashSet<PhobosTape> known = new();
    static readonly PerGame game = new(static () =>
    {
        tapesFor.Clear();
        known.Clear();
    });

    /// <summary>Counts up each time the list changes, for whoever keeps something worked out from it.</summary>
    public static int Version { get; private set; }

    /// <summary>How many tapes there are in the game, wherever they are.</summary>
    public static int Count
    {
        get
        {
            game.Check();
            return known.Count;
        }
    }

    /// <summary>Everybody with a tape made for them, with how many.</summary>
    public static IReadOnlyDictionary<Pawn, int> Listeners
    {
        get
        {
            game.Check();
            return tapesFor;
        }
    }

    /// <summary>Every tape in the game, wherever it is: on a map, in a caravan, in somebody's hands.</summary>
    public static IReadOnlyCollection<PhobosTape> All
    {
        get
        {
            game.Check();
            return known;
        }
    }

    /// <summary>Somebody is lost whose mind was kept: every tape they speak on is told, by their text in the saves.</summary>
    internal static void Died(string speakerText)
    {
        game.Check();
        foreach (PhobosTape tape in known) tape.Died(speakerText);
    }

    /// <summary>Somebody lives in another body now: every tape is told, and the list by listener is made again.</summary>
    internal static void Follow(PersonMove move)
    {
        game.Check();
        if (known.Count == 0) return;
        tapesFor.Clear();
        foreach (PhobosTape tape in known)
        {
            tape.Follow(move);
            if (tape.Listener is { } listener) tapesFor[listener] = tapesFor.GetValueOrDefault(listener) + 1;
        }
        Version++;
    }

    internal static void Add(PhobosTape tape)
    {
        game.Check();
        if (!known.Add(tape)) return;
        if (tape.Listener is { } listener) tapesFor[listener] = tapesFor.GetValueOrDefault(listener) + 1;
        Version++;
    }

    internal static void Remove(PhobosTape tape)
    {
        game.Check();
        if (!known.Remove(tape)) return;
        if (tape.Listener is { } listener && tapesFor.TryGetValue(listener, out int count))
        {
            if (count <= 1) tapesFor.Remove(listener);
            else tapesFor[listener] = count - 1;
        }
        Version++;
    }
}

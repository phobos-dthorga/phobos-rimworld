using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// A kind of promise made by mail (Framework 0.507.0; docs/development/radio-mail-answers.md, MA13 and MA16): goods by a day, a visit. Its worker says whether it has been kept; its
/// label names it in the list of promises. Another mod adds a kind with a Def and a worker.
/// </summary>
public class PhobosMailPromiseDef : Def
{
    public Type workerClass = typeof(PhobosMailPromiseWorker);
    /// <summary>Days it is made for, unless whoever makes it says otherwise [A].</summary>
    public float days = 10f;

    [Unsaved] PhobosMailPromiseWorker? worker;

    public PhobosMailPromiseWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<PhobosMailPromiseWorker>(workerClass, typeof(PhobosMailPromiseWorker));
            worker.Def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<PhobosMailPromiseWorker>(workerClass) is { } workerProblem) yield return workerProblem;
    }
}

/// <summary>
/// Whether a promise of one kind has been kept (Framework 0.507.0). Asked once a game hour for each open promise, so it must be cheap: a look at one place, never a search of a map.
/// A promise kept by something that happens (goods traded) is kept at once with <see cref="MailPromises.Keep"/> instead.
/// </summary>
public class PhobosMailPromiseWorker
{
    public PhobosMailPromiseDef Def { get; internal set; } = null!;

    public virtual bool Kept(MailPromise promise) => false;
}

/// <summary>
/// A promise the colony made by mail (Framework 0.507.0; MA13): what, to which place, from which home, made and due when, how it stands, and the letter it answered. Saved with the
/// mail. Its <see cref="data"/> is its kind's own.
/// </summary>
public sealed class MailPromise : IExposable
{
    public int id;
    public PhobosMailPromiseDef? def;
    /// <summary>The home that made it, and the place it was made to: a town, or another of the colony's homes.</summary>
    public MapParent? from;
    public WorldObject? to;
    public string fromName = "?", toName = "?";
    /// <summary>What it promises, in words: "200 steel", "a visit".</summary>
    public string what = "";
    public long madeAt, dueAt;
    public MailPromiseState state;
    /// <summary>Kept by something that happened, before its worker was next asked.</summary>
    public bool done;
    /// <summary>The letter it answered, by its number; nought for none.</summary>
    public int letter;
    public string data = "";

    public bool Open => state == MailPromiseState.Open;

    /// <summary>Days left until it is due; below nought once it is.</summary>
    public float DaysLeft => (dueAt - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerDay;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && from is { Destroyed: true }) from = null;
        if (Scribe.mode == LoadSaveMode.Saving && to is { Destroyed: true }) to = null;
        Scribe_Values.Look(ref id, "PhobosId");
        Scribe_Defs.Look(ref def, "PhobosKind");
        Scribe_References.Look(ref from, "PhobosFrom");
        Scribe_References.Look(ref to, "PhobosTo");
        Scribe_Values.Look(ref fromName, "PhobosFromName", "?");
        Scribe_Values.Look(ref toName, "PhobosToName", "?");
        Scribe_Values.Look(ref what, "PhobosWhat", "");
        Scribe_Values.Look(ref madeAt, "PhobosMadeAt");
        Scribe_Values.Look(ref dueAt, "PhobosDueAt");
        Scribe_Values.Look(ref state, "PhobosState");
        Scribe_Values.Look(ref done, "PhobosDone");
        Scribe_Values.Look(ref letter, "PhobosLetter");
        Scribe_Values.Look(ref data, "PhobosData", "");
    }
}

/// <summary>
/// The ledger of promises made by mail (Framework 0.507.0; MA13). A promise raises hopes where it is read (<see cref="Read"/>), at a home of the colony's: everyone there feels it
/// while it is open, ten days at most. Kept, they feel more and for longer, and the tie between the two places grows; broken, they are let down, and the tie falls a stage. With the
/// setting "Promises by mail can be broken" off, a promise past its day ends with nothing for either side.
/// <para>Cost: once a game hour, each open promise's worker is asked one cheap question. A handful at most; nothing when there are none.</para>
/// </summary>
public static class MailPromises
{
    /// <summary>Ended promises kept for the list, the newest; older ones go [A].</summary>
    public const int EndedKept = 30;

    static List<MailPromise> promises = new();
    static int nextId = 1;

    public static IReadOnlyList<MailPromise> All => promises;

    public static int Version { get; private set; }

    public static bool MayBreak => FrameworkMod.Settings.mailPromisesBreak;

    internal static void Clear()
    {
        promises = new List<MailPromise>();
        nextId = 1;
        Version++;
    }

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref promises, "PhobosMailPromises", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosMailNextPromise", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        promises ??= new List<MailPromise>();
        promises.RemoveAll(static promise => promise?.def == null);
        Version++;
    }

    public static MailPromise? WithId(int id) => promises.Find(promise => promise.id == id);

    /// <summary>Makes a promise. <paramref name="days"/> below nought takes its kind's own. Hope rises only when it is read there (<see cref="Read"/>).</summary>
    public static MailPromise Make(PhobosMailPromiseDef def, MapParent from, WorldObject to, string what, float days = -1f, string data = "", int letter = 0)
    {
        long now = Find.TickManager.TicksAbs;
        var promise = new MailPromise
        {
            id = nextId++, def = def, from = from, to = to, fromName = from.LabelCap, toName = to.LabelCap, what = what, madeAt = now,
            dueAt = now + (long)((days < 0f ? def.days : days) * GenDate.TicksPerDay), data = data, letter = letter,
        };
        promises.Add(promise);
        Version++;
        if (Seen.Wants("framework.mail-promise", null, "made")) Seen.Note("framework.mail-promise", null, promise.toName + ": " + what, "made");
        return promise;
    }

    /// <summary>The promise has reached the place it was made to and been read out: hope rises there, at one of the colony's homes, until it ends.</summary>
    public static void Read(MailPromise promise)
    {
        if (!promise.Open || promise.to is not MapParent { HasMap: true } home) return;
        float days = MailPromiseRule.HopeDays(promise.DaysLeft, MailPromiseDefOf.PhobosMail_PromiseHope.durationDays);
        Everyone(home.Map, MailPromiseDefOf.PhobosMail_PromiseHope, days);
    }

    /// <summary>What it promised has happened: it is kept at the next hour's look.</summary>
    public static void Keep(MailPromise promise)
    {
        if (!promise.Open) return;
        promise.done = true;
        End(promise, MailPromiseState.Kept);
    }

    /// <summary>Once a game hour: each open promise is kept, still open, or past its day.</summary>
    internal static void Hourly()
    {
        if (promises.Count == 0) return;
        long now = Find.TickManager.TicksAbs;
        bool mayBreak = MayBreak;
        for (int i = promises.Count - 1; i >= 0; i--)
        {
            MailPromise promise = promises[i];
            if (!promise.Open) continue;
            bool kept = promise.done || OthersCode.Ask(promise.def!, () => promise.def!.Worker.Kept(promise), false);
            MailPromiseState state = MailPromiseRule.Now(kept, now > promise.dueAt, mayBreak);
            if (state != MailPromiseState.Open) End(promise, state);
        }
        int ended = promises.Count(static promise => !promise.Open);
        if (ended > EndedKept) promises.RemoveAll(promise => !promise.Open && ended-- > EndedKept);
    }

    /// <summary>
    /// Raised when a promise ends (Framework 0.694.0; slice 7 step 1, DS7): kept, broken or let go. Every promise ends here, so the trust ledger books who
    /// kept or broke their word.
    /// </summary>
    public static event Action<MailPromise, MailPromiseState>? Ended;

    static void End(MailPromise promise, MailPromiseState state)
    {
        promise.state = state;
        Version++;
        Ended?.Invoke(promise, state);
        PhobosMessage? letter = promise.letter > 0 ? PhobosMail.WithId(promise.letter) : null;
        Map? there = promise.to is MapParent { HasMap: true } home ? home.Map : null;
        if (there != null) Forget(there, MailPromiseDefOf.PhobosMail_PromiseHope);
        if (state == MailPromiseState.Kept)
        {
            if (there != null) Everyone(there, MailPromiseDefOf.PhobosMail_PromiseKept, -1f, letter, promise.toName);
            if (TieOne(promise) is { } one) MailTies.Closer(one, TieOther(promise), PhobosMailTieStagesDef.Only.promisePoints, letter);
        }
        else if (state == MailPromiseState.Broken)
        {
            if (there != null) Everyone(there, MailPromiseDefOf.PhobosMail_PromiseBroken, -1f, letter, promise.toName);
            if (TieOne(promise) is { } one) MailTies.Dropped(one, TieOther(promise), letter);
        }
        string key = state switch
        {
            MailPromiseState.Kept => "PhobosMail_PromiseWasKept",
            MailPromiseState.Broken => "PhobosMail_PromiseWasBroken",
            _ => "PhobosMail_PromiseLetGo",
        };
        Messages.Message(key.Translate(promise.what.Named("WHAT"), promise.toName.Named("TO")), promise.to is { Destroyed: false } place ? new GlobalTargetInfo(place) : GlobalTargetInfo.Invalid,
            state == MailPromiseState.Kept ? MessageTypeDefOf.PositiveEvent : state == MailPromiseState.Broken ? MessageTypeDefOf.NegativeEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        string variant = state.ToString();
        if (Seen.Wants("framework.mail-promise", null, variant)) Seen.Note("framework.mail-promise", null, promise.toName + ": " + promise.what, variant);
    }

    /// <summary>Whether a town made it to the colony (Framework 0.508.0): its tie is then the town's with the colony, whichever home it was made to.</summary>
    static bool ByTown(MailPromise promise) => promise.from is { Faction: { IsPlayer: false } };

    /// <summary>One end of the promise's tie: the town that made it, or the place it was made to.</summary>
    static WorldObject? TieOne(MailPromise promise) => ByTown(promise) ? promise.from : promise.to;

    /// <summary>The other end of the promise's tie: the home that made it, when made to another home; the colony, when made to a town or by one.</summary>
    static WorldObject? TieOther(MailPromise promise) => !ByTown(promise) && promise.to is MapParent home && home.HasMap && home.Faction == Faction.OfPlayer ? promise.from : null;

    /// <summary>A thought for everyone of the colony's at a home, for <paramref name="days"/> (below nought: the thought's own), added under the letter as a result.</summary>
    static void Everyone(Map map, ThoughtDef thought, float days, PhobosMessage? letter = null, string where = "")
    {
        int count = 0;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            var memory = (Thought_Memory)ThoughtMaker.MakeThought(thought);
            if (days >= 0f) memory.durationTicksOverride = (int)(days * GenDate.TicksPerDay);
            memories.TryGainMemory(memory);
            count++;
        }
        if (letter != null && count > 0 && thought.stages.Count > 0)
            PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, thought.stages[0].baseMoodEffect,
                "PhobosMail_PromiseWho".Translate(count.Named("COUNT"), where.Named("HOME")).Resolve(), map.Parent, count, days >= 0f ? days : thought.durationDays));
    }

    static void Forget(Map map, ThoughtDef thought)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned) pawn.needs?.mood?.thoughts?.memories?.RemoveMemoriesOfDef(thought);
    }
}

[DefOf]
public static class MailPromiseDefOf
{
    public static ThoughtDef PhobosMail_PromiseHope = null!;
    public static ThoughtDef PhobosMail_PromiseKept = null!;
    public static ThoughtDef PhobosMail_PromiseBroken = null!;

    static MailPromiseDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MailPromiseDefOf));
}

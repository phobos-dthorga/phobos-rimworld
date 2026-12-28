using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Initiatives;

/// <summary>
/// One piece of work an actor started of its own accord (Framework 0.820.0): its choice, by defName so a removed choice drops at load; its stage
/// by key and since when; its level; the reason it started; and the stages reached with their ticks, the first first, as an attack plan keeps
/// them. Saved: never rename a key.
/// </summary>
public sealed class PhobosInitiativeWork : IExposable
{
    /// <summary>The choice's defName.</summary>
    public string choice = "";
    /// <summary>What it is about, by the worker's own key (a hall's kind; Framework 0.860.0); empty where a choice has nothing to name.</summary>
    public string subject = "";
    /// <summary>The key of the stage it is in.</summary>
    public string stage = "";
    /// <summary>The tick that stage began.</summary>
    public int since = -1;
    /// <summary>Its level (a hall's size), 0 for the first.</summary>
    public int level;
    /// <summary>The reason it started, in the worker's words.</summary>
    public string reason = "";
    /// <summary>The tick it started.</summary>
    public int startedAt = -1;
    /// <summary>The stages reached, by key, the first first.</summary>
    public List<string> stages = new();
    /// <summary>The tick each stage in <see cref="stages"/> was reached.</summary>
    public List<int> stageTicks = new();

    // Looked up from choice on first use. Not saved: worked out again from the defName.
    [Unsaved] PhobosInitiativeDef? def;

    /// <summary>Its choice, or null when the Def is gone.</summary>
    public PhobosInitiativeDef? Def => def ??= DefDatabase<PhobosInitiativeDef>.GetNamedSilentFail(choice);

    internal void Reach(string key, int now)
    {
        stage = key;
        since = now;
        stages.Add(key);
        stageTicks.Add(now);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref choice, "PhobosInitiativeChoice", "");
        Scribe_Values.Look(ref subject, "PhobosInitiativeSubject", "");
        Scribe_Values.Look(ref stage, "PhobosInitiativeStage", "");
        Scribe_Values.Look(ref since, "PhobosInitiativeSince", -1);
        Scribe_Values.Look(ref level, "PhobosInitiativeLevel", 0);
        Scribe_Values.Look(ref reason, "PhobosInitiativeReason", "");
        Scribe_Values.Look(ref startedAt, "PhobosInitiativeStartedAt", -1);
        Scribe_Collections.Look(ref stages, "PhobosInitiativeStages", LookMode.Value);
        Scribe_Collections.Look(ref stageTicks, "PhobosInitiativeStageTicks", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            stages ??= new List<string>();
            stageTicks ??= new List<int>();
        }
    }
}

/// <summary>
/// What the ledger keeps of one actor (Framework 0.820.0): its work afoot, when it last started something, what it last did and why, and the
/// last "why not" (which choice, what it lacked, how much silver short, and when). Saved: never rename a key.
/// </summary>
public sealed class PhobosInitiativeBook : IExposable
{
    /// <summary>The actor's ID.</summary>
    public int actor = -1;
    /// <summary>Its work afoot, or null.</summary>
    public PhobosInitiativeWork? work;
    /// <summary>The tick it last started work, or -1.</summary>
    public int lastStart = -1;
    /// <summary>The choice of the work it last ended, and why it had started it.</summary>
    public string lastChoice = "";
    public string lastReason = "";
    /// <summary>The tick its last work ended, and whether it was finished or stopped.</summary>
    public int lastEnded = -1;
    public bool lastFinished;
    /// <summary>The choice it would have taken and could not, what it lacked in the worker's words, the silver it was short, and when.</summary>
    public string whyNotChoice = "";
    public string whyNot = "";
    public int shortBy;
    public int whyNotAt = -1;

    internal void SayWhyNot(string choice, string lacks, int silverShort, int now)
    {
        whyNotChoice = choice;
        whyNot = lacks;
        shortBy = Math.Max(0, silverShort);
        whyNotAt = now;
    }

    internal void ClearWhyNot()
    {
        whyNotChoice = "";
        whyNot = "";
        shortBy = 0;
        whyNotAt = -1;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref actor, "PhobosInitiativeActor", -1);
        Scribe_Deep.Look(ref work, "PhobosInitiativeWork");
        Scribe_Values.Look(ref lastStart, "PhobosInitiativeLastStart", -1);
        Scribe_Values.Look(ref lastChoice, "PhobosInitiativeLastChoice", "");
        Scribe_Values.Look(ref lastReason, "PhobosInitiativeLastReason", "");
        Scribe_Values.Look(ref lastEnded, "PhobosInitiativeLastEnded", -1);
        Scribe_Values.Look(ref lastFinished, "PhobosInitiativeLastFinished", false);
        Scribe_Values.Look(ref whyNotChoice, "PhobosInitiativeWhyNotChoice", "");
        Scribe_Values.Look(ref whyNot, "PhobosInitiativeWhyNot", "");
        Scribe_Values.Look(ref shortBy, "PhobosInitiativeShortBy", 0);
        Scribe_Values.Look(ref whyNotAt, "PhobosInitiativeWhyNotAt", -1);
    }
}

/// <summary>
/// The initiative kit's ledger and its day's pass (Framework 0.820.0; IN1 to IN4, IN6 in docs/development/world-industry.md, slice 3 piece 2).
/// Once a day, off the hour: work afoot moves on by <see cref="PlanLifeRule"/>, and the towns whose day of the quadrum it is
/// (<see cref="InitiativeRule.DayOf"/>, about one in fifteen) score each choice they may take; the best above its line starts, if the town can
/// pay from its purse (<see cref="TownPurses"/>) and its pace allows (<see cref="InitiativeRule"/>). <b>With no choice installed it does nothing</b>, not even a book, so the Framework alone
/// changes nothing in play. It never calls on the storyteller (IN6).
/// </summary>
public sealed class GameComponent_PhobosInitiatives : GameComponent
{
    /// <summary>The tick within each day the pass runs at, off the hour and away from the attack planner's (1777).</summary>
    public const int PassOffset = 2333;

    List<PhobosInitiativeBook> books = new();
    // The tick this world's first choice could be looked at (Framework 0.860.0), or -1: first starts are spread over one least gap from it.
    int began = -1;

    // Actors whose facts were not at hand on their day, looked at again the next. Not saved: a load asks them again on their next day.
    readonly HashSet<int> askAgain = new();

    // The books by actor ID. Not saved: worked out again from books at load and as books are added.
    readonly Dictionary<int, PhobosInitiativeBook> byActor = new();
    // The choices that can be scored, in defName order so the same world always picks the same. A cache: worked out again for each game.
    List<PhobosInitiativeDef>? choices;
    // Score and line buffers reused by each town's look. A cache: filled again at each look.
    readonly List<double> scores = new();
    readonly List<double> lines = new();
    // The actors seen in today's pass, so books of actors gone can end. Not saved: filled again at each pass.
    readonly HashSet<int> seen = new();

    // The component of the game in play. Not saved: the constructor sets it for each game.
    static GameComponent_PhobosInitiatives? instance;
    readonly Game? game;

    public GameComponent_PhobosInitiatives(Game game)
    {
        this.game = game;
        instance = this;
    }

    /// <summary>The ledger of the game in play, or null.</summary>
    public static GameComponent_PhobosInitiatives? Current
    {
        get
        {
            Game? now = Verse.Current.Game;
            if (now == null) return null;
            if (instance?.game != now) instance = now.GetComponent<GameComponent_PhobosInitiatives>();
            return instance;
        }
    }

    /// <summary>Every actor's book, for a page to read.</summary>
    public IReadOnlyList<PhobosInitiativeBook> Books => books;

    /// <summary>An actor's book, or null when it has none.</summary>
    public PhobosInitiativeBook? BookOf(int actor) => byActor.TryGetValue(actor, out PhobosInitiativeBook? book) ? book : null;

    List<PhobosInitiativeDef> Choices
    {
        get
        {
            if (choices != null) return choices;
            choices = new List<PhobosInitiativeDef>();
            foreach (PhobosInitiativeDef def in DefDatabase<PhobosInitiativeDef>.AllDefsListForReading)
                if (def.Usable) choices.Add(def);
            choices.Sort(static (a, b) => string.CompareOrdinal(a.defName, b.defName));
            return choices;
        }
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != PassOffset) return;
        if (Verse.Current.ProgramState != ProgramState.Playing) return;
        Pass(Find.TickManager.TicksGame);
    }

    void Pass(int now)
    {
        List<PhobosInitiativeDef> all = Choices;
        if (all.Count == 0 && books.Count == 0) return;
        if (all.Count > 0 && began < 0) began = now;
        int day = now / GenDate.TicksPerDay % InitiativeRule.DaysPerQuadrum;
        int gap = InitiativeRule.LeastGapTicks(InitiativePace.Current, GenDate.TicksPerYear);
        seen.Clear();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!InitiativeActor.May(town)) continue;
            seen.Add(town.ID);
            var actor = new InitiativeActor(town);
            PhobosInitiativeBook? book = BookOf(town.ID);
            if (book?.work != null) MoveOn(actor, book, now);
            // Asked for first, so a town whose day it is does not stay on the list as well.
            bool again = askAgain.Remove(town.ID);
            if (all.Count > 0 && (again || InitiativeRule.DayOf(town.ID) == day)) Look(actor, book, all, gap, now);
        }
        for (int i = books.Count - 1; i >= 0; i--)
        {
            PhobosInitiativeBook book = books[i];
            if (seen.Contains(book.actor)) continue;
            if (book.work != null) End(null, book, finished: false, now);
            books.RemoveAt(i);
            byActor.Remove(book.actor);
        }
    }

    void MoveOn(InitiativeActor actor, PhobosInitiativeBook book, int now)
    {
        PhobosInitiativeWork work = book.work!;
        PhobosInitiativeDef? def = work.Def;
        int at = def?.StageIndex(work.stage) ?? -1;
        if (def == null || at < 0 || !Worker(def, w => w.StillHolds(actor, work), true))
        {
            End(actor, book, finished: false, now);
            return;
        }
        int count = def.stages.Count;
        Span<int> durations = count <= 16 ? stackalloc int[count] : new int[count];
        for (int i = 0; i < count; i++)
            durations[i] = InitiativeRule.StageTicks(def.stages[i].days, def.stages[i].daysPerLevel, work.level, GenDate.TicksPerDay);
        int next = PlanLifeRule.Next(at, work.since, now, durations);
        if (next == at) return;
        if (next >= count)
        {
            End(actor, book, finished: true, now);
            return;
        }
        PhobosInitiativeStage stage = def.stages[next];
        work.Reach(stage.key, now);
        Worker(def, w => { w.OnStage(actor, work, stage); return true; }, true);
    }

    void Look(InitiativeActor actor, PhobosInitiativeBook? book, List<PhobosInitiativeDef> all, int gap, int now)
    {
        // Off: nobody starts anything, closing among it.
        if (book?.work != null || gap < 0) return;
        int seed = TownKinds.SeedOf(actor.Town), lastStart = book?.lastStart ?? -1;
        bool due = InitiativeRule.MayStart(false, lastStart, now, gap) && (lastStart >= 0 || now >= InitiativeRule.FirstStart(seed, began, gap));
        foreach (PhobosInitiativeDef def in all)
            if ((due || !def.paced) && !Worker(def, w => w.Ready(actor), true))
            {
                askAgain.Add(actor.Id);
                return;
            }
        scores.Clear();
        lines.Clear();
        foreach (PhobosInitiativeDef def in all)
        {
            scores.Add(due || !def.paced ? Worker(def, w => w.Score(actor), double.NaN) : double.NaN);
            lines.Add(def.line);
        }
        // The best that clears its line and can be paid for: one the purse cannot pay says so, and the next best is tried.
        bool told = false;
        PhobosInitiativeDef? chosen = null;
        PhobosInitiativeWork? work = null;
        for (int pick = InitiativeRule.Pick(scores, lines, seed); pick >= 0; pick = InitiativeRule.Pick(scores, lines, seed))
        {
            PhobosInitiativeDef def = all[pick];
            int cost = Math.Max(0, Worker(def, w => w.Cost(actor), int.MaxValue));
            // Paid from the town's purse (Framework 0.824.0); without a keeper of purses, a choice that costs anything waits, short by all of it.
            int shortBy = TownPurses.ShortBy(actor.Town, cost);
            if (shortBy == 0)
            {
                // Its words before the silver goes, so a reason can name a gift that paid for it.
                work = new PhobosInitiativeWork
                {
                    choice = def.defName,
                    subject = Worker(def, w => w.Subject(actor), ""),
                    level = Math.Max(0, Worker(def, w => w.Level(actor), 0)),
                    reason = Worker(def, w => w.Why(actor), ""),
                    startedAt = now,
                };
                if (TownPurses.Pay(actor.Town, cost))
                {
                    chosen = def;
                    break;
                }
                shortBy = cost;
            }
            if (!told) Book(actor, ref book).SayWhyNot(def.defName, Worker(def, w => w.WhyNot(actor), ""), shortBy, now);
            told = true;
            scores[pick] = double.NaN;
        }
        if (chosen == null || work == null)
        {
            int best = told ? -1 : Best(all);
            if (best >= 0 && Worker(all[best], w => w.WhyNot(actor), "") is { Length: > 0 } lacks)
                Book(actor, ref book).SayWhyNot(all[best].defName, lacks, 0, now);
            else if (!told) book?.ClearWhyNot(); // Nothing it would do today, so last time's lack no longer holds.
            return;
        }
        work.Reach(chosen.stages[0].key, now);
        book = Book(actor, ref book);
        book.work = work;
        if (chosen.paced) book.lastStart = now;
        book.ClearWhyNot();
        Worker(chosen, w => { w.Begin(actor, work); return true; }, true);
    }

    // The highest-scored choice, cleared or not, whose "why not" is worth keeping; -1 when none scored a number.
    int Best(List<PhobosInitiativeDef> all)
    {
        int best = -1;
        for (int i = 0; i < scores.Count; i++)
            if (!double.IsNaN(scores[i]) && !double.IsInfinity(scores[i]) && (best < 0 || scores[i] > scores[best])) best = i;
        return best;
    }

    PhobosInitiativeBook Book(InitiativeActor actor, ref PhobosInitiativeBook? book)
    {
        if (book != null) return book;
        book = new PhobosInitiativeBook { actor = actor.Id };
        books.Add(book);
        byActor[book.actor] = book;
        return book;
    }

    void End(InitiativeActor? actor, PhobosInitiativeBook book, bool finished, int now)
    {
        PhobosInitiativeWork work = book.work!;
        book.work = null;
        book.lastChoice = work.choice;
        book.lastReason = work.reason;
        book.lastEnded = now;
        book.lastFinished = finished;
        if (work.Def is { Usable: true } def) Worker(def, w => { w.End(actor, work, finished); return true; }, true);
    }

    // A worker's answer, or the fallback when it throws: another mod's worker must never stop the pass for every other town.
    static T Worker<T>(PhobosInitiativeDef def, Func<InitiativeWorker, T> ask, T fallback)
    {
        try
        {
            return ask(def.Worker);
        }
        catch (Exception error)
        {
            Phobos.Radio.RadioMod.Logger.ErrorOnce("initiatives: the choice " + def.defName + "'s worker failed, and is passed over: " + error);
            return fallback;
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref books, "PhobosInitiatives_Books", LookMode.Deep);
        Scribe_Values.Look(ref began, "PhobosInitiatives_Began", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        books ??= new List<PhobosInitiativeBook>();
        books.RemoveAll(static each => each == null || each.actor < 0);
        int dropped = 0;
        byActor.Clear();
        foreach (PhobosInitiativeBook book in books)
        {
            byActor[book.actor] = book;
            if (book.work == null || book.work.Def is { Usable: true }) continue;
            book.lastChoice = book.work.choice;
            book.lastReason = book.work.reason;
            book.work = null;
            dropped++;
        }
        if (dropped > 0)
            Phobos.Radio.RadioMod.Logger.Info("initiatives: " + dropped + " pieces of work dropped at load, their choice no longer installed");
    }
}

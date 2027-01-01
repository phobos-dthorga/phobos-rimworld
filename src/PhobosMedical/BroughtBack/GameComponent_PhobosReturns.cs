using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Debug;
using Phobos.Framework.Health;
using Phobos.Framework.Identity;
using Phobos.Medical.BroughtBack.Rules;
using Phobos.Medical.Care;
using Phobos.Triage;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>
/// Bringing the dead back by standing order (Medical 0.66.0; docs/development/medical/the-dead-brought-back.md, SV167 to SV183): what is kept of each death, and the next step
/// for each of them, looked for from what is so at this moment and never from a list of steps done, so a game saved, loaded or played by hand in between goes on where it is.
/// The steps themselves are in <c>.Steps.cs</c>.
/// <para>Cost: nothing while nobody has died with a stack. Else one look every 250 ticks, which goes through everybody once.</para>
/// </summary>
public sealed partial class GameComponent_PhobosReturns : GameComponent
{
    /// <summary>A bill's own number, which the game keeps to itself: a note finds its operation again by it.</summary>
    static readonly AccessTools.FieldRef<Bill, int> BillNumber = AccessTools.FieldRefAccess<Bill, int>("loadID");

    const int LookEvery = 250;

    static GameComponent_PhobosReturns? current;

    [Unsaved] readonly Game game;
    List<ReturnNote> notes = new();
    /// <summary>Who woke and is not told of yet.</summary>
    List<string> woke = new();
    int wokeSince = -1;
    [Unsaved] Pawn? wokeLast;
    [Unsaved] readonly Dictionary<Thing, string> promised = new();
    [Unsaved] bool soon;

    public GameComponent_PhobosReturns(Game game)
    {
        this.game = game;
        current = this;
    }

    public static GameComponent_PhobosReturns? Current => current != null && current.game == Verse.Current.Game ? current : null;

    /// <summary>Whether anybody can be brought back in this game: a mod with stacks, and the part of D'thorga Framework that knows whose mind is in one.</summary>
    public static bool CanBe => Gestators.Work && NeuralStacks.WhyNot == null && Persons.Answerer != null;

    public IReadOnlyList<ReturnNote> Notes => notes;

    /// <summary>Who this body is promised to, for <see cref="PromisedBodies"/>.</summary>
    public static string? PromisedTo(Thing body) => Current is { promised.Count: > 0 } kept && kept.promised.TryGetValue(body, out string? whom) ? whom : null;

    // ---- A death ----

    /// <summary>Somebody with a stack is about to die: what is kept of them (SV168), or null for anybody else.</summary>
    public static ReturnNote? Before(Pawn dying)
    {
        if (Current == null || dying.Dead || !dying.RaceProps.Humanlike || NeuralStacks.In(dying) == null || !CanBe || EmptyBodies.IsEmpty(dying) || Persons.LeftBehind(dying)) return null;
        if (!dying.Spawned && dying.ParentHolder == null) return null;
        CareStanding standing;
        if (CareSheet.StandingOf(dying) is { } said) standing = said;
        // On the road nobody is a patient, and they are ours all the same.
        else if (dying.IsPrisonerOfColony) standing = CareStanding.Prisoner;
        else if (dying.IsSlaveOfColony) standing = CareStanding.Slave;
        else if (dying.Faction == Faction.OfPlayer) standing = CareStanding.Colonist;
        else return null;
        return new ReturnNote(dying, standing, (ReturnAnswer)CareSheet.AnswerFor(dying, CareDefOf.PhobosCare_BroughtBack, standing).Answer);
    }

    /// <summary>They did die.</summary>
    public void Died(ReturnNote note, Pawn dead, DamageInfo? by)
    {
        notes.RemoveAll(old => old.Person == note.Person);
        note.Body = dead.Corpse;
        note.Cause = (by?.Def?.label ?? "").CapitalizeFirst();
        notes.Add(note);
        if (note.Wanted && note.Body != null) promised[note.Body] = note.Name;
        soon = true;
        if (Seen.Wants("medical.back-noted", dead, note.Answer.ToString())) Seen.Note("medical.back-noted", dead, note.Name + ", " + note.Standing, note.Answer.ToString(),
            new[] { new KeyValuePair<string, double>("work", note.Work.Count), new KeyValuePair<string, double>("memories", note.Memories.Count), new KeyValuePair<string, double>("bed", note.Bed != null ? 1 : 0) });
    }

    // ---- What the player says ----

    /// <summary>The player answers for somebody: bring them back, or let them rest. May be said again either way while they are dead.</summary>
    public void Say(ReturnNote note, bool bringBack)
    {
        if (!notes.Contains(note)) return;
        if (bringBack && note.Copy >= 0)
        {
            note.Person = note.Copy;
            note.Body = null;
        }
        note.Copy = -1;
        note.LostSince = -1;
        note.Asking = false;
        note.Answer = bringBack ? ReturnAnswer.Yes : ReturnAnswer.Never;
        if (!bringBack) LetGo(note);
        soon = true;
        Look();
    }

    /// <summary>Nothing of theirs is held any more: their body may be buried, the empty one is anybody's, and the gestator is stopped while nothing has begun in it.</summary>
    void LetGo(ReturnNote note)
    {
        if (note.Gestator is { Spawned: true } at && Gestators.Look(at, note.Body, note.BodyNumber) is { Ours: true, Started: false }) Gestators.Clear(at);
        if (note.Sleeve is { Destroyed: false } empty && OurBill(note) is { } bill) empty.BillStack.Delete(bill);
        (note.Gestator, note.Sleeve, note.Bill, note.BodyNumber, note.Choice) = (null, null, -1, -1, BodyChoice.None);
    }

    /// <summary>The operation we ordered for them, or null where it is done, failed or taken away.</summary>
    static Bill_Medical? OurBill(ReturnNote note)
    {
        if (note.Bill < 0 || note.Sleeve?.BillStack is not { } bills) return null;
        for (int i = 0; i < bills.Count; i++)
        {
            if (bills[i] is Bill_Medical bill && BillNumber(bill) == note.Bill) return bill;
        }
        return null;
    }

    // ---- Looking ----

    public override void GameComponentTick()
    {
        if (notes.Count == 0 && woke.Count == 0) return;
        // For those nobody means to bring back, it is enough to see once an hour whether the player did.
        if (!soon && Find.TickManager.TicksGame % (woke.Count > 0 || notes.Exists(static note => note.Wanted) ? LookEvery : GenDate.TicksPerHour) != 0) return;
        Look();
    }

    /// <summary>Somebody lives in another body now: looked at in the next tick, once everything about them has followed.</summary>
    public static void Moved()
    {
        if (Current is { notes.Count: > 0 } kept) kept.soon = true;
    }

    /// <summary>One look at everybody who is dead: who is awake again, and the next step for the rest.</summary>
    public void Look()
    {
        soon = false;
        if (!CanBe) return;
        using (PhobosTiming.Measure("the dead brought back"))
        {
            int now = Find.TickManager.TicksGame;
            HandBack();
            notes.RemoveAll(note => !note.Wanted && now - note.DiedAt > PhobosReturnRulesDef.Current.keepTicks);
            // The player's own order of who is served first; of the same row, whoever died first.
            if (notes.Count > 1) notes.SortBy(static note => CareSheet.PlaceOf(note.Standing, note.Group), static note => note.DiedAt);
            promised.Clear();
            foreach (ReturnNote note in notes)
            {
                note.Look = default;
                note.Map = null;
                note.Where = null;
                // Before anybody looks for a body: one that is somebody's already is never offered to another.
                if (note.Wanted && note.Sleeve is { Destroyed: false } theirs) promised[theirs] = note.Name;
            }
            works.Clear();
            NoCold.Clear();
            foreach (ReturnNote note in notes) Resting(note);
            foreach (ReturnNote note in notes.Where(static note => note.Wanted).ToList())
            {
                try { Step(note, now); }
                catch (Exception error)
                {
                    // One person's fault never keeps the others dead.
                    note.NotBefore = now + PhobosReturnRulesDef.Current.afterStoppedTicks;
                    Log.ErrorOnce(MedicalMod.LogPrefix + " " + note.Name + " could not be brought a step nearer: " + error, note.Person ^ 0x4241434B);
                }
            }
            AskNow(now);
            TellWoke(now);
        }
    }

    /// <summary>Somebody nobody means to bring back, whose stack is still somewhere: the page names them, so the player may think again.</summary>
    static void Resting(ReturnNote note)
    {
        if (note.Wanted || Persons.StackOf(note.Person) is not { } where) return;
        (note.Where, note.Map) = (where, where.MapHeld);
        Say(note, CareState.LeftOut, "PhobosBack_WhyRests");
    }

    /// <summary>Whoever is awake again gets their life back (SV175), whoever brought them back and however.</summary>
    void HandBack()
    {
        if (notes.Count == 0) return;
        var dead = new HashSet<int>(notes.Select(static note => note.Person));
        Persons.WithoutTheLiving(dead);
        foreach (ReturnNote note in notes.Where(note => !dead.Contains(note.Person)).ToList())
        {
            notes.Remove(note);
            if (Persons.LivingBody(note.Person) is not { } home) continue;
            (int work, bool bed, int memories) = note.HandBack(home);
            bool byUs = note.Bill >= 0;
            if (byUs)
            {
                if (woke.Count == 0) wokeSince = Find.TickManager.TicksGame;
                woke.Add(home.LabelShortCap);
                wokeLast = home;
            }
            string variant = byUs ? note.Choice.ToString() : "by hand";
            bool held = !home.Dead && Persons.SettledOf(home) == note.Person && !EmptyBodies.IsEmpty(home)
                && note.Work.Count(pair => pair.Key != null && home.workSettings != null && !home.WorkTypeIsDisabled(pair.Key)) <= (home.Faction == Faction.OfPlayer ? work : int.MaxValue);
            if (Seen.WantsResult("medical.back-home", held, home, variant)) Seen.Result("medical.back-home", held, home, note.Name, variant, new[]
            {
                new KeyValuePair<string, double>("daysDead", (Find.TickManager.TicksGame - note.DiedAt) / (double)GenDate.TicksPerDay), new KeyValuePair<string, double>("work", work),
                new KeyValuePair<string, double>("bed", bed ? 1 : 0), new KeyValuePair<string, double>("memories", memories), new KeyValuePair<string, double>("memoriesKept", note.Memories.Count),
            });
        }
    }

    /// <summary>One letter for everybody who died in the same hour and is asked about.</summary>
    void AskNow(int now)
    {
        List<ReturnNote> ask = notes.Where(static note => note.Asking && !note.Asked).ToList();
        if (ask.Count == 0 || now - ask.Min(static note => Math.Max(note.DiedAt, note.LostSince)) < PhobosReturnRulesDef.Current.gatherTicks) return;
        // A copy is another question, so it is a letter of its own.
        foreach (IGrouping<bool, ReturnNote> same in ask.GroupBy(static note => note.Copy >= 0))
        {
            var letter = (ChoiceLetter_PhobosBringBack)LetterMaker.MakeLetter(BroughtBackDefOf.PhobosMedical_AskToBringBack);
            letter.Set(same.ToList(), same.Key);
            Find.LetterStack.ReceiveLetter(letter);
            foreach (ReturnNote note in same) note.Asked = true;
        }
    }

    /// <summary>One letter for whoever woke: at once for one alone, and together where others are on the table now.</summary>
    void TellWoke(int now)
    {
        if (woke.Count == 0 || now - wokeSince < PhobosReturnRulesDef.Current.gatherTicks && notes.Any(static note => OurBill(note) != null)) return;
        bool one = woke.Count == 1;
        Find.LetterStack.ReceiveLetter(one ? "PhobosBack_WokeOne".Translate(woke[0].Named("NAME")) : "PhobosBack_WokeMany".Translate(woke.Count.Named("COUNT")),
            (one ? "PhobosBack_WokeOneText".Translate(woke[0].Named("NAME")) : "PhobosBack_WokeManyText".Translate(woke.ToLineList("  - ").Named("NAMES"))), LetterDefOf.PositiveEvent, wokeLast);
        woke.Clear();
        wokeLast = null;
        wokeSince = -1;
    }

    /// <summary>The other mod's quick order says what it costs (SV170), once the game has made its orders.</summary>
    public override void FinalizeInit()
    {
        if (orderSays || !Gestators.Work) return;
        orderSays = true;
        foreach (DesignationCategoryDef page in DefDatabase<DesignationCategoryDef>.AllDefsListForReading)
        {
            foreach (Designator order in page.AllResolvedDesignators)
            {
                if (order.GetType().FullName == "AlteredCarbon.Designator_ExtractStack") order.defaultDesc += "\n\n" + "PhobosBack_QuickMeans".Translate();
            }
        }
    }

    static bool orderSays;

    public override void ExposeData()
    {
        base.ExposeData();
        // Nothing is written in a game where nobody died with a stack.
        if (Scribe.mode == LoadSaveMode.Saving && notes.Count == 0 && woke.Count == 0) return;
        Scribe_Collections.Look(ref notes, "PhobosBackNotes", LookMode.Deep);
        Scribe_Collections.Look(ref woke, "PhobosBackWoke", LookMode.Value);
        Scribe_Values.Look(ref wokeSince, "PhobosBackWokeSince", -1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        notes ??= new List<ReturnNote>();
        woke ??= new List<string>();
        notes.RemoveAll(static note => note == null || note.Person < 0);
        foreach (ReturnNote note in notes)
        {
            if (note.Wanted && note.Body != null) promised[note.Body] = note.Name;
            if (note.Wanted && note.Sleeve != null) promised[note.Sleeve] = note.Name;
        }
        soon = true;
    }
}

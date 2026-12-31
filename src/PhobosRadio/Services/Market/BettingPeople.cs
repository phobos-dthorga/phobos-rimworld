using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>Somebody of the colony who bets, or whom the player keeps from it (SX33 to SX36).</summary>
public sealed class Bettor : IExposable
{
    /// <summary>Who they are, and the body they live in; a habit is the mind's, and goes with it into another body.</summary>
    public int person;
    public Pawn? pawn;
    /// <summary>How strong the habit is, 0 to 1; and whether it ever showed.</summary>
    public float habit;
    public bool before, barred;
    /// <summary>What they staked and how many slips they filled in the quadrum named; all they ever won and lost.</summary>
    public int quadrum = -1, staked, slips, won, lost;
    public int lastBet = -1, lastTalk = -1, told, askedQuadrum = -1;
    /// <summary>Silver they took and could not stake yet, for the next book.</summary>
    public int holding;

    /// <summary>Living, of the colony, and in the body the record has.</summary>
    public Pawn? Here => pawn is { Dead: false, Destroyed: false } body && body.Faction == Faction.OfPlayer && !Persons.LeftBehind(body) ? body : null;

    public int StakedNow => quadrum == GameComponent_PhobosEconomy.QuadrumNow ? staked : 0;
    public int SlipsNow => quadrum == GameComponent_PhobosEconomy.QuadrumNow ? slips : 0;

    public void ExposeData()
    {
        Scribe_Values.Look(ref person, "PhobosPerson");
        Scribe_References.Look(ref pawn, "PhobosPawn", saveDestroyedThings: Persons.SavesDead(pawn));
        Scribe_Values.Look(ref habit, "PhobosHabit");
        Scribe_Values.Look(ref before, "PhobosBefore");
        Scribe_Values.Look(ref barred, "PhobosBarred");
        Scribe_Values.Look(ref quadrum, "PhobosQuadrum", -1);
        Scribe_Values.Look(ref staked, "PhobosStaked");
        Scribe_Values.Look(ref slips, "PhobosSlips");
        Scribe_Values.Look(ref won, "PhobosWon");
        Scribe_Values.Look(ref lost, "PhobosLost");
        Scribe_Values.Look(ref lastBet, "PhobosLastBet", -1);
        Scribe_Values.Look(ref lastTalk, "PhobosLastTalk", -1);
        Scribe_Values.Look(ref told, "PhobosTold");
        Scribe_Values.Look(ref askedQuadrum, "PhobosAskedQuadrum", -1);
        Scribe_Values.Look(ref holding, "PhobosHolding");
    }
}

/// <summary>
/// The colony's people and their slips (SX33), and the habit it can grow into (SX34 to SX36): by how often they bet and what they lost, never by a roll. It shows on their
/// health card, fades with time away from it, and sooner with somebody to talk to.
/// </summary>
public static partial class Betting
{
    public static bool HabitOn => On && RadioMod.Settings.bettingHabit;

    public static IReadOnlyList<Bettor> People => Store?.people ?? (IReadOnlyList<Bettor>)Array.Empty<Bettor>();

    public static Bettor? Of(Pawn pawn) => Store?.people.Find(each => Persons.Is(pawn, each.person));

    static Bettor Record(Pawn pawn)
    {
        if (Of(pawn) is { } had) return had;
        var made = new Bettor { person = Persons.Of(pawn), pawn = Persons.Home(pawn) ?? pawn };
        Store!.people.Add(made);
        return made;
    }

    /// <summary>Silver a person may bet in a quadrum.</summary>
    public static int Allowance
    {
        get => Store is { allowance: >= 0 } store ? store.allowance : F.allowance;
        set
        {
            if (Store is not { } store) return;
            store.allowance = value;
            store.Changed();
        }
    }

    public static void Bar(Pawn pawn, bool barred)
    {
        if (Store is not { } store) return;
        Record(pawn).barred = barred;
        store.Changed();
    }

    /// <summary>How strong their habit is, 0 to 3; 0 where the setting is off.</summary>
    public static int Stage(Pawn pawn) => HabitOn && Of(pawn) is { } record ? HabitRule.Stage(record.habit, F) : 0;

    /// <summary>Whether somebody is one who may bet at all: grown, free and of the colony.</summary>
    public static bool May(Pawn pawn) => pawn is { Dead: false, IsFreeColonist: true } && pawn.DevelopmentalStage.Adult() && !pawn.IsQuestLodger();

    /// <summary>The silver on the slip they would fill now; 0 for none. Somebody with a habit puts down two at once.</summary>
    static int SlipNow(Pawn pawn)
    {
        (int slip, int count) = BetRule.Slips(Allowance, F);
        if (count <= 0) return 0;
        Bettor? record = Of(pawn);
        int left = Allowance - (record?.StakedNow ?? 0);
        if (left < slip) return 0;
        return Stage(pawn) >= 1 ? Math.Min(left, slip * 2) : slip;
    }

    /// <summary>The questions a colonist can put a slip on: open, at an account with that much free.</summary>
    static List<BetQuestion> Backable(int silver) => Questions.Where(each => IsOpen(each) && AccountOf(each) is { } account && CreditUnion.Frozen(account) == null && LedgerRule.Free(account.balance, account.share) >= silver).ToList();

    /// <summary>Whether somebody would sit down to a slip now.</summary>
    public static bool WouldBet(Pawn pawn) => On && OpenDay && May(pawn) && Of(pawn) is not { barred: true } && SlipNow(pawn) is > 0 and int silver && Backable(silver).Count > 0;

    /// <summary>The answer that is good news for whoever it is about.</summary>
    static bool GoodSide(BetKind kind) => kind is BetKind.BetterThanUsual or BetKind.Holds or BetKind.Peace;

    /// <summary>
    /// They fill a slip (SX33): which question goes by who they are and how many they have filled, and which side by their mood. Somebody in good heart backs the good answer.
    /// </summary>
    internal static void FillSlip(Pawn pawn, bool atBoard)
    {
        if (!WouldBet(pawn) || Store is not { } store) return;
        int silver = SlipNow(pawn);
        List<BetQuestion> open = Backable(silver);
        Bettor record = Record(pawn);
        if (record.quadrum != GameComponent_PhobosEconomy.QuadrumNow) (record.quadrum, record.staked, record.slips) = (GameComponent_PhobosEconomy.QuadrumNow, 0, 0);
        BetQuestion question = open[(Persons.Of(pawn) + record.slips * 7) % open.Count];
        bool yes = GoodSide(question.kind) == (pawn.needs?.mood?.CurLevel ?? 0.5f) >= 0.5f;
        Lay(question, yes, silver, pawn, AccountOf(question)!);
        record.staked += silver;
        record.slips++;
        record.lastBet = Find.TickManager.TicksGame;
        if (HabitOn) Grew(record, HabitRule.AfterBet(record.habit, record.before, F));
        if (Seen.Wants("radio.slip-filled", pawn, atBoard ? "board" : "table"))
            Seen.Note("radio.slip-filled", pawn, silver + " on " + question.kind, atBoard ? "board" : "table", new[] { new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("habit", record.habit) });
    }

    static void SlipSettled(GameComponent_PhobosBetting store, Pawn pawn, int stake, int back, bool returned)
    {
        if (pawn.Dead || returned) return;
        Bettor record = Record(pawn);
        if (back > 0) record.won += back - stake;
        else record.lost += stake;
        pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(back > 0 ? BettingDefOf.PhobosRadio_WonBet : BettingDefOf.PhobosRadio_LostBet);
        if (back <= 0 && HabitOn) Grew(record, HabitRule.AfterLoss(record.habit, stake, record.before, F));
    }

    // ---- The habit ----

    /// <summary>The habit moves: the health card follows, and the first time it shows, or grows a stage, the player is told.</summary>
    static void Grew(Bettor record, float to)
    {
        record.habit = to;
        int stage = HabitRule.Stage(to, F);
        if (record.Here is not { } pawn) return;
        Show(pawn, to, stage);
        if (stage > record.told)
        {
            string label = "PhobosBet_HabitLabel".Translate(pawn.LabelShortCap.Named("NAME")).Resolve();
            string text = ("PhobosBet_HabitText" + stage).Translate(pawn.LabelShortCap.Named("NAME")).Resolve() + "\n\n" + "PhobosBet_HabitHelp".Translate(pawn.LabelShortCap.Named("NAME")).Resolve();
            Find.LetterStack.ReceiveLetter(label, text, LetterDefOf.NegativeEvent, pawn);
            if (Seen.Wants("radio.betting-habit", pawn, stage.ToString())) Seen.Note("radio.betting-habit", pawn, null, stage.ToString(), new[] { new KeyValuePair<string, double>("habit", to) });
        }
        else if (stage == 0 && record.told > 0)
        {
            Messages.Message("PhobosBet_HabitOver".Translate(pawn.LabelShortCap.Named("NAME")).Resolve(), pawn, MessageTypeDefOf.PositiveEvent);
            if (Seen.Wants("radio.betting-habit", pawn, "over")) Seen.Note("radio.betting-habit", pawn, null, "over");
        }
        record.told = stage;
        if (stage > 0) record.before = true;
    }

    /// <summary>Dev mode's button: somebody's habit is this strong from now, and the last bet and talk are long ago, so all that follows can be seen without playing a year.</summary>
    internal static void SetHabit(Pawn pawn, float habit)
    {
        if (Store is not { } store) return;
        Bettor record = Record(pawn);
        (record.lastBet, record.lastTalk) = (-1, -1);
        Grew(record, habit);
        store.Changed();
    }

    static void Show(Pawn pawn, float habit, int stage)
    {
        if (pawn is not { Dead: false, health: { } health }) return;
        Hediff? had = health.hediffSet.GetFirstHediffOfDef(BettingDefOf.PhobosRadio_BettingHabit);
        if (stage == 0)
        {
            if (had != null) health.RemoveHediff(had);
            return;
        }
        (had ?? health.AddHediff(BettingDefOf.PhobosRadio_BettingHabit)).Severity = habit;
    }

    /// <summary>Somebody lives in another body from now on: their habit, their record and their slips go with them, and leave the body they had.</summary>
    internal static void Follow(PersonMove move)
    {
        if (Store is not { } store) return;
        foreach (Bettor record in store.people)
        {
            if (record.person == move.Displaced) record.pawn = null;
            if (record.person != move.Person) continue;
            if (record.pawn is { } left && left != move.To) Show(left, 0, 0);
            record.pawn = move.To;
        }
        // Whoever lives in the body now: their own habit shows on it, or none.
        float habit = HabitOn ? store.people.Find(each => each.person == move.Person)?.habit ?? 0 : 0;
        Show(move.To, habit, HabitRule.Stage(habit, F));
        foreach (BetStake stake in store.questions.SelectMany(static each => each.stakes))
        {
            if (stake.person == move.Displaced) stake.by = null;
            if (stake.person == move.Person) stake.by = move.To;
        }
        store.Changed();
    }

    static int DaysSince(int tick) => tick < 0 ? 9999 : (Find.TickManager.TicksGame - tick) / GenDate.TicksPerDay;

    static void PeopleDaily(GameComponent_PhobosBetting store)
    {
        // Whoever's mind is kept while they have no body has their record kept too.
        store.people.RemoveAll(static each => each.Here == null && !Persons.Kept(each.person));
        foreach (Bettor record in store.people)
        {
            if (record.Here is not { } pawn) continue;
            if (!HabitOn)
            {
                Show(pawn, 0, 0);
                (record.habit, record.told) = (0, 0);
                continue;
            }
            if (record.habit <= 0) continue;
            Grew(record, HabitRule.AfterDay(record.habit, DaysSince(record.lastBet), F));
            // Somebody who can't leave it alone asks for more once theirs is spent (SX35).
            if (HabitRule.Stage(record.habit, F) < 2 || record.askedQuadrum == GameComponent_PhobosEconomy.QuadrumNow || !OpenDay || !May(pawn) || !record.barred && SlipNow(pawn) > 0) continue;
            record.askedQuadrum = GameComponent_PhobosEconomy.QuadrumNow;
            Messages.Message((record.barred ? "PhobosBet_AsksBarred" : "PhobosBet_AsksMore").Translate(pawn.LabelShortCap.Named("NAME")).Resolve(), pawn, MessageTypeDefOf.NeutralEvent);
        }
    }

    /// <summary>How low somebody feels for want of a bet: 0 not at all, up to 3. Milder for some days after a talk.</summary>
    internal static int Wants(Pawn pawn)
    {
        if (!HabitOn || Of(pawn) is not { habit: > 0 } record || DaysSince(record.lastBet) < F.habitWantsDays) return 0;
        return Math.Max(0, HabitRule.Stage(record.habit, F) - (DaysSince(record.lastTalk) < F.habitTalkDays ? 1 : 0));
    }

    // ---- SX36: somebody to talk to ----

    /// <summary>Those with a habit who haven't talked about it for some days.</summary>
    internal static IEnumerable<Pawn> ToTalkTo => HabitOn ? People.Where(static each => HabitRule.Stage(each.habit, F) > 0 && DaysSince(each.lastTalk) >= F.habitTalkDays).Select(static each => each.Here).OfType<Pawn>() : Enumerable.Empty<Pawn>();

    internal static bool WantsTalk(Pawn pawn) => HabitOn && Of(pawn) is { } record && HabitRule.Stage(record.habit, F) > 0 && DaysSince(record.lastTalk) >= F.habitTalkDays;

    internal static Job? TalkJob(Pawn pawn, Pawn patient, bool friendsOnly, bool forced)
    {
        if (pawn == patient || !WantsTalk(patient) || !patient.Spawned || !patient.Awake() || patient.Drafted || patient.InMentalState || patient.IsBurning()) return null;
        if (!RadioUsers.Talks(pawn) || pawn.WorkTagIsDisabled(WorkTags.Social) || friendsOnly && !forced && !Frenemies.CaresFor(pawn, patient)) return null;
        // Not in the middle of something that matters: a talk waits, a meal or an operation does not.
        if (!forced && patient.CurJob is { } busy && !busy.def.suspendable) return null;
        return pawn.CanReserveAndReach(patient, PathEndMode.Touch, Danger.Some, ignoreOtherReservations: forced) ? JobMaker.MakeJob(BettingDefOf.PhobosRadio_TalkBetting, patient) : null;
    }

    internal static void Talked(Pawn by, Pawn patient)
    {
        if (Of(patient) is not { } record || Store is not { } store) return;
        bool friend = Frenemies.CaresFor(by, patient);
        float before = record.habit;
        record.lastTalk = Find.TickManager.TicksGame;
        Grew(record, HabitRule.AfterTalk(record.habit, friend, by.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0, F));
        patient.needs?.mood?.thoughts?.memories?.TryGainMemory(BettingDefOf.PhobosRadio_TalkedBetting, by);
        by.skills?.Learn(SkillDefOf.Social, 120f);
        store.Changed();
        if (Seen.Wants("radio.betting-talk", patient, friend ? "friend" : "carer"))
            Seen.Note("radio.betting-talk", patient, by.LabelShort, friend ? "friend" : "carer", new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", record.habit), new KeyValuePair<string, double>("fell", before - record.habit) });
    }

    // ---- SX35: the break ----

    /// <summary>The largest pile of silver somebody could reach and take from.</summary>
    internal static Thing? SilverFor(Pawn pawn) => pawn.Spawned ? pawn.Map.listerThings.ThingsOfDef(ThingDefOf.Silver).Where(each => each.Spawned && each.stackCount >= 10 && !each.Position.Fogged(pawn.Map) && pawn.CanReach(each, PathEndMode.Touch, Danger.Deadly))
        .OrderByDescending(static each => each.stackCount).ThenBy(static each => each.thingIDNumber).FirstOrDefault() : null;

    internal static int WouldTake(Pawn pawn) => HabitOn && Of(pawn) is { } record ? HabitRule.Takes(record.habit, F) : 0;

    /// <summary>They have the silver in hand: it goes on a question now, or waits for the next book. It is staked for the colony's account, so what it wins comes home.</summary>
    internal static void TookSilver(Pawn pawn, int silver)
    {
        if (Store is not { } store || silver <= 0) return;
        Bettor record = Record(pawn);
        record.holding += silver;
        bool now = PlaceHeld(store);
        Find.LetterStack.ReceiveLetter("PhobosBet_BreakLabel".Translate(pawn.LabelShortCap.Named("NAME")),
            (now ? "PhobosBet_BreakStaked" : "PhobosBet_BreakHolds").Translate(pawn.LabelShortCap.Named("NAME"), silver.Named("SILVER")).Resolve() + "\n\n" + "PhobosBet_HabitHelp".Translate(pawn.LabelShortCap.Named("NAME")).Resolve(), LetterDefOf.NegativeEvent, pawn);
        if (Seen.Wants("radio.betting-break", pawn)) Seen.Note("radio.betting-break", pawn, now ? "staked" : "held", null, new[] { new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("habit", record.habit) });
    }

    /// <summary>Silver taken and still in somebody's pocket goes on the question with the longest odds that is open: that is what somebody who must win it all back does.</summary>
    static bool PlaceHeld(GameComponent_PhobosBetting store)
    {
        bool placed = false;
        foreach (Bettor record in store.people)
        {
            if (record.holding <= 0 || record.Here is not { } pawn) continue;
            var best = Questions.Where(static each => IsOpen(each) && AccountOf(each) != null).SelectMany(static each => new[] { (Question: each, Yes: true), (Question: each, Yes: false) })
                .OrderByDescending(static each => Math.Min(6.0, Odds(each.Question, each.Yes))).ThenBy(static each => each.Question.id).FirstOrDefault();
            if (best.Question == null) continue;
            Lay(best.Question, best.Yes, record.holding, pawn, AccountOf(best.Question)!, fromAccount: false);
            record.lastBet = Find.TickManager.TicksGame;
            record.holding = 0;
            placed = true;
        }
        return placed;
    }
}

/// <summary>Feeling low for want of a bet (SX35). Cost: one look through the few who bet, when the game asks.</summary>
public sealed class ThoughtWorker_PhobosWantsToBet : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p) => Betting.Wants(p) is > 0 and int stage ? ThoughtState.ActiveAtStage(stage - 1) : ThoughtState.Inactive;
}

[DefOf]
public static class BettingDefOf
{
    public static ThoughtDef PhobosRadio_WonBet = null!, PhobosRadio_LostBet = null!, PhobosRadio_TalkedBetting = null!;
    public static HediffDef PhobosRadio_BettingHabit = null!;
    public static JobDef PhobosRadio_FillSlip = null!, PhobosRadio_TalkBetting = null!, PhobosRadio_TakeStake = null!;
    public static ThingDef PhobosRadio_BettingBoard = null!;

    static BettingDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BettingDefOf));
}

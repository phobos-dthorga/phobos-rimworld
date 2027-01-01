using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Frenemies (Radio 0.226.0; docs/development/radio-care-mail.md, CL40): two who tease, dare and cannot leave each other alone. At one home they leave each other notes, with no radio; apart, the
/// notes go as friends' letters do. When one is in trouble the other helps first, and complains later. Some become friends, and some enemies.
/// <para>
/// Cost: nothing while switched off. On: once a game hour for each home, one colonist compared with at most eight others, and a look at the pairs there (a few reads each). A note is one run of the
/// grammar and one walk over the game's tales, about every three days for each pair.
/// </para>
/// </summary>
public class FrenemyWorker : PenPalWorker
{
    const string Next = "next", Notes = "notes", HelpedAt = "helpedAt";
    /// <summary>Days for which a rescue is complained about once, and the hours it may lie back when it is noticed (authored).</summary>
    const double HelpDays = 2.0;
    const int HelpTicks = 3 * GenDate.TicksPerHour;

    FrenemyExtension? own;
    FrenemyExtension Own => own ??= Def.GetModExtension<FrenemyExtension>() ?? new FrenemyExtension();

    internal override bool AreFriends => false;

    /// <summary>Two who live at one home and pass notes do not lose touch by a letter left unwritten: they see each other every day (PG14).</summary>
    private protected override bool LosesTouch => false;

    public override int MostFor(Pawn pawn) => Def.mostEach;

    static FrenemyNote? NoteIn(PhobosCorrespondence pair, string name) => Enum.TryParse(pair.Fact(name), out FrenemyNote note) ? note : null;

    // ---- Who ----

    public override void Look(Map home)
    {
        foreach (PhobosCorrespondence pair in Correspondences.All.ToList())
            if (pair.def == Def && pair is { ours: { Spawned: true } ours, other: { Spawned: true } other } && ours.Map == home && other.Map == home) Helped(pair, ours, other);
        List<Pawn> people = Persons.Once(home.mapPawns.FreeColonistsSpawned).ToList();
        if (people.Count > 1) Seek(people.RandomElement(), home);
    }

    bool Could(Pawn pawn) => !pawn.DevelopmentalStage.Baby() && pawn.relations != null && pawn.needs?.mood != null && Correspondences.May(Def, pawn, outsider: false) && Correspondences.HasRoom(Def, pawn);

    internal override PhobosCorrespondence? Seek(Pawn ours, Map home)
    {
        if (!Could(ours)) return null;
        foreach (Pawn other in Persons.Once(home.mapPawns.FreeColonistsSpawned).InRandomOrder().Take(FrenemyRule.Others + 1).ToList())
            if (!Persons.Same(other, ours) && Could(other) && !Known(ours, other) && FrenemyRule.Fits(Frenemies.RegardOf(ours, other), Frenemies.RegardOf(other, ours), AgeOf(ours), AgeOf(other))) return BeginHere(ours, other);
        return null;
    }

    /// <summary>They are a couple, write to each other already, or are not to.</summary>
    static bool Known(Pawn ours, Pawn other)
    {
        if (LovePartnerRelationUtility.LovePartnerRelationExists(ours, other) || PenPals.Stopped(ours, other)) return true;
        foreach ((PhobosCorrespondence pair, _) in PenPals.All)
            if (pair.AreBoth(ours, other)) return true;
        return false;
    }

    internal PhobosCorrespondence? BeginHere(Pawn ours, Pawn other)
    {
        if (Correspondences.Begin(Def, ours, other, keepOther: false) is not { } pair) return null;
        pair.SetWhen(WriteAt, Now);
        Set(pair, NoteAt, TryDays);
        Tell("PhobosRadioFrenemy_Began".Translate(ours.LabelShortCap.Named("OURS"), other.LabelShortCap.Named("OTHER")).Resolve(), ours, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.frenemy-began", ours)) Seen.Note("radio.frenemy-began", ours, other.LabelShort + ", " + Frenemies.RegardOf(ours, other) + ", " + Frenemies.RegardOf(other, ours));
        return pair;
    }

    /// <summary>Two who have parted, and cannot leave it at that.</summary>
    private protected override void Taken(PhobosCorrespondence pair)
    {
        base.Taken(pair);
        pair.SetFact(Notes, "");
        pair.SetWhen(WriteAt, Now);
        Set(pair, NoteAt, TryDays);
        Tell("PhobosRadioFrenemy_LastWord".Translate((pair.ours?.LabelShortCap ?? "?").Named("OURS"), pair.otherName.Named("OTHER")).Resolve(), pair.ours, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.frenemy-began", pair.ours, "parted")) Seen.Note("radio.frenemy-began", pair.ours, pair.otherName, "parted");
    }

    static void Tell(string text, Pawn? look, MessageTypeDef type)
    {
        Messages.Message(text, look is { Spawned: true } ? new LookTargets(look) : LookTargets.Invalid, type, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
    }

    // ---- They write ----

    public override void Due(PhobosCorrespondence pair)
    {
        if (Came(pair, NoteAt)) Passes(pair);
        if (Correspondences.WithId(pair.id) != null) base.Due(pair);
    }

    /// <summary>Whoever's turn it is leaves a note, where the other will find it. Apart, they write at a desk as friends do, and this waits until they are together again.</summary>
    void Passes(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other, BothOurs: true }) return;
        PenPalTurn turn = TurnOf(pair);
        (Pawn writer, Pawn reader) = turn == PenPalTurn.Theirs ? (other, ours) : (ours, other);
        if (turn is PenPalTurn.OursOnTheWay or PenPalTurn.TheirsOnTheWay || RadioCarrier.HomeOf(ours) is not { } home || RadioCarrier.HomeOf(other) != home || !Minds(writer) || !Minds(reader)
            || pair.OneIsBorrowed || !Correspondences.May(Def, writer, outsider: false) || !Sends(pair, writer, reader, near: true)) Set(pair, NoteAt, TryDays);
    }

    /// <summary>Whether somebody has a mind for such things now.</summary>
    static bool Minds(Pawn pawn) => TapePlaying.Able(pawn) && pawn.Awake();

    private protected override bool ExplainsSilence => false;

    internal override bool Written(PhobosCorrespondence pair, Pawn writer)
    {
        if (!WritesNow(pair, writer) || pair is not { ours: { } ours, other: { } other }) return false;
        if (Sends(pair, writer, pair.IsOurs(writer) ? other : ours, near: false)) return true;
        pair.SetWhen(WriteAt, In(TryDays));
        return false;
    }

    private protected override bool FarWrites(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { Spawned: false } other } || RadioCarrier.HomeOf(ours) is not { } home) return false;
        if (pair.place is not { Destroyed: false } at || at.Faction != other.Faction) pair.place = PlaceOf(other, home);
        return MailCarriers.For(pair, false, Rules.kilobytes, out _) != null && Sends(pair, other, ours, near: false);
    }

    /// <summary>Puts a note together and hands it over. Nothing has changed where nothing takes it.</summary>
    bool Sends(PhobosCorrespondence pair, Pawn writer, Pawn reader, bool near)
    {
        if (Rules.words is not { } words) return false;
        bool fromOurs = pair.IsOurs(writer);
        string was = pair.Fact(Brought), next = pair.Fact(Next), wrote = pair.Fact(Wrote);
        FrenemyNote note = NoteIn(pair, Next) ?? FrenemyRule.Note(NoteIn(pair, Brought), Frenemies.RegardOf(writer, reader), writer.skills?.GetSkill(SkillDefOf.Social).Level ?? 0, Rand.Value, Rand.Value);
        PenPalStory about = PenPalLetters.StoryOf(reader, writer, Rules, pair.told);
        string text = FrenemyLetters.Write(words, new FrenemyFacts(reader.LabelShort, writer.LabelShortCap, note, NoteIn(pair, Brought), near, about));
        PhobosMessage letter = Compose(pair, writer, "PhobosRadioFrenemy_Subject".Translate(writer.LabelShortCap.Named("WRITER"), reader.LabelShort.Named("READER")).Resolve(),
            !fromOurs && !pair.BothOurs ? WithOurs(pair, pair.ours!, text) : text);
        // What it is stands before it goes: a note left for somebody is there at once.
        pair.SetFact(Brought, note.ToString());
        pair.SetFact(Next, "");
        if (fromOurs) pair.SetFact(Wrote, text);
        if (!Sends(pair, letter, fromOurs))
        {
            pair.SetFact(Brought, was);
            pair.SetFact(Next, next);
            pair.SetFact(Wrote, wrote);
            return false;
        }
        if (about.Mark.Length > 0) pair.told.Add(about.Mark);
        return true;
    }

    // ---- It is there ----

    public override void Arrived(PhobosCorrespondence pair, PhobosMessage? letter, bool fromOurs, Map? home)
    {
        pair.SetFact(TurnIs, PenPalRule.Read(fromOurs).ToString());
        pair.SetWhen(StepAt, -1);
        pair.SetFact(Notes, (Count(pair) + 1).ToString());
        if (letter == null || home == null)
        {
            Reads(pair);
            Set(pair, StepAt, AnswerIn);
            return;
        }
        pair.SetWhen(WriteAt, In(AnswerIn));
        pair.SetWhen(NoteAt, In(Own.noteDays.RandomInRange));
        Correspondences.Exchanged(pair);
        // Radio 0.270.0 (MA11): where the two stand is a result under it, no longer a note; what reading it does is added when it is read.
        letter.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Trust, pair.Stage,
            "PhobosRadioPen_ResultStage".Translate((pair.ours?.LabelShortCap ?? "?").Named("OURS"), pair.otherName.Named("OTHER"), pair.StageLabel.Named("STAGE"), pair.exchanges.Named("COUNT")).Resolve(), pair.place));
        bool kept = PhobosMail.Deliver(letter);
        pair.SetFact(LastLetter, kept ? letter.id.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        if (Rules.mail is { } mail) PhobosMail.KeepLast(mail, letter.data, PenPalRule.LettersKept);
        if (pair is { ours: { Spawned: true } ours, other: { Spawned: true } other } && ours.Map == other.Map && Own.interaction is { } left)
            Phobos.Framework.Mood.TalkApart.Interact(fromOurs ? ours : other, fromOurs ? other : ours, left);
        if (Seen.Wants("radio.frenemy-note", pair.ours, pair.Fact(Brought))) Seen.Note("radio.frenemy-note", pair.ours, letter.from + ": " + letter.words, pair.Fact(Brought));
        Reads(pair);
        if (!Becomes(pair)) Plan(pair);
    }

    static int Count(PhobosCorrespondence pair) => int.TryParse(pair.Fact(Notes), out int count) ? count : 0;

    /// <summary>Whoever it is for finds it: at once, or when they are home again. A good one makes both laugh.</summary>
    private protected override void Reads(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other } || NoteIn(pair, Brought) is not { } note) return;
        (Pawn reader, Pawn writer) = TurnOf(pair) == PenPalTurn.Theirs ? (other, ours) : (ours, other);
        if (pair.OneIsBorrowed || reader.IsColonist && RadioCarrier.HomeOf(reader) == null)
        {
            pair.SetWhen(ReadAt, In(TryDays));
            return;
        }
        PhobosMessage? read = int.TryParse(pair.Fact(LastLetter), out int id) ? PhobosMail.WithId(id) : null;
        Feels(reader, Rules.letterThought, (int)note, writer, read);
        if (note == FrenemyNote.Good) Feels(writer, Rules.letterThought, (int)note, reader, read);
        Feels(reader, note == FrenemyNote.Barb ? Rules.quarrelOpinion : Rules.opinionThought, 0, writer, read);
        if (note is FrenemyNote.Good or FrenemyNote.Thanks) Feels(writer, Rules.opinionThought, 0, reader, read);
    }

    // ---- One is in trouble ----

    /// <summary>Whether one of them has carried the other to a bed lately. Then they have something to complain about, and it cannot wait.</summary>
    void Helped(PhobosCorrespondence pair, Pawn ours, Pawn other)
    {
        if (pair.DaysSince(HelpedAt) < HelpDays) return;
        foreach ((Pawn helper, Pawn patient) in new[] { (ours, other), (other, ours) })
        {
            if (patient.needs?.mood?.thoughts?.memories?.Memories.Any(memory => memory.def == ThoughtDefOf.RescuedMe && memory.otherPawn == helper && memory.age < HelpTicks) != true) continue;
            pair.SetWhen(HelpedAt, Now);
            pair.SetFact(Next, FrenemyNote.Grumble.ToString());
            pair.SetFact(TurnIs, (helper == ours ? PenPalTurn.Ours : PenPalTurn.Theirs).ToString());
            Set(pair, NoteAt, TryDays);
            Feels(patient, Rules.opinionThought, 0, helper);
            if (Seen.Wants("radio.frenemy-helped", patient)) Seen.Note("radio.frenemy-helped", patient, "by " + helper.LabelShort);
            return;
        }
    }

    // ---- What becomes of them ----

    /// <summary>Whether it is over between them, one way or the other.</summary>
    bool Becomes(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other }) return false;
        FrenemyEnd end = FrenemyRule.After(Count(pair), Frenemies.RegardOf(ours, other), Frenemies.RegardOf(other, ours));
        if (end == FrenemyEnd.GoesOn) return false;
        bool friends = end == FrenemyEnd.Friends;
        Tell((friends ? "PhobosRadioFrenemy_Friends" : "PhobosRadioFrenemy_Enemies").Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER")).Resolve(), ours, friends ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.frenemy-over", ours, end.ToString())) Seen.Note("radio.frenemy-over", ours, pair.otherName, end.ToString());
        // Apart, friends go on writing, as friends do.
        if (friends && !Near(ours, other) && Own.friends is { Worker: PenPalWorker worker } def && Correspondences.Become(pair, def))
        {
            worker.Takes(pair);
            return true;
        }
        pair.SetFact(Over, end.ToString());
        Correspondences.End(pair);
        return true;
    }

    /// <summary>One of them is dead, and the other finds out what that is like.</summary>
    public override void Ended(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other } || pair.Fact(Over).Length > 0 || ours.Dead == other.Dead) return;
        (Pawn left, Pawn dead) = ours.Dead ? (other, ours) : (ours, other);
        if (!left.IsColonist) return;
        Feels(left, Rules.lostThought, 0, dead);
        Tell("PhobosRadioFrenemy_Died".Translate(left.LabelShortCap.Named("OURS"), dead.LabelShort.Named("OTHER")).Resolve(), left, MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("radio.frenemy-over", left, "died")) Seen.Note("radio.frenemy-over", left, dead.LabelShort, "died");
    }

    public override string Doing(Map home)
    {
        int pairs = Correspondences.All.Count(pair => pair.def == Def && (RadioCarrier.HomeOf(pair.ours) == home || RadioCarrier.HomeOf(pair.other) == home));
        return pairs == 0 ? "PhobosRadioFrenemy_DoingNobody".Translate().Resolve() : "PhobosRadioFrenemy_Doing".Translate(pairs.Named("PAIRS")).Resolve();
    }

    // ---- Testing ----

    /// <summary>For testing: the next note is this one, and it is left now where the two are at one home.</summary>
    internal string NoteNow(PhobosCorrespondence pair, FrenemyNote note)
    {
        pair.SetFact(Next, note.ToString());
        Passes(pair);
        return pair.Fact(Next).Length == 0 ? pair.otherName + " and " + pair.ours?.LabelShort + ": " + note : "They are not together, or not free. It is the next one.";
    }
}

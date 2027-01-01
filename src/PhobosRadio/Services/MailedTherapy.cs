using Phobos.Framework.Identity;
using Phobos.Framework.WorldMap;
using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Incidents;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.Tapes;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>What a counsellor sent somebody that has not reached them yet: words to be read, or a tape to be heard. Saved.</summary>
public sealed class CareReply : IExposable
{
    public Pawn? patient;
    public string counsellorName = "?";
    /// <summary>The home it came to: a letter lies at a station there.</summary>
    public MapParent? home;
    /// <summary>Their voice or their video. Null for a letter, and once the tape is gone: the words are in the mail still.</summary>
    public PhobosTape? tape;
    public float quality;
    /// <summary>When it came, in game ticks.</summary>
    public int at;
    /// <summary>How many ticks of it have been read out to them: kept when whoever reads is called away.</summary>
    public float done;
    /// <summary>The letter it came as, by its number, for what came of it (Radio 0.270.0, MA11); nought for none.</summary>
    public int letter;
    /// <summary>The patient by number (Radio 0.636.0): what came for them waits while they have no body.</summary>
    int person = PersonTable.Nobody;

    internal int Person => Persons.NumberOf(patient, person);
    internal bool Gone => Persons.StateOf(Person, patient) == PersonState.Gone;

    internal void Follow(PersonMove move)
    {
        int number = Person;
        if (number >= 0 && number == move.Displaced) (person, patient) = (number, null);
        else if (number == move.Person) (person, patient) = (number, move.To);
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref patient, "PhobosReply_Patient", saveDestroyedThings: Persons.SavesDead(patient));
        Persons.LookNumber(ref person, patient, "PhobosReply_Person");
        Scribe_Values.Look(ref counsellorName, "PhobosReply_CounsellorName", "?");
        Scribe_References.Look(ref home, "PhobosReply_Home");
        if (Scribe.mode == LoadSaveMode.Saving && tape is { Destroyed: true }) tape = null;
        Scribe_References.Look(ref tape, "PhobosReply_Tape");
        Scribe_Values.Look(ref quality, "PhobosReply_Quality");
        Scribe_Values.Look(ref at, "PhobosReply_At");
        Scribe_Values.Look(ref done, "PhobosReply_Done");
        Scribe_Values.Look(ref letter, "PhobosReply_Letter");
    }
}

/// <summary>
/// Somebody's troubles by mail to a counsellor, and what comes back (Radio 0.222.0; docs/development/radio-care-mail.md, CL23 to CL27). One person answers for each town's faction, or the
/// best talker at another home, and it is the same one each time, so the two come to trust each other (<see cref="Correspondences"/>). They send the best their link carries in time: a
/// letter, their voice, or their voice and face. It does nothing as it comes: somebody has to read it or hear it through, and it is brought to whoever cannot come for it.
/// <para>
/// Cost: nothing with no reply waiting, but a count each thousand ticks. With some, a look at those few, and whoever looks for work in the game's patient, doctor and hauling work asks
/// about the same few. An answer costs two estimates of its way and one run of the grammar.
/// </para>
/// </summary>
public static class MailedTherapy
{
    public const int LookTicks = 1000;

    static List<CareReply> waiting = new();

    static int Now => Find.TickManager.TicksGame;

    public static IReadOnlyList<CareReply> Waiting => waiting;

    public static void Clear() => waiting = new List<CareReply>();

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) waiting.RemoveAll(static reply => Over(reply));
        Scribe_Collections.Look(ref waiting, "PhobosCareReplies", LookMode.Deep);
        waiting ??= new List<CareReply>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) waiting.RemoveAll(static reply => reply is not { Person: >= 0 });
    }

    /// <summary>Somebody lives in another body now: what was written to them, or is on its way about them, is for them there. A doctor's readings stay the body's.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (CareReply reply in waiting) reply.Follow(move);
        foreach (SatelliteMailItem item in SatelliteMail.Items)
        {
            if (item.def?.Worker is not SatelliteMailTherapy) continue;
            string place = "radio.therapy." + item.id;
            if (item.about is Pawn patient)
            {
                item.about = Persons.After(move, patient);
                if (item.about == null && move.Displaced != PersonTable.Nobody) Persons.KeepPlace(move.Displaced, place);
            }
            // An answer asked for before they lost their body is for them in the one they wake in.
            else if (Persons.TakePlace(move.Person, place)) item.about = move.To;
        }
    }

    static bool Over(CareReply reply) => reply.Gone || Now - reply.at > CareRulesDef.Current.replyWaitsDays * GenDate.TicksPerDay;

    // ---- Who writes ----

    /// <summary>Whether somebody has written already and has had no answer, or not heard it yet; or has no body of their own an answer could be held for.</summary>
    internal static bool Open(Pawn patient)
    {
        if (Persons.Home(patient) == null) return true;
        foreach (SatelliteMailItem item in SatelliteMail.Items)
            if (item.about is Pawn held && (held == patient || Persons.SettledOf(held) == Persons.Of(patient)) && item.def?.Worker is SatelliteMailTherapy) return true;
        return For(patient) != null;
    }

    /// <summary>Everybody at a home whose troubles could go: whoever has broken down first, then the unconscious, the low, and the rest.</summary>
    internal static List<SatelliteMailChoice> Patients(Map home) => home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.DevelopmentalStage.Baby() && pawn.needs?.mood != null && !Open(pawn))
        .Select(static pawn => (Pawn: pawn, State: CareLetters.StateOf(pawn))).OrderBy(static each => each.State).ThenBy(static each => each.Pawn.LabelShort)
        .Select(static each => new SatelliteMailChoice("PhobosRadioCare_Patient".Translate(each.Pawn.LabelShortCap.Named("PATIENT"), ("PhobosRadioCare_State" + each.State).Translate().Named("STATE")).Resolve(), each.Pawn)).ToList();

    /// <summary>Whoever at another home talks best, if they talk well enough to be of help; the one this patient has written to before, while they are there.</summary>
    internal static Pawn? CounsellorAt(Map there, Pawn? patient)
    {
        List<Pawn> able = there.mapPawns.FreeColonistsSpawned.Where(pawn => pawn != patient && RoadPost.Able(pawn) && RadioUsers.Talks(pawn) && SocialOf(pawn) >= CareRulesDef.Current.leastCounsellorSocial).ToList();
        return (patient == null ? null : able.FirstOrDefault(pawn => Correspondences.Between(CareDefOf.PhobosRadio_Counselling, patient, pawn) != null)) ?? able.OrderByDescending(SocialOf).FirstOrDefault();
    }

    internal static int SocialOf(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } social ? social.Level : 0;

    // ---- What they send ----

    internal static float SizeOf(TherapyForm form) => form switch
    {
        TherapyForm.Video => CareRulesDef.Current.videoKilobytes,
        TherapyForm.Voice => CareRulesDef.Current.voiceKilobytes,
        _ => CareRulesDef.Current.letterKilobytes,
    };

    /// <summary>The best a counsellor can send that will be there in time, within what the player allows.</summary>
    internal static TherapyForm FormFor(SatelliteMailItem item, Pawn patient, bool forBadDay)
    {
        // Another home of the colony's films only with a recorder that has its camera (Radio 0.223.0); a town is taken to have one.
        TherapyForm most = item.otherHome != null && !CompTapeRecorder.FilmsAt(item.FarMap) && RadioMod.Settings.mostTherapy > TherapyForm.Voice ? TherapyForm.Voice : RadioMod.Settings.mostTherapy;
        double? Hours(TherapyForm form) => most >= form && SatelliteMail.EstimateBack(item, SizeOf(form)) is { } ticks ? ticks / (double)GenDate.TicksPerHour : null;
        return forBadDay ? TherapyFormRule.Choose(most, TherapyForm.Voice, Hours(TherapyForm.Voice), Hours(TherapyForm.Video), false, null)
            : TherapyFormRule.Choose(most, TherapyForm.Letter, Hours(TherapyForm.Voice), Hours(TherapyForm.Video), MindCare.BrokenDown(patient), MindCare.HoursLeft(patient));
    }

    /// <summary>A counsellor's answer is here.</summary>
    internal static void Answered(SatelliteMailItem item, Map home, MapParent from, Pawn counsellor, CareWritten written, bool forBadDay)
    {
        if (item.about is not Pawn patient) return;
        TherapyForm form = written.Form;
        NamedArgument who = patient.LabelShortCap.Named("PATIENT"), by = counsellor.LabelShortCap.Named("COUNSELLOR");
        PhobosMessage message = Message(item, home, from, patient, form, counsellor.LabelShort);
        bool died = patient.Dead && !Persons.Outlives(patient);
        if (died || patient.Faction is not { IsPlayer: true })
        {
            message.words = (died ? "PhobosRadioCare_TooLate" : "PhobosRadioCare_Left").Translate(who).Resolve();
            PhobosMail.Deliver(message, loud: died);
            return;
        }
        PhobosCorrespondence? pair = Correspondences.Begin(CareDefOf.PhobosRadio_Counselling, patient, counsellor, keepOther: false);
        // Radio 0.273.0 (MA19): a city's counsellor is better, a village's worse.
        int skill = Mathf.Clamp(SocialOf(counsellor) + TownPost.SizeLevels(from), 0, SkillRecord.MaxLevel);
        float quality = TherapyRule.Quality(skill, pair?.trust ?? 0f);
        message.words = CareLetters.Write(new CareFacts(patient.LabelShort, counsellor.LabelShort, from.Label, written, pair?.Stage ?? 0, pair is { exchanges: > 0 }, skill, forBadDay));
        PhobosTape? tape = form == TherapyForm.Letter ? null : Tape(counsellor, patient, home, message.words, form == TherapyForm.Video, quality);
        CareReply? reply = forBadDay ? null : new CareReply { patient = patient, counsellorName = counsellor.LabelShortCap, home = home.Parent, tape = tape, quality = quality, at = Now };
        if (reply != null) waiting.Add(reply);
        if (pair != null)
        {
            Correspondences.Exchanged(pair);
            // Radio 0.271.0: for "Tell them how it went".
            MailAnswers.NotePair(message, pair);
        }

        message.note = (forBadDay ? "PhobosRadioCare_NoteBadDay" : "PhobosRadioCare_Note" + form).Translate(who, by).Resolve();
        // Radio 0.270.0 (MA11): how far the two trust each other stands under it as a result, no longer in the note.
        if (pair != null)
            message.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Trust, pair.Stage,
                "PhobosRadioCare_ResultTrust".Translate(who, by, pair.StageLabel.Named("STAGE"), pair.exchanges.Named("COUNT")).Resolve(), from));
        // Told at once only where somebody is in the worst of it; every other waits in the quiet folder.
        PhobosMail.Deliver(message, loud: !forBadDay && MindCare.BrokenDown(patient));
        if (reply != null) reply.letter = message.id;
        RadioLog.Add(RadioLogKind.Talk, "PhobosRadioCare_Log".Translate(who, by, from.LabelCap.Named("PLACE"), ("PhobosRadioCare_Form" + form).Translate().Named("FORM")).Resolve());
        if (Seen.Wants("radio.therapy-answer", patient, form.ToString()))
            Seen.Note("radio.therapy-answer", patient, counsellor.LabelShort + " at " + from.Label, form.ToString(), new[] { new KeyValuePair<string, double>("quality", quality), new KeyValuePair<string, double>("trust", pair?.trust ?? 0f) });
    }

    static PhobosMessage Message(SatelliteMailItem item, Map home, MapParent from, Pawn patient, TherapyForm form, string signed) =>
        new PhobosMessage(CareDefOf.PhobosRadio_CounsellorsAnswer, item.grade, ("PhobosRadioCare_Subject" + form).Translate(patient.LabelShortCap.Named("PATIENT")).Resolve(), "")
        {
            signed = signed, kilobytes = (float)(item.ReplyBits / 8000.0), marks = item.marks.ToList(), thing = patient.Dead ? null : patient,
        }.From(from).To(home.Parent);

    /// <summary>Whoever would have answered at another home has gone, or is in no state to: the mail says so, rather than nothing coming back.</summary>
    internal static void Unanswered(SatelliteMailItem item, Map home, MapParent from)
    {
        if (item.about is not Pawn { Dead: false } patient) return;
        PhobosMessage message = Message(item, home, from, patient, TherapyForm.Letter, from.LabelShort);
        message.words = "PhobosRadioCare_NobodyCould".Translate(patient.LabelShortCap.Named("PATIENT"), from.LabelCap.Named("PLACE")).Resolve();
        PhobosMail.Deliver(message);
    }

    /// <summary>Their voice or video becomes a tape, beside a station.</summary>
    static PhobosTape Tape(Pawn counsellor, Pawn patient, Map home, string words, bool pictures, float quality)
    {
        string title = "PhobosRadioCare_TapeTitle".Translate(counsellor.LabelShortCap.Named("COUNSELLOR"), patient.LabelShort.Named("PATIENT"), GenDate.DateShortStringAt(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(home.Tile)).Named("DATE")).Resolve();
        PhobosTape tape = PhobosTape.Make(CareDefOf.PhobosRadio_CounsellorsTape, "care|" + Persons.TextOf(counsellor) + "|" + Persons.TextOf(patient) + "|" + GenTicks.TicksAbs, counsellor, counsellor.LabelShortCap, patient,
            patient.LabelShortCap, title, words, pictures, quality);
        GenPlace.TryPlaceThing(tape, FactionDoctors.StationEnds(home).FirstOrDefault()?.End.Thing?.Position ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
        return tape;
    }

    // ---- How it reaches them ----

    /// <summary>The first reply that waits for this person, or null.</summary>
    public static CareReply? For(Pawn? patient)
    {
        foreach (CareReply reply in waiting)
            if (patient != null && reply.patient is { } held && Persons.SettledOf(held) == Persons.Of(patient)) return reply;
        return null;
    }

    /// <summary>Whether it has to be brought to them: they have broken down, lie unconscious, or are in bed for their health.</summary>
    public static bool MustBeBrought(Pawn patient) => MindCare.BrokenDown(patient) || patient.Downed || patient.InBed() && HealthAIUtility.ShouldSeekMedicalRest(patient);

    /// <summary>Where a reply's tape is, if it is at the patient's home and can be got at.</summary>
    static TapePlace? TapeOf(CareReply reply, Pawn patient) => TapeArchive.PlaceOf(reply.tape) is { At: { Spawned: true } at } place && at.Map == patient.Map ? place : null;

    /// <summary>The patient's own way to it: to the desk to read it, or to whatever plays their tape. Null where there is none now.</summary>
    internal static Job? OwnJob(Pawn patient, CareReply reply)
    {
        if (!TapePlaying.Able(patient) || patient.Drafted || patient.Map.dangerWatcher.DangerRating == StoryDanger.High) return null;
        if (reply.tape != null && TapeOf(reply, patient) is { } place)
            return TapePlaying.Plan(place, patient, ordered: false) is { Route: TapeRoute.GoesThemself } plan ? TapePlaying.JobFor(place, patient, plan) : null;
        return reply.home == patient.Map.Parent && RadioAdvice.NearestDesk(patient, RadioNet.For(patient.Map), forCall: false) is { } desk ? JobMaker.MakeJob(CareDefOf.PhobosRadio_ReadReply, desk) : null;
    }

    /// <summary>Whether somebody other than this one is bringing it already.</summary>
    internal static bool BeingBrought(Pawn patient, Pawn besides)
    {
        foreach (Pawn other in patient.Map.mapPawns.FreeColonistsSpawned)
            if (other != besides && other.CurJob is { } job && (job.def == CareDefOf.PhobosRadio_BringReply && job.targetB.Thing == patient || job.def == CareDefOf.PhobosRadio_PlayTape && job.targetC.Thing == patient)) return true;
        return false;
    }

    /// <summary>
    /// What somebody else would do to bring it: set the tape going, or read the words out to them. Friends may at once; anybody else once it has waited an hour. Nobody is sent near
    /// somebody violent, whom only a tape from a distance reaches.
    /// </summary>
    /// <param name="friendsOnly">Asked in work that is nobody's calling, so it is for friends.</param>
    internal static Job? BringJob(Pawn pawn, Pawn patient, bool friendsOnly, bool forced)
    {
        if (pawn == patient || For(patient) is not { } reply || !patient.Spawned || patient.Map != pawn.Map || !MustBeBrought(patient)) return null;
        if (!forced && (friendsOnly || Now - reply.at < GenDate.TicksPerHour) && !Frenemies.CaresFor(pawn, patient) || BeingBrought(patient, pawn)) return null;
        if (reply.tape != null && TapeOf(reply, patient) is { } place)
        {
            TapePlan plan = TapePlaying.Plan(place, patient, ordered: forced, by: pawn);
            if (plan.Route is TapeRoute.FetchedThenRadio or TapeRoute.Brought) return TapePlaying.JobFor(place, patient, plan);
            // One that needs nobody starts at the next look; one who has only just heard another waits. With nothing to play it on, the words are read out instead.
            if (!plan.NoWay) return null;
        }
        else if (reply.home != patient.Map.Parent) return null;
        if (MindCare.Violent(patient) || !RadioUsers.Talks(pawn) || !pawn.CanReach(patient, PathEndMode.Touch, Danger.Some)) return null;
        return RadioAdvice.NearestDesk(pawn, RadioNet.For(pawn.Map), forCall: false) is { } desk ? JobMaker.MakeJob(CareDefOf.PhobosRadio_BringReply, desk, patient) : null;
    }

    /// <summary>The look every thousand ticks: what is over goes, and a tape that can reach its patient with nobody's help starts. How many were looked at.</summary>
    internal static int Look()
    {
        int looked = waiting.Count;
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            CareReply reply = waiting[i];
            if (Over(reply))
            {
                waiting.RemoveAt(i);
                continue;
            }
            // Burnt, or sold: their words are in the mail still, and can be read out.
            if (reply.tape is { Destroyed: true }) reply.tape = null;
            if (reply is { tape: not null, patient: { Spawned: true } patient } && MustBeBrought(patient) && TapeOf(reply, patient) is { } place
                && TapePlaying.Plan(place, patient, ordered: false).Route is TapeRoute.PlayerInRoom or TapeRoute.OwnRadio) TapePlaying.Start(place, patient, ordered: false);
        }
        return looked;
    }

    // ---- What it does ----

    /// <summary>The words have been read through, by the patient or out to them.</summary>
    /// <param name="patient">Who took them in, in the body they are awake in.</param>
    internal static void Read(CareReply reply, Pawn patient, Pawn? reader)
    {
        waiting.Remove(reply);
        if (patient.Dead) return;
        Reached(patient, reply.counsellorName, reply.quality, 1f, 1f, again: false, violent: false, reader == null ? "read" : "read out", reply.letter);
        if (reader != null && Seen.Wants("radio.therapy-brought", patient)) Seen.Note("radio.therapy-brought", patient, reader.LabelShort);
    }

    /// <summary>A tape has been heard through: whoever waited for it waits no more.</summary>
    internal static void Heard(PhobosTape tape, Pawn patient, TapeHearing hearing)
    {
        int letter = waiting.Find(IsThis)?.letter ?? 0;
        waiting.RemoveAll(IsThis);
        Reached(patient, tape.SpeakerName, tape.Strength, hearing.Kind, hearing.Worth, hearing.HeardBefore, hearing.Violent, hearing.Violent ? "from a distance" : "heard", letter);

        // A reply is held for the body they live in; they may have heard it in another.
        bool IsThis(CareReply reply) => reply.patient is { } held && Persons.SettledOf(held) == Persons.Of(patient) && reply.tape?.Key == tape.Key;
    }

    /// <summary>What a counsellor's words do once they have reached somebody: they lift them for some days, shorten a harmless coma, and now and then are the ones that were needed.</summary>
    /// <param name="letter">The letter it came as, by its number: what it did is added under it (Radio 0.270.0, MA11 and MA12). Nought for none.</param>
    static void Reached(Pawn patient, string counsellor, float quality, float kind, float worth, bool again, bool violent, string how, int letter = 0)
    {
        NamedArgument who = patient.LabelShortCap.Named("PATIENT"), by = counsellor.Named("COUNSELLOR");
        bool broken = MindCare.BrokenDown(patient);
        Thought_Memory? worst = !broken && MindCare.Low(patient) ? MindCare.WorstMemory(patient) : null;
        float mood = TherapyRule.Mood(quality, kind, worth);
        MindCare.Lift(patient, CareDefOf.PhobosRadio_Counselled, null, mood);
        float hours = MindCare.Shorten(patient, TherapyRule.Coma(quality, kind, worth));
        PhobosMessage? came = letter > 0 ? PhobosMail.WithId(letter) : null;
        if (came != null)
        {
            PhobosMail.AddResult(came, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, Mathf.Round(mood), patient.LabelShortCap, patient.MapHeld?.Parent, 1, CareDefOf.PhobosRadio_Counselled.durationDays));
            if (hours >= 1f)
                PhobosMail.AddResult(came, new MailResult(RadioResultDefOf.PhobosRadioResult_Care, hours, "PhobosRadioCare_ResultComa".Translate(who, Mathf.RoundToInt(hours).Named("HOURS")).Resolve(), patient.MapHeld?.Parent));
        }
        if (Seen.Wants("radio.therapy-reached", patient, how)) Seen.Note("radio.therapy-reached", patient, counsellor, how, new[] { new KeyValuePair<string, double>("mood", mood), new KeyValuePair<string, double>("hoursOffComa", hours) });
        // Test row 1861: the mood they have of it now, read back from them, by how the words reached them (a video with its picture counts for more than a voice).
        string way = kind > 1.5f ? "seen" : kind > 1f ? "heard" : "read";
        if (Seen.Wants("radio.therapy-mood", patient, way) && Counselled(patient) is { } felt)
            Seen.Note("radio.therapy-mood", patient, counsellor + ", " + how, way, new[] { new KeyValuePair<string, double>("mood", felt.MoodOffset()), new KeyValuePair<string, double>("quality", quality) });
        if (broken || worst != null)
        {
            // One roll decides. The storyteller's kindness counts as spent only where it made the difference.
            float own = TherapyRule.Breakthrough(quality, kind, worth, 0f, again, violent), roll = Rand.Value;
            bool through = roll < own;
            if (!through && !again && roll < TherapyRule.Breakthrough(quality, kind, worth, StoryKindness.Share(), again, violent))
            {
                through = true;
                StoryKindness.Note();
            }
            if (through)
            {
                string memory = worst?.LabelCap ?? "";
                if (broken) MindCare.End(patient);
                else patient.needs.mood.thoughts.memories.RemoveMemory(worst);
                string text = (broken ? "PhobosRadioCare_ThroughBroken" : "PhobosRadioCare_ThroughLow").Translate(who, by, memory.Named("MEMORY")).Resolve();
                Find.LetterStack.ReceiveLetter("PhobosRadioCare_ThroughLabel".Translate(who), text, LetterDefOf.PositiveEvent, patient);
                if (came != null) PhobosMail.AddResult(came, new MailResult(RadioResultDefOf.PhobosRadioResult_Care, 1f, "PhobosRadioCare_ResultThrough".Translate(who, by).Resolve(), patient.MapHeld?.Parent));
                RadioLog.Add(RadioLogKind.Talk, text);
                string variant = broken ? "breakdown" : "low";
                if (Seen.Wants("radio.therapy-breakthrough", patient, variant)) Seen.Note("radio.therapy-breakthrough", patient, counsellor, variant, new[] { new KeyValuePair<string, double>("ownChance", own) });
                return;
            }
        }
        Messages.Message((hours > 0.1f ? "PhobosRadioCare_HelpedComa".Translate(who, by, hours.ToString("0.#").Named("HOURS")) : "PhobosRadioCare_Helped".Translate(who, by, Mathf.RoundToInt(mood).Named("MOOD"))).Resolve(),
            patient, MessageTypeDefOf.PositiveEvent, historical: false);
    }

    // ---- Testing ----

    /// <summary>For testing: a counsellor's answer for somebody in this form, as if it had just come from the nearest town that would give one. Why there was none, or null.</summary>
    internal static string? AnswerNow(Pawn patient, TherapyForm form, bool forBadDay)
    {
        Map home = patient.Map;
        Settlement? town = Find.WorldObjects.Settlements.Where(each => each.Faction is { IsPlayer: false } faction && FactionDoctors.Talks(faction) && FactionDoctors.LevelOf(faction) > 0)
            .OrderBy(each => WorldPlaces.TilesApart(home.Tile, each.Tile)).FirstOrDefault();
        if (town == null || FactionDoctors.CounsellorOf(town.Faction) is not { } counsellor) return "No town that is not hostile has radio.";
        long now = Find.TickManager.TicksAbs;
        var item = new SatelliteMailItem
        {
            def = CareDefOf.PhobosRadio_Therapy, home = home.Parent, town = town, townName = town.Label, about = patient, replyKilobytes = SizeOf(form),
            marks = MailRoutes.Straight(town, home.Parent, RadioMailDefOf.PhobosRadio_ByHF, now - 6 * GenDate.TicksPerHour, now),
        };
        Answered(item, home, town, counsellor, CareWritten.Now(patient) with { Form = form }, forBadDay);
        return null;
    }

    static Thought_Memory? Counselled(Pawn who) => who.needs?.mood?.thoughts?.memories?.GetFirstMemoryOfDef(CareDefOf.PhobosRadio_Counselled);
}

/// <summary>What a kind of mail to a counsellor asks for.</summary>
public class TherapyMailExtension : DefModExtension
{
    /// <summary>A tape for a bad day, to be kept until it is wanted, in place of an answer for now.</summary>
    public bool forBadDay;
}

/// <summary>
/// Somebody's troubles to a counsellor, at a town or at another home. It is not among the few pieces a home may have under way: each person has at most one, and that is its limit.
/// </summary>
public sealed class SatelliteMailTherapy : SatelliteMailWorker
{
    bool ForBadDay => Def.GetModExtension<TherapyMailExtension>() is { forBadDay: true };

    public override bool ChoiceStays => true;
    public override List<SatelliteMailChoice> Choices(Map home) => MailedTherapy.Patients(home);
    public override string NothingToSend => "PhobosRadioCare_NobodyToWrite".Translate().Resolve();

    public override string? Refusal(Map home, MapParent far)
    {
        if (base.Refusal(home, far) is { } none) return none;
        if (far is Settlement { Faction: { IsPlayer: false } faction })
            return MailedHelpTerms.Refusal(faction) ?? (FactionDoctors.LevelOf(faction) > 0 ? null : "PhobosRadioCare_NoCounsellor".Translate(far.LabelCap.Named("PLACE")).Resolve());
        return MailedTherapy.CounsellorAt(far.Map, null) != null ? null : "PhobosRadioCare_NobodyTalksWell".Translate(far.LabelCap.Named("PLACE"), CareRulesDef.Current.leastCounsellorSocial.Named("LEVEL")).Resolve();
    }

    public override void Sent(SatelliteMailItem item, Map home, Settlement town)
    {
        MailedHelpTerms.Charge(item, town);
        Begin(item);
    }

    public override void SentHome(SatelliteMailItem item, Map home, Map there) => Begin(item);

    /// <summary>What is written is how it is with them now; a breakdown is answered before the rest.</summary>
    static void Begin(SatelliteMailItem item)
    {
        if (item.about is not Pawn patient) return;
        // A tape asked for ahead of time is no letter about how it is with them now.
        if (item.def?.GetModExtension<TherapyMailExtension>() is not { forBadDay: true }) CareWriters.Wrote(patient, itsReadings: false);
        // It is with them as it is in the body they are awake in.
        Pawn awake = Persons.AwakeBody(patient) ?? patient;
        item.data = CareWritten.Now(awake).ToString();
        if (MindCare.BrokenDown(awake)) item.answerTicks = Math.Min(item.answerTicks, CareRulesDef.Current.crisisAnswerHours.RandomInRange * GenDate.TicksPerHour);
    }

    public override void Written(SatelliteMailItem item)
    {
        if (item.about is not Pawn patient) return;
        TherapyForm form = MailedTherapy.FormFor(item, Persons.AwakeBody(patient) ?? patient, ForBadDay);
        item.data = (CareWritten.Parse(item.data) with { Form = form }).ToString();
        SatelliteMail.SizeAnswer(item, MailedTherapy.SizeOf(form));
    }

    public override void Answered(SatelliteMailItem item, Map home, Settlement town)
    {
        if (town.Faction is { } faction && FactionDoctors.CounsellorOf(faction) is { } counsellor) MailedTherapy.Answered(item, home, town, counsellor, CareWritten.Parse(item.data), ForBadDay);
    }

    public override void AnsweredHome(SatelliteMailItem item, Map home, Map there)
    {
        if (MailedTherapy.CounsellorAt(there, item.about as Pawn) is { } counsellor) MailedTherapy.Answered(item, home, there.Parent, counsellor, CareWritten.Parse(item.data), ForBadDay);
        else MailedTherapy.Unanswered(item, home, there.Parent);
    }
}

/// <summary>A counsellor's voice or video, for one patient: what is kept as its strength is how good they are to them.</summary>
public sealed class CounsellorsTape : PhobosTapeWorker
{
    public override string? Refusal(PhobosTape tape, Pawn listener) => tape.IsFor(listener) ? null : "PhobosRadioTapes_NotForThem".Translate(tape.ListenerName.Named("LISTENER")).Resolve();

    public override void Played(PhobosTape tape, Pawn listener, TapeHearing hearing)
    {
        if (!HomeTape.PlayedDead(tape, listener)) MailedTherapy.Heard(tape, listener, hearing);
    }
}

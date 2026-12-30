using System.Collections.Generic;
using System.Linq;

using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.Tapes;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.Grammar;

namespace Phobos.Radio.Work;

/// <summary>
/// Recording a tape for somebody (Radio 0.221.0; docs/development/radio-care-mail.md, CL18): an hour on a calm day, said into the microphone for one person. The work keeps if the
/// speaker is called away, as a recorded lesson's does.
/// </summary>
public class JobDriver_PhobosRecordTape : JobDriver_PhobosLongDeskWork
{
    Pawn? Listener => job.GetTarget(TargetIndex.B).Pawn;

    protected override string Key => "tape|" + Persons.TextOf(pawn) + "|" + (Listener is { } listener ? Persons.TextOf(listener) : "?");
    protected override float Hours => CareRulesDef.Current.recordHours;
    /// <summary>The same two may make another later.</summary>
    protected override bool Once => false;
    /// <summary>Whether it was taken up in their own time, as recreation (Radio 0.224.0). What was begun one way can be finished the other.</summary>
    bool AtLeisure => job.def.joyKind != null;

    protected override void Worked(int delta)
    {
        // Full of recreation or not, they finish what they have to say, while their own time lasts.
        if (AtLeisure) JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);
    }

    public override string GetReport() => "PhobosRadioTapes_RecordReport".Translate((Listener?.LabelShort ?? "?").Named("LISTENER")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Listener is not { Dead: false } || !RadioFlare.Works(Desk) || !RadioUsers.Talks(pawn));
        yield return GoToDesk();
        yield return WorkAtIt("PhobosRadio_RecordTape");
    }

    protected override void Finish()
    {
        PhobosTape tape = RecordTapeMenu.Make(pawn, Listener!, Desk.Map, CompTapeRecorder.Films(Desk));
        Place(tape);
        TapePlaying.Recorded(pawn, Listener!);
        Messages.Message("PhobosRadioTapes_Recorded".Translate(pawn.LabelShortCap.Named("SPEAKER"), Listener!.LabelShort.Named("LISTENER")).Resolve(), tape, MessageTypeDefOf.TaskCompletion, historical: false);
        if (AtLeisure && Seen.Wants("radio.tape-at-leisure", pawn)) Seen.Note("radio.tape-at-leisure", pawn, tape.Title);
        string form = tape.Pictures ? "pictures" : "voice";
        if (Seen.Wants("radio.tape-recorded", pawn, form)) Seen.Note("radio.tape-recorded", pawn, tape.Title, form, new[] { new KeyValuePair<string, double>("strength", tape.Strength) });
    }
}

/// <summary>
/// Recording a tape in one's own time (Radio 0.224.0; docs/development/radio-care-mail.md, CL34): for a partner, one of the family or a friend at this home who has no fresh tape from
/// anybody, on a calm day. Their dearest first.
/// <para>Cost: asked only when somebody with time off looks for something to do. Then a look at who is here, and where somebody is dear to them, at the tapes there are.</para>
/// </summary>
public class JoyGiver_PhobosRecordTape : JoyGiver
{
    public override Job? TryGiveJob(Pawn pawn)
    {
        if (!pawn.Spawned || !pawn.IsColonist || pawn.Map is not { IsPlayerHome: true } map || pawn.DevelopmentalStage.Baby() || !CareWriters.May(pawn) || !RadioUsers.Talks(pawn) || RecordTapeMenu.NotCalm(pawn) != null) return null;
        Pawn? best = null;
        (LetterKin, int) most = default;
        HashSet<Pawn>? provided = null;
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
        {
            if (other == pawn || other.DevelopmentalStage.Baby() || !CareWriters.May(other)) continue;
            LetterKin kin = RoadLetters.Kin(pawn, other);
            if (kin == LetterKin.None) continue;
            if ((provided ??= TapePlaying.Provided()).Contains(other) || RecordTapeMenu.Refusal(pawn, other) != null) continue;
            (LetterKin, int) worth = (kin, other.relations.OpinionOf(pawn));
            if (best == null || worth.CompareTo(most) > 0) (best, most) = (other, worth);
        }
        return best != null && RecordTapeMenu.NearestRecorder(pawn) is { } desk ? JobMaker.MakeJob(def.jobDef, desk, best) : null;
    }
}

/// <summary>A station's right-click option to record a tape for somebody, with everybody it could be for; and the making of one.</summary>
public static class RecordTapeMenu
{
    public static IEnumerable<FloatMenuOption> For(Thing desk, Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || desk.Map != pawn.Map || desk.TryGetComp<CompPhobosTapePlayer>() is not { Props.records: true } || !RadioFlare.Works(desk) || pawn.DevelopmentalStage.Baby()) yield break;
        string label = "PhobosRadioTapes_MenuRecord".Translate().Resolve();
        string? why = !RadioUsers.Talks(pawn) ? "PhobosRadioTapes_CannotTalk".Translate(pawn.LabelShortCap.Named("SPEAKER")).Resolve()
            : !pawn.CanReach(desk, PathEndMode.Touch, Danger.Some) ? "NoPath".Translate().CapitalizeFirst().Resolve()
            : !DeskSeats.CanSit(pawn, desk) ? "PhobosRadioHomes_NoSeat".Translate().Resolve()
            : NotCalm(pawn);
        yield return why != null ? new FloatMenuOption(label + ": " + why, null) : new FloatMenuOption(label, () =>
        {
            List<FloatMenuOption> options = People(pawn).Select(listener => Refusal(pawn, listener) is { } no ? new FloatMenuOption(listener.LabelShortCap + ": " + no, null)
                : new FloatMenuOption(listener.LabelShortCap, () => pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(CareDefOf.PhobosRadio_RecordTape, desk, listener), JobTag.Misc))).ToList();
            if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioTapes_NobodyToRecordFor".Translate(), null));
            Find.WindowStack.Add(new FloatMenu(options));
        });
    }

    /// <summary>The nearest thing a tape can be recorded at that somebody can get to and sit at, or null.</summary>
    internal static Thing? NearestRecorder(Pawn speaker) => TapePlayers.On(speaker.Map).Where(static player => player.Props.records && player.parent.Faction is { IsPlayer: true } && TapePlaying.Goes(player.parent))
        .Select(static player => (Thing)player.parent).OrderBy(thing => thing.Position.DistanceToSquared(speaker.Position))
        .FirstOrDefault(thing => !thing.IsForbidden(speaker) && speaker.CanReach(thing, PathEndMode.Touch, Danger.None) && DeskSeats.CanSit(speaker, thing));

    /// <summary>Why this is no day to record anything, or null: danger about, or a speaker who is low themself.</summary>
    internal static string? NotCalm(Pawn speaker) => speaker.Map.dangerWatcher.DangerRating != StoryDanger.None ? "PhobosRadioTapes_DangerAbout".Translate().Resolve()
        : speaker.needs?.mood is { } mood && mood.CurLevel < speaker.mindState.mentalBreaker.BreakThresholdMinor ? "PhobosRadioTapes_SpeakerLow".Translate(speaker.LabelShortCap.Named("SPEAKER")).Resolve() : null;

    /// <summary>Everybody of the colony's a tape could be for, wherever they are: those who think most of the speaker first.</summary>
    internal static IEnumerable<Pawn> People(Pawn speaker) => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists
        .Where(other => other != speaker && !other.DevelopmentalStage.Baby() && other.relations != null).OrderByDescending(other => other.relations.OpinionOf(speaker));

    /// <summary>Why this one cannot be recorded for that one now, or null.</summary>
    internal static string? Refusal(Pawn speaker, Pawn listener) =>
        listener.relations.OpinionOf(speaker) <= 0 ? "PhobosRadioTapes_WouldMeanNothing".Translate(speaker.LabelShort.Named("SPEAKER")).Resolve()
        : TapePlaying.RecordWait(speaker, listener) is > 0 and var wait ? "PhobosRadioTapes_RecordTooSoon".Translate(wait.ToStringTicksToPeriod().Named("TIME")).Resolve() : null;

    /// <summary>The tape one colonist makes for another. What is kept as its strength is how well they speak: what the listener thinks of them is asked when it is played.</summary>
    internal static PhobosTape Make(Pawn speaker, Pawn listener, Map home, bool pictures)
    {
        float speaks = (speaker.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } social ? social.Level : 0) / 20f;
        string title = "PhobosRadioTapes_Title".Translate(speaker.LabelShortCap.Named("SPEAKER"), listener.LabelShort.Named("LISTENER"), GenDate.DateShortStringAt(GenTicks.TicksAbs, Find.WorldGrid.LongLatOf(home.Tile)).Named("DATE")).Resolve();
        return PhobosTape.Make(CareDefOf.PhobosRadio_TapeFromHome, "home|" + Persons.TextOf(speaker) + "|" + Persons.TextOf(listener) + "|" + GenTicks.TicksAbs, speaker, speaker.LabelShortCap, listener, listener.LabelShortCap,
            title, Words(speaker, listener, home), pictures, speaks);
    }

    /// <summary>What is said on it, put together once from the lines in XML.</summary>
    static string Words(Pawn speaker, Pawn listener, Map home)
    {
        GrammarRequest request = default;
        request.Includes.Add(CareDefOf.PhobosRadio_TapeWords);
        request.Rules.Add(new Rule_String("speaker", speaker.LabelShortCap));
        request.Rules.Add(new Rule_String("listener", listener.LabelShortCap));
        request.Rules.Add(new Rule_String("home", home.Parent.Label));
        request.Rules.Add(new Rule_String("weather", home.weatherManager.curWeather.label));
        request.Constants["kin"] = RoadLetters.Kin(speaker, listener) switch { LetterKin.Partner => "partner", LetterKin.Family => "family", LetterKin.Friend => "friend", _ => "all" };
        request.Constants["skilled"] = speaker.skills?.GetSkill(SkillDefOf.Social) is { Level: >= 8 } ? "true" : "false";
        return GrammarResolver.Resolve("r_tape", request, "PhobosRadio tape").Trim();
    }
}

/// <summary>
/// Playing a tape that somebody has to go for (docs/development/radio-care-mail.md, CL28): the listener fetches it and hears it through at the desk, or somebody else takes it to what
/// will play it and sets it going. The job's first target is where the tape is kept, its second what plays it, its third the listener, and the tape is in the first's queue.
/// </summary>
public class JobDriver_PhobosPlayTape : JobDriver_PhobosAtDesk
{
    const int PickTicks = 90, SetGoingTicks = 150;

    PhobosTape? Tape => job.targetQueueA is { Count: > 0 } queue ? queue[0].Thing as PhobosTape : null;
    Pawn? Listener => job.GetTarget(TargetIndex.C).Pawn;

    protected override TargetIndex DeskIndex => TargetIndex.B;

    public override string GetReport() => (Listener == pawn ? "PhobosRadioTapes_ListenReport" : "PhobosRadioTapes_PlayReport").Translate((Listener?.LabelShort ?? "?").Named("LISTENER"), (Tape?.SpeakerName ?? "?").Named("SPEAKER")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Tape is not { Destroyed: false } || Listener is not { Dead: false, Spawned: true } || !RadioFlare.Works(Desk));
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_General.WaitWith(TargetIndex.A, PickTicks, useProgressBar: true);
        yield return GoToDesk(forbiddenFails: true);
        bool own = Listener == pawn;
        Toil play = Seated("PhobosRadio_PlayTape");
        play.defaultCompleteMode = ToilCompleteMode.Delay;
        play.defaultDuration = own ? Mathf.Max(1, (int)(CareRulesDef.Current.playHours * GenDate.TicksPerHour)) : SetGoingTicks;
        play.WithProgressBarToilDelay(TargetIndex.B);
        yield return play;
        yield return Toils_General.Do(() =>
        {
            if (own) TapePlaying.Heard(Tape!, pawn, Desk.GetRoom(), ordered: job.playerForced);
            // In the listener's own room it plays to the room, else over the radio they wear.
            else TapePlaying.Begin(Tape!, Listener!, Desk, overRadio: !TapePlaying.InRoom(Desk, Listener!.GetRoom()), ordered: job.playerForced);
        });
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Work;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Work;

/// <summary>
/// Hours of work at a station's desk that keep (Radio 0.153.0): called away, a colonist leaves it as it is, and picking it up again goes on from there
/// (<see cref="DeskWork"/>).
/// </summary>
public abstract class JobDriver_PhobosLongDeskWork : JobDriver_PhobosAtDesk
{
    protected abstract string Key { get; }
    protected abstract float Hours { get; }
    protected abstract void Finish();
    /// <summary>Whether it is made once and never again; otherwise it can be begun afresh.</summary>
    protected virtual bool Once => true;
    /// <summary>What else a tick of it does: for one done as recreation (Radio 0.224.0), the recreation it gives.</summary>
    protected virtual void Worked(int delta) { }

    float Ticks => Math.Max(1f, Hours * GenDate.TicksPerHour);

    protected Toil WorkAtIt(string name)
    {
        Toil toil = Seated(name, tick: delta =>
        {
            if (DeskWork.Work(Key, delta) < Ticks)
            {
                Worked(delta);
                return;
            }
            DeskWork.Finished(Key, Once);
            Finish();
            EndJobWith(JobCondition.Succeeded);
        });
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.WithProgressBar(TargetIndex.A, () => DeskWork.Done(Key) / Ticks, alwaysShow: true);
        return toil;
    }

    protected void Place(Thing made) => GenPlace.TryPlaceThing(made, Desk.Position, Desk.Map, ThingPlaceMode.Near);
}

/// <summary>Recording a lesson: what the colonist knows of one skill, said into the microphone, with the notes to go with it.</summary>
public class JobDriver_PhobosRecordLesson : JobDriver_PhobosLongDeskWork
{
    internal static SkillDef? Pending;

    SkillDef? skill;
    string key = "";

    protected override string Key => key;
    protected override float Hours => RadioRulesDef.Current.lessonRecordHours;

    public override void Notify_Starting()
    {
        base.Notify_Starting();
        if (Pending == null) return;
        skill = Pending;
        // The level it was begun at is the lesson's, even if the teacher learns while they teach.
        key = DeskWork.LessonKey(pawn, Pending);
        Pending = null;
    }

    public override string GetReport() => "PhobosRadioHomes_RecordReport".Translate((skill?.label ?? "?").Named("SKILL")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => skill == null || !RadioFlare.Works(Desk));
        yield return GoToDesk();
        yield return WorkAtIt("PhobosRadio_RecordLesson");
    }

    protected override void Finish()
    {
        RecordedLesson lesson = RecordedLesson.By(pawn, skill!);
        Place(lesson);
        Messages.Message("PhobosRadioHomes_Recorded".Translate(pawn.LabelShort.Named("PAWN"), lesson.Title.Named("LESSON")), lesson, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.lesson-recorded", pawn)) Seen.Note("radio.lesson-recorded", pawn, lesson.Title, null, new[] { new KeyValuePair<string, double>("upTo", lesson.UpTo) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref skill, "PhobosRadio_LessonSkill");
        Scribe_Values.Look(ref key, "PhobosRadio_LessonKey", "");
    }
}

/// <summary>Drawing a masterwork up: a look at the piece with a rule in hand, then the drawings at the desk.</summary>
public class JobDriver_PhobosDrawMasterwork : JobDriver_PhobosLongDeskWork
{
    const int MeasureTicks = 600;

    Thing Piece => job.targetB.Thing.GetInnerIfMinified();

    protected override string Key => DeskWork.DrawingsKey(Piece);
    protected override float Hours => RadioRulesDef.Current.drawingsHours;

    public override string GetReport() => "PhobosRadioHomes_DrawReport".Translate((Piece?.LabelNoCount ?? "?").Named("PIECE")).Resolve();

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => !RadioFlare.Works(Desk));
        this.FailOnDestroyedOrNull(TargetIndex.B);
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.Touch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        Toil measure = Toils_General.WaitWith(TargetIndex.B, MeasureTicks, useProgressBar: true);
        measure.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return measure;
        yield return GoToDesk();
        yield return WorkAtIt("PhobosRadio_DrawMasterwork");
    }

    protected override void Finish()
    {
        WorkedDrawings drawings = WorkedDrawings.Of(Piece, pawn);
        Place(drawings);
        Messages.Message("PhobosRadioHomes_Drawn".Translate(pawn.LabelShort.Named("PAWN"), drawings.LabelNoCount.Named("DRAWINGS")), drawings, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.drawings-made", pawn)) Seen.Note("radio.drawings-made", pawn, drawings.LabelNoCount);
    }
}

/// <summary>A station's right-click options for a colonist: record a lesson, or draw a masterwork up. Each opens its own list.</summary>
public static class HomeDataMenu
{
    public static IEnumerable<FloatMenuOption> For(CompRadio station, Pawn pawn)
    {
        Thing desk = station.parent;
        if (!pawn.IsColonistPlayerControlled || desk.Map != pawn.Map || !station.Props.isStation || !RadioFlare.Works(desk) || pawn.skills == null) yield break;
        bool teaches = DeskWork.Lessons(pawn).Count > 0, draws = DeskWork.CanDraw(pawn);
        if (!teaches && !draws) yield break;
        string? why = !pawn.CanReach(desk, PathEndMode.Touch, Danger.Some) ? "NoPath".Translate().CapitalizeFirst().Resolve() : !DeskSeats.CanSit(pawn, desk) ? "PhobosRadioHomes_NoSeat".Translate().Resolve() : null;
        if (teaches) yield return Opens("PhobosRadioHomes_MenuLesson", why, () => DeskWork.Lessons(pawn), "", piece => Record(pawn, desk, piece.Skill!));
        if (draws) yield return Opens("PhobosRadioHomes_MenuDraw", why, () => DeskWork.Masterworks(pawn), "PhobosRadioHomes_NoMasterwork", piece => Draw(pawn, desk, piece.Piece!));
    }

    static FloatMenuOption Opens(string key, string? why, Func<List<DeskPiece>> pieces, string noneKey, Action<DeskPiece> start)
    {
        string label = key.Translate().Resolve();
        if (why != null) return new FloatMenuOption(label + ": " + why, null);
        return new FloatMenuOption(label, () =>
        {
            List<FloatMenuOption> options = pieces().Select(piece => piece.Refusal != null ? new FloatMenuOption(piece.Label + ": " + piece.Refusal, null)
                : new FloatMenuOption(piece.Label, () => start(piece))).ToList();
            if (options.Count == 0) options.Add(new FloatMenuOption(noneKey.Translate().Resolve(), null));
            Find.WindowStack.Add(new FloatMenu(options));
        });
    }

    static void Record(Pawn pawn, Thing desk, SkillDef skill)
    {
        JobDriver_PhobosRecordLesson.Pending = skill;
        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(HomeDataDefOf.PhobosRadio_RecordLesson, desk), JobTag.Misc);
        JobDriver_PhobosRecordLesson.Pending = null;
    }

    static void Draw(Pawn pawn, Thing desk, Thing piece) =>
        pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(HomeDataDefOf.PhobosRadio_DrawMasterwork, desk, piece), JobTag.Misc);
}

/// <summary>Printing what came as data from another home: Radio watch work, with the paper's materials fetched first.</summary>
public class WorkGiver_PhobosPrintHomeData : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => HomePrinting.All.Count == 0 || HomePrinting.Next(pawn.Map) == null;

    /// <summary>The nearest station's desk, and (Radio 0.429.0; the computers kit's "Read anywhere") every working computer on the home's store's network
    /// while something on the store waits.</summary>
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        if (RadioAdvice.NearestDesk(pawn, RadioNet.For(pawn.Map)) is { } desk) yield return desk;
        if (HomePrinting.Next(pawn.Map, onStoreOnly: true) == null) yield break;
        foreach (Thing computer in StoreComputers.Reaching(pawn.Map)) yield return computer;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (t.IsForbidden(pawn) || StoreComputers.Is(t) && !StoreComputers.Works(t)) return false;
        if (!DeskSeats.CanSit(pawn, t) || HomePrinting.NextAt(t)?.def is not { } def) return false;
        if (HomePrinting.Material(pawn, def) != null) return true;
        JobFailReason.Is("PhobosRadioHomes_NoPaper".Translate(HomePrinting.CostText(def).Named("COST")));
        return false;
    }

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (HomePrinting.NextAt(t)?.def is not { } def || HomePrinting.Material(pawn, def) is not { } material) return null;
        Job job = JobMaker.MakeJob(HomeDataDefOf.PhobosRadio_PrintHomeData, t, material.Stack);
        job.count = material.Count;
        return job;
    }
}

public class JobDriver_PhobosPrintHomeData : JobDriver_PhobosAtDesk
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        base.TryMakePreToilReservations(errorOnFailed) && pawn.Reserve(job.targetB, job, 1, job.count, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Radio 0.429.0: at a computer, the copy must be on the store and the computer reach it.
        this.FailOn(() => HomePrinting.NextAt(Desk) == null || (StoreComputers.Is(Desk) ? !StoreComputers.Works(Desk) : !RadioFlare.Works(Desk)));
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(TargetIndex.B);
        yield return Toils_Haul.StartCarryThing(TargetIndex.B);
        yield return GoToDesk(forbiddenFails: true);
        Toil print = Seated("PhobosRadio_PrintHomeData");
        print.defaultCompleteMode = ToilCompleteMode.Delay;
        print.defaultDuration = (int)(RadioRulesDef.Current.dataPrintHours * GenDate.TicksPerHour);
        print.WithProgressBarToilDelay(TargetIndex.A);
        yield return print;
        yield return Toils_General.Do(() => HomePrinting.Printed(pawn, Desk));
    }
}

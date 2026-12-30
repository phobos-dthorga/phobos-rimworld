using Phobos.Framework.Identity;
using Phobos.Framework.Items;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A lesson a skilled colonist recorded at a radio station (Radio 0.153.0; docs/development/radio-data-links.md): the tape and the notes that go with it, kept
/// and read as a book. It teaches one skill, up to a level below what its teacher had, and has only so much in it for each person.
/// </summary>
public class RecordedLesson : Book, IPhobosStudyWork, IPhobosStudyProgress
{
    SkillDef? skill;
    string teacher = "?", teacherId = "";
    int level;

    public SkillDef? Skill => skill;
    public string TeacherId => teacherId;
    /// <summary>The level it teaches up to.</summary>
    public int UpTo => level - 1;
    /// <summary>What tells one lesson from another: copies of the same one teach nobody twice.</summary>
    public string Key => KeyOf(teacherId, skill, level);

    public static string KeyOf(string teacherId, SkillDef? skill, int level) => "lesson|" + teacherId + "|" + skill?.defName + "|" + level;

    public static RecordedLesson By(Pawn teacher, SkillDef skill) =>
        Make(skill, teacher.LabelShort, Persons.TextOf(teacher), teacher.skills.GetSkill(skill).GetLevel(includeAptitudes: false));

    public RecordedLesson Copy() => Make(skill!, teacher, teacherId, level);

    static RecordedLesson Make(SkillDef skill, string teacher, string teacherId, int level)
    {
        var lesson = (RecordedLesson)ThingMaker.MakeThing(HomeDataDefOf.PhobosRadio_RecordedLesson);
        lesson.skill = skill;
        lesson.teacher = teacher;
        lesson.teacherId = teacherId;
        lesson.level = level;
        BookWords.Set(lesson, "PhobosRadioHomes_LessonTitle".Translate(skill.LabelCap.Named("SKILL"), teacher.Named("TEACHER")).Resolve(),
            "PhobosRadioHomes_LessonWords".Translate(skill.label.Named("SKILL"), teacher.Named("TEACHER"), level.Named("LEVEL")).Resolve());
        return lesson;
    }

    /// <summary>
    /// Read as work by whoever does a work its skill is used in (Radio 0.471.0; the owner's card of 14 Dec 2026, "Recorded lessons too"): a cooking lesson under
    /// Cooking, a crafting one under Crafting, Smithing and Tailoring. A skill no work uses is read for recreation only.
    /// </summary>
    public bool StudiedAs(WorkTypeDef work) => skill != null && work.relevantSkills?.Contains(skill) == true;

    /// <summary>How far through the hours there are for this reader, for the bar over the seat.</summary>
    public float StudyProgress(Pawn reader) => BookComp.TryGetDoer(out RecordedLessonDoer doer)
        ? UnityEngine.Mathf.Clamp01(DeskWork.Studied(reader, Key) / System.Math.Max(1f, doer.Props.studyHours * GenDate.TicksPerHour)) : 0f;

    /// <summary>A lesson's words are its teacher's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref skill, "PhobosLessonSkill");
        Scribe_Values.Look(ref teacher, "PhobosLessonTeacher", "?");
        Scribe_Values.Look(ref teacherId, "PhobosLessonTeacherId", "");
        Scribe_Values.Look(ref level, "PhobosLessonLevel");
    }
}

/// <summary>What reading a recorded lesson gives: experience in its skill, and how many hours of it there are for each person.</summary>
public class BookOutcomeProperties_RecordedLesson : BookOutcomeProperties
{
    /// <summary>Experience a tick of reading, before how fast the reader reads and learns. The game's own textbooks give 0.05 (awful) to 0.2 (legendary).</summary>
    public float xpPerTick = 0.2f;
    /// <summary>The hours of study in it for each person, at an ordinary reading speed.</summary>
    public float studyHours = 10f;

    public override System.Type DoerClass => typeof(RecordedLessonDoer);
}

public class RecordedLessonDoer : BookOutcomeDoer
{
    public new BookOutcomeProperties_RecordedLesson Props => (BookOutcomeProperties_RecordedLesson)props;

    RecordedLesson? Lesson => Parent as RecordedLesson;

    /// <summary>Whether there is anything left in it for this reader.</summary>
    public override bool DoesProvidesOutcome(Pawn reader)
    {
        if (Lesson is not { Skill: { } skill } lesson || reader.skills?.GetSkill(skill) is not { TotallyDisabled: false } own || Persons.TextOf(reader) == lesson.TeacherId) return false;
        return own.GetLevel(includeAptitudes: false) < lesson.UpTo && DeskWork.Studied(reader, lesson.Key) < Props.studyHours * GenDate.TicksPerHour;
    }

    public override void OnReadingTick(Pawn reader, float factor)
    {
        if (!DoesProvidesOutcome(reader) || Lesson is not { Skill: { } skill } lesson) return;
        reader.skills.Learn(skill, Props.xpPerTick * factor);
        if (DeskWork.Study(reader, lesson.Key, factor) < Props.studyHours * GenDate.TicksPerHour && reader.skills.GetSkill(skill).GetLevel(includeAptitudes: false) < lesson.UpTo) return;
        Messages.Message("PhobosRadioHomes_Learnt".Translate(reader.LabelShort.Named("PAWN"), lesson.Title.Named("LESSON")), reader, MessageTypeDefOf.PositiveEvent, historical: false);
        if (Seen.Wants("radio.lesson-learnt", reader)) Seen.Note("radio.lesson-learnt", reader, lesson.Title);
    }

    public override string GetBenefitsString(Pawn? reader = null) => Lesson is not { Skill: { } skill } lesson ? "" : " - " + "PhobosRadioHomes_LessonBenefit".Translate(
        skill.LabelCap.Named("SKILL"), (Props.xpPerTick * GenDate.TicksPerHour).ToString("0").Named("XP"), lesson.UpTo.Named("LEVEL"), Props.studyHours.ToString("0.#").Named("HOURS")).Resolve();
}

using HarmonyLib;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A lesson a skilled colonist recorded at a radio station (Radio 0.153.0; docs/development/radio-data-links.md): the tape and the notes that go with it, kept
/// and read as a book. It teaches one skill, up to a level below what its teacher had, and has only so much in it for each person.
/// </summary>
public class RecordedLesson : Book
{
    static readonly AccessTools.FieldRef<Book, string> TitleRef = AccessTools.FieldRefAccess<Book, string>("title");
    static readonly AccessTools.FieldRef<Book, string> FlavorRef = AccessTools.FieldRefAccess<Book, string>("descriptionFlavor");
    static readonly AccessTools.FieldRef<Book, bool> StaleRef = AccessTools.FieldRefAccess<Book, bool>("descCanBeInvalidated");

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
        Make(skill, teacher.LabelShort, teacher.ThingID, teacher.skills.GetSkill(skill).GetLevel(includeAptitudes: false));

    public RecordedLesson Copy() => Make(skill!, teacher, teacherId, level);

    static RecordedLesson Make(SkillDef skill, string teacher, string teacherId, int level)
    {
        var lesson = (RecordedLesson)ThingMaker.MakeThing(HomeDataDefOf.PhobosRadio_RecordedLesson);
        lesson.skill = skill;
        lesson.teacher = teacher;
        lesson.teacherId = teacherId;
        lesson.level = level;
        TitleRef(lesson) = "PhobosRadioHomes_LessonTitle".Translate(skill.LabelCap.Named("SKILL"), teacher.Named("TEACHER")).Resolve();
        FlavorRef(lesson) = "PhobosRadioHomes_LessonWords".Translate(skill.label.Named("SKILL"), teacher.Named("TEACHER"), level.Named("LEVEL")).Resolve();
        StaleRef(lesson) = true;
        return lesson;
    }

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
        if (Lesson is not { Skill: { } skill } lesson || reader.skills?.GetSkill(skill) is not { TotallyDisabled: false } own || reader.ThingID == lesson.TeacherId) return false;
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

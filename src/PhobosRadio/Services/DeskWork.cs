using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Something a colonist could make at a station's desk to be sent or carried to another home, or why not.</summary>
public sealed record DeskPiece(string Label, string? Refusal, SkillDef? Skill, Thing? Piece);

/// <summary>
/// The long desk work that makes lessons and drawings (Radio 0.153.0; docs/development/radio-data-links.md): what each colonist could make, what has been made
/// once and never again, how far unfinished work has come, and how long each person has studied each lesson. Saved with the mail.
/// <para>Cost: nothing on its own. The map's things are gone through once when a player opens the list of masterworks.</para>
/// </summary>
public static class DeskWork
{
    /// <summary>Ticks of work done on what is not finished, by its key.</summary>
    static Dictionary<string, float> begun = new();
    /// <summary>The keys of everything finished: each lesson and each piece's drawings are made once.</summary>
    static HashSet<string> made = new();
    /// <summary>Ticks each person has studied each lesson.</summary>
    static Dictionary<string, float> studied = new();
    static bool policiesTaught;

    public static void Clear()
    {
        begun = new Dictionary<string, float>();
        made = new HashSet<string>();
        studied = new Dictionary<string, float>();
        policiesTaught = false;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref begun, "PhobosDeskWorkBegun", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref made, "PhobosDeskWorkMade", LookMode.Value);
        Scribe_Collections.Look(ref studied, "PhobosLessonsStudied", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref policiesTaught, "PhobosReadingPoliciesTaught");
        begun ??= new Dictionary<string, float>();
        made ??= new HashSet<string>();
        studied ??= new Dictionary<string, float>();
    }

    /// <summary>
    /// A game begun before these existed has reading policies that leave them out, so nobody would ever pick one up: once a game, a policy that allows
    /// textbooks allows lessons, and one that allows all three of the game's plain books allows copies. The player's own changes after that stand.
    /// </summary>
    public static void TeachReadingPolicies()
    {
        if (policiesTaught || Current.Game?.readingPolicyDatabase is not { } policies) return;
        policiesTaught = true;
        foreach (ReadingPolicy policy in policies.AllReadingPolicies)
        {
            ThingFilter allows = policy.defFilter;
            if (allows.Allows(ThingDefOf.TextBook)) allows.SetAllow(HomeDataDefOf.PhobosRadio_RecordedLesson, true);
            if (allows.Allows(ThingDefOf.TextBook) && allows.Allows(ThingDefOf.Schematic) && allows.Allows(ThingDefOf.Novel)) allows.SetAllow(HomeDataDefOf.PhobosRadio_BookCopy, true);
        }
    }

    // ---- Work under way ----

    public static bool Made(string key) => made.Contains(key);
    public static float Done(string key) => begun.TryGetValue(key, out float done) ? done : 0f;
    /// <summary>Adds work to it; the ticks done so far.</summary>
    public static float Work(string key, float ticks) => begun[key] = Done(key) + ticks;

    public static void Finished(string key, bool once = true)
    {
        begun.Remove(key);
        if (once) made.Add(key);
    }

    // ---- Lessons studied ----

    public static float Studied(Pawn reader, string lesson) => studied.TryGetValue(Persons.TextOf(reader) + "|" + lesson, out float ticks) ? ticks : 0f;
    public static float Study(Pawn reader, string lesson, float ticks) => studied[Persons.TextOf(reader) + "|" + lesson] = Studied(reader, lesson) + ticks;

    // ---- What a colonist could make ----

    public static string LessonKey(Pawn teacher, SkillDef skill) => RecordedLesson.KeyOf(Persons.TextOf(teacher), skill, teacher.skills.GetSkill(skill).GetLevel(includeAptitudes: false));
    public static string DrawingsKey(Thing piece) => "drawn|" + piece.ThingID;

    /// <summary>The skills a colonist knows well enough to record a lesson in, the best first.</summary>
    public static List<DeskPiece> Lessons(Pawn teacher)
    {
        int least = RadioRulesDef.Current.lessonTeacherLevel;
        return teacher.skills == null ? new List<DeskPiece>() : teacher.skills.skills
            .Where(skill => !skill.TotallyDisabled && skill.GetLevel(includeAptitudes: false) >= least).OrderByDescending(skill => skill.GetLevel(includeAptitudes: false))
            .Select(skill => new DeskPiece("PhobosRadioHomes_LessonIn".Translate(skill.def.LabelCap.Named("SKILL"), skill.GetLevel(includeAptitudes: false).Named("LEVEL")).Resolve() + Unfinished(LessonKey(teacher, skill.def)),
                Made(LessonKey(teacher, skill.def)) ? "PhobosRadioHomes_LessonMade".Translate().Resolve() : null, skill.def, null)).ToList();
    }

    static string Unfinished(string key) => Done(key) > 0f ? " " + "PhobosRadioHomes_Unfinished".Translate().Resolve() : "";

    /// <summary>The skill a piece is made with, or null for what nobody here could make again.</summary>
    static SkillDef? SkillFor(ThingDef def) =>
        def.recipeMaker != null ? def.recipeMaker.workSkill ?? SkillDefOf.Crafting : def.category == ThingCategory.Building && def.designationCategory != null ? SkillDefOf.Construction : null;

    /// <summary>Whether a colonist knows any making well enough to draw a piece up.</summary>
    public static bool CanDraw(Pawn drawer) =>
        drawer.skills is { } skills && Knows(skills, SkillDefOf.Crafting) | Knows(skills, SkillDefOf.Construction);

    static bool Knows(Pawn_SkillTracker skills, SkillDef skill) => !skills.GetSkill(skill).TotallyDisabled && skills.GetSkill(skill).Level >= RadioRulesDef.Current.drawingsMakerLevel;

    /// <summary>The masterworks on a map that can be drawn up, each once: made things, not works of art, which no drawing makes again.</summary>
    public static List<DeskPiece> Masterworks(Pawn drawer)
    {
        var found = new List<DeskPiece>();
        foreach (Thing thing in drawer.Map.listerThings.AllThings)
        {
            Thing piece = thing.GetInnerIfMinified();
            if (piece is not ThingWithComps { compQuality: { } quality } || quality.Quality < QualityCategory.Masterwork || piece is Book || piece.def.IsArt) continue;
            if (SkillFor(piece.def) is not { } skill || thing.Faction is { IsPlayer: false } || thing.Fogged()) continue;
            string? why = Made(DrawingsKey(piece)) ? "PhobosRadioHomes_DrawingsMade".Translate().Resolve()
                : !Knows(drawer.skills, skill) ? "PhobosRadioHomes_DrawingsSkill".Translate(skill.label.Named("SKILL"), RadioRulesDef.Current.drawingsMakerLevel.Named("LEVEL")).Resolve()
                : thing.IsForbidden(drawer) || !drawer.CanReach(thing, Verse.AI.PathEndMode.Touch, Danger.Some) ? "PhobosRadioHomes_DrawingsReach".Translate().Resolve() : null;
            found.Add(new DeskPiece(piece.LabelCapNoCount + Unfinished(DrawingsKey(piece)), why, skill, thing));
        }
        return found.OrderBy(piece => piece.Refusal != null).ThenBy(piece => piece.Label).ToList();
    }
}

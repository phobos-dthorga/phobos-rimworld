using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>
/// Makes one of the game's ConceptDefs a lesson about a thing of ours (Framework 0.1039.0; docs/development/screens-and-first-steps/in-game-guide.md,
/// IG14): the Learning Helper offers it once the player has such a thing on a home map, with a button to the guide's page. The Def's own label and
/// helpText are the lesson; needsOpportunity must be true, or the game offers it by itself with nothing built.
/// </summary>
public sealed class PhobosLessonExtension : DefModExtension
{
    /// <summary>The defNames of the things it is about. One whose mod is not loaded is passed over.</summary>
    [NoTranslate] public List<string> things = new();
    /// <summary>Or every ThingDef of this Def type, by its class's name ("VehicleDef" for every vehicle of any mod).</summary>
    [NoTranslate] public string defType = "";
    /// <summary>The guide's page the lesson's button opens, and the section on it.</summary>
    [NoTranslate] public string page = "";
    [NoTranslate] public string section = "";

    public override IEnumerable<string> ConfigErrors()
    {
        if (things.Count == 0 && defType.NullOrEmpty()) yield return "names no things and no defType, so the lesson is never offered";
        if (page.NullOrEmpty()) yield return "names no page of the guide";
    }
}

/// <summary>
/// Offers our lessons (IG14), one at a time and seldom. Nothing of them is held in a save: which are learnt is the game's own record beside the
/// settings, and a lesson being shown is left out of the save (<see cref="Patch_LearningReadout_Save"/>), since the game cannot load a save whose
/// lesson has gone with its mod without an error.
/// </summary>
public static class GuideLessons
{
    sealed class Lesson(ConceptDef concept, PhobosLessonExtension about, List<ThingDef> things)
    {
        public readonly ConceptDef Concept = concept;
        public readonly PhobosLessonExtension About = about;
        public readonly List<ThingDef> Things = things;
    }

    static List<Lesson>? lessons;
    static float nextLook;
    static float lastOffer;

    static List<Lesson> All => lessons ??= DefDatabase<ConceptDef>.AllDefsListForReading.Where(Ours)
        .Select(c => new Lesson(c, c.GetModExtension<PhobosLessonExtension>(), ThingsOf(c.GetModExtension<PhobosLessonExtension>())))
        .Where(l => l.Things.Count > 0).OrderByDescending(l => l.Concept.priority).ToList();

    static List<ThingDef> ThingsOf(PhobosLessonExtension about) => about.defType.NullOrEmpty()
        ? about.things.Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name)).Where(d => d != null).ToList()
        : DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.GetType().Name == about.defType).ToList();

    /// <summary>Whether this is one of ours.</summary>
    public static bool Ours(ConceptDef? concept) => concept?.HasModExtension<PhobosLessonExtension>() ?? false;

    /// <summary>A colony has started or loaded: the first lesson comes a little later, not over the opening letters.</summary>
    public static void ColonyReady() => lastOffer = Time.realtimeSinceStartup - LessonRule.Gap + LessonRule.FirstAfter;

    /// <summary>Asked every frame; looks at the maps only every few seconds, and only when a lesson may be offered.</summary>
    public static void Update()
    {
        float now = Time.realtimeSinceStartup;
        if (now < nextLook) return;
        nextLook = now + LessonRule.LookEvery;
        if (!TutorSystem.AdaptiveTrainingEnabled || Runs.GameRuns.StartedForARun() || Find.Tutor?.learningReadout is not { } readout) return;
        if (!LessonRule.MayOffer(All.Any(l => readout.IsActive(l.Concept)), now - lastOffer)) return;
        foreach (Lesson lesson in All)
        {
            if (PlayerKnowledgeDatabase.IsComplete(lesson.Concept) || !Here(lesson)) continue;
            lastOffer = now;
            LessonAutoActivator.TeachOpportunity(lesson.Concept, OpportunityType.GoodToKnow);
            Seen.Note("framework.guide-lesson", variant: lesson.Concept.defName);
            return;
        }
    }

    static bool Here(Lesson lesson)
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (ThingDef def in lesson.Things)
                foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                    if (thing.Faction == Faction.OfPlayer) return true;
        }
        return false;
    }

    /// <summary>The player has opened a page: every lesson that leads to it is learnt.</summary>
    public static void PageRead(string page)
    {
        foreach (Lesson lesson in All)
            if (lesson.About.page == page && !PlayerKnowledgeDatabase.IsComplete(lesson.Concept))
                PlayerKnowledgeDatabase.KnowledgeDemonstrated(lesson.Concept, KnowledgeAmount.Total);
    }

    /// <summary>Opens the page a lesson leads to.</summary>
    public static void OpenPageOf(ConceptDef concept)
    {
        PhobosLessonExtension about = concept.GetModExtension<PhobosLessonExtension>();
        ModGuide.Open(about.page, about.section, from: "lesson", what: concept.defName);
    }

    /// <summary>Whether it is a lesson of ours whose page is loaded.</summary>
    public static bool HasPage(ConceptDef concept) => concept.GetModExtension<PhobosLessonExtension>() is { } about && ModGuide.Page(about.page) != null;
}

/// <summary>
/// A button to the guide's page under one of our lessons once it is chosen in the Learning Helper. The game's pane is drawn inside one method with
/// no list to add to, so the button is a small window of its own beneath it.
/// </summary>
[HarmonyPatch(typeof(LearningReadout), "DrawInfoPane")]
static class Patch_LearningReadout_GuideButton
{
    const int WindowId = 723190872;
    const float Height = 44f;
    const float Gap = 4f;
    const float Margin = 7f;

    static void Postfix(ConceptDef conc, ConceptDef? ___selectedConcept, Rect __result)
    {
        if (___selectedConcept != conc || !GuideLessons.HasPage(conc)) return;
        var rect = new Rect(__result.x, __result.yMax + Gap, __result.width, Height);
        Find.WindowStack.ImmediateWindow(WindowId, rect, WindowLayer.Super, () =>
        {
            Rect inside = rect.AtZero();
            Widgets.DrawWindowBackgroundTutor(inside);
            inside = inside.ContractedBy(Margin);
            GuideMark.TipOn(inside);
            using (new TextBlock(GameFont.Small))
                if (Widgets.ButtonText(inside, "PhobosGuide_LessonButton".Translate())) GuideLessons.OpenPageOf(conc);
        }, doBackground: false);
    }
}

/// <summary>
/// Keeps our lessons out of the save. The game writes the lessons on show into it and, where one's Def has gone with its mod, fails as the colony
/// loads (read in LearningReadout.ExposeData, 1.7: it asks a missing Def whether it is learnt). Ours are taken off as it writes and put back after.
/// </summary>
[HarmonyPatch(typeof(LearningReadout), nameof(LearningReadout.ExposeData))]
static class Patch_LearningReadout_Save
{
    static void Prefix(ref List<ConceptDef> ___activeConcepts, ref ConceptDef? ___selectedConcept, out LessonsHeld? __state)
    {
        __state = null;
        if (Scribe.mode != LoadSaveMode.Saving || !___activeConcepts.Any(GuideLessons.Ours)) return;
        __state = new LessonsHeld(___activeConcepts, ___selectedConcept);
        ___activeConcepts = ___activeConcepts.Where(c => !GuideLessons.Ours(c)).ToList();
        if (GuideLessons.Ours(___selectedConcept)) ___selectedConcept = null;
    }

    static void Finalizer(ref List<ConceptDef> ___activeConcepts, ref ConceptDef? ___selectedConcept, LessonsHeld? __state)
    {
        if (__state == null) return;
        ___activeConcepts = __state.Active;
        ___selectedConcept = __state.Selected;
    }

    sealed record LessonsHeld(List<ConceptDef> Active, ConceptDef? Selected);
}

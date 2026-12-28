using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Research;

/// <summary>
/// On a research project: it goes faster while the colony has one of these to study (Framework 0.927.0; docs/development/vehicle-f35b-keeping.md, JK21). One is
/// enough, and more give nothing more. The project's page says whether it is helped, and by which.
/// </summary>
public class ResearchStudyExtension : DefModExtension
{
    /// <summary>Things the colony must own: on any of its maps, or wherever a part of a mod says it may be (<see cref="ResearchStudy.Elsewhere"/>).</summary>
    public List<ThingDef> things = new();
    /// <summary>What such a thing leaves when it is destroyed: one at a home of the colony's will do, whoever's it was.</summary>
    public List<ThingDef> wrecks = new();
    /// <summary>How many times as fast research goes then.</summary>
    public float faster = 1.5f;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (faster < 1f) yield return "faster must be 1 or more: a thing to study never slows its research";
        if (things.Count == 0 && wrecks.Count == 0) yield return "names nothing to study";
    }
}

/// <summary>
/// Whether a research has something to study now, how much faster it goes, and what its page says of it. Looked up once an hour for a project somebody works on, and as
/// the research window opens; a project with no <see cref="ResearchStudyExtension"/> costs a look in a small table.
/// </summary>
public static class ResearchStudy
{
    /// <summary>Other places where a colony may have such a thing, off its maps: each asks for one of these kinds and gives the one it found, or null.</summary>
    public static readonly List<Func<List<ThingDef>, Thing?>> Elsewhere = new();

    sealed class State
    {
        public ResearchStudyExtension extension = null!;
        /// <summary>The game it was looked up in, by number alone: a held reference would keep a closed game in memory.</summary>
        public int game;
        public int until;
        /// <summary>What it found to study, by name, or null; and whether that is only a wreck.</summary>
        public string? found;
        public bool wreck;
        /// <summary>What was last added to the project's description, taken off again before the next.</summary>
        public string added = "";
    }

    static Dictionary<ResearchProjectDef, State>? states;

    static Dictionary<ResearchProjectDef, State> States => states ??= DefDatabase<ResearchProjectDef>.AllDefsListForReading
        .Where(static p => p.GetModExtension<ResearchStudyExtension>() != null)
        .ToDictionary(static p => p, static p => new State { extension = p.GetModExtension<ResearchStudyExtension>() });

    /// <summary>How many times as fast this project goes now: 1 for one that is not helped.</summary>
    public static float Factor(ResearchProjectDef project)
    {
        if (!States.TryGetValue(project, out State? state)) return 1f;
        if (state.game != GameNow || Verse.Find.TickManager.TicksGame >= state.until) Look(project, state);
        return ResearchStudyRule.Factor(state.found != null, state.extension.faster);
    }

    static int GameNow => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(Current.Game);

    /// <summary>Looks again for each such project and rewrites what its page says: as the research window opens.</summary>
    public static void Refresh()
    {
        foreach (KeyValuePair<ResearchProjectDef, State> each in States) Look(each.Key, each.Value);
    }

    static void Look(ResearchProjectDef project, State state)
    {
        state.game = GameNow;
        state.until = Verse.Find.TickManager.TicksGame + GenDate.TicksPerHour;
        Thing? found = Find(state.extension);
        state.found = found?.LabelShortCap;
        state.wreck = found != null && state.extension.wrecks.Contains(found.def);
        // The page shows the Def's own description, so the line goes there: every research window then has it. The words may have been read afresh meanwhile, in another
        // language, so only what was added is ever taken off.
        string text = project.description ?? "";
        if (state.added.Length > 0 && text.EndsWith(state.added, StringComparison.Ordinal)) text = text.Substring(0, text.Length - state.added.Length);
        state.added = project.IsFinished ? "" : "\n\n" + Line(state);
        string now = text + state.added;
        if (now == project.description) return;
        project.description = now;
        // Framework 0.959.0: the tip shown over a project in the research tree is put together once and kept by the game [C:
        // ResearchProjectDef.GetTip], so it went on saying what stood at the first hover of the run: "neither yet" after one was owned, or
        // a past game's aircraft by name. Emptied here, the game puts it together again from the new words.
        CachedTip(project) = null;
    }

    static readonly AccessTools.FieldRef<ResearchProjectDef, string?> CachedTip = AccessTools.FieldRefAccess<ResearchProjectDef, string?>("cachedDescription");

    static string Line(State state)
    {
        ThingDef kind = state.extension.things.FirstOrDefault() ?? state.extension.wrecks[0];
        NamedArgument what = kind.label.Named("THING"), share = (state.extension.faster - 1f).ToStringPercent().Named("PERCENT");
        return state.found == null
            ? "PhobosResearchStudy_None".Translate(what, share).Resolve()
            : (state.wreck ? "PhobosResearchStudy_Wreck" : "PhobosResearchStudy_Have").Translate(what, share, state.found.Named("WHICH")).Resolve();
    }

    static Thing? Find(ResearchStudyExtension extension)
    {
        foreach (Map map in Verse.Find.Maps)
        {
            foreach (ThingDef def in extension.things)
            {
                foreach (Thing thing in map.listerThings.ThingsOfDef(def)) if (thing.Faction == Faction.OfPlayer) return thing;
            }
        }
        foreach (Func<List<ThingDef>, Thing?> look in Elsewhere) if (look(extension.things) is { } found) return found;
        foreach (Map map in Verse.Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (ThingDef def in extension.wrecks) if (map.listerThings.ThingsOfDef(def).FirstOrDefault() is { } wreck) return wreck;
        }
        return null;
    }
}

/// <summary>Research at a bench goes to the colony's current project at the game's own rate; a project with something to study takes that many times as much. A prefix
/// that never skips.</summary>
[HarmonyPatch(typeof(ResearchManager), nameof(ResearchManager.ResearchPerformed))]
static class Patch_ResearchPerformed_Study
{
    static void Prefix(ResearchManager __instance, ref float amount)
    {
        if (__instance.GetProject() is not { } project) return;
        float factor = ResearchStudy.Factor(project);
        if (factor == 1f) return;
        amount *= factor;
        if (Seen.Wants("research.study", null, project.defName)) Seen.Note("research.study", null, project.defName, project.defName, new[] { new KeyValuePair<string, double>("factor", factor) });
    }
}

/// <summary>The research window's pages say how each such project stands now.</summary>
[HarmonyPatch(typeof(MainTabWindow_Research), nameof(MainTabWindow_Research.PreOpen))]
static class Patch_ResearchWindow_Study
{
    static void Postfix() => ResearchStudy.Refresh();
}

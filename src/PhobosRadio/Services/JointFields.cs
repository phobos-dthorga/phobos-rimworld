using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Which field a research project is in, and which fields a town is good at (Radio 0.161.0; docs/development/radio-data-links.md, DL63 and DL64). A project's is read
/// from what it unlocks (<see cref="JointFieldDef.tests"/>), so research from a mod nobody has looked at finds its own. A town's are chosen by its number, the
/// world's seed, its land and its faction's tech level, so they are the same whenever they are asked for. Neither is saved.
/// <para>Cost: one pass over the Defs that research unlocks, the first time any project's field is asked for, and one over the research projects for who needs
/// whom (Radio 0.382.0); each tab's field the first time one of its projects needs it, one pass over the projects; then each project's and each town's are worked
/// out once and kept. Nothing of it is saved, and nothing runs again in play.</para>
/// </summary>
public static class JointFields
{
    /// <summary>Degrees on average below which a town's land is cold, and above which it is hot; and the twelfths of a year things grow in on fertile land.</summary>
    const float Cold = 0f, Hot = 25f;
    const int FertileTwelfths = 8;

    static readonly Dictionary<ResearchProjectDef, JointFieldDef?> projects = new();
    static Dictionary<ResearchProjectDef, HashSet<Def>>? unlocks;
    static readonly Dictionary<int, List<JointFieldDef>> towns = new();
    static (int Town, int Quadrum, string Text) line = (-1, -1, "");

    /// <summary>Another game has other towns. What a project unlocks is the same in all of them.</summary>
    public static void Clear()
    {
        towns.Clear();
        line = (-1, -1, "");
    }

    // ---- A project's ----

    /// <summary>
    /// The field a project is in; null for one that is general. In this order (Radio 0.382.0): a field that pins it by name; what it unlocks, or its own name and
    /// its tab's; the field most of its neighbours in the tree are in (what it needs, and what needs it); and last its tab's, where most of the tab is in one field.
    /// So a project that unlocks nothing of its own, as many do, still finds a field from the research around it, with any mod list.
    /// </summary>
    public static JointFieldDef? Of(ResearchProjectDef? project)
    {
        if (project == null) return null;
        if (!projects.TryGetValue(project, out JointFieldDef? field))
        {
            (field, JointFieldFrom from) = Pinned(project) is { } pin ? (pin, JointFieldFrom.Pinned) : Own(project) is { } own ? (own, JointFieldFrom.Own)
                : FromNeighbours(project) is { } near ? (near, JointFieldFrom.Neighbours) : FromTab(project) is { } tab ? (tab, JointFieldFrom.Tab) : (null, JointFieldFrom.None);
            projects[project] = field;
            sources[project] = from;
        }
        return field;
    }

    /// <summary>How a project came by its field, for the dev action's list.</summary>
    enum JointFieldFrom { None, Pinned, Own, Neighbours, Tab }

    /// <summary>The least part of a tab's projects with a field of their own that must share one, for the tab to lend it to the rest (an agent default): a tab
    /// that mixes everything, as the game's main one does, lends none.</summary>
    const float TabLendsFrom = 0.4f;

    static readonly Dictionary<ResearchProjectDef, JointFieldFrom> sources = new();
    static readonly Dictionary<ResearchProjectDef, JointFieldDef?> owns = new();
    static readonly Dictionary<ResearchTabDef, JointFieldDef?> tabs = new();
    static Dictionary<string, JointFieldDef>? pins;
    static Dictionary<ResearchProjectDef, List<ResearchProjectDef>>? followers;

    static JointFieldDef? Pinned(ResearchProjectDef project)
    {
        if (pins == null)
        {
            pins = new Dictionary<string, JointFieldDef>();
            foreach (JointFieldDef field in JointFieldDef.InOrder)
                foreach (string name in field.projects)
                    pins.TryAdd(name, field);
        }
        return pins.TryGetValue(project.defName, out JointFieldDef? pinned) ? pinned : null;
    }

    /// <summary>A project's field by a pin or by what it says itself, never asking its neighbours, so neighbours never lean on each other in a ring.</summary>
    static JointFieldDef? Settled(ResearchProjectDef project) => Pinned(project) ?? Own(project);

    static JointFieldDef? Own(ResearchProjectDef project)
    {
        if (!owns.TryGetValue(project, out JointFieldDef? field)) owns[project] = field = WorkOut(project);
        return field;
    }

    static JointFieldDef? FromNeighbours(ResearchProjectDef project)
    {
        if (followers == null)
        {
            followers = new Dictionary<ResearchProjectDef, List<ResearchProjectDef>>();
            foreach (ResearchProjectDef each in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
                foreach (ResearchProjectDef needed in Needs(each))
                {
                    if (!followers.TryGetValue(needed, out List<ResearchProjectDef>? after)) followers[needed] = after = new List<ResearchProjectDef>();
                    after.Add(each);
                }
        }
        IEnumerable<ResearchProjectDef> near = Needs(project).Concat(followers.TryGetValue(project, out List<ResearchProjectDef>? next) ? next : Enumerable.Empty<ResearchProjectDef>());
        return Most(near.Select(Settled));
    }

    static IEnumerable<ResearchProjectDef> Needs(ResearchProjectDef project) =>
        (project.prerequisites ?? Enumerable.Empty<ResearchProjectDef>()).Concat(project.hiddenPrerequisites ?? Enumerable.Empty<ResearchProjectDef>()).Where(each => each != null);

    static JointFieldDef? FromTab(ResearchProjectDef project)
    {
        if (project.tab is not { } tab) return null;
        if (tabs.TryGetValue(tab, out JointFieldDef? lent)) return lent;
        List<JointFieldDef> fields = DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(each => each.tab == tab).Select(Settled).OfType<JointFieldDef>().ToList();
        lent = Most(fields);
        if (lent != null && fields.Count(field => field == lent) < TabLendsFrom * fields.Count) lent = null;
        return tabs[tab] = lent;
    }

    /// <summary>The field most of these are in, the first in order on a tie; null with none.</summary>
    static JointFieldDef? Most(IEnumerable<JointFieldDef?> fields) =>
        fields.OfType<JointFieldDef>().GroupBy(field => field).OrderByDescending(group => group.Count()).ThenBy(group => group.Key.order).FirstOrDefault()?.Key;

    static JointFieldDef? WorkOut(ResearchProjectDef project)
    {
        unlocks ??= Unlocks();
        var scores = new Dictionary<JointFieldDef, float>();
        void Add(JointFieldDef field, float score)
        {
            if (score > 0f) scores[field] = scores.GetValueOrDefault(field) + score;
        }
        if (unlocks.TryGetValue(project, out HashSet<Def>? defs))
            foreach (Def def in defs)
            {
                string words = WordsOf(def);
                foreach (JointFieldDef field in JointFieldDef.InOrder) Add(field, Best(field, def, words));
            }
        // Nothing it unlocks says anything: its own name may, or its tab's.
        if (scores.Count == 0)
        {
            string words = WordsOf(project) + WordsOf(project.tab);
            foreach (JointFieldDef field in JointFieldDef.InOrder) Add(field, field.tests.Where(test => test.Says(words)).Sum(test => test.weight));
        }
        return scores.Count == 0 ? null : scores.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key.order).First().Key;
    }

    static float Best(JointFieldDef field, Def def, string words)
    {
        float best = 0f;
        foreach (JointFieldTest test in field.tests)
            if (test.weight > best && test.Passes(def, words)) best = test.weight;
        return best;
    }

    /// <summary>What every project unlocks, in one pass: things to build, sow and make, floors, and operations. (The game's own list goes over every Def again for each project.)</summary>
    static Dictionary<ResearchProjectDef, HashSet<Def>> Unlocks()
    {
        var found = new Dictionary<ResearchProjectDef, HashSet<Def>>();
        void Note(ResearchProjectDef? project, Def? def)
        {
            if (project == null || def == null) return;
            if (!found.TryGetValue(project, out HashSet<Def>? defs)) found[project] = defs = new HashSet<Def>();
            defs.Add(def);
        }
        void All(List<ResearchProjectDef>? needed, Def? def)
        {
            if (needed == null) return;
            foreach (ResearchProjectDef project in needed) Note(project, def);
        }
        foreach (ThingDef thing in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            All(thing.researchPrerequisites, thing);
            All(thing.plant?.sowResearchPrerequisites, thing);
        }
        foreach (TerrainDef floor in DefDatabase<TerrainDef>.AllDefsListForReading) All(floor.researchPrerequisites, floor);
        foreach (RecipeDef recipe in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (recipe.researchPrerequisite == null && recipe.researchPrerequisites == null) continue;
            if (recipe.products is { Count: > 0 } products)
                foreach (ThingDefCountClass product in products)
                {
                    Note(recipe.researchPrerequisite, product.thingDef);
                    All(recipe.researchPrerequisites, product.thingDef);
                }
            else if (recipe.IsSurgery)
            {
                Note(recipe.researchPrerequisite, recipe);
                All(recipe.researchPrerequisites, recipe);
            }
        }
        return found;
    }

    /// <summary>A Def's label and its name in code, in small letters, with a space before every word: "SolarGenerator" is " solar generator".</summary>
    static string WordsOf(Def? def)
    {
        if (def == null) return " ";
        var text = new StringBuilder(" ");
        void Add(string from)
        {
            char before = ' ';
            foreach (char each in from)
            {
                bool newWord = char.IsUpper(each) && char.IsLower(before);
                if ((!char.IsLetter(each) || newWord) && text[text.Length - 1] != ' ') text.Append(' ');
                if (char.IsLetter(each)) text.Append(char.ToLowerInvariant(each));
                before = each;
            }
            text.Append(' ');
        }
        Add(def.defName);
        Add(def.label ?? "");
        return text.ToString();
    }

    // ---- A town's ----

    internal static int Quadrum => (int)(Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum);

    /// <summary>The two or three fields a town is good at.</summary>
    public static List<JointFieldDef> Of(Settlement town)
    {
        if (towns.TryGetValue(town.ID, out List<JointFieldDef>? fields)) return fields;
        List<JointFieldDef> all = JointFieldDef.InOrder;
        Tile tile = Find.WorldGrid[town.Tile];
        TechLevel tech = town.Faction?.def.techLevel ?? TechLevel.Industrial;
        bool ground = !town.Tile.LayerDef.isSpace;
        bool cold = ground && tile.temperature < Cold, hot = ground && tile.temperature > Hot, coast = ground && Find.World.CoastDirectionAt(town.Tile).IsValid,
            hills = ground && tile.hilliness >= Hilliness.LargeHills,
            fertile = ground && GenTemperature.TwelfthsInAverageTemperatureRange(town.Tile, Plant.DefaultMinOptimalGrowthTemperature, Plant.DefaultMaxOptimalGrowthTemperature).Count >= FertileTwelfths;
        List<double> weights = all.Select(field => tech < field.leastTech ? 0.0
            : (double)field.commonality * (cold ? field.cold : 1f) * (hot ? field.hot : 1f) * (coast ? field.coast : 1f) * (hills ? field.hills : 1f) * (fertile ? field.fertile : 1f)).ToList();
        int seed = JointResearchers.SeedOf(town);
        return towns[town.ID] = SeededPickRule.Weighted(seed, weights, 2 + SeededPickRule.One(seed, 1, 2)).Select(at => all[at]).ToList();
    }

    /// <summary>The one of its fields a town is taken up with this quadrum; null for a town good at nothing.</summary>
    public static JointFieldDef? InterestOf(Settlement town) =>
        Of(town) is { Count: > 0 } fields ? fields[SeededPickRule.One(JointResearchers.SeedOf(town), Quadrum, fields.Count)] : null;

    public static bool GoodAt(Settlement? town, ResearchProjectDef? project) => town != null && Of(project) is { } field && Of(town).Contains(field);

    /// <summary>What a town adds on top for a project in a field of its own.</summary>
    public static float ExtraFor(Settlement? town, ResearchProjectDef? project) =>
        GoodAt(town, project) ? (float)JointWorkRule.Extra(true, InterestOf(town!) == Of(project), JointResearch.Figures) : 0f;

    /// <summary>What a town is good at and is taken up with now, in words.</summary>
    public static string Text(Settlement town)
    {
        if (line.Town == town.ID && line.Quadrum == Quadrum) return line.Text;
        string text = InterestOf(town) is not { } interest ? "" : "PhobosRadioJoint_GoodAt".Translate(Of(town).Select(field => field.label).ToCommaList(useAnd: true).Named("FIELDS"),
            interest.label.Named("INTEREST")).Resolve();
        line = (town.ID, Quadrum, text);
        return text;
    }

    /// <summary>The line on a town's pane on the world map; null where no research could be shared.</summary>
    public static string? PaneLine(WorldObject place) =>
        place is Settlement town && JointJourneys.Workable(town) && Text(town) is { Length: > 0 } text ? text : null;

    // ---- Testing ----

    /// <summary>For testing: every project that could be shared, by field, so the sorting can be read with any mod list.</summary>
    internal static string Everything()
    {
        var text = new StringBuilder();
        List<ResearchProjectDef> all = DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(project => project.baseCost > 0f && project.knowledgeCategory == null).ToList();
        foreach (IGrouping<JointFieldDef?, ResearchProjectDef> group in all.GroupBy(Of).OrderBy(group => group.Key?.order ?? int.MaxValue))
            text.Append(group.Key?.LabelCap.ToString() ?? "General").Append(" (").Append(group.Count()).Append("): ")
                .AppendLine(group.Select(project => project.label + Mark(sources.GetValueOrDefault(project))).OrderBy(label => label).ToCommaList()).AppendLine();
        text.AppendLine("* pinned by name; ^ from its neighbours in the tree; # from its tab");
        return text.ToString();
    }

    static string Mark(JointFieldFrom from) => from switch { JointFieldFrom.Pinned => "*", JointFieldFrom.Neighbours => "^", JointFieldFrom.Tab => "#", _ => "" };
}

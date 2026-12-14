using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Which field a research project is in, and which fields a town is good at (Radio 0.161.0; docs/development/radio-data-links.md, DL63 and DL64). A project
/// pinned by name is in that field. Any other is found by a vote (Radio 0.473.0, DL89), so research from a mod nobody has looked at finds its own: what it
/// unlocks by the fields' tests (<see cref="JointFieldDef.tests"/>), the architect tabs and thing categories of what it unlocks by what the pinned projects'
/// things there are, its name, its description and its neighbours in the tree each cast one vote (<see cref="JointFieldVoteFigures"/>), and the field with
/// most wins. A town's are chosen by its number, the world's seed, its land and its faction's tech level, so they are the same whenever they are asked for.
/// Neither is saved.
/// <para>Cost: one pass over the Defs that research unlocks, the first time any project's field is asked for; one over the research projects for who needs
/// whom; one over the pinned projects' unlocks for what each architect tab and thing category leans to; then each project's and each town's are worked out
/// once and kept. Nothing of it is saved, and nothing runs again in play.</para>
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
    /// The field a project is in; null for one that is general. A field that pins it by name (Radio 0.382.0); otherwise the field the evidence votes for
    /// (Radio 0.473.0, DL89). The vote replaced a cascade in which the first kind of evidence to say anything decided alone, so a name that matched a
    /// food word outweighed everything else known of a project.
    /// </summary>
    public static JointFieldDef? Of(ResearchProjectDef? project)
    {
        if (project == null) return null;
        if (!projects.TryGetValue(project, out JointFieldDef? field))
        {
            (field, JointFieldFrom from) = Pinned(project) is { } pin ? (pin, JointFieldFrom.Pinned) : (Voted(project), JointFieldFrom.Voted);
            projects[project] = field;
            sources[project] = field == null ? JointFieldFrom.None : from;
        }
        return field;
    }

    /// <summary>How a project came by its field, for the dev action's list.</summary>
    enum JointFieldFrom { None, Pinned, Voted }

    static readonly Dictionary<ResearchProjectDef, JointFieldFrom> sources = new();
    static readonly Dictionary<ResearchProjectDef, JointFieldDef?> owns = new();
    static Dictionary<string, JointFieldDef>? pins;
    static Dictionary<ResearchProjectDef, List<ResearchProjectDef>>? followers;
    static Dictionary<string, Dictionary<JointFieldDef, double>>? leans;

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

    /// <summary>Each kind of evidence's vote, by the rules Def's weights; the field with most, if it has enough.</summary>
    static JointFieldDef? Voted(ResearchProjectDef project)
    {
        JointFieldVoteFigures figures = RadioRulesDef.Current.jointFieldVotes;
        var totals = new Dictionary<JointFieldDef, double>();
        EvidenceVoteRule.Add(totals, UnlockScores(project), figures.unlocks);
        EvidenceVoteRule.Add(totals, Learned(project, figures.learnFrom), figures.learned);
        EvidenceVoteRule.Add(totals, WordScores(WordsOf(project)), figures.name);
        EvidenceVoteRule.Add(totals, WordScores(WordsOf(project.description)), figures.description);
        EvidenceVoteRule.Add(totals, Neighbours(project), figures.neighbours);
        EvidenceVoteRule.Add(totals, TabMates(project), figures.tab);
        return EvidenceVoteRule.Winner(totals, figures.least, field => field.order);
    }

    /// <summary>A neighbour's field by a pin or by what it says itself, never by a vote, so neighbours never lean on each other in a ring.</summary>
    static JointFieldDef? Settled(ResearchProjectDef project) => Pinned(project) ?? Own(project);

    static JointFieldDef? Own(ResearchProjectDef project)
    {
        if (!owns.TryGetValue(project, out JointFieldDef? field)) owns[project] = field = WorkOut(project);
        return field;
    }

    /// <summary>What it unlocks says, or else its own name and its tab's: the field a neighbour is taken to be in.</summary>
    static JointFieldDef? WorkOut(ResearchProjectDef project)
    {
        Dictionary<JointFieldDef, double> scores = UnlockScores(project);
        if (scores.Count == 0) scores = WordScores(WordsOf(project) + WordsOf(project.tab));
        return scores.Count == 0 ? null : scores.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key.order).First().Key;
    }

    /// <summary>How many of what it needs, and of what needs it, are in each field.</summary>
    static Dictionary<JointFieldDef, double> Neighbours(ResearchProjectDef project)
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
        var counts = new Dictionary<JointFieldDef, double>();
        foreach (ResearchProjectDef near in Needs(project).Concat(followers.TryGetValue(project, out List<ResearchProjectDef>? next) ? next : Enumerable.Empty<ResearchProjectDef>()))
            if (Settled(near) is { } field) counts[field] = counts.GetValueOrDefault(field) + 1;
        return counts;
    }

    static Dictionary<ResearchTabDef, Dictionary<JointFieldDef, double>>? tabs;

    /// <summary>How many of the other projects on its research tab are in each field, by a pin or by what they say themselves (Radio 0.475.1).</summary>
    static Dictionary<JointFieldDef, double> TabMates(ResearchProjectDef project)
    {
        if (project.tab == null) return new Dictionary<JointFieldDef, double>();
        if (tabs == null)
        {
            tabs = new Dictionary<ResearchTabDef, Dictionary<JointFieldDef, double>>();
            foreach (ResearchProjectDef each in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
                if (each.tab != null && Settled(each) is { } field)
                {
                    if (!tabs.TryGetValue(each.tab, out Dictionary<JointFieldDef, double>? of)) tabs[each.tab] = of = new Dictionary<JointFieldDef, double>();
                    of[field] = of.GetValueOrDefault(field) + 1;
                }
        }
        var counts = tabs.TryGetValue(project.tab, out Dictionary<JointFieldDef, double>? all) ? new Dictionary<JointFieldDef, double>(all) : new Dictionary<JointFieldDef, double>();
        if (Settled(project) is { } own && counts.ContainsKey(own)) counts[own] -= 1;   // the others, never itself
        return counts;
    }

    static IEnumerable<ResearchProjectDef> Needs(ResearchProjectDef project) =>
        (project.prerequisites ?? Enumerable.Empty<ResearchProjectDef>()).Concat(project.hiddenPrerequisites ?? Enumerable.Empty<ResearchProjectDef>()).Where(each => each != null);

    /// <summary>The fields' tests over everything it unlocks, each thing counting with the weight of the best test it passes.</summary>
    static Dictionary<JointFieldDef, double> UnlockScores(ResearchProjectDef project)
    {
        unlocks ??= Unlocks();
        var scores = new Dictionary<JointFieldDef, double>();
        if (unlocks.TryGetValue(project, out HashSet<Def>? defs))
            foreach (Def def in defs)
            {
                string words = WordsOf(def);
                foreach (JointFieldDef field in JointFieldDef.InOrder)
                    if (Best(field, def, words) is var best and > 0f) scores[field] = scores.GetValueOrDefault(field) + best;
            }
        return scores;
    }

    /// <summary>The fields' word tests over some words, each passing test counting with its weight.</summary>
    static Dictionary<JointFieldDef, double> WordScores(string words)
    {
        var scores = new Dictionary<JointFieldDef, double>();
        foreach (JointFieldDef field in JointFieldDef.InOrder)
            if (field.tests.Where(test => test.Says(words)).Sum(test => test.weight) is var score and > 0f) scores[field] = score;
        return scores;
    }

    /// <summary>
    /// What the architect tabs and thing categories of what it unlocks lean to: each one's share of the fields of the pinned projects' things in it, once it
    /// holds at least <paramref name="learnFrom"/> of them. So an unknown mod's furniture tab, full of pinned projects' furniture, says building.
    /// </summary>
    static Dictionary<JointFieldDef, double> Learned(ResearchProjectDef project, int learnFrom)
    {
        unlocks ??= Unlocks();
        if (leans == null)
        {
            var counts = new Dictionary<string, Dictionary<JointFieldDef, double>>();
            foreach (ResearchProjectDef each in DefDatabase<ResearchProjectDef>.AllDefsListForReading)
                if (Pinned(each) is { } field)
                    foreach (string key in KeysOf(each))
                    {
                        if (!counts.TryGetValue(key, out Dictionary<JointFieldDef, double>? of)) counts[key] = of = new Dictionary<JointFieldDef, double>();
                        of[field] = of.GetValueOrDefault(field) + 1;
                    }
            leans = counts.Where(pair => pair.Value.Values.Sum() >= learnFrom).ToDictionary(pair => pair.Key, pair => EvidenceVoteRule.Shares(pair.Value));
        }
        var scores = new Dictionary<JointFieldDef, double>();
        foreach (string key in KeysOf(project))
            if (leans.TryGetValue(key, out Dictionary<JointFieldDef, double>? lean))
                foreach (KeyValuePair<JointFieldDef, double> share in lean) scores[share.Key] = scores.GetValueOrDefault(share.Key) + share.Value;
        return scores;
    }

    /// <summary>The architect tab and the thing categories, with those above them, of each thing a project unlocks.</summary>
    static IEnumerable<string> KeysOf(ResearchProjectDef project)
    {
        if (unlocks == null || !unlocks.TryGetValue(project, out HashSet<Def>? defs)) yield break;
        foreach (Def def in defs)
        {
            if (def is BuildableDef { designationCategory: { } tab }) yield return "tab:" + tab.defName;
            if (def is ThingDef { thingCategories: { } of })
                foreach (ThingCategoryDef category in of.SelectMany(each => each.Parents.Prepend(each)).Distinct())
                    yield return "category:" + category.defName;
        }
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
    static string WordsOf(Def? def) => def == null ? " " : WordsOf(def.defName, def.label);

    /// <summary>Any text in the same form, such as a project's description (Radio 0.473.0).</summary>
    static string WordsOf(params string?[] texts)
    {
        var text = new StringBuilder(" ");
        foreach (string? from in texts)
        {
            char before = ' ';
            foreach (char each in from ?? "")
            {
                bool newWord = char.IsUpper(each) && char.IsLower(before);
                if ((!char.IsLetter(each) || newWord) && text[text.Length - 1] != ' ') text.Append(' ');
                if (char.IsLetter(each)) text.Append(char.ToLowerInvariant(each));
                before = each;
            }
            text.Append(' ');
        }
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
        text.AppendLine("* pinned by name; the rest by vote (scripts/joint-fields.py explain NAME shows each vote)");
        return text.ToString();
    }

    static string Mark(JointFieldFrom from) => from == JointFieldFrom.Pinned ? "*" : "";
}

using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>What is true when a town's researcher speaks on the net: who they are, what they are at, whether it is shared with the colony or wants somebody, and who spoke before them.</summary>
internal sealed record JointNetFacts(Settlement Town, JointResearcher Person, string Home, JointFieldDef? Field, ResearchProjectDef? Project, bool WithUs, bool Calls, bool Faint, string Other, bool SameField);

/// <summary>
/// The words on the research net (Radio 0.176.0; docs/development/radio-data-links.md, DL77): put together by the game's grammar, as the letters are
/// (<see cref="JointLetters"/>), from lines everybody may say and lines of each manner's own (<see cref="JointMannerDef.netWords"/>). The line said least often is said first.
/// </summary>
internal static class JointNetWords
{
    /// <summary>The parts of an evening, by the rule each begins with: whoever keeps the net opens it, each town says its piece, the keeper's own call, an answer to the colony, and the close.</summary>
    public const string Keeps = "r_keeps", Turn = "r_turn", Wanted = "r_wanted", Answer = "r_answer", Closes = "r_closes";
    const string OurWords = "r_ours";

    public static string Write(string part, JointNetFacts of, Dictionary<int, int> used)
    {
        GrammarRequest request = default;
        request.Includes.Add(JointResearchDefOf.PhobosRadio_NetWords);
        if (of.Person.Manner?.netWords is { } words) request.Includes.Add(words);
        var facts = new HashSet<string>();
        void Fact(string name, string? text)
        {
            if (!text.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, text));
        }
        string? thing = JointLetters.ThingOf(of.Project);
        JointPartner? partner = JointResearch.PartnerOf(of.Town);
        string colonist = of.WithUs ? partner?.lastColonist ?? "" : "";
        Fact("researcher", of.Person.Name);
        Fact("town", of.Town.Label);
        Fact("home", of.Home);
        Fact("field", of.Field?.label);
        Fact("project", of.Project?.label);
        Fact("thing", thing);
        Fact("colonist", colonist);
        Fact("other", of.Other);
        float warmth = GenTemperature.GetTemperatureFromSeasonAtTile(Find.TickManager.TicksAbs, of.Town.Tile);
        void Says(string name, bool is_) => request.Constants[name] = is_ ? "true" : "false";
        request.Constants["along"] = JointNetRule.Along(Find.TickManager.TicksAbs % GenDate.TicksPerQuadrum / (double)GenDate.TicksPerQuadrum).ToString();
        Says("known", partner is { Trust: >= 0.34f });
        Says("faint", of.Faint);
        Says("calls", of.Calls);
        Says("withUs", of.WithUs);
        Says("hasColonist", colonist.Length > 0);
        Says("hasField", of.Field != null);
        Says("hasProject", of.Project != null);
        Says("hasThing", thing != null);
        Says("hasOther", of.Other.Length > 0);
        Says("sameField", of.SameField);
        Says("cold", warmth < 0f);
        Says("hot", warmth > 30f);
        request.customizer = new JointLetters.Least(used, facts);
        return GrammarResolver.Resolve(part, request, "PhobosRadio research net").Trim();
    }

    /// <summary>What a colonist says for the colony.</summary>
    public static string Ours(string colonist, string home, ResearchProjectDef project, Dictionary<int, int> used)
    {
        GrammarRequest request = default;
        request.Includes.Add(JointResearchDefOf.PhobosRadio_NetWords);
        request.Rules.Add(new Rule_String("colonist", colonist));
        request.Rules.Add(new Rule_String("home", home));
        request.Rules.Add(new Rule_String("project", project.label));
        request.customizer = new JointLetters.Least(used, new HashSet<string> { "colonist", "home", "project" });
        return GrammarResolver.Resolve(OurWords, request, "PhobosRadio research net").Trim();
    }
}

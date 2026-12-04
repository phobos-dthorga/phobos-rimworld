using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Radio.Physics;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>What a note to a frenemy is told.</summary>
/// <param name="Before">What the other's last one was, or null for the first.</param>
/// <param name="Near">It is left for somebody at the same home, and not sent.</param>
/// <param name="About">What its reader has done lately, as the game's own tales have it.</param>
internal sealed record FrenemyFacts(string Reader, string Writer, FrenemyNote Note, FrenemyNote? Before, bool Near, PenPalStory About);

/// <summary>Frenemies' words (Radio 0.226.0; docs/development/radio-care-mail.md, CL40): the game's grammar, a pack in XML, and what the other has really done lately.</summary>
public static class FrenemyLetters
{
    /// <summary>How often each line has been used in this session.</summary>
    static readonly Dictionary<int, int> said = new();
    static readonly HashSet<string> facts = new() { "reader", "writer", "thing", "whom" };

    internal const string Root = "r_note";

    internal static string Write(RulePackDef words, FrenemyFacts of)
    {
        GrammarRequest request = default;
        request.Includes.Add(words);
        request.Rules.Add(new Rule_String("reader", of.Reader));
        request.Rules.Add(new Rule_String("writer", of.Writer));
        request.Rules.Add(new Rule_String("thing", of.About.Thing));
        request.Rules.Add(new Rule_String("whom", of.About.Whom));
        request.Constants["note"] = of.Note.ToString();
        request.Constants["before"] = of.Before?.ToString() ?? "None";
        request.Constants["near"] = of.Near ? "true" : "false";
        request.Constants["about"] = of.About.Topic;
        request.Constants["hasthing"] = of.About.Thing.Length > 0 ? "true" : "false";
        request.Constants["haswhom"] = of.About.Whom.Length > 0 ? "true" : "false";
        request.customizer = new JointLetters.Least(said, facts);
        return GrammarResolver.Resolve(Root, request, "PhobosRadio frenemy").Trim();
    }

    /// <summary>For testing: every sort of note, about everything.</summary>
    internal static string Samples(PenPalExtension rules)
    {
        if (rules.words is not { } words) return "";
        var text = new StringBuilder();
        foreach (FrenemyNote note in Enum.GetValues(typeof(FrenemyNote)))
            for (int i = -1; i < rules.topics.Count; i++)
            {
                string topic = i < 0 ? PenPalStory.Quiet : rules.topics[i].name;
                text.AppendLine("--- " + note + ", about " + topic).AppendLine(Write(words, new FrenemyFacts("Omega", "Ada", note, i % 2 == 0 ? null : (FrenemyNote)((i + 6) % 6), i % 3 != 0, new PenPalStory(topic, "steel sculpture", "Twik")))).AppendLine();
            }
        return text.ToString();
    }
}

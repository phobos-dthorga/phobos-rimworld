using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>How a letter's writer is. Read by name in the letters' words.</summary>
public enum PenPalMood { Low, Fair, Good }

/// <summary>What somebody has to tell: what it is about (<see cref="PenPalTopic.name"/>), with whom and what, and the mark that keeps it from being told twice.</summary>
internal sealed record PenPalStory(string Topic, string Thing = "", string Whom = "", string Mark = "")
{
    /// <summary>A loss, which no tale of the game's tells; and nothing much.</summary>
    internal const string Loss = "loss", Quiet = "quiet";
}

/// <summary>What a letter between two friends is told.</summary>
/// <param name="How">How they came to write, as the rules name it: stranger, healed, freed, traded, radio, visitor, family, partner or ours.</param>
/// <param name="First">The first this one writes to the other.</param>
/// <param name="Heard">What was in the other's last letter: a story's topic, an event's name in small letters, or none.</param>
/// <param name="Event">What this one brings, for one from out in the world.</param>
internal sealed record PenPalFacts(string Reader, string Writer, string Place, string Season, string How, bool First, int Stage, PenPalLove Love, PenPalMood Mood, string Heard, PenPalStory Story, PenPalEvent Event, string News);

/// <summary>
/// Friends' words (Radio 0.225.0; docs/development/radio-care-mail.md, CL36), put together by the game's grammar from a pack in XML and fed what is so: what really happened to whoever writes, in
/// the game's own tales of them, what the other wrote last, and how close the two are. A line comes back only when every other that fits has been used as often.
/// </summary>
public static class PenPalLetters
{
    /// <summary>How often each line has been used in this session.</summary>
    static readonly Dictionary<int, int> said = new();
    static readonly HashSet<string> facts = new() { "reader", "writer", "place", "season", "thing", "whom", "news" };

    /// <summary>By which part of the pack a letter begins: one of the colony's, one from out in the world, and one after the death of whoever it was for.</summary>
    internal const string Ours = "r_ours", Theirs = "r_theirs", Condoles = "r_condoles";

    internal static string Write(RulePackDef words, PenPalFacts of, string root)
    {
        GrammarRequest request = default;
        request.Includes.Add(words);
        request.Rules.Add(new Rule_String("reader", of.Reader));
        request.Rules.Add(new Rule_String("writer", of.Writer));
        request.Rules.Add(new Rule_String("place", of.Place));
        request.Rules.Add(new Rule_String("season", of.Season));
        request.Rules.Add(new Rule_String("thing", of.Story.Thing));
        request.Rules.Add(new Rule_String("whom", of.Story.Whom));
        request.Rules.Add(new Rule_String("news", of.News));
        request.Constants["how"] = of.How;
        request.Constants["first"] = of.First ? "true" : "false";
        request.Constants["stage"] = of.Stage.ToString();
        request.Constants["love"] = of.Love.ToString();
        request.Constants["mood"] = of.Mood.ToString();
        request.Constants["heard"] = of.Heard;
        request.Constants["topic"] = of.Story.Topic;
        request.Constants["hasthing"] = of.Story.Thing.Length > 0 ? "true" : "false";
        request.Constants["haswhom"] = of.Story.Whom.Length > 0 ? "true" : "false";
        request.Constants["event"] = of.Event.ToString();
        request.customizer = new JointLetters.Least(said, facts);
        return GrammarResolver.Resolve(root, request, "PhobosRadio pen pal").Trim();
    }

    /// <summary>The season where somebody lives, in the game's word for it.</summary>
    internal static string SeasonAt(PlanetTile tile) => GenDate.Season(Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(tile)).Label();

    // ---- What there is to tell ----

    /// <summary>
    /// What somebody would write about: the last thing the game remembers them by that was not written of yet, or nothing much. A walk over the game's tales, once for each letter.
    /// </summary>
    internal static PenPalStory StoryOf(Pawn writer, Pawn reader, PenPalExtension rules, ICollection<string> told)
    {
        PenPalStory? best = null;
        int age = (int)(rules.topicDays * GenDate.TicksPerDay);
        foreach (Tale tale in Find.TaleManager.AllTalesListForReading)
        {
            if (tale.def == null || tale.AgeTicks >= age || tale.DominantPawn != writer || rules.TopicOf(tale.def) is not { } topic) continue;
            string mark = "tale:" + tale.id;
            // What the two did together, the other knows.
            if (told.Contains(mark) || tale is Tale_DoublePawn { secondPawnData.pawn: { } with } && with == reader) continue;
            (age, best) = (tale.AgeTicks, new PenPalStory(topic, ThingOf(tale), WhomOf(tale), mark));
        }
        return best ?? new PenPalStory(PenPalStory.Quiet);
    }

    static string ThingOf(Tale tale) => (tale switch
    {
        Tale_SinglePawnAndDef { defData.def: { } def } => def.label,
        Tale_SinglePawnAndThing { thingData: { } thing } => thing.title.NullOrEmpty() ? thing.thingDef?.label : thing.title,
        Tale_DoublePawn { secondPawnData: { kind: { } kind } beast } when kind.race is { race.Humanlike: false } => beast.name is { Numerical: false } name ? name.ToStringShort : kind.label,
        _ => null,
    }) ?? "";

    static string WhomOf(Tale tale) => tale is Tale_DoublePawn { secondPawnData: { kind.race.race.Humanlike: true } other } ? other.name?.ToStringShort ?? "" : "";

    // ---- Testing ----

    /// <summary>For testing: both sides' letters about everything, at every closeness.</summary>
    internal static string Samples(PenPalExtension rules)
    {
        if (rules.words is not { } words) return "";
        var text = new StringBuilder();
        var topics = new List<string> { PenPalStory.Quiet, PenPalStory.Loss };
        foreach (PenPalTopic topic in rules.topics) topics.Add(topic.name);
        PenPalFacts facts = new("Omega", "Ada", "Saltmarsh", "autumn", "healed", false, 1, PenPalLove.None, PenPalMood.Fair, "none", new PenPalStory(PenPalStory.Quiet), PenPalEvent.News, RadioWorldNews.Everyday().Text);
        foreach (string how in new[] { "stranger", "healed", "freed", "traded", "radio", "visitor", "family", "partner", "ours" })
            text.AppendLine("--- one of ours, first letter, " + how).AppendLine(Write(words, facts with { First = true, Stage = 0, How = how }, Ours)).AppendLine();
        for (int i = 0; i < topics.Count; i++)
        {
            PenPalFacts told = facts with { Story = new PenPalStory(topics[i], "steel sculpture", "Twik"), Stage = i % 4, Mood = (PenPalMood)(i % 3) };
            text.AppendLine("--- one of ours, about " + topics[i]).AppendLine(Write(words, told, Ours)).AppendLine();
            text.AppendLine("--- the answer to it").AppendLine(Write(words, told with { Heard = topics[i], News = RadioWorldNews.Everyday().Text }, Theirs)).AppendLine();
        }
        foreach (PenPalEvent what in Enum.GetValues(typeof(PenPalEvent)))
            text.AppendLine("--- theirs: " + what).AppendLine(Write(words, facts with { Event = what, Heard = "quiet", Stage = 2 }, Theirs)).AppendLine();
        foreach (PenPalLove love in new[] { PenPalLove.Courting, PenPalLove.Sweethearts })
        {
            text.AppendLine("--- ours: " + love).AppendLine(Write(words, facts with { Love = love, Stage = 2, Heard = "news" }, Ours)).AppendLine();
            text.AppendLine("--- theirs: " + love).AppendLine(Write(words, facts with { Love = love, Stage = 2, Heard = "quiet" }, Theirs)).AppendLine();
        }
        text.AppendLine("--- after a death").AppendLine(Write(words, facts with { Stage = 2 }, Condoles));
        return text.ToString();
    }
}

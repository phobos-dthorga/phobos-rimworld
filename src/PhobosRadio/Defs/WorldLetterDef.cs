using System;
using System.Collections.Generic;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Who writes a letter of the world's: a town, somebody the colony has met, or a stranger.</summary>
public enum WorldWriter { Town, Met, Stranger }

/// <summary>
/// A letter the world writes to the colony of its own accord (Radio 0.196.0; docs/development/radio-mail.md, slice 5). Its words are a rule pack of its own; what it means, and
/// what can be answered, is its <see cref="workerClass"/>. A modder adds one in XML with a shipped worker and new words, or with a worker of their own.
/// </summary>
public class WorldLetterDef : Def
{
    public Type workerClass = typeof(WorldLetterWorker);
    public WorldWriter from;
    /// <summary>How likely it is to be the one written, among its writers' letters; nought for one that is written only when something has happened.</summary>
    public float weight = 1f;
    /// <summary>The fewest days between two of it.</summary>
    public float everyDays = 10f;
    public PhobosMailKindDef? kind;
    public MailGrade grade;
    public float kilobytes = 2f;
    /// <summary>Its words: r_subject and r_letter, and whatever else its worker writes later.</summary>
    public RulePackDef? words;
    /// <summary>What its worker tells the words, beside what every letter knows (writer, home, town, faction, weather): only these may stand in them.</summary>
    public List<string> facts = new();
    /// <summary>How long an answer is waited for once it has come, in days; nought for one that asks nothing.</summary>
    public float answerDays;
    /// <summary>How long after an answer something comes of it, in days.</summary>
    public FloatRange thenDays = new(1f, 3f);
    /// <summary>Goodwill with whoever wrote, for a friendly answer.</summary>
    public int goodwill;
    /// <summary>The silver it asks for.</summary>
    public IntRange silver;
    /// <summary>How often it is all true; it reads the same either way.</summary>
    public float trueChance = 1f;
    /// <summary>For one that turns out true: how many times over the silver comes back.</summary>
    public float returns = 5f;
    /// <summary>What it asks for or brings, one of these.</summary>
    public List<ThingDefCountRangeClass> things = new();
    /// <summary>What comes instead when it is true.</summary>
    public List<ThingDefCountRangeClass> trueThings = new();
    /// <summary>What it may be about: one is drawn, and its lines ask for it.</summary>
    public List<string> topics = new();
    /// <summary>How its people take it when it ends well, and when it does not.</summary>
    public ThoughtDef? gladThought, sorryThought;
    /// <summary>The quests one of which a map is, where the game has none of its own that traders pass on.</summary>
    public List<QuestScriptDef> leads = new();

    [Unsaved] WorldLetterWorker? worker;

    public WorldLetterWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<WorldLetterWorker>(workerClass, typeof(WorldLetterWorker));
            worker.Def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<WorldLetterWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        if (words == null) yield return "it has no words";
        if (kind == null) yield return "it has no kind of message";
        if (trueChance is < 0f or > 1f) yield return "trueChance is a share from 0 to 1";
    }
}

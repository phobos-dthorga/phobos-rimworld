using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// A step of the setup wizard: a subject players think in, such as vehicles and travel or trade and towns, whose questions may come from
/// any of our mods (round two; the owner's card of 10 Dec 2026, "by topic"). A topic with no question to ask is passed over.
/// </summary>
public class PhobosSetupTopicDef : Def
{
    /// <summary>Where the step sits among the others (100).</summary>
    public float order = 100f;
}

/// <summary>
/// One question of the setup wizard (round two; docs/development/first-load-setup-wizard.md, the owner's cards of 10 Dec 2026). Its
/// <c>label</c> is the question in plain words, its <c>description</c> a line under it. It is asked only when the mods it names are loaded
/// and the earlier answers it waits on were given: that is the wizard's pathway. Each answer sets registered settings
/// (<see cref="SetupSettings"/>), or nothing at all, when it only leads on. A question that names one <c>setting</c> instead of answers
/// offers that setting's own options.
/// </summary>
public class PhobosSetupQuestionDef : Def
{
    public PhobosSetupTopicDef? topic;
    /// <summary>Where it sits in its topic (100).</summary>
    public float order = 100f;
    /// <summary>
    /// One of the fifteen or so that change a colony most, asked on the short way too (slice wz-s1, the owner's card of 31 Dec 2026, "Short or
    /// full"). Any other is answered by the play style there, and the last step says how many were.
    /// </summary>
    public bool main;
    /// <summary>Raise it when the question or its answers change, so players who answered an older one are asked again (1).</summary>
    public int version = 1;
    /// <summary>Asked only while every one of these mods is loaded, by package ID.</summary>
    public List<string> whenMods = new();
    /// <summary>Asked only while at least one of these is loaded, when any is named.</summary>
    public List<string> whenAnyMod = new();
    /// <summary>Never asked while one of these is loaded.</summary>
    public List<string> unlessMods = new();
    /// <summary>Asked only when each of these earlier questions was given one of the answers named.</summary>
    public List<SetupWhen> whenAnswers = new();
    /// <summary>The short form: one registered setting, whose own options are the answers.</summary>
    public string? setting;
    /// <summary>For the short form, the option the gentle and the harsh play styles pick; the standard style picks the setting's default.</summary>
    public string? gentle;
    public string? harsh;
    /// <summary>The answers, when it is not the short form.</summary>
    public List<SetupAnswer> answers = new();
    /// <summary>How much the player may lose when it is on, as its design record grades it: low, moderate or high. Shown beside the question.</summary>
    public string? risk;

    /// <summary>The answer keys as the pathway check reads them; the short form's keys are known only once its setting is registered.</summary>
    public List<string> AnswerKeys() =>
        setting is { } id ? SetupSettings.Get(id)?.Options.ToList() ?? new List<string>() : answers.Select(a => a.key).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (topic == null) yield return "has no topic";
        if (setting.NullOrEmpty() == (answers.Count == 0)) yield return "needs either one setting or a list of answers, not both or neither";
        if (setting.NullOrEmpty() && (gentle != null || harsh != null)) yield return "gentle and harsh are for a question with one setting; tag its answers' styles instead";
        if (answers.Count is 1 or > MaxAnswers) yield return "has " + answers.Count + " answers: a question offers 2 to " + MaxAnswers;
        if (risk != null && !Risks.Contains(risk)) yield return "risk " + risk + " is not one of " + string.Join(", ", Risks);
        var keys = new HashSet<string>();
        foreach (SetupAnswer answer in answers)
        {
            if (answer.key.NullOrEmpty()) yield return "an answer has no key";
            else if (!keys.Add(answer.key)) yield return "two answers have the key " + answer.key;
            if (answer.label.NullOrEmpty()) yield return "answer " + answer.key + " has no label";
            foreach (string style in answer.styles)
                if (!SetupRule.Styles.Contains(style)) yield return "answer " + answer.key + " names style " + style + ", not one of " + string.Join(", ", SetupRule.Styles);
            foreach (SetupValue value in answer.sets)
                if (value.setting.NullOrEmpty() || value.value.NullOrEmpty()) yield return "answer " + answer.key + " sets a value with no setting or no value";
        }
        if (answers.Count(a => a.recommended) > 1) yield return "recommends more than one answer";
        foreach (SetupWhen when in whenAnswers)
            if (when.question.NullOrEmpty() || when.answers.Count == 0) yield return "waits on an earlier question without naming it and an answer";
    }

    /// <summary>A question offers two to this many answers: more than four is a list nobody reads.</summary>
    public const int MaxAnswers = 4;
    /// <summary>The risk grades the design rule gives (external/phobos-modkit/rules/designs.md).</summary>
    public static readonly string[] Risks = { "low", "moderate", "high" };
}

/// <summary>An earlier question and the answers to it that lead on to this one.</summary>
public class SetupWhen
{
    /// <summary>The earlier question's defName.</summary>
    public string question = "";
    public List<string> answers = new();
}

/// <summary>One answer to a question: what it is called, what it means, the styles that pick it, and the settings it sets.</summary>
public class SetupAnswer
{
    /// <summary>Its name, as a later question's <see cref="SetupWhen"/> and the player's remembered answers name it.</summary>
    public string key = "";
    [MustTranslate] public string label = "";
    [MustTranslate] public string? description;
    /// <summary>The play styles that pick it: gentle, standard or harsh.</summary>
    public List<string> styles = new();
    public bool recommended;
    /// <summary>The settings it sets, each to a value; none when it only leads on to other questions.</summary>
    public List<SetupValue> sets = new();
}

/// <summary>One setting's value in an answer: the setting's ID and its value's key ("true", "false", an option's name).</summary>
public class SetupValue
{
    public string setting = "";
    public string value = "";
}

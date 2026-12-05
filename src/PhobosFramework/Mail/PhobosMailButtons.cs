using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// A button under letters that are somebody else's (Framework 0.471.0; docs/development/radio-care-mail.md, CL43): under which kinds, and what it does. Its label is the button's, its description
/// what the mouse over it says. What a kind of your own can do is its own <see cref="PhobosMailWorker"/>'s.
/// </summary>
public class PhobosMailButtonDef : Def
{
    public Type workerClass = typeof(PhobosMailButton);
    /// <summary>The kinds of letter it stands under; none for every letter.</summary>
    public List<PhobosMailKindDef> kinds = new();
    /// <summary>Where it stands among the others of its sort, lowest first. Those of the letter's own kind always come first.</summary>
    public int order;

    [Unsaved] PhobosMailButton? worker;

    public PhobosMailButton Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (PhobosMailButton)Activator.CreateInstance(workerClass)!;
            worker.Def = this;
            return worker;
        }
    }

    public bool Fits(PhobosMessage message) => kinds.Count == 0 || message.kind != null && kinds.Contains(message.kind);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (workerClass.IsAbstract || !typeof(PhobosMailButton).IsAssignableFrom(workerClass)) yield return $"{workerClass} is not a PhobosMailButton that does something";
        if (label.NullOrEmpty()) yield return "a button needs a label";
    }
}

/// <summary>What a button under somebody else's letters does. Asked when a letter is opened and now and then while it is, so nothing here searches the map.</summary>
public abstract class PhobosMailButton
{
    public PhobosMailButtonDef Def { get; internal set; } = null!;

    /// <summary>Whether it stands under this letter at all. Where it could be pressed at another time, show it and say why not now.</summary>
    public virtual bool Shown(PhobosMessage message) => true;

    /// <summary>Why it cannot be pressed now, in the player's words, or null.</summary>
    public virtual string? Refusal(PhobosMessage message) => null;

    public virtual string Label(PhobosMessage message) => Def.LabelCap;
    public virtual string? Tip(PhobosMessage message) => Def.description;

    public abstract void Press(PhobosMessage message);
}

/// <summary>All that can be done about a letter: by its own kind, and by whatever else has a button for it.</summary>
public static class MailButtons
{
    static List<PhobosMailButtonDef>? ordered;

    public static List<MailAction> For(PhobosMessage message)
    {
        var all = new List<MailAction>();
        if (message.kind is { } kind) all.AddRange(OthersCode.Ask(kind, () => kind.Worker.Actions(message).ToList(), new List<MailAction>()));
        foreach (PhobosMailButtonDef def in ordered ??= DefDatabase<PhobosMailButtonDef>.AllDefsListForReading.OrderBy(static def => def.order).ToList())
            if (def.Fits(message) && OthersCode.Ask(def, () => ActionOf(def, message), null) is { } action) all.Add(action);
        return all;
    }

    static MailAction? ActionOf(PhobosMailButtonDef def, PhobosMessage message) => !def.Worker.Shown(message) ? null
        : new MailAction(def.Worker.Label(message), () => Press(def, message), def.Worker.Refusal(message), def.Worker.Tip(message));

    static void Press(PhobosMailButtonDef def, PhobosMessage message)
    {
        if (OthersCode.Run(def, () => def.Worker.Press(message)) && Seen.Wants("framework.mail-button", null, def.defName)) Seen.Note("framework.mail-button", null, message.subject, def.defName);
    }
}

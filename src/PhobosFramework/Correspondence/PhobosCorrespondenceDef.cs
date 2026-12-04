using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Correspondence;

/// <summary>How close two people who write to each other have come: the least trust it takes, and what it is called.</summary>
public class PhobosCorrespondenceStage
{
    public float trust;
    [MustTranslate] public string label = "";
}

/// <summary>
/// One kind of writing to each other (Framework 0.467.0; docs/development/radio-care-mail.md, CL6): a counsellor and a patient, and later friends by letter and frenemies. Nothing here is about
/// radio, therapy or friendship. What XML cannot say is its <see cref="workerClass"/>; another mod adds a kind with a Def and, if it does something new, a worker of its own.
/// </summary>
public class PhobosCorrespondenceDef : Def
{
    public Type workerClass = typeof(PhobosCorrespondenceWorker);
    /// <summary>How many of this kind one of the colony's people may have, and how many the whole colony may; 0 for no limit.</summary>
    public int mostEach, mostInAll;
    /// <summary>How much closer one exchange brings two people, on a scale of 0 to 1.</summary>
    public float trustEachTime = 0.1f;
    /// <summary>How close they may come, the least trust first.</summary>
    public List<PhobosCorrespondenceStage> stages = new();

    /// <summary>
    /// Whether people take it up with nobody asking (Framework 0.469.0). Such a kind gets a switch in the settings (<see cref="switchLabel"/>, <see cref="switchTip"/>), a choice for each
    /// person in the window of who writes, and, once a game hour for each home while it is on, its worker's <see cref="PhobosCorrespondenceWorker.Look"/>.
    /// </summary>
    public bool byThemselves;
    /// <summary>Its switch, as the settings show it, and what the mouse over it says.</summary>
    [MustTranslate] public string switchLabel = "";
    [MustTranslate] public string switchTip = "";
    /// <summary>Whether its switch starts on.</summary>
    public bool onAtFirst = true;
    /// <summary>Whether it also goes between the colony's own homes, so that "only our own people" is a choice for somebody.</summary>
    public bool ownPeopleToo = true;
    /// <summary>The folder its letters come to: the button for who writes stands beside that folder.</summary>
    public Mail.PhobosMailFolderDef? folder;

    /// <summary>Its switch. Kept in the Framework's settings under its defName, for every mod's kinds alike; one never touched is as <see cref="onAtFirst"/> says.</summary>
    public bool On
    {
        get => !byThemselves || (FrameworkMod.Settings.correspondenceSwitches.TryGetValue(defName, out bool on) ? on : onAtFirst);
        set
        {
            if (value == onAtFirst) FrameworkMod.Settings.correspondenceSwitches.Remove(defName);
            else FrameworkMod.Settings.correspondenceSwitches[defName] = value;
        }
    }

    [Unsaved] PhobosCorrespondenceWorker? worker;
    [Unsaved] List<float>? from;

    public PhobosCorrespondenceWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (PhobosCorrespondenceWorker)Activator.CreateInstance(workerClass)!;
            worker.Def = this;
            return worker;
        }
    }

    internal IReadOnlyList<float> StagesFrom => from ??= stages.Select(static stage => stage.trust).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(PhobosCorrespondenceWorker).IsAssignableFrom(workerClass)) yield return workerClass + " is not a PhobosCorrespondenceWorker";
        if (trustEachTime < 0f) yield return "an exchange cannot take trust away: a worker does that where it is due";
        if (byThemselves && (switchLabel.NullOrEmpty() || switchTip.NullOrEmpty())) yield return "people take it up by themselves, so it needs a switchLabel and a switchTip for the settings";
        for (int i = 1; i < stages.Count; i++)
            if (stages[i].trust <= stages[i - 1].trust) yield return "the stages go from the least trust to the most";
    }
}

/// <summary>
/// What a kind of correspondence does that XML cannot say. On its own it does nothing but end when one of the two is gone. The kinds we ship are ordinary workers with no private way in.
/// <para>Everything here is asked from the game's tick. One that throws is named once in the log and its kind is left alone for the rest of the session; the other kinds go on.</para>
/// </summary>
public class PhobosCorrespondenceWorker
{
    public PhobosCorrespondenceDef Def { get; internal set; } = null!;

    /// <summary>Whether these two may not write to each other any more. One of the colony's who has died or left, or a far one who has died, always ends it.</summary>
    public virtual bool Ends(PhobosCorrespondence pair) => false;

    /// <summary>It has ended, and is out of the list already.</summary>
    public virtual void Ended(PhobosCorrespondence pair) { }

    /// <summary>The time set in <see cref="PhobosCorrespondence.dueAt"/> has come: set another, or it is asked no more.</summary>
    public virtual void Due(PhobosCorrespondence pair) { }

    /// <summary>
    /// Once a game hour for each home of the colony, only for a kind people take up by themselves and only while its switch is on (Framework 0.469.0). Keep what is done here small and
    /// the same however many people there are, and ask <see cref="Correspondences.May"/> for each of them.
    /// </summary>
    public virtual void Look(Map home) { }

    /// <summary>What it is doing at this home, or what keeps it from doing anything, in a sentence; "" for nothing to say. Shown in the window of who writes.</summary>
    public virtual string Doing(Map home) => "";
}

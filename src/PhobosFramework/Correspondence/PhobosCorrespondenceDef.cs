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
}

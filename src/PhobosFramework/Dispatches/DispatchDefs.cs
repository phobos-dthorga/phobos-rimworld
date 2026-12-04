using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// A kind of dispatch (Framework 0.448.0; docs/development/faction-dispatches.md): one faction sends goods to a place when asked. Who may be asked, what it costs, how long it
/// takes, what there is to choose from, and its words are here, so a kind that offers a choice of goods is XML alone. One that works out what to send names a worker of its own.
/// </summary>
public class PhobosDispatchDef : Def
{
    /// <summary>What makes its offers. The default gives one for each of <see cref="choices"/>.</summary>
    public Type workerClass = typeof(DispatchWorker_Choices);
    /// <summary>Whether only an ally may be asked; else anybody not hostile.</summary>
    public bool alliesOnly = true;
    public TechLevel minTechLevel = TechLevel.Industrial;
    /// <summary>The goodwill asking costs over a comms console.</summary>
    public int goodwill = 15;
    /// <summary>How long before the same faction may be asked for this again, in ticks.</summary>
    public int cooldownTicks = GenDate.TicksPerDay;
    /// <summary>How long it takes to come, in ticks.</summary>
    public IntRange delayTicks = new(5000, 10000);
    /// <summary>What there is to choose from.</summary>
    public List<DispatchChoice> choices = new();

    /// <summary>The offer on a call; {GOODWILL} is the price.</summary>
    [MustTranslate] public string optionText = "";
    /// <summary>The page the offer opens; {FACTION} and {VALUE}.</summary>
    [MustTranslate] public string askText = "";
    /// <summary>What they say once asked; {FACTION}.</summary>
    [MustTranslate] public string sentText = "";
    [MustTranslate] public string letterLabel = "";
    /// <summary>The letter as it comes; {FACTION} and {WHAT}. How it comes down is the courier's own sentence after it.</summary>
    [MustTranslate] public string letterText = "";

    DispatchWorker? worker;

    public DispatchWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (DispatchWorker)Activator.CreateInstance(workerClass)!;
            worker.def = this;
            return worker;
        }
    }

    public DispatchChoice? Choice(string key) => choices.Find(c => c.key == key);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(DispatchWorker).IsAssignableFrom(workerClass) || workerClass.IsAbstract) yield return "workerClass is not a DispatchWorker that can be made";
        if (goodwill < 0) yield return "goodwill must not be below 0";
        if (workerClass == typeof(DispatchWorker_Choices) && choices.Count == 0) yield return "it offers nothing: it has no choices";
        var keys = new HashSet<string>();
        foreach (DispatchChoice choice in choices)
        {
            if (choice.key.NullOrEmpty() || !keys.Add(choice.key)) yield return "each choice needs a key of its own: '" + choice.key + "'";
            if (choice.goods.Count == 0) yield return "the choice '" + choice.key + "' sends nothing";
        }
    }
}

/// <summary>One thing to choose on a dispatch's page: a load of about so much silver's worth.</summary>
public class DispatchChoice
{
    /// <summary>Its name in saves; never shown.</summary>
    [TranslationHandle] public string key = "";
    [MustTranslate] public string label = "";
    public float valueSilver = 800f;
    public List<DispatchGood> goods = new();
}

/// <summary>One thing in a load, and its share of the load's value.</summary>
public class DispatchGood
{
    public ThingDef thing = null!;
    public float share = 1f;
}

/// <summary>
/// A way to get there (Framework 0.448.0): what brings goods to a place. Every one that can is considered, the lowest <see cref="order"/> first, so another mod's way
/// is a Def and a worker, and works for every kind of dispatch.
/// </summary>
public class PhobosCourierDef : Def
{
    public Type workerClass = typeof(DispatchCourier_DropPods);
    public int order = 100;
    /// <summary>Whether it goes to places on the planet's ground, and to places in space.</summary>
    public bool ground = true;
    public bool space;
    /// <summary>How it comes down, a whole sentence for the letter.</summary>
    [MustTranslate] public string arrivalText = "";

    DispatchCourier? worker;

    public DispatchCourier Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = (DispatchCourier)Activator.CreateInstance(workerClass)!;
            worker.def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(DispatchCourier).IsAssignableFrom(workerClass) || workerClass.IsAbstract) yield return "workerClass is not a DispatchCourier that can be made";
        if (!ground && !space) yield return "it goes nowhere: neither ground nor space";
    }
}

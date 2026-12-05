using System;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Radio;

/// <summary>
/// One kind of thing a town asks for in return for its research notes (Radio 0.165.0; docs/development/radio-data-links.md, DL67). What counts is its worker's: a
/// modder adds a kind with a Def alone where one of the workers there are will do (<see cref="JointAskWatch"/> keeps a log while any of <see cref="things"/> has
/// power), and writes a <see cref="JointAskWorker"/> of their own where not.
/// <para>The texts may use {RESEARCHER}, {TOWN}, {ASKED} (what it is: "rice", "Mako, your husky", "2 days"), {AMOUNT} (all of it), {LEFT} (what is left of it) and,
/// in <see cref="metText"/>, {HELPER} (who did the last of it).</para>
/// </summary>
public class JointAskDef : Def
{
    public Type workerClass = typeof(JointAskWatch);
    /// <summary>How often it is asked for, beside the others.</summary>
    public float commonality = 1f;
    /// <summary>The same when a town asks of its own accord, and not in return for notes (Radio 0.171.0); below nought it is as often as in return.</summary>
    public float firstCommonality = -1f;
    /// <summary>The fields it suits, by name; with none, it suits any. A town good at none of them asks for it far less often.</summary>
    public List<string> fields = new();
    /// <summary>The least the notes must have saved, in hours of the home's best researcher, for this to be asked in return.</summary>
    public float leastHoursSaved;
    /// <summary>How big it is, in kilobytes, going up with the next papers.</summary>
    public float kilobytes;
    /// <summary>Only a town with a radio can make use of it, and it cannot be read out by voice (Radio 0.168.0): a picture, or a log of echoes.</summary>
    public bool needsRadio;
    /// <summary>How many rounds may still go while it is not met. Nought: the next one waits for it.</summary>
    public int patience;

    /// <summary>For a log: the most hours it is kept, and the things one of which must have power meanwhile, by name. With none, the station alone must work.</summary>
    public float hours = 24f;
    public List<string> things = new();

    /// <summary>For samples: what they are worth together, in silver, how many at most, and how far away the town may be, in tiles.</summary>
    public float worth = 40f;
    public int most = 25;
    public float mostTiles = 60f;

    /// <summary>The line under the letter that says it plainly, in return for notes or not.</summary>
    [MustTranslate] public string asksText = "";
    /// <summary>What is still to be done, for the window; and the same when nothing can go on just now.</summary>
    [MustTranslate] public string waitText = "";
    [MustTranslate] public string stoppedText = "";
    [MustTranslate] public string metText = "";
    /// <summary>How the researcher asks for it: lines for the symbol ask, which may use [asked] and [count]. One that speaks of a return asks first==false (Radio 0.171.0).</summary>
    public RulePackDef? words;
    /// <summary>How the next letter thanks for it: lines for the symbol thanks, which may use [gave], [helper] (hasHelper) and [noted] (hasNoted).</summary>
    public RulePackDef? thanks;

    public float Commonality(bool first) => first && firstCommonality >= 0f ? firstCommonality : commonality;

    JointAskWorker? worker;
    public JointAskWorker Worker
    {
        get
        {
            if (worker != null) return worker;
            worker = DefWorkers.Make<JointAskWorker>(workerClass, typeof(JointAskWatch));
            worker.Def = this;
            return worker;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<JointAskWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        if (words == null || thanks == null) yield return "an ask needs its words and its thanks";
        if (asksText.NullOrEmpty() || waitText.NullOrEmpty() || metText.NullOrEmpty()) yield return "an ask needs asksText, waitText and metText";
    }
}

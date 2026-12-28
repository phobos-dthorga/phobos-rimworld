using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A kind of joint paper (Radio 0.583.0; docs/development/research-letters-and-payback.md, RW24): when it is written and what its words are. Before, there were three in code. A
/// modder adds one in XML, or with a worker of their own. Saves hold its defName.
/// </summary>
public class JointPaperKindDef : Def
{
    public Type workerClass = typeof(JointPaperKindWorker);
    /// <summary>Where it stands among the papers on one project, lowest first.</summary>
    public int order;
    /// <summary>It is written once a project shared with a town has come this far when notes are read in, as a part of its cost; nought for one that something else writes.</summary>
    public float writtenAt;
    /// <summary>It comes with a town's last word on a finished project.</summary>
    public bool withLastWord;
    /// <summary>What its title and summary are put together from (r_title and r_summary); none for the pack the first three share.</summary>
    public RulePackDef? words;
    /// <summary>What its words ask with stage==, so that one pack may serve several kinds; they may ask kind== with its defName as well.</summary>
    public int stage;
    /// <summary>It leaves a question open that somewhere in this world could answer (Radio 0.586.0, RW22); and it thanks those who helped away from the bench (RW27).</summary>
    public bool leavesQuestion, thanksHelpers;

    [Unsaved] JointPaperKindWorker? worker;
    static List<JointPaperKindDef>? inOrder;

    public JointPaperKindWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(JointPaperKindWorker), this, static (w, d) => w.Def = d);

    public static List<JointPaperKindDef> InOrder => inOrder ??= DefDatabase<JointPaperKindDef>.AllDefsListForReading.OrderBy(each => each.order).ThenBy(each => each.defName).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<JointPaperKindWorker>(workerClass) is { } problem) yield return problem;
        if (label.NullOrEmpty()) yield return "a kind of paper needs a label: it is what the lists of papers call it";
        if (writtenAt is < 0f or > 1f) yield return "writtenAt is a part of a project, from 0 to 1";
        if (words == null && stage is < 0 or > 2) yield return "with no words of its own it uses the first three's, which know only the stages 0, 1 and 2";
    }
}

/// <summary>What a kind of paper does. The first three use it as it is.</summary>
public class JointPaperKindWorker
{
    public JointPaperKindDef Def = null!;

    /// <summary>Whether one is due now, each once a game for a project: when a town's notes have been read in and the project has come to <paramref name="part"/> of its cost, or with
    /// the town's last word on it (<paramref name="last"/>).</summary>
    public virtual bool Due(JointPartner partner, ResearchProjectDef project, float part, bool last) => last ? Def.withLastWord : Def.writtenAt > 0f && part >= Def.writtenAt;

    /// <summary>One is about to be written (Radio 0.586.0): give the paper whatever only this kind has.</summary>
    public virtual void Prepare(JointPaper paper, JointPartner partner, ResearchProjectDef project, Map home) { }

    /// <summary>What its own words may use or ask beside what every paper knows.</summary>
    public virtual void Tell(JointPaper paper, LetterTold told) { }

    /// <summary>One has been written, and waits to be printed (Radio 0.586.0).</summary>
    public virtual void Written(JointPaper paper, JointPartner partner, Map home) { }
}

/// <summary>
/// A way a round of joint research goes to a town (Radio 0.583.0; RW24's ways of a round): by mail, by a visitor's voice, or in a case by road; before, a fixed list in code. Saves
/// hold its defName. A round whose way is a mod's that has gone is taken back, and its bench work goes with the next.
/// </summary>
public class JointWayDef : Def
{
    public Type? workerClass;
    /// <summary>The order in which the ways are tried and shown, lowest first.</summary>
    public int order;
    /// <summary>Rounds may go by it with nobody asked. One without this is the player's to choose.</summary>
    public bool byItself;
    /// <summary>What the letters ask with way==, and what the test notes call it.</summary>
    public string said = "";
    /// <summary>It is read out: a picture or a log of echoes cannot go by it.</summary>
    public bool readOut;
    /// <summary>How big a letter with no papers is, that a town sends by it; nought where nothing carries it as data.</summary>
    public float letterKilobytes;

    [Unsaved] JointWayWorker? worker;
    static List<JointWayDef>? inOrder;

    public JointWayWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.Def = d);

    public static List<JointWayDef> InOrder => inOrder ??= DefDatabase<JointWayDef>.AllDefsListForReading.OrderBy(each => each.order).ThenBy(each => each.defName).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<JointWayWorker>(workerClass) is { } problem) yield return problem;
        if (said.NullOrEmpty()) yield return "a way needs 'said', which the letters ask for with way==";
    }
}

/// <summary>What a way does with a round. A way of another mod's either hands the round to one of ours, or keeps it at <see cref="JointRoundStage.Going"/> and moves it on each hour.</summary>
public abstract class JointWayWorker
{
    public JointWayDef Def = null!;

    /// <summary>The most work one round holds by it; null for as much as a satellite takes.</summary>
    public virtual double? MostWork => null;
    /// <summary>Whether so small a load is all it takes that a round goes as soon as that is there; else as soon as a round by mail would.</summary>
    public virtual bool Small => false;
    /// <summary>Whether rounds go to this town by it unless the player says otherwise.</summary>
    public virtual bool Usual(Settlement? town) => false;
    /// <summary>Whether a letter that town writes of its own accord could come to a home by it now.</summary>
    public virtual bool Writes(Map home, Settlement town) => false;
    /// <summary>Why a round that is ready cannot go by it now, in words, or null.</summary>
    public abstract string? Refusal(JointPartner partner, ResearchProjectDef project, Map home, Settlement town);
    /// <summary>Sends a round on its way: gives it a stage, and whatever it goes by. False when nothing went.</summary>
    public abstract bool SetOut(JointPartner partner, JointRound round, ResearchProjectDef project, Map home, Settlement town);
    /// <summary>What the player is told of a round that has set out.</summary>
    public abstract string SentText(JointPartner partner, JointRound round);
    /// <summary>How long a round of that much work would be away, in hours; null when it could not go by it at all.</summary>
    public abstract double? Hours(double work, double cost, Map home, Settlement town);
    /// <summary>The same in words, for the list of ways: "by mail, about 2 days".</summary>
    public abstract string HoursText(string time);
    /// <summary>What the postmark says of a letter that came by it.</summary>
    public abstract PhobosMailWayDef Postmark(Map home, Settlement town);
    /// <summary>What a letter that a town wrote by it is told of in the log and the mail.</summary>
    public abstract string WroteText(string researcher, string town);
    /// <summary>The tip of the button that sends a round by it.</summary>
    public abstract string SendTip(string researcher, string town);
    /// <summary>An hour of a round this way keeps itself (<see cref="JointRoundStage.Going"/>): move it on, and call <see cref="JointJourneys.Arrived"/> once the town has it.</summary>
    public virtual void Hour(JointPartner partner, JointRound round) { }
    /// <summary>What such a round waits for, in words.</summary>
    public virtual string WaitText(JointPartner partner, JointRound round) => "";
}

/// <summary>When a town may pay the colony back for a project done together.</summary>
public enum JointPaybackWhen
{
    /// <summary>The project is finished.</summary>
    Finished,
    /// <summary>The town's last word on it is home, just before its letter is written.</summary>
    LastWord,
}

/// <summary>A project done with a town, as those who pay for it are asked.</summary>
public sealed class JointDone(JointPartner partner, ResearchProjectDef project, Map? home)
{
    public JointPartner Partner => partner;
    public ResearchProjectDef Project => project;
    /// <summary>The home it was done from; null while the colony has none standing.</summary>
    public Map? Home => home;
    /// <summary>A paper comes with the letter, which then speaks of it.</summary>
    public bool Paper { get; set; }
}

/// <summary>
/// Something a town gives back for a project done together (Radio 0.583.0; RW37), beside the points and the letter every round brings: its thanks, what its own people learnt, a paper.
/// Before, these were fixed in code. Each has a worker that asks the town whether it has it. <b>Nothing is paid because a letter was opened, and no payment makes value from
/// nothing</b> (RW38): what is given comes from the town's own state or from bench work that was measured.
/// </summary>
public class JointPaybackDef : Def
{
    public Type? workerClass;
    public JointPaybackWhen when;
    /// <summary>The order they are asked in, lowest first.</summary>
    public int order;

    [Unsaved] JointPaybackWorker? worker;
    static List<JointPaybackDef>? inOrder;

    public JointPaybackWorker Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.Def = d);

    public static List<JointPaybackDef> InOrder => inOrder ??= DefDatabase<JointPaybackDef>.AllDefsListForReading.OrderBy(each => each.order).ThenBy(each => each.defName).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<JointPaybackWorker>(workerClass) is { } problem) yield return problem;
    }
}

public abstract class JointPaybackWorker
{
    public JointPaybackDef Def = null!;

    /// <summary>Whether this town has it to give, by what it really is and holds now.</summary>
    public virtual bool Has(JointDone done) => true;
    /// <summary>Gives it. What to say of it, a sentence or two, or "" where something else says it.</summary>
    public abstract string Give(JointDone done);
}

/// <summary>What a town pays, whichever kinds there are.</summary>
public static class JointPaybacks
{
    /// <summary>Asks every kind due now, in order, and has each that the town can give, given. What to tell the player, with a space or a blank line before it as <paramref name="between"/> says; "" for nothing.</summary>
    internal static string Pay(JointPaybackWhen when, JointDone done, string between)
    {
        string told = "";
        foreach (JointPaybackDef each in JointPaybackDef.InOrder)
        {
            if (each.when != when) continue;
            JointPaybackDef kind = each;
            string words = Phobos.Framework.OthersCode.Ask(kind, () => kind.Worker.Has(done) ? kind.Worker.Give(done) ?? "" : "", "");
            if (words.Length > 0) told += between + words;
        }
        return told;
    }
}

[DefOf]
public static class JointKindDefOf
{
    public static JointWayDef PhobosRadio_RoundByMail = null!;
    public static JointWayDef PhobosRadio_RoundByVoice = null!;
    public static JointWayDef PhobosRadio_RoundByRoad = null!;

    static JointKindDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(JointKindDefOf));
}

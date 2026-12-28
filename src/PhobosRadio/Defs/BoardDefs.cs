using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>A part of the towns' notice boards (Radio 0.590.0; RW29): for sale, wanted, lost and found. Its order is where it stands, on the screen and in the paper.</summary>
public class BoardSectionDef : Def
{
    public int order;
    public Color colour = Color.white;
}

/// <summary>
/// A kind of notice on the towns' boards (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW29). Its worker says who has one up, and what is so; its words are a rule pack that begins at
/// r_notice. <b>A notice tells only what its poster can know</b>, and how old that is. A modder adds one in XML with a shipped worker and new words, or with a worker of their own.
/// </summary>
public class BoardNoticeDef : Def
{
    public BoardSectionDef? section;
    public Type workerClass = typeof(BoardNoticeWorker);
    /// <summary>Its words, from r_notice on. They may use [town], [faction], [season], what the worker tells, and ask for (topic==...) and what else the worker says.</summary>
    public RulePackDef? words;
    /// <summary>What its worker tells the words, beside what every notice knows: only these may stand in them.</summary>
    public List<string> facts = new();
    /// <summary>How long it hangs, in days from what it tells of.</summary>
    public int keepDays = TownBoardRule.Hangs;
    /// <summary>What it is about: for a town's own news, which of its truths (<see cref="TownTruths.Topics"/>); for a small notice, one of these is chosen by the town and the day.</summary>
    public List<string> topics = new();
    /// <summary>For news of other towns: which of the things that happen it tells.</summary>
    public List<GazetteKind> events = new();

    [Unsaved] BoardNoticeWorker? worker;

    public BoardNoticeWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(BoardNoticeWorker), this, static (w, d) => w.Def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<BoardNoticeWorker>(workerClass) is { } problem) yield return problem;
        if (section == null) yield return "it has no section";
        if (words == null) yield return "it has no words";
        if (keepDays < 1) yield return "keepDays is a day or more";
    }
}

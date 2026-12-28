using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Framework.Items;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What a paper says of itself when it is written, all of it kept, so that it reads the same when its project, its town or its authors are gone.</summary>
public sealed record JointPaperFacts(JointPaperKindDef Kind, string ProjectName, string ProjectLabel, JointFieldDef? Field, string Home, string HomeAuthor, string HomeAuthorId, string Town,
    string TownAuthor, string Faction, TechLevel Tech, Color Colour, bool Gilt, long At, int Seed);

/// <summary>
/// A paper two researchers wrote together, one here and one in a far town (Radio 0.161.0; docs/development/radio-data-links.md, DL68; the owner's idea): the game's own
/// book, so it stands on a shelf and is read as one. Its words are put together when it is written and kept; its figure is drawn from its seed. Read through for the
/// first time, it gives a small start to other research in its field, once.
/// </summary>
public class JointPaper : Book, IPhobosStudyProgress
{
    JointPaperKindDef? kind;
    string kindLabel = "";
    string projectName = "", projectLabel = "?", home = "?", homeAuthor = "?", homeAuthorId = "", town = "?", townAuthor = "?", faction = "";
    JointFieldDef? inField;
    TechLevel tech = TechLevel.Industrial;
    Color colour = Color.gray;
    bool gilt;
    long at;
    int seed;
    float read;
    bool startSpent;

    /// <summary>What kind of paper it is; null once the mod it came from is gone.</summary>
    public JointPaperKindDef? Kind => kind;
    /// <summary>The same in words: the kind's own, or as it was called when it was written.</summary>
    public string KindLabel => kind?.label ?? kindLabel;
    /// <summary>Where it stands among the papers on its project.</summary>
    public int Order => kind?.order ?? int.MaxValue;
    /// <summary>Its project's name in code, kept as text: the project may be another mod's, and that mod gone.</summary>
    public string ProjectName => projectName;
    public string ProjectLabel => projectLabel;
    public JointFieldDef? Field => inField;
    public string Home => home;
    public string HomeAuthor => homeAuthor;
    public string HomeAuthorId => homeAuthorId;
    public string Town => town;
    public string TownAuthor => townAuthor;
    public string FactionName => faction;
    public TechLevel Tech => tech;
    public Color Colour => colour;
    public bool Gilt => gilt;
    public long At => at;
    public int Seed => seed;
    public bool StartSpent => startSpent;

    public JointFigure Figure => inField?.figure ?? JointFigure.Curve;
    /// <summary>What its figure shows up the side, and against what along the foot; empty for a paper of no field.</summary>
    public string Measure => inField is { measures.Count: > 0 } of ? of.measures[QslRule.Pick(seed, of.measures.Count)] : "";
    public string Against => inField is { against.Count: > 0 } of ? of.against[QslRule.Pick(seed + 1, of.against.Count)] : "";

    public static JointPaper Make(JointPaperFacts facts)
    {
        var paper = (JointPaper)ThingMaker.MakeThing(JointResearchDefOf.PhobosRadio_JointPaper);
        paper.kind = facts.Kind;
        paper.kindLabel = facts.Kind.label ?? facts.Kind.defName;
        paper.projectName = facts.ProjectName;
        paper.projectLabel = facts.ProjectLabel;
        paper.inField = facts.Field;
        paper.home = facts.Home;
        paper.homeAuthor = facts.HomeAuthor;
        paper.homeAuthorId = facts.HomeAuthorId;
        paper.town = facts.Town;
        paper.townAuthor = facts.TownAuthor;
        paper.faction = facts.Faction;
        paper.tech = facts.Tech;
        paper.colour = facts.Colour;
        paper.gilt = facts.Gilt;
        paper.at = facts.At;
        paper.seed = facts.Seed;
        (string title, string summary) = JointPaperWords.Write(paper);
        BookWords.Set(paper, title, summary);
        return paper;
    }

    /// <summary>Its words are its authors', never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) { }

    public bool ReadThrough(BookOutcomeProperties_JointPaper props) => read >= props.readHours * GenDate.TicksPerHour;

    /// <summary>How far through it the reading is, for the bar over the bench when it is read as research (Radio 0.470.1).</summary>
    public float StudyProgress(Pawn reader) => BookComp.TryGetDoer(out JointPaperDoer doer) ? Mathf.Clamp01(read / System.Math.Max(1f, doer.Props.readHours * GenDate.TicksPerHour)) : 0f;

    /// <summary>
    /// Some reading of it, by anyone, on its own or in a folder. When it has been read through, the start it gives goes to the research in hand; while that is not
    /// in its field, the start waits for a later reading.
    /// </summary>
    internal void Read(Pawn reader, float ticks, BookOutcomeProperties_JointPaper props)
    {
        if (startSpent) return;
        read += ticks;
        if (!ReadThrough(props) || !JointResearch.GiveStart(this, props.startPart, reader)) return;
        startSpent = true;
        BookWords.Stale(this);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadioPapers_Open".Translate(),
            defaultDesc = "PhobosRadioPapers_OpenDesc".Translate(),
            icon = def.uiIcon,
            action = () => Dialog_JointPaper.Open(this),
        };
        if (PapersGizmo.For(MapHeld, this) is { } papers) yield return papers;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref kind, "PhobosPaperKind");
        Scribe_Values.Look(ref kindLabel, "PhobosPaperKindLabel", "");
        if (Scribe.mode == LoadSaveMode.LoadingVars && kind == null && kindLabel.Length == 0)
        {
            // From before Radio 0.583.0, when a paper kept one of three stages: the first of them was left out of the save. One written since names its kind in words as well.
            string? stage = null;
            Scribe_Values.Look(ref stage, "PhobosPaperStage");
            kind = OldKinds.Paper(stage);
            kindLabel = kind?.label ?? "";
        }
        Scribe_Values.Look(ref projectName, "PhobosPaperProject", "");
        Scribe_Values.Look(ref projectLabel, "PhobosPaperProjectLabel", "?");
        Scribe_Defs.Look(ref inField, "PhobosPaperField");
        Scribe_Values.Look(ref home, "PhobosPaperHome", "?");
        Scribe_Values.Look(ref homeAuthor, "PhobosPaperHomeAuthor", "?");
        Scribe_Values.Look(ref homeAuthorId, "PhobosPaperHomeAuthorId", "");
        Scribe_Values.Look(ref town, "PhobosPaperTown", "?");
        Scribe_Values.Look(ref townAuthor, "PhobosPaperTownAuthor", "?");
        Scribe_Values.Look(ref faction, "PhobosPaperFaction", "");
        Scribe_Values.Look(ref tech, "PhobosPaperTech", TechLevel.Industrial);
        Scribe_Values.Look(ref colour, "PhobosPaperColour", Color.gray);
        Scribe_Values.Look(ref gilt, "PhobosPaperGilt");
        Scribe_Values.Look(ref at, "PhobosPaperAt");
        Scribe_Values.Look(ref seed, "PhobosPaperSeed");
        Scribe_Values.Look(ref read, "PhobosPaperRead");
        Scribe_Values.Look(ref startSpent, "PhobosPaperStartSpent");
    }
}

/// <summary>What reading a joint paper gives: a small start to other research in its field, once.</summary>
public class BookOutcomeProperties_JointPaper : BookOutcomeProperties
{
    /// <summary>How long reading it through takes, in hours at an ordinary reading speed.</summary>
    public float readHours = 1f;
    /// <summary>What the start is worth, as a part of the project it goes to.</summary>
    public float startPart = 0.02f;

    public override System.Type DoerClass => typeof(JointPaperDoer);
}

public class JointPaperDoer : BookOutcomeDoer
{
    public new BookOutcomeProperties_JointPaper Props => (BookOutcomeProperties_JointPaper)props;

    JointPaper? Paper => Parent as JointPaper;

    /// <summary>Readers prefer a paper whose start would go to the research in hand.</summary>
    public override bool DoesProvidesOutcome(Pawn reader) => Paper is { StartSpent: false } paper && JointResearch.StartFor(paper, Props.startPart) != null;

    public override void OnReadingTick(Pawn reader, float factor) => Paper?.Read(reader, factor, Props);

    public override bool BenefitDetailsCanChange(Pawn? reader = null) => true;

    public override string GetBenefitsString(Pawn? reader = null) => Paper is not { } paper ? "" : " - " + JointPapers.StartText(paper, Props.startPart);
}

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
    // Since Radio 0.586.0 (docs/development/research-letters-and-payback.md, slice rw-s3).
    int partnerId, questionId, answersId;
    PaperFigure? real;
    List<JointHelp> thanked = new();
    bool reprint;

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

    /// <summary>The researcher it was written with, as joint research numbers them; 0 for one from before Radio 0.586.0, which is known by its town's name.</summary>
    public int PartnerId { get => partnerId; internal set => partnerId = value; }
    /// <summary>Its figure's own measurements, where the game had them when it was written (RW19); null for a paper whose figure is a sketch.</summary>
    public PaperFigure? Real { get => real; internal set => real = value; }
    /// <summary>Those of the colony's who helped with it, as it thanks them (RW27).</summary>
    public List<JointHelp> Thanked { get => thanked; internal set => thanked = value; }
    /// <summary>Whether the two of them have sat at one table over it. Asked only while its words are written.</summary>
    internal bool AuthorsMet { get; set; }
    /// <summary>The question it leaves open, and the one it answers, as <see cref="PaperPromises.Question"/> knows them; 0 for none (RW22).</summary>
    public int QuestionId { get => questionId; internal set => questionId = value; }
    public int AnswersId { get => answersId; internal set => answersId = value; }
    /// <summary>It is a copy, sent because the first was lost (RW20). There is no third.</summary>
    public bool Reprint => reprint;

    public JointFigure Figure => real?.drawn ?? inField?.figure ?? JointFigure.Curve;
    public JointShape Shape => real?.Fit.Shape ?? JointFigureRule.Shape(seed);
    /// <summary>What its figure shows up the side, and against what along the foot; empty for a paper of no field.</summary>
    public string Measure => real?.measure ?? (inField is { measures.Count: > 0 } of ? of.measures[QslRule.Pick(seed, of.measures.Count)] : "");
    public string Against => real?.against ?? (inField is { against.Count: > 0 } of ? of.against[QslRule.Pick(seed + 1, of.against.Count)] : "");

    /// <summary>Makes one, and writes it. <paramref name="fill"/> is given the paper before its words are written, for what they are to speak of besides (its figure, its question, its thanks).</summary>
    public static JointPaper Make(JointPaperFacts facts, System.Action<JointPaper>? fill = null)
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
        fill?.Invoke(paper);
        (string title, string summary) = JointPaperWords.Write(paper);
        BookWords.Set(paper, title, summary);
        return paper;
    }

    /// <summary>The same paper again, as its other town would send it: every word and figure as they were, and a start that has been used stays used.</summary>
    internal JointPaper Copy()
    {
        var copy = (JointPaper)ThingMaker.MakeThing(JointResearchDefOf.PhobosRadio_JointPaper);
        (copy.kind, copy.kindLabel, copy.projectName, copy.projectLabel, copy.inField) = (kind, kindLabel, projectName, projectLabel, inField);
        (copy.home, copy.homeAuthor, copy.homeAuthorId, copy.town, copy.townAuthor, copy.faction) = (home, homeAuthor, homeAuthorId, town, townAuthor, faction);
        (copy.tech, copy.colour, copy.gilt, copy.at, copy.seed, copy.read, copy.startSpent) = (tech, colour, gilt, at, seed, read, startSpent);
        (copy.partnerId, copy.questionId, copy.answersId, copy.real, copy.thanked, copy.reprint) = (partnerId, questionId, answersId, real?.Copy(), thanked.ListFullCopy(), true);
        BookWords.Set(copy, Title, FlavorUI);
        return copy;
    }

    /// <summary>What it stood for is not lost with it where another town keeps a copy (<see cref="PaperPromises"/>).</summary>
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (!Destroyed) PaperPromises.Destroying(this);
        base.Destroy(mode);
    }

    /// <summary>Left behind when its map was given up.</summary>
    public override void Notify_AbandonedAtTile(RimWorld.Planet.PlanetTile tile)
    {
        base.Notify_AbandonedAtTile(tile);
        PaperPromises.Lost(this);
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
        Scribe_Values.Look(ref partnerId, "PhobosPaperPartner");
        Scribe_Values.Look(ref questionId, "PhobosPaperQuestion");
        Scribe_Values.Look(ref answersId, "PhobosPaperAnswers");
        Scribe_Values.Look(ref reprint, "PhobosPaperReprint");
        Scribe_Deep.Look(ref real, "PhobosPaperFigure");
        Scribe_Collections.Look(ref thanked, "PhobosPaperThanks", LookMode.Deep);
        thanked ??= new List<JointHelp>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit && real is { Count: < 3 }) real = null;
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

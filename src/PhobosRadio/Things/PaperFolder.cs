using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A folder that joint papers are kept in (Radio 0.161.0; docs/development/radio-data-links.md, DL81; the owner's own idea): a book like any other to a shelf and to a
/// reader, with the papers themselves inside it, whole, to be taken out again. It is made by putting papers together and is gone when the last is taken out.
/// What it does as a holder is the Framework's from Radio 0.221.0, shared with the tape wallet; its class, Def and saved names are as they were, so a folder in a save
/// stays as it is. What goes in and comes out is <see cref="JointPapers"/>'.
/// </summary>
public class PaperFolder : PhobosBookHolder<JointPaper>, IPhobosStudyProgress
{
    public List<JointPaper> Papers => Held;

    /// <summary>How far through the paper being read for its start the reading is, for the bar over the bench (Radio 0.470.1).</summary>
    public float StudyProgress(Pawn reader) =>
        Papers.FirstOrDefault(paper => !paper.StartSpent && paper.BookComp.TryGetDoer(out JointPaperDoer doer) && doer.DoesProvidesOutcome(reader))?.StudyProgress(reader) ?? 0f;
    public override int Holds => BookComp.TryGetDoer(out PaperFolderDoer doer) ? doer.Props.room : 0;

    protected override string SavedHeld => "PhobosFolderPapers";
    protected override string SavedWanted => "PhobosFolderWanted";
    protected override string SavedName => "PhobosFolderName";

    /// <summary>What it is called until it is given a name: by what all its papers have in common.</summary>
    public override string BaseLabel
    {
        get
        {
            string? about = Papers.Count == 0 ? null
                : Papers.All(paper => paper.ProjectName == Papers[0].ProjectName) ? Papers[0].ProjectLabel
                : Papers[0].Field is { } shared && Papers.All(paper => paper.Field == shared) ? shared.label : null;
            return (about == null ? "PhobosRadioPapers_Folder".Translate() : "PhobosRadioPapers_FolderOn".Translate(about.Named("ABOUT"))).Resolve();
        }
    }

    /// <summary>Its words are its papers' titles.</summary>
    protected override void Retitle() => BookWords.Set(this, "PhobosRadioPapers_FolderTitle".Translate(RenamableLabel.Named("NAME"), Papers.Count.Named("COUNT")).Resolve(),
        Papers.Select(paper => paper.Title).ToLineList("  "));

    /// <summary>What becomes of it becomes of its papers, and another town may keep copies of them (<see cref="PaperPromises"/>).</summary>
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        if (!Destroyed) PaperPromises.Destroying(this);
        base.Destroy(mode);
    }

    public override void Notify_Brought(Pawn by, Book book)
    {
        if (Seen.Wants("radio.joint-paper-brought", by)) Seen.Note("radio.joint-paper-brought", by, book.Title);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (PapersGizmo.For(MapHeld, this) is { } papersGizmo) yield return papersGizmo;
    }
}

/// <summary>What reading from a folder gives: what its papers give, one at a time.</summary>
public class BookOutcomeProperties_PaperFolder : BookOutcomeProperties
{
    /// <summary>How many papers it holds.</summary>
    public int room = 24;

    public override System.Type DoerClass => typeof(PaperFolderDoer);
}

/// <summary>
/// Reading from a folder. The game looks for something to read among books on shelves and lying about, and would never see a paper inside another thing, so the
/// folder answers for them: whoever takes it reads the paper whose start is of use now, else one nobody has read through.
/// </summary>
public class PaperFolderDoer : BookOutcomeDoer
{
    public new BookOutcomeProperties_PaperFolder Props => (BookOutcomeProperties_PaperFolder)props;

    PaperFolder? Folder => Parent as PaperFolder;

    static JointPaperDoer? DoerOf(JointPaper paper) => paper.BookComp.TryGetDoer(out JointPaperDoer doer) ? doer : null;

    public override bool DoesProvidesOutcome(Pawn reader)
    {
        if (Folder is not { } folder) return false;
        foreach (JointPaper paper in folder.Papers)
            if (DoerOf(paper)?.DoesProvidesOutcome(reader) == true) return true;
        return false;
    }

    public override void OnReadingTick(Pawn reader, float factor)
    {
        if (Folder is not { } folder) return;
        JointPaperDoer? next = null;
        foreach (JointPaper paper in folder.Papers)
        {
            if (paper.StartSpent || DoerOf(paper) is not { } doer) continue;
            if (doer.DoesProvidesOutcome(reader)) { next = doer; break; }
            if (!paper.ReadThrough(doer.Props)) next ??= doer;
        }
        if (next == null) return;
        next.OnReadingTick(reader, factor);
        if (Seen.Wants("radio.joint-folder-read", reader)) Seen.Note("radio.joint-folder-read", reader, folder.Title + ": " + next.Book.Title);
    }

    public override bool BenefitDetailsCanChange(Pawn? reader = null) => true;

    public override string GetBenefitsString(Pawn? reader = null) => Folder is not { } folder ? "" : " - " + "PhobosRadioPapers_FolderBenefit".Translate(
        folder.Papers.Count(paper => !paper.StartSpent).Named("UNREAD"), folder.Papers.Count.Named("COUNT"), Props.room.Named("ROOM")).Resolve();
}

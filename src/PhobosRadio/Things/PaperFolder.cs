using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A folder that joint papers are kept in (Radio 0.161.0; docs/development/radio-data-links.md, DL81; the owner's own idea): a book like any other to a shelf and to a
/// reader, with the papers themselves inside it, whole, to be taken out again. It is made by putting papers together and is gone when the last is taken out.
/// What goes in and comes out is <see cref="JointPapers"/>'.
/// </summary>
public class PaperFolder : Book, IThingHolder, IThingHolderEvents<JointPaper>, IRenameable, ISearchableContents
{
    ThingOwner<JointPaper> papers;
    /// <summary>Papers that are to be brought to it.</summary>
    List<JointPaper> wanted = new();
    string name = "";

    public PaperFolder() => papers = new ThingOwner<JointPaper>(this, oneStackOnly: false);

    public List<JointPaper> Papers => papers.InnerListForReading;
    public List<JointPaper> Wanted => wanted;
    public int Holds => BookComp.TryGetDoer(out PaperFolderDoer doer) ? doer.Props.room : 0;
    /// <summary>The room left, with a place kept for every paper on its way.</summary>
    public int RoomLeft => Holds - papers.Count - wanted.Count;

    // ---- As something that holds things ----

    public ThingOwner GetDirectlyHeldThings() => papers;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, papers);
    public ThingOwner SearchableContents => papers;

    public void Notify_ItemAdded(JointPaper item)
    {
        wanted.Remove(item);
        Retitle();
    }

    public void Notify_ItemRemoved(JointPaper item) => Retitle();

    /// <summary>What becomes of the folder becomes of its papers. To keep them, take them out.</summary>
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        base.Destroy(mode);
        papers.ClearAndDestroyContents(mode);
    }

    /// <summary>One emptied by something other than our own window goes as well.</summary>
    public override void TickRare()
    {
        base.TickRare();
        if (papers.Count == 0) Destroy();
    }

    // ---- Its name ----

    public string RenamableLabel { get => name.Length > 0 ? name : BaseLabel; set { name = value == BaseLabel ? "" : value; Retitle(); } }
    public string InspectLabel => RenamableLabel;

    /// <summary>What it is called until it is given a name: by what all its papers have in common.</summary>
    public string BaseLabel
    {
        get
        {
            string? about = papers.Count == 0 ? null
                : Papers.All(paper => paper.ProjectName == Papers[0].ProjectName) ? Papers[0].ProjectLabel
                : Papers[0].Field is { } shared && Papers.All(paper => paper.Field == shared) ? shared.label : null;
            return (about == null ? "PhobosRadioPapers_Folder".Translate() : "PhobosRadioPapers_FolderOn".Translate(about.Named("ABOUT"))).Resolve();
        }
    }

    void Retitle() => BookWords.Set(this, "PhobosRadioPapers_FolderTitle".Translate(RenamableLabel.Named("NAME"), papers.Count.Named("COUNT")).Resolve(),
        Papers.Select(paper => paper.Title).ToLineList("  "));

    /// <summary>Its words are its papers' titles.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Retitle();

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (PapersGizmo.For(MapHeld, this) is { } papersGizmo) yield return papersGizmo;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        // One that is gone cannot be found again when the save is loaded.
        if (Scribe.mode == LoadSaveMode.Saving) wanted.RemoveAll(paper => paper is not { Destroyed: false });
        Scribe_Deep.Look(ref papers, "PhobosFolderPapers", this);
        Scribe_Collections.Look(ref wanted, "PhobosFolderWanted", LookMode.Reference);
        Scribe_Values.Look(ref name, "PhobosFolderName", "");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        papers ??= new ThingOwner<JointPaper>(this, oneStackOnly: false);
        wanted ??= new List<JointPaper>();
        wanted.RemoveAll(paper => paper == null);
        if (wanted.Count > 0) JointPapers.Waits(this);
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

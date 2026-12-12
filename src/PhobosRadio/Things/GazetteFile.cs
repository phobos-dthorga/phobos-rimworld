using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A newspaper file (Radio 0.405.0; docs/development/colony-gazette.md, GZ13, the owner's note of 12 Dec 2026 to reuse the research papers' folder): old
/// copies of the colony's paper kept whole, in one place on a shelf, newest last. What it does as a holder is the Framework's
/// (<see cref="PhobosBookHolder{T}"/>), as the manila folder's and the tape wallet's are; what goes in and comes out is <see cref="Gazette"/>'s.
/// </summary>
public class GazetteFile : PhobosBookHolder<GazetteCopy>
{
    public List<GazetteCopy> Copies => Held;
    public override int Holds => BookComp.TryGetDoer(out GazetteFileDoer doer) ? doer.Props.room : 0;

    protected override string SavedHeld => "PhobosGazetteFileCopies";
    protected override string SavedWanted => "PhobosGazetteFileWanted";
    protected override string SavedName => "PhobosGazetteFileName";

    /// <summary>Called by the issues it holds until it is given a name.</summary>
    public override string BaseLabel => Copies.Count == 0 ? "PhobosGazette_File".Translate().Resolve()
        : "PhobosGazette_FileOf".Translate(Copies.Min(copy => copy.Number).Named("FIRST"), Copies.Max(copy => copy.Number).Named("LAST")).Resolve();

    /// <summary>Its words are its copies' titles, oldest first.</summary>
    protected override void Retitle() => BookWords.Set(this, "PhobosGazette_FileTitle".Translate(RenamableLabel.Named("NAME"), Copies.Count.Named("COUNT")).Resolve(),
        Copies.OrderBy(copy => copy.Number).Select(copy => copy.Title).ToLineList("  "));

    public override void Notify_Brought(Pawn by, Book book)
    {
        if (Seen.Wants("radio.gazette-filed", by, "brought")) Seen.Note("radio.gazette-filed", by, book.Title, "brought");
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        yield return new Command_Action
        {
            defaultLabel = "PhobosGazette_FileHere".Translate(),
            defaultDesc = "PhobosGazette_FileHereDesc".Translate(),
            icon = def.uiIcon,
            action = () => Gazette.FileOld(MapHeld, this),
        };
        yield return new Command_Action
        {
            defaultLabel = "PhobosGazette_EmptyFile".Translate(),
            defaultDesc = "PhobosGazette_EmptyFileDesc".Translate(),
            icon = GazetteDefOf.PhobosRadio_GazetteCopy.uiIcon,
            action = () => Gazette.EmptyFile(this),
        };
    }
}

/// <summary>What reading from a file gives: old news, a little joy (GZ13).</summary>
public class BookOutcomeProperties_GazetteFile : BookOutcomeProperties
{
    /// <summary>How many copies it holds [A]: eight issues of five copies, or forty issues of one.</summary>
    public int room = 40;

    public override System.Type DoerClass => typeof(GazetteFileDoer);
}

/// <summary>Reading old news from a file: every copy in it is old, so it gives what an old copy gives, and is never news.</summary>
public class GazetteFileDoer : BookOutcomeDoer
{
    public new BookOutcomeProperties_GazetteFile Props => (BookOutcomeProperties_GazetteFile)props;

    public override bool DoesProvidesOutcome(Pawn reader) => false;

    public override void OnReadingTick(Pawn reader, float factor) => GazetteReadingDoer.JoyFactor(Book) = GazetteRule.JoyReadOrOld;

    public override bool BenefitDetailsCanChange(Pawn? reader = null) => true;

    public override string GetBenefitsString(Pawn? reader = null) => Parent is not GazetteFile file ? ""
        : " - " + "PhobosGazette_FileBenefit".Translate(file.Copies.Count.Named("COUNT"), Props.room.Named("ROOM")).Resolve();
}

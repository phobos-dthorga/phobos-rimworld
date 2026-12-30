using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Items;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A copy of a town's own paper (Radio 0.617.0; docs/development/colony-gazette.md, GZ31): from a trader's bag, or a raider's. It is read, racked, burnt and pulped as a copy of the colony's own paper
/// is, by the same rules (<see cref="IPhobosNewspaper"/>), and it is the whole issue. One made by its Def alone, as a trader of books of every kind makes, is some printing town's newest, by the copy's own number; only where no town prints is it a blank sheet.
/// </summary>
public class TownPaperCopy : Book, IPhobosNewspaper
{
    /// <summary>Set while <see cref="Make"/> makes one, which is given its issue at once.</summary>
    static bool making;

    PhobosTownPaper? issue;

    /// <summary>The issue as the archive has it, for who has read it; the copy's own where the archive has let it go.</summary>
    public PhobosTownPaper? Issue => issue == null ? null : GameComponent_PhobosTownPapers.Current?.Find(issue.town, issue.number) ?? issue;

    public bool Old => issue is not { } own || own.Old;

    public bool BeyondRack => issue is { InRack: false };

    public bool HasRead(Pawn reader) => Issue?.readers.Contains(Persons.Of(reader)) ?? false;

    public void ReadThrough(Pawn reader)
    {
        if (Issue is not { } read) return;
        read.readers.Add(Persons.Of(reader));
        TownPapers.Came(read, whole: true, PaperWay.Read);
        if (Seen.Wants("radio.town-paper-read", reader)) Seen.Note("radio.town-paper-read", reader, read.paper + " #" + read.number);
    }

    public static TownPaperCopy Make(PhobosTownPaper paper)
    {
        making = true;
        TownPaperCopy copy;
        try
        {
            copy = (TownPaperCopy)ThingMaker.MakeThing(TownPaperDefOf.PhobosRadio_TownPaper);
            copy.issue = paper;
        }
        finally
        {
            making = false;
        }
        copy.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Outsider);
        copy.Write();
        return copy;
    }

    /// <summary>Its words are its town's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null)
    {
        if (issue == null && !making && Current.ProgramState == ProgramState.Playing) issue = TownPapers.Some(thingIDNumber);
        Write();
    }

    void Write()
    {
        if (issue is not { } own) return;
        BookWords.Set(this, TownPaperWords.Title(own), TownPaperWords.DateLine(own) + "\n\n" + string.Join("\n", TownPaperWords.Lines(own)));
    }

    public override Graphic Graphic => (issue is { Old: true } ? GazetteCopyExtension.Yellowed(def) : null) ?? base.Graphic;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (issue == null || Issue is not { } read) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosPaper_Open".Translate(),
            defaultDesc = "PhobosPaper_OpenDesc".Translate(),
            icon = def.uiIcon,
            action = () =>
            {
                TownPapers.Came(read, whole: true, PaperWay.Read);
                Phobos.Framework.Kit.KitWindow.Open(new UI.Window_TownPapers(read));
            },
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Deep.Look(ref issue, "PhobosTownPaperIssue");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Write();
    }
}

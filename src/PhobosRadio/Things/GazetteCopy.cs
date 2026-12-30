using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Identity;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio;

/// <summary>
/// A newspaper anybody may read (Radio 0.617.0): the colony's own, or a town's. Stockpiles, the news rack, stoves and the pulp vat go by its age, and reading it is a pleasure once, by one rule for both.
/// </summary>
public interface IPhobosNewspaper
{
    /// <summary>Two newer issues of the same paper are out.</summary>
    bool Old { get; }
    /// <summary>Older than its paper's newest five, which a news rack refuses.</summary>
    bool BeyondRack { get; }
    bool HasRead(Pawn reader);
    /// <summary>They have read it through.</summary>
    void ReadThrough(Pawn reader);
}

/// <summary>
/// A printed copy of one issue of the colony's paper (Radio 0.405.0; docs/development/colony-gazette.md, GZ7, GZ13, GZ17; the owner's card of 12 Dec 2026, "one
/// item per issue"): the game's own book, so it is read for recreation, stands on a shelf and wears away outdoors by the game's own deterioration. It keeps
/// its issue as printed, so it reads the same after the Ledger has let that issue go. Once two newer issues are out it is old: it looks yellowed and gives
/// little joy, as one already read does.
/// </summary>
public class GazetteCopy : Book, IPhobosNewspaper
{
    string issueLine = "", paper = "";
    int number;

    public int Number => number;

    public GazetteIssue? Issue => GazetteIssue.Parse(issueLine);

    /// <summary>Old once two newer issues are out (GZ13).</summary>
    public bool Old => Gazette.IsOld(number);

    public bool BeyondRack => !Gazette.InRack(number);

    public bool HasRead(Pawn reader) => Gazette.HasRead(number, reader);

    public void ReadThrough(Pawn reader) => Gazette.Read(number, reader);

    public static GazetteCopy Make(GazetteIssue issue, string paper)
    {
        var copy = (GazetteCopy)ThingMaker.MakeThing(GazetteDefOf.PhobosRadio_GazetteCopy);
        copy.issueLine = issue.ToLine();
        copy.number = issue.number;
        copy.paper = paper;
        copy.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
        copy.Write();
        return copy;
    }

    /// <summary>
    /// Lays down <paramref name="count"/> copies of an issue beside a place, in stacks as large as a copy's Def allows (Radio 0.406.0: a press prints two
    /// hundred, which would otherwise lie one to a cell). Gives the first stack, or null when none could be laid.
    /// </summary>
    public static GazetteCopy? Lay(GazetteIssue issue, string paper, int count, IntVec3 near, Map map)
    {
        GazetteCopy? first = null;
        while (count > 0)
        {
            GazetteCopy stack = Make(issue, paper);
            stack.stackCount = System.Math.Min(count, stack.def.stackLimit);
            count -= stack.stackCount;
            if (!GenPlace.TryPlaceThing(stack, near, map, ThingPlaceMode.Near)) break;
            first ??= stack;
        }
        return first;
    }

    /// <summary>Copies of one issue of one paper stack (Radio 0.406.0); the game's book never stacks, so this is said here, as the game's own
    /// <see cref="Thing.CanStackWith"/> would.</summary>
    public override bool CanStackWith(Thing other) => other is GazetteCopy copy && copy.def == def && copy.number == number && copy.paper == paper
        && copy.issueLine == issueLine;

    /// <summary>A copy taken off a stack (to read it, to file it) keeps its issue: the game makes a fresh thing of the Def, which knows none.</summary>
    public override Thing SplitOff(int count)
    {
        Thing piece = base.SplitOff(count);
        if (piece != this && piece is GazetteCopy copy)
        {
            copy.issueLine = issueLine;
            copy.number = number;
            copy.paper = paper;
            copy.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, ArtGenerationContext.Colony);
            copy.Write();
        }
        return piece;
    }

    /// <summary>Its words are the issue's, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Write();

    void Write()
    {
        if (Issue is not { } issue) return;
        BookWords.Set(this, GazetteWords.Title(paper, number), GazetteWords.DateLine(issue) + "\n\n" + string.Join("\n", GazetteWords.Lines(issue)));
    }

    /// <summary>An old copy lying about looks yellowed (GZ17): the picture of its Def's <see cref="GazetteCopyExtension.yellowedTexPath"/>.</summary>
    public override Graphic Graphic => (Old ? GazetteCopyExtension.Yellowed(def) : null) ?? base.Graphic;

    /// <summary>The issue opened as its page (GZ5), with the copy's own picture as the button's.</summary>
    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (Issue is not { } issue) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosGazette_Open".Translate(),
            defaultDesc = "PhobosGazette_OpenDesc".Translate(),
            icon = def.uiIcon,
            action = () => Phobos.Framework.Kit.KitWindow.Open(new UI.Window_GazetteIssue(issue, paper)),
        };
        // An old copy lying about or on a shelf may be filed with the others (GZ13); one already in a file is taken out from the file.
        if (Old && BookHolders.InPlace(this))
            yield return new Command_Action
            {
                defaultLabel = "PhobosGazette_FileOld".Translate(),
                defaultDesc = "PhobosGazette_FileOldDesc".Translate(GazetteRule.OldAfter.Named("ISSUES")),
                icon = GazetteDefOf.PhobosRadio_GazetteFile.uiIcon,
                action = () => Gazette.FileOld(MapHeld, null),
            };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref issueLine, "PhobosGazetteIssue", "");
        Scribe_Values.Look(ref paper, "PhobosGazettePaper", "");
        Scribe_Values.Look(ref number, "PhobosGazetteNumber", 0);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) Write();
    }
}

/// <summary>A copy's looks: the picture an old copy takes.</summary>
public class GazetteCopyExtension : DefModExtension
{
    public string yellowedTexPath = "";

    [Unsaved] Graphic? yellowed;

    /// <summary>The picture an old paper of this kind takes, in its own colour; null where its Def names none.</summary>
    internal static Graphic? Yellowed(ThingDef def) => def.GetModExtension<GazetteCopyExtension>() is { yellowedTexPath.Length: > 0 } looks
        ? looks.yellowed ??= GraphicDatabase.Get<Graphic_Single>(looks.yellowedTexPath, ShaderDatabase.Cutout, def.graphicData.drawSize, def.graphicData.color) : null;
}

/// <summary>
/// Copies of newspapers by age, the colony's own and (Radio 0.617.0) the towns', for stockpiles, the news rack and fuel (GZ13 to GZ16), through the game's own special filters, so a hauler
/// and a refueller ask the same question the storage tab shows. Cost: two integer comparisons a copy asked about.
/// </summary>
public abstract class SpecialThingFilterWorker_Gazette : SpecialThingFilterWorker
{
    protected abstract bool Matches(IPhobosNewspaper copy);

    public override bool Matches(Thing t) => t is IPhobosNewspaper copy && Matches(copy);

    public override bool CanEverMatch(ThingDef def) => typeof(IPhobosNewspaper).IsAssignableFrom(def.thingClass);
}

/// <summary>Old copies: two newer issues are out (GZ13). A stockpile may keep them out; they are what burns as kindling (GZ16).</summary>
public class SpecialThingFilterWorker_GazetteOld : SpecialThingFilterWorker_Gazette
{
    protected override bool Matches(IPhobosNewspaper copy) => copy.Old;
}

/// <summary>Fresh copies, the opposite: fuel lists refuse them, so nobody burns this week's paper before it is read (GZ16).</summary>
public class SpecialThingFilterWorker_GazetteFresh : SpecialThingFilterWorker_Gazette
{
    protected override bool Matches(IPhobosNewspaper copy) => !copy.Old;
}

/// <summary>Copies older than the newest five issues, which a news rack refuses (GZ14), so haulers take them away from it.</summary>
public class SpecialThingFilterWorker_GazetteBeyondRack : SpecialThingFilterWorker_Gazette
{
    protected override bool Matches(IPhobosNewspaper copy) => copy.BeyondRack;
}

/// <summary>What reading a copy gives: the joy of fresh news, once.</summary>
public class BookOutcomeProperties_Gazette : BookOutcomeProperties
{
    /// <summary>The reading, in the game's reading ticks, that counts as having read it through [A]: about an hour.</summary>
    public float readThrough = 2500f;

    public override System.Type DoerClass => typeof(GazetteReadingDoer);
}

/// <summary>
/// Reading a copy (GZ7, GZ8). Each reading tick, before the game adds the reader's joy, the copy's joy is set for this reader: full for fresh news, little
/// for an issue they have read or an old one ("news is news once"). Read through, it is marked read, and the first reader of an issue brings its
/// front-page pride. No Harmony: the game asks a book's outcome parts first, then reads its joy.
/// </summary>
public class GazetteReadingDoer : BookOutcomeDoer
{
    /// <summary>A book's joy, set for each reader before the game reads it; the newspaper file sets its own the same way.</summary>
    internal static readonly AccessTools.FieldRef<Book, float> JoyFactor = AccessTools.FieldRefAccess<Book, float>("joyFactor");

    /// <summary>Reading done so far, by reader; not saved, so reading begun before a load starts again.</summary>
    readonly Dictionary<int, float> progress = new();

    public new BookOutcomeProperties_Gazette Props => (BookOutcomeProperties_Gazette)props;

    IPhobosNewspaper? Copy => Parent as IPhobosNewspaper;

    public override bool DoesProvidesOutcome(Pawn reader) => Copy is { } copy && !copy.Old && !copy.HasRead(reader);

    public override void OnReadingTick(Pawn reader, float factor)
    {
        if (Copy is not { } copy || Parent is not Book book) return;
        bool read = copy.HasRead(reader);
        JoyFactor(book) = GazetteRule.Joy(read, copy.Old);
        if (read) return;
        if (!progress.TryGetValue(Persons.Of(reader), out float had) && reader.MapHeld is { } map)
            GazetteDefOf.PhobosRadio_PagesTurned.PlayOneShot(new TargetInfo(reader.PositionHeld, map));
        float done = had + factor;
        if (done < Props.readThrough)
        {
            progress[Persons.Of(reader)] = done;
            return;
        }
        progress.Remove(Persons.Of(reader));
        copy.ReadThrough(reader);
    }

    public override bool BenefitDetailsCanChange(Pawn? reader = null) => true;

    public override string GetBenefitsString(Pawn? reader = null)
    {
        if (Copy is not { } copy) return "";
        string said = copy.Old ? "PhobosGazette_BenefitOld".Translate().Resolve()
            : reader != null && copy.HasRead(reader) ? "PhobosGazette_BenefitRead".Translate(reader.LabelShort.Named("PAWN")).Resolve()
            : "PhobosGazette_BenefitFresh".Translate().Resolve();
        return " - " + said;
    }
}

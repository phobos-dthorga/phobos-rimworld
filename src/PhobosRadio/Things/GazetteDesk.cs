using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Bills;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The typewriter desk's part (Radio 0.405.0; docs/development/colony-gazette.md, GZ2, GZ18): its bills are worked only while an issue is due, once in five
/// days, and its inspect line says when the next is. One colonist at a time: a typewriter has one keyboard (the many-hands rule's exception).
/// </summary>
public class CompPhobosGazetteDesk : ThingComp, IPhobosBillGate
{
    public bool AllowsBills => Gazette.Due;

    public override string CompInspectStringExtra() => Gazette.Due
        ? "PhobosGazette_DeskDue".Translate().Resolve()
        : "PhobosGazette_DeskNext".Translate(Gazette.DaysToNext.Named("DAYS")).Resolve();
}

/// <summary>How many carbons a typing bill makes, beside the top copy (GZ18): one sheet of carbon paper for each, up to what a typewriter makes legible.</summary>
public class GazetteTypingExtension : DefModExtension
{
    public int carbons;
}

/// <summary>
/// Typing the issue (GZ1 to GZ4, GZ18): when the bill is done, the issue is written from the period's facts by the colonist who typed it, and its copies
/// are laid down beside them, the top copy and its carbons. The first issue asks the player to name the paper. The rest is the game's own bill work.
/// </summary>
public class RecipeWorker_PhobosTypeIssue : RecipeWorker_PhobosNoted
{
    public override void Notify_IterationCompleted(Pawn billDoer, List<Thing> ingredients)
    {
        base.Notify_IterationCompleted(billDoer, ingredients);
        if (billDoer.MapHeld is not { } map || Gazette.Write(billDoer) is not { } issue) return;
        int copies = GazetteRule.Copies(recipe.GetModExtension<GazetteTypingExtension>()?.carbons ?? 0);
        string paper = Gazette.Name;
        Thing? first = null;
        for (int i = 0; i < copies; i++)
        {
            GazetteCopy copy = GazetteCopy.Make(issue, paper);
            GenPlace.TryPlaceThing(copy, billDoer.PositionHeld, map, ThingPlaceMode.Near);
            first ??= copy;
        }
        // Copies of the issues now old take their yellowed look.
        foreach (Map each in Find.Maps)
            foreach (Thing old in each.listerThings.ThingsOfDef(GazetteDefOf.PhobosRadio_GazetteCopy))
                if (old.Spawned) each.mapDrawer.MapMeshDirty(old.Position, MapMeshFlagDefOf.Things);
        string front = issue.Front is { } story ? GazetteWords.Line(story) : "PhobosGazette_QuietWeek".Translate().Resolve();
        Messages.Message("PhobosGazette_Typed".Translate(billDoer.LabelShort.Named("PAWN"), issue.number.Named("NUMBER"), paper.Named("PAPER"), copies.Named("COPIES"),
            front.Named("FRONT")).Resolve(), first, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Gazette.AskName()) Find.WindowStack.Add(new Dialog_RenameGazette(new GazetteName()));
    }
}

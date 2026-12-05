using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Identity;

/// <summary>
/// Looking through a stranger's things for their cards (Framework 0.472.0; docs/development/identity-cards.md, ID12): walk to them or their body,
/// a short while with a bar, and then <see cref="IdentityCards.Search"/>. Target A is the person or their body.
/// </summary>
public class JobDriver_PhobosReadCards : JobDriver
{
    Pawn? Person => job.targetA.Thing switch
    {
        Pawn pawn => pawn,
        Corpse corpse => corpse.InnerPawn,
        _ => null,
    };

    /// <summary>A body or somebody lying hurt is held for the reader; a guest walking about is not, so as not to hold up their own doings.</summary>
    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        job.targetA.Thing is Pawn { Downed: false } || pawn.Reserve(job.targetA, job, errorOnFailed: errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => Person is not { } person || !IdentityCards.MaySearch(person).Accepted);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil read = Toils_General.Wait(IdentityCards.SearchTicks, TargetIndex.A);
        read.FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
        read.WithProgressBarToilDelay(TargetIndex.A);
        yield return read;
        yield return Toils_General.Do(() =>
        {
            if (Person is { } person) IdentityCards.Search(person, pawn);
        });
    }
}

/// <summary>The order to look through somebody's things, on the menu of a colonist who is selected when a stranger or a body is right-clicked.</summary>
public sealed class FloatMenuOptionProvider_PhobosReadCards : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => false;
    protected override bool RequiresManipulation => true;

    protected override FloatMenuOption? GetSingleOptionFor(Thing clickedThing, FloatMenuContext context) =>
        clickedThing is Corpse { InnerPawn: { } inner } ? Option(inner, clickedThing, context) : null;

    protected override FloatMenuOption? GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context) => Option(clickedPawn, clickedPawn, context);

    static FloatMenuOption? Option(Pawn person, Thing spot, FloatMenuContext context)
    {
        // Nothing to offer for the colony's own, whose cards are read at once, or for somebody already looked through.
        if (!person.RaceProps.Humanlike || IdentityCards.Readable(person)) return null;
        Pawn reader = context.FirstSelectedPawn;
        string label = "PhobosIdentity_ReadOrder".Translate(person.LabelShort.Named("NAME")).Resolve();
        // An enemy still on their feet offers nothing, so a drafted colonist's menu over a fight stays as it was; the tab says why not.
        if (!IdentityCards.MaySearch(person).Accepted) return null;
        if (!reader.CanReach(spot, PathEndMode.Touch, Danger.Deadly)) return new FloatMenuOption(label + ": " + "NoPath".Translate().CapitalizeFirst(), null);
        return FloatMenuUtility.DecoratePrioritizedTask(new FloatMenuOption(label, () => IdentityCards.Send(reader, person)), reader, spot);
    }
}

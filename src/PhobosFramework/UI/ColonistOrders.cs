using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Interface;

/// <summary>
/// A right-click order the player's own people may be given drafted or not, several at once unless a menu says otherwise (the owner's
/// card rv-merge-right-click, 20 Dec 2026). Who may be given it is <see cref="MayGo"/>: by default a humanlike person of the player's.
/// A menu derives from this and writes only its option, with <see cref="ColonistOrders"/> for who can reach the place and the order
/// itself.
/// </summary>
public abstract class FloatMenuOptionProvider_PhobosColonistOrder : FloatMenuOptionProvider
{
    protected override bool Drafted => true;
    protected override bool Undrafted => true;
    protected override bool Multiselect => true;

    /// <summary>Who of the player's may be given the order; humanlike by default.</summary>
    protected virtual bool MayGo(Pawn pawn) => pawn.RaceProps.Humanlike;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) =>
        MayGo(pawn) && pawn.Faction == Faction.OfPlayer && base.SelectedPawnValid(pawn, context);
}

/// <summary>
/// The two halves every "send them there" right-click order shares (card rv-merge-right-click): which of the selected can reach the
/// place, and the order that sends each of them, forced as the player's own.
/// </summary>
public static class ColonistOrders
{
    /// <summary>The selected people who can reach <paramref name="target"/>, whatever the danger on the way.</summary>
    public static List<Pawn> CanReach(FloatMenuContext context, LocalTargetInfo target, PathEndMode end = PathEndMode.Touch)
    {
        var going = new List<Pawn>();
        foreach (Pawn pawn in context.ValidSelectedPawns)
        {
            if (pawn.CanReach(target, end, Danger.Deadly)) going.Add(pawn);
        }
        return going;
    }

    /// <summary>The menu line that gives each of <paramref name="going"/> the job <paramref name="job"/> at <paramref name="target"/>.</summary>
    public static FloatMenuOption Send(string label, List<Pawn> going, JobDef job, LocalTargetInfo target) =>
        new(label, () =>
        {
            foreach (Pawn pawn in going)
            {
                Job made = JobMaker.MakeJob(job, target);
                made.playerForced = true;
                pawn.jobs.TryTakeOrderedJob(made, JobTag.Misc);
            }
        }, MenuOptionPriority.High);
}

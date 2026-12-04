using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.Work;

/// <summary>
/// The one they cannot stand lies hurt, and they go and fetch them, whatever their work is (Radio 0.226.0; docs/development/radio-care-mail.md, CL40): the game's own rescue, on its own terms, as an
/// emergency and as hauling.
/// <para>Cost: nothing while nobody of the colony lies hurt outside a bed, which is the game's own first question; then a walk over the few pairs there are.</para>
/// </summary>
public class WorkGiver_PhobosFrenemyRescue : WorkGiver_RescueDowned
{
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => base.ShouldSkip(pawn, forced) || !InNeed(pawn).Any();

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => InNeed(pawn);

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) => t is Pawn other && Frenemies.Are(pawn, other) && base.HasJobOnThing(pawn, t, forced);

    static IEnumerable<Pawn> InNeed(Pawn pawn) => Frenemies.Of(pawn).Where(other => other is { Spawned: true, Downed: true } && other.Map == pawn.Map && !other.InBed());
}

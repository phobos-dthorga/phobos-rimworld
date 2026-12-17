using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A VLF station's towers stand only north of a hall of theirs, built or to be built, and under open sky (Radio 0.514.0; the owner's card
/// vlf-tower-passing). The answer is <see cref="VlfTowers.MayStand"/>'s. Presentation and placing only.
/// </summary>
public class PlaceWorker_VlfTowers : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null) =>
        checkingDef is ThingDef towers ? VlfTowers.MayStand(towers, GenAdj.OccupiedRect(loc, rot, towers.size), map) : true;
}

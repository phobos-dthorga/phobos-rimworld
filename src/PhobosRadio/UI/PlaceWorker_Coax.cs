using System.Collections.Generic;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Where coax may go (Radio 0.157.0): as the pipe library's own rule, never on a cell that already joins the feedline, except over a
/// different grade of coax, which it replaces. The library's rule refuses that too.
/// </summary>
public class PlaceWorker_Coax : PlaceWorker
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        List<Thing> here = loc.GetThingList(map);
        for (int i = 0; i < here.Count; i++)
        {
            Thing at = here[i];
            if (at == thingToIgnore || GenConstruct.CanReplace(checkingDef, at.def)) continue;
            if (OnFeedline(at.def) || (at.def.entityDefToBuild is { } built && OnFeedline(built))) return false;
        }
        return true;
    }

    private static bool OnFeedline(BuildableDef def) => def is ThingDef thing && thing.HasComp(typeof(CompFeedlinePort));
}

using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Puts <b>Launch control</b> among a building's buttons (LC15 in docs/development/launch-control.md, Radio 0.539.0): the strike and interceptor silos,
/// whose launch bay is the Framework's and knows nothing of the panel. A satellite silo's own comp gives its button. Saves nothing and never ticks.</summary>
public class CompLaunchControl : ThingComp
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction == Faction.OfPlayer) yield return UI.Window_LaunchControl.Button(parent.def);
    }
}

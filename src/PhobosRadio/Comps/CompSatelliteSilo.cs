using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>The launch silo's comp (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md, step 2).</summary>
public class CompProperties_SatelliteSilo : CompProperties
{
    public CompProperties_SatelliteSilo() => compClass = typeof(CompSatelliteSilo);
}

/// <summary>
/// The silo's Launch satellite button: presentation only, it asks <see cref="Satellites"/> why not, and delegates the launch there.
/// The satellite is loaded as the silo's fuel (its refuelable comp), so colonists haul it in like any fuel.
/// </summary>
public class CompSatelliteSilo : ThingComp
{
    /// <summary>The kind of satellite loaded (Radio 0.106.0): the game's refuel keeps only a count, so the patch below notes the item.</summary>
    ThingDef? loaded;

    /// <summary>Notes the kind of satellite a colonist loads.</summary>
    public void NoteLoaded(ThingDef item) => loaded = item;

    /// <summary>The kind loaded, taken out as it is launched.</summary>
    /// <summary>The kind loaded now, the plain satellite where none was noted (Radio 0.240.0, for a planned launch).</summary>
    public ThingDef? LoadedKind => parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f } ? loaded ?? RadioSatelliteDefOf.PhobosRadio_Satellite : null;

    public ThingDef? TakeLoaded()
    {
        ThingDef? kind = loaded;
        loaded = null;
        return kind;
    }

    public override string? CompInspectStringExtra() => loaded != null && parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f }
        ? "PhobosRadioSat_LoadedKind".Translate(loaded.LabelCap.Named("KIND")).Resolve() : null;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Defs.Look(ref loaded, "PhobosSiloLoaded");
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent is not Building silo || parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Command_Action
        {
            defaultLabel = "PhobosRadioSat_LaunchLabel".Translate(),
            defaultDesc = "PhobosRadioSat_LaunchDesc".Translate(),
            icon = UI.SatelliteTextures.Launch,
            action = () => Satellites.Launch(silo),
        };
        if (Satellites.LaunchRefusal(silo) is { } why) launch.Disable(why);
        yield return launch;
        // Radio 0.103.0: when each satellite next passes over each home.
        yield return UI.Window_SatellitePasses.Button();
        // Radio 0.238.0 (SPL5): the planner.
        yield return UI.Window_SatellitePlanner.Button();
    }
}

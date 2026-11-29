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
    static Texture2D? launchIcon;

    /// <summary>The night run's button picture, or the silo's own picture until it ships: never the game's red X.</summary>
    static Texture2D LaunchIcon => launchIcon ??= ContentFinder<Texture2D>.Get("Phobos/Radio/Satellites/Launch", reportFailure: false)
        ?? ContentFinder<Texture2D>.Get("Phobos/Radio/Things/Satellites/LaunchSilo", reportFailure: false) ?? BaseContent.BadTex;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent is not Building silo || parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Command_Action
        {
            defaultLabel = "PhobosRadioSat_LaunchLabel".Translate(),
            defaultDesc = "PhobosRadioSat_LaunchDesc".Translate(),
            icon = LaunchIcon,
            action = () => Satellites.Launch(silo),
        };
        if (Satellites.LaunchRefusal(silo) is { } why) launch.Disable(why);
        yield return launch;
    }
}

using System.Collections.Generic;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>The pad's launcher part: the kit's, with which way the beacon heads and the name its load is saved under.</summary>
public class CompProperties_BeaconPad : CompProperties_PhobosLauncher
{
    /// <summary>Which way the beacon heads at launch, in degrees from north towards east.</summary>
    public float headingDegrees = 45f;

    public CompProperties_BeaconPad()
    {
        compClass = typeof(CompBeaconPad);
        saveKey = "DthorgaSatelliteExample_PadLoaded";
    }
}

/// <summary>
/// The pad's Launch button. The kit's launcher part does the work: it says why it cannot launch, spends the beacon, and puts it in orbit
/// over the pad's tile.
/// </summary>
[StaticConstructorOnStartup]
public class CompBeaconPad : CompPhobosLauncher
{
    static readonly Texture2D LaunchIcon = ContentFinder<Texture2D>.Get("UI/Commands/LaunchShip");

    CompProperties_BeaconPad PadProps => (CompProperties_BeaconPad)props;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var launch = new Command_Action
        {
            defaultLabel = "DthorgaSatelliteExample_Launch".Translate(),
            defaultDesc = "DthorgaSatelliteExample_LaunchDesc".Translate(),
            icon = LaunchIcon,
            action = LaunchNow,
        };
        if (Refusal() is { } why) launch.Disable(why);
        yield return launch;
    }

    void LaunchNow()
    {
        if (Launch<WorldObject_Beacon>(PadProps.headingDegrees * Mathf.Deg2Rad) is not { } beacon) return;
        Messages.Message("DthorgaSatelliteExample_Launched".Translate(beacon.Label.Named("BEACON")).Resolve(), new GlobalTargetInfo(beacon),
            MessageTypeDefOf.PositiveEvent);
    }
}

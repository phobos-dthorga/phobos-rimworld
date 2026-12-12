using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The satellite rocket rising out of its silo (Radio 0.107.2): the game draws its flame and smoke, not the picture (the owner, on the
/// Picks page of 30 Nov 2026: "The plume (smoke and flames) need to be rendered as SFX by the game instead; not drawn."). Under the
/// nozzle each tick, a fire glow (the flame); every <see cref="SmokeEveryTicks"/> ticks a puff of smoke left behind; now and then sparks.
/// <para>Cost: one skyfaller for its 60-tick climb, a few flecks a tick, and only where the game would show flecks at all
/// (<see cref="GenView.ShouldSpawnMotesAt(Vector3, Map, bool)"/>: on screen, effects not switched off). Nothing is saved.</para>
/// <para>Not spawned since Radio 0.423.0: the launch kit plays the rocket's rise (docs/development/launch-kit.md, LK9). Kept, with its Def, so a save
/// made during one's 60-tick climb still loads.</para>
/// </summary>
public class PhobosRocketLeaving : Skyfaller
{
    private const int SmokeEveryTicks = 2;
    private const int SparksEveryTicks = 5;
    /// <summary>The nozzle below the picture's centre, in cells: about half its drawn height (drawSize 3), authored.</summary>
    private const float NozzleBelowCentre = 1.35f;

    protected override void Tick()
    {
        base.Tick();
        if (!Spawned || Map is not { } map) return;
        Vector3 nozzle = DrawPos - new Vector3(0f, 0f, NozzleBelowCentre);
        if (!nozzle.ShouldSpawnMotesAt(map)) return;
        FleckMaker.ThrowFireGlow(nozzle, map, 1.1f);
        if (ageTicks % SmokeEveryTicks == 0) FleckMaker.ThrowSmoke(nozzle - new Vector3(0f, 0f, 0.4f), map, Rand.Range(1.2f, 2f));
        if (ageTicks % SparksEveryTicks == 0) FleckMaker.ThrowMicroSparks(nozzle, map);
    }
}

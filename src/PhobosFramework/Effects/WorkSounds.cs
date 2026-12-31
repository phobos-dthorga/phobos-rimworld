using System.Collections.Generic;
using Phobos.Framework.Environment;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Effects;

/// <summary>
/// What a work built in stages sounds like (Framework 0.1052.0; slice dl-s3, DL21 and DL22 of docs/development/boats-and-submarines/dock-looks.md): one quiet loop
/// for each work while anybody welds at it, however many do, and one clang as a ring or part of it is set. Each has a sign to see: the arcs, and the arcs along the
/// seam. The sounds are named in <see cref="PhobosBuildingFxRulesDef"/>; with none there, nothing plays. They play whatever the Building effects setting says.
/// </summary>
public static class WorkSounds
{
    /// <summary>Somebody welds at this work now. Asked again with each bit of their work; the loop ends by itself soon after the last.</summary>
    public static void Weld(Thing work)
    {
        if (PhobosBuildingFxRulesDef.Rules.weldSound is not { } loop || !Heard(work)) return;
        MapComponent_PhobosFx.For(work.Map)?.Loops.Keep(work, loop);
    }

    /// <summary>A ring or a part of it has just been set, here.</summary>
    public static void Set(Thing work, Vector3 at)
    {
        if (PhobosBuildingFxRulesDef.Rules.setSound is not { } clang || !Heard(work)) return;
        IntVec3 cell = at.ToIntVec3();
        clang.PlayOneShot(new TargetInfo(cell.InBounds(work.Map) ? cell : work.Position, work.Map));
        if (Seen.Wants("framework.work-sound", work, "set")) Seen.Note("framework.work-sound", work, clang.defName, "set");
    }

    static bool Heard(Thing work) => work.Spawned && work.Map == Find.CurrentMap;
}

/// <summary>The loops playing at things on one map, one a thing, each kept going by being asked for again and ending by itself once it is not. Never saved.</summary>
sealed class KeptLoops
{
    readonly Dictionary<Thing, Sustainer> playing = new();

    public void Keep(Thing at, SoundDef loop)
    {
        if (playing.TryGetValue(at, out Sustainer? sustainer) && !sustainer.Ended && sustainer.def == loop)
        {
            sustainer.Maintain();
            return;
        }
        playing.RemoveAll(static each => each.Value.Ended);
        if (loop.TrySpawnSustainer(SoundInfo.InMap(at, MaintenanceType.PerTickRare)) is not { } begun) return;
        playing[at] = begun;
        if (Seen.Wants("framework.work-sound", at, "weld")) Seen.Note("framework.work-sound", at, loop.defName, "weld");
    }
}

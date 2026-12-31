using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// What welding looks like (Framework 0.1051.0; docs/development/boats-and-submarines/dock-looks.md, DL7 to DL9): a small white-blue arc that flickers, and the
/// game's own sparks. One look for a mechanic at a vehicle's hull (FX31, since 0.809.0) and for the builders of anything built in stages. Looks only.
/// </summary>
public static class WeldLook
{
    /// <summary>How far from a welder's middle the weld is, in cells: at arm's length.</summary>
    const float Reach = 0.6f;
    /// <summary>The most sparks one weld throws in one pass.</summary>
    const int MostSparks = 6;

    /// <summary>Where a worker meets a thing: at arm's length toward the nearest of the cells it covers.</summary>
    public static Vector3 Meets(Thing work, Pawn worker)
    {
        CellRect over = work.OccupiedRect();
        Vector3 from = worker.DrawPos;
        var toward = new Vector3(Mathf.Clamp(from.x, over.minX + 0.5f, over.maxX + 0.5f) - from.x, 0f, Mathf.Clamp(from.z, over.minZ + 0.5f, over.maxZ + 0.5f) - from.z);
        // One who stands on the work itself welds where they face.
        if (toward.sqrMagnitude < 0.01f) toward = worker.Rotation.FacingCell.ToVector3();
        return from + Vector3.ClampMagnitude(toward, Reach);
    }

    /// <summary>A welder's own flicker, so that two side by side do not flicker as one.</summary>
    public static float SeedOf(Thing welder) => welder.thingIDNumber % 97 * 1.37f;

    /// <summary>Draws one arc for one frame. Its flicker is noise along the game's clock, never the game's random numbers.</summary>
    public static void DrawArc(Vector3 at, float seed, int now, float size, Color colour)
    {
        float flicker = 0.35f + 0.65f * Mathf.PerlinNoise(now * 0.35f, seed);
        colour.a *= flicker;
        PhobosGlow.DrawCore(at, size * (0.6f + 0.4f * flicker), colour);
        colour.a *= 0.4f;
        PhobosGlow.DrawHalo(at, size * 3f, colour);
    }

    /// <summary>Throws one pass's sparks from a weld.</summary>
    public static void Sparks(MapComponent_PhobosFx fx, Vector3 at, double perHour, FxRank rank)
    {
        int count = Mathf.Min(MostSparks, FxRule.Count(perHour, MapComponent_PhobosFx.PassTicks, Rand.Value));
        if (count == 0) return;
        FxEmission e = FxEmission.Of(FleckDefOf.MicroSparks, 0f, 0.8f);
        e.spread = 0.1f;
        e.speed = 1.2f;
        e.rank = rank;
        for (int i = 0; i < count; i++) fx.MakeAt(at, 0f, e);
    }
}

/// <summary>
/// The welds burning at buildings on one map, each held at a point for a few ticks and asked for again while the work goes on. The map's emitter
/// (<see cref="MapComponent_PhobosFx"/>) draws those on screen each frame and throws their sparks each pass. Never saved.
/// </summary>
sealed class HeldWelds
{
    struct Weld
    {
        public Thing? welder;
        public Vector3 at;
        public float seed;
        public int from, until;
    }

    readonly List<Weld> welds = new();

    public bool Any => welds.Count > 0;

    /// <summary>Keeps a welder's weld burning; one a welder, moved as they move.</summary>
    /// <returns>Whether it was not burning already.</returns>
    public bool Hold(Thing welder, Vector3 at, int ticks)
    {
        int now = Find.TickManager.TicksGame;
        var weld = new Weld { welder = welder, at = at, seed = WeldLook.SeedOf(welder), from = now, until = now + ticks };
        for (int i = 0; i < welds.Count; i++)
        {
            if (welds[i].welder != welder) continue;
            bool burning = welds[i].until >= now;
            welds[i] = weld;
            return !burning;
        }
        welds.Add(weld);
        return true;
    }

    /// <summary>One that burns by itself for a while, as along a seam.</summary>
    public void Flash(Vector3 at, float seed, int after, int ticks)
    {
        int from = Find.TickManager.TicksGame + after;
        welds.Add(new Weld { at = at, seed = seed, from = from, until = from + ticks });
    }

    public void Throw(MapComponent_PhobosFx fx, CellRect view)
    {
        int now = Find.TickManager.TicksGame;
        welds.RemoveAll(weld => weld.until < now);
        PhobosBuildingFxRulesDef rules = PhobosBuildingFxRulesDef.Rules;
        double perHour = rules.weldSparksPerHour * BuildingFx.Share(FxRank.Work);
        foreach (Weld weld in welds)
            if (weld.from <= now && view.Contains(weld.at.ToIntVec3())) WeldLook.Sparks(fx, weld.at, perHour, FxRank.Work);
    }

    public void Draw(CellRect view)
    {
        if (!BuildingFx.Shown) return;
        int now = Find.TickManager.TicksGame;
        PhobosBuildingFxRulesDef rules = PhobosBuildingFxRulesDef.Rules;
        foreach (Weld weld in welds)
            if (weld.from <= now && weld.until >= now && view.Contains(weld.at.ToIntVec3())) WeldLook.DrawArc(weld.at, weld.seed, now, rules.weldArcSize, rules.weldArc);
    }
}

using System;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Launch;

/// <summary>
/// One launch being played on a map (Framework 0.634.0; docs/development/launch-kit.md, LK2, LK4 and LK5): the body rising from its launcher with its
/// flame, the smoke column laid behind it, and the bursts at its throw and ignition. Purely a picture: nothing of it is saved, and what the launch
/// does is the caller's, decided before it plays. Made by <see cref="LaunchKit.Play"/>.
/// <para>Smoke is the game's own flecks (our Defs, on the game's smoke and glow textures), which the game draws in batches; the body and flame are a
/// few meshes drawn each frame while the map is on screen. Puffs are laid only where the game would show flecks at all
/// (<see cref="GenView.ShouldSpawnMotesAt(Vector3, Map, bool)"/>), and under the map's budget (<see cref="LaunchRule"/>).</para>
/// <para>Where a puff is thrown is jittered a little by <see cref="Rand"/>: a picture only, which no outcome reads.</para>
/// </summary>
public sealed class LaunchPlay
{
    public readonly Map Map;
    public readonly Vector3 Origin;
    public readonly PhobosLaunchLookDef Look;
    readonly Material? body;
    readonly Func<bool>? ready;
    readonly Action? done;
    /// <summary>The tick it may start from (a ripple behind the last launch on the map, LK8), and the tick it did; -1 until then.</summary>
    internal int NotBefore;
    public int Started { get; private set; } = -1;
    float lastPuffHeight = float.NaN;
    bool lit, plateDropped;
    int plateFrom = -1;
    Vector3 plateAt;

    internal LaunchPlay(Map map, Vector3 origin, PhobosLaunchLookDef look, Material? body, Func<bool>? ready, Action? done)
    {
        Map = map;
        Origin = origin;
        Look = look;
        this.body = body;
        this.ready = ready;
        this.done = done;
    }

    bool Cold => Look.start == LaunchStart.Cold;
    int Age => Started < 0 ? -1 : Find.TickManager.TicksGame - Started;
    int SinceIgnition => Age - (Cold ? Look.throwTicks : 0);

    /// <summary>Whether it has finished, and may be forgotten.</summary>
    public bool Over => Started >= 0 && Age >= Look.playTicks;

    /// <summary>How high its body stands now, in cells above the launcher.</summary>
    public float Height => LaunchRule.Height(Math.Max(0, Age), Look.accel, Cold ? Look.throwTicks : 0, Look.throwSpeed);

    /// <summary>A tick of it: starts it once it may, then lays its smoke and bursts. Returns how many puffs it laid, for the map's budget.</summary>
    internal int Tick(int alive, LaunchSmoke level)
    {
        int now = Find.TickManager.TicksGame;
        if (Started < 0)
        {
            if (now < NotBefore || ready != null && !ready()) return 0;
            Started = now;
            return Begin(alive, level);
        }
        int laid = 0;
        if (Cold && !lit && Age >= Look.throwTicks - 4 && !plateDropped && !Look.plateTexPath.NullOrEmpty())
        {
            plateDropped = true;
            plateFrom = now;
            plateAt = Origin + new Vector3(0f, 0f, Height);
        }
        if (Cold && !lit && Age >= Look.throwTicks) laid += Ignite(alive, level);
        if (lit) laid += Column(alive, level);
        if (Over) done?.Invoke();
        return laid;
    }

    int Begin(int alive, LaunchSmoke level)
    {
        IntVec3 cell = Origin.ToIntVec3();
        if (!Cold) return Ignite(alive, level);
        // Thrown out by gas: a column of it up from the mouth, a ring of it along the ground.
        if (Look.throwShake > 0f && Map == Find.CurrentMap) Find.CameraDriver.shaker.DoShake(Look.throwShake);
        Look.throwSound?.PlayOneShot(new TargetInfo(cell, Map));
        int count = LaunchRule.BurstCount(Look.gasPuffs, alive, level);
        int laid = 0;
        for (int i = 0; i < count; i++)
        {
            bool ring = i % 2 == 0;
            float angle = ring ? i * 360f / count : Rand.Range(-25f, 25f);
            float speed = ring ? Look.groundCloudSpeed * 1.4f : Look.throwSpeed * Rand.Range(0.6f, 1.1f);
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Gas, Origin, Look.puffSize * Rand.Range(1.1f, 1.8f), angle, speed, Look.gasColour,
                Look.puffLifeTicks * 0.6f * LaunchRule.LifeFactor(level));
        }
        return laid;
    }

    int Ignite(int alive, LaunchSmoke level)
    {
        lit = true;
        IntVec3 cell = Origin.ToIntVec3();
        Vector3 at = Origin + new Vector3(0f, 0f, Height);
        if (Look.ignitionShake > 0f && Map == Find.CurrentMap) Find.CameraDriver.shaker.DoShake(Look.ignitionShake);
        Look.ignitionSound?.PlayOneShot(new TargetInfo(cell, Map));
        Look.climbSound?.PlayOneShot(new TargetInfo(cell, Map));
        if (!GenView.ShouldSpawnMotesAt(Origin, Map)) return 0;
        if (Look.flashSize > 0f) FleckMaker.Static(at, Map, FleckDefOf.ExplosionFlash, Look.flashSize);
        if (Look.glowSize > 0f) Map.flecks.CreateFleck(FleckMaker.GetDataStatic(Origin, Map, LaunchKitDefOf.PhobosLaunch_Glow, Look.glowSize));
        int laid = 0;
        // The cloud along the ground: all of it at a hot launch, the low flame's downwash at a cold one, and the cold one's thin ring.
        int cloud = LaunchRule.BurstCount((int)Math.Round(Look.groundCloud * (Cold ? Look.downwash : 1f)), alive, level);
        for (int i = 0; i < cloud; i++)
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Cloud, Origin, Look.groundCloudSize.RandomInRange, i * 360f / cloud + Rand.Range(-10f, 10f),
                Look.groundCloudSpeed * Rand.Range(0.7f, 1.3f), Look.puffColour, Look.groundCloudLifeTicks * LaunchRule.LifeFactor(level));
        if (Cold)
        {
            int ring = LaunchRule.BurstCount(Look.shockRing, alive, level);
            for (int i = 0; i < ring; i++)
                laid += Throw(LaunchKitDefOf.PhobosLaunch_Puff, at, Look.puffSize * 0.6f, i * 360f / ring, Look.groundCloudSpeed * 3f, Look.gasColour, 50f);
        }
        return laid;
    }

    /// <summary>The column: puffs laid between where the nozzle was a tick ago and where it is now, a share of their size apart.</summary>
    int Column(int alive, LaunchSmoke level)
    {
        if (!GenView.ShouldSpawnMotesAt(Origin, Map)) return 0;
        float thrust = LaunchRule.Thrust(SinceIgnition, Look.rampTicks, Look.boosterTicks, Look.sustain);
        if (thrust <= 0.01f) return 0;
        float nozzle = Height - Look.nozzleBelow;
        if (float.IsNaN(lastPuffHeight)) lastPuffHeight = nozzle;
        int pressure = LaunchRule.Pressure(alive, level);
        float size = Look.puffSize * (0.6f + 0.4f * thrust);
        float step = LaunchRule.Spacing(size, Look.spacing, pressure);
        int most = LaunchRule.PuffsNow(alive, level), laid = 0;
        float life = Look.puffLifeTicks * LaunchRule.LifeFactor(level) * (pressure >= 1 ? 0.5f : 1f);
        while (lastPuffHeight + step <= nozzle && laid < most)
        {
            lastPuffHeight += step;
            var at = Origin + new Vector3(Rand.Range(-0.08f, 0.08f), 0f, lastPuffHeight);
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Puff, at, size, 180f + Rand.Range(-12f, 12f), Look.exhaustSpeed * thrust, Look.puffColour, life);
            if (laid % 2 == 1) Throw(LaunchKitDefOf.PhobosLaunch_Lit, at, size * 0.8f, 180f, Look.exhaustSpeed * thrust, Look.litColour, 20f, counts: false);
        }
        // Too far behind to catch up this tick: skip ahead, so the column never trails a tick's worth behind the nozzle.
        if (lastPuffHeight + step <= nozzle) lastPuffHeight = nozzle - step;
        return laid;
    }

    int Throw(FleckDef def, Vector3 at, float size, float angle, float speed, Color colour, float lifeTicks, bool counts = true)
    {
        if (!GenView.ShouldSpawnMotesAt(at, Map)) return 0;
        FleckCreationData data = FleckMaker.GetDataStatic(at, Map, def, size);
        data.velocityAngle = angle;
        data.velocitySpeed = speed * 60f;
        data.rotationRate = Rand.Range(-30f, 30f);
        data.instanceColor = colour;
        data.solidTimeOverride = Math.Max(0.1f, lifeTicks / 60f - def.fadeInTime - def.fadeOutTime);
        Map.flecks.CreateFleck(data);
        return counts ? 1 : 0;
    }

    static readonly MaterialPropertyBlock block = new();
    static Material? flame;
    static Material Flame => flame ??= MaterialPool.MatFrom("Things/Mote/FireGlow", ShaderDatabase.MoteGlow, Color.white);

    /// <summary>Draws the body, its flame and a falling plate, while the map is the one on screen. A few meshes.</summary>
    internal void Draw()
    {
        if (Started < 0) return;
        int age = Age;
        float fade = Mathf.Clamp01((Look.playTicks - age) / 20f);
        float altitude = AltitudeLayer.Skyfaller.AltitudeFor();
        Vector3 centre = Origin + new Vector3(0f, 0f, Height);
        centre.y = altitude;
        if (lit)
        {
            float thrust = LaunchRule.Thrust(SinceIgnition, Look.rampTicks, Look.boosterTicks, Look.sustain);
            float outer = Look.coreLength * Look.outerFactor * thrust, core = Look.coreLength * thrust;
            if (outer > 0.05f)
            {
                Mesh(centre + new Vector3(0f, -0.01f, -Look.nozzleBelow - outer / 2f), new Vector2(Look.flameWidth, outer), Flame, Look.flameColour, fade);
                Mesh(centre + new Vector3(0f, -0.005f, -Look.nozzleBelow - core / 2f), new Vector2(Look.flameWidth / 3f, core), Flame, Look.coreColour, fade);
            }
        }
        if (body != null) Mesh(centre, Look.bodySize, body, Color.white, fade);
        if (plateFrom >= 0 && Find.TickManager.TicksGame - plateFrom < 60 && LaunchKit.Plate(Look) is { } plate)
        {
            float t = (Find.TickManager.TicksGame - plateFrom) / 60f;
            Vector3 at = plateAt + new Vector3(t * 1.2f, 0f, -t * 1.6f);
            at.y = altitude - 0.01f;
            Mesh(at, new Vector2(Look.plateSize, Look.plateSize), plate, Color.white, 1f - t);
        }
    }

    static void Mesh(Vector3 at, Vector2 size, Material material, Color colour, float alpha)
    {
        colour.a *= alpha;
        block.SetColor(ShaderPropertyIDs.Color, colour);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, Quaternion.identity, new Vector3(size.x, 1f, size.y)), material, 0, null, 0, block);
    }
}

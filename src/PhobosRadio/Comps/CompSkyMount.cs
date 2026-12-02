using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A mount that turns and tilts an antenna across the sky (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG2). The antenna comp beside it says what it
/// hears (<see cref="CompProperties_Antenna.skyGainDbi"/>); this says what it follows and draws it. Paces and sizes authored.
/// </summary>
public class CompProperties_SkyMount : CompProperties
{
    /// <summary>The turning head's picture, pointing up the canvas, its mount at the middle; none draws nothing.</summary>
    public string? headTexPath;
    public Vector2 headDrawSize = new(2f, 2f);
    /// <summary>Where the head turns, from the building's centre, in cells.</summary>
    public Vector3 headOffset = Vector3.zero;
    /// <summary>How fast it turns and tilts, in degrees a tick, for looks: a link takes it as pointed.</summary>
    public float degreesPerTick = 0.4f;

    public CompProperties_SkyMount() => compClass = typeof(CompSkyMount);
}

/// <summary>What a mount follows, and whether it is up now.</summary>
public sealed record SkyTarget(WorldObject_PhobosSatellite Satellite, bool Up, int RisesInTicks);

/// <summary>
/// The turning mount of a tracking beam: it follows the satellite that passes over, the one with this home's mail first, then rests on a geostationary one, or
/// waits where the next one rises. Without power it stays as it is, and its antenna hears only what its sides do.
/// <para>A link to any satellite takes the beam as pointed at it [simplification]: a real one serves one satellite at a time.</para>
/// <para>Cost: what to follow, once a rare tick for a map with one; the aim's few sines and one mesh a frame, only while it is on screen.</para>
/// </summary>
public class CompSkyMount : ThingComp
{
    /// <summary>How high above the horizon it waits for a satellite to rise, in degrees.</summary>
    const float WaitingDegrees = 5f;
    const float CloseDegrees = 4f;

    CompPowerTrader? power;
    Material? headMat;
    float bearing = float.NaN, elevation;
    int shownTick;

    public CompProperties_SkyMount Props => (CompProperties_SkyMount)props;

    /// <summary>Whether it can turn: it has power, or needs none.</summary>
    public bool HasPower => (power ??= parent.GetComp<CompPowerTrader>()) is not { PowerOn: false };

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
    }

    /// <summary>Its antenna is heard by the net again at once when its power comes or goes.</summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (parent.Spawned && signal is CompPowerTrader.PowerTurnedOnSignal or CompPowerTrader.PowerTurnedOffSignal) RadioNet.For(parent.Map).MarkDirty();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!HasPower || SkyMounts.Target(parent.Map) is not { Up: true } target) return;
        string kind = target.Satellite.Geostationary ? "geostationary" : "passing";
        if (!Seen.Wants("radio.sky-mount", parent, kind)) return;
        (float at, float high) = SkyMounts.AimAt(parent.Map.Tile, target.Satellite);
        Seen.Note("radio.sky-mount", parent, target.Satellite.Label, kind,
            new[] { new KeyValuePair<string, double>("bearing", at), new KeyValuePair<string, double>("elevation", high) });
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.headTexPath.NullOrEmpty()) return;
        headMat ??= MaterialPool.MatFrom(Props.headTexPath, ShaderDatabase.Cutout);
        Turn();
        (double onScreen, double length) = SkyAim.OnScreen(bearing, elevation);
        Vector3 pos = parent.DrawPos + Props.headOffset;
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        // Never drawn so short that it cannot be seen.
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.AngleAxis((float)onScreen, Vector3.up),
            new Vector3(Props.headDrawSize.x, 1f, Props.headDrawSize.y * Mathf.Max(0.35f, (float)length))), headMat, 0);
    }

    /// <summary>Moves what is shown toward what it follows, by the ticks gone since it was last drawn.</summary>
    void Turn()
    {
        int now = Find.TickManager.TicksGame;
        // One that never had anything to follow rests where its own number says, so a row of them does not stand in step.
        if (float.IsNaN(bearing)) (bearing, elevation, shownTick) = (parent.thingIDNumber * 37f % 360f, WaitingDegrees, now - 10000);
        float step = Mathf.Max(0, now - shownTick) * Props.degreesPerTick;
        shownTick = now;
        if (step <= 0 || !HasPower || SkyMounts.Target(parent.Map) is not { } target) return;
        (float at, float high) = SkyMounts.AimAt(parent.Map.Tile, target.Satellite);
        if (!target.Up)
        {
            at = SkyMounts.RisesAt(parent.Map.Tile, target);
            high = WaitingDegrees;
        }
        bearing = Mathf.Repeat(Mathf.MoveTowardsAngle(bearing, at, step), 360f);
        elevation = Mathf.MoveTowards(elevation, high, step);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true } || !HasPower) return string.Empty;
        if (SkyMounts.Target(parent.Map) is not { } target) return "PhobosRadioSky_NothingPasses".Translate().Resolve();
        NamedArgument call = target.Satellite.Label.Named("CALL");
        if (!target.Up) return "PhobosRadioSky_Waiting".Translate(call, target.RisesInTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        (float at, float high) = SkyMounts.AimAt(parent.Map.Tile, target.Satellite);
        return (target.Satellite.Geostationary ? "PhobosRadioSky_RestsOn" : "PhobosRadioSky_Follows").Translate(call, RadarWarning.CompassOf(at).Named("DIRECTION"),
            high.ToString("0").Named("DEGREES")).Resolve();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Spawned && parent.Faction is { IsPlayer: true }) yield return UI.Window_SatellitePasses.Button();
    }
}

using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An aircraft's camera over a map (Framework 0.940.0; JS9 in docs/development/vehicle-f35b-signature-sensors.md): it looks at one place at a time, by day and,
/// by heat, at night. The player keeps it on a spot, a person or a vehicle, which it follows; left alone it looks at the ground beneath her, or at the middle of a gunship's circle, and turns to what
/// a run is laid on. It lifts the game's own fog where it looks at open ground, lights a target for a laser-guided bomb, and sees what a strike left. Smoke, fog
/// and hard snow blind it, and it sees through no roof.
/// <para>Where it is kept is the player's order of the moment and is not saved: a loaded game looks beneath her again. Cost: a look every
/// <see cref="CameraEveryTicks"/> ticks, only in the air, over some 250 cells.</para>
/// </summary>
public partial class CompPhobosFlight
{
    const int CameraEveryTicks = 30;

    /// <summary>How near the place it is kept on a bomb's target must lie for its light to be on it, cells [authored].</summary>
    const float LightKeptCells = 3f;

    // Not saved: the player's order of the moment.
    LocalTargetInfo cameraOn = LocalTargetInfo.Invalid;

    static readonly List<AircraftSensorSpec> cameras = new();

    /// <summary>Her camera, while it works; null without one. Of two, the one that looks farthest now (Framework 0.1009.0).</summary>
    public AircraftSensorSpec? Camera => BestCamera(lights: false);

    AircraftSensorSpec? BestCamera(bool lights)
    {
        AircraftSensors.Carried(Vehicle, SensorKind.Camera, cameras);
        AircraftSensorSpec? best = null;
        foreach (AircraftSensorSpec camera in cameras)
            if ((!lights || camera.lightsTargets) && (best == null || camera.ReachNow(Vehicle.Map) > best.ReachNow(Vehicle.Map)) && AircraftSensors.Works(Vehicle, camera)) best = camera;
        return best;
    }

    /// <summary>Whether one of her cameras that work lights a target for a laser-guided bomb.</summary>
    public bool LightsTargets => BestCamera(lights: true) != null;

    float CameraReach(AircraftSensorSpec camera) => camera.ReachNow(Vehicle.Map);

    /// <summary>What it looks at while it is kept on nothing: the ground beneath her, or the middle of the circle a gunship flies (Framework 0.1009.0).</summary>
    IntVec3 LooksBy => state == FlightState.Orbit && !float.IsNaN(orbitX) && SideGuns.Of(Vehicle) != null ? GunLineLanding.CellAt(orbitX, orbitZ) : GunLineLanding.CellAt(x, z);

    /// <summary>Where it is kept, or invalid while it looks beneath her.</summary>
    public LocalTargetInfo CameraOn => cameraOn;

    /// <summary>Whether what it is kept on (or anything, while it is kept on nothing) leaves this place in its picture, <paramref name="within"/> cells round.</summary>
    public bool CameraCovers(IntVec3 cell, float within) => !cameraOn.IsValid || cameraOn.Cell.InHorDistOf(cell, within);

    bool CameraReaches(IntVec3 cell, float reach)
    {
        double dx = x - cell.x - 0.5, dz = z - cell.z - 0.5;
        return dx * dx + dz * dz <= reach * reach;
    }

    /// <summary>How far a light aboard her reaches for a laser-guided bomb on this place, cells; 0 without one (AR24). Her camera carries one where its figures say
    /// so, for the place it is kept on; <paramref name="elsewhere"/>: that is the only light she has, and it is kept on another place.</summary>
    public float TargetLightCells(IntVec3 cell, out bool elsewhere)
    {
        elsewhere = false;
        float own = testLight ? TestLightCells : Vehicle.def.GetModExtension<PhobosTargetLightExtension>()?.reachCells ?? 0f;
        if (BestCamera(lights: true) is not { } camera || CameraReach(camera) <= own) return own;
        if (CameraCovers(cell, LightKeptCells)) return CameraReach(camera);
        elsewhere = own <= 0f;
        return own;
    }

    /// <summary>Why it cannot be turned now, or null.</summary>
    public string? CameraRefusal() => Camera != null ? null
        : "PhobosCamera_RefuseOut".Translate(Vehicle.LabelShort.Named("VEHICLE"), (AircraftSensors.WhyOut(Vehicle, SensorKind.Camera) ?? "").Named("WHY")).Resolve();

    /// <summary>Keeps it on a spot, a person or a vehicle (the player's order), or says why not.</summary>
    public void KeepCameraOn(LocalTargetInfo target)
    {
        string? why = CameraRefusal();
        if (why == null && (!target.IsValid || !CameraReaches(target.Cell, CameraReach(Camera!))))
            why = "PhobosCamera_RefuseFar".Translate(((int)CameraReach(Camera!)).Named("CELLS")).Resolve();
        if (why != null)
        {
            Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        cameraOn = target;
        Messages.Message("PhobosCamera_MsgKept".Translate(Vehicle.LabelShort.Named("VEHICLE"), CameraTargetLabel.Named("TARGET")).Resolve(), Vehicle, MessageTypeDefOf.SilentInput,
            historical: false);
        if (Seen.Wants("aircraft.camera-kept", Vehicle, target.HasThing ? "thing" : "spot"))
            Seen.Note("aircraft.camera-kept", Vehicle, target.Thing?.def.defName, target.HasThing ? "thing" : "spot",
                new[] { new KeyValuePair<string, double>("cells", target.Cell.DistanceTo(GunLineLanding.CellAt(x, z))), new KeyValuePair<string, double>("reach", CameraReach(Camera!)) });
        CameraLook();
    }

    /// <summary>Back to where it looks by itself.</summary>
    public void FreeCamera() => cameraOn = LocalTargetInfo.Invalid;

    string CameraTargetLabel => cameraOn.Thing?.LabelShort ?? "PhobosCamera_ASpot".Translate().Resolve();

    /// <summary>Its line in the inspect pane while it is kept on something: on what, and whether it sees it. Null otherwise.</summary>
    string? CameraInspect()
    {
        if (!cameraOn.IsValid) return null;
        string key = Camera is not { } camera ? "PhobosCamera_InspectOut" : !CameraReaches(cameraOn.Cell, CameraReach(camera)) ? "PhobosCamera_InspectFar"
            : StrikeSight.HiddenBy(Vehicle.Map, cameraOn.Cell) switch
            {
                StrikeUnseen.Smoke => "PhobosCamera_InspectSmoke",
                StrikeUnseen.Weather => "PhobosCamera_InspectWeather",
                _ => "PhobosCamera_InspectSees",
            };
        return key.Translate(CameraTargetLabel.Named("TARGET")).Resolve();
    }

    void CameraStep(int now)
    {
        if ((now + Vehicle.thingIDNumber) % CameraEveryTicks == 0) CameraLook();
    }

    void CameraLook()
    {
        Map map = Vehicle.Map;
        // What it was kept on is dead, gone or off the map.
        if (cameraOn.HasThing && (cameraOn.Thing is not { Spawned: true } on || on.Map != map || on is Pawn { Dead: true })) cameraOn = LocalTargetInfo.Invalid;
        if (Vehicle.Faction is not { IsPlayer: true }) return;
        IntVec3 at = cameraOn.IsValid ? cameraOn.Cell : LooksBy;
        if (!at.InBounds(map)) return;
        // Her camera, and where it cannot see, a radar that maps the ground (Framework 0.1009.0).
        float sees = Camera is { } camera && CameraReaches(at, CameraReach(camera)) && StrikeSight.HiddenBy(map, at) == StrikeUnseen.None ? camera.seesCells : 0f;
        if (CarriedRadars.Mapping(Vehicle) is { } radar && radar.seesCells > sees && GunSight.RadarSees(Vehicle, at)) sees = radar.seesCells;
        if (sees <= 0f) return;
        int shown = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(at, sees, useCenter: true))
        {
            if (!cell.InBounds(map) || !map.fogGrid.IsFogged(cell) || cell.Roofed(map)) continue;
            map.fogGrid.Unfog(cell);
            shown++;
        }
        if (shown > 0 && Seen.Wants("aircraft.camera-revealed", Vehicle)) Seen.Note("aircraft.camera-revealed", Vehicle, values: new[] { new KeyValuePair<string, double>("cells", shown) });
    }

    /// <summary>While she is selected: a line to what it is kept on and a ring round what it shows; red where it cannot see it.</summary>
    void DrawCamera()
    {
        if (!cameraOn.IsValid || !Find.Selector.IsSelected(Vehicle) || Camera is not { } camera) return;
        bool sees = CameraReaches(cameraOn.Cell, CameraReach(camera)) && StrikeSight.HiddenBy(Vehicle.Map, cameraOn.Cell) == StrikeUnseen.None;
        Vector3 at = cameraOn.HasThing ? cameraOn.Thing.DrawPos : cameraOn.Cell.ToVector3Shifted();
        GenDraw.DrawLineBetween(Vehicle.DrawPos, at, sees ? SimpleColor.White : SimpleColor.Red);
        GenDraw.DrawRadiusRing(cameraOn.Cell, camera.seesCells, sees ? Color.white : Color.red);
    }
}

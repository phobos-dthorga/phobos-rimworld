using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Slice 3 of vehicles' visual effects (Framework 0.326.0; docs/development/vehicle-effects.md; the owner's go-ahead of 26 Nov 2026): lamps
/// seen on the vehicle while their electrical load runs (headlamps and tail lamps, brake lamps as it slows, an aircraft's or boat's navigation
/// lights, a recovery beacon at work), a salvo's flares and chaff, and heat shimmer behind turbines and jets. Lamps and burning flares are
/// drawn each frame (<see cref="IFxDrawn"/>), so they stay on a moving, turning vehicle; what to draw is decided at each pass of the emitter,
/// so a frame costs only the draw calls. The glows are the game's own fire glow, tinted, and the shimmer the game's own heat-distortion
/// shader: no picture or shader of ours. Nothing is saved.
/// </summary>
public sealed partial class VehicleMotionFx : IFxDrawn
{
    /// <summary>The loads with lamps, and which of them burn, as of the last pass (the comp's loads change with its fittings: the recovery
    /// winch brings its beacon).</summary>
    readonly List<ElectricalLoadSpec> lampLoads = new();
    readonly List<bool> lampLit = new();
    bool anyLampLit;
    int brakeUntil = -1;
    float lastSpeed;

    /// <summary>Its speed over the ground at the last pass, cells a second (Framework 0.479.0: a salvo's flares keep some of it).</summary>
    float airSpeed;

    static FleckDef? shimmer;
    static FleckDef Shimmer => shimmer ??= DefDatabase<FleckDef>.GetNamedSilentFail("PhobosFleck_HeatShimmer") ?? FleckDefOf.HeatGlow;

    /// <summary>Half the vehicle's drawn picture's length and width, cells (an aircraft's wingtips reach past its footprint).</summary>
    static (float halfLength, float halfWidth) DrawnHalf(VehiclePawn vehicle)
    {
        Vector2 size = vehicle.VehicleDef.graphicData?.drawSize ?? Vector2.zero;
        (float l, float w) = VehicleFx.Half(vehicle);
        return (Mathf.Max(l, size.y / 2f), Mathf.Max(w, size.x / 2f));
    }

    // ---- Lamps ----

    /// <summary>Which loads' lamps burn now, and whether it is braking: looked at each pass.</summary>
    void LookAtLamps(VehiclePawn v, float speed, bool onGround)
    {
        anyLampLit = false;
        lampLoads.Clear();
        lampLit.Clear();
        bool hasBrakeLamps = false;
        foreach (ElectricalLoadSpec load in comp.Loads)
        {
            if (load.lamps is not { Count: > 0 } lamps) continue;
            foreach (LampSpec lamp in lamps) hasBrakeLamps |= lamp.brake;
            // The headlights by their own rule, which reaches other factions' vehicles too; any other load by whether it runs.
            // Framework 0.366.0: only the load the headlights' beam belongs to; a searchlight's lamp follows its own load.
            bool lit = load.beam != null && comp.Beams.Casts(load) ? comp.Beams.On : comp.LoadActive(load.name);
            lampLoads.Add(load);
            lampLit.Add(lit);
            if (!lit) continue;
            anyLampLit = true;
            if (Seen.Wants("vehicles.fx-lamps", v, load.name)) Seen.Note("vehicles.fx-lamps", v, null, load.name);
        }
        LookAtIndicators(v, onGround);
        LookAtCab(v);
        LookAtWelders(v);
        if (hasBrakeLamps && onGround)
        {
            PhobosVehicleFxRulesDef r = Rules;
            if (FxRule.Slowing(lastSpeed, speed, r.groundMinSpeed, r.brakeDropShare))
            {
                brakeUntil = Find.TickManager.TicksGame + (int)(r.brakeHoldSeconds * GenTicks.TicksPerRealSecond);
                if (Seen.Wants("vehicles.fx-brake-lamps", v)) Seen.Note("vehicles.fx-brake-lamps", v, lastSpeed.ToString("0.0") + " cells/s");
            }
        }
        lastSpeed = onGround ? speed : 0f;
    }

    public void Draw(Map map)
    {
        if (VehicleFx.Level == FxLevel.Off) return;
        VehiclePawn v = comp.Vehicle;
        int now = Find.TickManager.TicksGame;
        bool braking = now < brakeUntil;
        if (anyLampLit || braking || indicatorSide != 0) DrawLamps(v, now, braking);
        if (cabLit) DrawCab(v);
        if (welds.Count > 0) DrawWelds(now);
    }

    void DrawLamps(VehiclePawn v, int now, bool braking)
    {
        float heading = MapComponent_PhobosFx.HeadingOf(v);
        Vector3 centre = v.DrawPos;
        (float footLength, float footWidth) = VehicleFx.Half(v);
        (float drawnLength, float drawnWidth) = DrawnHalf(v);
        float brakeScale = Rules.brakeGlowScale;
        for (int n = 0; n < lampLoads.Count; n++)
        {
            bool lit = lampLit[n];
            // Framework 0.808.0 (FX24): the aircraft's landing lights, their beam's load, shine brighter while it takes off or lands, with
            // their pool on the ground ahead of the point beneath it.
            bool landing = lit && landingShare > 0f && lampLoads[n].beam != null && comp.Beams.Casts(lampLoads[n]);
            if (landing) DrawLandingPool(v, heading);
            foreach (LampSpec lamp in lampLoads[n].lamps!)
            {
                bool braked = lamp.brake && braking;
                // Framework 0.809.0 (FX29): an indicator lamp on the side it turns to flashes by its own pattern, its load running or not.
                bool signalling = lamp.indicator && indicatorSide != 0 && System.Math.Sign(lamp.right) == indicatorSide;
                if (!braked && (!(lit || signalling)
                    || !FxRule.LampLit(lamp.pattern == LampPattern.Flash, now, lamp.periodSeconds * GenTicks.TicksPerRealSecond, lamp.phase, lamp.litShare)))
                {
                    continue;
                }
                float length = lamp.drawn ? drawnLength : footLength, width = lamp.drawn ? drawnWidth : footWidth;
                (double ox, double oz) = FxRule.Offset(heading, lamp.forward * length, lamp.right * width);
                Color colour = lamp.colour;
                float size = lamp.size;
                if (braked)
                {
                    colour.a = 1f;
                    size *= brakeScale;
                }
                else if (landing)
                {
                    colour.a = 1f;
                    size *= Rules.landingLampBoost;
                }
                PhobosGlow.Draw(new Vector3(centre.x + (float)ox, 0f, centre.z + (float)oz), size, colour);
            }
        }
    }

    // ---- Flares and chaff ----

    /// <summary>
    /// A salvo fired from an aircraft on a map (AirCombat.SpendSalvo; Framework 0.479.0, ACM1 to ACM7): its programme's cartridges leave one by
    /// one, flares thrown out to both sides and falling from the aircraft's drawn height, chaff blooming behind, each with its pop. Handed to
    /// the map's flares, which keep them going on their own. Nothing with the setting off.
    /// </summary>
    public static void Salvo(VehiclePawn vehicle)
    {
        if (VehicleFx.Level == FxLevel.Off || !vehicle.Spawned || MapComponent_PhobosFlares.For(vehicle.Map) is not { } flares) return;
        PhobosVehicleFxRulesDef r = Rules;
        float heading = MapComponent_PhobosFx.HeadingOf(vehicle);
        (float drawnLength, _) = DrawnHalf(vehicle);
        (double sx, double sz) = FxRule.Offset(heading, -drawnLength * 0.3, 0);
        Vector3 from = vehicle.DrawPos + new Vector3((float)sx, 0f, (float)sz);
        float speed = MapComponent_PhobosFx.For(vehicle.Map)?.SourceOf(vehicle) is VehicleMotionFx source ? source.airSpeed : 0f;
        int cartridges = AirCombat.SalvoCartridges(vehicle);
        int flareCount = AirCombat.SalvoFlares(vehicle);
        flares.Launch(new FlareSalvo
        {
            from = from,
            drop = DropOf(vehicle, r),
            heading = heading,
            speed = speed,
            cartridges = cartridges,
            flares = flareCount,
            seconds = AirCombat.SalvoProgrammeSeconds(vehicle),
        }, LookOf(r));
        if (Seen.Wants("aircraft.fx-flares", vehicle)) Seen.Note("aircraft.fx-flares", vehicle, flareCount + " flares", AirCombat.LongProgramme(vehicle) ? "long" : "short");
    }

    /// <summary>From the ground beneath to the aircraft as drawn: on our flight, the way its shadow slides; on another mod's, the same rule with
    /// the rules' height; on the ground, nothing.</summary>
    static Vector3 DropOf(VehiclePawn vehicle, PhobosVehicleFxRulesDef r)
    {
        (double x, double z) offset;
        if (FlightRegistry.Get(vehicle) is { } flight) offset = FlightPathRule.ShadowOffset(flight.Climb, flight.Props.flightHeightMetres / FlightRules.MetresPerCell);
        else if (OnMapFlight.Airborne(vehicle)) offset = FlightPathRule.ShadowOffset(OnMapFlight.Climb(vehicle), r.flareFallCells / 0.25f);
        else return Vector3.zero;
        // The shadow lies where the ground beneath is drawn, so the drop runs from there back up to the aircraft.
        return new Vector3(-(float)offset.x, 0f, -(float)offset.z);
    }

    static FlareLook LookOf(PhobosVehicleFxRulesDef r) => new()
    {
        lifeSeconds = r.flareSeconds,
        fallSeconds = r.flareFallSeconds,
        throwSpeed = r.flareSpeed,
        dragSeconds = r.flareDragSeconds,
        carryShare = r.flareCarryShare,
        coreSize = r.flareCoreSize,
        haloSize = r.flareSize,
        leastSizeShare = r.flareLeastSize,
        core = r.flareCore,
        halo = r.flareGlow,
        smoke = r.flareSmoke,
        smokeSize = r.flareSmokeSize,
        smokeShare = (float)FxRule.Density(VehicleFx.Level, false, r.lightShare),
        lightRadius = r.flareLightRadius,
        light = r.flareLight,
        chaffSeconds = r.chaffSeconds,
        chaffBloomSeconds = r.chaffBloomSeconds,
        chaffWidth = r.chaffWidth,
        chaff = r.chaff,
        chaffDrift = r.chaffDrift,
        pop = r.flarePop,
        popVolume = r.flarePopVolume,
    };

    /// <summary>The flash an aircraft's world icon gives as it dispenses over the world map (Framework 0.479.0, ACM8): the flares' warm colour.</summary>
    public static void WorldSalvo(VehiclePawn vehicle)
    {
        if (VehicleFx.Level == FxLevel.Off || vehicle.GetAerialVehicle() is not { } flight) return;
        Color colour = Rules.flareGlow;
        colour.a = 1f;
        Phobos.Framework.Kit.KitGlobe.Flash(() => flight.DrawPos, colour);
        if (Seen.Wants("aircraft.fx-world-flash", vehicle)) Seen.Note("aircraft.fx-world-flash", vehicle);
    }

    // ---- Heat shimmer ----

    /// <summary>Heat shimmer behind each running turbine or jet, by its output and the engine's load; behind a piston engine, none (its
    /// exhaust shows instead).</summary>
    void HeatShimmer(MapComponent_PhobosFx fx, VehiclePawn v, float density, int ticks, bool aircraft)
    {
        TurbineShimmer(fx, v, density, ticks, aircraft);
        // Framework 0.808.0 (more effects, slice fx-s4): aircraft, round two, after the shimmer at each pass. Called from here rather than
        // from the pass itself in VehicleMotionFx.cs, which another session was reworking for the boats' wakes (fx-s3) on the same day.
        AircraftRoundTwo(fx, v, density, ticks, aircraft);
    }

    void TurbineShimmer(MapComponent_PhobosFx fx, VehiclePawn v, float density, int ticks, bool aircraft)
    {
        if (!comp.EngineRunning || comp.Powertrain is not { } train) return;
        PhobosVehicleFxRulesDef r = Rules;
        EngineKind kind = train.Spec.Engine;
        float forwardShare = PipeShare(kind, r);
        if (float.IsNaN(forwardShare)) return;
        // Framework 0.808.0: where each jet pipe is comes from the one place the turbine starts and smoke trails read too.
        List<(float forward, float right)> places = EnginePlaces(v, train, aircraft, forwardShare);
        IReadOnlyList<double> outputs = train.EngineOutputs();
        double perEngine = r.shimmerPerHour * PartLoadRule.Share(r.shimmerIdleShare, comp.EngineLoad) * density;
        int engines = Mathf.Max(1, outputs.Count);
        bool made = false;
        for (int i = 0; i < engines; i++)
        {
            double output = i < outputs.Count ? outputs[i] : 1;
            int count = Mathf.Min(4, FxRule.Count(perEngine * output, ticks, Rand.Value));
            if (count <= 0) continue;
            FxEmission e = FxEmission.Of(Shimmer, 0f, r.shimmerScale);
            (float forward, float right) = i < places.Count ? places[i] : places[places.Count - 1];
            e.forward = forward;
            e.right = right;
            e.spread = 0.1f;
            e.towards = 180f;
            e.speed = 0.7f;
            for (int k = 0; k < count; k++) fx.Make(v, e);
            made = true;
        }
        if (made && Seen.Wants("vehicles.fx-shimmer", v, kind.ToString())) Seen.Note("vehicles.fx-shimmer", v, null, kind.ToString());
    }
}

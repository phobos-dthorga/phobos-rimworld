using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Aircraft, round two (Framework 0.808.0; docs/development/more-effects.md, slice fx-s4, FX24 to FX27; the owner's go of 20 Dec 2026): the
/// landing lights' look while taking off and landing, a smoke trail behind an engine failed or burning in the air, a puff and shimmer at every
/// turbine's light-up, and wingtip vortices in damp air. Each follows what the game holds: the flight's state and height, each engine's
/// working order, the engine bay's fire, the start sequence's lit engines, the air's humidity as the launches read it. Looks only, under the
/// Vehicle effects setting; nothing is saved. Until the emitter ranks its emissions (slice fx-s6), these take the default, motion.
/// </summary>
public sealed partial class VehicleMotionFx
{
    /// <summary>How many engines were lit at the last pass; -1 before the first look, so a game loaded with engines running shows no start.</summary>
    int litBefore = -1;
    Vector3 airLastPos;
    bool airHasLast;
    int airLastTick = -1;

    /// <summary>FX24, worked out at each pass for the frames until the next: the landing pool's brightness (0 none) and where the ground
    /// beneath the aircraft lies from its drawn place.</summary>
    float landingShare;
    Vector3 groundOffset;

    static FleckDef? airPuff;
    static FleckDef AirPuff => airPuff ??= DefDatabase<FleckDef>.GetNamedSilentFail("AirPuff") ?? FleckDefOf.Smoke;

    readonly List<(float forward, float right)> enginePlaces = new();

    /// <summary>Where each engine's jet pipe is on the vehicle, cells ahead of its middle and to its right, as the heat shimmer places it.</summary>
    List<(float forward, float right)> EnginePlaces(VehiclePawn v, Powertrain train, bool aircraft, float forwardShare)
    {
        enginePlaces.Clear();
        (float length, float width) = aircraft ? DrawnHalf(v) : VehicleFx.Half(v);
        float forward = forwardShare * length, plainRight = 0f;
        if (!aircraft) (forward, plainRight, _) = VehicleFx.Place(v, FxSpot.Exhaust);    // a turbine truck's stack
        int engines = Mathf.Max(1, train.EngineRoles.Count);
        IReadOnlyList<double>? arms = aircraft && engines > 1 ? train.EngineArms() : null;
        double widest = 0;
        if (arms != null) foreach (double arm in arms) widest = System.Math.Max(widest, System.Math.Abs(arm));
        PhobosVehicleFxRulesDef r = Rules;
        for (int i = 0; i < engines; i++)
        {
            float right = arms != null && widest > 0 && i < arms.Count ? (float)(arms[i] / widest) * r.shimmerSpreadShare * width : plainRight;
            enginePlaces.Add((forward, right));
        }
        return enginePlaces;
    }

    /// <summary>Where along its heading a turbine's or jet's pipe is, as a share of half the drawn length; NaN for a piston engine.</summary>
    static float PipeShare(EngineKind kind, PhobosVehicleFxRulesDef r) => kind switch
    {
        EngineKind.Turbofan => r.shimmerTurbofanForward,
        EngineKind.Turboshaft => r.shimmerTurboshaftForward,
        EngineKind.Thruster => r.shimmerThrusterForward,
        _ => float.NaN,
    };

    /// <summary>This pass's round-two looks of an aircraft or a turbine vehicle (called from the pass's heat shimmer, after it).</summary>
    void AircraftRoundTwo(MapComponent_PhobosFx fx, VehiclePawn v, float density, int ticks, bool aircraft)
    {
        int now = Find.TickManager.TicksGame;
        bool fresh = airLastTick < 0 || now - airLastTick > 2 * ticks;
        airLastTick = now;
        Vector3 pos = v.DrawPos;
        float moved = airHasLast && !fresh ? new Vector2(pos.x - airLastPos.x, pos.z - airLastPos.z).magnitude : 0f;
        if (moved > 6f) moved = 0f;    // a jump is no flight
        airLastPos = pos;
        airHasLast = true;

        CompPhobosFlight? flight = aircraft ? v.GetComp<CompPhobosFlight>() : null;
        LandingLook(v, flight);
        if (comp.Powertrain is not { } train) return;
        float pipe = PipeShare(train.Spec.Engine, Rules);
        if (float.IsNaN(pipe)) pipe = Rules.shimmerTurboshaftForward;    // a piston aircraft's smoke trail comes from about its engine
        TurbineStarts(fx, v, train, aircraft, fresh);
        if (!aircraft) return;
        EngineSmoke(fx, v, train, pipe, density, ticks, moved);
        if (flight != null) Vortices(fx, v, flight, density, ticks, moved);
    }

    // ---- FX24: landing lights while taking off and landing ----

    void LandingLook(VehiclePawn v, CompPhobosFlight? flight)
    {
        landingShare = 0f;
        if (flight == null || !flight.Airborne) return;
        PhobosVehicleFxRulesDef r = Rules;
        landingShare = (float)VehicleSignalRule.LandingPool(FlightStates.NearGround(flight.State), flight.HeightMetresNow, r.landingPoolBelowMetres);
        // From the aircraft as drawn back down to the ground beneath, the way its shadow slides (the flares' drop, turned round).
        groundOffset = -DropOf(v, r);
    }

    /// <summary>The landing lights' pool on the ground and their brighter look, drawn each frame while <see cref="landingShare"/> holds
    /// and the load is lit (called by the lamps' drawing).</summary>
    void DrawLandingPool(VehiclePawn v, float heading)
    {
        PhobosVehicleFxRulesDef r = Rules;
        (double ox, double oz) = FxRule.Offset(heading, DrawnHalf(v).halfLength + r.landingPoolAhead, 0);
        Vector3 at = v.DrawPos + groundOffset + new Vector3((float)ox, 0f, (float)oz);
        Color colour = r.landingPool;
        colour.a *= landingShare;
        PhobosGlow.DrawHalo(at, r.landingPoolSize, colour);
        if (Seen.Wants("aircraft.fx-landing-pool", v)) Seen.Note("aircraft.fx-landing-pool", v, landingShare.ToString("0.00"));
    }

    // ---- FX26: every turbine's light-up ----

    void TurbineStarts(MapComponent_PhobosFx fx, VehiclePawn v, Powertrain train, bool aircraft, bool fresh)
    {
        EngineKind kind = train.Spec.Engine;
        if (kind is not (EngineKind.Turbofan or EngineKind.Turboshaft))
        {
            litBefore = 0;
            return;
        }
        int lit = comp.EngineRunning ? comp.StartSequence.Lit().lit : 0;
        // The first look, or a return to the screen, finds the engines as they are: no start is shown for what was lit unseen.
        if (litBefore < 0 || fresh)
        {
            litBefore = lit;
            return;
        }
        (int from, int to) = VehicleSignalRule.NewlyLit(litBefore, lit);
        litBefore = lit;
        if (to <= from) return;
        PhobosVehicleFxRulesDef r = Rules;
        List<(float forward, float right)> places = EnginePlaces(v, train, aircraft, PipeShare(kind, r));
        for (int i = from; i < to && i < places.Count; i++)
        {
            FxEmission smoke = FxEmission.Of(FleckDefOf.Smoke, 0f, 0.8f);
            smoke.colour = r.turbineStartSmoke;
            smoke.forward = places[i].forward;
            smoke.right = places[i].right;
            smoke.spread = 0.15f;
            smoke.drift = true;
            VehicleFx.BurstSign(v, smoke, r.turbineStartPuffs);
            FxEmission heat = FxEmission.Of(Shimmer, 0f, r.shimmerScale);
            heat.forward = places[i].forward;
            heat.right = places[i].right;
            heat.spread = 0.1f;
            heat.towards = 180f;
            heat.speed = 0.7f;
            VehicleFx.BurstSign(v, heat, r.turbineStartShimmers);
        }
        if (Seen.Wants("aircraft.fx-turbine-start", v, kind.ToString())) Seen.Note("aircraft.fx-turbine-start", v, (to - from) + " of " + places.Count, kind.ToString());
    }

    // ---- FX25: a smoking engine in the air ----

    void EngineSmoke(MapComponent_PhobosFx fx, VehiclePawn v, Powertrain train, float pipe, float density, int ticks, float moved)
    {
        bool airborne = OnMapFlight.Airborne(v);
        if (!airborne) return;
        IReadOnlyList<string> roles = train.EngineRoles;
        bool bayBurning = FireFighting.CompOf(v) is { } fire && (fire.burning & FireZones.EngineBay) != 0;
        // The fire model knows the engine bay burns, not which engine: the one in the worst order is taken for it [a simplification].
        int burningEngine = -1;
        if (bayBurning)
        {
            IReadOnlyList<double> orders = train.EngineOrders();
            double worst = double.MaxValue;
            for (int i = 0; i < orders.Count; i++)
            {
                if (orders[i] >= worst) continue;
                worst = orders[i];
                burningEngine = i;
            }
            if (burningEngine < 0) burningEngine = 0;
        }
        float fireSize = bayBurning ? AttachedFires.Biggest(v) : 0f;
        PhobosVehicleFxRulesDef r = Rules;
        List<(float forward, float right)>? places = null;
        string? seen = null;
        int engines = Mathf.Max(1, roles.Count);
        for (int i = 0; i < engines; i++)
        {
            // Failed: the engine's own part worn or broken past working, not one starved of fuel, which stops without smoke.
            bool failed = i < roles.Count && comp.PartEfficiency(roles[i], 1f) <= TurbineModel.EngineOutBelow;
            bool burning = i == burningEngine;
            double rate = VehicleSignalRule.EngineSmoke(true, failed, burning, fireSize, r.engineSmokeFailedPerHour, r.engineSmokeBurningPerHour, r.engineSmokePerFireSize);
            int count = Mathf.Min(6, FxRule.Count(rate * density, ticks, Rand.Value));
            if (count <= 0) continue;
            places ??= EnginePlaces(v, train, aircraft: true, pipe);
            (float forward, float right) = i < places.Count ? places[i] : (pipe * DrawnHalf(v).halfLength, 0f);
            FxEmission e = FxEmission.Of(FleckDefOf.Smoke, 0f, r.engineSmokeScale * (burning ? 1.3f : 1f));
            e.colour = burning ? r.engineSmokeBurning : r.engineSmokeFailed;
            // A fault sign, as a machine's is: drawn before work and motion when the screen is busy (slice fx-s6's ranks).
            e.rank = FxRank.Warning;
            e.right = right;
            e.spread = 0.12f;
            e.drift = true;
            // Laid back along the way it flew since the last pass, so the trail is unbroken behind a fast aircraft.
            for (int k = 0; k < count; k++)
            {
                e.forward = forward - moved * k / count;
                fx.Make(v, e);
            }
            seen = burning ? "burning" : "failed";
        }
        if (seen != null && Seen.Wants("aircraft.fx-engine-smoke", v, seen)) Seen.Note("aircraft.fx-engine-smoke", v, fireSize.ToString("0.00"), seen);
    }

    // ---- FX27: wingtip vortices in damp air ----

    void Vortices(MapComponent_PhobosFx fx, VehiclePawn v, CompPhobosFlight flight, float density, int ticks, float moved)
    {
        if (!flight.Airborne || flight.HoversOnRotors || v.Map is not { } map) return;
        PhobosVehicleFxRulesDef r = Rules;
        bool near = FlightStates.NearGround(flight.State);
        if (!near) return;
        float humidity = LaunchRule.Humidity(map.TileInfo?.rainfall ?? 0f, map.weatherManager.RainRate, MapComponent_PhobosGroundWetness.OpenOn(map));
        double share = VehicleSignalRule.Vortices(humidity, r.vortexFromHumidity, near, flight.HeightMetresNow, r.vortexBelowMetres);
        if (share <= 0) return;
        (float length, float width) = DrawnHalf(v);
        bool made = false;
        foreach (float side in new[] { 0.95f, -0.95f })
        {
            int count = Mathf.Min(4, FxRule.Count(r.vortexPerHour * share * density, ticks, Rand.Value));
            if (count <= 0) continue;
            FxEmission e = FxEmission.Of(AirPuff, 0f, r.vortexScale);
            e.colour = r.vortex;
            e.right = side * width;
            e.spread = 0.05f;
            for (int k = 0; k < count; k++)
            {
                e.forward = -0.05f * length - moved * k / count;
                fx.Make(v, e);
            }
            made = true;
        }
        if (made && Seen.Wants("aircraft.fx-vortices", v)) Seen.Note("aircraft.fx-vortices", v, humidity.ToString("0.00"));
    }
}

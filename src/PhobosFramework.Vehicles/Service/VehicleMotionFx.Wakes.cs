using System.Collections.Generic;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a boat leaves on the water, and a submarine's dive, feather, surfacing and snorkel (Framework 0.807.0; slice fx-s3 of
/// docs/development/more-effects.md, FX16 to FX23). Every boat with our systems, any faction's, while on screen on the map being looked at,
/// through the core's emitter like the rest of the vehicles' effects; nothing is saved. Its flecks take the emitter's default rank, motion.
/// </summary>
/// <remarks>
/// The wake's arms are laid again each look along her heading, a rigid V at the Kelvin angle from her bow: on a straight course that is the
/// wake as it is; on a turn a real wake bends where it was made, and this one turns with her (a simplification, labelled in the record).
/// </remarks>
public sealed partial class VehicleMotionFx
{
    float lastWakeSpeed;
    float lastWakeHeading;
    bool hasWakeLast;
    int rippleArmPoint;
    CompPhobosSubmersible? submersible;
    bool submersibleRead;

    static FleckDef? wakeLine;
    static FleckDef? waterRipple;
    internal static FleckDef WakeLine => wakeLine ??= DefDatabase<FleckDef>.GetNamedSilentFail("PhobosFleck_WakeLine") ?? Rut;
    internal static FleckDef WaterRipple => waterRipple ??= DefDatabase<FleckDef>.GetNamedSilentFail("WaterRipple") ?? FleckDefOf.DustPuff;
    static PhobosWakeFxRulesDef Wake => PhobosWakeFxRulesDef.Rules;

    /// <summary>The look a dev action chose for this session, over the rules' own; null keeps the rules'.</summary>
    internal static WakeLook? LookForSession;

    static WakeLook LookNow => LookForSession ?? Wake.look;

    CompPhobosSubmersible? Submersible
    {
        get
        {
            if (!submersibleRead)
            {
                submersible = comp.Vehicle.GetComp<CompPhobosSubmersible>();
                submersibleRead = true;
            }
            return submersible;
        }
    }

    /// <summary>One look at a boat (called from <see cref="Emit"/> for every boat): what her hull, her speed and the sea show now.</summary>
    void Water(MapComponent_PhobosFx fx, Map map, VehiclePawn v, float speed, bool jumped, bool fresh, float density, int ticks)
    {
        float heading = MapComponent_PhobosFx.HeadingOf(v);
        float seconds = ticks / 60f;
        bool judged = hasWakeLast && !jumped && !fresh;
        float speedBefore = judged ? lastWakeSpeed : speed;
        float turn = judged ? (float)WakeRule.Turn(lastWakeHeading, heading) : 0f;
        lastWakeSpeed = speed;
        lastWakeHeading = heading;
        hasWakeLast = !jumped;
        if (jumped) return;

        CompPhobosSubmersible? sub = Submersible;
        bool onSurface = sub == null || (sub.Rung == 0 && !sub.MovingRungs);
        bool divingFromSurface = sub != null && sub.MovingRungs && sub.Rung == 0 && sub.TargetRung > 0;
        PhobosWakeFxRulesDef r = Wake;

        if (onSurface || (divingFromSurface && sub!.MoveProgress < r.ventShare))
        {
            if (!OnWater(map, v, heading)) return;
            double strength = WakeRule.Strength(speed, r.leastSpeed, r.fullSpeed);
            if (strength > 0)
            {
                Arms(fx, v, heading, VehicleFx.Half(v).halfLength, speed, strength, density, r.lastsSeconds, r.longestCells, r.lineWidth);
                BowWave(fx, v, heading, strength, density, ticks);
            }
            Churn(fx, v, heading, WakeRule.Churn(speedBefore, speed, turn, seconds, r.churnFullChange, r.churnFullTurn), density, ticks);
            Spray(fx, map, v, speed, density, ticks);
            if (onSurface && sub != null) Streaming(fx, v, sub, density, ticks);
        }
        if (divingFromSurface) Dive(fx, v, sub!, density, ticks);
        else if (sub is { Down: true, MastsUp: true }) Masts(fx, v, sub, heading, speed, density, ticks);
    }

    /// <summary>Whether the water under her stern is water: a boat hauled out, or on a slipway, leaves no wake.</summary>
    static bool OnWater(Map map, VehiclePawn v, float heading)
    {
        (double sx, double sz) = FxRule.Offset(heading, -VehicleFx.Half(v).halfLength + 0.3f, 0);
        IntVec3 cell = new Vector3(v.DrawPos.x + (float)sx, 0f, v.DrawPos.z + (float)sz).ToIntVec3();
        return cell.InBounds(map) && cell.GetTerrain(map) is { IsWater: true };
    }

    // ---- FX16 and FX21: the arms of a wake, from her bow or from a mast ----

    /// <summary>
    /// Lays the two arms of a wake whose point is <paramref name="apexForward"/> cells ahead of her middle: from where each arm clears her side to
    /// what she covers while it lasts behind her stern, at the Kelvin angle, fading toward its end. A mast's feather is the same with its own point
    /// and a shorter reach.
    /// </summary>
    void Arms(MapComponent_PhobosFx fx, VehiclePawn v, float heading, float apexForward, float speed, double strength, float density, float lasts, float longest, float width)
    {
        PhobosWakeFxRulesDef r = Wake;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        float behindStern = (float)WakeRule.ArmLength(speed, lasts, longest);
        // From her point to her stern the arm lies along her side; drawn only where it is clear of her hull.
        float toStern = apexForward + halfLength;
        float start = apexForward > halfLength - 0.01f ? Mathf.Min(toStern, halfWidth / Mathf.Tan((float)WakeRule.KelvinHalfAngleDegrees * Mathf.Deg2Rad)) : 0f;
        float end = toStern + behindStern;
        if (end - start < 0.2f) return;
        int segments = Mathf.Max(1, Mathf.RoundToInt(r.segments * density));
        float each = (end - start) / segments;
        bool ripples = LookNow == WakeLook.Ripples;
        string seen = ripples ? "ripples" : "line";
        foreach (bool right in new[] { true, false })
        {
            float armHeading = heading + (float)WakeRule.ArmBearing(right);
            if (ripples)
            {
                // Ripples last seconds of their own, so each look lays one or two along each arm, stepping down it in turn.
                int count = Mathf.Min(3, FxRule.Count(r.ripplesPerHour * strength * density, MapComponent_PhobosFx.PassTicks, Rand.Value));
                for (int i = 0; i < count; i++)
                {
                    rippleArmPoint = (rippleArmPoint + 1) % segments;
                    Vector3 at = ArmAt(v, heading, apexForward, start + each * (rippleArmPoint + 0.5f), right);
                    FxEmission e = FxEmission.Of(WaterRipple, 0f, r.rippleScale * (1f - 0.5f * rippleArmPoint / segments));
                    fx.MakeAt(at, armHeading, e);
                }
                continue;
            }
            for (int i = 0; i < segments; i++)
            {
                Vector3 at = ArmAt(v, heading, apexForward, start + each * (i + 0.5f), right);
                FxEmission e = FxEmission.Of(WakeLine, 0f, 1f);
                Color c = r.line;
                c.a *= (float)strength * (1f - (float)i / segments);
                e.colour = c;
                e.length = each * 1.15f;
                e.width = width;
                fx.MakeAt(at, armHeading, e);
            }
        }
        if (Seen.Wants("boats.fx-wake", v, seen)) Seen.Note("boats.fx-wake", v, speed.ToString("0.0") + " cells/s, " + WakeRule.KelvinHalfAngleDegrees.ToString("0.0") + " degrees", seen);
    }

    /// <summary>A place on an arm, <paramref name="along"/> cells back from its point, on the map.</summary>
    static Vector3 ArmAt(VehiclePawn v, float heading, float apexForward, float along, bool right)
    {
        (double back, double side) = WakeRule.ArmPoint(along);
        (double ox, double oz) = FxRule.Offset(heading, apexForward - back, right ? side : -side);
        return new Vector3(v.DrawPos.x + (float)ox, v.DrawPos.y, v.DrawPos.z + (float)oz);
    }

    // ---- FX17: the bow wave ----

    void BowWave(MapComponent_PhobosFx fx, VehiclePawn v, float heading, double strength, float density, int ticks)
    {
        PhobosWakeFxRulesDef r = Wake;
        int count = Mathf.Min(6, FxRule.Count(r.bowPerHour * strength * density, ticks, Rand.Value));
        if (count <= 0) return;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        for (int i = 0; i < count; i++)
        {
            rightSide = !rightSide;
            FxEmission e = FxEmission.Of(FleckDefOf.DustPuff, 0f, r.bowScale);
            e.colour = r.foam;
            e.forward = halfLength - 0.2f;
            e.right = (rightSide ? 1f : -1f) * Mathf.Min(0.4f, halfWidth * 0.5f);
            e.spread = 0.15f;
            e.towards = rightSide ? 110f : -110f;    // pushed out and back from her stem
            e.speed = 0.4f + 0.6f * (float)strength;
            fx.Make(v, e);
        }
        if (Seen.Wants("boats.fx-bow", v)) Seen.Note("boats.fx-bow", v, strength.ToString("0.00"));
    }

    // ---- FX18: the churn at her stern ----

    void Churn(MapComponent_PhobosFx fx, VehiclePawn v, float heading, double churn, float density, int ticks)
    {
        if (churn <= 0) return;
        PhobosWakeFxRulesDef r = Wake;
        int count = Mathf.Min(8, FxRule.Count(r.churnPerHour * churn * density, ticks, Rand.Value));
        if (count <= 0) return;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        for (int i = 0; i < count; i++)
        {
            FxEmission e = FxEmission.Of(FleckDefOf.DustPuffThick, 0f, r.churnScale);
            e.colour = r.foam;
            e.forward = -halfLength + 0.2f;
            e.spread = Mathf.Min(0.6f, halfWidth * 0.6f);
            e.towards = 180f;
            e.speed = 0.5f;
            fx.Make(v, e);
        }
        if (Seen.Wants("boats.fx-churn", v)) Seen.Note("boats.fx-churn", v, churn.ToString("0.00"));
    }

    // ---- FX19: spray by the sea ----

    void Spray(MapComponent_PhobosFx fx, Map map, VehiclePawn v, float speed, float density, int ticks)
    {
        PhobosWakeFxRulesDef r = Wake;
        (double waves, bool fromSea) = Waves(map);
        double spray = WakeRule.Spray(waves, r.sprayFromMetres, r.sprayFullMetres, speed / Mathf.Max(0.1f, r.fullSpeed), r.sprayStillShare);
        int count = Mathf.Min(6, FxRule.Count(r.sprayPerHour * spray * density, ticks, Rand.Value));
        if (count <= 0) return;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        for (int i = 0; i < count; i++)
        {
            FxEmission e = FxEmission.Of(FleckDefOf.DustPuff, 0f, r.sprayScale);
            e.colour = r.spray;
            e.forward = halfLength - 0.3f;
            e.spread = Mathf.Min(0.5f, halfWidth * 0.6f);
            e.drift = true;    // thrown off the bow and carried by the wind
            e.speed = 0.8f;
            fx.Make(v, e);
        }
        string variant = fromSea ? "sea" : "wind";
        if (Seen.Wants("boats.fx-spray", v, variant)) Seen.Note("boats.fx-spray", v, waves.ToString("0.0") + " m", variant);
    }

    static readonly Dictionary<Map, (int hour, double waves, bool fromSea)> waveCache = new();

    /// <summary>
    /// The waves on this map now, in metres, from our sea where the map's tile has water beside it (the sea's own model, as the coasters read it);
    /// else from the map's wind by the same rule, as a lake's (a river or a pond: no sea model there). Worked out again each game hour, never saved.
    /// </summary>
    static (double waves, bool fromSea) Waves(Map map)
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (waveCache.TryGetValue(map, out var cached) && cached.hour == hour) return (cached.waves, cached.fromSea);
        if (waveCache.Count > 8) waveCache.Clear();
        double waves;
        bool fromSea;
        if (TileSea.Now(map.Tile) is { } sea)
        {
            waves = sea.Waves;
            fromSea = true;
        }
        else
        {
            double metresPerSecond = PhobosWind.Knots(map) * KnotsToMetresPerSecond;
            waves = SeaRule.WaveHeight(metresPerSecond, metresPerSecond, metresPerSecond, sheltered: false, lake: true);
            fromSea = false;
        }
        waveCache[map] = (hour, waves, fromSea);
        return (waves, fromSea);
    }

    const double KnotsToMetresPerSecond = 0.514444;

    // ---- FX20: a submarine dives ----

    void Dive(MapComponent_PhobosFx fx, VehiclePawn v, CompPhobosSubmersible sub, float density, int ticks)
    {
        PhobosWakeFxRulesDef r = Wake;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        bool venting = sub.MoveProgress < r.ventShare;
        string variant = venting ? "vents" : "foam";
        if (venting)
        {
            // The vents along her casing spout as the air leaves her tanks.
            int count = Mathf.Min(12, FxRule.Count(r.ventPerHour * density, ticks, Rand.Value));
            int vents = Mathf.Max(1, r.ventsPerSide);
            for (int i = 0; i < count; i++)
            {
                rightSide = !rightSide;
                int vent = i % vents;
                FxEmission e = FxEmission.Of(FleckDefOf.DustPuff, 0f, r.ventScale);
                e.colour = r.spray;
                e.forward = Mathf.Lerp(-halfLength * 0.7f, halfLength * 0.7f, vents == 1 ? 0.5f : vent / (float)(vents - 1));
                e.right = (rightSide ? 1f : -1f) * halfWidth * 0.8f;
                e.spread = 0.2f;
                e.towards = rightSide ? 90f : -90f;
                e.speed = 1.2f;
                fx.Make(v, e);
            }
        }
        else
        {
            // The water closes over her deck: foam along her length.
            int count = Mathf.Min(10, FxRule.Count(r.foamPerHour * density, ticks, Rand.Value));
            for (int i = 0; i < count; i++)
            {
                FxEmission e = FxEmission.Of(FleckDefOf.DustPuffThick, 0f, r.churnScale);
                e.colour = r.foam;
                e.forward = Mathf.Lerp(-halfLength, halfLength, (i + 0.5f) / count);
                e.spread = halfWidth * 0.6f;
                fx.Make(v, e);
            }
        }
        if (Seen.Wants("submersible.fx-dive", v, variant)) Seen.Note("submersible.fx-dive", v, sub.MoveProgress.ToString("0.00"), variant);
    }

    // ---- FX21 and FX23: her masts at periscope depth ----

    void Masts(MapComponent_PhobosFx fx, VehiclePawn v, CompPhobosSubmersible sub, float heading, float speed, float density, int ticks)
    {
        PhobosWakeFxRulesDef r = Wake;
        (float halfLength, _) = VehicleFx.Half(v);
        float mast = Mathf.Clamp(sub.Props.mastsForwardShare, -1f, 1f) * halfLength;
        bool moving = speed >= r.leastSpeed;
        int feathers = WakeRule.Feathers(hidden: true, sub.MastsUp, moving, sub.Snorkelling);
        double strength = WakeRule.Strength(speed, r.leastSpeed, r.fullSpeed);
        for (int i = 0; i < feathers; i++)
        {
            float at = mast - i * r.snorkelBehindCells;
            // A feather is a small wake of the mast's own: its point is the mast, and it is clear of nothing, so it starts there.
            FeatherArms(fx, v, heading, at, speed, strength, density);
        }
        if (feathers > 0 && Seen.Wants("submersible.fx-feather", v, feathers > 1 ? "snorkel" : "periscope"))
            Seen.Note("submersible.fx-feather", v, speed.ToString("0.0") + " cells/s", feathers > 1 ? "snorkel" : "periscope");
        if (!sub.Snorkelling) return;
        int count = Mathf.Min(4, FxRule.Count(r.exhaustPerHour * density, ticks, Rand.Value));
        for (int i = 0; i < count; i++)
        {
            FxEmission e = FxEmission.Of(FleckDefOf.Smoke, 0f, r.exhaustScale);
            e.colour = r.exhaust;
            e.forward = mast - r.snorkelBehindCells;
            e.spread = 0.1f;
            e.drift = true;
            fx.Make(v, e);
        }
        if (count > 0 && Seen.Wants("submersible.fx-snorkel-exhaust", v)) Seen.Note("submersible.fx-snorkel-exhaust", v);
    }

    /// <summary>A mast's feather: two thin arms from the mast at the Kelvin angle, as long as what it covers in a moment.</summary>
    void FeatherArms(MapComponent_PhobosFx fx, VehiclePawn v, float heading, float mastForward, float speed, double strength, float density)
    {
        PhobosWakeFxRulesDef r = Wake;
        float length = (float)WakeRule.ArmLength(speed, r.featherLastsSeconds, r.featherLongestCells);
        if (length < 0.2f || strength <= 0) return;
        foreach (bool right in new[] { true, false })
        {
            Vector3 at = ArmAt(v, heading, mastForward, length / 2f, right);
            FxEmission e = FxEmission.Of(WakeLine, 0f, 1f);
            Color c = r.line;
            c.a *= (float)strength * Mathf.Max(0.5f, density);
            e.colour = c;
            e.length = length;
            e.width = r.featherWidth;
            fx.MakeAt(at, heading + (float)WakeRule.ArmBearing(right), e);
        }
    }

    // ---- FX22: surfacing ----

    void Streaming(MapComponent_PhobosFx fx, VehiclePawn v, CompPhobosSubmersible sub, float density, int ticks)
    {
        PhobosWakeFxRulesDef r = Wake;
        if (sub.TicksSincePhase > r.streamSeconds * 60f) return;
        (float halfLength, float halfWidth) = VehicleFx.Half(v);
        int count = Mathf.Min(10, FxRule.Count(r.streamPerHour * density, ticks, Rand.Value));
        for (int i = 0; i < count; i++)
        {
            rightSide = !rightSide;
            FxEmission e = FxEmission.Of(FleckDefOf.DustPuff, 0f, r.ventScale * 0.8f);
            e.colour = r.foam;
            e.forward = Mathf.Lerp(-halfLength * 0.9f, halfLength * 0.9f, (i + 0.5f) / count);
            e.right = (rightSide ? 1f : -1f) * halfWidth * 0.9f;
            e.towards = rightSide ? 90f : -90f;    // off her casing, down her sides
            e.speed = 0.4f;
            fx.Make(v, e);
        }
        if (count > 0 && Seen.Wants("submersible.fx-surfacing", v)) Seen.Note("submersible.fx-surfacing", v);
    }
}

/// <summary>The wake's look for this session, to try both on screen with the owner (Framework 0.807.0, FX16). Not saved: a start of the game
/// goes back to the rules' look.</summary>
public static class WakeLookDebugActions
{
    [DebugAction(DebugCategory.Name, "Effects: boats' wakes as lines or ripples", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void SwitchWakeLook()
    {
        WakeLook now = VehicleMotionFx.LookForSession ?? PhobosWakeFxRulesDef.Rules.look;
        VehicleMotionFx.LookForSession = now == WakeLook.Line ? WakeLook.Ripples : WakeLook.Line;
        Log.Message("[D'thorga Framework] Boats' wakes are drawn as " + (VehicleMotionFx.LookForSession == WakeLook.Line ? "lines" : "ripples") + " until the game restarts.");
    }
}

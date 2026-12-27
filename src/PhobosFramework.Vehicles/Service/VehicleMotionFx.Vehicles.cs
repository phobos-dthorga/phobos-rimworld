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
/// Vehicles, round two (Framework 0.809.0; docs/development/more-effects.md, slice fx-s5, FX29 to FX31; the owner's go of 20 Dec 2026): the
/// indicator on the side a land vehicle turns to, read from the path ahead of it; a dim, warm cab at night while someone is aboard; and
/// sparks with a flickering arc while a mechanic welds its body or frame. The hazard lamps of FX28 are a load of the land loadouts, drawn
/// with the other lamps. Each is worked out at the emitter's pass and drawn each frame; looks only, under the Vehicle effects setting; nothing
/// is saved. The lamps and glows stay on PhobosGlow, so a tie-in with a lights mod can take them later.
/// </summary>
public sealed partial class VehicleMotionFx
{
    /// <summary>The indicator flashing: 1 the right, -1 the left, 0 none (FX29). Derived at each pass.</summary>
    int indicatorSide;
    /// <summary>Whether the cab glows (FX30). Derived at each pass.</summary>
    bool cabLit;
    /// <summary>Where mechanics weld it now, and each one's flicker seed (FX31). Derived at each pass.</summary>
    readonly List<(Vector3 at, float seed)> welds = new();

    static FleckDef? sparks;
    static FleckDef Sparks => sparks ??= DefDatabase<FleckDef>.GetNamedSilentFail("MicroSparks") ?? FleckDefOf.DustPuff;

    // ---- FX29: indicators on a turn ----

    void LookAtIndicators(VehiclePawn v, bool onGround)
    {
        int was = indicatorSide;
        indicatorSide = 0;
        // A land vehicle driving on the map, whose electrics have power; a trailer's lamps follow the vehicle towing it, which is not modelled.
        if (!onGround || comp.IsTrailer || comp.Props.hull || !comp.LoadsPowered) return;
        if (v.vehiclePather is not { Moving: true, curPath: { IsValid: true } path }) return;
        int ahead = Mathf.Min(Rules.indicatorAheadNodes, path.NodesLeft - 1);
        if (ahead < 1) return;
        IntVec3 to = path.Peek(ahead);
        IntVec3 from = v.Position;
        double bearing = VehicleSignalRule.Bearing(to.x - from.x, to.z - from.z);
        PhobosVehicleFxRulesDef r = Rules;
        indicatorSide = VehicleSignalRule.IndicatorSide(MapComponent_PhobosFx.HeadingOf(v), bearing, was, r.indicatorOnDegrees, r.indicatorOffDegrees);
        if (indicatorSide != 0 && was == 0)
        {
            string side = indicatorSide > 0 ? "right" : "left";
            if (Seen.Wants("vehicles.fx-indicators", v, side)) Seen.Note("vehicles.fx-indicators", v, null, side);
        }
    }

    // ---- FX30: a lit cab ----

    void LookAtCab(VehiclePawn v)
    {
        cabLit = !comp.IsTrailer && !comp.Props.hull && comp.LoadsPowered && When_Dark.IsDark(v) && v.AllPawnsAboard.Count > 0;
        if (cabLit && Seen.Wants("vehicles.fx-cab", v)) Seen.Note("vehicles.fx-cab", v, v.AllPawnsAboard.Count + " aboard");
    }

    void DrawCab(VehiclePawn v)
    {
        PhobosVehicleFxRulesDef r = Rules;
        string? kind = comp.Props.loadout?.kind;
        float forward = kind switch
        {
            "Aircraft" => r.cabForwardAircraft * DrawnHalf(v).halfLength,
            "Boat" => r.cabForwardBoat * VehicleFx.Half(v).halfLength,
            _ => r.cabForwardLand * VehicleFx.Half(v).halfLength,
        };
        (double ox, double oz) = FxRule.Offset(MapComponent_PhobosFx.HeadingOf(v), forward, 0);
        PhobosGlow.DrawHalo(v.DrawPos + new Vector3((float)ox, 0f, (float)oz), r.cabGlowSize, r.cabGlow);
    }

    // ---- FX31: sparks at the mechanic's welding ----

    /// <summary>
    /// Who welds it now: a colonist at Vehicle Framework's own repair, standing at the vehicle, while the part it mends next is an outside one
    /// (the body, the frame, armour: welding). Mending a part inside (an engine, a gearbox) is bolts and spanners, and our own repairs fit
    /// whole parts, so neither sparks [A, a simplification: the part's place stands in for how it is mended]. Its sparks are made here, its
    /// arc drawn each frame.
    /// </summary>
    void LookAtWelders(VehiclePawn v)
    {
        welds.Clear();
        if (v.Map is not { } map) return;
        VehicleComponent? next = null;
        bool looked = false;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.CurJobDef != JobDefOf_Vehicles.RepairVehicle || pawn.CurJob?.targetA.Thing != v || pawn.pather.Moving) continue;
            if (!looked)
            {
                looked = true;
                foreach (VehicleComponent part in v.statHandler.ComponentsPrioritized)
                {
                    if (part.HealthPercent >= 1f) continue;
                    next = part;
                    break;
                }
            }
            if (next?.props.depth != VehicleComponent.VehiclePartDepth.External) return;
            // The weld is where the mechanic meets the vehicle: a little from them toward its middle.
            Vector3 toward = v.DrawPos - pawn.DrawPos;
            toward.y = 0f;
            Vector3 at = pawn.DrawPos + Vector3.ClampMagnitude(toward, 0.6f);
            welds.Add((at, pawn.thingIDNumber % 97 * 1.37f));
        }
        if (welds.Count == 0 || MapComponent_PhobosFx.For(map) is not { } fx) return;
        PhobosVehicleFxRulesDef r = Rules;
        double density = FxRule.Density(VehicleFx.Level, false, r.lightShare);
        foreach ((Vector3 at, float _) in welds)
        {
            int count = Mathf.Min(6, FxRule.Count(r.weldSparksPerHour * density, MapComponent_PhobosFx.PassTicks, Rand.Value));
            FxEmission e = FxEmission.Of(Sparks, 0f, 0.8f);
            e.spread = 0.1f;
            e.speed = 1.2f;
            for (int k = 0; k < count; k++) fx.MakeAt(at, 0f, e);
        }
        if (Seen.Wants("vehicles.fx-welding", v)) Seen.Note("vehicles.fx-welding", v, next?.props.label);
    }

    void DrawWelds(int now)
    {
        PhobosVehicleFxRulesDef r = Rules;
        foreach ((Vector3 at, float seed) in welds)
        {
            // The arc's flicker comes from noise along the game's clock, never its random numbers: honest data, not dice.
            float flicker = 0.35f + 0.65f * Mathf.PerlinNoise(now * 0.35f, seed);
            Color colour = r.weldArc;
            colour.a *= flicker;
            PhobosGlow.DrawCore(at, r.weldArcSize * (0.6f + 0.4f * flicker), colour);
            colour.a *= 0.4f;
            PhobosGlow.DrawHalo(at, r.weldArcSize * 3f, colour);
        }
    }
}

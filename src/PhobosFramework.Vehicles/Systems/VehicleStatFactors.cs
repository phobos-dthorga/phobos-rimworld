using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Stat factors: what the stages in force do to the vehicle's stats, its charging, its fuel and its engines' power, worked out at
/// each update so a stat only reads them. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the
/// owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleStatFactors
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleStatFactors(CompPhobosVehicleSystems comp) => this.comp = comp;

    internal readonly Dictionary<VehicleStatDef, float> statFactors = new();

    /// <summary>The factor the current stages put on a stat; read by the stat part on every Vehicle Framework stat.</summary>
    public float StatFactor(VehicleStatDef stat) => (statFactors.TryGetValue(stat, out float factor) ? factor : 1f) * comp.Fittings.StatFactor(stat);

    /// <summary>How fast an electric vehicle charges from the grid now, against Vehicle Framework's own rate (derived, never saved).</summary>
    public float ChargeFactor { get; private set; } = 1f;

    /// <summary>The factor on the fuel this aircraft burns on the world map now (Framework 0.110.0, avionics A2; derived, never saved).</summary>
    public float FlightFuelFactor { get; private set; } = 1f;

    /// <summary>The factor the stages put on the fuel the engine burns now (Framework 0.123.0: a clogged air filter; derived, never saved).</summary>
    public float EngineFuelFactor { get; private set; } = 1f;

    /// <summary>The share of the engine's power the stages leave it now (Framework 0.130.0, step S4: a choked air filter, a warped head, a
    /// starved fuel feed); derived, never saved. The drivetrain model reads it where <see cref="PowerLossInModel"/>; otherwise it is folded
    /// into the move speed factor.</summary>
    public float EnginePowerFactor { get; private set; } = 1f;

    /// <summary>What a hull's worn systems take from her now (Framework 0.935.0; derived, never saved).</summary>
    public HullFaults Hull { get; private set; } = HullFaults.None;

    /// <summary>Whether lost engine power is carried by the drivetrain model (full mode, a ground drivetrain) rather than as lost speed.</summary>
    public bool PowerLossInModel => comp.Powertrain is { Full: true, Ground: true };

    /// <summary>The stage labels behind a stat's factor, for the stat card's explanation.</summary>
    public IEnumerable<string> StatFactorReasons(VehicleStatDef stat)
    {
        foreach ((SystemContext context, StageSpec stage, string owner) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                // Step S4 (Framework 0.130.0): lost engine power shows on move speed where it is taken as speed (no full drivetrain model).
                float factor = effect.StatFactor(stat);
                if (stat == VehicleStatDefOf.MoveSpeed && !PowerLossInModel) factor *= effect.EnginePowerFactor;
                if (factor != 1f) yield return owner + ": " + stage.label + " x" + factor.ToStringByStyle(ToStringStyle.FloatTwo);
            }
        }
        foreach (string reason in comp.Fittings.StatFactorReasons(stat)) yield return reason;
    }

    /// <summary>Kept between updates so working the factors out allocates nothing (Framework 0.130.0, step S8). Derived, never saved.</summary>
    readonly Dictionary<VehicleStatDef, float> freshFactors = new();
    readonly HashSet<VehicleStatDef> changedStats = new();

    internal void RecacheStatFactors()
    {
        Dictionary<VehicleStatDef, float> fresh = freshFactors;
        fresh.Clear();
        float charge = 1f;
        float flightFuel = 1f;
        float engineFuel = 1f;
        float enginePower = 1f;
        HullFaults hull = HullFaults.None;
        foreach ((SystemContext context, StageSpec stage, string _) in comp.StagesInForce())
        {
            foreach (MachineEffect shared in stage.effects)
            {
                // Framework 0.625.0: only a vehicle effect refuses or changes a vehicle's figures; a shared one gives the default here.
                if (shared is not VehicleSystemEffect effect) continue;
                if (!effect.Active(context)) continue;
                charge *= effect.ChargeFactor;
                flightFuel *= effect.FlightFuelFactor;
                engineFuel *= effect.EngineFuelFactor;
                enginePower *= effect.EnginePowerFactor;
                if (effect.Fault is { } fault) hull = hull.With(fault);
                // Step S8: the effect names its one stat, where every stat in the game was asked in turn before.
                if (effect.FactorStat is not { } stat) continue;
                float factor = effect.StatFactor(stat);
                if (factor != 1f) fresh[stat] = (fresh.TryGetValue(stat, out float before) ? before : 1f) * factor;
            }
        }
        ChargeFactor = charge;
        Hull = hull;
        // Gap T-3 (Framework 0.132.0): flying between tiles follows the engines too, through the same factor the stages use.
        FlightFuelFactor = flightFuel * (float)(comp.Powertrain?.WorldFlightFuelShare() ?? 1);
        EngineFuelFactor = engineFuel;
        // Step S4 (Framework 0.130.0): lost power is lost power where the drivetrain model can carry it; elsewhere it is lost speed, as before.
        EnginePowerFactor = enginePower;
        if (enginePower < 1f && !PowerLossInModel && VehicleStatDefOf.MoveSpeed is { } moveSpeed)
        {
            fresh[moveSpeed] = (fresh.TryGetValue(moveSpeed, out float before) ? before : 1f) * enginePower;
        }
        HashSet<VehicleStatDef> changed = changedStats;
        changed.Clear();
        changed.UnionWith(fresh.Keys);
        changed.SymmetricExceptWith(statFactors.Keys);
        foreach (KeyValuePair<VehicleStatDef, float> pair in fresh)
        {
            if (statFactors.TryGetValue(pair.Key, out float old) && Mathf.Abs(old - pair.Value) > 0.0001f) changed.Add(pair.Key);
        }
        statFactors.Clear();
        foreach (KeyValuePair<VehicleStatDef, float> pair in fresh) statFactors[pair.Key] = pair.Value;
        if (comp.Vehicle?.statHandler == null) return;
        foreach (VehicleStatDef stat in changed) comp.Vehicle.statHandler.MarkStatDirty(stat);
    }
}

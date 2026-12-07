using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Aircraft that fly on the map by themselves (Framework 0.102.0). Vehicle Framework's own aircraft leave the map in a stand-in and land
/// in one; rabiosus's VTOL Vehicle framework (the Hind) and the fixed-wing framework (the Harrier) instead keep their aircraft spawned and
/// fly them across the map, taking off and landing where they stand. Each such vehicle class exposes a public bool IsAirborne, and a float
/// CurrentDrawProgress for how far it has climbed (0 on the ground, 1 at cruise). This reads both by name from whatever class a vehicle
/// is, so no core assembly references either framework (optional tie-ins only). A class without IsAirborne is never airborne here.
/// <para>The lookups are by a type found at run time, so scripts/check-targets.py lists them as unchecked; read 12 Nov 2026 from
/// VTOLVehicle.decompiled.cs:10369 and :10487 and FixedWingAircraftFramework.decompiled.cs:17261 and :17379.</para>
/// </summary>
public static class OnMapFlight
{
    sealed class Readers
    {
        public MethodInfo? Airborne;
        public MethodInfo? Progress;
    }

    /// <summary>One entry per vehicle class, read once: the game's assemblies do not change while it runs.</summary>
    static readonly Dictionary<Type, Readers?> byType = new();
    static readonly object[] none = Array.Empty<object>();

    static Readers? For(Type type)
    {
        if (byType.TryGetValue(type, out Readers? readers)) return readers;
        MethodInfo? airborne = AccessTools.PropertyGetter(type, "IsAirborne");
        readers = airborne != null && airborne.ReturnType == typeof(bool)
            ? new Readers { Airborne = airborne, Progress = AccessTools.PropertyGetter(type, "CurrentDrawProgress") is { ReturnType: var t } p && t == typeof(float) ? p : null }
            : null;
        byType[type] = readers;
        return readers;
    }

    /// <summary>Whether vehicles of this class fly on the map by themselves.</summary>
    public static bool FliesItself(Type? vehicleClass) => vehicleClass != null && For(vehicleClass) != null;

    /// <summary>Whether this vehicle flies on the map by itself: on our own flight (Framework 0.147.0), or another flight mod's, by its
    /// class or by VehicleRaid Framework's hover comp.</summary>
    public static bool FliesItself(VehiclePawn vehicle) =>
        CompPhobosFlight.FliesOnOurs(vehicle) || For(vehicle.GetType()) != null || RaidHover.Of(vehicle) != null;

    /// <summary>
    /// VehicleRaid Framework's aircraft and hover vehicles (the owner's word of 8 Dec 2026, "Switch on and build the tie-in", as a soft
    /// dependency; NM15 in docs/development/vehicleraid-tie-in.md). They fly on the map, but keep IsAirborne on a comp of theirs, not on
    /// the vehicle's class, so the reader above never found them and our radar, air defence and the rest took them for parked. Read by
    /// name from its 28 Nov 2026 build (VehicleRaid/CompVehicleHover.cs: IsAirborne line 335, currentAltitude line 41; its properties'
    /// hoverAltitude): nothing references its assembly, and without the mod every lookup is null and this answers null.
    /// Cost: one look through a vehicle's comps the first time its Def is asked about, then a dictionary read and a property read.
    /// </summary>
    static class RaidHover
    {
        static bool read;
        static Type? comp;
        static MethodInfo? airborne;
        static FieldInfo? altitude, hoverAltitude;
        static readonly Dictionary<ThingDef, int> index = new();

        static bool Ready()
        {
            if (!read)
            {
                read = true;
                comp = AccessTools.TypeByName("VehicleRaid.CompVehicleHover");
                if (comp != null)
                {
                    airborne = AccessTools.PropertyGetter("VehicleRaid.CompVehicleHover:IsAirborne");
                    altitude = AccessTools.Field("VehicleRaid.CompVehicleHover:currentAltitude");
                    hoverAltitude = AccessTools.Field("VehicleRaid.CompProperties_VehicleHover:hoverAltitude");
                    if (airborne?.ReturnType != typeof(bool))
                    {
                        VehicleSystemsMod.Logger.WarnOnce("VehicleRaid Framework's hover comp has changed: its aircraft are taken to be on the ground.");
                        comp = null;
                    }
                }
            }
            return comp != null;
        }

        /// <summary>The vehicle's hover comp, or null.</summary>
        public static ThingComp? Of(VehiclePawn vehicle)
        {
            if (!Ready()) return null;
            if (!index.TryGetValue(vehicle.def, out int at))
            {
                at = -1;
                List<ThingComp> comps = vehicle.AllComps;
                for (int i = 0; i < comps.Count; i++)
                    if (comp!.IsInstanceOfType(comps[i])) { at = i; break; }
                index[vehicle.def] = at;
            }
            return at >= 0 && at < vehicle.AllComps.Count ? vehicle.AllComps[at] : null;
        }

        public static bool Airborne(ThingComp hover)
        {
            try { return airborne!.Invoke(hover, none) is true; }
            catch { return false; }
        }

        /// <summary>Its height over its cruising height, 0 to 1; 1 where either cannot be read.</summary>
        public static float Climb(ThingComp hover)
        {
            if (altitude?.GetValue(hover) is not float now || hoverAltitude?.GetValue(hover.props) is not float cruise || cruise <= 0f) return 1f;
            return UnityEngine.Mathf.Clamp01(now / cruise);
        }
    }

    /// <summary>Whether this vehicle is in the air on its map now: taking off, flying, landing or leaving. Always false for an aircraft that
    /// does not fly on the map by itself (Vehicle Framework's own are off the map in the air).</summary>
    public static bool Airborne(VehiclePawn vehicle)
    {
        // Framework 0.147.0: our own flight is the first, direct answer.
        if (FlightRegistry.InAir(vehicle)) return true;
        if (For(vehicle.GetType()) is not { Airborne: { } getter })
            return RaidHover.Of(vehicle) is { } hover && RaidHover.Airborne(hover);
        try { return getter.Invoke(vehicle, none) is true; }
        catch (Exception e)
        {
            VehicleSystemsMod.Logger.WarnOnce($"Could not tell whether a {vehicle.GetType().Name} is in the air ({e.GetType().Name}); it is taken to be on the ground.");
            return false;
        }
    }

    /// <summary>How far the vehicle has climbed, 0 on the ground to 1 at cruise; 1 when airborne and its climb cannot be read, 0 otherwise.</summary>
    public static float Climb(VehiclePawn vehicle)
    {
        if (FlightRegistry.Get(vehicle) is { } flight) return flight.Climb;
        if (!Airborne(vehicle)) return 0f;
        if (RaidHover.Of(vehicle) is { } hover) return RaidHover.Climb(hover);
        if (For(vehicle.GetType()) is not { Progress: { } getter }) return 1f;
        try { return getter.Invoke(vehicle, none) is float progress ? UnityEngine.Mathf.Clamp01(progress) : 1f; }
        catch { return 1f; }
    }
}

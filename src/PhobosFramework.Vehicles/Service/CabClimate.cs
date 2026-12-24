using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Phobos.Framework.Environment;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The temperature inside each closed cab, as the Cabin system works it out, given to the game through the Framework's held
/// temperature registry (docs/development/vehicle-world-map-design.md): a passenger's holder is the vehicle's role handler, so the
/// game reads the cab instead of the cell or the world tile, on maps and in caravans alike. Open cabs give nothing and the game
/// carries on to the weather. Derived, never saved: the comp writes it on every update.
/// </summary>
[StaticConstructorOnStartup]
public static class CabClimate
{
    sealed class Cab
    {
        public float degrees;
    }

    // Weak: loading a game despawns nothing, and a plain dictionary would keep the last game's vehicles.
    static readonly ConditionalWeakTable<VehiclePawn, Cab> cabs = new();

    static CabClimate()
    {
        HeldTemperature.Register<VehicleRoleHandler>(handler => handler.vehicle != null && cabs.TryGetValue(handler.vehicle, out Cab? cab) ? cab.degrees : null);
    }

    public static void Set(VehiclePawn vehicle, float temperature) => cabs.GetOrCreateValue(vehicle).degrees = temperature;

    public static void Forget(VehiclePawn vehicle) => cabs.Remove(vehicle);

    public static bool TryGet(VehiclePawn vehicle, out float temperature)
    {
        bool found = cabs.TryGetValue(vehicle, out Cab? cab);
        temperature = found ? cab!.degrees : 0f;
        return found;
    }

    /// <summary>The cab's own comfortable stage (Systems_Cabin.xml), in degrees.</summary>
    const float ComfortableFrom = 10f, ComfortableTo = 28f;

    /// <summary>
    /// Test row P4: in a caravan, with the air outside the cab's comfortable stage and its heating or cooling running, the temperature the game
    /// itself gives someone aboard. Noted only once it is comfortable: a cab that has just set out is still warming or cooling.
    /// </summary>
    internal static void NoteOnTheRoad(CompPhobosVehicleSystems comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        float outside = comp.Ambient;
        if (outside >= ComfortableFrom && outside <= ComfortableTo || vehicle.GetVehicleCaravan() == null) return;
        string variant = outside < ComfortableFrom ? "cold" : "heat";
        if (!Seen.Wants("vehicles.cab-on-the-road", vehicle, variant) || vehicle.AllPawnsAboard.FirstOrDefault() is not { } passenger) return;
        string? running = comp.LoadActive("climateControl") ? "climateControl"
            : comp.LoadActive(variant == "cold" ? "cabHeater" : "airConditioner") ? variant == "cold" ? "cabHeater" : "airConditioner" : null;
        float felt = passenger.AmbientTemperature;
        if (running == null || felt < ComfortableFrom || felt > ComfortableTo) return;
        Seen.Note("vehicles.cab-on-the-road", vehicle, running, variant, new[]
        {
            new KeyValuePair<string, double>("cab", felt), new KeyValuePair<string, double>("outside", outside),
        });
    }

    /// <summary>How many cabs are known, for the load line and dev actions.</summary>
    public static int Count => cabs.Count();
}

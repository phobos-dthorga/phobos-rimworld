using System.Runtime.CompilerServices;
using RimWorld.Planet;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// The warning receiver's tone when a guided missile is launched at the player's own aircraft (Framework 0.502.0; ACM7 in
/// docs/development/aircraft-countermeasures.md, owed from slice 12; S247 in docs/development/sound-catalogue.md). Over a map, when a guided
/// shot is launched at it in the air and its receiver hears the launcher (<see cref="AirCombat.WarningHears"/>, so a jammed one stays quiet),
/// or its heat warning or its launch warner sees the flare (<see cref="AircraftSensors.SeesLaunch"/>, which nothing jams);
/// on the world map, at each launch its receiver warns of (<see cref="AirCombat.Heard"/>). Heard on the camera, quietly, under the one
/// sound volume setting; over a map, only while that map is looked at. Not repeated within <see cref="GapTicks"/> for one aircraft, so a
/// volley gives one tone.
/// <para>Cost: one look at the aircraft's receiver for each guided shot launched at the player's aircraft, which the luring asks already.</para>
/// </summary>
public static class LaunchWarning
{
    /// <summary>The least time between two tones for one aircraft, in ticks (authored): the tone's own length, and a little more.</summary>
    const int GapTicks = 120;

    const string SoundName = "Phobos_MissileWarning";

    static readonly ConditionalWeakTable<VehiclePawn, StrongBox<int>> lastTone = new();
    static SoundDef? tone;
    static bool looked;

    /// <summary>A guided shot is launched at this aircraft over a map.</summary>
    public static void OnMap(VehiclePawn vehicle, Thing? launcher)
    {
        if (vehicle.Faction is not { IsPlayer: true } || !vehicle.Spawned || vehicle.Map != Find.CurrentMap || WorldRendererUtility.WorldSelected) return;
        if (!OnMapFlight.Airborne(vehicle) || !AircraftSensors.Warned(vehicle, AirCombat.WarningHears(vehicle, launcher), "map")) return;
        Sound(vehicle, "map");
    }

    /// <summary>Its receiver warned of a launch at it on the world map.</summary>
    public static void OnWorld(VehiclePawn vehicle) => Sound(vehicle, "world");

    static void Sound(VehiclePawn vehicle, string where)
    {
        StrongBox<int> last = lastTone.GetValue(vehicle, static _ => new StrongBox<int>(-999999));
        int now = Find.TickManager.TicksGame;
        if (now - last.Value < GapTicks && now >= last.Value) return;
        last.Value = now;
        if (!looked)
        {
            tone = DefDatabase<SoundDef>.GetNamedSilentFail(SoundName);
            looked = true;
        }
        tone?.PlayOneShotOnCamera();
        if (Seen.Wants("aircraft.launch-tone", vehicle, where)) Seen.Note("aircraft.launch-tone", vehicle, where, where);
    }
}

using System.Collections.Generic;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The sparks of a running petrol engine, as radio noise round it (Radio 0.564.0; docs/development/electronic-warfare.md, EW25; the owner's card of 27 Dec
/// 2026: "Yes, everyone's petrol engines"). A petrol engine lights its fuel with a spark, and each is a burst of radio noise; a diesel, a turbine and an
/// electric motor have none. Green Bank Observatory lets only diesels near its telescopes for that reason. Whose vehicle it is does not matter.
/// <para>Its own radios do not hear it here: they stand on its own cell, and an HF set on the move already pays for its engine
/// (<see cref="VehicleHf.EngineNoiseDb"/>).</para>
/// <para>Cost: once a noise snapshot, one walk over the map's pawns and a table look-up for each vehicle among them; one source for each running petrol
/// engine, usually none.</para>
/// </summary>
public static class IgnitionNoise
{
    public static bool Sparks(CompPhobosVehicleSystems systems) => systems.EngineRunning && systems.EngineFuel == EngineFuel.Petrol;

    public static void Collect(Map map, List<CarriedNoise> into)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is not VehiclePawn vehicle || CompPhobosVehicleSystems.Of(vehicle) is not { } systems || !Sparks(systems)) continue;
            double level = RadioMachineNoiseDef.Current.ignitionDbm;
            into.Add(new CarriedNoise(vehicle, vehicle.Position, level, NoiseKind.Clicks, systems.MovingNow));
            string whose = vehicle.Faction == RimWorld.Faction.OfPlayer ? "ours" : "theirs";
            if (Seen.Wants("radio.vehicle-ignition", vehicle, whose))
                Seen.Note("radio.vehicle-ignition", vehicle, systems.MovingNow ? "on the move" : "standing", whose, new[] { new KeyValuePair<string, double>("dbmAt1m", level) });
        }
    }

    /// <summary>The line on a petrol vehicle while its engine runs, or null.</summary>
    public static string? InspectLine(VehiclePawn vehicle) =>
        vehicle.Spawned && RadioMod.Settings.machineNoiseDepth >= NoiseGuessDepth.UpToFunction && CompPhobosVehicleSystems.Of(vehicle) is { } systems && Sparks(systems)
            ? RadioMod.Settings.displayMode == DisplayMode.Plain ? "PhobosRadio_IgnitionPlain".Translate().Resolve()
                : "PhobosRadio_IgnitionLevel".Translate(RadioMachineNoiseDef.Current.ignitionDbm.ToString("0").Named("DBM")).Resolve()
            : null;
}

using System;
using System.Collections.Generic;
using Vehicles;

namespace Phobos.VehicleSystems;

/// <summary>A hull's reserve from real batteries (SF5): hours left at today's draw, the charge as a share of full, and whether it is charging.
/// <paramref name="BurnsAir"/> (Framework 0.807.0): whether what charges her burns air, so that charging under at a rung with masts is snorkelling,
/// with its exhaust to be seen (FX23); a plant that needs no air charges at any rung unseen. A host that does not say is taken to burn air.
/// <paramref name="SustainedShare"/> (Framework 0.837.0, SH22): the share of her best speed her plant keeps up by itself, which she may still make
/// once speed is shed for charge. <paramref name="AirKept"/>: whether the host also keeps her air; until one does, the hull's own stale air
/// carries on as before.</summary>
public readonly record struct DiveReserveReading(double HoursLeft, double ChargeShare, bool Charging, bool BurnsAir = true, double SustainedShare = 0,
    bool AirKept = false);

/// <summary>
/// Where a submersible's reserve comes from when it is real batteries (Framework 0.734.0; SF5 in docs/development/submarine-finding-and-depth.md,
/// SP13 in docs/development/strategic-submarine-plant.md). A host whose hull has rooms (the strategic submarine's plant room and decks) registers
/// a reader that counts its rooms' batteries and draw through <c>SealedAir</c> and <c>BoatReserveRule</c>, and a quiet hook that rigs its rooms;
/// a hull no host reads keeps the endurance stat, as every hull did before. Saved nowhere: a host registers at start-up.
/// </summary>
public static class DiveReserves
{
    static readonly List<Func<VehiclePawn, DiveReserveReading?>> readers = new();
    static readonly List<Action<VehiclePawn, bool>> quietHooks = new();

    /// <summary>Adds a reader: the first that answers for a hull gives its reserve.</summary>
    public static void Register(Func<VehiclePawn, DiveReserveReading?> reader) => readers.Add(reader);

    /// <summary>Adds what rigs a hull's rooms for quiet when its order changes.</summary>
    public static void RegisterQuiet(Action<VehiclePawn, bool> hook) => quietHooks.Add(hook);

    /// <summary>The hull's reserve from real batteries, or null when no host reads it.</summary>
    public static DiveReserveReading? Read(VehiclePawn vehicle)
    {
        for (int i = 0; i < readers.Count; i++)
            if (readers[i](vehicle) is { } reading) return reading;
        return null;
    }

    /// <summary>Tells every host that a hull's quiet order changed.</summary>
    public static void Quiet(VehiclePawn vehicle, bool on)
    {
        for (int i = 0; i < quietHooks.Count; i++) quietHooks[i](vehicle, on);
    }
}

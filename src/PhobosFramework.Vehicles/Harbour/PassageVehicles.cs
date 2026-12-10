using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Passage by sea (Framework 0.599.0; working boats WB18), as boats know it. A town's skipper takes people, animals and goods, never a vehicle,
/// so a caravan with any waits for a ferry that can hold one (WB57). And the voyage is drawn as the boat she is (Framework 0.600.0, the owner's
/// choice of 10 Dec 2026): her side's longest boat, in Vehicle Framework's own picture of her, until passage has a world picture of its own.
/// </summary>
[StaticConstructorOnStartup]
public static class PassageVehicles
{
    static readonly Dictionary<VehicleDef, Texture2D?> pictures = new();

    static PassageVehicles()
    {
        Passages.Refusal = static caravan =>
            caravan is VehicleCaravan { VehiclesListForReading.Count: > 0 } ? "PhobosPassage_NoVehicles".Translate().Resolve() : null;
        Passages.Picture = static faction => SeaCallers.TypicalBoat(faction) is { } def ? Picture(def) : null;
    }

    /// <summary>Vehicle Framework's picture of her, side on: the one it draws her caravans with. Null where it holds none.</summary>
    static Texture2D? Picture(VehicleDef def)
    {
        if (pictures.TryGetValue(def, out Texture2D? held)) return held;
        Texture2D? found = null;
        try
        {
            found = VehicleTex.VehicleTexture(def, Rot4.East, out _);
        }
        catch (KeyNotFoundException)
        {
            // Vehicle Framework made no picture of her at start-up: the game's caravan picture stands.
        }
        return pictures[def] = found;
    }
}

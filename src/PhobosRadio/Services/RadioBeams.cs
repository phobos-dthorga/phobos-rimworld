using RimWorld.Planet;
using Phobos.Framework.WorldMap;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Tells a colony's beam antennas where its far contacts are (Radio 0.109.0; docs/development/radio-hf-upgrades.md, slice F): every call
/// with a settlement (<c>RadioQsl.Worked</c>, the one place every such call passes) and every caravan that answers the roll call. Each Yagi
/// on the colony's map then turns as its gizmo says. Cost: a walk of the map's few buildings with a beam, only when a contact happens.
/// </summary>
public static class RadioBeams
{
    /// <summary>A contact between the colony at <paramref name="from"/> and <paramref name="far"/>, with this much to spare.</summary>
    public static void Heard(PlanetTile from, PlanetTile far, double marginDb)
    {
        if (!from.Valid || !far.Valid) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || map.Tile != from) continue;
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
                if (building.TryGetComp<CompYagi>() is { } yagi) yagi.Hear(far, marginDb);
        }
    }
}

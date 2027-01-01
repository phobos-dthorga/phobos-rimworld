using System.Collections.Generic;
using Phobos.Framework.Environment;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// A works whose smoke, steam or light others may see from far (Framework 0.1021.0, slice hm-s12.3; docs/development/machines-and-chemistry/tall-things.md,
/// HM420). It says what it shows now; who sees it is worked out by whoever stands in <see cref="Plumes.Watch"/>.
/// </summary>
public interface IPhobosPlume
{
    /// <summary>The building it rises from.</summary>
    Thing Works { get; }
    /// <summary>How far its smoke or steam stands above the building's own top now, in metres; 0 while it makes none.</summary>
    double RiseMetres { get; }
    /// <summary>Whether it gives light of its own now: a flare, a fire in the open.</summary>
    bool Shines { get; }
    /// <summary>Every building of the works it belongs to, its own among them: what somebody sees who is near enough to make it out (Framework 0.1034.0, HM485).</summary>
    IEnumerable<Thing> Whole => new[] { Works };
}

/// <summary>What the core asks of the world part, which knows the towns and the roads (Framework 0.1021.0).</summary>
public interface IPhobosPlumeWatch
{
    /// <summary>The line for its inspect pane: from how far it is seen now; null while there is nothing to see.</summary>
    string? InspectLine(IPhobosPlume plume);
    /// <summary>The bearing smoke from a tile is mostly carried to, degrees clockwise from north; null where no wind is known (Framework 0.1046.0).</summary>
    float? CarriedTo(PlanetTile tile) => null;
}

/// <summary>
/// A comp of a building whose top smokes (Framework 0.1063.0, HM427): a stack says how much leaves it now, for whatever else stands up there.
/// </summary>
public interface IPhobosSmokeTop
{
    /// <summary>The smoke that leaves its top now, after any scrubber: 1 for one whole unit's, 0 while nothing it serves smokes.</summary>
    double SmokeNow { get; }
}

/// <summary>
/// What the colony's own works send up, for whoever counts where smoke lands (Framework 0.1046.0, HM416): the plants part answers, and D'thorga Industry asks.
/// </summary>
public interface IPhobosHomeSmoke
{
    /// <summary>What a home's works sent up since this was last asked, as a share of a tile's pollution, and the share of it that comes down at home. It is then
    /// counted, and starts again from nothing.</summary>
    (double Tile, double Home) Take(Map map);
}

/// <summary>Everything on each map that others may see from far (Framework 0.1021.0). With nobody in <see cref="Watch"/>, nobody sees it. Derived, never saved.</summary>
public static class Plumes
{
    public static IPhobosPlumeWatch? Watch;
    /// <summary>Null while no mod with smoking plants is loaded.</summary>
    public static IPhobosHomeSmoke? HomeSmoke;

    /// <summary>Call from PostSpawnSetup.</summary>
    public static void Join(IPhobosPlume plume) => MapRegistry<IPhobosPlume>.Add(plume.Works.Map, plume);

    /// <summary>Call from PostDeSpawn, with the map it is leaving.</summary>
    public static void Leave(IPhobosPlume plume, Map? map) => MapRegistry<IPhobosPlume>.Remove(map, plume);

    public static IReadOnlyList<IPhobosPlume> On(Map? map) => MapRegistry<IPhobosPlume>.On(map);
}

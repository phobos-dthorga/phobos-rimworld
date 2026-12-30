using System.Collections.Generic;
using Phobos.Framework.Environment;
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
}

/// <summary>Everything on each map that others may see from far (Framework 0.1021.0). With nobody in <see cref="Watch"/>, nobody sees it. Derived, never saved.</summary>
public static class Plumes
{
    public static IPhobosPlumeWatch? Watch;

    /// <summary>Call from PostSpawnSetup.</summary>
    public static void Join(IPhobosPlume plume) => MapRegistry<IPhobosPlume>.Add(plume.Works.Map, plume);

    /// <summary>Call from PostDeSpawn, with the map it is leaving.</summary>
    public static void Leave(IPhobosPlume plume, Map? map) => MapRegistry<IPhobosPlume>.Remove(map, plume);

    public static IReadOnlyList<IPhobosPlume> On(Map? map) => MapRegistry<IPhobosPlume>.On(map);
}

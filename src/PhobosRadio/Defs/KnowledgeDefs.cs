using Phobos.Framework.Knowledge;
using RimWorld;

namespace Phobos.Radio;

/// <summary>Signals and Society's ways of learning, for D'thorga Framework's knowledge kit (Radio 0.485.0; FA113 in docs/development/faction-attacks.md).</summary>
[DefOf]
public static class RadioKnowledgeDefOf
{
    /// <summary>A recon satellite's picture of a home (<see cref="Recon.WatcherSightings"/>).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayPictured = null!;

    /// <summary>An emitter's place, fixed by its signal (<see cref="Services.EmitterHunt"/>).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayFixedBySignal = null!;

    static RadioKnowledgeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioKnowledgeDefOf));
}

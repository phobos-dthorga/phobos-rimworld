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

    /// <summary>The colony's own direction finding fixed another side's station by its signal (Radio 0.568.0; JS11 in docs/development/vehicle-f35b-signature-sensors.md).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayListenedOut = null!;

    /// <summary>A recon picture of a town gathering for an attack (<see cref="Services.PlanSigns"/>, Radio 0.492.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayGatherPictured = null!;

    /// <summary>A town's net heard busy while it gathers (<see cref="Services.PlanSigns"/>, Radio 0.492.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayTownNetHeard = null!;

    /// <summary>A town's net heard by a listening post at a repeater mast (<see cref="Services.PlanSigns"/>, Radio 0.545.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayPostHeard = null!;

    /// <summary>A raid's net overheard on its way in, naming the home it goes for (<see cref="Services.PlanSigns"/>, Radio 0.492.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayRaidNetOverheard = null!;

    /// <summary>A recon satellite's picture of a great work while it was built (<see cref="Recon.WatcherSightings"/>, Radio 0.567.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayWorkPictured = null!;

    /// <summary>A great work guessed from what the colony bought for it (<see cref="Services.WorkTalk"/>, Radio 0.567.0).</summary>
    public static PhobosWayOfLearningDef PhobosRadio_WayGoodsBought = null!;

    static RadioKnowledgeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioKnowledgeDefOf));
}

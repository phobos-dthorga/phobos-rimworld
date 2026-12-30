using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Knowledge;

/// <summary>
/// A way of learning something (Framework 0.700.0; FA22 and FA98 in docs/development/faction-attacks.md): a radar heard, a picture from orbit, an
/// emitter fixed by its signal. A modder adds a spy or a scout as one of these, in XML. A fact names its way by defName, so a fact whose way's mod
/// is gone stays untouched until the mod is back.
/// </summary>
public class PhobosWayOfLearningDef : Def
{
    /// <summary>What a newer fact of the same knower, subject and way does to the one held.</summary>
    public NewerFact newer = NewerFact.Replace;

    /// <summary>Whether the kit forgets a fact of this way by itself once it has ended. Off for a way whose store forgets it, and does more when it does
    /// (a found emitter's hunt starts again).</summary>
    public bool forgetWhenEnded;

    /// <summary>How long a fact lasts when the one noting it gives no end, in hours; none or less: until replaced or forgotten. A store that keeps
    /// its own figure for it gives the end itself, and the Def says where that figure lives.</summary>
    public float lastsHours;

    /// <summary>The most facts of this way one knower holds; none or less: no cap. Those that ended go first, then the longest known.</summary>
    public int capPerKnower;

    /// <summary>Whether the colony learns that a fact of this way was learned (Framework 0.709.0; FA26, FA82): its raiders got away, its jammer's
    /// hunt was told on the jammer itself. A raid's account names what they knew by such ways only, so it never tells what the colony could not
    /// have seen.</summary>
    public bool colonyTold;

    /// <summary>Whether a fact of this way tells its knower that the thing exists (Framework 0.970.0; WM1 in docs/development/strategic-submarine-world.md): a boat
    /// heard, a build seen. Off for a guess, such as talk of how much steel is bought.</summary>
    public bool tellsOf;

    /// <summary>Whether a fact of this way tells its knower where the thing is, for as long as it holds (Framework 0.970.0; WM3, WM4): it has been found by whoever
    /// holds one.</summary>
    public bool tellsWhere;

    /// <summary>The ticks a fact lasts when its noter gives no end.</summary>
    public int LastingTicks => KnowledgeRule.Lasting(lastsHours, GenDate.TicksPerHour);

    public static PhobosWayOfLearningDef? Named(string defName) => DefDatabase<PhobosWayOfLearningDef>.GetNamedSilentFail(defName);
}

/// <summary>The Framework's own ways of learning.</summary>
[DefOf]
public static class KnowledgeDefOf
{
    /// <summary>A faction's site heard one of the player's radars send (<c>WorldComponent_PhobosSkies.NoteHeard</c>).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayRadarHeard = null!;

    /// <summary>A raid's people got away from one of the colony's homes and told what they saw there (<c>CarriedHome</c>, Framework 0.709.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayCarriedHome = null!;

    /// <summary>Somebody of theirs walked past a great work while it was built, and got home (<c>NoticedWorks</c>, Framework 0.937.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayWorkSeen = null!;

    /// <summary>The smoke or the light of a works was seen from far (<c>SeenPlumes</c>, Framework 0.1021.0): of the home it runs at, with which works it is once near.</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayPlumeSeen = null!;

    /// <summary>A thing that launches missiles is known to exist (<see cref="KnownArms"/>, Framework 0.970.0): it lasts, whatever is known of where it is.</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayArmsKnown = null!;

    /// <summary>Another's sonar found a boat with a ping, and her crew heard it (Framework 0.970.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayPinged = null!;

    /// <summary>Another's people saw a boat at sea (Framework 0.970.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WaySeenAtSea = null!;

    /// <summary>A recon satellite pictured a boat where she lay at home (Framework 0.970.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayPicturedAtHome = null!;

    /// <summary>Another's radar or listener saw or heard a missile leave (Framework 0.973.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayLaunchSeen = null!;

    /// <summary>A coast's watch caught a boat under in its own water, and called her or pinged her (<see cref="Sea.ShoreWatch"/>, Framework 0.974.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayCaughtInWater = null!;

    /// <summary>They held a boat at a port of theirs and looked her over (Framework 0.974.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayHeldHer = null!;

    /// <summary>A boat with missiles lay at a port of theirs (<see cref="WorldMap.PortCalls"/>, Framework 0.980.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WaySeenInPort = null!;

    /// <summary>Her people answered a harbour that asked what she carries (<see cref="WorldMap.PortCalls"/>, Framework 0.980.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayDeclared = null!;

    /// <summary>The colony told them of it under a treaty that limits launchers (<see cref="WorldMap.LauncherLimits"/>, Framework 0.981.0).</summary>
    public static PhobosWayOfLearningDef PhobosFramework_WayToldByTreaty = null!;

    static KnowledgeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(KnowledgeDefOf));
}

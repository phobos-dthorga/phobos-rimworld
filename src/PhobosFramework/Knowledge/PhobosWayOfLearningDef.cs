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

    static KnowledgeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(KnowledgeDefOf));
}

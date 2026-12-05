using Phobos.Framework.WorldMap;
using RimWorld;

namespace Phobos.Framework.Incidents;

/// <summary>
/// The three choices the game makes for a raid as it comes (its faction, its plan and how it arrives), taken before a look ahead and put back
/// after it (Framework 0.476.0; docs/development/location-matters-lessons.md, LM11). A warning that may hold a raid has the game make those
/// choices early, to know a drop from a walk-in (the Radio Framework's <c>RadarWarning.Resolve</c>). When no warning holds it, the raid
/// should go on as it came: other mods read "a faction already chosen" as a raid scripted by a quest or an event, and leave it alone, so a
/// faction we chose and left set changed what they did with every raid on a colony with a radar (read in Location Matters' code, 6 Dec 2026).
/// <para>Cost: three fields copied per storyteller incident that reaches the warnings.</para>
/// </summary>
public readonly struct RaidChoices
{
    readonly Faction? faction;
    readonly RaidStrategyDef? strategy;
    readonly PawnsArrivalModeDef? arrival;
    readonly bool taken;

    RaidChoices(IncidentParms parms)
    {
        faction = parms.faction;
        strategy = parms.raidStrategy;
        arrival = parms.raidArrivalMode;
        taken = true;
    }

    /// <summary>The raid's choices as they stand now.</summary>
    public static RaidChoices Of(IncidentParms? parms) => parms == null ? default : new RaidChoices(parms);

    /// <summary>
    /// Puts the raid's choices back as they were when taken, and forgets any home town given it since (<see cref="RaidHomes"/>), as that town
    /// was its chosen faction's. True when anything had changed.
    /// </summary>
    public bool PutBack(IncidentParms? parms)
    {
        if (!taken || parms == null) return false;
        bool changed = parms.faction != faction || parms.raidStrategy != strategy || parms.raidArrivalMode != arrival;
        if (!changed) return false;
        parms.faction = faction;
        parms.raidStrategy = strategy;
        parms.raidArrivalMode = arrival;
        RaidHomes.Forget(parms);
        if (Seen.Wants("framework.raid-choices-back", null)) Seen.Note("framework.raid-choices-back", null, "a raid no warning held went on as it came");
        return true;
    }
}

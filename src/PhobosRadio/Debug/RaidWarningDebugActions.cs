using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for warnings of raids on foot (Radio 0.546.0; docs/development/raid-warnings.md).</summary>
public static class RaidWarningDebugActions
{
    /// <summary>A raid as the storyteller would send it, on foot, past everything that could warn of it. With no warning it comes at once, as any raid does.</summary>
    [DebugAction(DebugCategory.Name, "Raids: send one on foot past every warning", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void SendOne()
    {
        IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, Find.CurrentMap);
        parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
        parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
        RaidWarnings.LastAsked = "";
        bool sent = Find.Storyteller.TryFire(new FiringIncident(IncidentDefOf.RaidEnemy, null, parms));
        Messages.Message(!sent ? "No raid could be sent here now."
            : RaidWarnings.LastAsked.Length > 0 ? "Who warned, and the hours each gives: " + RaidWarnings.LastAsked + ". The longest holds the raid."
            : "Nobody could warn of it: the raid is here, or its faction has no town with a way by land.", MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

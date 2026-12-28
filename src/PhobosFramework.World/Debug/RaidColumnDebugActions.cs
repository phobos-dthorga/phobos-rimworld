using LudeonTK;
using Phobos.Framework.Incidents;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// For trying a raid on the road without waiting for a warned one (Framework 0.861.0; slice fa-s5): the dev tools' own raids are never held. It sends a real raid,
/// so it is for a copy of a save.
/// </summary>
public static class RaidColumnDebugActions
{
    /// <summary>Long enough for a caravan to reach the column.</summary>
    const int HoldHours = 12;

    [DebugAction(DebugCategory.Name, "Raids: hold one for 12 hours, on the road here", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HoldOne()
    {
        IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, Find.CurrentMap);
        parms.raidStrategy = RaidStrategyDefOf.ImmediateAttack;
        parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeWalkIn;
        var raid = new FiringIncident(IncidentDefOf.RaidEnemy, null, parms);
        int due = Find.TickManager.TicksGame + HoldHours * GenDate.TicksPerHour;
        RaidHolds.MarkHeld(raid, due, known: true);
        Find.Storyteller.incidentQueue.Add(raid.def, due, raid.parms, GenDate.TicksPerDay);
        bool shown = GameComponent_PhobosRaidHolds.Current?.Find(raid)?.road != null;
        Messages.Message(shown ? "A raid is on the road, due in " + HoldHours + " hours. See the world map."
            : "A raid is due in " + HoldHours + " hours, with nothing on the road: its faction has no town with a way by land, or Enemies plan their raids is off.",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

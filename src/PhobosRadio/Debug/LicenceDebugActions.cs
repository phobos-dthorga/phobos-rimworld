using System.Linq;
using LudeonTK;
using Phobos.Framework.Persistence;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for radio licences (Radio 0.228.0; docs/development/identity-cards.md, ID7).</summary>
public static class LicenceDebugActions
{
    private const string Category = "Phobos Radio";

    /// <summary>Select colonists: each is given the hours on the air a callsign takes, and their licence is issued now.</summary>
    [DebugAction(Category, "Radio licence: earn one now (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void EarnNow()
    {
        int issued = 0;
        foreach (Pawn pawn in Find.Selector.SelectedObjects.OfType<Pawn>().Where(static pawn => pawn.IsColonist))
        {
            float missing = RadioRulesDef.Current.operatorCallsignHours - RadioOperators.Hours(pawn);
            if (missing > 0f) Practice.Add(pawn, RadioOperators.PracticeKind, missing);
            if (RadioOperators.CallsignOf(pawn) != null) issued++;
        }
        Log.Message("[D'thorga Radio] Radio licence: " + issued + " colonist(s) hold one now.");
    }

    /// <summary>Select colonists: takes each one's licence away, so the next time their callsign is asked for it is issued again from the colony's
    /// first home as it is now. Their hours on the air stay.</summary>
    [DebugAction(Category, "Radio licence: take away (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void Revoke()
    {
        int taken = Find.Selector.SelectedObjects.OfType<Pawn>().Count(RadioLicences.Revoke);
        Log.Message("[D'thorga Radio] Radio licence: " + taken + " taken away.");
    }
}

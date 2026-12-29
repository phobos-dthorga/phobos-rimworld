using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Debug;

/// <summary>
/// For trying what a Mayday comes to without waiting for the storyteller (Radio 0.594.0; AM4 in docs/development/airmanship.md). English only, as dev actions are.
/// </summary>
public static class MaydayDebugActions
{
    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.TaskCompletion, historical: false);

    /// <summary>Changes nothing: the enemies that heard are listed here and nowhere else.</summary>
    [DebugAction(DebugCategory.Name, "Maydays: list the open ones", allowedGameStates = AllowedGameStates.Playing)]
    public static void Lists()
    {
        if (GameComponent_PhobosMaydays.Current is not { Calls.Count: > 0 } open)
        {
            Say("No Mayday is open.");
            return;
        }
        Log.Message("[D'thorga] Open Maydays:\n" + string.Join("\n", open.Calls.Select(static call => "- " + call.name + ": answered by " + (call.town?.LabelCap ?? "nobody") + (call.willSend ? ", who send help" : "")
            + "; heard by enemies: " + (call.enemies.Count == 0 ? "none" : string.Join(", ", call.enemies.Select(static side => side.Name)))
            + "; " + (call.downTick < 0 ? "still in the air" : "down at " + call.at + ", " + (Find.TickManager.TicksGame - call.downTick).ToStringTicksToPeriod() + " ago"))));
        Say(open.Calls.Count + " open; listed in the log.");
    }

    [DebugAction(DebugCategory.Name, "Maydays: send the salvagers now", allowedGameStates = AllowedGameStates.Playing)]
    public static void Salvage()
    {
        if (DefDatabase<IncidentDef>.GetNamedSilentFail("PhobosRadio_SalvageParty") is not { } salvage) return;
        foreach (Caravan caravan in Find.WorldObjects.Caravans.Where(static c => c.IsPlayerControlled).ToList())
        {
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(salvage.category, caravan);
            parms.forced = true;
            if (Maydays.Salvagers(caravan, parms.points).Count == 0) continue;
            Say(salvage.Worker.TryExecute(parms) ? "They have come for " + caravan.LabelCap + "." : "They could not come for " + caravan.LabelCap + ".");
            return;
        }
        Say("No aircraft is down near a town of enemies who heard its Mayday.");
    }
}

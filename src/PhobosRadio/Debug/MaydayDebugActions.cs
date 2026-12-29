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

    /// <summary>Changes nothing: the enemies that heard are listed here and nowhere else, and so are the favours owed for help (Radio 0.596.0).</summary>
    [DebugAction(DebugCategory.Name, "Maydays: list the open ones", allowedGameStates = AllowedGameStates.Playing)]
    public static void Lists()
    {
        if (MaydayFavours.Owed.Count > 0)
            Log.Message("[D'thorga] Favours owed for help after a Mayday:\n" + string.Join("\n", MaydayFavours.Owed.Select(static favour => "- " + (favour.town?.LabelCap ?? "a town that is gone")
                + ", for the " + favour.forWhat + ", " + (Find.TickManager.TicksGame - favour.since).ToStringTicksToPeriod() + " ago")));
        if (GameComponent_PhobosMaydays.Current is not { Calls.Count: > 0 } open)
        {
            Say("No Mayday is open. Favours owed: " + MaydayFavours.Owed.Count + (MaydayFavours.Owed.Count > 0 ? ", listed in the log." : "."));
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

    /// <summary>What the storyteller's incident does, now: a town the colony owes a favour asks it back by letter (Radio 0.596.0; AM11).</summary>
    [DebugAction(DebugCategory.Name, "Maydays: ask a favour back now", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void AskFavour()
    {
        if (MaydayFavours.Owed.Count == 0)
        {
            Say("No favour is owed.");
            return;
        }
        Map? home = Find.Maps.FirstOrDefault(static map => map.IsPlayerHome && MaydayFavours.CouldAsk(map) != null);
        Say(home != null && MaydayFavours.Ask(home) ? "A town has asked its favour back."
            : "No town could ask now: it is gone or no longer friendly, its faction already waits for somebody, its letter is still open, or no colonist at home has the skill.");
    }
}

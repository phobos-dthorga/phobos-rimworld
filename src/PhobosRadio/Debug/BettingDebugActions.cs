using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Debug;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>A dev-mode button for the betting habit (docs/development/world/stock-market.md, SX34 to SX36), which takes a year of play to come by itself. Everything it starts runs the ordinary code.</summary>
public static class BettingDebugActions
{
    [DebugAction(DebugCategory.Name, "Betting: how strong a habit (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Habit()
    {
        List<Pawn> people = Find.Selector.SelectedPawns.Where(static pawn => pawn.IsFreeColonist).ToList();
        if (people.Count == 0 || !Betting.HabitOn)
        {
            Messages.Message("Select a colonist first, with \"A betting habit\" on.", MessageTypeDefOf.RejectInput, false);
            return;
        }
        var ways = new List<DebugMenuOption>();
        foreach ((string label, float habit) in new[] { ("None", 0f), ("Bets more than they meant to", 0.3f), ("Can't leave it alone", 0.6f), ("It rules their days", 0.95f) })
            ways.Add(new DebugMenuOption(label, DebugMenuOptionMode.Action, () => people.ForEach(pawn => Betting.SetHabit(pawn, habit))));
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(ways));
    }
}

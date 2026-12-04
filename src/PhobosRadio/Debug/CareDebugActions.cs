using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Tapes;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>For testing tapes and care by mail (Radio 0.221.0). These change the game, so they are for a test colony.</summary>
public static class CareDebugActions
{
    const string Category = "Phobos Radio";

    static List<Pawn> Selected => Find.Selector.SelectedObjects.OfType<Pawn>().Where(static pawn => pawn.IsColonist && pawn.Spawned).ToList();

    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);

    /// <summary>A tape for each selected colonist from each other colonist here, beside them.</summary>
    [DebugAction(Category, "Tapes: one from everybody (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void TapesForSelected()
    {
        int made = 0;
        foreach (Pawn listener in Selected)
            foreach (Pawn speaker in listener.Map.mapPawns.FreeColonistsSpawned.Where(other => other != listener).ToList())
            {
                GenPlace.TryPlaceThing(Work.RecordTapeMenu.Make(speaker, listener, listener.Map), listener.Position, listener.Map, ThingPlaceMode.Near);
                made++;
            }
        Say(made == 0 ? "Select a colonist first, with others at this home." : "Tapes made: " + made);
    }

    /// <summary>240 tapes at once, to see and measure what that many cost (docs/development/radio-care-mail.md, "Performance").</summary>
    [DebugAction(Category, "Tapes: fill to 240 (test colony only)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FillTapes()
    {
        Map map = Find.CurrentMap;
        List<Pawn> people = map.mapPawns.FreeColonistsSpawned.ToList();
        if (people.Count < 2) { Say("Two colonists are needed."); return; }
        int made = 0;
        for (int i = TapeRegistry.Count; i < 240; i++, made++)
        {
            Pawn speaker = people[i % people.Count], listener = people[(i + 1 + i / people.Count % (people.Count - 1)) % people.Count];
            GenPlace.TryPlaceThing(Work.RecordTapeMenu.Make(speaker, listener == speaker ? people[(i + 1) % people.Count] : listener, map), Verse.UI.MouseCell(), map, ThingPlaceMode.Near);
        }
        Say("Tapes made: " + made + "; in the game: " + TapeRegistry.Count);
    }

    /// <summary>A breakdown of their own mood for each selected colonist: the kind a voice may end.</summary>
    [DebugAction(Category, "Care: break down now (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BreakDown()
    {
        List<Pawn> people = Selected;
        var states = new List<DebugMenuOption>
        {
            new("Wanders, sad", DebugMenuOptionMode.Action, () => Each(people, MentalStateDefOf.Wander_Psychotic)),
            new("Berserk", DebugMenuOptionMode.Action, () => Each(people, MentalStateDefOf.Berserk)),
            new("Lies flat (catatonic)", DebugMenuOptionMode.Action, () => people.ForEach(static pawn => pawn.health.AddHediff(HediffDefOf.CatatonicBreakdown))),
        };
        if (people.Count == 0) Say("Select a colonist first.");
        else Find.WindowStack.Add(new Dialog_DebugOptionListLister(states));
        static void Each(List<Pawn> people, MentalStateDef state) => people.ForEach(pawn => pawn.mindState.mentalStateHandler.TryStartMentalState(state, forced: true, causedByMood: true));
    }

    /// <summary>Every tape playing now ends at the next look, and nobody waits before the next one.</summary>
    [DebugAction(Category, "Tapes: finish those playing, forget waits", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FinishTapes()
    {
        int over = TapePlaying.FinishAll();
        TapePlaying.ForgetWaits();
        Say("Tapes ending now: " + over + ". Nobody has to wait for the next.");
    }

    /// <summary>As if every recording had rested ten days.</summary>
    [DebugAction(Category, "Tapes: rest them 10 days", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RestTapes() => Say("Recordings rested: " + TapeWear.Age(10f));
}

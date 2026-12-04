using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Tapes;
using Phobos.Radio.Physics;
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
                GenPlace.TryPlaceThing(Work.RecordTapeMenu.Make(speaker, listener, listener.Map, pictures: made % 2 == 1), listener.Position, listener.Map, ThingPlaceMode.Near);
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
        // Into a tape shelf where there is one, so that what is measured is how they are meant to be kept.
        Building_PhobosTapeShelf? shelf = TapeArchive.Keepers(map).OrderByDescending(static keeper => keeper.RoomLeft).FirstOrDefault();
        int made = 0;
        for (int i = TapeRegistry.Count; i < 240; i++, made++)
        {
            Pawn speaker = people[i % people.Count], listener = people[(i + 1 + i / people.Count % (people.Count - 1)) % people.Count];
            PhobosTape tape = Work.RecordTapeMenu.Make(speaker, listener == speaker ? people[(i + 1) % people.Count] : listener, map, pictures: i % 4 == 0);
            if (shelf is not { RoomLeft: > 0 } || !shelf.GetDirectlyHeldThings().TryAdd(tape, canMergeWithExistingStacks: false)) GenPlace.TryPlaceThing(tape, Verse.UI.MouseCell(), map, ThingPlaceMode.Near);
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

    /// <summary>A counsellor's answer for each selected colonist, as if it had just come from the nearest town that gives one.</summary>
    [DebugAction(Category, "Care: a counsellor's answer now (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void AnswerNow()
    {
        List<Pawn> people = Selected;
        if (people.Count == 0) { Say("Select a colonist first."); return; }
        var forms = new List<DebugMenuOption>
        {
            new("A letter", DebugMenuOptionMode.Action, () => Each(TherapyForm.Letter, false)),
            new("A voice", DebugMenuOptionMode.Action, () => Each(TherapyForm.Voice, false)),
            new("A video", DebugMenuOptionMode.Action, () => Each(TherapyForm.Video, false)),
            new("A voice, for a bad day", DebugMenuOptionMode.Action, () => Each(TherapyForm.Voice, true)),
            new("A video, for a bad day", DebugMenuOptionMode.Action, () => Each(TherapyForm.Video, true)),
        };
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(forms));
        void Each(TherapyForm form, bool badDay)
        {
            foreach (Pawn pawn in people)
                if (MailedTherapy.AnswerNow(pawn, form, badDay) is { } why) { Say(why); return; }
            Say("Answers for " + people.Count + ". Replies waiting: " + MailedTherapy.Waiting.Count);
        }
    }

    /// <summary>What the hour's look does at this home, with no waits: who needs a letter, where it would go, and what keeps it.</summary>
    [DebugAction(Category, "Care: look now who needs a letter", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void LookNow()
    {
        CareWriters.ForgetWaits();
        CareWriters.Look(Find.CurrentMap);
        Say(CareWriters.Doing(Find.CurrentMap) + (CareDefOf.PhobosRadio_Counselling.On ? "" : " (Its setting is off, so this is only for testing.)"));
    }

    /// <summary>Each selected colonist as low as they can be, for the letter somebody low writes.</summary>
    [DebugAction(Category, "Care: make them low (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void MakeLow()
    {
        foreach (Pawn pawn in Selected)
        {
            for (int i = 0; i < 12; i++) pawn.needs.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.DebugBad);
            if (pawn.needs.mood is { } mood) mood.CurLevel = 0.02f;
        }
        Say("Low now: " + Selected.Count);
    }

    [DebugAction(Category, "Care: log sample letters", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void SampleLetters()
    {
        RadioMod.Logger.Info("Sample counsellors' letters:\n" + CareLetters.Samples());
        Say("A letter in every state is in the log.");
    }

    /// <summary>As if every recording had rested ten days.</summary>
    [DebugAction(Category, "Tapes: rest them 10 days", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void RestTapes() => Say("Recordings rested: " + TapeWear.Age(10f));
}

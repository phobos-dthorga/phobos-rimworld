using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Framework.Correspondence;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>For testing friends by letter (Radio 0.225.0). These change the game, so they are for a test colony.</summary>
public static class PenPalDebugActions
{
    const string Category = "Phobos Radio";

    static PenPalWorker Worker => (PenPalWorker)PenDefOf.PhobosRadio_PenPals.Worker;

    static List<Pawn> Selected => Find.Selector.SelectedObjects.OfType<Pawn>().Where(static pawn => pawn.IsColonist && pawn.Spawned).ToList();

    static void Say(string text) => Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);

    /// <summary>The friends of those who are selected; with nobody selected, everybody's.</summary>
    static List<PhobosCorrespondence> Chosen()
    {
        List<Pawn> people = Selected;
        return PenPals.All.Where(each => each.Worker == Worker && (people.Count == 0 || each.Pair.ours != null && people.Contains(each.Pair.ours))).Select(static each => each.Pair).ToList();
    }

    [DebugAction(Category, "Friends by letter: one now (selected colonists)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BeginNow()
    {
        int begun = Selected.Count(pawn => pawn.Map.IsPlayerHome && Worker.Seek(pawn, pawn.Map) != null);
        Say(begun == 0 ? "Nobody began. Select colonists at a home, with room for another friend and somebody to write to." : "Friendships begun: " + begun);
    }

    /// <summary>A letter from the friend of each selected colonist, as if it had just come the whole way.</summary>
    [DebugAction(Category, "Friends by letter: a letter now, bringing...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void LetterNow()
    {
        List<PhobosCorrespondence> pairs = Chosen().Where(static pair => !pair.BothOurs).ToList();
        if (pairs.Count == 0) { Say("None of them writes to anybody out in the world."); return; }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(((PenPalEvent[])Enum.GetValues(typeof(PenPalEvent)))
            .Select(what => new DebugMenuOption(what.ToString(), DebugMenuOptionMode.Action, () => Say(string.Join("\n", pairs.Select(pair => Worker.ComesNow(pair, what, Find.CurrentMap))))))));
    }

    /// <summary>Two who may be sweethearts are: both 18 or more, and as the game's own rules have it.</summary>
    [DebugAction(Category, "Friends by letter: closer, and sweethearts where they may", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Closer() => Say(string.Join("\n", Chosen().Select(static pair => PenPalWorker.CloserNow(pair)).DefaultIfEmpty("None of them has a friend by letter.")));

    /// <summary>Whatever waits for its time has waited long enough: letters to write, answers, visits, somebody who is to come and stay.</summary>
    [DebugAction(Category, "Friends by letter: hurry what waits", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Hurry()
    {
        List<PhobosCorrespondence> pairs = Chosen();
        pairs.ForEach(PenPalWorker.Hurry);
        Say("Hurried: " + pairs.Count + ". Each is looked at within a few hours.");
    }

    [DebugAction(Category, "Friends by letter: log sample letters", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void SampleLetters()
    {
        RadioMod.Logger.Info("Sample letters between friends:\n" + PenPalLetters.Samples(Worker.Rules));
        Say("Letters about everything are in the log.");
    }

    /// <summary>As many friends and letters as there may ever be, to see and measure what they cost (docs/development/radio-care-mail.md, "Performance").</summary>
    [DebugAction(Category, "Friends by letter: fill to the caps (test colony only)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void Fill()
    {
        Map home = Find.CurrentMap;
        bool more = home.IsPlayerHome;
        while (more)
        {
            more = false;
            foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned.ToList()) more |= Correspondences.HasRoom(Worker.Def, pawn) && Worker.Seek(pawn, home) != null;
        }
        int letters = 0;
        foreach (PhobosCorrespondence pair in PenPals.All.Where(static each => each.Worker == Worker && !each.Pair.BothOurs).Select(static each => each.Pair).ToList())
            for (int i = 0; i < PenPalRule.LettersKept; i++, letters++) Worker.ComesNow(pair, PenPalEvent.News, home);
        Say("Friendships: " + PenPals.All.Count() + " of " + Worker.Def.mostInAll + ". Letters written: " + letters + ". More colonists have room for more friends.");
    }
}

using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for client states (Radio 0.420.0). These change the game: save first.</summary>
public static class ClientStateDebugActions
{
    const string Category = "Phobos Radio";

    static void Say(string text)
    {
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        Log.Message("[D'thorga Radio] " + text);
    }

    /// <summary>
    /// A town RimPacts' World War marks occupied, handed back to its owner (12 Dec 2026: the owner's client town Toxo, which RimPacts would
    /// not let them free in play). Lists every occupied town; the one picked goes through <see cref="RimPactsOccupation.Free"/>.
    /// </summary>
    /// <summary>
    /// The move off RimPacts' second step alone (MV2, MV3), for a test colony with a RimPacts client: the client becomes ours, its works carried and the
    /// lost works' silver paid. The whole move, with its save prompt, comes as one button in a later step; never run this on a colony you mean to keep.
    /// </summary>
    [DebugAction(Category, "Moving off RimPacts: move the client now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void MoveClientNow()
    {
        if (RimPactsMove.MoveClient(out string? refused) is not { } moved)
        {
            Say("Nothing changed: " + refused);
            return;
        }
        Say(moved.Client.Name + " is a client state of ours now, a " + moved.Client.faction?.def.label + ", loyalty " + moved.Client.loyalty.ToString("0") + "; "
            + moved.Works + " works built in its towns; " + moved.Refund + " silver dropped at your trade spot.");
    }

    /// <summary>
    /// The move off RimPacts' third step alone (MV4, MV5), after the client's: its wars, truces, treaties and World War carried into ours, the World
    /// War kept or ended. For a test colony; never run this on a colony you mean to keep.
    /// </summary>
    [DebugAction(Category, "Moving off RimPacts: carry the wars, keep the World War (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void MoveWarsKeep() => MoveWarsNow(WorldWarCarry.Keep);

    [DebugAction(Category, "Moving off RimPacts: carry the wars, end the World War (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void MoveWarsEnd() => MoveWarsNow(WorldWarCarry.End);

    /// <summary>The move's check afterwards alone (MV7): what of RimPacts' the save still holds that would be lost or break without it. Changes nothing.</summary>
    [DebugAction(Category, "Moving off RimPacts: what is still RimPacts'", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void CheckLeft()
    {
        List<string> left = RimPactsMove.Check();
        Say(left.Count == 0 ? "Nothing of RimPacts' is left that would be lost: the save is ready to switch it off." : "Still RimPacts': " + string.Join(", ", left) + ".");
    }

    static void MoveWarsNow(WorldWarCarry carry)
    {
        if (RimPactsMove.MoveWars(carry, out string? refused) is not { } moved)
        {
            Say("Nothing changed: " + refused);
            return;
        }
        string war = !moved.WorldWar ? "no World War to carry"
            : moved.Ended ? "the World War carried and ended in a ceasefire (" + moved.ClientTownsBack + " client towns given back first)"
            : "the World War carried and kept, " + moved.Occupied + " towns occupied";
        Say(moved.Wars + " wars and " + moved.Truces + " truces carried; " + moved.Treaties + " treaties on the record; " + war + "; "
            + moved.GoodwillKept + " pairs' goodwill kept for the peace.");
    }

    [DebugAction(Category, "Client states: free a town RimPacts marks occupied", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void FreeOccupiedTown()
    {
        if (!RimPactsOccupation.Readable) { Say("RimPacts is not active, or its World War records could not be read: nothing to free."); return; }
        List<RimPactsOccupation.Occupied> towns = RimPactsOccupation.All();
        if (towns.Count == 0) { Say("RimPacts marks no town as occupied."); return; }
        var options = towns.Select(static each => new DebugMenuOption(
            each.Town.Label + " (" + (each.Owner?.Name ?? "no owner") + "), occupied by " + each.Occupier.Name + (each.Town.HasMap ? ", map open" : ""),
            DebugMenuOptionMode.Action, () => Free(each))).ToList();
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(options));
    }

    static void Free(RimPactsOccupation.Occupied each)
    {
        RimPactsOccupation.Freed freed = RimPactsOccupation.Free(each.Town);
        if (!freed.MarkCleared) { Say(each.Town.Label + " was no longer marked occupied: nothing changed."); return; }
        string owner = each.Owner?.Name ?? "its owner";
        string text = each.Town.Label + " is no longer occupied by " + each.Occupier.Name + " in RimPacts' records; it is " + owner + "'s again.";
        if (each.Town.HasMap)
            text += " On its map, " + freed.People + " people and " + freed.Things + " things of " + each.Occupier.Name + " now belong to " + owner + ", " + freed.Guarding + " of them guarding the town.";
        Say(text);
    }
}

using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Rooms;

/// <summary>
/// The colony is not lost while its people sit in a room that closed (fault-read 16 Dec 2026, A2). The game's
/// <c>GameEnder.CheckOrUpdateGameOver</c> counts colonists on maps, in pods, carried, in caravans and in transporters, and Vehicle Framework's
/// own postfix adds those in its seats; nobody counted the people held in a closed room's ledger, so a crew all aboard a closed cabin ended
/// the game. A postfix, as Vehicle Framework's is: it changes nothing unless the game has just decided the colony is lost, and then cancels
/// that while any ledger holds a living free colonist.
/// <para>Cost: nothing on the ordinary path (one field read); the ledgers are walked only on the rare check that would end the game.</para>
/// </summary>
[HarmonyPatch(typeof(GameEnder), nameof(GameEnder.CheckOrUpdateGameOver))]
public static class RoomGameOver
{
    static void Postfix(GameEnder __instance, ref int ___ticksToGameOver)
    {
        if (!__instance.gameEnding || !AnyHeldColonist()) return;
        __instance.gameEnding = false;
        ___ticksToGameOver = -1;
    }

    /// <summary>Whether any room's ledger holds a living free colonist: what closing lifted, or what was sent in since.</summary>
    public static bool AnyHeldColonist()
    {
        if (GameComponent_PhobosRooms.Current is not { } rooms) return false;
        foreach (PhobosRoomLedger ledger in rooms.Ledgers)
        {
            if (!ledger.HoldsAnything) continue;
            ThingOwner<Thing> held = ledger.Held;
            for (int index = 0; index < held.Count; index++)
                if (held[index] is Pawn { Dead: false, IsFreeColonist: true }) return true;
        }
        return false;
    }
}

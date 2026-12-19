using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// Somebody the colony knows from far away comes to one of its homes, as themself (Radio 0.225.0; gathered from radio friends who flee, people met who ask to join, and friends by letter): the
/// game's own person, taken from out in the world and set down at the map's edge.
/// </summary>
public static class ComesHere
{
    /// <summary>Whether somebody out in the world is free to come at all: alive, nobody's captive, and wanted by no quest.</summary>
    public static bool MayVisit(Pawn? pawn) => pawn is { Dead: false, Destroyed: false, Spawned: false } && Find.WorldPawns.Contains(pawn) && !PawnUtility.IsKidnappedPawn(pawn)
        && !QuestUtility.IsReservedByQuestOrQuestBeingGenerated(pawn);

    /// <summary>Whether they are free to come and live here: grown up, and no faction's leader.</summary>
    public static bool MayStay(Pawn? pawn) => MayVisit(pawn) && pawn!.DevelopmentalStage.Adult() && !PawnUtility.IsFactionLeader(pawn);

    static bool Arrives(Pawn pawn, Map home, Faction? joins)
    {
        if (pawn.Spawned || !Find.WorldPawns.Contains(pawn)
            || !CellFinder.TryFindRandomEdgeCellWith(cell => home.reachability.CanReachColony(cell) && !cell.Fogged(home), home, CellFinder.EdgeRoadChance_Neutral, out IntVec3 cell)) return false;
        Find.WorldPawns.RemovePawn(pawn);
        if (joins != null) pawn.SetFaction(joins);
        GenSpawn.Spawn(pawn, cell, home);
        return true;
    }

    /// <summary>Somebody made only for this trip could not come in (Radio 0.524.1): they are let go, so a trip tried again each hour does not
    /// leave one more person out in the world every time. Never for somebody the game already knew.</summary>
    public static void LetGo(Pawn pawn)
    {
        if (!pawn.Spawned && Find.WorldPawns.Contains(pawn)) Find.WorldPawns.RemoveAndDiscardPawnViaGC(pawn);
    }

    /// <summary>They are one of the colony's from now on. False where there is no way in just now.</summary>
    public static bool ToStay(Pawn pawn, Map home) => Arrives(pawn, home, Faction.OfPlayer);

    /// <summary>They come as a guest for a while, as the game's own visitors do, and go home by themselves, handing over <paramref name="gifts"/> as they
    /// leave (the game's own visitors' gift, with its letter; Radio 0.408.0, a client's goods brought, CS10). False where there is no way in just now.</summary>
    public static bool ToVisit(Pawn pawn, Map home, int ticks, List<Thing>? gifts = null)
    {
        if (pawn.Faction is not { } faction || faction.HostileTo(Faction.OfPlayer) || !Arrives(pawn, home, null)) return false;
        // Whoever was at rest out in the world has not eaten or slept as the game counts it.
        pawn.needs?.SetInitialLevels();
        if (!RCellFinder.TryFindRandomSpotJustOutsideColony(pawn, out IntVec3 spot)) spot = pawn.Position;
        LordMaker.MakeNewLord(faction, new LordJob_VisitColony(faction, spot, ticks) { gifts = gifts }, home, new[] { pawn });
        return true;
    }
}

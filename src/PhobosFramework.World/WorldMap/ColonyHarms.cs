using System;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Who came to fight the colony, and who was beaten off (Framework 0.676.0; docs/development/client-states-wars-diplomacy.md, WA7, WA8). A group of
/// another faction's people sent to attack (a raid, a siege, an ambush) on one of the colony's maps is a wrong done to it, kept a year on the war list's
/// ledger (<see cref="GameComponent_PhobosWars.NoteWrong"/>): on a home, a raid; anywhere else the colony's people are (a caravan's camp), an attack on its
/// people. Such a group gone from one of the colony's homes with its people lost in the fighting is a raid repelled, which others hear of through
/// <see cref="Repelled"/>: the Radio Framework counts it in a war's score. It changes nothing about the raid, which stays the storyteller's (src/AGENTS.md).
/// <para>Cost: one look at each group of people the game makes or ends on a map. Nothing per tick.</para>
/// </summary>
public static class ColonyHarms
{
    /// <summary>A group of this faction's people that came to fight was beaten off one of the colony's homes, just now.</summary>
    public static event Action<Faction, Map>? Repelled;

    /// <summary>A group of another faction's people came to attack, on a home of the colony's or wherever its people are (Framework 0.1004.0): the group, with its people, and the map.</summary>
    public static event Action<Lord, Map>? AttackersCame;

    /// <summary>Whether a group's work is to attack: the game's raids, sieges and the waits before an attack, which ambushes use too.</summary>
    internal static bool Attacks(LordJob? job) => job is LordJob_AssaultColony or LordJob_StageThenAttack or LordJob_Siege;

    /// <summary>Whether a faction's people coming to fight is a wrong a war could answer: another faction the colony could ever make peace with.</summary>
    static bool Wrongs(Faction? faction) => faction is { IsPlayer: false, defeated: false, def.permanentEnemy: false, HasGoodwill: true }
        && faction.def.humanlikeFaction && Faction.OfPlayerSilentFail is { } player && faction.HostileTo(player);

    /// <summary>A group was made on a map: one sent to attack the colony's people is noted on the ledger of wrongs.</summary>
    internal static void Made(Lord? lord, Map? map)
    {
        if (lord == null || map == null || !Attacks(lord.LordJob) || Current.ProgramState != ProgramState.Playing) return;
        bool home = map.IsPlayerHome;
        AttackersCame?.Invoke(lord, map);
        // Framework 0.701.0 (FA82): a raid's group joins the short account its letter opened. Before the wrongs' test, since a faction with no
        // goodwill (pirates come for a prize) opens accounts too and would never see how its raid ended (the fault-read of 16 Dec 2026, D3);
        // LordMade joins only an account opened this tick by the group's own faction.
        if (home) Operations.RaidAccounts.LordMade(lord, map);
        if (!Wrongs(lord.faction)) return;
        if (!home && map.mapPawns.FreeColonistsSpawnedCount == 0) return;
        GameComponent_PhobosWars.Current?.NoteWrong(lord.faction, home ? PhobosWrongKind.Raid : PhobosWrongKind.Caravan, Find.TickManager.TicksGame);
    }

    /// <summary>A group ended on a map: one that came to attack a home, with none of its people left and some lost in the fighting, was beaten off.</summary>
    internal static void Ended(Lord? lord, Map? map)
    {
        // Framework 0.701.0 (FA82): however a raid's group ends, its short account notes how.
        if (lord != null && map != null && Current.ProgramState == ProgramState.Playing)
        {
            Operations.RaidAccounts.LordEnded(lord, map);
            // Framework 0.709.0 (FA16, FA22): raiders who got away carry home what they saw.
            Operations.CarriedHome.LordEnded(lord, map);
        }
        if (lord == null || map is not { IsPlayerHome: true } || lord.ownedPawns.Count > 0 || lord.numPawnsLostViolently <= 0 || !Attacks(lord.LordJob)
            || !Wrongs(lord.faction) || Current.ProgramState != ProgramState.Playing) return;
        if (Seen.Wants("framework.raid-repelled", null)) Seen.Note("framework.raid-repelled", null, lord.faction.Name + ", " + lord.numPawnsLostViolently + " lost");
        Repelled?.Invoke(lord.faction, map);
    }
}

/// <summary>
/// A group of people made on a map (Framework 0.676.0, WA7): every raid, siege and ambush makes its group through this one method. A postfix that only
/// reads; the game has no event for a group made.
/// </summary>
[HarmonyPatch(typeof(LordMaker), nameof(LordMaker.MakeNewLord))]
internal static class Patch_LordMaker_MakeNewLord_ColonyHarms
{
    static void Postfix(Lord __result, Map map) => ColonyHarms.Made(__result, map);
}

/// <summary>
/// A group of people ended on a map (Framework 0.676.0, WA8): every way a group ends comes through this one method. A prefix that only reads, before the
/// game clears the group; it never skips the method.
/// </summary>
[HarmonyPatch(typeof(LordManager), nameof(LordManager.RemoveLord))]
internal static class Patch_LordManager_RemoveLord_ColonyHarms
{
    static void Prefix(LordManager __instance, Lord oldLord) => ColonyHarms.Ended(oldLord, __instance.map);
}

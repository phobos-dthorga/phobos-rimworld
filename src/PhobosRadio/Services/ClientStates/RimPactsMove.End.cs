using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

public static partial class RimPactsMove
{
    /// <summary>
    /// What the whole move did (MV2 to MV7): the client and the wars as their own steps say, the mercenary factions ended, the marks taken off people,
    /// and what the check afterwards still found of RimPacts' (empty when the save is ready to lose it).
    /// </summary>
    public readonly record struct MoveDone(ClientMoved? Client, WarsMoved? Wars, int Mercenaries, int Marks, List<string> Left);

    /// <summary>
    /// Why the move cannot be made now, or null (MV7): nothing of RimPacts' unreadable; the client, if there is one, movable; the wars not carried
    /// already; and each mercenary faction's people at home in the world, not on a map, in a caravan or in a quest, so ending it leaves nothing
    /// half gone.
    /// </summary>
    public static string? MoveRefusal(MoveLook look)
    {
        if (look.Problems.Count > 0) return "PhobosRadioMove_Problems".Translate(string.Join(", ", look.Problems).Named("NAMES")).Resolve();
        if (look.client != null && ClientRefusal(look) is { } client) return client;
        if (GameComponent_PhobosWars.Current is { CarriedFromRimPacts: true }) return "PhobosRadioMove_WarsCarried".Translate().Resolve();
        if (look.worldWar != null && GameComponent_PhobosWars.Current?.WorldWar != null) return "PhobosRadioMove_OursHasWorldWar".Translate().Resolve();
        foreach (var (faction, _) in look.mercenaries)
            if (MercenaryAbroad(faction)) return "PhobosRadioMove_MercenariesAbroad".Translate(faction.Name.Named("NAME")).Resolve();
        return null;
    }

    /// <summary>Whether a mercenary faction has a living person on a map or travelling, a place in the world, or a part in a quest (the game's own tests for a faction it may remove).</summary>
    static bool MercenaryAbroad(Faction faction) =>
        Find.QuestManager.IsReservedByAnyQuest(faction)
        || PawnsFinder.AllMaps_Spawned.Any(p => !p.Dead && p.Faction == faction)
        || PawnsFinder.AllCaravansAndTravellingTransporters_Alive.Any(p => p.Faction == faction)
        || Find.WorldObjects.AllWorldObjects.Any(o => o.Faction == faction);

    /// <summary>
    /// The whole move off RimPacts (MV2 to MV7), the move's one button: the client to ours, then the wars (the World War kept or ended as the player
    /// chose), then RimPacts' mercenary factions ended, and last, with the game paused, RimPacts' marks taken off every person, since RimPacts puts
    /// them back while the game runs. The check afterwards lists what is still RimPacts'. The player saves next and switches RimPacts off.
    /// Null with <paramref name="refused"/> set where it cannot; nothing has changed then.
    /// </summary>
    public static MoveDone? Move(WorldWarCarry carry, out string? refused)
    {
        MoveLook look = Look();
        refused = MoveRefusal(look);
        if (refused != null || Instance is not { } rp) return null;
        ClientMoved? client = null;
        if (look.client != null && (client = MoveClient(out refused)) == null) return null;
        WarsMoved? wars = MoveWars(carry, out refused);
        if (wars == null) return null;
        int mercenaries = 0;
        foreach (var (faction, _) in look.mercenaries)
            if (EndMercenary(rp, faction)) mercenaries++;
        Find.TickManager.Pause();
        int marks = TakeOffMarks();
        List<string> left = Check();
        if (Seen.Wants("radio.rimpacts-moved"))
            Seen.Note("radio.rimpacts-moved", null, mercenaries + " mercenary factions ended, " + marks + " marks taken off, " + left.Count + " left",
                left.Count == 0 ? "clean" : "left", new[]
                {
                    new KeyValuePair<string, double>("mercenaries", mercenaries), new KeyValuePair<string, double>("marks", marks),
                    new KeyValuePair<string, double>("left", left.Count),
                });
        return new MoveDone(client, wars, mercenaries, marks, left);
    }

    /// <summary>
    /// A mercenary faction of RimPacts' ended cleanly (MV6; the owner's card of 13 Dec 2026, "Ended cleanly"): RimPacts lets go of it, it is marked
    /// beaten, and the game removes it as it removes any passing faction, its relations, letters, quests and tales with it. Its people, now of no
    /// faction, leave the world, unless someone is related to them: then they stay, as anyone of no faction does. False if the game would not.
    /// </summary>
    static bool EndMercenary(object rp, Faction faction)
    {
        System.Type type = rp.GetType();
        if (AccessTools.Field(type, "hmFaction") is { } hired && hired.GetValue(rp) == faction)
        {
            hired.SetValue(rp, null);
            (AccessTools.Field(type, "hmHired")?.GetValue(rp) as IList)?.Clear();
        }
        if (AccessTools.Field(type, "mercCompanies")?.GetValue(rp) is IList companies)
            for (int i = companies.Count - 1; i >= 0; i--)
                if (companies[i] is { } company && AccessTools.Field(company.GetType(), "faction")?.GetValue(company) == faction) companies.RemoveAt(i);
        if (AccessTools.Method(typeof(FactionManager), "Remove", new[] { typeof(Faction) }) is not { } remove) return false;
        List<Pawn> people = PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.Where(p => p.Faction == faction).ToList();
        faction.defeated = true;
        faction.temporary = true;  // the game removes only a passing faction
        remove.Invoke(Find.FactionManager, new object[] { faction });
        foreach (Pawn pawn in people)
            if (!pawn.Spawned && Find.WorldPawns.Contains(pawn) && pawn.relations?.RelatedToAnyoneOrAnyoneRelatedToMe != true)
                Find.WorldPawns.RemoveAndDiscardPawnViaGC(pawn);
        return !Find.FactionManager.AllFactionsListForReading.Contains(faction);
    }

    /// <summary>RimPacts' health conditions taken off every person, alive or dead, on maps and in the world (MV6). How many.</summary>
    static int TakeOffMarks()
    {
        if (Pack is not { } pack) return 0;
        int taken = 0;
        foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
        {
            if (pawn.health?.hediffSet?.hediffs is not { } hediffs) continue;
            foreach (Hediff hediff in hediffs.Where(h => h.def.modContentPack == pack).ToList())
            {
                pawn.health.RemoveHediff(hediff);
                taken++;
            }
        }
        return taken;
    }

    /// <summary>
    /// The check afterwards (MV7): what of RimPacts' the save still holds that would be lost or break without it: a faction of its types, a mark on a
    /// person, a client it still names, a World War it still counts as fought, or a town it still marks occupied. Empty when the save is ready.
    /// </summary>
    public static List<string> Check()
    {
        var left = new List<string>();
        if (Pack is { } pack)
        {
            foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
                if (faction.def.modContentPack == pack) left.Add(faction.Name + " (" + faction.def.defName + ")");
            int marks = PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead.Sum(p => p.health?.hediffSet?.hediffs?.Count(h => h.def.modContentPack == pack) ?? 0);
            if (marks > 0) left.Add(marks + " marks on people");
        }
        if (Instance is { } rp)
        {
            if (AccessTools.Field(rp.GetType(), "puppetFaction")?.GetValue(rp) != null) left.Add("puppetFaction");
            if (AccessTools.Field(rp.GetType(), "wwActive")?.GetValue(rp) is true) left.Add("wwActive");
        }
        if (RimPactsOccupation.All().Count is > 0 and var occupied) left.Add(occupied + " towns in wwOccupier");
        return left;
    }
}

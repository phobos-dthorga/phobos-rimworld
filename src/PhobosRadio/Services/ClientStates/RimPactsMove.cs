using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A work of RimPacts' client, and what it becomes in the move (MV3; the owner's cards of 13 Dec 2026).</summary>
public sealed class MoveWork
{
    public string defName = "";
    public string label = "";
    public int level;
    /// <summary>Our work it becomes, built in <see cref="towns"/> (one town a level, the largest first: "Level = towns"), or null.</summary>
    public PhobosClientWorkDef? ours;
    public List<Settlement> towns = new();
    /// <summary>With no form of ours, the silver RimPacts charged for its levels, which comes back to the colony ("Silver back to you").</summary>
    public int refund;
}

/// <summary>One of the colony's treaties with RimPacts, kept as a record in the move ("Kept as a record", the owner's card of 13 Dec 2026).</summary>
public sealed class MoveTreaty
{
    public string defName = "";
    public string label = "";
    public Faction? faction;
    public int began = -1;
    /// <summary>The tick it ends, or -1 for never.</summary>
    public int ends = -1;
}

/// <summary>RimPacts' World War as the move reads it (MV5).</summary>
public sealed class MoveWorldWar
{
    public string firstName = "", secondName = "";
    public Faction? firstLeader, secondLeader;
    public List<Faction> first = new(), second = new();
    /// <summary>The colony's side, 1 or 2, or 0 for none.</summary>
    public int colonySide;
    public int begun = -1;
    /// <summary>The towns RimPacts marks occupied, by the faction holding them.</summary>
    public List<(Faction Holder, int Towns)> occupied = new();
    public int OccupiedCount => occupied.Sum(static o => o.Towns);
    /// <summary>The pairs whose goodwill from before the war RimPacts keeps for the peace.</summary>
    public int goodwillKept;
}

/// <summary>
/// What the move off RimPacts would carry, read from RimPacts by name while it is still on (MV1: "a look first"; docs/development/client-states-wars-diplomacy.md,
/// "B. Moving a save off RimPacts"). Nothing here changes the save. <see cref="Problems"/> says what could not be read; the move refuses while there are any.
/// </summary>
public sealed class MoveLook
{
    public readonly List<string> Problems = new();
    public Faction? client;
    public string clientDef = "";
    public int tier;
    public FactionDef? ourDef;
    public List<Settlement> towns = new();
    public Pawn? governor;
    public bool governorAway;
    public Pawn? standIn;
    public int settlers;
    public List<MoveWork> works = new();
    public int worksUnderway;
    public List<(Faction A, Faction B, int Begun)> wars = new();
    public List<(Faction A, Faction B, int Ends)> truces = new();
    public List<MoveTreaty> treaties = new();
    public List<(Faction A, Faction B)> alliances = new();
    public MoveWorldWar? worldWar;
    public List<(Faction Faction, int People)> mercenaries = new();
    public List<(HediffDef Def, int People)> marks = new();
    public int warRecords, plans;

    public int Refund => works.Sum(static w => w.refund);
}

/// <summary>
/// The move off RimPacts (Radio 0.439.0 on; MV1 to MV7). RimPacts is optional, so it is read by name; every name is from its build of 13 Dec 2026, and a
/// name that is missing is a problem the look names rather than a guess. Services decide; nothing here draws.
/// </summary>
public static partial class RimPactsMove
{
    const string Component = "RimPacts.WorldComponent_RimPacts";
    const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Whether a move can be looked at: RimPacts is on and its world component is there.</summary>
    public static bool Possible => ClientStates.RimPactsActive && Instance != null;

    static object? Instance => OptionalMods.StaticMember(Component, "Instance").value;

    /// <summary>RimPacts' own mod, by its assembly: what defines its factions and its marks on people.</summary>
    static ModContentPack? Pack => OptionalMods.TypeNamed(Component) is { } type
        ? LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.assemblies.loadedAssemblies.Contains(type.Assembly)) : null;

    /// <summary>
    /// The look (MV1): what the move would carry and what it would lose.
    /// <para>Cost: once, when asked: RimPacts' lists, the world's towns, and every pawn's health conditions, alive or dead, on maps and in the world.</para>
    /// </summary>
    public static MoveLook Look()
    {
        var look = new MoveLook();
        if (Instance is not { } rp)
        {
            look.Problems.Add("RimPacts is not on");
            return look;
        }
        ReadClient(rp, look);
        ReadWars(rp, look);
        ReadTreaties(rp, look);
        ReadWorldWar(rp, look);
        ReadLosses(look);
        look.warRecords = Get<IList>(rp, "warRecords", look)?.Count ?? 0;
        look.plans = Get<IList>(rp, "offensivePlans", look)?.Count ?? 0;
        if (Seen.Wants("radio.rimpacts-look"))
            Seen.Note("radio.rimpacts-look", null, look.client?.Name ?? "no client", look.Problems.Count > 0 ? "problems" : null, new[]
            {
                new KeyValuePair<string, double>("towns", look.towns.Count), new KeyValuePair<string, double>("treaties", look.treaties.Count),
                new KeyValuePair<string, double>("occupied", look.worldWar?.OccupiedCount ?? 0), new KeyValuePair<string, double>("refund", look.Refund),
            });
        return look;
    }

    static T? Get<T>(object owner, string field, MoveLook look) where T : class
    {
        if (AccessTools.Field(owner.GetType(), field) is not { } info)
        {
            look.Problems.Add(owner.GetType().Name + "." + field);
            return null;
        }
        return info.GetValue(owner) as T;
    }

    static int Int(object owner, string field, MoveLook look, int otherwise = 0)
    {
        if (AccessTools.Field(owner.GetType(), field) is not { } info)
        {
            look.Problems.Add(owner.GetType().Name + "." + field);
            return otherwise;
        }
        return info.GetValue(owner) is int value ? value : otherwise;
    }

    static Faction? ByLoadId(int id) => id == 0 ? null : Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.loadID == id);

    static void ReadClient(object rp, MoveLook look)
    {
        if (Get<Faction>(rp, "puppetFaction", look) is not { defeated: false } client) return;
        look.client = client;
        look.clientDef = client.def.defName;
        look.tier = Int(rp, "puppetTier", look);
        look.ourDef = ClientStates.TierDef(look.tier);
        look.towns = Find.WorldObjects.Settlements.Where(t => t.Faction == client).OrderByDescending(TownPeople).ThenBy(static t => t.Label).ToList();
        look.governor = Get<Pawn>(rp, "puppetLeaderPawn", look) is { Dead: false } governor ? governor : null;
        look.governorAway = look.governor is { Spawned: false };
        look.standIn = Get<Pawn>(rp, "puppetLeaderStandin", look);
        look.settlers = Int(rp, "puppetSettlers", look);
        look.worksUnderway = Get<IList>(rp, "ppWorks", look)?.Count ?? 0;
        if (Get<IList>(rp, "ppBuilt", look) is not { } built) return;
        foreach (object entry in built)
        {
            string defName = AccessTools.Field(entry.GetType(), "defName")?.GetValue(entry) as string ?? "";
            int level = AccessTools.Field(entry.GetType(), "level")?.GetValue(entry) is int l ? l : 0;
            if (level <= 0 || defName.NullOrEmpty()) continue;
            Def? def = GenDefDatabase.GetDefSilentFail(OptionalMods.TypeNamed("RimPacts.RptPuppetBuildingDef") ?? typeof(Def), defName, specialCaseForSoundDefs: false);
            var work = new MoveWork { defName = defName, label = def?.label ?? defName, level = level, ours = OursFor(defName) };
            if (work.ours != null) work.towns = look.towns.Take(level).ToList();
            else work.refund = Refund(def, level, look);
            look.works.Add(work);
        }
    }

    static int TownPeople(Settlement town) => TownKinds.Of(town)?.People ?? 0;

    /// <summary>
    /// RimPacts' works that have a form of ours (MV3, the owner's card of 13 Dec 2026 "Level = towns"): its barracks, immigration bureau and transport
    /// ministry; the fortress, arsenal, labour office and general staff have none [A].
    /// </summary>
    static readonly Dictionary<string, string> Matches = new()
    {
        ["Rpt_PP_Bld_Barracks"] = "PhobosRadio_ClientWorkBarracks",
        ["Rpt_PP_Bld_Immigration"] = "PhobosRadio_ClientWorkImmigration",
        ["Rpt_PP_Bld_Transport"] = "PhobosRadio_ClientWorkRoads",
    };

    static PhobosClientWorkDef? OursFor(string defName) =>
        Matches.TryGetValue(defName, out string? ours) ? DefDatabase<PhobosClientWorkDef>.GetNamedSilentFail(ours) : null;

    /// <summary>What RimPacts charged for a work's levels, by its own price for each (<c>CostFor</c>), so no figure of theirs is copied.</summary>
    static int Refund(Def? def, int level, MoveLook look)
    {
        if (def == null || AccessTools.Method(def.GetType(), "CostFor", new[] { typeof(int) }) is not { } cost)
        {
            look.Problems.Add("RptPuppetBuildingDef.CostFor");
            return 0;
        }
        int sum = 0;
        for (int i = 1; i <= level; i++) sum += cost.Invoke(def, new object[] { i }) is int each ? each : 0;
        return sum;
    }

    static void ReadWars(object rp, MoveLook look)
    {
        int now = Find.TickManager.TicksGame;
        if (Get<IList>(rp, "wars", look) is { } wars)
            foreach (object pair in wars)
                if (AccessTools.Field(pair.GetType(), "a")?.GetValue(pair) is Faction a && AccessTools.Field(pair.GetType(), "b")?.GetValue(pair) is Faction b)
                    look.wars.Add((a, b, AccessTools.Field(pair.GetType(), "startTick")?.GetValue(pair) is int begun ? begun : -1));
        // Read the dictionary itself: RimPacts' own TruceActive deletes an expired truce as it reads it.
        if (Get<IDictionary>(rp, "truceUntil", look) is { } truces)
            foreach (DictionaryEntry truce in truces)
                if (truce is { Key: string key, Value: int ends } && ends > now && key.Split('-') is { Length: 2 } ids
                    && int.TryParse(ids[0], out int x) && int.TryParse(ids[1], out int y) && ByLoadId(x) is { } a && ByLoadId(y) is { } b)
                    look.truces.Add((a, b, ends));
        if (Get<IDictionary>(rp, "allyOf", look) is { } allies)
            foreach (DictionaryEntry ally in allies)
                if (ally is { Key: Faction a, Value: Faction b } && a.loadID < b.loadID) look.alliances.Add((a, b));
    }

    static void ReadTreaties(object rp, MoveLook look)
    {
        if (Get<IList>(rp, "treaties", look) is not { } treaties) return;
        foreach (object treaty in treaties)
        {
            Type type = treaty.GetType();
            if (AccessTools.Field(type, "def")?.GetValue(treaty) is not Def def) continue;
            look.treaties.Add(new MoveTreaty
            {
                defName = def.defName, label = def.label ?? def.defName, faction = AccessTools.Field(type, "faction")?.GetValue(treaty) as Faction,
                began = AccessTools.Field(type, "startTick")?.GetValue(treaty) is int began ? began : -1,
                ends = AccessTools.Field(type, "expireTick")?.GetValue(treaty) is int ends ? ends : -1,
            });
        }
    }

    static void ReadWorldWar(object rp, MoveLook look)
    {
        if (AccessTools.Field(rp.GetType(), "wwActive")?.GetValue(rp) is not true) return;
        var war = new MoveWorldWar
        {
            firstName = Get<string>(rp, "wwBlocName1", look) ?? "", secondName = Get<string>(rp, "wwBlocName2", look) ?? "",
            firstLeader = ByLoadId(Int(rp, "wwCore1", look)), secondLeader = ByLoadId(Int(rp, "wwCore2", look)), begun = Int(rp, "wwStartTick", look, -1),
        };
        if (Get<IDictionary>(rp, "wwSideByFaction", look) is { } sides)
            foreach (DictionaryEntry entry in sides)
                if (entry is { Key: int id, Value: int side } && ByLoadId(id) is { defeated: false } faction)
                {
                    (side == 1 ? war.first : war.second).Add(faction);
                    if (faction.IsPlayer) war.colonySide = side;
                }
        var held = new Dictionary<Faction, int>();
        foreach (RimPactsOccupation.Occupied town in RimPactsOccupation.All()) held[town.Occupier] = held.TryGetValue(town.Occupier, out int n) ? n + 1 : 1;
        war.occupied = held.OrderByDescending(static h => h.Value).Select(static h => (h.Key, h.Value)).ToList();
        war.goodwillKept = Get<IList>(rp, "wwRelA", look)?.Count ?? 0;
        look.worldWar = war;
    }

    /// <summary>Why the client cannot be moved now, or null (MV2): client states of ours must be on, RimPacts readable, and its client not yet ours.</summary>
    public static string? ClientRefusal(MoveLook look) =>
        !ClientStates.Enabled ? "PhobosRadioMove_NeedsClientStates".Translate().Resolve()
        : look.Problems.Count > 0 ? "PhobosRadioMove_Problems".Translate(string.Join(", ", look.Problems).Named("NAMES")).Resolve()
        : look.client == null ? "PhobosRadioMove_NoClient".Translate().Resolve()
        : ClientStates.Of(look.client) != null ? "PhobosRadioMove_AlreadyOurs".Translate(look.client.Name.Named("NAME")).Resolve()
        : look.ourDef == null ? "PhobosRadioMove_NoOurType".Translate().Resolve()
        : null;

    /// <summary>What moving the client did (MV2, MV3).</summary>
    public readonly record struct ClientMoved(ClientState Client, int Works, int Refund);

    /// <summary>
    /// The client moves to ours (MV2, MV3; the owner's cards of 13 Dec 2026). <b>RimPacts' hold goes first</b>: while it names the faction its client, its
    /// daily jobs put back goodwill, trust, treaties, a stand-in and its own type, and its patch refuses goodwill changes with it. Then the faction is
    /// adopted as a client of ours for its tier, keeping its name, colour, towns and people; its colonist governor stays its governor (RimPacts' envoy
    /// mission for them is dropped, so RimPacts never sends them home by pod); each matched work is built in one town a level, the largest first; and
    /// the silver of the works with no form of ours comes to the colony by drop pod. Null with <paramref name="refused"/> set where it cannot.
    /// </summary>
    public static ClientMoved? MoveClient(out string? refused)
    {
        MoveLook look = Look();
        refused = ClientRefusal(look);
        if (refused != null || Instance is not { } rp || look.client is not { } faction) return null;
        // RimPacts' hold: its client, its leader fields and the envoy mission that keeps the governor away.
        AccessTools.Field(rp.GetType(), "puppetFaction")?.SetValue(rp, null);
        AccessTools.Field(rp.GetType(), "puppetLeaderPawn")?.SetValue(rp, null);
        AccessTools.Field(rp.GetType(), "puppetLeaderStandin")?.SetValue(rp, null);
        if (AccessTools.Field(rp.GetType(), "envoyMissions")?.GetValue(rp) is IList missions)
            for (int i = missions.Count - 1; i >= 0; i--)
                if (missions[i] is { } mission && AccessTools.Field(mission.GetType(), "puppetLeader")?.GetValue(mission) is true) missions.RemoveAt(i);
        if (faction.leader != null && faction.leader.Faction != faction) faction.leader = look.standIn is { Dead: false } standIn && standIn.Faction == faction ? standIn : null;

        if (ClientStates.Adopt(faction, look.tier, look.governor, look.settlers) is not { } client)
        {
            refused = "PhobosRadioMove_AdoptFailed".Translate(faction.Name.Named("NAME")).Resolve();
            return null;
        }
        int works = 0;
        foreach (MoveWork work in look.works)
            if (work.ours != null)
                foreach (Settlement town in work.towns)
                    if (ClientStates.AddFinishedWork(town, work.ours)) works++;
        int refund = look.Refund;
        if (refund > 0) Pay(refund);
        if (Seen.Wants("radio.rimpacts-client-moved"))
            Seen.Note("radio.rimpacts-client-moved", null, faction.Name + " (" + faction.def.defName + ")", null, new[]
            {
                new KeyValuePair<string, double>("towns", look.towns.Count), new KeyValuePair<string, double>("works", works),
                new KeyValuePair<string, double>("refund", refund), new KeyValuePair<string, double>("loyalty", client.loyalty),
            });
        return new ClientMoved(client, works, refund);
    }

    /// <summary>Silver to the colony's home with the most colonists, by drop pod at its trade spot.</summary>
    static void Pay(int silver)
    {
        if (Find.Maps.Where(static m => m.IsPlayerHome).OrderByDescending(static m => m.mapPawns.FreeColonistsCount).FirstOrDefault() is not { } map) return;
        var stacks = new List<Thing>();
        for (int left = silver; left > 0;)
        {
            Thing stack = ThingMaker.MakeThing(ThingDefOf.Silver);
            stack.stackCount = System.Math.Min(left, ThingDefOf.Silver.stackLimit);
            left -= stack.stackCount;
            stacks.Add(stack);
        }
        DropPodUtility.DropThingsNear(DropCellFinder.TradeDropSpot(map), map, stacks, canRoofPunch: false, forbid: false);
    }

    /// <summary>What has no form of ours (MV6): RimPacts' mercenary factions, and its health conditions on people, by kind.</summary>
    static void ReadLosses(MoveLook look)
    {
        if (Pack is not { } pack)
        {
            look.Problems.Add("RimPacts' own mod");
            return;
        }
        List<Pawn> everyone = PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
            if (faction != look.client && faction.def.modContentPack == pack && !faction.defeated)
                look.mercenaries.Add((faction, everyone.Count(p => p.Faction == faction && !p.Dead)));
        var marks = new Dictionary<HediffDef, int>();
        foreach (Pawn pawn in everyone)
        {
            if (pawn.health?.hediffSet?.hediffs is not { } hediffs) continue;
            foreach (Hediff hediff in hediffs)
                if (hediff.def.modContentPack == pack) marks[hediff.def] = marks.TryGetValue(hediff.def, out int n) ? n + 1 : 1;
        }
        look.marks = marks.OrderByDescending(static m => m.Value).Select(static m => (m.Key, m.Value)).ToList();
    }
}

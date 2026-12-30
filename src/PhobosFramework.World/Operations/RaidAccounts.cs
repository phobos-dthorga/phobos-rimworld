using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Operations;

/// <summary>How a raid with an account ended (FA82). Saved by name: never rename one.</summary>
public enum PhobosRaidEnd
{
    /// <summary>Still under way, or not yet known.</summary>
    UnderWay,
    /// <summary>Its people were beaten off: none left on the map, some lost in the fighting.</summary>
    BeatenOff,
    /// <summary>Its people left with none lost.</summary>
    Left,
    /// <summary>It ended some other way (the map was left), or the account lost sight of it.</summary>
    Unknown,
}

/// <summary>
/// A short account of one raid from a town (Framework 0.701.0; FA82 in docs/development/faction-attacks.md, its first half): who sent it, from which
/// town, why (its reason's defName and the words its letter gave), when it came and how it ended. The words are kept as the letter said them, as the
/// game keeps its letters. Room is kept from the first for what later slices fill, empty until then: the plan it was (slice 3), its stages with their
/// dates, and its commander (generation 2). Saved.
/// </summary>
public sealed class PhobosRaidAccount : IExposable
{
    public Faction? faction;
    /// <summary>The town's world-object ID, and its name when the raid came (the town may be gone since).</summary>
    public int town = -1;
    public string townName = "";
    /// <summary>The reason's defName, empty for no cause known.</summary>
    public string reason = "";
    /// <summary>The cause as the letter said it, after "for"; empty for no cause known.</summary>
    public string cause = "";
    public int begun = -1, ended = -1;
    public PhobosRaidEnd end = PhobosRaidEnd.UnderWay;
    /// <summary>The unique ID of the map it came to, and the load IDs of its groups of people still on it.</summary>
    public int map = -1;
    public List<int> lords = new();
    /// <summary>The plan it was (slice 3, Framework 0.710.0); -1 for none.</summary>
    public int plan = -1;
    /// <summary>The plan's stages, by name, each with its tick (Framework 0.710.0); empty for a raid that was no plan.</summary>
    public List<string> stages = new();
    public List<int> stageTicks = new();
    /// <summary>Generation 2's commander, by name. Empty for now.</summary>
    public string commander = "";
    /// <summary>What the colony knows they knew of it when the raid came (Framework 0.709.0, FA82): each in words as of that day, the way's defName
    /// and when they learned it, side by side, the newest first.</summary>
    public List<string> knewWhat = new();
    public List<string> knewWays = new();
    public List<int> knewSince = new();

    public bool Over => ended >= 0;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref town, "town", -1);
        Scribe_Values.Look(ref townName, "townName", "");
        Scribe_Values.Look(ref reason, "reason", "");
        Scribe_Values.Look(ref cause, "cause", "");
        Scribe_Values.Look(ref begun, "begun", -1);
        Scribe_Values.Look(ref ended, "ended", -1);
        Scribe_Values.Look(ref end, "end", PhobosRaidEnd.UnderWay);
        Scribe_Values.Look(ref map, "map", -1);
        Scribe_Collections.Look(ref lords, "lords", LookMode.Value);
        Scribe_Values.Look(ref plan, "plan", -1);
        Scribe_Collections.Look(ref stages, "stages", LookMode.Value);
        Scribe_Collections.Look(ref stageTicks, "stageTicks", LookMode.Value);
        Scribe_Values.Look(ref commander, "commander", "");
        Scribe_Collections.Look(ref knewWhat, "PhobosKnewWhat", LookMode.Value);
        Scribe_Collections.Look(ref knewWays, "PhobosKnewWays", LookMode.Value);
        Scribe_Collections.Look(ref knewSince, "PhobosKnewSince", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            lords ??= new List<int>();
            stages ??= new List<string>();
            stageTicks ??= new List<int>();
            knewWhat ??= new List<string>();
            knewWays ??= new List<string>();
            knewSince ??= new List<int>();
            townName ??= "";
            reason ??= "";
            cause ??= "";
            commander ??= "";
        }
    }
}

/// <summary>
/// The operations' store (Framework 0.701.0): today the raids' short accounts (FA82), a few kept for each faction, the oldest dropped. Slice 3's ledger
/// of plans grows here, so nothing moves later. Saved; a save from before starts empty.
/// </summary>
public sealed class GameComponent_PhobosOperations : GameComponent
{
    /// <summary>How many accounts are kept for each faction [A]: the oldest beyond this is dropped.</summary>
    public const int AccountsPerFaction = 5;

    List<PhobosRaidAccount> accounts = new();
    /// <summary>The plans of attack (Framework 0.710.0, FA2), afoot and lately ended, and the number the next plan takes.</summary>
    List<PhobosAttackPlan> plans = new();
    int nextPlan = 1;
    /// <summary>The towns' kept motor pools (Framework 0.799.0, FA37), one for each town anything has asked about.</summary>
    List<PhobosMotorPool> pools = new();
    /// <summary>Plans dropped as the save loaded, their faction gone, whose facts the next day's pass forgets (D7). Not saved: filled by the load.</summary>
    readonly List<PhobosAttackPlan> droppedAtLoad = new();

    // The component of the game in play, kept so a pane drawn each frame does not look it up on every call (the fault-read of 16 Dec 2026,
    // D9), as GameComponent_PhobosWars.Current does. Not saved: the constructor sets it for each game.
    static GameComponent_PhobosOperations? instance;
    readonly Game? game;

    public GameComponent_PhobosOperations(Game game)
    {
        this.game = game;
        instance = this;
    }

    /// <summary>The plans kept, the oldest first.</summary>
    public IReadOnlyList<PhobosAttackPlan> Plans => plans;

    internal int AfootBy(Faction faction)
    {
        int count = 0;
        foreach (PhobosAttackPlan plan in plans)
            if (plan.Afoot && plan.faction == faction) count++;
        return count;
    }

    internal void AddPlan(PhobosAttackPlan plan)
    {
        plan.id = nextPlan++;
        plans.Add(plan);
    }

    /// <summary>Drops plans of factions gone, and ended plans beyond <paramref name="endedPerFaction"/> for each faction, the oldest first.</summary>
    internal void Prune(int endedPerFaction)
    {
        foreach (PhobosAttackPlan gone in droppedAtLoad) PlanKnowledge.Dropped(gone);
        droppedAtLoad.Clear();
        plans.RemoveAll(static each =>
        {
            if (each.faction != null) return false;
            PlanKnowledge.Dropped(each);
            return true;
        });
        for (int i = plans.Count - 1; i >= 0; i--)
        {
            PhobosAttackPlan plan = plans[i];
            if (plan.Afoot) continue;
            int newer = 0;
            for (int j = i + 1; j < plans.Count; j++)
                if (!plans[j].Afoot && plans[j].faction == plan.faction) newer++;
            if (newer < endedPerFaction) continue;
            plans.RemoveAt(i);
            // Framework 0.714.0: what the colony knew of it goes with it.
            PlanKnowledge.Dropped(plan);
        }
    }

    /// <summary>The motor pools kept (Framework 0.799.0).</summary>
    public IReadOnlyList<PhobosMotorPool> Pools => pools;

    internal PhobosMotorPool? PoolOf(int town)
    {
        foreach (PhobosMotorPool pool in pools)
            if (pool.town == town) return pool;
        return null;
    }

    internal PhobosMotorPool AddPool(PhobosMotorPool pool)
    {
        pools.Add(pool);
        return pool;
    }

    internal void DropPools(System.Predicate<PhobosMotorPool> gone) => pools.RemoveAll(gone);

    /// <summary>The plans' day pass (Framework 0.710.0): one tick a day, a date compared on every other. Since 0.799.0 it drops the pools of towns gone too.</summary>
    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != AttackPlans.PassOffset) return;
        AttackPlans.Pass(this);
        MotorPools.Prune(this);
    }

    public static GameComponent_PhobosOperations? Current
    {
        get
        {
            Game? now = Verse.Current.Game;
            if (now == null) return null;
            if (instance?.game != now) instance = now.GetComponent<GameComponent_PhobosOperations>();
            return instance;
        }
    }

    /// <summary>The accounts kept, the oldest first.</summary>
    public IReadOnlyList<PhobosRaidAccount> Accounts => accounts;

    internal void Add(PhobosRaidAccount account)
    {
        accounts.Add(account);
        accounts.RemoveAll(static each => each.faction == null);
        int over = accounts.Count(each => each.faction == account.faction) - AccountsPerFaction;
        for (int i = 0; over > 0 && i < accounts.Count; i++)
            if (accounts[i].faction == account.faction)
            {
                accounts.RemoveAt(i--);
                over--;
            }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref accounts, "PhobosOperations_Accounts", LookMode.Deep);
        Scribe_Collections.Look(ref plans, "PhobosOperations_Plans", LookMode.Deep);
        Scribe_Values.Look(ref nextPlan, "PhobosOperations_NextPlan", 1);
        Scribe_Collections.Look(ref pools, "PhobosOperations_MotorPools", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pools ??= new List<PhobosMotorPool>();
            pools.RemoveAll(static each => each == null);
            accounts ??= new List<PhobosRaidAccount>();
            accounts.RemoveAll(static each => each?.faction == null);
            plans ??= new List<PhobosAttackPlan>();
            // A plan whose faction is gone is dropped; what the colony knew of it is forgotten at the first day's pass, once the knowledge kit
            // has loaded too (the fault-read of 16 Dec 2026, D7).
            plans.RemoveAll(each =>
            {
                if (each == null) return true;
                if (each.faction != null) return false;
                droppedAtLoad.Add(each);
                return true;
            });
        }
    }
}

/// <summary>
/// The raid letter's cause, and the short account it opens (Framework 0.701.0; FA10, FA20, FA82, FA83). A raid from an enemy with a town says why it
/// came: "They come for Crockett.", or "No cause we know of." A raid of a faction that lives by raiding, or one with no town, keeps its letter as it
/// was. The cause is read when the letter is written, from stores that are saved, so a raid one of our mods held back and let go after a save and load
/// names the cause the world holds when it comes.
/// <para>It only names a cause: nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule).</para>
/// <para>Cost: once per raid letter, the reasons' look (<see cref="AttackReasons"/>); once per group of people made or ended on a map, a look along
/// the few accounts still under way. Nothing per tick.</para>
/// </summary>
public static class RaidAccounts
{
    /// <summary>The letter's line saying why the raid came, after the line naming its town; null when the letter stays as it was. Opens its account.</summary>
    public static string? LetterLine(IncidentParms? parms, Settlement home)
    {
        if (parms?.faction is not { } faction || parms.target is not Map map) return null;
        bool raiders = AttackReasons.LivesByRaiding(faction);
        if (!raiders && !AttackReasons.MayHoldCause(faction)) return null;
        AttackCause? cause = AttackReasons.CauseOf(faction, home);
        // Framework 0.709.0 (FA16): a faction that lives by raiding says why only when it comes for a prize; otherwise its letter stays as it was.
        if (raiders && cause == null) return null;
        string line = cause != null
            ? "PhobosAttackReason_Letter".Translate(cause.Words.Named("CAUSE")).Resolve()
            : "PhobosAttackReason_LetterNone".Translate().Resolve();
        Open(faction, home, cause, map, AttackPlans.Of(parms));
        string variant = cause?.Reason.defName ?? "none";
        if (Seen.Wants("world.raid-cause-letter", null, variant)) Seen.Note("world.raid-cause-letter", null, faction.Name + ": " + line, variant);
        return line;
    }

    static void Open(Faction faction, Settlement home, AttackCause? cause, Map map, PhobosAttackPlan? plan)
    {
        if (GameComponent_PhobosOperations.Current is not { } store) return;
        var account = new PhobosRaidAccount
        {
            faction = faction, town = home.ID, townName = home.LabelCap, reason = cause?.Reason.defName ?? "", cause = cause?.Words ?? "",
            begun = Find.TickManager.TicksGame, map = map.uniqueID,
        };
        WhatTheyKnew(faction, account);
        // Framework 0.710.0 (FA1, FA82): a raid that was a plan keeps its number and its stages with their ticks.
        if (plan != null)
        {
            account.plan = plan.id;
            account.stages.AddRange(plan.stages);
            account.stageTicks.AddRange(plan.stageTicks);
        }
        store.Add(account);
        if (account.knewWays.Count > 0 && Seen.Wants("world.raid-account-knew", null, account.knewWays[0]))
            Seen.Note("world.raid-account-knew", null, faction.Name + ": " + KnewWords(account), account.knewWays[0]);
    }

    /// <summary>The most an account names of what its faction knew of the colony [A]: the newest first.</summary>
    public const int KnewAtMost = 4;

    static readonly List<PhobosKnownFact> knew = new();

    /// <summary>
    /// What the colony knows this faction knew of it when the raid came (Framework 0.709.0; FA82's "what the colony saw and when", FA26): from the
    /// knowledge kit, only facts learned by a way the colony is told of (<see cref="PhobosWayOfLearningDef.colonyTold"/>), the newest first, at
    /// most <see cref="KnewAtMost"/>. Kept as the words of that day, as the letter's are.
    /// </summary>
    static void WhatTheyKnew(Faction faction, PhobosRaidAccount account)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return;
        knew.Clear();
        foreach (PhobosKnownFact fact in kit.KnownBy(Known.Of(faction)))
            if (PhobosWayOfLearningDef.Named(fact.way) is { colonyTold: true }) knew.Add(fact);
        knew.Sort(static (a, b) => b.learned.CompareTo(a.learned));
        for (int i = 0; i < knew.Count && account.knewWays.Count < KnewAtMost; i++)
        {
            if (SubjectWords(knew[i]) is not { } words) continue;
            account.knewWhat.Add(words);
            account.knewWays.Add(knew[i].way);
            account.knewSince.Add(knew[i].learned);
        }
        knew.Clear();
    }

    /// <summary>One of the colony's buildings by its thing's number, in words; null for one that is gone, and for 0.</summary>
    static string? BuildingWords(int id)
    {
        if (id == 0) return null;
        foreach (Map map in Find.Maps)
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
                if (building.thingIDNumber == id) return building.LabelCap;
        return null;
    }

    /// <summary>A fact's subject in words, while it is in the game: a home by its name, a thing of the colony's by its label; null otherwise.</summary>
    static string? SubjectWords(KnownFact fact)
    {
        switch (fact.subjectKind)
        {
            case SubjectKind.Map:
                // A works made out by its smoke is named; one seen only from far is the home it runs at (Framework 0.1021.0).
                return BuildingWords(Buildings.SeenPlumes.WorksSeen(fact)) ?? Known.MapOf(fact.subject)?.Parent?.LabelCap;
            case SubjectKind.Thing:
                if (BuildingWords(fact.subject) is { } built) return built;
                // A hull whose last stages are worked round it is a vehicle, not a building (Framework 0.937.0).
                foreach (Map map in Find.Maps)
                    foreach ((Buildings.IPhobosNoticedWork work, _) in Buildings.NoticedWorks.On(map))
                        if (work.Building.thingIDNumber == fact.subject) return work.Building.LabelCap;
                return null;
            default:
                return null;
        }
    }

    /// <summary>What the account says they knew, in words: "Crockett (carried home by its raiders), the jammer (fixed by its signal)"; empty for none.</summary>
    public static string KnewWords(PhobosRaidAccount account)
    {
        var parts = new List<string>();
        for (int i = 0; i < account.knewWhat.Count && i < account.knewWays.Count; i++)
        {
            string how = PhobosWayOfLearningDef.Named(account.knewWays[i])?.label ?? "";
            parts.Add(how.Length > 0 ? "PhobosRaidAccount_KnewOne".Translate(account.knewWhat[i].Named("WHAT"), how.Named("HOW")).Resolve() : account.knewWhat[i]);
        }
        return string.Join(", ", parts);
    }

    /// <summary>A group sent to attack was made on a map: it joins the account its raid opened this tick, if any.</summary>
    internal static void LordMade(Lord lord, Map map)
    {
        if (GameComponent_PhobosOperations.Current is not { } store) return;
        int now = Find.TickManager.TicksGame;
        for (int i = store.Accounts.Count - 1; i >= 0; i--)
        {
            PhobosRaidAccount account = store.Accounts[i];
            if (account.begun != now) break;
            if (account.faction != lord.faction || account.map != map.uniqueID || account.lords.Contains(lord.loadID)) continue;
            account.lords.Add(lord.loadID);
            return;
        }
    }

    /// <summary>A group ended on a map: its account notes how, and once none of its groups is left, the raid is over.</summary>
    internal static void LordEnded(Lord lord, Map map)
    {
        if (GameComponent_PhobosOperations.Current is not { } store) return;
        foreach (PhobosRaidAccount account in store.Accounts)
        {
            if (account.Over || !account.lords.Remove(lord.loadID)) continue;
            PhobosRaidEnd how = lord.ownedPawns.Count > 0 ? PhobosRaidEnd.Unknown : lord.numPawnsLostViolently > 0 ? PhobosRaidEnd.BeatenOff : PhobosRaidEnd.Left;
            if (how == PhobosRaidEnd.BeatenOff || account.end == PhobosRaidEnd.UnderWay || account.end == PhobosRaidEnd.Unknown && how == PhobosRaidEnd.Left)
                account.end = how;
            if (account.lords.Count > 0) return;
            account.ended = Find.TickManager.TicksGame;
            if (Seen.Wants("world.raid-account-ended", null, account.end.ToString()))
                Seen.Note("world.raid-account-ended", null, account.townName + ": " + account.end, account.end.ToString());
            return;
        }
    }

    /// <summary>The newest account of a raid from this town, or null.</summary>
    public static PhobosRaidAccount? LatestFrom(Settlement town)
    {
        if (GameComponent_PhobosOperations.Current is not { } store) return null;
        for (int i = store.Accounts.Count - 1; i >= 0; i--)
            if (store.Accounts[i].town == town.ID) return store.Accounts[i];
        return null;
    }

    /// <summary>How a raid ended, in words: still under way while one of its groups is on a map; not known once none is and it was never closed.</summary>
    public static string EndWords(PhobosRaidAccount account)
    {
        PhobosRaidEnd end = account.Over ? account.end : StillThere(account) ? PhobosRaidEnd.UnderWay : PhobosRaidEnd.Unknown;
        return (end switch
        {
            PhobosRaidEnd.UnderWay => "PhobosRaidAccount_UnderWay".Translate(),
            PhobosRaidEnd.BeatenOff => "PhobosRaidAccount_BeatenOff".Translate(),
            PhobosRaidEnd.Left => "PhobosRaidAccount_Left".Translate(),
            _ => "PhobosRaidAccount_Unknown".Translate(),
        }).Resolve();
    }

    static bool StillThere(PhobosRaidAccount account)
    {
        if (account.lords.Count == 0) return false;
        foreach (Map map in Find.Maps)
        {
            if (map.uniqueID != account.map) continue;
            foreach (Lord lord in map.lordManager.lords)
                if (account.lords.Contains(lord.loadID)) return true;
        }
        return false;
    }

    /// <summary>The town's line on its pane: its last raid on the colony, when, why and how it ended (FA82). Empty with none.</summary>
    public static string PaneLine(Settlement town) => LatestFrom(town) is { } account ? Line(account, town.Tile) : "";

    /// <summary>The accounts of a faction's raids on the colony, the newest first (Framework 0.714.0, for the colony's wars window: card
    /// fa-raid-accounts-window).</summary>
    public static List<PhobosRaidAccount> Of(Faction faction)
    {
        var found = new List<PhobosRaidAccount>();
        if (GameComponent_PhobosOperations.Current is not { } store) return found;
        for (int i = store.Accounts.Count - 1; i >= 0; i--)
            if (store.Accounts[i].faction == faction) found.Add(store.Accounts[i]);
        return found;
    }

    /// <summary>One raid's account in words: when, why and how it ended, since when it was planned, and what they knew. Dates are told at
    /// <paramref name="tile"/>'s longitude.</summary>
    public static string Line(PhobosRaidAccount account, PlanetTile tile)
    {
        string day = GenDate.DateFullStringAt(GenDate.TickGameToAbs(account.begun), Find.WorldGrid.LongLatOf(tile));
        string line = account.cause.Length > 0
            ? "PhobosRaidAccount_Pane".Translate(day.Named("DATE"), account.cause.Named("CAUSE"), EndWords(account).Named("END")).Resolve()
            : "PhobosRaidAccount_PaneNoCause".Translate(day.Named("DATE"), EndWords(account).Named("END")).Resolve();
        if (account.stageTicks.Count > 0)
            line += " " + "PhobosRaidAccount_Planned".Translate(GenDate.DateFullStringAt(GenDate.TickGameToAbs(account.stageTicks[0]), Find.WorldGrid.LongLatOf(tile)).Named("DATE")).Resolve();
        string knewWords = KnewWords(account);
        return knewWords.Length > 0 ? line + " " + "PhobosRaidAccount_Knew".Translate(knewWords.Named("WHAT")).Resolve() : line;
    }
}

public class WorldObjectCompProperties_PhobosRaidAccounts : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosRaidAccounts() => compClass = typeof(WorldObjectComp_PhobosRaidAccounts);
}

/// <summary>A town's line on its pane naming its last raid on the colony (Framework 0.701.0, FA82). Saves nothing and does nothing each tick.</summary>
public class WorldObjectComp_PhobosRaidAccounts : WorldObjectComp
{
    public override string CompInspectStringExtra() => parent is Settlement { Faction.IsPlayer: false } town ? RaidAccounts.PaneLine(town) : "";

    /// <summary>The town's map was made (Framework 0.714.0): the colony's people have come to it, which for a hostile town is an attack (FA29, FA36).</summary>
    public override void PostMapGenerate()
    {
        if (parent is Settlement { Faction.IsPlayer: false } town) AttackPlans.TownAttacked(town);
    }
}

/// <summary>Puts the accounts' line on every kind of town. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class RaidAccountsStartup
{
    static RaidAccountsStartup()
    {
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Settlement).IsAssignableFrom(def.worldObjectClass)
                && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosRaidAccounts))
                def.comps.Add(new WorldObjectCompProperties_PhobosRaidAccounts());
    }
}

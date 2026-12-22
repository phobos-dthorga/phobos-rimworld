using System;
using System.Collections.Generic;
using Phobos.Framework.Defs;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The figures of a town's motor pool (Framework 0.799.0; FA37, FA46 in docs/development/faction-attacks.md, slice fa-s4). One Def; the first loaded
/// wins. Every figure is authored [A], for the replay (FA123) to set: no measurement exists yet.
/// </summary>
public class PhobosMotorPoolsRulesDef : PhobosRulesDef
{
    /// <summary>Days for one lost vehicle to come back to its town (repaired or bought), one at a time.</summary>
    public float replaceDays = 15f;
    /// <summary>A town keeps one raider aircraft for each this many of its people.</summary>
    public int peoplePerAircraft = 400;
    /// <summary>The most raider aircraft one town keeps: the most one air assault brings.</summary>
    public int mostAircraft = 3;

    /// <summary>Days between a town's trades of one old vehicle for a kind it does not keep (Framework 0.856.0); 0 for never.</summary>
    public float tradeDays = 15f;

    public int ReplaceTicks => replaceDays <= 0f ? 0 : (int)(replaceDays * GenDate.TicksPerDay);
    public int TradeTicks => tradeDays <= 0f ? 0 : (int)(tradeDays * GenDate.TicksPerDay);

    public static PhobosMotorPoolsRulesDef Current => Current<PhobosMotorPoolsRulesDef>();
}

/// <summary>
/// One town's kept motor pool (Framework 0.799.0, FA37): each kind of vehicle it keeps, how many in full and how many at home now, and the tick its
/// clock for the next one to come back started. Made once, the first time anything asks; saved on the operations' store by world-object ID and Def
/// name, so a town or a vehicle Def that is gone leaves nothing to resolve. Every key is pinned by tests/test_attack_plan_save_keys.py.
/// </summary>
public sealed class PhobosMotorPool : IExposable
{
    public int town = -1;
    /// <summary>The vehicles' Def names, and for each how many the town keeps in full and how many are at home.</summary>
    public List<string> defs = new();
    public List<int> full = new();
    public List<int> home = new();
    /// <summary>The tick the clock for the next vehicle back started; -1 with none missing.</summary>
    public int backSince = -1;
    /// <summary>Whether VehicleRaid Framework's part was made (it may be switched on after the pool was first made), and whether the aircraft were.</summary>
    public bool vehicleRaidMade;
    public bool aircraftMade;
    /// <summary>The tick the clock for the next trade started (Framework 0.856.0); -1 until the pool is first read.</summary>
    public int tradeSince = -1;

    public int Missing
    {
        get
        {
            int missing = 0;
            for (int i = 0; i < defs.Count; i++) missing += Math.Max(0, full[i] - home[i]);
            return missing;
        }
    }

    public int AtHome
    {
        get
        {
            int count = 0;
            foreach (int each in home) count += each;
            return count;
        }
    }

    public int Full
    {
        get
        {
            int count = 0;
            foreach (int each in full) count += each;
            return count;
        }
    }

    internal void Add(ThingDef def)
    {
        int at = defs.IndexOf(def.defName);
        if (at < 0)
        {
            defs.Add(def.defName);
            full.Add(1);
            home.Add(1);
            return;
        }
        full[at]++;
        home[at]++;
    }

    /// <summary>A lost vehicle's place is filled (Framework 0.856.0): by the same kind again, or by the one given.</summary>
    internal void Returned(int at, ThingDef? def)
    {
        if (def == null || def.defName == defs[at])
        {
            home[at]++;
            return;
        }
        full[at]--;
        DropIfNone(at);
        Add(def);
    }

    /// <summary>A vehicle at home is given up for another kind (Framework 0.856.0).</summary>
    internal void Traded(int at, ThingDef def)
    {
        full[at]--;
        home[at]--;
        DropIfNone(at);
        Add(def);
    }

    void DropIfNone(int at)
    {
        if (full[at] > 0) return;
        defs.RemoveAt(at);
        full.RemoveAt(at);
        home.RemoveAt(at);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref town, "PhobosPoolTown", -1);
        Scribe_Collections.Look(ref defs, "PhobosPoolDefs", LookMode.Value);
        Scribe_Collections.Look(ref full, "PhobosPoolFull", LookMode.Value);
        Scribe_Collections.Look(ref home, "PhobosPoolHome", LookMode.Value);
        Scribe_Values.Look(ref backSince, "PhobosPoolBackSince", -1);
        Scribe_Values.Look(ref vehicleRaidMade, "PhobosPoolVehicleRaidMade");
        Scribe_Values.Look(ref aircraftMade, "PhobosPoolAircraftMade");
        Scribe_Values.Look(ref tradeSince, "PhobosPoolTradeSince", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            defs ??= new List<string>();
            full ??= new List<int>();
            home ??= new List<int>();
            int count = Math.Min(defs.Count, Math.Min(full.Count, home.Count));
            if (defs.Count > count) defs.RemoveRange(count, defs.Count - count);
            if (full.Count > count) full.RemoveRange(count, full.Count - count);
            if (home.Count > count) home.RemoveRange(count, home.Count - count);
        }
    }
}

/// <summary>
/// A town's motor pool is kept (Framework 0.799.0; FA37 in docs/development/faction-attacks.md, slice fa-s4). Until now a town's vehicles were a seeded
/// guess made afresh at each look (<see cref="TownVehicles"/>, VR11). Now they are made once, the first time anything asks, from the same seeded roll
/// at the town's size (so every town starts with what its card would have shown), and our raider aircraft by its people and its faction's tech
/// (<see cref="AircraftMade"/>, filled by the vehicles' part). They are really lost: a vehicle destroyed or taken from a raid that came from the town
/// (its home, VR13, <see cref="TownVehicles.HomeOf(Pawn)"/>), or one of the town's own on its map. One comes back at a time over the days the rules
/// give (repaired or bought), worked out from the time when the pool is read, never ticked.
/// <para>Framework 0.856.0 (card fa-pool-new-kinds): what comes back is picked from the list as it is today, and now and then a town trades one old
/// vehicle for a kind it does not keep, so a vehicle mod added to a running colony reaches every town in time and one taken out leaves them. What a
/// town may pick fits the room its place leaves in the town's budget (<see cref="MotorPoolRule.Room"/>), so a pool never grows stronger by trading.</para>
/// <para>Behind "A beaten raid weakens the town it came from", which already sizes a town's vehicles by its losses: with it off, the guess is made as before.</para>
/// <para>Cost: when a pool is read, a look along the few pools; when a vehicle of another faction is lost from a group, the same. Once a day, the
/// pools of towns gone are dropped. Nothing per tick.</para>
/// </summary>
public static class MotorPools
{
    /// <summary>The raider aircraft a town of ours keeps, from its people (the vehicles' part fills it: their Defs live there). Null without it.</summary>
    public static Func<Settlement, int, IEnumerable<ThingDef>>? AircraftMade;

    /// <summary>The raider aircraft kinds fit for a town of ours today, each with its weight (Framework 0.856.0; filled as <see cref="AircraftMade"/> is).</summary>
    public static Func<Settlement, IEnumerable<KeyValuePair<ThingDef, float>>>? AircraftKinds;

    /// <summary>Whether pools are kept: the setting that sizes a town's vehicles by its losses.</summary>
    public static bool On => FrameworkMod.Settings.beatenRaidsWeaken;

    /// <summary>The town's pool, made now if it has none; null with the setting off, for the player's town, or before a game.</summary>
    public static PhobosMotorPool? Of(Settlement? town)
    {
        if (!On || town is not { Destroyed: false, Faction: { IsPlayer: false } } || GameComponent_PhobosOperations.Current is not { } store) return null;
        PhobosMotorPool? pool = store.PoolOf(town.ID);
        bool made = pool == null;
        pool ??= store.AddPool(new PhobosMotorPool { town = town.ID });
        Fill(pool, town, made);
        ComeBack(pool, town);
        TradeIn(pool, town);
        return pool;
    }

    /// <summary>Makes what the pool has not made yet: VehicleRaid's part once it is active, our aircraft once.</summary>
    static void Fill(PhobosMotorPool pool, Settlement town, bool made)
    {
        int before = pool.Full;
        if (!pool.vehicleRaidMade && OptionalMods.IsActive(OptionalMods.VehicleRaid))
        {
            pool.vehicleRaidMade = true;
            if (TownVehicles.FirstRoll(town) is { } defs)
                foreach (ThingDef def in defs) pool.Add(def);
        }
        if (!pool.aircraftMade && AircraftMade != null)
        {
            pool.aircraftMade = true;
            PhobosMotorPoolsRulesDef rules = PhobosMotorPoolsRulesDef.Current;
            int count = MotorPoolRule.Aircraft(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople, rules.peoplePerAircraft, rules.mostAircraft);
            if (count > 0)
                foreach (ThingDef def in AircraftMade(town, count)) pool.Add(def);
        }
        if ((made || pool.Full != before) && Seen.Wants("world.motor-pool-made", null))
            Seen.Note("world.motor-pool-made", null, town.LabelCap + ": " + pool.Full, null, new[] { new KeyValuePair<string, double>("vehicles", pool.Full) });
    }

    /// <summary>Lost vehicles that have come back since, by the time passed: the first kinds short first, each as today's list gives (Framework 0.856.0).</summary>
    static void ComeBack(PhobosMotorPool pool, Settlement town)
    {
        int missing = pool.Missing;
        if (missing == 0)
        {
            pool.backSince = -1;
            return;
        }
        int now = Find.TickManager.TicksGame;
        int every = PhobosMotorPoolsRulesDef.Current.ReplaceTicks;
        if (pool.backSince < 0) pool.backSince = now;
        int back = MotorPoolRule.Back(missing, now - pool.backSince, every);
        if (back <= 0) return;
        for (; back > 0; back--)
        {
            int at = 0;
            while (at < pool.defs.Count && pool.home[at] >= pool.full[at]) at++;
            if (at == pool.defs.Count) break;
            pool.backSince += every;
            string old = pool.defs[at];
            ThingDef? next = Pick(pool, town, at, Gen.HashCombineInt(town.ID, pool.backSince), onlyNew: false);
            pool.Returned(at, next);
            if (next != null && next.defName != old) Changed(town, old, next, "replaced");
        }
        if (pool.Missing == 0) pool.backSince = -1;
        if (Seen.Wants("world.motor-pool-back", null))
            Seen.Note("world.motor-pool-back", null, town.LabelCap + ": " + pool.AtHome + " of " + pool.Full, null,
                new[] { new KeyValuePair<string, double>("home", pool.AtHome) });
    }

    /// <summary>
    /// Now and then a town trades one vehicle at home for a kind it does not keep (Framework 0.856.0): first one whose mod is gone, else one picked with the
    /// town's seed and the day. Worked out from the time passed, like <see cref="ComeBack"/>. It waits while any of its faction's groups is on a map, so a
    /// vehicle out on a raid is still one its town keeps if it is lost there.
    /// </summary>
    static void TradeIn(PhobosMotorPool pool, Settlement town)
    {
        int now = Find.TickManager.TicksGame;
        int every = PhobosMotorPoolsRulesDef.Current.TradeTicks;
        int atHome = pool.AtHome;
        if (pool.tradeSince < 0 || every <= 0 || atHome == 0)
        {
            pool.tradeSince = now;
            return;
        }
        int due = MotorPoolRule.Back(atHome, now - pool.tradeSince, every);
        if (due <= 0 || OnAMap(town.Faction)) return;
        for (; due > 0; due--)
        {
            pool.tradeSince += every;
            int seed = Gen.HashCombineInt(town.ID, pool.tradeSince ^ 15485863);
            int at = GivenUp(pool, seed);
            string old = pool.defs[at];
            if (Pick(pool, town, at, seed, onlyNew: true) is not { } next) continue;
            pool.Traded(at, next);
            Changed(town, old, next, "traded");
        }
        // Long unread: no more trades than it had vehicles, and the time over is not kept for later.
        if (now - pool.tradeSince >= every) pool.tradeSince = now;
    }

    static bool OnAMap(Faction faction)
    {
        foreach (Map map in Find.Maps)
            foreach (Lord lord in map.lordManager.lords)
                if (lord.faction == faction) return true;
        return false;
    }

    /// <summary>The place in the pool of the vehicle to trade: at home, one whose Def is gone first. Asked only with one at home.</summary>
    static int GivenUp(PhobosMotorPool pool, int seed)
    {
        for (int i = 0; i < pool.defs.Count; i++)
            if (pool.home[i] > 0 && DefDatabase<ThingDef>.GetNamedSilentFail(pool.defs[i]) == null) return i;
        int nth;
        Rand.PushState(seed);
        try { nth = Rand.Range(0, pool.AtHome); }
        finally { Rand.PopState(); }
        int at = 0;
        while (nth >= pool.home[at]) nth -= pool.home[at++];
        return at;
    }

    /// <summary>
    /// The kind to stand in one vehicle's place, from today's lists: one of our raider aircraft for one of ours, else one of VehicleRaid's that fits the town's
    /// budget. Null when there is none to pick, and the old kind stays. <paramref name="onlyNew"/> for only kinds the town does not keep.
    /// </summary>
    static ThingDef? Pick(PhobosMotorPool pool, Settlement town, int at, int seed, bool onlyNew)
    {
        string old = pool.defs[at];
        if (AircraftKinds != null)
        {
            var fit = new List<KeyValuePair<ThingDef, float>>(AircraftKinds(town));
            if (fit.Exists(kind => kind.Key.defName == old))
            {
                if (onlyNew) fit.RemoveAll(kind => pool.defs.Contains(kind.Key.defName));
                if (fit.Count == 0) return null;
                Rand.PushState(seed);
                try { return fit.RandomElementByWeight(static kind => kind.Value).Key; }
                finally { Rand.PopState(); }
            }
        }
        var others = new List<string>();
        for (int i = 0; i < pool.defs.Count; i++)
            for (int n = i == at ? 1 : 0; n < pool.full[i]; n++) others.Add(pool.defs[i]);
        return TownVehicles.PickOne(town, others, old, seed, onlyNew);
    }

    static void Changed(Settlement town, string old, ThingDef next, string how)
    {
        if (Seen.Wants("world.motor-pool-changed", null, how))
            Seen.Note("world.motor-pool-changed", null, town.LabelCap + ": " + (DefDatabase<ThingDef>.GetNamedSilentFail(old)?.LabelCap.ToString() ?? old) + " for " + next.LabelCap, how);
    }

    /// <summary>The vehicles at home, one Def for each vehicle, in the pool's order. Empty with no pool.</summary>
    public static List<ThingDef> AtHome(Settlement town)
    {
        var defs = new List<ThingDef>();
        if (Of(town) is not { } pool) return defs;
        for (int i = 0; i < pool.defs.Count; i++)
        {
            if (DefDatabase<ThingDef>.GetNamedSilentFail(pool.defs[i]) is not { } def) continue;
            for (int n = 0; n < pool.home[i]; n++) defs.Add(def);
        }
        return defs;
    }

    /// <summary>How many of this kind the town has at home now; 0 with no pool or none of it.</summary>
    public static int AtHome(Settlement town, ThingDef def)
    {
        if (Of(town) is not { } pool) return 0;
        int at = pool.defs.IndexOf(def.defName);
        return at < 0 ? 0 : pool.home[at];
    }

    /// <summary>
    /// One of the town's vehicles is really lost: destroyed or taken. False when the town keeps none of that kind at home (an animal, a vehicle it never
    /// had), and nothing changes. The clock for one to come back starts now if none was missing.
    /// </summary>
    /// <param name="how">The seen-in-play note's case: "aircraft" for a raider aircraft of its pool (FA46), null for a vehicle that left its group.</param>
    public static bool Lost(Settlement town, ThingDef def, string? how = null)
    {
        if (Of(town) is not { } pool) return false;
        int at = pool.defs.IndexOf(def.defName);
        if (at < 0 || pool.home[at] <= 0) return false;
        if (pool.Missing == 0) pool.backSince = Find.TickManager.TicksGame;
        pool.home[at]--;
        if (Seen.Wants("world.motor-pool-lost", null, how))
            Seen.Note("world.motor-pool-lost", null, town.LabelCap + ": " + def.LabelCap + ", " + pool.AtHome + " of " + pool.Full + " left", how,
                new[] { new KeyValuePair<string, double>("home", pool.AtHome), new KeyValuePair<string, double>("full", pool.Full) });
        return true;
    }

    /// <summary>
    /// A vehicle left a group of another faction (from <see cref="TownLosses.Left"/>): destroyed or taken, it is lost from its town's pool. Its town is
    /// the home of the raid it came with (a VehicleRaid raid vehicle), else the town whose own map the group is on. The group's faction is asked, as a
    /// vehicle taken is the taker's by now.
    /// </summary>
    internal static void LeftGroup(Pawn pawn, PawnLostCondition how, Lord? group)
    {
        if (!On || how is not (PawnLostCondition.Killed or PawnLostCondition.ChangedFaction) || pawn == null || pawn.RaceProps.Humanlike
            || group?.faction is not { IsPlayer: false } faction) return;
        Settlement? town = TownVehicles.HomeOf(pawn, group, faction);
        if (town == null && group.Map?.Parent is Settlement { Destroyed: false } own && own.Faction == faction) town = own;
        if (town != null) Lost(town, pawn.def);
    }

    /// <summary>Once a day: the pools of towns gone are dropped.</summary>
    internal static void Prune(GameComponent_PhobosOperations store)
    {
        if (store.Pools.Count == 0) return;
        var standing = new HashSet<int>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (!town.Destroyed) standing.Add(town.ID);
        store.DropPools(pool => !standing.Contains(pool.town));
    }
}

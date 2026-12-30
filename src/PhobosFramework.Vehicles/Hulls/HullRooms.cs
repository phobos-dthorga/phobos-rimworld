using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Insides;
using Phobos.Framework.Machines;
using Phobos.Framework.Interface;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

// Framework 0.782.0 (docs/development/strategic-submarine-hull.md, Part B: "Her rooms", SB17 to SB20, and "The five budgets", SB15): a vehicle whose
// inside is drawn as hull plans. Each plan is a room that closes (docs/development/rooms-that-close.md): a pocket map hanging from the vehicle's own
// map, made when the first person goes aboard it and closed into its ledger once nobody is in it, everything kept. Hatches join the rooms and lead
// out beside the vehicle. The budgets are worked out by a census at a long look, never each tick. Nothing here names a submarine: D'thorga
// Submarines' measuring hull is the first to carry it.

/// <summary>One of a vehicle's rooms: its saved key (never rename it), what players call it, and the plan it is laid out from.</summary>
public class HullRoomSpec
{
    public string key = "";
    public string label = "";
    public PhobosHullPlanDef? plan;
}

/// <summary>A vehicle's rooms laid out from hull plans, and her figures for the five budgets, on its Def. Every figure is authored [A].</summary>
public class CompProperties_PhobosHullRooms : CompProperties
{
    /// <summary>Her rooms; the first is the one boarded from outside, by its hatch that leads <see cref="HullPlanRule.Outside"/>.</summary>
    public List<HullRoomSpec> rooms = new();
    /// <summary>What her ballast tanks can lift beyond her own structure, kg [A].</summary>
    public float liftKg = 100_000f;
    /// <summary>How far her trim tanks can level her bow against stern, as kg times cells from her middle [A].</summary>
    public float trimReachKgCells = 400_000f;
    /// <summary>How far they can level her port against starboard, as kg times cells [A].</summary>
    public float listReachKgCells = 60_000f;
    /// <summary>What her sea-water exchangers take away in cold water, W [A].</summary>
    public float coolingWatts = 60_000f;
    /// <summary>What her motors draw at her best speed, in the game's watts [A] (Framework 0.837.0, SH22): by the cube of speed below it. Read only once a
    /// battery is aboard; a hull with none keeps its endurance stat.</summary>
    public float propulsionWatts = 12_000f;
    /// <summary>How many people her own air serves with no machine running (her hull's volume, for a while) [A].</summary>
    public float airServesPeople = 4f;
    /// <summary>How much her hull quietens the machines inside her, dB [A].</summary>
    public float hullQuietDecibels = 40f;

    public CompProperties_PhobosHullRooms() => compClass = typeof(CompPhobosHullRooms);

    public HullBudgetFigures Figures => new(liftKg, trimReachKgCells, listReachKgCells, coolingWatts, airServesPeople, hullQuietDecibels);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (rooms.Count == 0) yield return "a hull with no rooms";
        var keys = new HashSet<string>();
        foreach (HullRoomSpec room in rooms)
        {
            if (room.key.NullOrEmpty()) yield return "a hull room with no key";
            else if (!keys.Add(room.key)) yield return $"hull room {room.key} is named twice";
            if (room.plan == null) yield return $"hull room {room.key} has no plan";
        }
        if (rooms.Count > 0 && rooms[0].plan is { } first && first.Hatch(HullPlanRule.Outside) == null) yield return $"hull room {rooms[0].key}, boarded from outside, has no hatch out";
        foreach (HullRoomSpec room in rooms)
        {
            if (room.plan == null) continue;
            foreach (HullHatchSpec hatch in room.plan.hatches)
                if (hatch.key != HullPlanRule.Outside && !keys.Contains(hatch.key)) yield return $"hull room {room.key}'s hatch leads to {hatch.key}, which is no room of hers";
        }
    }
}

/// <summary>
/// A vehicle's rooms: which are open as maps now (saved), the ledgers of the rest (the core's game component), and the budgets' last census
/// (worked out again, never saved). Everything it does to a room goes through <see cref="HullRooms"/>.
/// </summary>
public class CompPhobosHullRooms : ThingComp, IPhobosRoomHost, IPhobosHullHost
{
    /// <summary>The rooms open now, by key.</summary>
    Dictionary<string, Map> open = new();
    /// <summary>Kept open with nobody in them, by the player's order (to fit her out from a distance costs the maps' ticks).</summary>
    public bool keepOpen;
    /// <summary>
    /// The faction whose yard built her, and its grade in decibels of quiet against her class (Framework 0.804.0; the owner's answer to card
    /// sh-sister-differs, "By the faction that sails her"): set when another faction's vessel is made (<see cref="WorldComponent_PhobosFactionVessels"/>),
    /// and kept when she changes hands. Null and 0 for a hull built by the player, whose figures are her class's.
    /// </summary>
    public Faction? builtBy;
    public float yardQuietDecibels;
    /// <summary>Whether her long overhaul has changed her sound since whoever built her knew it (Framework 0.997.0; SO19 in docs/development/strategic-submarine-order.md). Saved.</summary>
    public bool soundChanged;

    /// <summary>
    /// Who knows her sound, or null (SO19): the faction that built her, while she sails for somebody else and her sound is as they made it. Her long overhaul changes it
    /// for good; whatever quietens her machines (rafted machinery) changes it for as long as it is fitted. A hull of its owner's own yard is known to nobody by its sound.
    /// </summary>
    public Faction? KnowsHerSound =>
        builtBy is { defeated: false } maker && maker != Vehicle.Faction && !soundChanged && Vehicle.GetStatValue(HullRoomDefOf.Phobos_HullQuiet) <= 0f ? maker : null;

    /// <summary>The generators she stopped for want of air (SB24), by thing ID, so she starts only those again and a crew's own switch stands. Saved.</summary>
    public HashSet<string> stoppedForAir = new();
    /// <summary>The loud machines she holds off for quiet (SF7, Framework 0.906.0), by thing ID, so lifting the order starts only those. Saved.</summary>
    public HashSet<string> stoppedForQuiet = new();
    /// <summary>The generators that run on through the order because the batteries on their net are low. Saved, so a load moves no switch.</summary>
    public HashSet<string> quietRunsOn = new();
    /// <summary>The loud machines whose switch is the crew's own for this order: off before it, or switched on by hand during it. Saved.</summary>
    public HashSet<string> quietCrewsOwn = new();
    /// <summary>Whether all her batteries together are too low to be quiet on. Saved.</summary>
    public bool quietLow;
    /// <summary>What the order did at her last look, for her window. Not saved: the next look counts again.</summary>
    internal QuietCount quietCount;
    /// <summary>The player has been told that generators run on. Not saved: taken from what runs on after a load.</summary>
    internal bool saidRunsOn;
    /// <summary>Generators in closed rooms her last census heard. Not saved: the next census counts again.</summary>
    internal int closedRunning;
    /// <summary>The hours she could breathe while each closed room was shut, by room key, counted at each census (SP37). Saved.</summary>
    public Dictionary<string, float> breathedShut = new();
    /// <summary>Plant rooms opened again, waiting for their power to be summed once their nets stand (SP37). Saved.</summary>
    public List<PhobosPlantWaking> waking = new();
    /// <summary>
    /// Chemfuel from a tank her Def no longer has, read once from a save made before it went (Framework 0.840.0; the owner's answer to card
    /// sub-her-fuel, "Her tank goes"), to be set down beside her, so nothing the player put in is lost. Saved until it is.
    /// </summary>
    public float tankToReturn;

    /// <summary>Her batteries and plant as her last census counted them (SH22). Derived, not saved.</summary>
    public HullCharge? Charge => charge;
    /// <summary>What she took from the shore at her last look, in watts (Framework 0.935.0). Not saved: the next look counts again.</summary>
    internal double shoreWatts;
    internal HullCharge? charge; // not saved: the next census counts again
    int lastChargeTick = -1; // not saved: the first look after a load draws nothing

    /// <summary>The water her last census weighed, kilograms (SB42): so her spare lift, read between censuses, counts it once. Not saved.</summary>
    public double CensusWaterKg { get; internal set; }

    // Scribe's working lists for the dictionary.
    List<string>? openKeys;
    List<Map>? openMaps;
    List<string>? breathedKeys;
    List<float>? breathedHours;

    [Unsaved] IReadOnlyList<string>? roomKeys;
    [Unsaved] internal HullBudgets? budgets;
    [Unsaved] int looks;

    public CompProperties_PhobosHullRooms Props => (CompProperties_PhobosHullRooms)props;
    public VehiclePawn Vehicle => (VehiclePawn)parent;

    public Thing RoomHost => parent;
    public Thing HullHost => parent;
    public IReadOnlyList<string> RoomKeys => roomKeys ??= Props.rooms.Select(static room => room.key).ToList();
    public ThingOwner GetDirectlyHeldThings() => null!;
    public void GetChildHolders(List<IThingHolder> outChildren) => RoomHosts.AppendRooms(this, outChildren);

    /// <summary>The last census's budgets, or null before the first.</summary>
    public HullBudgets? Budgets => budgets;

    /// <summary>
    /// Her figures as fitted (Framework 0.798.0): her Def's, plus what her upgrades add through the three hull stats, so an upgrade node moves
    /// her lift, cooling or quiet with Vehicle Framework's own <c>StatUpgrade</c>. A stat her Def does not list reads its default, 0.
    /// </summary>
    public HullBudgetFigures Figures
    {
        get
        {
            HullBudgetFigures own = Props.Figures;
            // What her worn systems take from her (Framework 0.935.0, YD17): her air plant, her sea-water circuit and her quiet.
            HullFaults worn = HullFaults.Of(Vehicle);
            return own with
            {
                AirServesPeople = System.Math.Max(0, own.AirServesPeople - worn.AirServesFewer),
                LiftKg = own.LiftKg + Vehicle.GetStatValue(HullRoomDefOf.Phobos_HullLift),
                CoolingWatts = System.Math.Max(0, own.CoolingWatts + Vehicle.GetStatValue(HullRoomDefOf.Phobos_HullCooling) - worn.CoolingLostWatts),
                HullQuietDecibels = own.HullQuietDecibels + Vehicle.GetStatValue(HullRoomDefOf.Phobos_HullQuiet) + yardQuietDecibels - worn.LouderDecibels,
            };
        }
    }

    /// <summary>Her maker's yard and its grade, set once when another faction's vessel is made.</summary>
    public void SetYard(Faction maker, float quietDecibels)
    {
        builtBy = maker;
        yardQuietDecibels = quietDecibels;
    }

    public HullRoomSpec? Spec(string key) => Props.rooms.FirstOrDefault(room => room.key == key);

    /// <summary>A room's map while it is open, else null.</summary>
    public Map? Open(string key) => open.TryGetValue(key, out Map? map) && map is { Disposed: false } ? map : null;

    /// <summary>Every room open now, with its key.</summary>
    public IEnumerable<(string Key, Map Map)> OpenRooms()
    {
        foreach (KeyValuePair<string, Map> pair in open)
            if (pair.Value is { Disposed: false }) yield return (pair.Key, pair.Value);
    }

    /// <summary>The key of the room open as this map, or null.</summary>
    public string? KeyOf(Map map)
    {
        foreach (KeyValuePair<string, Map> pair in open)
            if (pair.Value == map) return pair.Key;
        return null;
    }

    internal void SetOpen(string key, Map? map)
    {
        if (open.TryGetValue(key, out Map? was)) HullMaps.Forget(was);
        if (map == null) open.Remove(key);
        else
        {
            open[key] = map;
            if (Submersibles.CompOf(Vehicle) is { RiggedQuiet: true }) QuietOrders.Set(map, true);
            if (Spec(key)?.plan is { } plan) HullMaps.Note(map, plan);
        }
    }

    public string PlaceLabel(string key) => HullRooms.PlaceLabel(this, key);
    public string? ThroughRefusal(Building_PhobosHullHatch hatch) => HullRooms.ThroughRefusal(this, hatch);
    public bool Through(Pawn pawn, Building_PhobosHullHatch hatch) => HullRooms.Through(this, pawn, hatch);

    /// <summary>Back on a map: her rooms hang from it now. Changes no thing on any map.</summary>
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        foreach ((string _, Map map) in OpenRooms())
            if (map.Parent is PocketMapParent pocket) pocket.sourceMap = parent.Map;
        RoomHosts.Register(this);
    }

    /// <summary>Gone from her map (into a caravan, or the air): an open room has no map beneath it until she is back, as the cabins do.</summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        if (mode != DestroyMode.Vanish) return;
        foreach ((string _, Map room) in OpenRooms())
            if (room.Parent is PocketMapParent pocket && pocket.sourceMap == map) pocket.sourceMap = null;
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        HullRooms.HostGone(this, previousMap, parent.Position);
    }

    /// <summary>Every 250 ticks: empty rooms close; every tenth look, the census.</summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        HullRooms.RareLook(this);
        if (waking.Count > 0) HullReserves.Wake(this);
        if (tankToReturn > 0) HullReserves.ReturnTank(this);
        if (looks++ % HullRooms.LooksPerCensus != 0)
        {
            // Between censuses only while she is rigged for quiet, so her generators are back long before a battery is flat.
            if (Submersibles.CompOf(Vehicle) is { RiggedQuiet: true }) HullPlant.Look(this);
            return;
        }
        budgets = HullRooms.Census(this);
        int now = Find.TickManager.TicksGame;
        double hours = lastChargeTick < 0 ? 0 : (now - lastChargeTick) / (double)GenDate.TicksPerHour;
        lastChargeTick = now;
        charge = HullReserves.Look(this, budgets, hours);
        HullPlant.Look(this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in HullRooms.Gizmos(this)) yield return gizmo;
    }

    public override string CompInspectStringExtra() => HullRooms.Inspect(this);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref open, "PhobosHullRooms_Open", LookMode.Value, LookMode.Reference, ref openKeys, ref openMaps);
        Scribe_Values.Look(ref keepOpen, "PhobosHullRooms_KeepOpen");
        Scribe_References.Look(ref builtBy, "PhobosHullRooms_BuiltBy");
        Scribe_Values.Look(ref yardQuietDecibels, "PhobosHullRooms_YardQuiet");
        Scribe_Values.Look(ref soundChanged, "PhobosHullRooms_SoundChanged");
        Scribe_Collections.Look(ref stoppedForAir, "PhobosHullRooms_StoppedForAir", LookMode.Value);
        Scribe_Collections.Look(ref stoppedForQuiet, "PhobosHullRooms_StoppedForQuiet", LookMode.Value);
        Scribe_Collections.Look(ref quietRunsOn, "PhobosHullRooms_QuietRunsOn", LookMode.Value);
        Scribe_Collections.Look(ref quietCrewsOwn, "PhobosHullRooms_QuietCrewsOwn", LookMode.Value);
        Scribe_Values.Look(ref quietLow, "PhobosHullRooms_QuietLow");
        Scribe_Collections.Look(ref breathedShut, "PhobosHullRooms_BreathedShut", LookMode.Value, LookMode.Value, ref breathedKeys, ref breathedHours);
        Scribe_Collections.Look(ref waking, "PhobosHullRooms_Waking", LookMode.Deep);
        // A tank's fuel saved by Vehicle Framework's own comp, under its key on her node, read only while her Def has no tank any more.
        float oldTank = 0;
        if (Scribe.mode == LoadSaveMode.LoadingVars && parent.GetComp<CompFueledTravel>() == null) Scribe_Values.Look(ref oldTank, "fuel");
        Scribe_Values.Look(ref tankToReturn, "PhobosHullRooms_TankToReturn");
        if (Scribe.mode == LoadSaveMode.LoadingVars) tankToReturn += oldTank;
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        open ??= new Dictionary<string, Map>();
        stoppedForAir ??= new HashSet<string>();
        stoppedForQuiet ??= new HashSet<string>();
        quietRunsOn ??= new HashSet<string>();
        quietCrewsOwn ??= new HashSet<string>();
        saidRunsOn = quietLow || quietRunsOn.Count > 0;
        breathedShut ??= new Dictionary<string, float>();
        waking ??= new List<PhobosPlantWaking>();
        foreach (string key in open.Where(static pair => pair.Value == null).Select(static pair => pair.Key).ToList()) open.Remove(key);
        // The placement rule is told again which maps are hers.
        foreach ((string key, Map map) in OpenRooms())
        {
            if (Spec(key)?.plan is { } plan) HullMaps.Note(map, plan);
            // Rig for quiet is saved on her, not on her rooms' maps.
            if (Submersibles.CompOf(Vehicle) is { RiggedQuiet: true }) QuietOrders.Set(map, true);
        }
        RoomHosts.Register(this);
    }
}

/// <summary>Everything a vehicle's hull rooms do: opening, closing, going through a hatch, the census, the window's lines and the orders.</summary>
public static class HullRooms
{
    /// <summary>The census runs every tenth rare look: every 2500 ticks, an in-game hour [A].</summary>
    public const int LooksPerCensus = 10;

    const string Icons = "Phobos/VehicleSystems/Cabins/";

    public static CompPhobosHullRooms? Of(Thing? thing) => (thing as ThingWithComps)?.GetComp<CompPhobosHullRooms>();

    /// <summary>Whether a vehicle design has hull rooms.</summary>
    public static bool HasRooms(ThingDef def) => def.GetCompProperties<CompProperties_PhobosHullRooms>() != null;

    /// <summary>The room boarded from outside: the first.</summary>
    public static HullRoomSpec? Boarding(CompPhobosHullRooms comp) => comp.Props.rooms.Count > 0 ? comp.Props.rooms[0] : null;

    public static string PlaceLabel(CompPhobosHullRooms comp, string key) =>
        key == HullPlanRule.Outside ? "PhobosHullRooms_Outside".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve()
        : comp.Spec(key) is { } spec ? (spec.label.NullOrEmpty() ? spec.plan?.label ?? key : spec.label) : key;

    // ---- Opening and closing ----

    internal static PhobosRoomLedger? LedgerIfAny(CompPhobosHullRooms comp, string key)
    {
        if (GameComponent_PhobosRooms.Current is not { } rooms) return null;
        string hostId = comp.parent.GetUniqueLoadID();
        foreach (PhobosRoomLedger ledger in rooms.Ledgers)
            if (ledger.hostId == hostId && ledger.roomKey == key) return ledger;
        return null;
    }

    static string PlanKey(HullRoomSpec spec) => RoomLedgerRule.PlanKey(spec.plan?.rows ?? new List<string>());

    /// <summary>Why a room cannot be opened now, or null: she must stand on a map, and its plan must be sound.</summary>
    public static string? OpenRefusal(CompPhobosHullRooms comp, string key)
    {
        NamedArgument name = comp.Vehicle.LabelShort.Named("VEHICLE");
        if (!comp.Vehicle.Spawned) return "PhobosHullRooms_NotHere".Translate(name).Resolve();
        if (comp.Spec(key)?.plan is not { } plan || !plan.Plan.Valid) return "PhobosHullRooms_NoPlan".Translate(name).Resolve();
        return null;
    }

    /// <summary>
    /// A room's map, made now if it is not open: set down from its ledger (bare, then everything as it was) when it opens under the plan it closed
    /// under, else laid out from its plan and its people and free things set down (RL6). Null where it cannot open.
    /// </summary>
    public static Map? Open(CompPhobosHullRooms comp, string key)
    {
        if (comp.Open(key) is { } already) return already;
        if (OpenRefusal(comp, key) != null) return null;
        HullRoomSpec spec = comp.Spec(key)!;
        PhobosHullPlanDef plan = spec.plan!;
        PhobosRoomLedger? closed = LedgerIfAny(comp, key) is { closed: true } held ? held : null;
        bool bare = closed != null && RoomLedgerRule.OpensBare(closed.planKey, PlanKey(spec));
        HullGeneration.Plan = plan;
        HullGeneration.Bare = bare;
        HullGeneration.HatchFitted = hatch => hatch.host = comp.parent;
        try
        {
            Map map = PocketMapUtility.GeneratePocketMap(HullLayout.MapSize(plan), HullDefOf.PhobosHullRoomMap, null, comp.Vehicle.Map);
            comp.SetOpen(key, map);
            if (closed != null)
            {
                try
                {
                    int kept = RoomLedgers.Open(closed, map, bare);
                    // Her own cooling holds her rooms near the sea's figure: what rots is aged as in a cool store [A]; the food budget waits on Part C.
                    float sea = comp.Vehicle.Map.mapTemperature.OutdoorTemp;
                    int rotTicks = Phobos.Framework.Settling.SettleUp.ClosedRotTicks(closed, sea);
                    Phobos.Framework.Settling.SettleUp.Spoil(map.listerThings.AllThings.ToList(), rotTicks);
                    HullReserves.Opened(comp, key, map, closed.closedAt);
                    if (Seen.Wants("vehicles.hull-room-opened", comp.Vehicle, bare ? "same-plan" : "new-plan"))
                        Seen.Note("vehicles.hull-room-opened", comp.Vehicle, $"{key}: {kept} still held", bare ? "same-plan" : "new-plan");
                }
                catch (Exception error)
                {
                    VehicleSystemsMod.Logger.Error($"{key} of {comp.Vehicle.LabelShort} did not open cleanly", error);
                    if (closed.closed)
                    {
                        comp.SetOpen(key, null);
                        InsidePassage.CloseMap(map);
                        return null;
                    }
                }
            }
            // Hatches set down from a ledger keep their host by reference; one laid out afresh learned it as it stood.
            foreach (Building_PhobosHullHatch hatch in Hatches(map)) hatch.host ??= comp.parent;
            if (closed == null && Seen.Wants("vehicles.hull-room-laid", comp.Vehicle, key))
                Seen.Note("vehicles.hull-room-laid", comp.Vehicle, $"{plan.defName}: {plan.Plan.Width} x {plan.Plan.Length}, {plan.Plan.Compartments.Count} compartments", key);
            return map;
        }
        finally
        {
            HullGeneration.Plan = null;
            HullGeneration.Bare = false;
            HullGeneration.HatchFitted = null;
        }
    }

    /// <summary>Why a room may not close now, or null: the core's waits (a fire, a fight, a birth), and nobody in it unless the order says so.</summary>
    public static string? CloseRefusal(CompPhobosHullRooms comp, string key)
    {
        if (comp.Open(key) is not { } map) return "PhobosHullRooms_NotOpen".Translate(PlaceLabel(comp, key).Named("PLACE")).Resolve();
        return RoomLedgers.CloseRefusal(map);
    }

    /// <summary>Closes a room with whoever and whatever is in it into its ledger. False, with why, where it may not; nothing then changes.</summary>
    public static bool TryClose(CompPhobosHullRooms comp, string key, out string? why, string variant = "order")
    {
        why = CloseRefusal(comp, key);
        if (why != null) return false;
        Map map = comp.Open(key)!;
        HullRoomSpec spec = comp.Spec(key)!;
        if (GameComponent_PhobosRooms.Current?.Room(comp, key) is not { } ledger)
        {
            why = "PhobosHullRooms_NoGame".Translate().Resolve();
            return false;
        }
        int people = map.mapPawns.AllPawnsSpawnedCount;
        PhobosHullPlanDef plan = spec.plan!;
        if (!RoomLedgers.TryClose(ledger, map, PlanKey(spec), thing => HullLayout.IsFixture(plan, thing), out why)) return false;
        comp.SetOpen(key, null);
        comp.budgets = Census(comp);
        if (Seen.Wants("vehicles.hull-room-closed", comp.Vehicle, variant))
            Seen.Note("vehicles.hull-room-closed", comp.Vehicle, $"{key}: {ledger.Held.Count} held, {people} people", variant);
        return true;
    }

    /// <summary>Closes an open room as she is lost: never refuses, and names what could not be held (LS6, Framework 0.880.0).</summary>
    internal static List<string> ForceClose(CompPhobosHullRooms comp, string key, Map map)
    {
        try
        {
            PhobosHullPlanDef? plan = comp.Spec(key)?.plan;
            return GameComponent_PhobosRooms.Current is { } rooms
                ? RoomLedgers.ForceClose(rooms.Room(comp, key), map, comp.Spec(key) is { } spec ? PlanKey(spec) : "", thing => plan != null && HullLayout.IsFixture(plan, thing))
                : new List<string>();
        }
        finally { comp.SetOpen(key, null); }
    }

    /// <summary>
    /// Every 250 ticks: a room nobody is in closes, keeping what is in it, unless she is held open, the player is looking at it, or it must wait
    /// (a fire).
    /// </summary>
    public static void RareLook(CompPhobosHullRooms comp)
    {
        if (!comp.Vehicle.Spawned || comp.keepOpen) return;
        foreach ((string key, Map map) in comp.OpenRooms().ToList())
            if (map.mapPawns.AllPawnsSpawnedCount == 0 && Find.CurrentMap != map) TryClose(comp, key, out string? _, "empty");
    }

    internal static IEnumerable<Building_PhobosHullHatch> Hatches(Map map) => map.listerThings.ThingsOfDef(HullDefOf.PhobosHullHatch).OfType<Building_PhobosHullHatch>()
        .Concat(map.listerBuildings.allBuildingsColonist.OfType<Building_PhobosHullHatch>().Where(static hatch => hatch.def != HullDefOf.PhobosHullHatch));

    /// <summary>The hatch in a room's map that leads to a key, or null.</summary>
    public static Building_PhobosHullHatch? HatchTo(Map map, string key) => Hatches(map).FirstOrDefault(hatch => hatch.leadsTo == key);

    // ---- Going aboard and through ----

    /// <summary>Why nobody can go aboard now, or null.</summary>
    public static string? BoardRefusal(CompPhobosHullRooms comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (!vehicle.Spawned) return "PhobosHullRooms_NotHere".Translate(name).Resolve();
        if (vehicle.Faction != Faction.OfPlayer || vehicle.Dead) return "PhobosHullRooms_NotOurs".Translate(name).Resolve();
        if (Boarding(comp) is not { } first) return "PhobosHullRooms_NoPlan".Translate(name).Resolve();
        return OpenRefusal(comp, first.key);
    }

    /// <summary>Why nobody may go through this hatch now, or null: out, she must stand on a map and not be under the water; on, the room beyond must open.</summary>
    public static string? ThroughRefusal(CompPhobosHullRooms comp, Building_PhobosHullHatch hatch)
    {
        if (hatch.leadsTo == HullPlanRule.Outside)
            return comp.Vehicle.Spawned && !Submersibles.IsHidden(comp.Vehicle) ? null : "PhobosHullRooms_OutUnderWay".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (comp.Spec(hatch.leadsTo) == null) return "PhobosHullRooms_NoSuchRoom".Translate().Resolve();
        return comp.Open(hatch.leadsTo) != null ? null : OpenRefusal(comp, hatch.leadsTo);
    }

    /// <summary>Puts a person through a hatch: out beside her, or into the room beyond at its hatch back here.</summary>
    public static bool Through(CompPhobosHullRooms comp, Pawn pawn, Building_PhobosHullHatch hatch)
    {
        if (ThroughRefusal(comp, hatch) is { } why)
        {
            Messages.Message(why, hatch, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        VehiclePawn vehicle = comp.Vehicle;
        if (hatch.leadsTo == HullPlanRule.Outside)
        {
            bool moved = InsidePassage.Move(pawn, vehicle.Map, InsidePassage.Beside(vehicle), vehicle);
            if (moved && Seen.Wants("vehicles.hull-room-out", vehicle)) Seen.Note("vehicles.hull-room-out", vehicle, pawn.LabelShort);
            return moved;
        }
        string from = comp.KeyOf(hatch.Map) ?? "";
        if (Open(comp, hatch.leadsTo) is not { } to)
        {
            Messages.Message("PhobosHullRooms_CouldNotOpen".Translate(PlaceLabel(comp, hatch.leadsTo).Named("PLACE")), hatch, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        IntVec3 cell = HatchTo(to, from)?.Position ?? to.Center;
        bool through = InsidePassage.Move(pawn, to, cell, vehicle);
        if (through && Seen.Wants("vehicles.hull-room-through", vehicle, hatch.leadsTo)) Seen.Note("vehicles.hull-room-through", vehicle, from + " to " + hatch.leadsTo, hatch.leadsTo);
        return through;
    }

    /// <summary>Puts a person aboard: into her first room, at its hatch out.</summary>
    public static bool Board(CompPhobosHullRooms comp, Pawn pawn)
    {
        if (BoardRefusal(comp) is { } why)
        {
            Messages.Message("PhobosHullRooms_CannotBoard".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), why.Named("REASON")), comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        HullRoomSpec first = Boarding(comp)!;
        if (Open(comp, first.key) is not { } map)
        {
            Messages.Message("PhobosHullRooms_CouldNotOpen".Translate(PlaceLabel(comp, first.key).Named("PLACE")), comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        IntVec3 cell = HatchTo(map, HullPlanRule.Outside)?.Position ?? map.Center;
        bool moved = InsidePassage.Move(pawn, map, cell, comp.Vehicle);
        if (moved && Seen.Wants("vehicles.hull-room-boarded", comp.Vehicle)) Seen.Note("vehicles.hull-room-boarded", comp.Vehicle, pawn.LabelShort);
        return moved;
    }

    // ---- The vehicle gone ----

    /// <summary>
    /// She is gone: everyone and everything in her open rooms is set down where she was (or at home), and what her closed rooms hold is set ashore
    /// there (RL10's way). Nobody is lost with her.
    /// </summary>
    public static void HostGone(CompPhobosHullRooms comp, Map? previousMap, IntVec3 at)
    {
        RoomHosts.Unregister(comp);
        Map? to = previousMap is { Disposed: false } ? previousMap : Find.AnyPlayerHomeMap;
        IntVec3 near = to != null && previousMap == to && at.IsValid ? at : to?.Center ?? IntVec3.Invalid;
        foreach ((string key, Map map) in comp.OpenRooms().ToList())
        {
            if (to != null)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
                {
                    IntVec3 cell = CellFinder.StandableCellNear(near, to, 8f);
                    if (!cell.IsValid) cell = CellFinder.RandomCell(to);
                    pawn.DeSpawnOrDeselect();
                    GenSpawn.Spawn(pawn, cell, to);
                }
                InsidePassage.SetDownLeftovers(map, to, near);
            }
            comp.SetOpen(key, null);
            InsidePassage.CloseMap(map);
        }
        if (GameComponent_PhobosRooms.Current is not { } rooms) return;
        foreach (PhobosRoomLedger ledger in rooms.LedgersOf(comp.parent.GetUniqueLoadID()).ToList())
        {
            if (ledger.HoldsAnything && to != null)
                RoomLedgers.SetAshore(ledger, to, near, "PhobosHullRooms_Gone".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve());
            rooms.Forget(ledger);
        }
    }

    // ---- The census and the five budgets ----

    /// <summary>
    /// Counts what is built and aboard in every room, open or closed, and works out the five budgets. A room's masses sit where they stand on its
    /// plan; a side room's sit at the hatch that leads to it from her first room [A: a simplification until each room has its place along her].
    /// Her plan's own fixed pieces are her structure, whose weight her lift already allows for, and are not counted.
    /// </summary>
    public static HullBudgets Census(CompPhobosHullRooms comp)
    {
        var masses = new List<HullMass>();
        var decibels = new List<double>();
        int closedRunning = 0;
        double made = 0, drawn = 0, machineAir = 0;
        int breathers = 0;
        PhobosHullPlanDef? main = Boarding(comp)?.plan;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            (float Column, float Row)? at = null;
            if (spec.plan != main && main != null && main.Plan.Hatches.TryGetValue(spec.key, out (int Column, int Row) hatch)) at = hatch;
            (float Column, float Row) middle = (main ?? plan).Plan.Middle;
            if (comp.Open(spec.key) is { } map)
            {
                foreach (Thing thing in map.listerThings.AllThings)
                {
                    if (thing.def.category is not (ThingCategory.Item or ThingCategory.Building or ThingCategory.Pawn) || HullLayout.IsFixture(plan, thing)) continue;
                    if (thing is Pawn { Dead: false } pawn && pawn.RaceProps.IsFlesh) breathers++;
                    (int column, int row) = HullLayout.PlanCell(plan, thing.Position);
                    masses.Add(Mass(thing, at ?? (column, row), middle));
                    if (thing is ThingWithComps machine) Machine(machine, ref made, ref drawn, ref machineAir, decibels);
                }
                continue;
            }
            if (LedgerIfAny(comp, spec.key) is not { closed: true } ledger) continue;
            foreach (PhobosHeldPlace place in ledger.places)
            {
                if (place.thing is not { } thing || place.fixedPiece) continue;
                if (thing is Pawn { Dead: false } pawn && pawn.RaceProps.IsFlesh) breathers++;
                if (thing is ThingWithComps resting && HullReserves.RunningShut(comp, resting) is > 0 and var watts)
                {
                    decibels.Add(GeneratorDecibels(resting, watts));
                    closedRunning++;
                }
                (int column, int row) = HullLayout.PlanCell(plan, new IntVec3(place.x, 0, place.z));
                masses.Add(Mass(thing, at ?? (column, row), middle));
            }
        }
        // Water in her flooded compartments weighs against her lift as anything aboard does (SB42), at her middle [A: each flood's place along
        // her waits for its compartment's place in her plan].
        double water = HullHits.Of(comp.Vehicle) is { } hits ? HullHits.WaterKg(hits) : 0;
        if (water > 0) masses.Add(new HullMass(water, 0, 0));
        comp.CensusWaterKg = water;
        comp.closedRunning = closedRunning;
        float sea = comp.Vehicle.Spawned ? comp.Vehicle.Map.mapTemperature.OutdoorTemp : 15f;
        HullBudgetFigures figures = comp.Figures;
        HullBudgets worked = HullBudgetRule.Work(figures, new HullLoad(masses, made, drawn, machineAir, breathers, decibels, sea));
        if (figures.LiftKg > comp.Props.liftKg && Seen.Wants("vehicles.hull-upgraded-lift", comp.Vehicle))
            Seen.Note("vehicles.hull-upgraded-lift", comp.Vehicle, $"lift {figures.LiftKg:0} kg", null, new[]
            {
                new KeyValuePair<string, double>("liftKg", figures.LiftKg), new KeyValuePair<string, double>("ownLiftKg", comp.Props.liftKg),
            });
        if (Seen.Wants("vehicles.hull-census", comp.Vehicle, worked.Dive.ToString()))
            Seen.Note("vehicles.hull-census", comp.Vehicle, $"{worked.MassKg:0} kg, dive {worked.Dive}", worked.Dive.ToString(), new[]
            {
                new KeyValuePair<string, double>("massKg", worked.MassKg), new KeyValuePair<string, double>("weightShare", worked.WeightShare),
                new KeyValuePair<string, double>("trimShare", worked.TrimShare), new KeyValuePair<string, double>("listShare", worked.ListShare),
            });
        double machinery = InWater(worked);
        // Not behind whose she is: any faction's hull with rooms gives her machines away by the same count.
        if (machinery > 0 && Seen.Wants("sub.machinery-heard", comp.Vehicle, RaftedVariant(comp, figures)))
            Seen.Note("sub.machinery-heard", comp.Vehicle, $"{decibels.Count} machines, {machinery:0} dB in the water", RaftedVariant(comp, figures), new[]
            {
                new KeyValuePair<string, double>("machineryDb", machinery), new KeyValuePair<string, double>("hullQuietDb", figures.HullQuietDecibels),
                new KeyValuePair<string, double>("machines", decibels.Count),
            });
        return worked;
    }

    /// <summary>Whether her upgrades quieten her, as the note's case: "rafted" or "as built".</summary>
    static string RaftedVariant(CompPhobosHullRooms comp, HullBudgetFigures figures) =>
        figures.HullQuietDecibels > comp.Props.hullQuietDecibels + comp.yardQuietDecibels ? "rafted" : "as built";

    static double InWater(HullBudgets budgets) => FindingRule.InWater(budgets.NoiseDecibels, Framework.Sea.SeaFinding.Figures);

    /// <summary>
    /// What the machines running in her rooms put into the water, in dB, by her last census (SH24, Framework 0.899.0): their noise together, less
    /// what her hull and its upgrades keep in, as a level in water. Silence (negative infinity) with no rooms, no census yet or nothing loud running.
    /// </summary>
    public static double MachineryInWater(VehiclePawn vehicle) => Of(vehicle)?.Budgets is { } budgets ? InWater(budgets) : double.NegativeInfinity;

    /// <summary>
    /// Everyone in her rooms and where on each room's plan (her window, SB8): from an open room's map, or a closed room's ledger, as the census
    /// reads them. Changes nothing.
    /// </summary>
    public static IEnumerable<(string Room, Pawn Pawn, int Column, int Row)> People(CompPhobosHullRooms comp)
    {
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            if (comp.Open(spec.key) is { } map)
            {
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
                {
                    if (pawn.Dead || pawn is VehiclePawn) continue;
                    (int column, int row) = HullLayout.PlanCell(plan, pawn.Position);
                    yield return (spec.key, pawn, column, row);
                }
                continue;
            }
            if (LedgerIfAny(comp, spec.key) is not { closed: true } ledger) continue;
            foreach (PhobosHeldPlace place in ledger.places)
            {
                if (place.thing is not Pawn { Dead: false } pawn) continue;
                (int column, int row) = HullLayout.PlanCell(plan, new IntVec3(place.x, 0, place.z));
                yield return (spec.key, pawn, column, row);
            }
        }
    }

    /// <summary>Whether a room is open now, closed with its ledger, or never yet opened.</summary>
    public static bool Closed(CompPhobosHullRooms comp, string key) => comp.Open(key) == null && LedgerIfAny(comp, key) is { closed: true };

    static HullMass Mass(Thing thing, (float Column, float Row) at, (float Column, float Row) middle) =>
        // Along: + toward the bow, whose rows come first; across: + to starboard, whose columns come last.
        new(thing.GetStatValue(StatDefOf.Mass) * thing.stackCount, middle.Row - at.Row, at.Column - middle.Column);

    static void Machine(ThingWithComps machine, ref double made, ref double drawn, ref double air, List<double> decibels)
    {
        bool on = true;
        CompPowerTrader? power = machine.GetComp<CompPowerTrader>();
        if (power != null)
        {
            on = power.PowerOn;
            if (on)
            {
                if (power.PowerOutput >= 0) made += power.PowerOutput;
                else drawn -= power.PowerOutput;
            }
        }
        if (!on) return;
        if (machine.GetComp<CompPhobosAirPlant>()?.props is CompProperties_PhobosAirPlant plant) air += plant.people;
        // A generator is heard while it gives power: by its own figure, or, for one that burns fuel, by what it makes. Any other machine is heard only
        // by a figure of its own, while it runs (SB16).
        if (power is CompPowerPlant)
        {
            if (power.PowerOutput > 0 && LoudGenerator(machine))
                decibels.Add(GeneratorDecibels(machine, power.PowerOutput));
        }
        else if (machine.GetComp<CompPhobosLoud>() is { RunningNow: true } loud) decibels.Add(loud.Props.decibels);
    }

    /// <summary>Whether listeners hear this generator while it runs: it burns fuel, or has a noise figure of its own. What rig for quiet stops.</summary>
    internal static bool LoudGenerator(ThingWithComps generator) => generator.GetComp<CompRefuelable>() != null || generator.GetComp<CompPhobosLoud>() != null;

    /// <summary>How loud a running generator is at a metre: its Def's own figure, else by what it makes (<see cref="LoudnessRule.GeneratorLevel"/>), so
    /// the game's and other mods' generators are heard too.</summary>
    static double GeneratorDecibels(ThingWithComps generator, double watts) =>
        generator.GetComp<CompPhobosLoud>() is { } loud ? loud.Props.decibels : LoudnessRule.GeneratorLevel(watts);

    /// <summary>Why her budgets refuse a dive, or null: only weight, trim and list ever refuse anything, and only a dive (the owner's card sh-over-budget).</summary>
    public static string? DiveRefusal(VehiclePawn vehicle)
    {
        if (HullHits.Of(vehicle) is { Foundering: true }) return "PhobosHullLoss_RefuseDive".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Of(vehicle) is not { Budgets: { } budgets } || budgets.Dive is HullDive.Free or HullDive.Slow) return null;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        return budgets.Dive switch
        {
            HullDive.TooHeavy => "PhobosHullRooms_DiveTooHeavy".Translate(name).Resolve(),
            HullDive.NotLevelTrim => "PhobosHullRooms_DiveTrim".Translate(name).Resolve(),
            _ => "PhobosHullRooms_DiveList".Translate(name).Resolve(),
        };
    }

    // ---- What the window says ----

    static string Percent(double share) => double.IsInfinity(share) ? "∞" : (share * 100).ToString("0") + "%";

    /// <summary>The window's lines: where she lies, her rooms open, and the five budgets (Plain mode in words only, never a decibel).</summary>
    public static string Inspect(CompPhobosHullRooms comp)
    {
        var lines = new List<string>();
        if (InDock(comp.Vehicle)) lines.Add("PhobosHullRooms_InDock".Translate().Resolve());
        int openCount = comp.OpenRooms().Count();
        if (openCount > 0) lines.Add("PhobosHullRooms_OpenNow".Translate(string.Join(", ", comp.OpenRooms().Select(room => PlaceLabel(comp, room.Key))).Named("PLACES")).Resolve());
        bool plain = VehicleSystemsMod.Settings.displayMode == DisplayMode.Plain;
        if (Yard(comp, plain) is { } yard) lines.Add(yard);
        if (KnownSound(comp, plain) is { } sound) lines.Add(sound);
        lines.AddRange(HullPlant.Lines(comp));
        if (HullShorePower.Line(comp) is { } shore) lines.Add(shore);
        if (comp.Budgets is not { } b) return string.Join("\n", lines);
        string dive = b.Dive switch
        {
            HullDive.Free => "PhobosHullRooms_DiveFree".Translate().Resolve(),
            HullDive.Slow => "PhobosHullRooms_DiveSlow".Translate().Resolve(),
            _ => DiveRefusal(comp.Vehicle) ?? "",
        };
        // Her machines against her own way through the water, as finding hears them: which of the two gives her away.
        double machinery = InWater(b), way = Submersibles.CompOf(comp.Vehicle)?.WayNoiseNow ?? double.NegativeInfinity;
        if (plain)
        {
            lines.Add(dive);
            if (b.PowerShare > 1) lines.Add("PhobosHullRooms_PlainPowerShort".Translate().Resolve());
            if (b.CoolingShare > 1) lines.Add("PhobosHullRooms_PlainHot".Translate().Resolve());
            if (b.PlantHeldShare < 1) lines.Add("PhobosHullRooms_PlainPlantHeld".Translate().Resolve());
            if (b.Breathers > b.AirServesPeople) lines.Add("PhobosHullRooms_PlainAirShort".Translate().Resolve());
            lines.Add(machinery <= 0 ? "PhobosHullRooms_PlainSilent".Translate().Resolve()
                : machinery <= way ? "PhobosHullRooms_PlainQuiet".Translate().Resolve() : "PhobosHullRooms_PlainHeard".Translate().Resolve());
            return string.Join("\n", lines);
        }
        lines.Add("PhobosHullRooms_Weight".Translate(b.MassKg.ToString("N0").Named("KG"), Percent(b.WeightShare).Named("SHARE")).Resolve());
        lines.Add("PhobosHullRooms_Level".Translate(Percent(b.TrimShare).Named("TRIM"), Percent(b.ListShare).Named("LIST"), dive.Named("DIVE")).Resolve());
        lines.Add("PhobosHullRooms_Power".Translate(b.PowerDrawnWatts.ToString("N0").Named("DRAWN"), b.PowerMadeWatts.ToString("N0").Named("MADE")).Resolve());
        lines.Add("PhobosHullRooms_Cooling".Translate(b.HeatWatts.ToString("N0").Named("HEAT"), b.CoolingWatts.ToString("N0").Named("COOLING")).Resolve());
        if (b.PlantHeldShare < 1) lines.Add("PhobosHullRooms_PlantHeld".Translate(Percent(b.PlantHeldShare).Named("SHARE")).Resolve());
        lines.Add("PhobosHullRooms_Air".Translate(b.Breathers.Named("PEOPLE"), b.AirServesPeople.ToString("0.#").Named("SERVES")).Resolve());
        lines.Add(machinery <= 0 ? "PhobosHullRooms_PlainSilent".Translate().Resolve()
            : double.IsNegativeInfinity(way) ? "PhobosHullRooms_Noise".Translate(machinery.ToString("0").Named("DB")).Resolve()
            : "PhobosHullRooms_NoiseAgainst".Translate(machinery.ToString("0").Named("DB"), way.ToString("0").Named("WAY")).Resolve());
        return string.Join("\n", lines);
    }

    /// <summary>Whose yard built her and what it did to her quiet, or null for a hull of the player's own (Plain mode in words, never a decibel).</summary>
    static string? Yard(CompPhobosHullRooms comp, bool plain)
    {
        if (comp.builtBy is not { } maker) return null;
        NamedArgument faction = maker.Named("FACTION");
        float db = comp.yardQuietDecibels;
        if (!plain) return "PhobosHullRooms_Yard".Translate(faction, db.ToString("+0.#;-0.#;0").Named("DB")).Resolve();
        if (db >= 0.5f) return "PhobosHullRooms_YardQuieter".Translate(faction).Resolve();
        if (db <= -0.5f) return "PhobosHullRooms_YardLouder".Translate(faction).Resolve();
        return "PhobosHullRooms_YardAsHerClass".Translate(faction).Resolve();
    }

    /// <summary>Whether her makers know her sound, or no longer do (SO19), or null for a hull that sails for whoever built her.</summary>
    static string? KnownSound(CompPhobosHullRooms comp, bool plain)
    {
        if (comp.builtBy is not { defeated: false } maker || maker == comp.Vehicle.Faction) return null;
        NamedArgument faction = maker.Named("FACTION");
        if (comp.KnowsHerSound == null) return "PhobosHullRooms_SoundChanged".Translate(faction).Resolve();
        return plain ? "PhobosHullRooms_PlainSoundKnown".Translate(faction).Resolve()
            : "PhobosHullRooms_SoundKnown".Translate(faction, Framework.Sea.SeaFinding.Figures.knownSoundDb.ToString("0.#").Named("DB")).Resolve();
    }

    /// <summary>Whether she lies in a dry dock's basin on her map (YD6's "In dock"): read from the docks, changing nothing.</summary>
    public static bool InDock(VehiclePawn vehicle) => CompPhobosDryDock.Holding(vehicle) != null;

    // ---- The orders ----

    public static IEnumerable<Gizmo> Gizmos(CompPhobosHullRooms comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (!vehicle.Spawned || vehicle.Faction != Faction.OfPlayer || vehicle.Dead) yield break;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        // Her window (SB8): her compartments, who is where, her rooms and her budgets, for running her without opening her.
        yield return new Command_Action
        {
            defaultLabel = "PhobosHullWindow_Open".Translate().Resolve(),
            defaultDesc = "PhobosHullWindow_OpenDesc".Translate(name).Resolve(),
            icon = SystemIcons.Schematic,
            action = () => Window_PhobosHull.Toggle(comp),
        }.In(BarFamilyDefOf.PhobosBar_Aboard, "hull.window");
        if (Boarding(comp) is { } first)
        {
            var look = new Command_Action
            {
                defaultLabel = "PhobosHullRooms_Look".Translate(PlaceLabel(comp, first.key).Named("PLACE")).Resolve(),
                defaultDesc = "PhobosHullRooms_LookDesc".Translate(name, PlaceLabel(comp, first.key).Named("PLACE")).Resolve(),
                icon = SystemIcons.For(Icons + "OpenCabin"),
                action = () =>
                {
                    if (Open(comp, first.key) is { } map) CameraJumper.TryJump(map.Center, map);
                    else Messages.Message("PhobosHullRooms_CouldNotOpen".Translate(PlaceLabel(comp, first.key).Named("PLACE")), vehicle, MessageTypeDefOf.RejectInput, historical: false);
                },
            };
            if (OpenRefusal(comp, first.key) is { } why) look.Disable(why);
            yield return look.In(BarFamilyDefOf.PhobosBar_Aboard, "hull.look");
        }
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosHullRooms_KeepOpen".Translate().Resolve(),
            defaultDesc = "PhobosHullRooms_KeepOpenDesc".Translate(name).Resolve(),
            icon = SystemIcons.For(Icons + "CloseCabin"),
            isActive = () => comp.keepOpen,
            toggleAction = () => comp.keepOpen = !comp.keepOpen,
        }.In(BarFamilyDefOf.PhobosBar_Aboard, "hull.keepOpen");
    }
}

/// <summary>Goes aboard a vehicle with hull rooms (target A): walks to her, waits at her hatch, and comes in at her first room's hatch out.</summary>
public class JobDriver_PhobosBoardHull : JobDriver
{
    VehiclePawn Vehicle => (VehiclePawn)job.GetTarget(TargetIndex.A).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedOrNull(TargetIndex.A);
        this.FailOn(() => HullRooms.Of(Vehicle) is not { } comp || HullRooms.BoardRefusal(comp) != null);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil wait = Toils_General.Wait(JobDriver_PhobosThroughHullHatch.PassTicks, TargetIndex.A);
        wait.WithProgressBarToilDelay(TargetIndex.A);
        yield return wait;
        yield return new Toil
        {
            // Held here: going aboard despawns the pawn, which ends this job.
            initAction = () =>
            {
                if (HullRooms.Of(Vehicle) is { } comp) HullRooms.Board(comp, pawn);
            },
            defaultCompleteMode = ToilCompleteMode.Instant,
        };
    }
}

/// <summary>The right-click order on a vehicle with hull rooms: go aboard, or why not.</summary>
public class FloatMenuOptionProvider_PhobosBoardHull : FloatMenuOptionProvider_PhobosVehicleWork
{
    // Several may go aboard together, and walking aboard needs no hands.
    protected override bool Multiselect => true;
    protected override bool RequiresManipulation => false;

    public override bool SelectedPawnValid(Pawn pawn, FloatMenuContext context) => pawn is not VehiclePawn && base.SelectedPawnValid(pawn, context);

    protected override FloatMenuOption GetSingleOptionFor(Pawn clickedPawn, FloatMenuContext context)
    {
        if (clickedPawn is not VehiclePawn vehicle || HullRooms.Of(vehicle) is not { } comp || vehicle.Faction != Faction.OfPlayer) return null!;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (HullRooms.BoardRefusal(comp) is { } why) return new FloatMenuOption("PhobosHullRooms_CannotBoard".Translate(name, why.Named("REASON")), null);
        List<Pawn> going = ColonistOrders.CanReach(context, vehicle);
        if (going.Count == 0) return new FloatMenuOption("PhobosHullRooms_CannotBoard".Translate(name, "NoPath".Translate().CapitalizeFirst().Named("REASON")), null);
        return ColonistOrders.Send("PhobosHullRooms_Board".Translate(name), going, HullRoomDefOf.PhobosHullRooms_Board, vehicle);
    }
}

[DefOf]
public static class HullRoomDefOf
{
    public static JobDef PhobosHullRooms_Board = null!;
    // What her upgrades add to her budgets' own figures (Framework 0.798.0; HullRooms.xml).
    public static VehicleStatDef Phobos_HullLift = null!;
    public static VehicleStatDef Phobos_HullCooling = null!;
    public static VehicleStatDef Phobos_HullQuiet = null!;

    static HullRoomDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HullRoomDefOf));
}

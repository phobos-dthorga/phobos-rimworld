using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

// Being hit, inside (the strategic submarine's Part F: SB42, SF18 to SF21; docs/development/submarine-finding-and-depth.md, "Part three: being hit").
// A hit on a hull part outside lands in the compartment of her plan that answers to that part, on the things there: real things in a room that is
// open, the ledger's things in one that is closed. A hit on her pressure hull also holes the compartment it lands in; water comes in by the square
// root of her depth, spreads through every compartment whose watertight doors are open, and weighs her down. Past what her ballast can lift she
// blows her tanks and comes up; past what blown tanks can lift she is lost (HullLoss). Holes close as the part is mended, and her pumps
// take the water out. The game-free figures are HullHitRule's.

/// <summary>A hull whose hits reach inside and can flood her (SB42). Its figures are <see cref="HullHitRule"/>'s; the pumps are hers.</summary>
public class CompProperties_PhobosHullHits : CompProperties
{
    /// <summary>How fast her pumps take water out, cubic metres a second [A], working all the time against what comes in.</summary>
    public float pumpCubicMetresPerSecond = (float)HullHitRule.PumpCubicMetresPerSecond;

    /// <summary>Her figures for being lost (LS2, LS5; Framework 0.880.0).</summary>
    public HullLossProperties loss = new();

    public CompProperties_PhobosHullHits() => compClass = typeof(CompPhobosHullHits);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosHullRooms>() == null) yield return "a hull whose hits reach inside needs CompProperties_PhobosHullRooms";
        if (pumpCubicMetresPerSecond < 0f) yield return "pumpCubicMetresPerSecond must not be below 0";
        foreach (string error in loss.ConfigErrors()) yield return error;
    }
}

/// <summary>One compartment's hole, water and doors, saved.</summary>
public sealed class HullFlood : IExposable
{
    public string room = "", key = "";
    /// <summary>The hole in her pressure hull over it, cm².</summary>
    public double holeCm2;
    /// <summary>The health of the part outside that made the hole: the hole closes in step as it is mended.</summary>
    public double holeDamage;
    /// <summary>The water in it, m³.</summary>
    public double waterM3;
    /// <summary>Its watertight doors are shut: it floods by itself.</summary>
    public bool shut;
    /// <summary>Ordered shut, waiting for everyone inside to come out.</summary>
    public bool shutting;

    public void ExposeData()
    {
        Scribe_Values.Look(ref room, "room", "");
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Values.Look(ref holeCm2, "holeCm2");
        Scribe_Values.Look(ref holeDamage, "holeDamage");
        Scribe_Values.Look(ref waterM3, "waterM3");
        Scribe_Values.Look(ref shut, "shut");
        Scribe_Values.Look(ref shutting, "shutting");
    }
}

public class CompPhobosHullHits : ThingComp
{
    internal List<HullFlood> floods = new();
    internal int lastLookTick = -1;
    /// <summary>The player was told she could not come up while flooding, so is not told again until she can.</summary>
    internal bool toldStuck;
    /// <summary>The player was told she is disabled (she would have been lost, with the setting off), so is not told again until she is mended.</summary>
    internal bool toldDisabled;
    // Foundering, or going down (LS5, Framework 0.880.0): when she goes, whether from under water, why, and whether she was destroyed rather than
    // only weighed down by water. And whose hit she took last.
    const int NotFoundering = -1;
    internal int founderTick = NotFoundering;
    internal bool founderUnder, founderStruck;
    internal HullLossCause founderCause;
    internal Faction? lastHitBy;

    /// <summary>Whether she is sinking on the surface, or on her way to the bottom.</summary>
    public bool Foundering => founderTick != NotFoundering;

    internal void ForgetFoundering()
    {
        founderTick = NotFoundering;
        founderUnder = founderStruck = false;
    }

    public CompProperties_PhobosHullHits Props => (CompProperties_PhobosHullHits)props;
    public VehiclePawn Vehicle => (VehiclePawn)parent;
    public IReadOnlyList<HullFlood> Floods => floods;

    public HullFlood? Find(string room, string key) => floods.FirstOrDefault(f => f.room == room && f.key == key);

    internal HullFlood Take(string room, string key)
    {
        if (Find(room, key) is { } found) return found;
        var made = new HullFlood { room = room, key = key };
        floods.Add(made);
        return made;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        HullHits.Register(Vehicle);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        HullHits.Unregister(Vehicle);
    }

    /// <summary>Every 250 ticks: the water and the doors.</summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        HullHits.Look(this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in HullHits.Gizmos(this)) yield return gizmo;
        foreach (Gizmo gizmo in HullLoss.Gizmos(this)) yield return gizmo;
    }

    public override string CompInspectStringExtra() => HullHits.Inspect(this);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref floods, "PhobosHullHits_Floods", LookMode.Deep);
        Scribe_Values.Look(ref lastLookTick, "PhobosHullHits_LastLook", -1);
        Scribe_Values.Look(ref toldStuck, "PhobosHullHits_ToldStuck");
        Scribe_Values.Look(ref toldDisabled, "PhobosHullHits_ToldDisabled");
        Scribe_Values.Look(ref founderTick, "PhobosHullHits_FounderTick", NotFoundering);
        Scribe_Values.Look(ref founderUnder, "PhobosHullHits_FounderUnder");
        Scribe_Values.Look(ref founderStruck, "PhobosHullHits_FounderStruck");
        Scribe_Values.Look(ref founderCause, "PhobosHullHits_FounderCause");
        Scribe_References.Look(ref lastHitBy, "PhobosHullHits_LastHitBy");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) floods ??= new List<HullFlood>();
    }
}

/// <summary>Where a hit lands inside, what it reaches, and the water.</summary>
public static class HullHits
{
    static readonly HashSet<VehiclePawn> spawned = new();
    static UnityEngine.Texture2D? doorsIcon;
    static UnityEngine.Texture2D DoorsIcon => doorsIcon ??= KitIcons.Get("Phobos/Framework/UI/Sea/WatertightDoors");

    /// <summary>Any hull whose hits reach inside is on a map: the patch below costs one check a hit while none is.</summary>
    public static bool Any => spawned.Count > 0;

    public static void Register(VehiclePawn vehicle) => spawned.Add(vehicle);
    public static void Unregister(VehiclePawn vehicle) => spawned.Remove(vehicle);
    public static bool Watched(VehiclePawn vehicle) => spawned.Contains(vehicle);

    public static CompPhobosHullHits? Of(Thing? thing) => (thing as ThingWithComps)?.GetComp<CompPhobosHullHits>();

    /// <summary>Her flooding setting (SF21): "Hulls can flood and be lost below their depth". Off, hits still reach inside, but nothing floods.</summary>
    public static bool Floods => VehicleSystemsMod.Settings.hullsFlood;

    // ---- A hit ----

    /// <summary>Each part's health before a hit, in the order of her parts.</summary>
    internal static float[] Healths(VehiclePawn vehicle)
    {
        List<VehicleComponent> parts = vehicle.statHandler.components;
        var healths = new float[parts.Count];
        for (int i = 0; i < parts.Count; i++) healths[i] = parts[i].Health;
        return healths;
    }

    /// <summary>After a hit: every part that lost health sends its share inside, to the compartment that answers to it.</summary>
    internal static void Hit(VehiclePawn vehicle, float[] before, DamageInfo dinfo, IntVec2 hitCell)
    {
        if (Of(vehicle) is not { } hits || HullRooms.Of(vehicle) is not { } rooms) return;
        List<VehicleComponent> parts = vehicle.statHandler.components;
        if (dinfo.Instigator?.Faction is { } hitter) hits.lastHitBy = hitter;
        for (int i = 0; i < parts.Count && i < before.Length; i++)
        {
            double lost = before[i] - parts[i].Health;
            if (lost <= 0) continue;
            try
            {
                Land(hits, rooms, parts[i].props.key, lost, dinfo, hitCell);
            }
            catch (Exception problem)
            {
                VehicleSystemsMod.Logger.Warn("A hit on " + vehicle.LabelShort + "'s " + parts[i].props.key + " could not be followed inside: " + problem.Message);
            }
        }
    }

    /// <summary>Her hull's cell for a hit, from Vehicle Framework's hit cell (around her middle, her bow toward +z [A: as her parts' hit boxes are written]).</summary>
    static (int Across, int Along) OutsideCell(VehiclePawn vehicle, IntVec2 hitCell)
    {
        IntVec2 size = vehicle.VehicleDef.Size;
        return (hitCell.x + size.x / 2, hitCell.z + size.z / 2);
    }

    static void Land(CompPhobosHullHits hits, CompPhobosHullRooms rooms, string part, double lost, DamageInfo dinfo, IntVec2 hitCell)
    {
        VehiclePawn vehicle = hits.Vehicle;
        IntVec2 size = vehicle.VehicleDef.Size;
        (int across, int along) = OutsideCell(vehicle, hitCell);
        HullRoomSpec? where = null;
        HullCompartment? landed = null;
        (int Column, int Row) cell = default;
        int best = int.MaxValue;
        foreach (HullRoomSpec spec in rooms.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            (int column, int row) = HullHitRule.PlanCell(across, along, size.x, size.z, plan.Plan.Width, plan.Plan.Length);
            if (HullHitRule.Landing(plan.Plan, part, column, row) is not { } compartment) continue;
            int apart = HullHitRule.Apart(compartment.Span, column, row);
            if (apart >= best) continue;
            (where, landed, cell, best) = (spec, compartment, (column, row), apart);
        }
        if (where?.plan is not { } landedPlan || landed == null) return;
        double inside = HullHitRule.InsideDamage(lost);
        List<(int Column, int Row)> reached = HullHitRule.Reached(landed, cell.Column, cell.Row);
        int struck = rooms.Open(where.key) is { } map ? StrikeOpen(map, landedPlan, reached, inside, dinfo) : StrikeClosed(rooms, where.key, reached, inside);
        bool holed = false;
        if (Floods && Submersibles.CompOf(vehicle)?.Props.pressureHullPart is { } hull && hull == part)
        {
            HullFlood flood = hits.Take(where.key, landed.Key);
            flood.holeCm2 = HullHitRule.Holed(flood.holeCm2, lost);
            flood.holeDamage += lost;
            holed = true;
            if (Seen.Wants("vehicles.hull-holed", vehicle))
                Seen.Note("vehicles.hull-holed", vehicle, $"{landed.Key}: {flood.holeCm2:0} cm²", null, new[]
                {
                    new KeyValuePair<string, double>("holeCm2", flood.holeCm2), new KeyValuePair<string, double>("lost", lost),
                });
        }
        if (Seen.Wants("vehicles.hull-hit-inside", vehicle, rooms.Open(where.key) != null ? "open" : "closed"))
            Seen.Note("vehicles.hull-hit-inside", vehicle, $"{part} -> {landed.Key}, {struck} things", rooms.Open(where.key) != null ? "open" : "closed", new[]
            {
                new KeyValuePair<string, double>("inside", inside), new KeyValuePair<string, double>("struck", struck),
                new KeyValuePair<string, double>("holed", holed ? 1 : 0),
            });
    }

    static bool Strikeable(Thing thing) => thing.def.category is ThingCategory.Item or ThingCategory.Building or ThingCategory.Pawn && thing is not VehiclePawn && !thing.Destroyed;

    /// <summary>An open room: the real things on the cells reached take the hit's own kind of damage, shared between them.</summary>
    static int StrikeOpen(Map map, PhobosHullPlanDef plan, List<(int Column, int Row)> reached, double inside, DamageInfo dinfo)
    {
        var things = new List<Thing>();
        foreach ((int column, int row) in reached)
        {
            IntVec3 at = HullLayout.Cell(plan, column, row);
            if (!at.InBounds(map)) continue;
            foreach (Thing thing in at.GetThingList(map))
                if (Strikeable(thing) && !HullLayout.IsFixture(plan, thing) && !things.Contains(thing)) things.Add(thing);
        }
        if (things.Count == 0) return 0;
        float each = Math.Max(1f, (float)(inside / things.Count));
        foreach (Thing thing in things)
            if (!thing.Destroyed) thing.TakeDamage(new DamageInfo(dinfo.Def ?? DamageDefOf.Blunt, each, dinfo.ArmorPenetrationInt, dinfo.Angle, dinfo.Instigator));
        return things.Count;
    }

    /// <summary>
    /// A closed room: the ledger's things on the cells reached take it, as blunt damage [A: what comes through a hull is shock and flying fittings;
    /// blunt, as it starts no fire on a thing off every map]. A thing destroyed leaves its place; anyone killed leaves a body in the same place.
    /// </summary>
    static int StrikeClosed(CompPhobosHullRooms rooms, string key, List<(int Column, int Row)> reached, double inside)
    {
        if (HullRooms.LedgerIfAny(rooms, key) is not { closed: true } ledger || rooms.Spec(key)?.plan is not { } plan) return 0;
        var cells = new HashSet<(int, int)>(reached);
        var struck = new List<PhobosHeldPlace>();
        foreach (PhobosHeldPlace place in ledger.places)
        {
            if (place.thing is not { } thing || place.fixedPiece || !Strikeable(thing)) continue;
            if (thing is Pawn { Dead: true }) continue;
            if (cells.Contains(HullLayout.PlanCell(plan, new IntVec3(place.x, 0, place.z)))) struck.Add(place);
        }
        if (struck.Count == 0) return 0;
        float each = Math.Max(1f, (float)(inside / struck.Count));
        foreach (PhobosHeldPlace place in struck)
            place.thing!.TakeDamage(new DamageInfo(DamageDefOf.Blunt, each, spawnFilth: false));
        RoomLedgers.Tidy(ledger);
        return struck.Count;
    }

    // ---- The water ----

    /// <summary>Her depth now, metres: her rung's, or between two while she moves from one to the other (Framework 0.880.0: she used to count as at the rung
    /// she had left until she arrived); none on the surface.</summary>
    internal static double Depth(CompPhobosSubmersible? sub) => sub == null ? 0
        : sub.MovingRungs ? HullLossRule.DepthBetween(sub.DepthOf(sub.Rung), sub.DepthOf(sub.TargetRung), sub.MoveProgress) : sub.DepthOf(sub.Rung);

    /// <summary>Her dives and climbs run at 60 ticks a second, as their Def's seconds do; everything else by the game's hour.</summary>
    const double MovingTicksPerSecond = 60;

    static int FloorCells(CompPhobosHullRooms rooms, HullFlood flood) =>
        rooms.Spec(flood.room)?.plan?.Plan.Compartments.FirstOrDefault(c => c.Key == flood.key)?.Floor.Count ?? 0;

    /// <summary>The water aboard, kilograms.</summary>
    public static double WaterKg(CompPhobosHullHits hits) => HullHitRule.WaterKg(hits.floods.Sum(static f => f.waterM3));

    /// <summary>What her ballast can still lift, kilograms: her lift less what the census last weighed, and less the water. The census weighs her
    /// water too (Framework 0.837.0), so what it counted is taken back out and the water now put in, live between censuses.</summary>
    public static double SpareLiftKg(CompPhobosHullHits hits, CompPhobosHullRooms rooms) =>
        rooms.Figures.LiftKg - ((rooms.Budgets?.MassKg ?? 0) - rooms.CensusWaterKg) - WaterKg(hits);

    /// <summary>
    /// Every 250 ticks: holes close as the part outside is mended; water comes in by the depth, spreads through the open doors and is pumped out;
    /// a shut order waits for the compartment to empty of people; and with more water than her ballast can lift, or deeper than her damaged hull
    /// allows, she blows her tanks and comes up.
    /// </summary>
    public static void Look(CompPhobosHullHits hits)
    {
        int now = Find.TickManager.TicksGame;
        // Game seconds since the last look (an hour is 2,500 ticks). A gap longer than a look's (she was off every map, and not looked at) counts
        // as one look, so nothing floods all at once on her return [A].
        int ticks = hits.lastLookTick < 0 ? 0 : Math.Min(now - hits.lastLookTick, GenTicks.TickRareInterval);
        VehiclePawn vehicle = hits.Vehicle;
        CompPhobosSubmersible? sub = Submersibles.CompOf(vehicle);
        // While she changes depth, the water runs by the same clock as her climb (Framework 0.880.0): by the game's hour a climb of a minute would
        // let in most of an hour's water.
        double seconds = sub is { MovingRungs: true } ? ticks / MovingTicksPerSecond : ticks * 3600.0 / GenDate.TicksPerHour;
        hits.lastLookTick = now;
        if (HullRooms.Of(vehicle) is not { } rooms) return;
        if (hits.floods.Count == 0)
        {
            // Dry, she can still be too deep for her hull, stricken, or kept down with nobody alive (LS1).
            if (sub != null) HullLoss.Look(hits, rooms, sub);
            return;
        }
        // In a caravan the budgets are not worked out by her own ticks, nor saved: once after a load, for the lift (LS1).
        if (rooms.Budgets == null && !vehicle.Spawned) rooms.budgets = HullRooms.Census(rooms);
        Mend(hits);
        foreach (HullFlood flood in hits.floods)
            if (flood.shutting) TryShut(hits, rooms, flood, now: false);
        if (Floods && seconds > 0) Flow(hits, rooms, Depth(sub), seconds);
        Drown(hits, rooms);
        hits.floods.RemoveAll(static f => f.holeCm2 <= 0 && f.waterM3 <= 0.01 && !f.shut && !f.shutting);
        if (sub != null && HullLoss.Look(hits, rooms, sub)) return;
        if (!Floods || sub is not { Down: true }) { hits.toldStuck = false; return; }
        double spare = SpareLiftKg(hits, rooms);
        bool tooDeep = Depth(sub) > sub.HullLimit && sub.Props.testDepthMetres > 0;
        if (spare >= 0 && !tooDeep) return;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (sub.SurfaceOrderRefusal() is { } stuck)
        {
            if (hits.toldStuck) return;
            hits.toldStuck = true;
            Find.LetterStack.ReceiveLetter("PhobosHullHits_StuckLabel".Translate(name), "PhobosHullHits_StuckText".Translate(name, stuck.Named("WHY")), LetterDefOf.ThreatBig, vehicle.Spawned ? new LookTargets(vehicle) : new LookTargets(vehicle.GetVehicleCaravan()));
            return;
        }
        string why = tooDeep
            ? "PhobosHullHits_BlowTooDeep".Translate(name, sub.HullLimit.ToString("0").Named("LIMIT")).Resolve()
            : "PhobosHullHits_BlowFlooded".Translate(name, (WaterKg(hits) / 1000).ToString("0").Named("TONNES")).Resolve();
        sub.Surface(why, blown: true);
        string variant = tooDeep ? "too-deep" : "flooded";
        if (Seen.Wants("vehicles.hull-blown", vehicle, variant))
            Seen.Note("vehicles.hull-blown", vehicle, why, variant, new[]
            {
                new KeyValuePair<string, double>("waterKg", WaterKg(hits)), new KeyValuePair<string, double>("spareKg", spare),
            });
    }

    /// <summary>A hole closes in step with the part outside being mended: all of it once the part is whole.</summary>
    static void Mend(CompPhobosHullHits hits)
    {
        if (Submersibles.CompOf(hits.Vehicle)?.Props.pressureHullPart is not { } key) return;
        if (hits.Vehicle.statHandler.components.FirstOrDefault(c => c.props.key == key) is not { } part) return;
        double missing = Math.Max(0, part.MaxHealth - part.Health);
        double made = hits.floods.Sum(static f => f.holeDamage);
        if (made <= 0 || missing >= made) return;
        double share = missing / made;
        foreach (HullFlood flood in hits.floods)
        {
            flood.holeCm2 *= share;
            flood.holeDamage *= share;
            if (flood.holeCm2 < 1) flood.holeCm2 = flood.holeDamage = 0;
        }
    }

    static void Flow(CompPhobosHullHits hits, CompPhobosHullRooms rooms, double depth, double seconds)
    {
        // Each of her rooms is its own pool [A: her deck and her plant room meet only at a hatch]. In a room with water or a hole, every compartment
        // counts, flooded or not: the water spreads into those with their doors open.
        double inflowSum = 0;
        foreach (HullRoomSpec spec in rooms.Props.rooms)
        {
            if (spec.plan is not { } plan || !hits.floods.Any(f => f.room == spec.key)) continue;
            foreach (HullCompartment compartment in plan.Plan.Compartments) hits.Take(spec.key, compartment.Key);
            inflowSum += Pool(hits, rooms, hits.floods.Where(f => f.room == spec.key).ToList(), depth, seconds);
        }
        if (inflowSum > 0 && Seen.Wants("vehicles.hull-flooding", hits.Vehicle))
            Seen.Note("vehicles.hull-flooding", hits.Vehicle, $"{WaterKg(hits) / 1000:0.0} t at {depth:0} m", null, new[]
            {
                new KeyValuePair<string, double>("waterKg", WaterKg(hits)), new KeyValuePair<string, double>("depth", depth),
                new KeyValuePair<string, double>("inflowPerSecond", inflowSum / Math.Max(1e-9, seconds)),
            });
    }

    /// <summary>One room's compartments for one step: what comes in, where it spreads, and what the pumps take out. Returns what came in, m³.</summary>
    static double Pool(CompPhobosHullHits hits, CompPhobosHullRooms rooms, List<HullFlood> floods, double depth, double seconds)
    {
        int n = floods.Count;
        var volumes = new double[n];
        var water = new double[n];
        var shut = new bool[n];
        var inflow = new double[n];
        for (int i = 0; i < n; i++)
        {
            HullFlood flood = floods[i];
            volumes[i] = HullHitRule.Volume(FloorCells(rooms, flood));
            water[i] = flood.waterM3;
            shut[i] = flood.shut;
            inflow[i] = HullHitRule.InflowCubicMetresPerSecond(flood.holeCm2, depth) * seconds;
        }
        double[] after = HullHitRule.Flood(volumes, water, shut, inflow);
        // Her pumps work on the compartments with their doors open, against what comes in [A: a pump's lift lessens with depth; not counted].
        double pumped = hits.Props.pumpCubicMetresPerSecond * seconds;
        double poolWater = 0;
        for (int i = 0; i < n; i++) if (!shut[i]) poolWater += after[i];
        double keep = poolWater <= 0 ? 0 : Math.Max(0, poolWater - pumped) / poolWater;
        for (int i = 0; i < n; i++) floods[i].waterM3 = shut[i] ? after[i] : after[i] * keep;
        return inflow.Sum();
    }

    // ---- Watertight doors (SF20) ----

    /// <summary>Everyone in a compartment now, from her open room's map or her closed room's ledger.</summary>
    static List<Pawn> PeopleIn(CompPhobosHullRooms rooms, HullFlood flood)
    {
        var found = new List<Pawn>();
        if (rooms.Spec(flood.room)?.plan?.Plan.Compartments.FirstOrDefault(c => c.Key == flood.key) is not { } compartment) return found;
        foreach ((string room, Pawn pawn, int column, int row) in HullRooms.People(rooms))
            if (room == flood.room && HullHitRule.Apart(compartment.Span, column, row) == 0) found.Add(pawn);
        return found;
    }

    /// <summary>Why a compartment cannot be shut off now, or null: never twice, and never with the flooding setting off.</summary>
    public static string? ShutRefusal(CompPhobosHullHits hits, string room, string key)
    {
        if (!Floods) return "PhobosHullHits_RefuseNoFlooding".Translate().Resolve();
        return hits.Find(room, key) is { shut: true } ? "PhobosHullHits_RefuseShutAlready".Translate().Resolve() : null;
    }

    /// <summary>The order to shut a compartment off: everyone is called out, and its doors shut once nobody is inside (or at once, with "now").</summary>
    public static void OrderShut(CompPhobosHullHits hits, string room, string key, bool now)
    {
        if (ShutRefusal(hits, room, key) is { } refused)
        {
            Messages.Message(refused, hits.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        HullFlood flood = hits.Take(room, key);
        flood.shutting = true;
        if (HullRooms.Of(hits.Vehicle) is { } rooms) TryShut(hits, rooms, flood, now);
    }

    /// <summary>Opens a compartment's doors again: its water joins the rest.</summary>
    public static void OrderOpen(CompPhobosHullHits hits, string room, string key)
    {
        if (hits.Find(room, key) is not { } flood) return;
        flood.shut = flood.shutting = false;
        if (HullRooms.Of(hits.Vehicle) is { } rooms) Doors(rooms, flood, shut: false);
        Messages.Message("PhobosHullHits_ToldOpened".Translate(hits.Vehicle.LabelShort.Named("VEHICLE"), Label(rooms: HullRooms.Of(hits.Vehicle), flood).Named("PLACE")), hits.Vehicle, MessageTypeDefOf.SilentInput, historical: false);
    }

    static void TryShut(CompPhobosHullHits hits, CompPhobosHullRooms rooms, HullFlood flood, bool now)
    {
        List<Pawn> inside = PeopleIn(rooms, flood);
        NamedArgument name = hits.Vehicle.LabelShort.Named("VEHICLE"), place = Label(rooms, flood).Named("PLACE");
        if (inside.Count > 0 && !now)
        {
            CallOut(rooms, flood, inside);
            return;
        }
        flood.shutting = false;
        flood.shut = true;
        Doors(rooms, flood, shut: true);
        string variant = inside.Count > 0 ? "with-people" : "empty";
        if (inside.Count > 0)
            Find.LetterStack.ReceiveLetter("PhobosHullHits_ShutWithPeopleLabel".Translate(name),
                "PhobosHullHits_ShutWithPeopleText".Translate(name, place, string.Join(", ", inside.Select(static p => p.LabelShort)).Named("PEOPLE")), LetterDefOf.NegativeEvent, hits.Vehicle);
        else Messages.Message("PhobosHullHits_ToldShut".Translate(name, place), hits.Vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("vehicles.hull-shut", hits.Vehicle, variant))
            Seen.Note("vehicles.hull-shut", hits.Vehicle, $"{flood.key}, {inside.Count} inside", variant, new[] { new KeyValuePair<string, double>("inside", inside.Count) });
    }

    /// <summary>
    /// Calls everyone out of a compartment being shut. In an open room each walks to the nearest floor outside it; in a closed room, nobody walks
    /// [A: a closed room does not tick], so each is set in the nearest free floor place outside it, as if they had.
    /// </summary>
    static void CallOut(CompPhobosHullRooms rooms, HullFlood flood, List<Pawn> inside)
    {
        if (rooms.Spec(flood.room)?.plan is not { } plan || plan.Plan.Compartments.FirstOrDefault(c => c.Key == flood.key) is not { } compartment) return;
        var outside = new List<(int Column, int Row)>();
        foreach (HullCompartment other in plan.Plan.Compartments)
            if (other.Key != flood.key && HitsShut(rooms, flood.room, other.Key) == false) outside.AddRange(other.Floor);
        if (outside.Count == 0) return;
        (int Column, int Row) Nearest((int Column, int Row) from) => outside.OrderBy(c => Math.Abs(c.Column - from.Column) + Math.Abs(c.Row - from.Row)).First();
        if (rooms.Open(flood.room) is { } map)
        {
            foreach (Pawn pawn in inside)
            {
                // Only the player's own people take an order; anyone else stays where they are.
                if (!pawn.Spawned || pawn.Downed || !pawn.IsColonistPlayerControlled || pawn.CurJobDef == JobDefOf.Goto) continue;
                (int column, int row) = Nearest(HullLayout.PlanCell(plan, pawn.Position));
                IntVec3 to = HullLayout.Cell(plan, column, row);
                if (to.InBounds(map) && pawn.CanReach(to, Verse.AI.PathEndMode.OnCell, Danger.Deadly)) pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Goto, to));
            }
            return;
        }
        if (HullRooms.LedgerIfAny(rooms, flood.room) is not { closed: true } ledger) return;
        var taken = new HashSet<(int, int)>(ledger.places.Select(p => HullLayout.PlanCell(plan, new IntVec3(p.x, 0, p.z))));
        foreach (PhobosHeldPlace held in ledger.places)
        {
            if (held.thing is not Pawn pawn || !inside.Contains(pawn) || pawn.Downed) continue;
            (int Column, int Row) from = HullLayout.PlanCell(plan, new IntVec3(held.x, 0, held.z));
            foreach ((int Column, int Row) cell in outside.OrderBy(c => Math.Abs(c.Column - from.Column) + Math.Abs(c.Row - from.Row)))
            {
                if (taken.Contains(cell)) continue;
                IntVec3 to = HullLayout.Cell(plan, cell.Column, cell.Row);
                held.x = to.x;
                held.z = to.z;
                taken.Add(cell);
                break;
            }
        }
    }

    static bool HitsShut(CompPhobosHullRooms rooms, string room, string key) => Of(rooms.parent)?.Find(room, key) is { shut: true };

    /// <summary>In an open room, a shut compartment's doors are forbidden, so nobody wanders in; opened, they are allowed again.</summary>
    static void Doors(CompPhobosHullRooms? rooms, HullFlood flood, bool shut)
    {
        if (rooms?.Open(flood.room) is not { } map || rooms.Spec(flood.room)?.plan is not { } plan) return;
        if (plan.Plan.Compartments.FirstOrDefault(c => c.Key == flood.key) is not { } compartment) return;
        foreach ((int column, int row) in compartment.Ways)
        {
            IntVec3 at = HullLayout.Cell(plan, column, row);
            if (!at.InBounds(map)) continue;
            foreach (Thing thing in at.GetThingList(map).ToList())
                if (thing is Building_Door door) door.SetForbidden(shut, warnOnFail: false);
        }
    }

    /// <summary>
    /// A shut compartment full of water drowns whoever was shut in it: the full price of "shut now" [O, 10 Nov 2026: extreme decisions have their
    /// full price]. Water in compartments with their doors open never fills them: she blows her tanks long before.
    /// </summary>
    static void Drown(CompPhobosHullHits hits, CompPhobosHullRooms rooms)
    {
        foreach (HullFlood flood in hits.floods)
        {
            if (!flood.shut || flood.waterM3 < HullHitRule.Volume(FloorCells(rooms, flood)) * 0.99) continue;
            List<Pawn> inside = PeopleIn(rooms, flood);
            if (inside.Count == 0) continue;
            foreach (Pawn pawn in inside)
                if (!pawn.Dead) pawn.Kill(null);
            if (HullRooms.LedgerIfAny(rooms, flood.room) is { closed: true } ledger) RoomLedgers.Tidy(ledger);
            Mourn(hits, rooms, inside);
            NamedArgument name = hits.Vehicle.LabelShort.Named("VEHICLE");
            Find.LetterStack.ReceiveLetter("PhobosHullHits_DrownedLabel".Translate(name),
                "PhobosHullHits_DrownedText".Translate(name, Label(rooms, flood).Named("PLACE"), string.Join(", ", inside.Select(static p => p.LabelShort)).Named("PEOPLE")), LetterDefOf.Death, hits.Vehicle);
            if (Seen.Wants("vehicles.hull-drowned", hits.Vehicle))
                Seen.Note("vehicles.hull-drowned", hits.Vehicle, $"{flood.key}: {inside.Count}", null, new[] { new KeyValuePair<string, double>("people", inside.Count) });
        }
    }

    /// <summary>
    /// Everyone still alive aboard, in her rooms or her seats, who knew someone drowned remembers leaving them behind, one named line for
    /// each [O, 20 Dec 2026, card hh-shut-in-drown: "they drown, and the crew mourn them"]. Knowing is the game's own: a family or other
    /// direct tie, any opinion of them, or being of the same faction (her crew live together aboard).
    /// </summary>
    internal static void Mourn(CompPhobosHullHits hits, CompPhobosHullRooms rooms, List<Pawn> drowned)
    {
        var aboard = new HashSet<Pawn>(HullRooms.People(rooms).Select(static p => p.Pawn));
        aboard.UnionWith(hits.Vehicle.AllPawnsAboard);
        int mourners = 0;
        foreach (Pawn who in aboard)
        {
            if (who.Dead || drowned.Contains(who) || who.needs?.mood?.thoughts?.memories is not { } memories) continue;
            bool knewAny = false;
            foreach (Pawn dead in drowned)
            {
                if (!Knew(who, dead)) continue;
                memories.TryGainMemory(HullHitsDefOf.Phobos_ShipmateLeftBehind, dead);
                knewAny = true;
            }
            if (knewAny) mourners++;
        }
        if (mourners > 0 && Seen.Wants("vehicles.hull-mourned", hits.Vehicle))
            Seen.Note("vehicles.hull-mourned", hits.Vehicle, $"{drowned.Count} drowned, {mourners} mourning", null,
                new[] { new KeyValuePair<string, double>("mourners", mourners), new KeyValuePair<string, double>("drowned", drowned.Count) });
    }

    static bool Knew(Pawn who, Pawn dead) =>
        dead.RaceProps.Humanlike && (who.Faction != null && who.Faction == dead.Faction
            || who.relations is { } relations && (relations.DirectRelations.Any(r => r.otherPawn == dead) || relations.OpinionOf(dead) != 0));

    static string Label(CompPhobosHullRooms? rooms, HullFlood flood)
    {
        string? label = rooms?.Spec(flood.room)?.plan?.Compartment(flood.key)?.label;
        return label.NullOrEmpty() ? flood.key : label!;
    }

    // ---- What the window says ----

    /// <summary>One line while anything is holed, flooded or shut: the water aboard, and what comes in.</summary>
    public static string Inspect(CompPhobosHullHits hits)
    {
        string water = WaterLine(hits);
        return HullLoss.Inspect(hits) is { } sinking ? water.Length == 0 ? sinking : sinking + "\n" + water : water;
    }

    static string WaterLine(CompPhobosHullHits hits)
    {
        if (hits.floods.Count == 0 || HullRooms.Of(hits.Vehicle) is not { } rooms) return "";
        double holes = hits.floods.Sum(static f => f.holeCm2);
        double water = WaterKg(hits);
        var shut = hits.floods.Where(static f => f.shut).Select(f => Label(rooms, f)).ToList();
        if (holes <= 0 && water <= 0 && shut.Count == 0) return "";
        double inflowPerHour = hits.floods.Sum(f => HullHitRule.InflowCubicMetresPerSecond(f.holeCm2, Depth(Submersibles.CompOf(hits.Vehicle)))) * 3600 * HullHitRule.SeaWaterTonnesPerCubicMetre;
        string line = "PhobosHullHits_Inspect".Translate((water / 1000).ToString("0.0").Named("TONNES"), inflowPerHour.ToString("0").Named("RATE"),
            (SpareLiftKg(hits, rooms) / 1000).ToString("0").Named("SPARE")).Resolve();
        if (shut.Count > 0) line += "\n" + "PhobosHullHits_InspectShut".Translate(string.Join(", ", shut).Named("PLACES")).Resolve();
        return line;
    }

    /// <summary>The watertight doors: one order, a menu of her compartments.</summary>
    public static IEnumerable<Gizmo> Gizmos(CompPhobosHullHits hits)
    {
        if (hits.Vehicle.Faction != Faction.OfPlayer || HullRooms.Of(hits.Vehicle) is not { } rooms) yield break;
        if (!rooms.Props.rooms.Any(static r => r.plan is { } p && p.Plan.Compartments.Count > 0)) yield break;
        var command = new Command_Action
        {
            defaultLabel = "PhobosHullHits_DoorsLabel".Translate(),
            defaultDesc = "PhobosHullHits_DoorsDesc".Translate(),
            icon = DoorsIcon,
            action = () => Find.WindowStack.Add(new FloatMenu(DoorOptions(hits, rooms).ToList())),
        };
        if (!Floods) command.Disable("PhobosHullHits_RefuseNoFlooding".Translate());
        yield return command;
    }

    static IEnumerable<FloatMenuOption> DoorOptions(CompPhobosHullHits hits, CompPhobosHullRooms rooms)
    {
        foreach (HullRoomSpec spec in rooms.Props.rooms)
        {
            if (spec.plan is not { } plan) continue;
            foreach (HullCompartment compartment in plan.Plan.Compartments)
            {
                string room = spec.key, key = compartment.Key;
                HullFlood probe = hits.Find(room, key) ?? new HullFlood { room = room, key = key };
                NamedArgument place = Label(rooms, probe).Named("PLACE");
                if (probe.shut)
                {
                    yield return new FloatMenuOption("PhobosHullHits_OptionOpen".Translate(place), () => HullHits.OrderOpen(hits, room, key));
                    continue;
                }
                yield return new FloatMenuOption("PhobosHullHits_OptionShut".Translate(place), () => HullHits.OrderShut(hits, room, key, now: false));
                yield return new FloatMenuOption("PhobosHullHits_OptionShutNow".Translate(place), () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "PhobosHullHits_ConfirmShutNow".Translate(hits.Vehicle.LabelShort.Named("VEHICLE"), place), () => HullHits.OrderShut(hits, room, key, now: true), destructive: true)));
            }
        }
    }
}

[DefOf]
public static class HullHitsDefOf
{
    public static ThoughtDef Phobos_ShipmateLeftBehind = null!;

    static HullHitsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HullHitsDefOf));
}

/// <summary>
/// Follows a hit on a hull whose hits reach inside (SB42): the health of each part before, and after, what it lost goes inside. A prefix and a
/// postfix, neither changing the hit: every hit on a vehicle, from any weapon framework, ends in this one method, and Vehicle Framework says nothing
/// after it of which parts took what. The postfix runs even when another mod's prefix applied the damage itself and skipped the original (Combat
/// Extended's does). One set check a hit while no such hull is on a map.
/// </summary>
[HarmonyPatch(typeof(VehicleStatHandler), nameof(VehicleStatHandler.ApplyDamage))]
public static class HullHitsFollowed
{
    [HarmonyPriority(SubmersibleDamageBelow.BeforeEveryOtherPrefix - 1)]
    public static void Prefix(VehiclePawn ___vehicle, out float[]? __state)
    {
        __state = HullHits.Any && ___vehicle != null && HullHits.Watched(___vehicle) ? HullHits.Healths(___vehicle) : null;
    }

    public static void Postfix(VehiclePawn ___vehicle, DamageInfo dinfo, IntVec2 hitCell, float[]? __state)
    {
        if (__state == null || ___vehicle == null || ___vehicle.Destroyed) return;
        HullHits.Hit(___vehicle, __state, dinfo, hitCell);
    }
}

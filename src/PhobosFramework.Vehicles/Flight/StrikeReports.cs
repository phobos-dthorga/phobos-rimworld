using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What hides a place on a map from anything looking down at it, and who of ours sees it (Framework 0.940.0; JS15).</summary>
public static class StrikeSight
{
    /// <summary>Smoke over a place, or weather no light and no look gets through; <see cref="StrikeUnseen.None"/> when it lies clear. Asked for a bomb's light
    /// (<see cref="TargetLights"/>), for an aircraft's camera and for a strike's report, so all three agree.</summary>
    public static StrikeUnseen HiddenBy(Map map, IntVec3 cell)
    {
        WeatherManager weather = map.weatherManager;
        if (weather.CurWeatherAccuracyMultiplier < TargetLights.LeastSight || weather.SnowRate >= TargetLights.HeaviestSnow) return StrikeUnseen.Weather;
        return Smoky(map, cell) ? StrikeUnseen.Smoke : StrikeUnseen.None;
    }

    /// <summary>Whether smoke lies over it, which hides it from heat as from eyes.</summary>
    internal static bool Smoky(Map map, IntVec3 cell) => cell.AnyGas(map, GasType.BlindSmoke) || SmokeScreens.Hides(map, cell);

    /// <summary>Who sees this cell now: the aircraft's camera, her crew, or our people near it.</summary>
    public static (StrikeSeenBy By, StrikeUnseen Why) Look(Map map, IntVec3 cell, VehiclePawn? from)
    {
        StrikeUnseen hidden = HiddenBy(map, cell);
        var view = new StrikeView { smoke = hidden == StrikeUnseen.Smoke, weather = hidden == StrikeUnseen.Weather, glow = map.glowGrid.GroundGlowAt(cell) };
        if (FlightRegistry.Get(from) is { } flight && from!.Map == map)
        {
            double dx = flight.Pose.X - cell.x - 0.5, dz = flight.Pose.Z - cell.z - 0.5;
            (view.overMap, view.cells) = (true, Math.Sqrt(dx * dx + dz * dz));
            if (flight.Camera is { } camera) (view.cameraReach, view.cameraElsewhere) = (camera.ReachNow(map), !flight.CameraCovers(cell, camera.seesCells));
            view.crew = SomeoneSees(from);
            view.nightSight = AirCombat.Works(from, AirCombat.NightSightQuantity) || PilotView.ReachCells(from) > 0;
        }
        view.peopleNear = PeopleSee(map, cell);
        return StrikeSightRule.Sees(view);
    }

    internal static bool SomeoneSees(VehiclePawn vehicle)
    {
        foreach (Pawn pawn in vehicle.AllPawnsAboard)
            if (Sees(pawn)) return true;
        return false;
    }

    static bool PeopleSee(Map map, IntVec3 cell)
    {
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            if (pawn.Position.InHorDistOf(cell, (float)StrikeSightRule.PeopleCells) && Sees(pawn) && GenSight.LineOfSight(pawn.Position, cell, map, skipFirstCell: true)) return true;
        return false;
    }

    static bool Sees(Pawn pawn) => pawn is { Dead: false, Downed: false } && pawn.Awake() && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight);
}

/// <summary>
/// What one pass of a run left on the ground, on its way to being reported (Framework 0.940.0; JS15): what was there before, how many were seen to come down
/// and by whom. Saved with its map: a pass is reported some seconds after its last one is down.
/// </summary>
public sealed class StrikeLook : IExposable
{
    public VehiclePawn? from;
    /// <summary>Her name, kept for a report after she is gone.</summary>
    public string name = "";
    public PhobosAttackRunKindDef? kind;
    /// <summary>A gun's pass: its rounds are too many to watch one by one, so only what they left is looked at.</summary>
    public bool gun;
    public int count, seen, stopped;
    /// <summary>A very large burst's: how many trees stood in the open within this many cells of it (Framework 0.962.0).</summary>
    public int trees;
    public float treeCells;
    /// <summary>The best look at any of them coming down, and why the last that was not seen was not.</summary>
    public StrikeSeenBy by;
    public StrikeUnseen why;
    /// <summary>What stood where they came down: buildings, vehicles that could drive, people on their feet.</summary>
    public List<Thing> buildings = new(), vehicles = new(), people = new();
    public IntVec3 at = IntVec3.Invalid;
    public int due;

    public void ExposeData()
    {
        Scribe_References.Look(ref from, "from");
        Scribe_Values.Look(ref name, "name", "");
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_Values.Look(ref gun, "gun");
        Scribe_Values.Look(ref count, "count");
        Scribe_Values.Look(ref seen, "seen");
        Scribe_Values.Look(ref stopped, "stopped");
        Scribe_Values.Look(ref trees, "trees");
        Scribe_Values.Look(ref treeCells, "treeCells");
        Scribe_Values.Look(ref by, "by");
        Scribe_Values.Look(ref why, "why");
        // What is gone by the time of the save comes back as nothing, which the report counts as gone.
        Scribe_Collections.Look(ref buildings, "buildings", LookMode.Reference);
        Scribe_Collections.Look(ref vehicles, "vehicles", LookMode.Reference);
        Scribe_Collections.Look(ref people, "people", LookMode.Reference);
        Scribe_Values.Look(ref at, "at", IntVec3.Invalid);
        Scribe_Values.Look(ref due, "due");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        buildings ??= new List<Thing>();
        vehicles ??= new List<Thing>();
        people ??= new List<Thing>();
    }

    /// <summary>Notes what stands in these cells, before they are struck. The ground's own rock is left out.</summary>
    public void Take(Map map, IEnumerable<IntVec3> cells)
    {
        foreach (IntVec3 cell in cells)
        {
            if (!cell.InBounds(map)) continue;
            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                switch (things[i])
                {
                    case VehiclePawn vehicle:
                        if (vehicle != from && vehicle.CanMove && !FlightRegistry.InAir(vehicle)) Add(vehicles, vehicle);
                        break;
                    case Pawn { Dead: false, Downed: false } pawn:
                        Add(people, pawn);
                        break;
                    case Building { def: { useHitPoints: true, mineable: false } } building:
                        Add(buildings, building);
                        break;
                }
            }
        }
    }

    static void Add(List<Thing> list, Thing thing)
    {
        if (!list.Contains(thing)) list.Add(thing);
    }
}

/// <summary>
/// The strike reports of a map (Framework 0.940.0; JS15 in docs/development/vehicle-f35b-signature-sensors.md): the player is told what was <b>seen</b> of a
/// run by an aircraft of theirs, by whom, and never what happened unseen.
/// <para>Cost: with no run reported on, one check a tick. The ground is looked over once as each comes down and once when the report is made.</para>
/// </summary>
public sealed class StrikeReports
{
    /// <summary>How long after the last is down the ground is looked at, ticks: the smoke of the bursts has thinned and she is not yet far off [authored].</summary>
    const int SettleTicks = 150;
    /// <summary>A gun's pass is given up on after this long without its end being told, ticks.</summary>
    const int LongestPassTicks = 1800;

    /// <summary>Given by the map part that makes this; not saved.</summary>
    readonly Map map;
    List<StrikeLook> looks = new();

    public StrikeReports(Map map) => this.map = map;

    public bool Idle => looks.Count == 0;

    public void ExposeData()
    {
        Scribe_Collections.Look(ref looks, "PhobosAttackRuns_Looks", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        looks ??= new List<StrikeLook>();
        looks.RemoveAll(look => look?.kind == null);
    }

    static bool Told(VehiclePawn? from) => from is { Faction.IsPlayer: true };

    /// <summary>One is about to burst here, or a shield has stopped it. Called before anything of it happens.</summary>
    public void ComesDown(StoreInAir store, PhobosStoreExtension figures, FlightPose at, IntVec3 cell, bool stopped)
    {
        if (!Told(store.from) || figures.kind is not { } kind) return;
        StrikeLook? look = looks.Find(one => one.from == store.from && one.kind == kind && !one.gun);
        if (look == null) looks.Add(look = New(store.from!, kind, gun: false));
        look.count++;
        (StrikeSeenBy by, StrikeUnseen why) = StrikeSight.Look(map, cell, store.from);
        if (by == StrikeSeenBy.Nobody) look.why = why;
        else
        {
            look.seen++;
            if (stopped) look.stopped++;
            look.by = StrikeSightRule.Better(look.by, by);
        }
        if (!stopped) look.Take(map, Reached(store, figures, at, cell));
        look.at = cell;
        look.due = Find.TickManager.TicksGame + SettleTicks;
        if (stopped || kind.shape != RunShape.Heavy || PhobosLargeBurst.Of(store.store) is not { } burst) return;
        look.treeCells = (float)burst.Reach(store.onGround).Flattened;
        look.trees = TreesIn(cell, look.treeCells);
    }

    /// <summary>How many trees stand within so many cells, none of those beneath a mountain.</summary>
    int TreesIn(IntVec3 at, float cells)
    {
        int count = 0;
        foreach (IntVec3 cell in Within(at, cells))
        {
            if (cell.GetPlant(map) is { def.plant.IsTree: true } && cell.GetRoof(map) is not { isThickRoof: true }) count++;
        }
        return count;
    }

    /// <summary>The map's cells within so many of one, however many: the game's own circle table ends at about 56.</summary>
    IEnumerable<IntVec3> Within(IntVec3 at, float cells)
    {
        foreach (IntVec3 cell in CellRect.CenteredOn(at, UnityEngine.Mathf.CeilToInt(cells)).ClipInsideMap(map))
        {
            if (cell.InHorDistOf(at, cells)) yield return cell;
        }
    }

    /// <summary>The first round of a gun's pass is about to leave: where they all will come down.</summary>
    public void Fires(VehiclePawn from, PhobosAttackRunKindDef kind, IReadOnlyCollection<IntVec3> cells, IntVec3 middle)
    {
        if (!Told(from)) return;
        looks.RemoveAll(one => one.from == from && one.gun);
        StrikeLook look = New(from, kind, gun: true);
        look.Take(map, cells);
        look.at = middle;
        look.due = Find.TickManager.TicksGame + LongestPassTicks;
        looks.Add(look);
    }

    /// <summary>A gun's pass is over, with so many fired.</summary>
    public void PassOver(VehiclePawn from, int fired)
    {
        if (looks.Find(one => one.from == from && one.gun && one.count == 0) is not { } look) return;
        look.count = fired;
        look.due = Find.TickManager.TicksGame + SettleTicks;
    }

    StrikeLook New(VehiclePawn from, PhobosAttackRunKindDef kind, bool gun) => new() { from = from, name = from.LabelShort, kind = kind, gun = gun };

    /// <summary>Every cell this one reaches: its blast, its strip of fire, or its bomblets' blasts.</summary>
    IEnumerable<IntVec3> Reached(StoreInAir store, PhobosStoreExtension figures, FlightPose at, IntVec3 cell)
    {
        var cells = new HashSet<IntVec3>();
        if (figures.kind!.shape == RunShape.Bomblets)
        {
            foreach (IntVec3 each in ReleaseLanding.Bomblets(at, figures)) cells.AddRange(GenRadial.RadialCellsAround(each, figures.blastRadius, useCenter: true));
            return cells;
        }
        if (figures.kind.shape == RunShape.Heavy && PhobosLargeBurst.Of(store.store) is { } burst) return Within(cell, (float)burst.Reach(store.onGround).Hurt);
        if (figures.blastRadius > 0f) cells.AddRange(GenRadial.RadialCellsAround(cell, figures.blastRadius, useCenter: true));
        if (figures.kind.shape == RunShape.Fire)
            foreach ((IntVec3 each, double _) in ReleaseLanding.Strip(map, at, figures, store.stripShare)) cells.Add(each);
        return cells;
    }

    /// <summary>Makes each report that is due. <paramref name="pending"/>: whether something of this aircraft's is still to come down or to burn.</summary>
    public void Tick(int now, Predicate<VehiclePawn?> pending)
    {
        for (int i = looks.Count - 1; i >= 0; i--)
        {
            StrikeLook look = looks[i];
            if (now < look.due) continue;
            if (!look.gun && pending(look.from))
            {
                look.due = now + SettleTicks;
                continue;
            }
            looks.RemoveAt(i);
            if (look.count > 0) Report(look);
        }
    }

    // ---- In words ----

    void Report(StrikeLook look)
    {
        (StrikeSeenBy by, StrikeUnseen why) = StrikeSight.Look(map, look.at, look.from);
        NamedArgument who = look.name.Named("VEHICLE");
        StrikeSeenBy best = StrikeSightRule.Better(look.by, by);
        var place = new TargetInfo(look.at, map);
        if (best == StrikeSeenBy.Nobody)
        {
            Tell("PhobosStrike_Unseen".Translate(who, Why(why).Named("WHY")).Resolve(), place);
            if (Seen.Wants("aircraft.strike-unseen", look.from, why.ToString()))
                Seen.Note("aircraft.strike-unseen", look.from, look.kind!.defName, why.ToString(), new List<KeyValuePair<string, double>> { new("count", look.count), new("seen", look.seen) });
            return;
        }
        int destroyed = 0, burning = 0, halted = 0, down = 0;
        foreach (Thing thing in look.buildings)
        {
            if (Gone(thing)) destroyed++;
            else if (thing.IsBurning()) burning++;
        }
        foreach (Thing thing in look.vehicles)
            if (Gone(thing) || thing is VehiclePawn { CanMove: false }) halted++;
        foreach (Thing thing in look.people)
            if (Gone(thing) || thing is Pawn { Dead: true } or Pawn { Downed: true }) down++;
        string result;
        if (by == StrikeSeenBy.Nobody) result = "PhobosStrike_ResultUnseen".Translate(Why(why).Named("WHY")).Resolve();
        else
        {
            var parts = new List<string>();
            Part(parts, "PhobosStrike_Destroyed", destroyed);
            Part(parts, "PhobosStrike_Burning", burning);
            Part(parts, "PhobosStrike_Halted", halted);
            Part(parts, "PhobosStrike_Down", down);
            if (look.trees > 0) Part(parts, "PhobosStrike_Trees", look.trees - TreesIn(look.at, look.treeCells));
            result = parts.Count == 0 ? "PhobosStrike_ResultNone".Translate().Resolve() : "PhobosStrike_Result".Translate(parts.ToCommaList().Named("PARTS")).Resolve();
        }
        NamedArgument count = look.count.Named("COUNT"), units = look.kind!.unitsLabel.Named("UNITS");
        string fell = look.gun ? "PhobosStrike_Fired".Translate(count, units, look.kind.goneLabel.Named("GONE")).Resolve()
            : (look.stopped > 0 ? "PhobosStrike_FellStopped" : "PhobosStrike_Fell").Translate(look.seen.Named("SEEN"), count, units, look.stopped.Named("STOPPED")).Resolve();
        Tell("PhobosStrike_Seen".Translate(who, ("PhobosStrike_How" + best).Translate().Named("HOW"), fell.Named("FELL"), result.Named("RESULT")).Resolve(), place);
        if (!Seen.Wants("aircraft.strike-seen", look.from, best.ToString())) return;
        Seen.Note("aircraft.strike-seen", look.from, look.kind.defName, best.ToString(), new List<KeyValuePair<string, double>>
        {
            new("count", look.count), new("seen", look.seen), new("unseen", look.gun ? 0 : look.count - look.seen), new("destroyed", destroyed), new("burning", burning),
            new("halted", halted), new("down", down), new("left", by == StrikeSeenBy.Nobody ? 0 : 1),
        });
    }

    /// <summary>Whether it is no more: destroyed, or lost from a save because it was. Packed up or carried off counts as gone too.</summary>
    static bool Gone(Thing? thing) => thing is null or { Destroyed: true };

    static void Part(List<string> parts, string key, int count)
    {
        if (count > 0) parts.Add(key.Translate(count.Named("COUNT")).Resolve());
    }

    static string Why(StrikeUnseen why) => ("PhobosStrike_Why" + why).Translate().Resolve();

    static void Tell(string text, TargetInfo place) => Messages.Message(text, new LookTargets(place), MessageTypeDefOf.NeutralEvent);
}

/// <summary>A gun's pass, watched for its report (Framework 0.940.0; JS15).</summary>
public partial class CompPhobosFlight
{
    /// <summary>The first round of this pass is about to leave: what stands where they will all come down is noted.</summary>
    void WatchGunPass(AttackRun r, PhobosAttackRunKindDef kind, FlightPose line, GunLinePlan plan, float height)
    {
        if (Vehicle.Faction is not { IsPlayer: true } || MapComponent_PhobosAttackRuns.Of(Vehicle.Map) is not { } runs) return;
        var cells = new HashSet<IntVec3>();
        for (int i = 0; i < r.rounds; i++) cells.Add(GunLineLanding.Where(Vehicle.Map, line, plan, kind, height, i).Cell);
        runs.Reports.Fires(Vehicle, kind, cells, GunLineLanding.Where(Vehicle.Map, line, plan, kind, height, r.rounds / 2).Cell);
    }

    void GunPassOver(AttackRun r)
    {
        if (Vehicle.Spawned && r is { fired: > 0, drops.Count: 0 }) MapComponent_PhobosAttackRuns.Of(Vehicle.Map)?.Reports.PassOver(Vehicle, r.fired);
    }
}

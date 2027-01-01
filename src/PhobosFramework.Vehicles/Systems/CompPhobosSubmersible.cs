using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Phobos.VehicleSystems;

[DefOf]
public static class SubmersibleDefOf
{
    public static VehicleStatDef Phobos_DiveEndurance = null!;
    public static VehicleStatDef Phobos_DiveControl = null!;
    public static HediffDef Phobos_StaleAir = null!;
    public static VehicleStatDef Phobos_DiveBottoming = null!;
    public static VehicleStatDef Phobos_DiveStaleAirRate = null!;

    static SubmersibleDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SubmersibleDefOf));
}

/// <summary>Makes a Sea vehicle a submersible. Every figure is authored for play; the design record says why each is what it is (docs/development/submarine-framework.md).</summary>
public class CompProperties_PhobosSubmersible : VehicleCompProperties
{
    /// <summary>Plays once at the hull when watchers spot it; null for silence.</summary>
    public SoundDef? spottedSound;
    /// <summary>How long the tanks take to flood.</summary>
    public float diveSeconds = 15f;
    /// <summary>How long the tanks take to blow.</summary>
    public float surfaceSeconds = 10f;
    /// <summary>Below this share of Phobos_DiveControl it will not dive, and a boat already down comes up.</summary>
    public float controlFloor = 0.5f;
    /// <summary>The share of a full reserve it must hold before it will dive.</summary>
    public float minimumReserveShare = 0.1f;
    /// <summary>How many times faster the reserve goes while it is moving.</summary>
    public float moveBurnFactor = 3f;
    /// <summary>Hours of reserve won back per hour on the surface.</summary>
    public float rechargeFactor = 4f;
    /// <summary>The kinds of damage that carry through water to a boat that is under. Empty or missing means explosions.</summary>
    public List<DamageDef>? damageThatReaches;
    /// <summary>The share of such a hit that gets through.</summary>
    public float damageFactor = 0.5f;
    /// <summary>Water deep enough to dive in, besides the water nobody can wade.</summary>
    public List<TerrainDef>? alsoDeepEnough;
    /// <summary>Whether this design is small enough to hide in chest-deep water and, on the world map, in rivers. A midget boat would say yes.</summary>
    public bool divesInChestDeepWater;
    /// <summary>Turrets, by key, that may fire from below, such as torpedo tubes. Every other turret is held while under.</summary>
    public List<string>? turretsThatFireBelow;
    /// <summary>How far away, in cells, anyone can spot a hull that is under.</summary>
    public float spotRange = 25f;
    /// <summary>No longer read (Framework 0.729.0: spotting is an exposure, never a chance; SF9); kept so an older Def that sets it still loads.</summary>
    public float spotChance = 0.02f;
    /// <summary>What one look by one watcher right above the hull adds to its exposure, about every four seconds; at 1 it is spotted (Framework 0.729.0;
    /// SF9; authored: ten such looks, about forty seconds, by one watcher on top of a still hull in daylight).</summary>
    public float exposurePerLook = 0.1f;
    /// <summary>The share of its exposure a hull loses at a look in which nobody sees it (authored).</summary>
    public float exposureFade = 0.25f;
    /// <summary>For a hull with a ladder: the deepest it can be seen from above, in metres (authored: 20, periscope depth). A hull with no ladder can be seen at any depth, as before.</summary>
    public float seenToMetres = 20f;
    /// <summary>How many times easier it is to spot on the move.</summary>
    public float movingSpotFactor = 3f;
    /// <summary>How many times easier a hull with a ladder is to see while it snorkels (Framework 0.807.0; FX23 of docs/development/more-effects.md, the
    /// owner's card fx-feather-seen): the haze of its exhaust over the water. Authored [A], a figure to revise.</summary>
    public float snorkelSpotFactor = 2f;
    /// <summary>Where its masts stand, as a share of half its length ahead of its middle (behind, negative): the periscope's feather and the snorkel's
    /// exhaust are drawn from there (Framework 0.807.0, FX21 and FX23). Authored [A]: 0, amidships, as a middle of what boats do.</summary>
    public float mastsForwardShare;
    /// <summary>What is left of a watcher's sight on the darkest night, as a share of daylight.</summary>
    public float darkSpotFloor = 0.5f;
    /// <summary>How noisy and easy to see this design is: below 1 is quieter. An upgrade or a small hull would lower it.</summary>
    public float noise = 1f;
    /// <summary>How long watchers follow a hull after last spotting it.</summary>
    public float trackedSeconds = 30f;
    /// <summary>How fast the crew's stale air builds, per hour, once they stay down with nothing left. The body clears a tenth an hour, so the default gains a fifth an hour.</summary>
    public float staleAirPerHour = 0.3f;
    /// <summary>The share of its health the bottoming gear needs before the boat can settle on it.</summary>
    public float settleFloor = 0.5f;
    /// <summary>How much of the usual reserve a boat burns while settled on the bottom.</summary>
    public float settledBurnFactor = 0.5f;
    /// <summary>How much of its usual noise a boat makes while settled on the bottom.</summary>
    public float settledNoiseFactor = 0.25f;
    /// <summary>The depths this hull can hold (Framework 0.729.0; docs/development/submarine-finding-and-depth.md, SF1). None: two rungs, the surface and
    /// <see cref="underDepthMetres"/>, as every hull had before, with no floor read.</summary>
    public PhobosDepthLadderDef? depthLadder;
    /// <summary>How deep the hull of a design with no ladder is while under, in metres, for what compares depths (authored: 10 m).</summary>
    public float underDepthMetres = 10f;
    /// <summary>The deepest it may go with its pressure hull whole, in metres; a damaged hull's limit is this times the part's health. 0: no limit of its own.</summary>
    public float testDepthMetres;
    /// <summary>How fast it changes depth, in metres a second. 0: a whole dive to its deepest rung takes <see cref="diveSeconds"/>, and a whole rise <see cref="surfaceSeconds"/>.</summary>
    public float diveRateMetresPerSecond;
    /// <summary>The key of the part whose health sets the hull's limit. None: the weakest part that keeps it trimmed.</summary>
    public string? pressureHullPart;
    /// <summary>How loud it is at its best speed, in dB, for the sums of finding (Framework 0.729.0; SF8; authored, no real boat's figure). Slower is
    /// quieter by the speed law, and lying on the bottom quieter still.</summary>
    public float sourceLevelDb = 130f;
    /// <summary>The slowest share of its best speed its speed order may ask for (Framework 0.731.0; SF5's slider), a hull with a depth ladder only. Authored:
    /// the sums' creep speed.</summary>
    public float slowestSpeedShare = 0.1f;
    /// <summary>The thickest ice it can break coming up, in metres (Framework 0.731.0; SF15). 0: none, so under sea ice it comes up only where the ice
    /// has thawed. Authored per hull: the often-quoted 2.5 m for the Typhoon's sail is unverified.</summary>
    public float iceBreakingMetres;

    public CompProperties_PhobosSubmersible() => compClass = typeof(CompPhobosSubmersible);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (depthLadder == null && underDepthMetres <= 0f) yield return "underDepthMetres must be above 0";
        if (depthLadder is { Count: >= 2 } && testDepthMetres > 0f && testDepthMetres < depthLadder.rungs[1].depthMetres) yield return "testDepthMetres is shallower than the ladder's first rung under";
    }
}

/// <summary>
/// A boat that can go under. Vehicle Framework has no depth, so a dive is a state of ours (docs/development/submarine-framework.md): the hull stays where it is, is drawn as a shadow, cannot be
/// seen or shot at, and cannot fire or land anyone. It runs on a reserve of air and charge that the surface refills. The state lives on the vehicle, so it travels in a caravan.
/// </summary>
public class CompPhobosSubmersible : VehicleComp
{
    const float TicksPerSecond = 60f;
    const float Unset = -1f;
    const int NeverRun = -1;

    DivePhase phase = DivePhase.Surfaced;
    int phaseStartTick;
    float reserve = Unset;
    int lastAdvanceTick = NeverRun;
    int trackedUntilTick;
    bool spottedTold;
    bool stayDown;
    bool lostTold;
    bool settled;
    float speedShare = 1f;
    /// <summary>The order to rig for quiet (SF7, Framework 0.734.0): saved, as an order is.</summary>
    bool riggedQuiet;
    /// <summary>How many ranks her batteries' shedding has out (SF6), from the last reading: worked out again at each look, not saved.</summary>
    int shedDepth;
    /// <summary>A loud moment for the next look of the sums (SF16): until this tick, at this level. Not saved: it lasts at most an hour.</summary>
    int loudUntilTick;
    double loudDb = double.NegativeInfinity;
    /// <summary>Whether the crew has been told it is held under the ice. Not saved: told again at most once after a load.</summary>
    bool trappedTold;
    // How near the watchers on its map are to spotting it, 0 to 1 (SF9). Not saved: it fades within a minute, and a load starts it at nothing.
    double exposure;
    // Whether it snorkels now (FX23): charging under with its masts up, by a plant that burns air. Worked out again at each rare tick, not saved,
    // so the looks read a field rather than the batteries each pass.
    bool snorkelling;
    // Where it is on its depth ladder, or the rung it is moving from, and the rung it is moving to (Framework 0.729.0). Read from the old phase
    // in a save made before them: a missing key loads as UnsetRung.
    int rung;
    int targetRung;
    const int UnsetRung = -1;
    // The ladder's rungs as the rule reads them: worked out again from the Def, never saved.
    List<LadderRung>? rungRules;

    public CompProperties_PhobosSubmersible Props => (CompProperties_PhobosSubmersible)props;
    public DivePhase Phase => phase;
    /// <summary>Whether it is out of sight: at a hidden rung, or moving between two hidden rungs.</summary>
    public bool Hidden => DepthLadderRule.Hidden(RungAt(rung), RungAt(targetRung), MovingRungs);
    /// <summary>Whether it is on its way down or already under: any rung below the surface is its goal.</summary>
    public bool Down => targetRung > 0;
    /// <summary>The rung it is at, or moving from, shallowest 0.</summary>
    public int Rung => rung;
    /// <summary>The rung it is at, or moving to.</summary>
    public int TargetRung => targetRung;
    /// <summary>Whether it is moving between rungs now.</summary>
    public bool MovingRungs => rung != targetRung;
    /// <summary>Whether her tubes may fire now (docs/development/strategic-submarine-tubes.md, TB13): on the surface, or held at a rung the
    /// ladder marks for launching; never while changing depth.</summary>
    public bool TubesMayLaunch => !MovingRungs && LaunchRung;

    /// <summary>Whether the depth it is at, or is going to, is one its tubes launch from (Framework 0.852.0).</summary>
    public bool LaunchRung => targetRung == 0 || RungAt(targetRung).Launch;
    /// <summary>Its ladder, or null for the two-rung default.</summary>
    public PhobosDepthLadderDef? Ladder => Props.depthLadder is { Count: >= 2 } ladder ? ladder : null;
    /// <summary>How many rungs it has.</summary>
    public int RungCount => Rungs.Count;

    IReadOnlyList<LadderRung> Rungs => rungRules ??= Ladder is { } ladder
        ? ladder.Rules.ToList()
        : new List<LadderRung> { new(0, hidden: false, masts: true), new(Props.underDepthMetres, hidden: true) };
    int LastRung => Rungs.Count - 1;
    LadderRung RungAt(int index) => Rungs[System.Math.Clamp(index, 0, LastRung)];
    /// <summary>The rung it is at now, for what depends on where it is (her posts, PE2).</summary>
    public LadderRung RungNow => RungAt(rung);
    /// <summary>A rung by index, held to the ladder.</summary>
    public LadderRung RungOf(int index) => RungAt(index);
    /// <summary>The depth of a rung, in metres.</summary>
    public float DepthOf(int index) => (float)RungAt(index).DepthMetres;
    /// <summary>What players read for a rung: its label from the ladder, or the old words for the two-rung default.</summary>
    public string RungLabel(int index) => Ladder is { } ladder
        ? ladder.rungs[System.Math.Clamp(index, 0, LastRung)].label
        : (index <= 0 ? "PhobosSubmersible_PhaseSurfaced" : "PhobosSubmersible_PhaseUnder").Translate().Resolve();

    /// <summary>The health that sets its limit: the named pressure hull part's, or the weakest of the parts that keep it trimmed.</summary>
    float PressureHullHealth
    {
        get
        {
            if (Props.pressureHullPart != null && Vehicle.statHandler.components.FirstOrDefault(c => c.props.key == Props.pressureHullPart) is { } named) return named.HealthPercent;
            return Vehicle.statHandler.components.Where(c => c.props.categories?.Contains(SubmersibleDefOf.Phobos_DiveControl) ?? false).Select(c => c.HealthPercent).DefaultIfEmpty(1f).Min();
        }
    }

    /// <summary>How deep it may go now, in metres: its test depth times its pressure hull's health.</summary>
    public double HullLimit => DepthLadderRule.HullLimit(Props.testDepthMetres, PressureHullHealth);

    /// <summary>The floor here, in metres, and the deepest rung the water allows whatever its floor (chest-deep water holds only the upper rungs).
    /// A design with no ladder reads no floor, as before.</summary>
    (double floor, int cap) WaterHere()
    {
        if (Ladder is not { } ladder) return (DepthLadderRule.NoFloor, LastRung);
        int shallowCap = System.Math.Clamp(ladder.chestDeepRungs - 1, 0, LastRung);
        if (Vehicle.Spawned)
        {
            ReadWaterUnder();
            return (SeaFloor.AtTile(Vehicle.Map.Tile), waterAnyWadeable ? shallowCap : LastRung);
        }
        if (Caravan is not { } caravan) return (DepthLadderRule.NoFloor, LastRung);
        return Find.WorldGrid[caravan.Tile].WaterCovered ? (SeaFloor.AtTile(caravan.Tile), LastRung) : (DepthLadderRule.NoFloor, shallowCap);
    }

    /// <summary>The floor under her here, metres, or <see cref="DepthLadderRule.NoFloor"/> where none is known (Framework 0.880.0, LS3).</summary>
    internal double FloorHere => WaterHere().floor;

    /// <summary>Whether the water here is deep enough to go down in, so a hull lost here goes to the bottom (LS5).</summary>
    internal bool OverDeepWater => WaterHidesHere;

    /// <summary>The health of what holds the sea out, 0 to 1.</summary>
    internal double HullHealth => PressureHullHealth;

    bool WaterHidesHere => Vehicle.Spawned ? DeepEnoughHere : Caravan is { } caravan && TileDeepEnough(caravan);

    /// <summary>The deepest rung it may hold here now: none below the surface where the water hides no hull, else what the floor, the water and its hull allow.</summary>
    public int DeepestRungHere()
    {
        if (!WaterHidesHere) return 0;
        (double floor, int cap) = WaterHere();
        return System.Math.Min(System.Math.Min(cap, WornCap), DepthLadderRule.DeepestUsable(Rungs, floor, Ladder?.keelClearanceMetres ?? 0f, HullLimit));
    }

    /// <summary>The deepest rung her worn systems leave her (Framework 0.935.0; YD18): all of them while nothing is worn, and never less than her first
    /// rung below the surface, so a worn boat can still hide and come home. Her hull's own limit is another matter and stays as it was.</summary>
    int WornCap => HullUpkeepRule.DeepestAfterLoss(LastRung, HullFaults.Of(Vehicle).RungsLost);

    /// <summary>Why this rung cannot be held here, or null.</summary>
    string? ReachRefusal(int index)
    {
        if (index <= 0) return null;
        if (!WaterHidesHere) return Shallow;
        (double floor, int cap) = WaterHere();
        if (index > cap) return Shallow;
        if (index > WornCap)
        {
            if (Seen.Wants("vehicles.hull-refit.depth-lost", Vehicle)) Seen.Note("vehicles.hull-refit.depth-lost", Vehicle, RungLabel(index), null, new[] { new KeyValuePair<string, double>("deepest", WornCap) });
            return "PhobosHullYard_RefuseRungWorn".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(index).Named("RUNG"), RungLabel(WornCap).Named("DEEPEST")).Resolve();
        }
        return DepthLadderRule.Bar(DepthOf(index), floor, Ladder?.keelClearanceMetres ?? 0f, HullLimit) switch
        {
            RungBar.Floor => "PhobosSubmersible_RefuseRungFloor".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(index).Named("RUNG"), floor.ToString("0").Named("FLOOR")).Resolve(),
            RungBar.Hull => "PhobosSubmersible_RefuseRungHull".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(index).Named("RUNG"), HullLimit.ToString("0").Named("LIMIT")).Resolve(),
            _ => null,
        };
    }

    /// <summary>Whether it is under the surface at all, for its reserve and its air.</summary>
    bool Under => DepthLadderRule.Under(RungAt(rung), RungAt(targetRung), MovingRungs);

    /// <summary>The phase its reserve burns by: under at any rung below the surface, recharging only steady on the surface.</summary>
    DivePhase ReservePhase => Under ? DivePhase.Submerged : MovingRungs ? DivePhase.Diving : DivePhase.Surfaced;

    /// <summary>The phase its rungs make: on the surface, going down, coming up, or holding a rung under.</summary>
    DivePhase PhaseNow => !MovingRungs ? (rung == 0 ? DivePhase.Surfaced : DivePhase.Submerged) : targetRung > rung ? DivePhase.Diving : DivePhase.Surfacing;
    /// <summary>Whether watchers know where this hull is: only then can it be seen or aimed at.</summary>
    public bool Tracked => Hidden && DiveRule.Tracked(Find.TickManager.TicksGame, trackedUntilTick);
    /// <summary>Whether the player may be shown that it is followed: always for another side's hull, which the player's own people follow; for the
    /// player's own, only once its crew has been told, by a way a crew could know (SF14).</summary>
    public bool FollowedAsKnown => Tracked && (Vehicle.Faction != Faction.OfPlayer || spottedTold);
    /// <summary>Whether the crew has been told to stay under after the air and charge run out.</summary>
    public bool StayDown => stayDown;
    /// <summary>Whether it is resting on the bottom, using less and harder to find, but unable to move until it lifts off.</summary>
    public bool Settled => settled;
    /// <summary>Whether it has gear to settle on at all. An upgrade fits it; a design may be built with it.</summary>
    public bool HasBottomingGear => Vehicle.GetStatValue(SubmersibleDefOf.Phobos_DiveBottoming) > 0f;
    /// <summary>Whether it has been ordered to stay and nobody aboard can change that. A later piece of equipment could raise it; nothing aboard can.</summary>
    public bool Lost => DiveRule.Lost(Down ? DivePhase.Submerged : DivePhase.Surfaced, Vehicle.HasEnoughOperators, HeldDown);
    /// <summary>Her reserve from real batteries, where a host gives one (SF5): null for a hull that keeps the endurance stat, as every hull did before.</summary>
    public DiveReserveReading? Batteries => DiveReserves.Read(Vehicle);

    /// <summary>Hours of reserve when full: the endurance stat, or for a hull on real batteries what its charge would give at today's draw, full.</summary>
    public float Capacity => Batteries is { } b ? (float)System.Math.Min(MaxShownHours, b.HoursLeft / System.Math.Max(0.01, b.ChargeShare)) : Vehicle.GetStatValue(SubmersibleDefOf.Phobos_DiveEndurance);

    /// <summary>Hours of reserve left: the reserve's own sum, or for a hull on real batteries its charge over its draw (SF5).</summary>
    public float Reserve => Batteries is { } b ? (float)System.Math.Min(MaxShownHours, b.HoursLeft) : reserve < 0f ? Capacity : reserve;

    /// <summary>The most hours a reserve on real batteries shows: past this it is as good as unending [A].</summary>
    const double MaxShownHours = 9999;

    /// <summary>Whether it is rigged for quiet.</summary>
    public bool RiggedQuiet => riggedQuiet;

    /// <summary>Rigs it for quiet, or lifts the order (SF7), and says so: her computers, generators and other loud machines go off (on her rooms, through
    /// their host, which keeps the generators running while her charge is low), her speed is held at creep, and the sums hear her quieter.</summary>
    public void SetRiggedQuiet(bool on)
    {
        if (SurfaceRefusal() is { } refused)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        riggedQuiet = on;
        // Said before her rooms say what they did about it.
        Tell((on ? "PhobosSubmersible_ToldQuiet" : "PhobosSubmersible_ToldQuietLifted").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
        DiveReserves.Quiet(Vehicle, on);
        SyncSounds();
        if (on && Seen.Wants("submersible.rigged-quiet", Vehicle)) Seen.Note("submersible.rigged-quiet", Vehicle, Vehicle.def.defName);
    }
    float Control => Vehicle.GetStatValue(SubmersibleDefOf.Phobos_DiveControl);
    VehicleCaravan? Caravan => Vehicle.GetVehicleCaravan();
    bool Moving => VehicleMotion.Moving(Vehicle);
    /// <summary>How long the move under way takes: its metres over the hull's dive rate, or for a hull with no rate, a whole dive in its diving or surfacing time.</summary>
    int TicksToMove
    {
        get
        {
            double rate = Props.diveRateMetresPerSecond > 0f ? Props.diveRateMetresPerSecond : DepthLadderRule.RateFor(DepthOf(LastRung), targetRung > rung ? Props.diveSeconds : Props.surfaceSeconds);
            return (int)(DepthLadderRule.MoveSeconds(DepthOf(rung), DepthOf(targetRung), rate) * TicksPerSecond);
        }
    }

    /// <summary>Whether damage of this kind carries through water to the hull.</summary>
    bool Reaches(DamageDef def) => Props.damageThatReaches.NullOrEmpty() ? def == DamageDefOf.Bomb : Props.damageThatReaches!.Contains(def);

    /// <summary>Water deep enough to hide a hull: what nobody can wade, or what the design adds.</summary>
    bool DeepEnough(TerrainDef terrain) => DiveRule.DeepEnough(terrain.IsWater, terrain.passability == Traversability.Impassable, terrain.pathCost, Props.divesInChestDeepWater) || (Props.alsoDeepEnough?.Contains(terrain) ?? false);

    bool DeepEnoughHere
    {
        get
        {
            ReadWaterUnder();
            return waterAllDeep;
        }
    }

    // What the water under its footprint allows, kept until it moves or a rare tick passes (the fault-read of 16 Dec 2026, C10): a 9 by 45 hull
    // reads 405 cells, and its pane, its buttons and its rare tick each ask. A cache, not saved: worked out again on first use.
    int waterTick = NeverRun;
    CellRect waterRect;
    Map? waterMap;
    bool waterAllDeep;
    bool waterAnyWadeable;

    void ReadWaterUnder()
    {
        Map map = Vehicle.Map;
        CellRect rect = Vehicle.OccupiedRect();
        int now = Find.TickManager.TicksGame;
        if (waterTick != NeverRun && now >= waterTick && now - waterTick < GenTicks.TickRareInterval && waterMap == map && waterRect == rect) return;
        bool allDeep = true, anyWadeable = false;
        foreach (IntVec3 cell in rect)
        {
            if (!cell.InBounds(map))
            {
                allDeep = false;
                continue;
            }
            TerrainDef terrain = cell.GetTerrain(map);
            if (allDeep && !DeepEnough(terrain)) allDeep = false;
            if (terrain.passability != Traversability.Impassable) anyWadeable = true;
        }
        (waterTick, waterRect, waterMap, waterAllDeep, waterAnyWadeable) = (now, rect, map, allDeep, anyWadeable);
    }

    /// <summary>Open water hides a caravan, and so does a river for a design small enough to use one.</summary>
    bool TileDeepEnough(VehicleCaravan caravan)
    {
        var tile = Find.WorldGrid[caravan.Tile];
        return tile.WaterCovered || (Props.divesInChestDeepWater && tile is SurfaceTile { Rivers.Count: > 0 });
    }

    /// <summary>The worst of the parts that keep it trimmed, for telling the player which one to mend.</summary>
    string WeakestPartLabel => Vehicle.statHandler.components
        .Where(c => c.props.categories?.Contains(SubmersibleDefOf.Phobos_DiveControl) ?? false)
        .OrderBy(c => c.HealthPercent).FirstOrDefault()?.props.label ?? Vehicle.LabelShort;

    string Shallow => "PhobosSubmersible_RefuseShallow".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    /// <summary>Why it will not dive now, or null.</summary>
    public string? DiveRefusal()
    {
        if (phase != DivePhase.Surfaced) return "PhobosSubmersible_RefuseNotSurfaced".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (!Vehicle.HasEnoughOperators) return "PhobosSubmersible_RefuseCrew".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Control < Props.controlFloor) return "PhobosSubmersible_RefusePart".Translate(WeakestPartLabel.Named("PART")).Resolve();
        if (!DiveRule.EnoughToDive(Reserve, Capacity, Props.minimumReserveShare)) return "PhobosSubmersible_RefuseReserve".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        // A hull with rooms (Framework 0.782.0): her weight, trim and list refuse a dive, and nothing else of her budgets ever does.
        if (HullRooms.DiveRefusal(Vehicle) is { } loaded) return loaded;
        if (DeepestRungHere() > 0 && HerWatch.DiveRefusal(Vehicle, RungAt(1)) is { } hands) return hands;
        return DeepestRungHere() > 0 ? null : ReachRefusal(1) ?? Shallow;
    }

    /// <summary>Why it will not go to this rung now, or null: the surface is asked as surfacing is, a rung under as diving is, but from any rung.</summary>
    public string? GoRefusal(int index)
    {
        if (index == targetRung) return "PhobosSubmersible_RefuseAtRung".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(index).Named("RUNG")).Resolve();
        if (SurfaceRefusal() is { } stuck) return stuck;
        if (IceRefusal(index) is { } iced) return iced;
        if (index <= 0) return null;
        if (!Vehicle.HasEnoughOperators) return "PhobosSubmersible_RefuseCrew".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Control < Props.controlFloor) return "PhobosSubmersible_RefusePart".Translate(WeakestPartLabel.Named("PART")).Resolve();
        if (!Down && !DiveRule.EnoughToDive(Reserve, Capacity, Props.minimumReserveShare)) return "PhobosSubmersible_RefuseReserve".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (!Down && HullRooms.DiveRefusal(Vehicle) is { } loaded) return loaded;
        // Deeper than she is, with nobody of hers able to stand the helm or the ballast panel there (Framework 0.817.0, PE11): she holds her depth.
        if (index > rung && HerWatch.DiveRefusal(Vehicle, RungAt(index)) is { } hands) return hands;
        return ReachRefusal(index);
    }

    /// <summary>Takes it to a rung, or says why not. The one way an order for a depth reaches the vehicle.</summary>
    public bool TryGoTo(int index)
    {
        index = System.Math.Clamp(index, 0, LastRung);
        string? refused = GoRefusal(index);
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return false;
        }
        if (index == 0)
        {
            Surface();
            return true;
        }
        MoveTo(index);
        Tell("PhobosSubmersible_ToldGoingTo".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(index).Named("RUNG"), DepthOf(index).ToString("0").Named("DEPTH")).Resolve(), MessageTypeDefOf.SilentInput);
        return true;
    }

    IEnumerable<VehicleComponent> BottomingParts => Vehicle.statHandler.components.Where(c => c.props.categories?.Contains(SubmersibleDefOf.Phobos_DiveBottoming) ?? false);

    /// <summary>Why it will not settle now, or null. Part damage is read directly, so a design need not route it through the stat.</summary>
    public string? SettleRefusal()
    {
        if (phase != DivePhase.Submerged) return "PhobosSubmersible_RefuseSettleNotUnder".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Moving) return "PhobosSubmersible_RefuseSettleMoving".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Ladder != null && MovingRungs) return "PhobosSubmersible_RefuseSettleNotUnder".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Ladder != null && WaterHere().floor is var floor && !DepthLadderRule.BottomInReach(floor, HullLimit))
            return "PhobosSubmersible_RefuseSettleTooDeep".Translate(Vehicle.LabelShort.Named("VEHICLE"), floor.ToString("0").Named("FLOOR"), HullLimit.ToString("0").Named("LIMIT")).Resolve();
        VehicleComponent? worst = BottomingParts.OrderBy(c => c.HealthPercent).FirstOrDefault();
        return DiveRule.CanSettle(phase, Moving, worst?.HealthPercent ?? 1f, Props.settleFloor) ? null : "PhobosSubmersible_RefusePart".Translate((worst?.props.label ?? Vehicle.LabelShort).Named("PART")).Resolve();
    }

    /// <summary>Settles it on the bottom or lifts it off, or says why not. The one way an order to settle reaches the vehicle.</summary>
    public void ToggleSettled()
    {
        if (settled)
        {
            settled = false;
            if (HeardAboard) VehicleWorkSounds.Play(Vehicle, "LiftOff", "Settle");
            Tell("PhobosSubmersible_ToldLiftOff".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
            return;
        }
        string? refused = SettleRefusal();
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        settled = true;
        if (HeardAboard) VehicleWorkSounds.Play(Vehicle, "Settle");
        Tell("PhobosSubmersible_ToldSettled".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
    }

    /// <summary>A boat on the bottom has to lift off before it can be sent anywhere. The game's own way to refuse an order to move.</summary>
    public override AcceptanceReport CanMove(FloatMenuContext context) => SettledRefusal is { } refused ? refused : base.CanMove(context);

    /// <summary>Why a settled boat will not move, or null; also asked by MoveRefusals for orders that bypass the float menu.</summary>
    public string? SettledRefusal => settled ? "PhobosSubmersible_RefuseMoveSettled".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>Why it cannot be brought up or have its orders changed, or null.</summary>
    public string? SurfaceRefusal() => Lost ? "PhobosSubmersible_RefuseLost".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve() : null;

    /// <summary>Why a boat that is going or gone must come up now, or null.</summary>
    string? MustComeUp()
    {
        if (DiveRule.EmptyForcesUp(Reserve, stayDown)) return "PhobosSubmersible_UpEmpty".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        // On real batteries she rises to charge at the floor, before she is flat (SF6), unless told to stay down.
        if (Batteries is { } b && BoatReserveRule.MustRiseToCharge(b.ChargeShare, b.Charging, stayDown))
            return "PhobosSubmersible_UpToCharge".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        // Nobody left to work the boat: the tanks blow by themselves, unless its orders were to stay down. Then it is lost with all hands, which is the player's decision to make.
        if (DiveRule.CrewLossForcesUp(Vehicle.HasEnoughOperators, stayDown)) return "PhobosSubmersible_UpCrew".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (Control < Props.controlFloor) return "PhobosSubmersible_UpPart".Translate(Vehicle.LabelShort.Named("VEHICLE"), WeakestPartLabel.Named("PART")).Resolve();
        // A boat on the world map with no caravan has nowhere to be judged, so it is left where it is, as before.
        if (!Vehicle.Spawned && Caravan == null) return null;
        return DeepestRungHere() > 0 ? null : "PhobosSubmersible_UpShallow".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>A hull whose rung the sea or its own damage no longer allows rises to the deepest rung that is, and says why.</summary>
    void HoldToReach()
    {
        if (Ladder == null || !Down || (!Vehicle.Spawned && Caravan == null)) return;
        int deepest = DeepestRungHere();
        if (deepest <= 0 || targetRung <= deepest || IceRefusal(deepest) != null) return;
        string because = ReachRefusal(targetRung) ?? "";
        MoveTo(deepest);
        Tell("PhobosSubmersible_UpToRung".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(deepest).Named("RUNG"), because.Named("WHY")).Resolve(), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>Starts a move to a rung. A move broken off part way starts again from the deeper of its two rungs going up, and the shallower going down, so it never
    /// arrives sooner than it should.</summary>
    void MoveTo(int to)
    {
        int from = !MovingRungs ? rung : to < targetRung ? System.Math.Max(rung, targetRung) : System.Math.Min(rung, targetRung);
        // Diving and surfacing are seen from outside anyway; what happens under the water is heard only aboard the player's own boats.
        if (to > from && !(MovingRungs && targetRung > rung)) VehicleWorkSounds.Play(Vehicle, "Dive");
        // Framework 0.1071.0 (slice sfx-s2): the tanks vent only as it leaves the surface.
        if (to > from && from == 0 && !MovingRungs) VehicleWorkSounds.Play(Vehicle, "Ballast");
        if (to < from && !(MovingRungs && targetRung < rung)) VehicleWorkSounds.Play(Vehicle, "Surface");
        rung = from;
        targetRung = to;
        phase = PhaseNow;
        phaseStartTick = Find.TickManager.TicksGame;
        settled = false;
        if (!Hidden) LoseWatchers();
        SyncHidden();
    }

    /// <summary>Nobody is following it any more, because it is in plain sight or has left the map. Nothing to tell the player.</summary>
    void LoseWatchers()
    {
        trackedUntilTick = 0;
        spottedTold = false;
    }

    /// <summary>Watchers know where this hull is, for a while. The one way a hull becomes spotted, so sonar and the like can call it too. Its crew
    /// is told only when the way it was found is one a crew could know (SF14): quiet eyes and a silent listener tell it nothing. <paramref name="by"/>: whose they are,
    /// where that is known (Framework 0.970.0): a boat with missiles is then known to that side (<see cref="KnownArms"/>, WM2).</summary>
    public void Spot(FoundBy way, Faction? by = null)
    {
        if (!Hidden) return;
        if (by != null)
            KnownArms.Locate(by, Vehicle, way switch
            {
                FoundBy.Pinged => KnowledgeDefOf.PhobosFramework_WayPinged,
                FoundBy.Heard => FrameworkSeaDefOf.PhobosFramework_WayHeardAtSea,
                _ => KnowledgeDefOf.PhobosFramework_WaySeenAtSea,
            }, FindingRule.CrewKnows(way));
        trackedUntilTick = Find.TickManager.TicksGame + (int)(Props.trackedSeconds * TicksPerSecond);
        if (spottedTold || !FindingRule.CrewKnows(way)) return;
        spottedTold = true;
        Tell("PhobosSubmersible_Spotted".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NegativeEvent);
        if (Vehicle.Spawned) Props.spottedSound?.PlayOneShot(new TargetInfo(Vehicle.Position, Vehicle.Map));
    }

    float WatcherVisibility
    {
        get
        {
            Map map = Vehicle.Map;
            return DiveRule.Visibility(map.weatherManager.CurWeatherAccuracyMultiplier, map.skyManager.CurSkyGlow, Props.darkSpotFloor);
        }
    }

    /// <summary>Whether this watcher, awake and with a clear line, can see the hull at all. A hull that is itself under, or anyone downed, asleep or switched off, counts as no threat and so as no watcher.</summary>
    bool CanWatch(IAttackTarget watcher) => !watcher.ThreatDisabled(null) && watcher.Thing.Position.DistanceTo(Vehicle.Position) < Props.spotRange && GenSight.LineOfSightToThing(watcher.Thing.Position, Vehicle, Vehicle.Map);

    /// <summary>A hull seen going down is followed under: the way to get away is to dive out of sight.</summary>
    void CheckSeenGoingDown()
    {
        if (!Vehicle.Spawned) return;
        foreach (Faction? watching in Vehicle.Map.attackTargetsCache.GetPotentialTargetsFor(Vehicle).Where(CanWatch).Select(static watcher => watcher.Thing.Faction).Distinct().ToList())
            Spot(FoundBy.SeenGoingDown, watching);
    }

    /// <summary>Whether eyes above can see the hull at all at its depth: any depth for a hull with no ladder, as before; for one with a ladder, only near the surface.</summary>
    bool ShallowEnoughToSee => Ladder == null || DepthNow <= Props.seenToMetres;

    /// <summary>Whose eyes added in the look being taken; empty between looks, and kept only so a look makes nothing new.</summary>
    static readonly HashSet<Faction?> lookers = new();

    /// <summary>One look by everyone hostile on the map (SF9: honest data, not dice). Each watcher who can see the hull adds to its exposure, most from right above it, more
    /// on the move; a look nobody sees it fades it. At 1 it is spotted. The line of sight, the costly part, is checked only for a watcher who would add, and no
    /// more once the hull is found.</summary>
    void Watch()
    {
        bool moving = Moving;
        float visibility = WatcherVisibility;
        IntVec3 at = Vehicle.Position;
        bool shallow = ShallowEnoughToSee;
        double noise = DiveRule.Noise(Props.noise, settled, Props.settledNoiseFactor);
        // What her wake shows (FX21, FX23; the owner's card fx-feather-seen): with a ladder, the feather of masts moving and a snorkel's haze; without,
        // the move as before.
        double wake = WakeRule.SeenFactor(Ladder != null, MastsUp, moving, snorkelling, Props.movingSpotFactor, Props.snorkelSpotFactor);
        double gain = 0;
        lookers.Clear();
        foreach (IAttackTarget watcher in Vehicle.Map.attackTargetsCache.GetPotentialTargetsFor(Vehicle))
        {
            double adds = FindingRule.SightGain(Props.exposurePerLook, watcher.Thing.Position.DistanceTo(at), Props.spotRange, visibility, wake, noise, shallow);
            if (adds <= 0 || !CanWatch(watcher)) continue;
            gain += adds;
            lookers.Add(watcher.Thing.Faction);
            if (exposure + gain >= 1) break;
        }
        exposure = FindingRule.ExposureAfter(exposure, gain, Props.exposureFade);
        if (FindingRule.Seen(exposure))
        {
            foreach (Faction? looker in lookers) Spot(FoundBy.Sight, looker);
            return;
        }
        if (!spottedTold || Tracked) return;
        spottedTold = false;
        Tell("PhobosSubmersible_Lost".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NeutralEvent);
    }

    /// <summary>Whether this searcher must leave the hull alone: anyone must until it is spotted, and after that anyone whose weapon cannot reach it, so a spotted boat does not soak up gunfire that could never hurt it.</summary>
    public bool OutOfReachOf(IAttackTargetSearcher? searcher)
    {
        if (!Tracked || searcher?.CurrentEffectiveVerb is not { } verb) return true;
        // Combat Extended's guns are not the game's projectile verbs, so its default shell stands in.
        ThingDef? shot = verb.GetProjectile() ?? verb.verbProps.defaultProjectile;
        return shot?.projectile == null || !Reaches(shot.projectile.damageDef);
    }

    /// <summary>Sets the standing order to stay under after the air and charge run out, and says so.</summary>
    public void SetStayDown(bool on)
    {
        if (SurfaceRefusal() is { } refused)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        stayDown = on;
        Tell((on ? "PhobosSubmersible_ToldStayDown" : "PhobosSubmersible_ToldComeUpWhenEmpty").Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
    }

    void BreatheStaleAir(float hours)
    {
        float amount = hours * Props.staleAirPerHour * Vehicle.GetStatValue(SubmersibleDefOf.Phobos_DiveStaleAirRate);
        foreach (Pawn pawn in Vehicle.AllPawnsAboard.ToList())
        {
            if (!pawn.Dead && pawn.RaceProps.IsFlesh) HealthUtility.AdjustSeverity(pawn, SubmersibleDefOf.Phobos_StaleAir, amount);
        }
    }

    void SyncHidden() => Submersibles.SetHidden(Vehicle, Vehicle.Spawned && Hidden);

    void Tell(string text, MessageTypeDef type)
    {
        if (Vehicle.Faction != Faction.OfPlayer) return;
        if (Caravan is { } caravan) VehicleNotices.Send(text, caravan, type, historical: false);
        else if (Vehicle.Spawned) VehicleNotices.Tell(Vehicle, text, type);
    }

    /// <summary>Starts it down, or says why not. The one way any order to dive reaches the vehicle.</summary>
    public bool TryDive()
    {
        string? refused = DiveRefusal();
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return false;
        }
        MoveTo(Ladder is { } ladder ? System.Math.Min(ladder.DiveToIndex, DeepestRungHere()) : LastRung);
        Tell("PhobosSubmersible_ToldDiving".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
        return true;
    }

    /// <summary>Starts it up on an order, or says why not. The one way an order to surface reaches the vehicle.</summary>
    public bool TrySurface()
    {
        string? refused = SurfaceOrderRefusal();
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return false;
        }
        Surface();
        return true;
    }

    /// <summary>The once-only news that a boat is lost: a letter, because this is the end of a story and should not scroll away.</summary>
    void AnnounceIfLost()
    {
        if (!Lost)
        {
            lostTold = false;
            return;
        }
        if (lostTold) return;
        lostTold = true;
        if (Vehicle.Faction != Faction.OfPlayer) return;
        LookTargets where = Caravan is { } caravan ? new LookTargets(caravan) : new LookTargets(Vehicle);
        // Held down by the ice and not by its orders, it comes up by itself once the ice is thin enough (the fault-read of 16 Dec 2026, C11), so
        // its letter says that instead of "lost".
        bool byIce = !stayDown;
        Find.LetterStack.ReceiveLetter((byIce ? "PhobosSubmersible_LostUnderIceLabel" : "PhobosSubmersible_LostLabel").Translate(Vehicle.LabelShort.Named("VEHICLE")),
            (byIce ? "PhobosSubmersible_LostUnderIceText" : "PhobosSubmersible_LostText").Translate(Vehicle.LabelShort.Named("VEHICLE")), LetterDefOf.NegativeEvent, where);
    }

    /// <summary>Brings it up. It is in sight from the moment the tanks start to blow.</summary>
    public void Surface(string? forcedBecause = null, bool blown = false)
    {
        if (!Down) return;
        // Forced up, it blows its tanks: a loud moment (SF16).
        if (blown) MakeLoud(LoudMoment.BlowingBallast);
        MoveTo(0);
        if (forcedBecause != null) Tell(forcedBecause, MessageTypeDefOf.NegativeEvent);
        else Tell("PhobosSubmersible_ToldSurfacing".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
    }

    /// <summary>Brings the reserve and the phase up to date. Safe to call from more than one place: it charges only for the time since it last ran.</summary>
    public void Advance()
    {
        int now = Find.TickManager.TicksGame;
        if (lastAdvanceTick == NeverRun)
        {
            lastAdvanceTick = now;
            if (reserve < 0f) reserve = Capacity;
            return;
        }
        int elapsed = now - lastAdvanceTick;
        if (elapsed <= 0) return;
        lastAdvanceTick = now;
        float hours = elapsed / (float)GenDate.TicksPerHour;
        float before = Reserve;
        DivePhase burning = ReservePhase;
        reserve = DiveRule.ReserveAfter(before, Capacity, hours, burning, Moving, Props.moveBurnFactor, Props.rechargeFactor, settled ? Props.settledBurnFactor : 1f);
        bool held = HeldDown;
        DiveReserveReading? reading = Batteries;
        if (reading is { } batteries) shedDepth = BoatReserveRule.Depth(batteries.ChargeShare, batteries.Charging, shedDepth);
        snorkelling = reading is { Charging: true, BurnsAir: true } && MastsUp;
        // On real batteries, her air is her air plant's where the host keeps it (SF5); until a host does, the hull's own stale air carries on (SH22).
        bool ownAir = reading is not { AirKept: true };
        if (ownAir && DiveRule.BreathingStaleAir(burning, before, held)) BreatheStaleAir(hours);
        else if (ownAir && before > 0f && DiveRule.BreathingStaleAir(burning, reserve, held)) Tell("PhobosSubmersible_EmptyStayingDown".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.ThreatSmall);
        if (MovingRungs && now - phaseStartTick >= TicksToMove) Arrive();
        HullYards.Of(Vehicle)?.Look(this, hours);
        if (Down && MustComeUp() is { } because)
        {
            // The ice holds it under whatever forces it up (SF15): it stays, breathing stale air once the reserve is gone, and the crew is told once.
            if (IceRefusal(0) is { } trapped) TellTrapped(trapped);
            else Surface(because, blown: true);
        }
        else
        {
            trappedTold = false;
            HoldToReach();
        }
        AnnounceIfLost();
    }

    /// <summary>The move under way is done: the hull holds its new rung. One that has just gone out of sight is followed by anyone who saw it go.</summary>
    void Arrive()
    {
        bool wasHidden = Hidden;
        // Through the setting, as IceOverhead is: with "Boats can be trapped under ice" off there is no ice to break (C7).
        bool throughIce = IceAbove > 0 && ComesUpThroughIce(targetRung) && !ComesUpThroughIce(rung);
        // What the change of depth asks of her hull (Framework 0.935.0, YD18), while she still knows where she came from.
        HullYards.Of(Vehicle)?.Dived(DepthOf(rung), DepthOf(targetRung), Props.testDepthMetres);
        rung = targetRung;
        phase = PhaseNow;
        phaseStartTick = Find.TickManager.TicksGame;
        if (!Hidden) LoseWatchers();
        SyncHidden();
        if (throughIce)
        {
            MakeLoud(LoudMoment.BreakingIce);
            Tell("PhobosSubmersible_ToldBrokeIce".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NeutralEvent);
        }
        if (rung == 0) return;
        if (Ladder != null) Tell("PhobosSubmersible_ToldAtRung".Translate(Vehicle.LabelShort.Named("VEHICLE"), RungLabel(rung).Named("RUNG"), DepthOf(rung).ToString("0").Named("DEPTH")).Resolve(), MessageTypeDefOf.SilentInput);
        if (wasHidden) return;
        if (Ladder == null) Tell("PhobosSubmersible_ToldUnder".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.SilentInput);
        // The water closes over the hull: any fire burning on it goes out (owner, 10 Nov 2026).
        if (AttachedFires.PutOut(Vehicle) > 0) Tell("PhobosSubmersible_FireOut".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.PositiveEvent);
        if (Hidden) CheckSeenGoingDown();
    }

    void TellTrapped(string why)
    {
        if (trappedTold) return;
        trappedTold = true;
        Tell("PhobosSubmersible_TrappedUnderIce".Translate(why.Named("WHY")).Resolve(), MessageTypeDefOf.ThreatBig);
    }

    /// <summary>A dev tool's way to leave only this many hours in reserve.</summary>
    public void SetReserveForTesting(float hours) => reserve = hours;

    /// <summary>What is left of a hit on a hull that is under: true if nothing is.</summary>
    public bool AbsorbBelow(ref DamageInfo dinfo)
    {
        float left = DiveRule.DamageBelow(dinfo.Amount, Reaches(dinfo.Def), Props.damageFactor);
        if (left <= 0f) return true;
        // A blast close enough to hurt shows where the hull is: oil, air and wreckage come up.
        Spot(FoundBy.Hit, dinfo.Instigator?.Faction);
        dinfo.SetAmount(left);
        return false;
    }

    /// <summary>Whether this turret must hold fire while the boat is under.</summary>
    public bool HoldsBelow(VehicleTurret turret) => !(Props.turretsThatFireBelow?.Contains(turret.key) ?? false);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // A boat arriving from the world map may come out over shallows. It was never seen going down, so it simply arrives on the surface.
        if (!respawningAfterLoad && Down && !DeepEnoughHere)
        {
            rung = targetRung = 0;
            phase = DivePhase.Surfaced;
        }
        SyncHidden();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        Submersibles.SetHidden(Vehicle, false);
        VehicleWorkSounds.EndAll(Vehicle);
        LoseWatchers();
        settled = false;
        base.PostDeSpawn(map, mode);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Advance();
        if (Hidden && Vehicle.Spawned)
        {
            Watch();
            // Nobody can step out of a hull that is under (SubmersibleNoLandingBelow), so Vehicle Framework's idle rule would only refuse.
            CrewOnStation.Engaged(Vehicle);
        }
        SyncSounds();
    }

    /// <summary>A hidden boat's sounds would give it away, so the sounds of being under play only for the player's own (submarine-framework.md).</summary>
    bool HeardAboard => Vehicle.Faction == Faction.OfPlayer;

    /// <summary>The hull's creaks and the air scrubber while under (the scrubber's sound names its upgrade), and running quietly. Presentation only.</summary>
    void SyncSounds()
    {
        bool under = HeardAboard && phase == DivePhase.Submerged;
        VehicleWorkSounds.Loop(Vehicle, "Creak", under);
        VehicleWorkSounds.Loop(Vehicle, "Scrubber", under);
        VehicleWorkSounds.Loop(Vehicle, "Quiet", under && riggedQuiet);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref phase, "PhobosDivePhase", DivePhase.Surfaced);
        Scribe_Values.Look(ref phaseStartTick, "PhobosDivePhaseStart");
        Scribe_Values.Look(ref reserve, "PhobosDiveReserve", Unset);
        Scribe_Values.Look(ref lastAdvanceTick, "PhobosDiveLastAdvance", NeverRun);
        Scribe_Values.Look(ref trackedUntilTick, "PhobosDiveTrackedUntil");
        Scribe_Values.Look(ref spottedTold, "PhobosDiveSpottedTold");
        Scribe_Values.Look(ref stayDown, "PhobosDiveStayDown");
        Scribe_Values.Look(ref lostTold, "PhobosDiveLostTold");
        Scribe_Values.Look(ref settled, "PhobosDiveSettled");
        Scribe_Values.Look(ref speedShare, "PhobosDiveSpeedShare", 1f);
        Scribe_Values.Look(ref riggedQuiet, "PhobosDiveRiggedQuiet");
        Scribe_Values.Look(ref loudUntilTick, "PhobosDiveLoudUntil");
        Scribe_Values.Look(ref loudDb, "PhobosDiveLoudDb", double.NegativeInfinity);
        Scribe_Values.Look(ref rung, "PhobosDiveRung", UnsetRung);
        Scribe_Values.Look(ref targetRung, "PhobosDiveRungTarget", UnsetRung);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) ReadRungs();
    }

    /// <summary>Rungs from a save made before them come from its phase: the surface is rung 0, under the ladder's last. A rung the ladder no longer has
    /// (its Def gone or shortened) brings the hull to the surface, with one line in the log. Safe to run twice.</summary>
    void ReadRungs()
    {
        if (rung == UnsetRung || targetRung == UnsetRung)
        {
            (rung, targetRung) = phase switch
            {
                DivePhase.Diving => (0, LastRung),
                DivePhase.Submerged => (LastRung, LastRung),
                DivePhase.Surfacing => (LastRung, 0),
                _ => (0, 0),
            };
            return;
        }
        if (rung <= LastRung && targetRung <= LastRung) return;
        Log.Warning($"[D'thorga Framework] {Vehicle.LabelShort}'s depth ladder no longer has rung {System.Math.Max(rung, targetRung)}; it is back on the surface.");
        rung = targetRung = 0;
        phase = DivePhase.Surfaced;
    }

    string PhaseLabel => Ladder != null ? LadderPhaseLabel : phase switch
    {
        DivePhase.Diving => "PhobosSubmersible_PhaseDiving".Translate().Resolve(),
        DivePhase.Submerged => (FollowedAsKnown ? "PhobosSubmersible_PhaseUnderSpotted" : settled ? "PhobosSubmersible_PhaseSettled" : "PhobosSubmersible_PhaseUnder").Translate().Resolve(),
        DivePhase.Surfacing => "PhobosSubmersible_PhaseSurfacing".Translate().Resolve(),
        _ => "PhobosSubmersible_PhaseSurfaced".Translate().Resolve(),
    };

    /// <summary>Where a hull with a ladder is: the rung and its depth, or the rung it is going to.</summary>
    string LadderPhaseLabel
    {
        get
        {
            if (MovingRungs) return "PhobosSubmersible_PhaseGoingTo".Translate(RungLabel(targetRung).Named("RUNG"), DepthOf(targetRung).ToString("0").Named("DEPTH")).Resolve();
            if (rung == 0) return "PhobosSubmersible_PhaseSurfaced".Translate().Resolve();
            string at = "PhobosSubmersible_PhaseAtRung".Translate(RungLabel(rung).Named("RUNG"), DepthOf(rung).ToString("0").Named("DEPTH")).Resolve();
            if (FollowedAsKnown) return "PhobosSubmersible_PhaseFollowed".Translate(at.Named("STATE")).Resolve();
            return settled ? "PhobosSubmersible_PhaseSettled".Translate().Resolve() : at;
        }
    }

    // The crew's estimate of their own noise, kept for a rare tick so an inspect pane drawn each frame does not redo the sums. A cache, not saved.
    double ownNoiseKm;
    int ownNoiseTick = -1;

    /// <summary>Whether it is under way now: on a map by its own motion, in a caravan by the caravan's.</summary>
    public bool UnderWay => Caravan is { } caravan ? caravan.pather.MovingNow : Moving;

    /// <summary>Whether its masts are up (Framework 0.807.0, FX21): under, at a rung where masts can be raised, or moving between two such rungs. A hull
    /// with no ladder raises none under.</summary>
    public bool MastsUp => AtMastDepth && !HullFaults.Of(Vehicle).MastsDown;

    /// <summary>Whether it lies under at a depth masts are raised from, whether or not hers still go up (Framework 0.935.0).</summary>
    public bool AtMastDepth => Down && RungAt(rung).Masts && RungAt(targetRung).Masts;

    /// <summary>Whether it snorkels now (FX23): charging under with its masts up, by a plant that burns air. As of the last rare tick.</summary>
    public bool Snorkelling => snorkelling;

    /// <summary>How far through the move between rungs it is, 0 to 1; 1 when it holds a rung (Framework 0.807.0, FX20: the dive's spray, then the foam).</summary>
    public float MoveProgress => MovingRungs ? UnityEngine.Mathf.Clamp01((Find.TickManager.TicksGame - phaseStartTick) / (float)System.Math.Max(1, TicksToMove)) : 1f;

    /// <summary>Game ticks since it last arrived at a rung or started a move (FX22: the water streaming off her deck as she reaches the surface).</summary>
    public int TicksSincePhase => Find.TickManager.TicksGame - phaseStartTick;

    /// <summary>How deep it is now for the sums of finding: its rung, or the shallower of the two it moves between.</summary>
    public double DepthNow => DepthOf(System.Math.Min(rung, targetRung));

    /// <summary>How loud it is now, in dB (SF8): its figure at best speed, at its speed now, less when settled on the bottom, with the machines running
    /// in its rooms (<see cref="MachineryNow"/>).</summary>
    public double SourceLevelNow => FindingRule.SourceLevel(Props.sourceLevelDb, UnderWay ? SpeedShare : 0f, riggedQuiet, settled, LoudNow, MachineryNow, SeaFinding.Figures);

    /// <summary>What the machines running in its rooms put into the water, in dB, as its last census counted them (SH24, Framework 0.899.0); silence
    /// (negative infinity) for a hull with no rooms or nothing loud running.</summary>
    public double MachineryNow => HullRooms.MachineryInWater(Vehicle);

    /// <summary>What its own way through the water makes now, in dB, with no machine and no loud moment: what <see cref="MachineryNow"/> is held against.</summary>
    public double WayNoiseNow => FindingRule.SourceLevel(Props.sourceLevelDb, UnderWay ? SpeedShare : 0f, riggedQuiet, settled, double.NegativeInfinity, SeaFinding.Figures);

    /// <summary>How loud it would be under way at this share of its best speed, in dB, with no loud moment: what the speed slider shows.</summary>
    double SourceLevelAt(float share) => FindingRule.SourceLevel(Props.sourceLevelDb, share, riggedQuiet, settled, double.NegativeInfinity, MachineryNow, SeaFinding.Figures);

    /// <summary>The loud moment it still makes, in dB, or none.</summary>
    double LoudNow => Find.TickManager.TicksGame < loudUntilTick ? loudDb : double.NegativeInfinity;

    /// <summary>Something loud happens aboard (SF16): the next look of the sums hears it, the loudest of those within the hour. Any faction's boat.</summary>
    public void MakeLoud(LoudMoment moment)
    {
        double db = FindingRule.LoudMomentDb(moment, SeaFinding.Figures);
        int now = Find.TickManager.TicksGame;
        loudDb = now < loudUntilTick ? System.Math.Max(loudDb, db) : db;
        loudUntilTick = now + LoudTicks;
    }

    /// <summary>How long a loud moment is heard, in ticks: the sums look once an hour.</summary>
    public const int LoudTicks = GenDate.TicksPerHour;

    /// <summary>When its last loud moment ends or ended, in the game's ticks; 0 with none (Framework 0.852.0, LC30).</summary>
    public int LoudUntil => loudUntilTick;

    /// <summary>How loud that moment was, in dB.</summary>
    public double LoudLevel => loudDb;

    /// <summary>The ice over it now, in metres: on sea ice on the world map, with the setting on, while it is under; else none (SF15).</summary>
    public double IceOverhead => Down ? IceAbove : 0;

    /// <summary>The ice over its tile on the world map, in metres, with the setting on, whatever its depth; else none.</summary>
    double IceAbove => VehicleSystemsMod.Settings.trappedUnderIce && Caravan is { } caravan ? SeaFinding.IceThicknessAt(caravan.Tile) : 0;

    /// <summary>Why its tubes may not launch for the ice over it, or null (TB15, Framework 0.852.0): thicker than its hull can break, it is thicker than a
    /// missile can pass. At launch depth it may have sailed in under the ice since it came up there.</summary>
    public string? LaunchIceRefusal
    {
        get
        {
            double ice = IceOverhead;
            return ice <= 0 || FindingRule.BreaksThrough(ice, Props.iceBreakingMetres) ? null
                : "PhobosTubes_UnderIce".Translate(ice.ToString("0.0").Named("ICE"), Props.iceBreakingMetres.ToString("0.0").Named("BREAKS")).Resolve();
        }
    }

    /// <summary>The deepest its ladder lets its tubes launch from, in metres; 0 where only the surface will do.</summary>
    public double LaunchDepthMetres
    {
        get
        {
            double deepest = 0;
            for (int i = 0; i < RungCount; i++)
                if (RungAt(i).Launch) deepest = System.Math.Max(deepest, RungAt(i).DepthMetres);
            return deepest;
        }
    }

    /// <summary>Whether going to this rung means coming up through the ice: the surface, or a rung that raises masts or launches (SF15).</summary>
    bool ComesUpThroughIce(int index) => index <= 0 || (Ladder != null && RungAt(index) is { } r && (r.Masts || r.Launch));

    /// <summary>Why it cannot go to this rung for the ice over it, or null (SF15): the ice is thicker than its hull can break.</summary>
    string? IceRefusal(int index)
    {
        double ice = IceOverhead;
        if (ice <= 0 || !ComesUpThroughIce(index) || FindingRule.BreaksThrough(ice, Props.iceBreakingMetres)) return null;
        return "PhobosSubmersible_RefuseUnderIce".Translate(Vehicle.LabelShort.Named("VEHICLE"), ice.ToString("0.0").Named("ICE"), Props.iceBreakingMetres.ToString("0.0").Named("BREAKS")).Resolve();
    }

    /// <summary>Why it cannot sail onto this tile on the surface, or null (the owner's answer to sub-surfaced-over-ice): the tile's ice is thicker than
    /// its hull can break. A boat that is under, or on its way down, passes beneath; one on its way up counts as on the surface, as for the ice
    /// overhead. Through the setting, as the ice overhead is: with "Boats can be trapped under ice" off there is no ice to stop it.</summary>
    public string? SurfacedIceRefusal(PlanetTile next)
    {
        if (Down || !VehicleSystemsMod.Settings.trappedUnderIce) return null;
        double ice = SeaFinding.IceThicknessAt(next);
        if (ice <= 0 || FindingRule.BreaksThrough(ice, Props.iceBreakingMetres)) return null;
        return "PhobosSubmersible_RefuseIceAhead".Translate(Vehicle.LabelShort.Named("VEHICLE"), ice.ToString("0.0").Named("ICE"), Props.iceBreakingMetres.ToString("0.0").Named("BREAKS")).Resolve();
    }

    /// <summary>Whether the ice holds it under: it could not come up here if it had to.</summary>
    public bool TrappedUnderIce => IceRefusal(0) != null;

    /// <summary>Held under: by its orders, or by the ice.</summary>
    bool HeldDown => stayDown || TrappedUnderIce;

    /// <summary>Why it will not come up on an order now, or null: its orders cannot be changed, or the ice holds it.</summary>
    public string? SurfaceOrderRefusal() => SurfaceRefusal() ?? IceRefusal(0);

    /// <summary>Whether it takes a speed order (SF5's slider): a hull with a depth ladder. The Seabed Crawler and the test hull keep their one speed.</summary>
    public bool HasSpeedOrder => Ladder != null;

    /// <summary>The share of its best speed it runs at, on the map and on the world map alike (the owner's answer to sf-speed-hold): its speed order's, or all of it.</summary>
    public float SpeedShare => HasSpeedOrder ? System.Math.Min(DiveRule.SpeedShare(speedShare, Props.slowestSpeedShare), SpeedCap) : 1f;

    /// <summary>The most of her best speed she may run at now (SF6, SF7): creep while rigged for quiet or with speed shed for charge, else all of it.</summary>
    public float SpeedCap => (float)BoatReserveRule.SpeedCap(shedDepth, riggedQuiet, SlowestSpeedShare, Batteries?.SustainedShare ?? 0);

    /// <summary>The share of her best speed her order asks for, held to a creep while she is rigged for quiet: what her motors are reckoned to draw (SH22),
    /// read by her reserve's host without going round through the cap that reads the reserve.</summary>
    public float AskedSpeedShare => !HasSpeedOrder ? 1f : riggedQuiet ? SlowestSpeedShare : DiveRule.SpeedShare(speedShare, Props.slowestSpeedShare);

    /// <summary>The slowest share its speed order may ask for.</summary>
    public float SlowestSpeedShare => DiveRule.SpeedShare(Props.slowestSpeedShare, Props.slowestSpeedShare);

    /// <summary>How far a typical listening array would hear it at this share of its best speed, in km, where it is now: what the speed slider shows.</summary>
    public double HeardWithinKmAt(float share)
    {
        PlanetTile tile = Caravan is { } caravan ? caravan.Tile : Vehicle.MapHeld?.Tile ?? PlanetTile.Invalid;
        return tile.Valid ? SeaFinding.TypicallyHeardWithin(tile, SourceLevelAt(share), Known.Of(Vehicle)) / 1000.0 : 0;
    }

    /// <summary>Sets its speed order and says so. The one way any speed order reaches the boat.</summary>
    public void SetSpeedShare(float share)
    {
        if (!HasSpeedOrder) return;
        speedShare = DiveRule.SpeedShare(share, Props.slowestSpeedShare);
        Tell("PhobosSubmersible_ToldSpeed".Translate(Vehicle.LabelShort.Named("VEHICLE"), speedShare.ToStringPercent().Named("SHARE")).Resolve(), MessageTypeDefOf.SilentInput);
    }

    /// <summary>One line on the boat's state, for the map and for its caravan; at sea on the world map, with what the crew knows of their own noise
    /// (SF14): how far a typical listening array would hear them now.</summary>
    public string StateLine()
    {
        string line = "PhobosSubmersible_Line".Translate(PhaseLabel.Named("STATE"), Reserve.ToString("0.0").Named("LEFT"), Capacity.ToString("0.0").Named("FULL")).Resolve();
        if (Vehicle.Spawned || Caravan is not { } caravan || !Find.WorldGrid[caravan.Tile].WaterCovered) return line;
        int now = Find.TickManager.TicksGame;
        if (ownNoiseTick < 0 || now - ownNoiseTick >= GenTicks.TickRareInterval)
        {
            ownNoiseKm = SeaFinding.TypicallyHeardWithin(caravan.Tile, SourceLevelNow, Known.Of(Vehicle)) / 1000.0;
            ownNoiseTick = now;
        }
        double km = ownNoiseKm;
        line += "\n" + "PhobosSubmersible_OwnNoise".Translate(km.ToString(km < 10 ? "0.0" : "0").Named("KM")).Resolve();
        if (MachineryNow > WayNoiseNow) line += "\n" + "PhobosSubmersible_OwnNoiseMachines".Translate().Resolve();
        double ice = IceOverhead;
        if (ice > 0) line += "\n" + "PhobosSubmersible_IceOverhead".Translate(ice.ToString("0.0").Named("ICE"), Props.iceBreakingMetres.ToString("0.0").Named("BREAKS")).Resolve();
        return line;
    }

    public override string CompInspectStringExtra() => StateLine();

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        bool down = Down;
        // Each button under its own test (C4): a ladder of three or more rungs has its depth list, any other hull the dive button, and a hull with a
        // ladder its speed order besides.
        if (Ladder != null && Rungs.Count > 2) yield return Submersibles.RungGizmo(this);
        else yield return Submersibles.ToggleGizmo(down, down ? SurfaceOrderRefusal() : DiveRefusal(), Props, () =>
        {
            if (Down) TrySurface();
            else TryDive();
        });
        if (HasSpeedOrder) yield return Submersibles.SpeedGizmo(new[] { this });
        yield return Submersibles.StayDownGizmo(stayDown, SurfaceRefusal(), () => SetStayDown(!stayDown));
        yield return Submersibles.QuietGizmo(riggedQuiet, SurfaceRefusal(), () => SetRiggedQuiet(!riggedQuiet));
        if (HasBottomingGear && Vehicle.Spawned) yield return Submersibles.SettleGizmo(settled, settled ? null : SettleRefusal(), ToggleSettled);
    }
}

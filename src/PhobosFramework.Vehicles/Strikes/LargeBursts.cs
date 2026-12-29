using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Environment;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Strikes;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.Work;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>Sets a very large bomb off on a map (RB1; docs/development/ramp-bombs.md; Framework 0.961.0).</summary>
public static class LargeBursts
{
    /// <summary>The flash at the middle, and the puffs of dust thrown up round the first zone's edge, where the eye finds its size.</summary>
    const float FlashScale = 40f;
    const int EdgePuffs = 48;

    /// <summary>
    /// Bursts it at this cell, above the ground or on it. The flash and the sound come at once; what it does is worked outward over the next frames
    /// (<see cref="LargeBurstWork"/>). Shields and roofs over the place are the caller's to ask about first.
    /// </summary>
    public static void Burst(Map map, IntVec3 at, PhobosLargeBurst burst, bool onGround, Thing? from, ThingDef? weapon)
    {
        LargeBurstReach reach = burst.Reach(onGround);
        LargeBurstDefOf.Explosion_GiantBomb.PlayOneShot(SoundInfo.InMap(new TargetInfo(at, map)));
        if (map == Find.CurrentMap)
        {
            FleckMaker.Static(at, map, FleckDefOf.ExplosionFlash, FlashScale);
            Effecter effect = LargeBurstDefOf.GiantExplosion.Spawn();
            effect.Trigger(new TargetInfo(at, map), TargetInfo.Invalid);
            effect.Cleanup();
            for (int i = 0; i < EdgePuffs; i++)
            {
                Vector3 there = at.ToVector3Shifted() + Quaternion.AngleAxis(360f * i / EdgePuffs, Vector3.up) * Vector3.forward * (float)reach.Flattened;
                if (there.ToIntVec3().InBounds(map)) FleckMaker.ThrowDustPuffThick(there, map, 5f, LargeBurstWork.Dust);
            }
            // The game holds the shake to the player's own limit.
            Find.CameraDriver.shaker.DoShake(4f);
        }
        FrameWorkQueue.Enqueue(new LargeBurstWork(map, at, reach, onGround, from, weapon));
    }

    /// <summary>Whether a burst of something this aircraft let go is still being worked out.</summary>
    public static bool Working(Thing? from)
    {
        IReadOnlyList<FrameWork> jobs = FrameWorkQueue.All;
        for (int i = 0; i < jobs.Count; i++)
        {
            if (jobs[i] is LargeBurstWork work && work.From == from) return true;
        }
        return false;
    }
}

/// <summary>How a very large burst here reaches somebody or a vehicle (RB2, RB5, RB6): how far off, in which zone, and whether beneath a mountain or in the
/// air. The burst and its preview both ask here (Framework 0.962.0).</summary>
public readonly record struct LargeBurstTouch(double Cells, LargeBurstZone Zone, bool UnderMountain, bool Flying)
{
    public static LargeBurstTouch Of(Pawn pawn, Map map, IntVec3 at, LargeBurstReach reach)
    {
        if (FlightRegistry.Get(pawn as VehiclePawn) is { } flight)
        {
            // Her own place, which may lie beyond the map's edge, where the cell she is held on does not.
            double dx = flight.Pose.X - at.x - 0.5, dz = flight.Pose.Z - at.z - 0.5;
            double up = LargeBurstRule.AirDistance(Math.Sqrt(dx * dx + dz * dz), flight.HeightMetresNow / FlightRules.MetresPerCell);
            return new LargeBurstTouch(up, LargeBurstRule.Zone(up, reach), false, true);
        }
        double from = (pawn.Position - at).LengthHorizontal;
        // Another author's aircraft in the air, as high as the height rule says it is (Framework 0.1007.1); 0 where that rule does not hold.
        if (HeightReach.Aloft(pawn) is > 0f and var height)
        {
            double up = LargeBurstRule.AirDistance(from, height);
            return new LargeBurstTouch(up, LargeBurstRule.Zone(up, reach), false, true);
        }
        return new LargeBurstTouch(from, LargeBurstRule.Zone(from, reach), pawn.Position.GetRoof(map) is { isThickRoof: true }, false);
    }
}

/// <summary>
/// One very large burst, worked outward from its middle a slice a frame (RB1 to RB13; Framework 0.961.0), as our nuclear strike is, and with none of what
/// makes that one nuclear: no fireball that erases, no dose, no pulse, no fallout. In order: people and vehicles, then the first zone's ground (roofs,
/// trees, the crater, a few fires), then buildings, items and the trees beyond, then who runs. What stood over and round each person is judged as it goes
/// off, before anything falls.
/// </summary>
public sealed class LargeBurstWork : FrameWork
{
    /// <summary>Roofs come down so many cells at a time, for one sound each time.</summary>
    const int RoofsAtOnce = 60;
    /// <summary>Every so many cells of the first zone throw up dust, and are left dark with ash.</summary>
    const int DustEvery = 9, AshEvery = 4;
    const int TicksASecond = 60;

    internal static readonly Color Dust = new(0.55f, 0.5f, 0.43f);

    sealed class Person
    {
        public Pawn Pawn = null!;
        public double Cells;
        public LargeBurstZone Zone;
        /// <summary>The share of the burst that reaches them, and whether they lie beneath a mountain.</summary>
        public double Reaches;
        public bool UnderMountain;
        /// <summary>Whether they were on their feet as it went off: only those can be seen to fall.</summary>
        public bool Up;
    }

    readonly Map map;
    readonly IntVec3 at;
    readonly LargeBurstReach reach;
    readonly bool onGround;
    readonly ThingDef? weapon;
    readonly PhobosLargeBurstRulesDef rules = PhobosLargeBurstRulesDef.Rules;
    readonly bool combatExtended = OptionalMods.IsActive(OptionalMods.CombatExtended);
    readonly string placeLabel;

    readonly List<Person> people = new();
    readonly List<Person> fallen = new();
    readonly List<IntVec3> cells = new();
    readonly List<(Thing Thing, double Cells)> things = new();
    readonly List<IntVec3> roofs = new();
    int nextPerson, nextCell, nextThing, nextMind;
    double falling;

    bool heldRooms;
    CombatExtendedFragments.Override fragmentChange;

    int killed, down, deafened, vehicles, trees, wood, craterCells, fires, buildingsGone, roofsDown, fled, sheltering, errors;
    string? firstError;

    public LargeBurstWork(Map map, IntVec3 at, LargeBurstReach reach, bool onGround, Thing? from, ThingDef? weapon)
    {
        (this.map, this.at, this.reach, this.onGround, From, this.weapon) = (map, at, reach, onGround, from, weapon);
        placeLabel = map.Parent?.Label ?? "a map";
    }

    /// <summary>What let it go: an aircraft, or nothing for a test.</summary>
    public Thing? From { get; }

    public override string Label => "Large burst (" + (weapon?.label ?? "a test") + ", " + (onGround ? "on" : "above") + " the ground) at " + placeLabel;
    public override bool StillValid => Current.Game != null && !map.Disposed && map.Index >= 0 && Find.Maps.Contains(map);
    public override float BudgetMs => StrikePaceRule.DefaultFrameBudgetMs;
    public override int MinimumStepsPerSlice => StrikePaceRule.MinimumThingsPerSlice;
    public override bool Finished => Started && nextPerson >= people.Count && nextCell >= cells.Count && roofs.Count == 0 && nextThing >= things.Count
        && nextMind >= people.Count;

    double CellsFrom(IntVec3 cell) => (cell - at).LengthHorizontal;

    // ---- As it goes off ----

    protected override void Start()
    {
        // The game gives a snowfall a rain rate as well: the greater is what falls.
        falling = Math.Max(map.weatherManager.RainRate, map.weatherManager.SnowRate);
        IReadOnlyList<Pawn> spawned = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < spawned.Count; i++) Judge(spawned[i]);
        people.SortBy(p => p.Cells);
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(at, (float)reach.Flattened, useCenter: true))
        {
            if (cell.InBounds(map)) cells.Add(cell);
        }
        List<Thing> all = map.listerThings.AllThings;
        for (int i = 0; i < all.Count; i++)
        {
            if (!Strikes(all[i])) continue;
            double from = CellsFrom(all[i].def.size == IntVec2.One ? all[i].Position : all[i].OccupiedRect().ClosestCellTo(at));
            if (from < reach.Hurt && !UnderMountain(all[i].Position) && (all[i] is not Plant || from > reach.Flattened)) things.Add((all[i], from));
        }
        things.SortBy(t => t.Cells);
    }

    void Judge(Pawn pawn)
    {
        (double from, LargeBurstZone zone, bool mountain, bool flying) = LargeBurstTouch.Of(pawn, map, at, reach);
        if (zone == LargeBurstZone.None) return;
        bool wall = !flying && !mountain && zone == LargeBurstZone.Hurt && !GenSight.LineOfSight(at, pawn.Position, map, skipFirstCell: true);
        people.Add(new Person
        {
            Pawn = pawn, Cells = from, Zone = zone, UnderMountain = mountain, Up = !pawn.Downed, Reaches = LargeBurstRule.Reaches(zone, mountain, wall, rules.wallShare),
        });
    }

    bool InCrater(IntVec3 cell) => reach.Crater > 0 && CellsFrom(cell) <= reach.Crater;

    bool UnderMountain(IntVec3 cell) => cell.GetRoof(map) is { isThickRoof: true };

    /// <summary>What it strikes besides people and the first zone's plants: buildings, items, and the trees beyond. Rock is the map's own ground, and what
    /// is buried is out of reach, unless the crater takes it.</summary>
    bool Strikes(Thing thing)
    {
        if (!thing.Spawned || !thing.def.useHitPoints || !thing.def.destroyable) return false;
        switch (thing.def.category)
        {
            case ThingCategory.Building:
                return InCrater(thing.Position) || (!thing.def.mineable && thing.def.altitudeLayer > AltitudeLayer.Conduits);
            case ThingCategory.Item:
                return true;
            case ThingCategory.Plant:
                return thing.def.plant.IsTree;
            default:
                return false;
        }
    }

    // ---- A slice ----

    protected override void BeginSlice()
    {
        heldRooms = nextMind == 0 && RoomRebuildHold.TryHold(map);
        fragmentChange = CombatExtendedFragments.Apply(FragmentMode.None);
    }

    protected override void EndSlice()
    {
        CombatExtendedFragments.Restore(fragmentChange);
        fragmentChange = default;
        LetRoomsGo();
    }

    void LetRoomsGo()
    {
        if (heldRooms) RoomRebuildHold.Release(map);
        heldRooms = false;
    }

    protected override void Step()
    {
        try
        {
            if (nextPerson < people.Count) Strike(people[nextPerson++]);
            else if (nextCell < cells.Count) Ground(cells[nextCell], nextCell++);
            else if (roofs.Count > 0) DropRoofs();
            else if (nextThing < things.Count) Strike(things[nextThing].Thing, things[nextThing++].Cells);
            else if (nextMind < people.Count)
            {
                // Where they run is found through the rooms, so those are put right first.
                LetRoomsGo();
                Mind(people[nextMind++]);
            }
        }
        catch (Exception error)
        {
            errors++;
            firstError ??= error.ToString();
        }
    }

    DamageInfo Damage(double amount, double whole) => new(DamageDefOf.Bomb, (float)amount,
        CombatExtendedRules.BlastPenetrationForDamage((int)Math.Ceiling(whole), combatExtended), -1f, From, null, weapon);

    // ---- People and vehicles (RB2, RB5 to RB7, RB10) ----

    void Strike(Person person)
    {
        Pawn pawn = person.Pawn;
        if (pawn.Destroyed || !pawn.Spawned || pawn.Map != map) return;
        if (LargeBlasts.TakerFor(pawn) is { } taker)
        {
            StrikeVehicle(taker, person);
            return;
        }
        double harm = LargeBurstRule.Force(person.Cells, reach, rules.personMiddle, rules.personEdge) * person.Reaches;
        int blows = LargeBurstRule.Blows(harm, rules.blowMost);
        // The whole blast's penetration, not one blow's: at none, armour under Combat Extended stops all of it.
        for (int i = 0; i < blows && !pawn.Dead; i++) pawn.TakeDamage(Damage(harm / blows, harm));
        if (person.Up && (pawn.Dead || pawn.Downed)) fallen.Add(person);
        if (pawn.Dead)
        {
            killed++;
            return;
        }
        if (pawn.Downed && person.Up) down++;
        if (harm > 0 && person.Zone == LargeBurstZone.Hurt)
        {
            int ticks = (int)(rules.stunSeconds * TicksASecond * harm / rules.personEdge);
            if (ticks > 0) pawn.stances?.stunner?.StunFor(ticks, From, addBattleLog: false);
        }
        Deafen(person);
    }

    void StrikeVehicle(ILargeBlastTaker taker, Person person)
    {
        double wind = LargeBurstRule.Force(person.Cells, reach, rules.windMiddle, rules.windEdge) * (person.UnderMountain ? 0 : 1);
        if (wind <= 0) return;
        LargeBlastOutcome outcome = taker.Take(person.Pawn, new LargeBlastHit { Band = LargeBlastBand.Blast, Wind = (float)wind, Launcher = From, Weapon = weapon });
        if (outcome.Wrecked || outcome.Battered) vehicles++;
        killed += outcome.Killed.Count;
    }

    /// <summary>Ears ring, for as long as their distance says (RB10). Whoever hears nothing has nothing to lose.</summary>
    void Deafen(Person person)
    {
        Pawn pawn = person.Pawn;
        if (!pawn.RaceProps.IsFlesh || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Hearing)) return;
        double days = LargeBurstRule.RingingDays(person.Cells, reach, rules.ringingDays, rules.ringingAtHurtEdge, rules.ringingAtHeardEdge)
            * (person.UnderMountain ? rules.ringingUnderMountain : 1);
        if (days <= 0) return;
        if (pawn.health.hediffSet.GetFirstHediffOfDef(LargeBurstDefOf.PhobosRingingEars) is { } ringing) ringing.Severity = Mathf.Max(ringing.Severity, (float)days);
        else
        {
            Hediff added = HediffMaker.MakeHediff(LargeBurstDefOf.PhobosRingingEars, pawn);
            added.Severity = (float)days;
            pawn.health.AddHediff(added);
        }
        deafened++;
        if (pawn.RaceProps.Humanlike && map == Find.CurrentMap) MoteMaker.ThrowText(pawn.DrawPos, map, "PhobosBurst_EarsRing".Translate());
    }

    // ---- The first zone's ground (RB3, RB4, RB8) ----

    void Ground(IntVec3 cell, int index)
    {
        if (index % DustEvery == 0) FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), map, 3f, Dust);
        if (UnderMountain(cell)) return;
        if (cell.Roofed(map))
        {
            roofs.Add(cell);
            if (roofs.Count >= RoofsAtOnce) DropRoofs();
        }
        List<Thing> here = cell.GetThingList(map);
        for (int i = here.Count - 1; i >= 0; i--)
        {
            if (i < here.Count && here[i] is Plant { def.destroyable: true } plant) Fell(plant, cell);
        }
        if (InCrater(cell)) Dig(cell);
        if (index % AshEvery == 0) FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Ash);
        if (LargeBurstRule.Catches(index, rules.fireOneIn, falling) && FireUtility.TryStartFireIn(cell, map, rules.fireSize, From)) fires++;
    }

    void DropRoofs()
    {
        var now = new List<IntVec3>(roofs);
        roofs.Clear();
        roofsDown += now.Count;
        RoofCollapserImmediate.DropRoofInCells(now, map);
    }

    /// <summary>A tree leaves part of its wood where it stood and no stump, so the ground is clear at once (RB4); every other plant is gone.</summary>
    void Fell(Plant plant, IntVec3 cell)
    {
        ThingDef? timber = null;
        int left = 0;
        if (plant.def.plant.IsTree)
        {
            trees++;
            timber = plant.def.plant.harvestedThingDef;
            left = timber == null ? 0 : Mathf.FloorToInt(plant.YieldNow() * rules.woodShare);
            // As the game does when a tree its lovers care for is destroyed.
            if (plant.def.plant.treeLoversCareIfChopped) map.treeDestructionTracker.Notify_TreeDestroyed(Damage(1, 1));
        }
        plant.Destroy(DestroyMode.KillFinalize);
        if (left <= 0) return;
        Thing log = ThingMaker.MakeThing(timber);
        log.stackCount = Mathf.Min(left, timber!.stackLimit);
        wood += log.stackCount;
        GenPlace.TryPlaceThing(log, cell, map, ThingPlaceMode.Near);
    }

    /// <summary>The crater: floors are gone, and ground that can be dug is thrown out to gravel. Rock, water and ice stay as they are.</summary>
    void Dig(IntVec3 cell)
    {
        TerrainGrid terrain = map.terrainGrid;
        if (terrain.CanRemoveTopLayerAt(cell)) terrain.RemoveTopLayer(cell, doLeavings: false);
        if (terrain.TerrainAt(cell) is { natural: true } ground && ground.affordances.Contains(LargeBurstDefOf.Diggable) && ground != TerrainDefOf.Gravel)
            terrain.SetTerrain(cell, TerrainDefOf.Gravel);
        FilthMaker.TryMakeFilth(cell, map, ThingDefOf.Filth_Dirt);
        craterCells++;
    }

    // ---- Buildings, items, and the trees beyond (RB2, RB3) ----

    void Strike(Thing thing, double from)
    {
        if (thing.Destroyed || !thing.Spawned || thing.Map != map) return;
        double loss = LargeBurstRule.Force(from, reach, rules.buildingMiddle, rules.buildingEdge);
        double factor;
        DamageDef bomb = DamageDefOf.Bomb;
        switch (thing.def.category)
        {
            case ThingCategory.Building:
                if (onGround && from <= reach.Flattened) loss *= rules.groundWallFactor;
                // The figures here are the hit points it is to lose, so the damage kind's own factors are taken out of the blow.
                factor = bomb.buildingDamageFactor * (thing.def.passability == Traversability.Impassable ? bomb.buildingDamageFactorImpassable : bomb.buildingDamageFactorPassable);
                break;
            case ThingCategory.Plant:
                loss *= rules.treeShare;
                factor = bomb.plantDamageFactor;
                break;
            default:
                loss *= rules.itemShare;
                factor = thing is Corpse ? bomb.corpseDamageFactor : 1;
                break;
        }
        if (loss < 1 || factor <= 0) return;
        bool building = thing is Building;
        thing.TakeDamage(Damage(loss / factor, loss));
        if (building && thing.Destroyed) buildingsGone++;
    }

    // ---- Who runs (RB11 to RB13) ----

    void Mind(Person person)
    {
        Pawn pawn = person.Pawn;
        if (pawn.Destroyed || pawn.Dead || pawn.Downed || !pawn.Spawned || pawn.Map != map || !pawn.RaceProps.Humanlike || pawn is VehiclePawn) return;
        if (pawn.MentalStateDef != null || pawn.IsPrisoner || pawn.mindState?.mentalBreaker == null || !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Moving)
            || pawn.mindState.mentalStateHandler.MentalBreaksBlocked() || (pawn.IsMutant && pawn.mutant.Def.preventsMentalBreaks)) return;
        double fear = LargeBurstRule.Fear(LargeBurstRule.Nearness(person.Cells, reach), FallenSeen(person), pawn.mindState.mentalBreaker.BreakThresholdMinor, rules.Fear);
        if (!LargeBurstRule.Runs(fear, rules.Fear)) return;
        bool enemy = pawn.Faction != Faction.OfPlayer && (From?.Faction ?? Faction.OfPlayer) is { } side && pawn.HostileTo(side);
        if (enemy)
        {
            if (pawn.mindState.mentalStateHandler.neverFleeIndividual || !pawn.mindState.canFleeIndividual) return;
            if (pawn.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.PanicFlee, forceWake: true)) fled++;
        }
        else
        {
            RunForShelter(pawn);
            if (pawn.Faction == Faction.OfPlayer) sheltering++;
        }
        string variant = enemy ? "fled" : "shelter";
        if (Seen.Wants("aircraft.large-burst-fear", From, variant))
            Seen.Note("aircraft.large-burst-fear", From, pawn.def.defName, variant, new List<KeyValuePair<string, double>> { new("fear", fear), new("cells", person.Cells) });
    }

    /// <summary>How many of their own side they saw go down to it, counted no further than counts.</summary>
    int FallenSeen(Person person)
    {
        int seen = 0;
        for (int i = 0; i < fallen.Count && seen < rules.fearMostFallen; i++)
        {
            Pawn other = fallen[i].Pawn;
            if (other == person.Pawn || other.Faction == null || other.Faction != person.Pawn.Faction || !other.PositionHeld.IsValid || other.MapHeld != map) continue;
            if (other.PositionHeld.InHorDistOf(person.Pawn.Position, rules.fallenSeenCells) && GenSight.LineOfSight(person.Pawn.Position, other.PositionHeld, map, skipFirstCell: true)) seen++;
        }
        return seen;
    }

    /// <summary>One of ours, or a guest, runs for the nearest roof and cowers there a while: the game's own job for it, about 20 seconds.</summary>
    void RunForShelter(Pawn pawn)
    {
        if (pawn.Drafted) pawn.drafter.Drafted = false;
        Job job = JobMaker.MakeJob(JobDefOf.FleeAndCower, ShelterFor(pawn));
        job.locomotionUrgency = LocomotionUrgency.Sprint;
        pawn.jobs.StartJob(job, JobCondition.InterruptForced);
    }

    IntVec3 ShelterFor(Pawn pawn)
    {
        const float lookCells = 24f;
        const int triesMost = 8, awayCells = 18;
        int tries = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(pawn.Position, lookCells, useCenter: true))
        {
            if (!cell.InBounds(map) || !cell.Roofed(map) || !Holds(cell, pawn)) continue;
            if (pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)) return cell;
            if (++tries >= triesMost) break;
        }
        // No roof near: straight away from it.
        Vector3 away = (pawn.Position - at).ToVector3().normalized;
        for (int far = awayCells; far > 2; far -= 3)
        {
            IntVec3 cell = pawn.Position + (away * far).ToIntVec3();
            if (cell.InBounds(map) && Holds(cell, pawn) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.Some)) return cell;
        }
        return pawn.Position;
    }

    bool Holds(IntVec3 cell, Pawn pawn) => cell.Standable(map) && !cell.ContainsStaticFire(map) && map.pawnDestinationReservationManager.CanReserve(cell, pawn);

    // ---- Done ----

    protected override void Finish()
    {
        string line = Label + ": " + people.Count + " people and vehicles, " + cells.Count + " cells and " + things.Count + " things in " + Frames + " frames (" + WorkMs.ToString("0")
            + " ms of work): killed " + killed + ", put down " + down + ", ears ringing " + deafened + ", fled " + fled + ", of ours ran for shelter " + sheltering + ", vehicles struck "
            + vehicles + ", trees felled " + trees + " (" + wood + " wood left), roofs down " + roofsDown + ", buildings gone " + buildingsGone + ", crater cells " + craterCells
            + ", fires " + fires + (errors > 0 ? "; " + errors + " errors, the first: " + firstError : "") + ".";
        if (errors > 0) VehicleSystemsMod.Logger.Warn(line);
        else VehicleSystemsMod.Logger.Info(line);
        if (fled > 0) Tell("PhobosBurst_Fled", fled);
        if (sheltering > 0) Tell("PhobosBurst_OursRan", sheltering);
        Note();
    }

    void Tell(string key, int count) => Messages.Message(key.Translate(count.Named("COUNT")), new TargetInfo(at, map), MessageTypeDefOf.NeutralEvent);

    /// <summary>What the ground shows afterwards, read back from the map: no tree in the open stands in the first zone, and only one on the ground digs.</summary>
    void Note()
    {
        string variant = onGround ? "ground" : "above";
        int standing = 0;
        for (int i = 0; i < cells.Count; i++)
        {
            if (!UnderMountain(cells[i]) && cells[i].GetPlant(map) is { def.plant.IsTree: true }) standing++;
        }
        bool held = standing == 0 && errors == 0 && craterCells > 0 == onGround;
        if (!Seen.WantsResult("aircraft.large-burst", held, From, variant)) return;
        Seen.Result("aircraft.large-burst", held, From, weapon?.label, variant, new List<KeyValuePair<string, double>>
        {
            new("flattened", reach.Flattened), new("standing", standing), new("trees", trees), new("wood", wood), new("crater", craterCells), new("killed", killed),
            new("deafened", deafened), new("ms", WorkMs), new("errors", errors),
        });
    }

    protected override void Dropped() => VehicleSystemsMod.Logger.Info(Label + " was dropped before it was done.");
}

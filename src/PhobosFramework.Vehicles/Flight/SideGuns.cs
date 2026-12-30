using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>What a side gun would rather fire on when it picks for itself.</summary>
public enum SideGunTarget
{
    /// <summary>Whatever is nearest.</summary>
    Nearest,
    /// <summary>People, small machines and small animals.</summary>
    People,
    /// <summary>Vehicles, turrets and other buildings that fight, and big machines and animals.</summary>
    Heavy,
}

/// <summary>
/// Marks a turret as a side-firing gun (Framework 0.329.0; the owner's card of 26 Nov 2026 for the C-27J's MC-27J gun kit: "Circle left, gun
/// on the centre"). An aircraft with one fitted circles toward the gun's side, as a real gunship flies its pylon turn, so the gun faces the
/// circle's centre and fires on what is inside it; its arc is the turret's own (Vehicle Framework's angleRestricted). Another author may put
/// it on a turret of theirs in XML.
/// </summary>
public class PhobosSideGunExtension : DefModExtension
{
    /// <summary>The gun fires out of the left side (the default; the MC-27J's left jump door), else the right.</summary>
    public bool left = true;

    /// <summary>What it would rather fire on (Framework 0.1008.0). Read by <see cref="PhobosSharedTargetTurret"/> alone.</summary>
    public SideGunTarget prefers = SideGunTarget.Nearest;

    /// <summary>Loaded by hand, a round or a clip at a time: the time between its bursts then goes by the hands at it (Framework 0.1008.0). Read by
    /// <see cref="PhobosSharedTargetTurret"/> alone.</summary>
    public bool handLoaded;

    /// <summary>It fires shells whose first land wide at each new place, and are corrected onto it (Framework 0.1009.0; <see cref="RangingRule"/>). Read by
    /// <see cref="PhobosSharedTargetTurret"/> alone.</summary>
    public bool walksOntoTarget;

    /// <summary>How many people it takes to load it at its full speed, where it is loaded by hand.</summary>
    public int handsForFullSpeed = 1;

    /// <summary>Its rounds stand in racks inside the vehicle, so a fire aboard can set them off as it does ammunition in the cargo (Framework 0.1008.0).</summary>
    public bool roundsInRacks;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (handsForFullSpeed < 1) yield return "PhobosSideGunExtension: handsForFullSpeed must be 1 or more";
    }
}

/// <summary>
/// On a vehicle's Def: its side guns share a fire control (Framework 0.1008.0; GS10 of docs/development/aircraft/vehicle-ac130u.md). Its
/// <see cref="PhobosSharedTargetTurret"/> guns fire on as many targets at once as sensors guide them now (<see cref="AircraftSensorSpec.guidesGuns"/>;
/// until Framework 0.1009.0, as seats at sensors were filled). Without this extension each gun picks for itself.
/// </summary>
public class PhobosFireControlExtension : DefModExtension
{
    /// <summary>The most targets at once, however many sensors there are.</summary>
    public int mostTargets = 2;

    /// <summary>
    /// A console from which one person works every sensor that has a seat of its own (Framework 0.1012.0; GS23): the seat it stands at, the vehicle stat that
    /// says it is fitted (null: always), and the electrical load it runs from (null: it needs none). Null: there is none. The sensors' own seats still work.
    /// </summary>
    public string? consoleRole;
    public VehicleStatDef? consoleStat;
    public string? consoleLoad;

    /// <summary>Whether somebody able sits at the console, it is fitted, and it has power.</summary>
    public bool ConsoleWorks(CompPhobosVehicleSystems comp) =>
        consoleRole != null && (consoleStat == null || comp.Vehicle.GetStatValue(consoleStat) > 0f) && (consoleLoad == null || comp.LoadPowers(consoleLoad))
        && SeatWork.Attended(comp.Vehicle, consoleRole);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (mostTargets < 1) yield return "PhobosFireControlExtension: mostTargets must be 1 or more";
        if (consoleRole == null && (consoleStat != null || consoleLoad != null)) yield return "PhobosFireControlExtension: a console needs the seat it stands at (consoleRole)";
    }
}

/// <summary>Which way an aircraft's fitted side guns make it circle, whether they aim by themselves, what they share, and why one is silent.</summary>
public static class SideGuns
{
    /// <summary>
    /// Whether the aircraft must circle clockwise (seen from above: turning right) for its side gun to face the centre: false for a gun on the
    /// left, true for one on the right; null with no side gun fitted, when the player's own choice stands. A list of one to four turrets,
    /// read when it circles. The first fitted sets it.
    /// </summary>
    public static bool? CirclesClockwise(VehiclePawn vehicle) =>
        Of(vehicle)?.def.GetModExtension<PhobosSideGunExtension>() is { } side ? !side.left : null;

    /// <summary>The aircraft's first side gun, or null with none fitted.</summary>
    public static VehicleTurret? Of(VehiclePawn vehicle)
    {
        foreach (VehicleTurret gun in All(vehicle)) return gun;
        return null;
    }

    /// <summary>Every side gun fitted.</summary>
    public static IEnumerable<VehicleTurret> All(VehiclePawn vehicle)
    {
        if (vehicle.CompVehicleTurrets?.Turrets is not { Count: > 0 } turrets) yield break;
        foreach (VehicleTurret turret in turrets)
        {
            if (turret.def?.HasModExtension<PhobosSideGunExtension>() == true) yield return turret;
        }
    }

    /// <summary>
    /// Switches the side guns' automatic aim on the first time their aircraft is told to circle (Framework 0.966.0; the owner's report of 29 Dec
    /// 2026): one fitted before its kit switched it on had it off, and Vehicle Framework then never looks for a target. Once for each
    /// aircraft, and only while none of them aims, so the player's later choice stands. Returns whether it is settled for good, for the aircraft to
    /// remember.
    /// </summary>
    public static bool AimOnce(VehiclePawn vehicle)
    {
        List<VehicleTurret>? switched = null;
        foreach (VehicleTurret gun in All(vehicle))
        {
            if (gun.AutoTarget) return true;
        }
        foreach (VehicleTurret gun in All(vehicle))
        {
            gun.AutoTarget = true;
            if (gun.AutoTarget) (switched ??= new List<VehicleTurret>()).Add(gun);
        }
        if (switched == null) return false;
        if (vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosFlight_MsgSideGunAims".Translate(vehicle.LabelShort.Named("VEHICLE"), Labels(switched).Named("GUN")), vehicle,
                MessageTypeDefOf.NeutralEvent, historical: false);
        }
        foreach (VehicleTurret gun in switched) Seen.Note("aircraft.side-gun-aims", vehicle, gun.key);
        return true;
    }

    static string Label(VehicleTurret gun) => gun.gizmoLabel.NullOrEmpty() ? gun.def.label : gun.gizmoLabel;

    static string Labels(List<VehicleTurret> guns)
    {
        var labels = new List<string>();
        foreach (VehicleTurret gun in guns) labels.Add(Label(gun));
        return labels.ToCommaList(useAnd: true);
    }

    /// <summary>What the side guns of a circling aircraft are doing, or what keeps them silent; null with none fitted. For the inspect pane.</summary>
    public static string? Inspect(VehiclePawn vehicle)
    {
        string? text = null;
        int guns = 0, sharing = 0;
        foreach (VehicleTurret gun in All(vehicle))
        {
            guns++;
            if (gun is PhobosSharedTargetTurret) sharing++;
            text = text == null ? Doing(gun) : text + "\n" + Doing(gun);
        }
        if (sharing < 2 || FireControl(vehicle) == null) return text;
        return text + "\n" + "PhobosFlight_SideGunTargets".Translate(Held(vehicle).Count.Named("NOW"), Allowed(vehicle).Named("MOST")).Resolve();
    }

    static string Doing(VehicleTurret gun)
    {
        NamedArgument name = Label(gun).CapitalizeFirst().Named("GUN");
        if (gun.TurretDisabled)
        {
            string why = gun.IsDisabled(out string reason) ? reason : "PhobosFlight_SideGunNobody".Translate().Resolve();
            return "PhobosFlight_SideGunOut".Translate(name, why.Named("REASON")).Resolve();
        }
        if (!gun.HasAmmo) return "PhobosFlight_SideGunEmpty".Translate(name).Resolve();
        if (gun.targetInfo.IsValid)
            return (gun is PhobosSharedTargetTurret { RangeShare: < 1f } ? "PhobosFlight_SideGunRanging".Translate(name) : "PhobosFlight_SideGunFiring".Translate(name)).Resolve();
        return (gun.AutoTarget ? "PhobosFlight_SideGunLooking".Translate(name) : "PhobosFlight_SideGunByHand".Translate(name)).Resolve();
    }

    /// <summary>
    /// The side guns that reach the middle of a circle this wide, for the circle's menu; null where the aircraft has fewer than two, whose reach is then
    /// no choice between them (Framework 0.1008.0).
    /// </summary>
    public static string? ReachingMiddle(VehiclePawn vehicle, float radius, float height)
    {
        List<VehicleTurret>? reaching = null;
        int guns = 0;
        foreach (VehicleTurret gun in All(vehicle))
        {
            guns++;
            float up = HeightReach.Holds && gun.ProjectileDef?.projectile is not { flyOverhead: true } ? height : 0f;
            if (HeightReachRule.Reaches(gun.MaxRange, radius, up)) (reaching ??= new List<VehicleTurret>()).Add(gun);
        }
        if (guns < 2) return null;
        return reaching == null ? "PhobosFlight_CircleNoGun".Translate().Resolve() : Labels(reaching);
    }

    // ---- What they share ----

    /// <summary>What a set of guns is on now: each target once, when it was last taken, and whether guns of each liking are on it.</summary>
    public readonly struct HeldTarget
    {
        public readonly LocalTargetInfo target;
        public readonly int takenAt;
        public readonly List<PhobosSharedTargetTurret> guns;

        public HeldTarget(LocalTargetInfo target, int takenAt, List<PhobosSharedTargetTurret> guns)
        {
            this.target = target;
            this.takenAt = takenAt;
            this.guns = guns;
        }

        /// <summary>Whether a gun that would rather have the same is on it, this one aside; and one that would rather have something else.</summary>
        public (bool Alike, bool Other) By(PhobosSharedTargetTurret gun)
        {
            bool alike = false, other = false;
            foreach (PhobosSharedTargetTurret on in guns)
            {
                if (on == gun) continue;
                if (on.Prefers == gun.Prefers) alike = true;
                else other = true;
            }
            return (alike, other);
        }
    }

    public static PhobosFireControlExtension? FireControl(VehiclePawn vehicle) => vehicle.def.GetModExtension<PhobosFireControlExtension>();

    /// <summary>How many targets her sharing guns may be on at once now; without end where her Def names no fire control.</summary>
    public static int Allowed(VehiclePawn vehicle)
    {
        return FireControl(vehicle) is { } control ? SideGunRule.Targets(AircraftSensors.GuidingGuns(vehicle), control.mostTargets) : int.MaxValue;
    }

    /// <summary>How many able people are at this gun.</summary>
    public static int HandsAt(VehicleTurret gun)
    {
        int hands = 0;
        foreach (VehicleRoleHandler handler in gun.vehicle.handlers)
        {
            if (handler.role.TurretIds is not { } guns || !guns.Contains(gun.key)) continue;
            foreach (Pawn pawn in handler.thingOwner)
            {
                if (SeatWork.Able(handler, pawn)) hands++;
            }
        }
        return hands;
    }

    /// <summary>What her sharing guns that can fire are on now, each target once.</summary>
    public static List<HeldTarget> Held(VehiclePawn vehicle)
    {
        var held = new List<HeldTarget>();
        if (vehicle.CompVehicleTurrets?.Turrets is not { } turrets) return held;
        foreach (VehicleTurret turret in turrets)
        {
            if (turret is not PhobosSharedTargetTurret gun || !gun.targetInfo.IsValid || gun.TurretDisabled) continue;
            int at = held.FindIndex(h => h.target == gun.targetInfo);
            if (at < 0)
            {
                held.Add(new HeldTarget(gun.targetInfo, gun.TakenAt, new List<PhobosSharedTargetTurret> { gun }));
                continue;
            }
            held[at].guns.Add(gun);
            if (gun.TakenAt > held[at].takenAt) held[at] = new HeldTarget(held[at].target, gun.TakenAt, held[at].guns);
        }
        return held;
    }

    /// <summary>
    /// Holds her guns to as many targets as she may be on: the one held longest gives way, and its guns look again. <paramref name="chosen"/> is the
    /// gun that has just been given a target, which keeps it; null when only the number allowed may have changed.
    /// </summary>
    public static void Settle(VehiclePawn vehicle, PhobosSharedTargetTurret? chosen)
    {
        int allowed = Allowed(vehicle);
        List<HeldTarget> held = Held(vehicle);
        if (held.Count > allowed)
        {
            var taken = new List<int>(held.Count);
            foreach (HeldTarget one in held) taken.Add(one.takenAt);
            int keep = chosen == null ? -1 : held.FindIndex(h => h.target == chosen.targetInfo);
            foreach (int gone in SideGunRule.GiveWay(taken, allowed, keep))
            {
                foreach (PhobosSharedTargetTurret gun in held[gone].guns) gun.SetTarget(LocalTargetInfo.Invalid);
            }
            held = Held(vehicle);
        }
        if (held.Count == 0) return;
        bool kept = held.Count <= allowed;
        string variant = held.Count.ToString();
        if (Seen.WantsResult("aircraft.side-gun-targets", kept, vehicle, variant))
        {
            Seen.Result("aircraft.side-gun-targets", kept, vehicle, held.Count + " at once", variant,
                new[] { new KeyValuePair<string, double>("targets", held.Count), new KeyValuePair<string, double>("allowed", allowed) });
        }
    }

    /// <summary>The smallest body that a gun for heavy targets would rather have, in the game's own measure, where a person is 1 [authored].</summary>
    const float HeavyBody = 1.5f;

    /// <summary>Whether this is what a gun for heavy targets is meant for.</summary>
    public static bool IsHeavy(Thing thing) => thing is VehiclePawn or Building || thing is Pawn pawn && pawn.BodySize >= HeavyBody;
}

/// <summary>
/// A side gun that shares its aircraft's fire control with the others (Framework 0.1008.0; GS9 to GS12 of docs/development/aircraft/vehicle-ac130u.md):
/// it picks its own targets by what it is meant for, keeps to as many at once as the aircraft may be on, is loaded by the hands at it where its Def says
/// so, and keeps the rounds in its racks when more are loaded from the cargo. Named as a turret's Class in XML; everything else of it is Vehicle
/// Framework's own turret. Any faction's vehicle.
/// </summary>
public class PhobosSharedTargetTurret : VehicleTurret
{
    static readonly AccessTools.FieldRef<VehicleTurret, int> BurstTicks = AccessTools.FieldRefAccess<VehicleTurret, int>("burstTicks");

    // When it took the target it is on. Not saved: after a load every target counts as taken at once, and the first to give way is the first gun's.
    int takenAt;

    // Where its last shells were laid, how far they have been corrected there, and whether any has been fired there. Not saved: a loaded game finds the range again.
    IntVec3 laidOn = IntVec3.Invalid;
    double corrected;
    bool firedThere;

    /// <summary>The share of its accuracy its next shells have (Framework 0.1009.0; <see cref="RangingRule"/>): 1 once on the target, and always for a gun that
    /// needs no ranging. Read by <see cref="TurretPace"/>. Not saved, as above.</summary>
    public float RangeShare { get; private set; } = 1f;

    public PhobosSharedTargetTurret()
    {
    }

    public PhobosSharedTargetTurret(VehiclePawn vehicle) : base(vehicle)
    {
    }

    public PhobosSharedTargetTurret(VehiclePawn vehicle, VehicleTurret reference) : base(vehicle, reference)
    {
    }

    PhobosSideGunExtension? Gun => def.GetModExtension<PhobosSideGunExtension>();

    public SideGunTarget Prefers => Gun?.prefers ?? SideGunTarget.Nearest;

    public int TakenAt => takenAt;

    bool MeantFor(Thing thing) => Prefers switch
    {
        SideGunTarget.People => !SideGuns.IsHeavy(thing),
        SideGunTarget.Heavy => SideGuns.IsHeavy(thing),
        _ => true,
    };

    public override void SetTarget(LocalTargetInfo target)
    {
        bool another = target.IsValid && target != targetInfo;
        base.SetTarget(target);
        if (!another || vehicle is not { Spawned: true }) return;
        takenAt = Find.TickManager.TicksGame;
        SideGuns.Settle(vehicle, this);
    }

    /// <summary>Vehicle Framework's own look, once a second while automatic aim is on and it has no target, with her fire control's choice in it.</summary>
    protected override void ScanForTarget()
    {
        if (!AutoTarget || !vehicle.Spawned || queuedToFire || TurretDisabled) return;
        if (targetInfo.IsValid || TurretTargeter.Turret == this || ReloadTicks > 0 || !HasAmmo) return;
        if (Pick() is not { } picked) return;
        AlignToAngleRestricted(TurretLocation.AngleToPoint(picked.DrawPos));
        SetTarget(picked);
        if (Seen.Wants("aircraft.side-gun-picked", vehicle, key))
        {
            Seen.Note("aircraft.side-gun-picked", vehicle, picked.def.label, key,
                new[] { new KeyValuePair<string, double>("meantFor", MeantFor(picked) ? 1 : 0), new KeyValuePair<string, double>("targets", SideGuns.Held(vehicle).Count) });
        }
    }

    static readonly HashSet<IAttackTarget> Candidates = new();

    Thing? Pick()
    {
        List<SideGuns.HeldTarget> held = SideGuns.Held(vehicle);
        bool heldOnly = held.Count >= SideGuns.Allowed(vehicle);
        Thing? best = null;
        int bestRank = int.MaxValue;
        float bestDistance = float.MaxValue;
        Candidates.Clear();
        AttackTargetsCache cache = vehicle.Map.attackTargetsCache;
        Candidates.AddRange(cache.GetPotentialTargetsFor(vehicle));
        if (vehicle.Faction != null) Candidates.AddRange(cache.TargetsHostileToFaction(vehicle.Faction));
        foreach (IAttackTarget target in Candidates)
        {
            Thing thing = target.Thing;
            if (thing == vehicle || !thing.Spawned) continue;
            int at = held.FindIndex(h => h.target.Thing == thing);
            if (at < 0 && heldOnly) continue;
            (bool alike, bool other) = at < 0 ? (false, false) : held[at].By(this);
            int rank = SideGunRule.Rank(MeantFor(thing), alike, other);
            if (rank > bestRank) continue;
            float distance = (thing.Position - vehicle.Position).LengthHorizontalSquared;
            if (rank == bestRank && distance >= bestDistance) continue;
            if (!FairGame(target, thing)) continue;
            (best, bestRank, bestDistance) = (thing, rank, distance);
        }
        Candidates.Clear();
        return best;
    }

    /// <summary>What Vehicle Framework asks of a target its own search finds, the dear questions last.</summary>
    bool FairGame(IAttackTarget target, Thing thing)
    {
        if (!vehicle.HostileTo(thing) && !(vehicle.Faction != null && thing.HostileTo(vehicle.Faction))) return false;
        if (target.ThreatDisabled(vehicle) || !AttackTargetFinder.IsAutoTargetable(target) || thing.Position.Fogged(thing.Map)) return false;
        if (!TargetingHelper.TargetMeetsRequirements(this, thing, out _)) return false;
        // Vehicle Framework asks a gun that lobs its shell nothing of what its people see.
        return ProjectileDef?.projectile is not { flyOverhead: true } || AttackTargetFinder.CanSee(vehicle, thing);
    }

    /// <summary>Before each burst her guns are held to what she may be on: an operator may have been hit since.</summary>
    public override void PushTurretToQueue()
    {
        SideGuns.Settle(vehicle, null);
        if (!targetInfo.IsValid) return;
        if (Gun is { walksOntoTarget: true } && vehicle.Spawned) FindRange(targetInfo.Cell);
        base.PushTurretToQueue();
    }

    public override void FireTurret()
    {
        base.FireTurret();
        firedThere = true;
    }

    /// <summary>What the last shells taught, before the next are fired: a place far from theirs is ranged afresh.</summary>
    void FindRange(IntVec3 target)
    {
        bool holds = laidOn.IsValid && RangingRule.Holds((target - laidOn).LengthHorizontal);
        bool radar = holds && GunSight.RadarSees(vehicle, laidOn);
        if (!holds) corrected = 0;
        else if (firedThere) corrected = RangingRule.After(corrected, radar, !radar && GunSight.SeesLanding(vehicle, laidOn));
        bool measured = GunSight.CameraSees(vehicle, target, measuring: true);
        (laidOn, firedThere) = (target, false);
        RangeShare = (float)RangingRule.Accuracy(measured, corrected);
        TurretPace.Forget(this);
        string variant = !holds ? measured ? "first-measured" : "first-guessed" : radar ? "corrected-radar" : "corrected-sight";
        if (Seen.Wants("aircraft.side-gun-ranging", vehicle, key + "-" + variant))
        {
            Seen.Note("aircraft.side-gun-ranging", vehicle, key, key + "-" + variant, new[]
            {
                new KeyValuePair<string, double>("share", RangeShare), new KeyValuePair<string, double>("accuracy", TurretPace.For(this).accuracy),
                new KeyValuePair<string, double>("corrected", corrected),
            });
        }
    }

    public override void ActivateBurstTimer()
    {
        base.ActivateBurstTimer();
        if (Gun is not { handLoaded: true } gun) return;
        int hands = SideGuns.HandsAt(this), before = BurstTicks(this);
        int after = Mathf.CeilToInt((float)(before * SideGunRule.LoadTime(hands, gun.handsForFullSpeed, TurretPace.For(this).reload)));
        BurstTicks(this) = after;
        string variant = hands.ToString();
        if (Seen.Wants("aircraft.side-gun-hands", vehicle, key + "-" + variant))
        {
            Seen.Note("aircraft.side-gun-hands", vehicle, key, key + "-" + variant, new[]
            {
                new KeyValuePair<string, double>("hands", hands), new KeyValuePair<string, double>("ticks", BurstTicks(this)),
                new KeyValuePair<string, double>("share", before > 0 ? after / (double)before : 1),
            });
        }
    }

    /// <summary>
    /// Vehicle Framework counts only the rounds just taken from the cargo, so those already in a half-full gun are lost. A belt of a few is no loss; her
    /// racks are her whole load, so what they held is kept.
    /// </summary>
    public override void Reload(ThingDef ammoDef, bool ignoreTimer)
    {
        ThingDef? kind = ammoDef ?? savedAmmoType, was = loadedAmmo;
        int before = shellCount, aboard = kind == null ? 0 : InCargo(kind);
        base.Reload(ammoDef, ignoreTimer);
        if (kind == null || was != kind || loadedAmmo != kind || before <= 0) return;
        int taken = aboard - InCargo(kind);
        if (taken <= 0) return;
        shellCount = SideGunRule.AfterRefill(before, Mathf.FloorToInt(taken / def.chargePerAmmoCount), def.magazineCapacity);
        bool kept = shellCount > before;
        if (Seen.WantsResult("aircraft.side-gun-refilled", kept, vehicle, key))
            Seen.Result("aircraft.side-gun-refilled", kept, vehicle, before + " rounds before, " + shellCount + " after", key);
    }

    int InCargo(ThingDef kind) => vehicle.inventory?.innerContainer.TotalStackCountOfDef(kind) ?? 0;
}

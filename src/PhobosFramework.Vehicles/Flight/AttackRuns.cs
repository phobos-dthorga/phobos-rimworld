using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// A weapon an aircraft can fly an attack run with (AR1; docs/development/aircraft-attack-runs.md): a Vehicle Framework turret whose Def
/// names a run kind, or the practice gun a dev action fits. One shape for both, so the run never asks which it is.
/// </summary>
public sealed class RunWeapon
{
    /// <summary>The key the practice gun answers to; a turret answers to its own Vehicle Framework key.</summary>
    public const string PracticeKey = "PhobosPracticeRunGun";

    public readonly CompPhobosFlight Flight;
    public readonly VehicleTurretDef Gun;
    public readonly PhobosAttackRunKindDef Kind;
    /// <summary>The fitted turret; null for the practice gun.</summary>
    public readonly VehicleTurret? Turret;

    public RunWeapon(CompPhobosFlight flight, VehicleTurretDef gun, PhobosAttackRunKindDef kind, VehicleTurret? turret)
    {
        Flight = flight;
        Gun = gun;
        Kind = kind;
        Turret = turret;
    }

    public string Key => Turret?.key ?? PracticeKey;

    /// <summary>The weapon's name, calibre and all: the turret's own button name where it has one, else its Def's.</summary>
    public string Label => Turret is { gizmoLabel: { Length: > 0 } named } ? named : Gun.label;

    /// <summary>The run button's picture: the kind's, so every weapon of one kind reads as that kind of run.</summary>
    public Texture2D Icon => SystemIcons.For(Kind.iconPath);

    /// <summary>Rounds aboard for a run. A gun fed from nothing (Vehicle Framework's endless guns) fires a full pass every time.</summary>
    public int Rounds => Turret == null ? Flight.PracticeRounds : Gun.ammunition == null ? Kind.roundsAPass : Turret.shellCount;

    /// <summary>The gun's rate of fire, from its first fire mode.</summary>
    public double RoundsPerSecond => 60.0 / Math.Max(1, Gun.fireModes is { Count: > 0 } modes ? modes[0].ticksBetweenShots : 6);

    public ThingDef? Bullet => Turret?.ProjectileDef ?? Gun.projectile;

    /// <summary>Why this weapon cannot fire now, or null: nothing aboard (and what to load), or its part broken.</summary>
    public string? Refusal()
    {
        NamedArgument weapon = Label.Named("WEAPON");
        if (Turret != null && Turret.IsDisabled(out string reason))
        {
            return reason.NullOrEmpty() ? "PhobosAttackRun_RefuseGunOut".Translate(weapon).Resolve()
                : "PhobosAttackRun_RefuseGunOutWhy".Translate(weapon, reason.Named("WHY")).Resolve();
        }
        if (Rounds > 0 && Bullet != null) return null;
        if (Turret == null) return "PhobosAttackRun_RefuseNoRoundsPractice".Translate(weapon).Resolve();
        string load = Gun.ammunition?.Summary ?? "";
        return "PhobosAttackRun_RefuseNoRounds".Translate(weapon, load.Named("AMMUNITION"), Flight.Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    /// <summary>One round leaves the gun's store.</summary>
    public void Take()
    {
        if (Turret == null) Flight.TakePracticeRound();
        else if (Gun.ammunition != null) Turret.ConsumeChamberedShot();
    }
}

/// <summary>The weapons of an aircraft that take a run, in a stable order.</summary>
public static class AttackRunWeapons
{
    public const string PracticeGunDefName = "Phobos_PracticeRunGun";

    static VehicleTurretDef? practiceGun;
    static bool practiceLooked;

    /// <summary>The practice gun's Def, the Framework's own; null where it did not load.</summary>
    public static VehicleTurretDef? PracticeGun
    {
        get
        {
            if (practiceLooked) return practiceGun;
            practiceLooked = true;
            return practiceGun = DefDatabase<VehicleTurretDef>.GetNamedSilentFail(PracticeGunDefName);
        }
    }

    public static IEnumerable<RunWeapon> Of(CompPhobosFlight flight)
    {
        if (flight.Vehicle.CompVehicleTurrets?.Turrets is { Count: > 0 } turrets)
        {
            for (int i = 0; i < turrets.Count; i++)
            {
                VehicleTurret turret = turrets[i];
                if (turret.def.GetModExtension<PhobosAttackRunExtension>() is { kind: { } kind }) yield return new RunWeapon(flight, turret.def, kind, turret);
            }
        }
        if (flight.PracticeGunFitted && PracticeGun is { } gun && gun.GetModExtension<PhobosAttackRunExtension>() is { kind: { } practice })
            yield return new RunWeapon(flight, gun, practice, null);
    }

    public static RunWeapon? Find(CompPhobosFlight flight, string? key)
    {
        if (key == null) return null;
        foreach (RunWeapon weapon in Of(flight))
        {
            if (weapon.Key == key) return weapon;
        }
        return null;
    }
}

/// <summary>What a round meets.</summary>
public enum RoundMeets
{
    /// <summary>The ground at its aim point, and whoever stands there.</summary>
    Ground,
    /// <summary>A wall on her side of the aim point, or standing on it.</summary>
    Wall,
    /// <summary>A roof over the aim point, or over where the shell comes down through roof height.</summary>
    Roof,
    /// <summary>Beyond the map.</summary>
    OffMap,
}

/// <summary>Where one round of a gun line lands: the cell it meets, what it meets there, and the point it was aimed at.</summary>
public readonly record struct RoundLanding(IntVec3 Cell, RoundMeets Meets, Thing? Wall, float AimX, float AimZ);

/// <summary>
/// Where a gun line's rounds land (AR4, AR19). <b>The one function the preview and the firing both call</b>, so what is drawn is what is hit:
/// the aim point from the plan, a wall on her side of it within the shade her dive angle gives, and a roof. Simplifications, authored: a
/// shell is stopped by a full wall or by a roof and by nothing lower; a roof counts over the aim point and over where the shell passes roof
/// height.
/// </summary>
public static class GunLineLanding
{
    /// <summary>The height she flies the line at, cells: the kind's, never above her own flight height.</summary>
    public static float HeightCells(CompPhobosFlight flight, PhobosAttackRunKindDef kind) =>
        Mathf.Min(kind.heightMetres, flight.Props.flightHeightMetres) / FlightRules.MetresPerCell;

    public static IntVec3 CellAt(double x, double z) => new((int)Math.Floor(x), 0, (int)Math.Floor(z));

    public static RoundLanding Where(Map map, FlightPose line, GunLinePlan plan, PhobosAttackRunKindDef kind, float heightCells, int round)
    {
        double at = plan.RoundAt(round);
        FlightPose aim = line.Ahead(at);
        IntVec3 cell = CellAt(aim.X, aim.Z);
        if (!cell.InBounds(map)) return new RoundLanding(cell, RoundMeets.OffMap, null, (float)aim.X, (float)aim.Z);
        double shade = GunLineRule.ShadeCells(kind.wallHeightMetres / FlightRules.MetresPerCell, heightCells, kind.aimAheadCells);
        Thing? wall = null;
        IntVec3 wallCell = cell;
        GunLineRule.StoppedShort(shade, back =>
        {
            FlightPose p = line.Ahead(at - back);
            IntVec3 c = CellAt(p.X, p.Z);
            if (c == cell || !c.InBounds(map) || c.GetEdifice(map) is not { def.Fillage: FillCategory.Full } edifice) return false;
            wall = edifice;
            wallCell = c;
            return true;
        });
        if (wall != null) return new RoundLanding(wallCell, RoundMeets.Wall, wall, (float)aim.X, (float)aim.Z);
        FlightPose through = line.Ahead(at - shade);
        IntVec3 roofAt = CellAt(through.X, through.Z);
        if (cell.Roofed(map)) return new RoundLanding(cell, RoundMeets.Roof, null, (float)aim.X, (float)aim.Z);
        if (roofAt.InBounds(map) && roofAt.Roofed(map)) return new RoundLanding(roofAt, RoundMeets.Roof, null, (float)aim.X, (float)aim.Z);
        if (cell.GetEdifice(map) is { def.Fillage: FillCategory.Full } standing) return new RoundLanding(cell, RoundMeets.Wall, standing, (float)aim.X, (float)aim.Z);
        return new RoundLanding(cell, RoundMeets.Ground, null, (float)aim.X, (float)aim.Z);
    }

    /// <summary>How far back up its slope a shell is put into the world, cells: past the shade of a wall, and inside the game's own distance
    /// at which a bullet in flight is stopped by nothing (so only our wall and roof rule decides what it meets on the way).</summary>
    const double StartBack = 4.4;

    /// <summary>Combat Extended's gravity, in cells a second squared (its 9.8 m/s² over its 5 m cell).</summary>
    const double CombatExtendedGravity = 1.96;

    /// <summary>
    /// Fires one round at its landing: the game's own bullet, from a little way up its slope. Without Combat Extended it is aimed at the wall
    /// it meets, or at the ground, where the game's own chance says who in the cell is hit, our own people included (the game spares them
    /// only from a shooter close by, and she is not). With Combat Extended the shell flies its real path from above the walls and meets what
    /// stands in it. A round that meets a roof is spent on it.
    /// </summary>
    public static void Fire(VehiclePawn vehicle, RunWeapon weapon, RoundLanding landing, FlightPose line, PhobosAttackRunKindDef kind, float heightCells)
    {
        Map map = vehicle.Map;
        if (landing.Meets == RoundMeets.OffMap || weapon.Bullet is not { } bullet) return;
        if (landing.Meets == RoundMeets.Roof)
        {
            FleckMaker.ThrowMicroSparks(landing.Cell.ToVector3Shifted(), map);
            return;
        }
        double rad = line.Heading * Math.PI / 180;
        double back = StartBack;
        var origin = new Vector3((float)(landing.AimX - Math.Sin(rad) * back), 0f, (float)(landing.AimZ - Math.Cos(rad) * back));
        if (!origin.ToIntVec3().InBounds(map))
        {
            origin = new Vector3(landing.AimX, 0f, landing.AimZ);
            back = 0.5;
        }
        if (VehicleTurret.LaunchProjectileCE != null)
        {
            CETurretDataDefModExtension? data = weapon.Gun.GetModExtension<CETurretDataDefModExtension>();
            if (data is { _ammoSet: null, ammoSet: not null } && VehicleTurret.LookupAmmosetCE != null) data._ammoSet = VehicleTurret.LookupAmmosetCE(data.ammoSet);
            float speed = data is { speed: > 0 } ? data.speed : bullet.projectile.speed;
            double height = back * heightCells / kind.aimAheadCells;
            float angle = (float)GunLineRule.ShotAngle(back, height, speed, CombatExtendedGravity);
            VehicleTurret.LaunchProjectileCE(bullet, weapon.Turret?.loadedAmmo, data?._ammoSet, new Vector2(origin.x, origin.z),
                new LocalTargetInfo(landing.Cell), vehicle, angle, -(float)line.Heading, (float)height, speed);
            return;
        }
        var shell = (Projectile)GenSpawn.Spawn(bullet, origin.ToIntVec3(), map);
        LocalTargetInfo target = landing.Cell;
        ProjectileHitFlags flags = ProjectileHitFlags.All;
        if (landing.Wall is { Destroyed: false } wall)
        {
            target = wall;
            flags = ProjectileHitFlags.IntendedTarget;
        }
        else if (OursHit(vehicle, landing.Cell, map) is { } pawn)
        {
            target = pawn;
            flags = ProjectileHitFlags.IntendedTarget;
        }
        shell.Launch(vehicle, origin, target, target, flags, preventFriendlyFire: false, equipment: vehicle);
    }

    /// <summary>
    /// Whoever in the cell is not her enemy and is hit, by the game's own chance for a bullet landing beside someone (half, by body size, times
    /// the difficulty's friendly fire figure). The game applies this itself to her enemies; to the rest only from a shooter more than a few
    /// cells away, which a shell put in close above its target is not.
    /// </summary>
    static Pawn? OursHit(VehiclePawn vehicle, IntVec3 cell, Map map)
    {
        List<Thing> things = cell.GetThingList(map);
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is not Pawn pawn || pawn == vehicle || pawn.HostileTo(vehicle)) continue;
            float chance = 0.5f * Mathf.Clamp(pawn.BodySize, 0.1f, 2f) * Find.Storyteller.difficulty.friendlyFireChanceFactor;
            if (Rand.Chance(chance)) return pawn;
        }
        return null;
    }

    /// <summary>The gun's sound and flash at her nose; called for some rounds only, so a fast gun is not a wall of noise.</summary>
    public static void SoundAndFlash(VehiclePawn vehicle, RunWeapon weapon, Vector3 nose)
    {
        Map map = vehicle.Map;
        if (!nose.ToIntVec3().InBounds(map)) return;
        weapon.Gun.shotSound?.PlayOneShot(new TargetInfo(nose.ToIntVec3(), map));
        FleckMaker.Static(nose, map, FleckDefOf.ShotFlash, 6f);
    }
}

/// <summary>
/// A run laid out (AR4): the line, the rounds, the way onto it, where every round lands, who of ours is in it, and why it may not be flown.
/// Built by one function for the placer's preview, for the order and for the run as it is drawn in flight. Holds nothing saved.
/// </summary>
public sealed class RunLayout
{
    public PhobosAttackRunKindDef Kind = null!;
    public FlightPose Line;
    public GunLinePlan Plan;
    public RunPath Path;
    public double Speed;
    public float HeightCells;
    /// <summary>Why the run may not be flown, or null.</summary>
    public string? Refusal;
    /// <summary>The cells rounds land on, in firing order, each once; walls met; roofs met.</summary>
    public readonly List<IntVec3> Ground = new(), Walls = new(), Roofs = new();
    /// <summary>For each cell of <see cref="Ground"/>, the first round that lands on it (for dimming what is fired).</summary>
    public readonly List<int> GroundRound = new();
    /// <summary>Our people, guests, prisoners, animals and buildings in the cells the rounds land on (AR7).</summary>
    public readonly List<Thing> Friends = new();

    /// <summary>How far along the way she is as her guns open, and as her aim point leaves the line's end; and where the pass ends.</summary>
    public double OpenAlong => Path.Length + Kind.leadInCells;
    public double CloseAlong => OpenAlong + Plan.Length;
    public double EndAlong => CloseAlong + Kind.runOutCells;
    /// <summary>Where she is off the line herself: her aim point's distance past its end.</summary>
    public double ClearAlong => CloseAlong + Kind.aimAheadCells;

    public double SecondsToOpen => Speed <= 0 ? 0 : OpenAlong / Speed;
    public double SecondsToEnd => Speed <= 0 ? 0 : EndAlong / Speed;

    /// <summary>Where she joins the line: so far before its start that the lead-in and her guns' reach lie between.</summary>
    public static FlightPose JoinPoint(FlightPose line, PhobosAttackRunKindDef kind) => line.Ahead(-(kind.aimAheadCells + kind.leadInCells));

    /// <summary>
    /// Lays a run out for an aircraft from where she is now. <paramref name="rounds"/> is what the weapon holds; a run already ordered passes
    /// the rounds it planned and its line's length, so that it is drawn as it was ordered.
    /// </summary>
    public static RunLayout Build(CompPhobosFlight flight, RunWeapon weapon, FlightPose line, bool dense, FlightPose from, GunLinePlan? ordered = null,
        RunPath? flown = null, bool judge = true)
    {
        VehiclePawn vehicle = flight.Vehicle;
        Map map = vehicle.Map;
        PhobosAttackRunKindDef kind = weapon.Kind;
        var layout = new RunLayout { Kind = kind, Line = line, Speed = flight.RunSpeed(kind), HeightCells = GunLineLanding.HeightCells(flight, kind) };
        layout.Plan = ordered ?? GunLineRule.Plan(weapon.Rounds, kind.roundsAPass, dense ? kind.denseRoundsPerCell : kind.thinRoundsPerCell,
            weapon.RoundsPerSecond, layout.Speed, Math.Min(kind.longestCells, InsideLength(map, line, kind.longestCells)));
        layout.Path = flown ?? AttackRunRule.Join(from, JoinPoint(line, kind), flight.RunRadius(kind), flight.RunBounds());
        bool thick = false;
        IntVec3 last = IntVec3.Invalid;
        for (int i = 0; i < layout.Plan.Rounds; i++)
        {
            RoundLanding landing = GunLineLanding.Where(map, line, layout.Plan, kind, layout.HeightCells, i);
            if (landing.Meets == RoundMeets.OffMap || landing.Cell == last) continue;
            last = landing.Cell;
            switch (landing.Meets)
            {
                case RoundMeets.Ground:
                    if (!layout.Ground.Contains(landing.Cell))
                    {
                        layout.Ground.Add(landing.Cell);
                        layout.GroundRound.Add(i);
                    }
                    break;
                case RoundMeets.Wall:
                    if (!layout.Walls.Contains(landing.Cell)) layout.Walls.Add(landing.Cell);
                    break;
                default:
                    if (!layout.Roofs.Contains(landing.Cell)) layout.Roofs.Add(landing.Cell);
                    IntVec3 aim = GunLineLanding.CellAt(landing.AimX, landing.AimZ);
                    thick |= aim.InBounds(map) && aim.GetRoof(map) is { isThickRoof: true };
                    break;
            }
        }
        CountFriends(layout, map, vehicle);
        if (!judge) return layout;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        if (weapon.Refusal() is { } empty) layout.Refusal = empty;
        else if (!GunLineLanding.CellAt(line.X, line.Z).InBounds(map)) layout.Refusal = "PhobosAttackRun_RefuseOffMap".Translate().Resolve();
        else if (layout.Plan.Rounds <= 0) layout.Refusal = "PhobosAttackRun_RefuseNoLine".Translate(who).Resolve();
        else if (thick) layout.Refusal = "PhobosAttackRun_RefuseMountain".Translate().Resolve();
        else if (flight.RunFuel(kind) is { } fuel)
        {
            double needed = AttackRunRule.Fuel(layout.EndAlong, layout.Speed, fuel.RunPerSecond) * AttackRunFigures.FuelMargin + fuel.Reserve;
            if (fuel.Aboard < needed)
            {
                layout.Refusal = "PhobosAttackRun_RefuseFuel".Translate(who, needed.ToString("0").Named("NEEDED"), fuel.Aboard.ToString("0").Named("ABOARD")).Resolve();
            }
        }
        return layout;
    }

    /// <summary>How much of a line from its start lies inside the map, cells, up to a longest.</summary>
    static double InsideLength(Map map, FlightPose line, double longest)
    {
        double inside = 0;
        for (double s = 0; s <= longest; s += 0.5)
        {
            FlightPose p = line.Ahead(s);
            if (!GunLineLanding.CellAt(p.X, p.Z).InBounds(map)) break;
            inside = s;
        }
        return inside;
    }

    static void CountFriends(RunLayout layout, Map map, VehiclePawn vehicle)
    {
        Faction ours = Faction.OfPlayer;
        void Look(List<IntVec3> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                List<Thing> things = cells[i].GetThingList(map);
                for (int t = 0; t < things.Count; t++)
                {
                    Thing thing = things[t];
                    if (thing == vehicle || layout.Friends.Contains(thing)) continue;
                    bool friend = thing switch
                    {
                        Pawn pawn => pawn.Faction == ours || pawn.HostFaction == ours,
                        Building building => building.Faction == ours,
                        _ => false,
                    };
                    if (friend) layout.Friends.Add(thing);
                }
            }
        }
        Look(layout.Ground);
        Look(layout.Walls);
    }
}

/// <summary>Figures of the run kit that are not a kind's (authored).</summary>
public static class AttackRunFigures
{
    /// <summary>How much more fuel than the pass's own a run asks for before it is ordered.</summary>
    public const double FuelMargin = 1.15;
    /// <summary>How often a run under way looks at her fuel, and an aircraft waiting its turn looks at the one ahead, ticks.</summary>
    public const int LookEveryTicks = 60;
    /// <summary>Every so many rounds one plays the gun's sound and flash.</summary>
    public const int SoundEveryRounds = 4;
    /// <summary>How far ahead of her nose the example run starts while its button is hovered (AR3), cells.</summary>
    public const double ExampleAheadCells = 30;
}

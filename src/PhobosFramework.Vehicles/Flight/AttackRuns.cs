using System;
using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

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

    public static RoundLanding Where(Map map, FlightPose line, GunLinePlan plan, PhobosAttackRunKindDef kind, float heightCells, int round) =>
        Meet(map, ReleaseLanding.Point(line, plan.RoundAt(round), plan.RoundAside(round)), GunLineRule.ShadeCells(kind.wallHeightMetres / FlightRules.MetresPerCell, heightCells, kind.aimAheadCells));

    /// <summary>What something coming down on a point meets, flying the way the pose points: a full wall within its shade short of the point, then a
    /// roof over the point or over where it comes down through roof height, then a wall standing on the point, else the ground.</summary>
    public static RoundLanding Meet(Map map, FlightPose aim, double shade)
    {
        IntVec3 cell = CellAt(aim.X, aim.Z);
        if (!cell.InBounds(map)) return new RoundLanding(cell, RoundMeets.OffMap, null, (float)aim.X, (float)aim.Z);
        Thing? wall = null;
        IntVec3 wallCell = cell;
        GunLineRule.StoppedShort(shade, back =>
        {
            FlightPose p = aim.Ahead(-back);
            IntVec3 c = CellAt(p.X, p.Z);
            if (c == cell || !c.InBounds(map) || c.GetEdifice(map) is not { def.Fillage: FillCategory.Full } edifice) return false;
            wall = edifice;
            wallCell = c;
            return true;
        });
        if (wall != null) return new RoundLanding(wallCell, RoundMeets.Wall, wall, (float)aim.X, (float)aim.Z);
        FlightPose through = aim.Ahead(-shade);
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
    public static void Fire(VehiclePawn vehicle, RunGun weapon, RoundLanding landing, FlightPose line, PhobosAttackRunKindDef kind, float heightCells)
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
            VehicleTurret.LaunchProjectileCE(bullet, weapon.Shells, data?._ammoSet, new Vector2(origin.x, origin.z),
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
    public static void SoundAndFlash(VehiclePawn vehicle, RunGun weapon, Vector3 nose)
    {
        Map map = vehicle.Map;
        if (!nose.ToIntVec3().InBounds(map)) return;
        weapon.Gun.shotSound?.PlayOneShot(new TargetInfo(nose.ToIntVec3(), map));
        FleckMaker.Static(nose, map, FleckDefOf.ShotFlash, 6f);
    }
}

/// <summary>
/// A run laid out (AR4): the line, what is fired or let go along it, the way onto it, where every one lands, who of ours is in it, and why it may
/// not be flown. Built by one function for the placer's preview, for the order and for the run as it is drawn in flight. Holds nothing saved.
/// </summary>
public sealed partial class RunLayout : PassLayout
{
    public PhobosAttackRunKindDef Kind = null!;
    public RunPlan Plan = null!;
    public float HeightCells;
    /// <summary>The cells rounds land on, in firing order, each once; walls met; roofs met. A gun line's; walls and roofs are every kind's.</summary>
    public readonly List<IntVec3> Ground = new(), Walls = new(), Roofs = new();
    /// <summary>For each cell of <see cref="Ground"/>, the first round that lands on it (for dimming what is fired).</summary>
    public readonly List<int> GroundRound = new();
    /// <summary>Where each thing she lets go comes down, in order, and what it reaches (Framework 0.919.0).</summary>
    public readonly List<StoreLanding> Landings = new();
    /// <summary>For a guided run: how far its weapon reaches from where it leaves, and how far round its target a missile looks for another; 0
    /// where it does neither.</summary>
    public float ReachCells, SeekCells;
    /// <summary>What the player should know before the press that does not stop the run: nothing lights the target, no navigation signal.</summary>
    public string? Warning;
    /// <summary>What letting go does besides, where something is worth saying (Framework 0.931.0): an open bay is seen from further.</summary>
    public string? Notice;
    /// <summary>A tall thing she would be flown through, where one refuses the run (Framework 0.1021.0, HM418).</summary>
    public Thing? InTheWay;
    /// <summary>What a very large burst would do here (Framework 0.962.0; RB16); null for every other weapon.</summary>
    public LargeBurstPreview? Burst;
    /// <summary>Our people, guests, prisoners, animals and buildings in the cells it reaches (AR7); for a very large burst, all but the buildings.</summary>
    public readonly List<Thing> Friends = new();

    /// <summary>How far along the way she is as the first leaves, and as the last does; and where the pass ends.</summary>
    public double OpenAlong => Path.Length + Kind.leadInCells;
    public double CloseAlong => OpenAlong + Plan.LastAt - Plan.FirstAt;
    public double EndAlong => CloseAlong + RunOut;
    /// <summary>How far past the last release she flies on, cells.</summary>
    public double RunOut => Kind.RunOutAt(Speed);
    /// <summary>Where she is off the line herself, past the last place anything lands.</summary>
    public double ClearAlong => CloseAlong + Plan.PastEnd;

    public double SecondsToOpen => Speed <= 0 ? 0 : OpenAlong / Speed;
    public double SecondsToEnd => Speed <= 0 ? 0 : EndAlong / Speed;

    /// <summary>How far a stick reaches each way of its point, cells.</summary>
    public override double ReachEachWay => Plan.Stores ? Plan.Length / 2 : 0;

    /// <summary>Where she joins the line: the lead-in before the first one leaves.</summary>
    public static FlightPose JoinPoint(FlightPose line, RunPlan plan) => plan.Flown(line).Ahead(plan.FirstAt - plan.Kind.leadInCells);

    /// <summary>
    /// Lays a run out for an aircraft from where she is now. A run already ordered passes its plan and the way she flies, so that it is drawn as it
    /// was ordered.
    /// </summary>
    public static RunLayout Build(CompPhobosFlight flight, RunWeapon weapon, FlightPose line, bool dense, FlightPose from, RunAims? aims = null,
        RunPlan? ordered = null, RunPath? flown = null, bool judge = true)
    {
        VehiclePawn vehicle = flight.Vehicle;
        Map map = vehicle.Map;
        PhobosAttackRunKindDef kind = weapon.Kind;
        var layout = new RunLayout { Kind = kind, Line = line, Speed = flight.RunSpeed(kind), HeightCells = GunLineLanding.HeightCells(flight, kind) };
        layout.Plan = ordered ?? RunPlan.For(flight, weapon, dense, aims, weapon is RunGun ? InsideLength(map, line, kind.longestCells) : 0, line.Heading);
        layout.Path = flown ?? AttackRunRule.Join(from, JoinPoint(line, layout.Plan), flight.RunRadius(kind), flight.RunBounds());
        bool thick = weapon is RunStore store ? layout.LayStores(flight, store, map, aims) : layout.LayRounds(map);
        CountFriends(layout, map, vehicle);
        if (!judge) return layout;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        if ((weapon.Refusal() ?? NoSignal(weapon, map)) is { } empty) layout.Refusal = empty;
        else if (!GunLineLanding.CellAt(line.X, line.Z).InBounds(map)) layout.Refusal = "PhobosAttackRun_RefuseOffMap".Translate().Resolve();
        else if (layout.Plan.Count <= 0 || (layout.Plan.Stores && layout.Landings.TrueForAll(l => l.Meets == RoundMeets.OffMap)))
            layout.Refusal = "PhobosAttackRun_RefuseNoLine".Translate(who).Resolve();
        else if (thick) layout.Refusal = "PhobosAttackRun_RefuseMountain".Translate().Resolve();
        else if (layout.TallRefusal(flight) is { } tall) layout.Refusal = tall;
        else if (layout.Burst is { HerZone: LargeBurstZone.Flattened or LargeBurstZone.Hurt } near)
            layout.Refusal = "PhobosBurst_RefuseHer".Translate(who, Mathf.RoundToInt((float)near.HerCells).Named("CELLS"), Mathf.CeilToInt((float)near.Reach.Hurt).Named("HURT")).Resolve();
        else if (layout.Plan.Targeted && layout.TargetRefusal(vehicle, (RunStore)weapon) is { } target) layout.Refusal = target;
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

    /// <summary>Why a tall thing stops this run, or null (HM418): one that stands where she would be too low to pass over it, coming down to the line, on it,
    /// or climbing away. Looked at as the run is laid and ordered, never in flight.</summary>
    string? TallRefusal(CompPhobosFlight flight)
    {
        LowPass pass = flight.LowOf(Path, Kind, Speed, ClearAlong);
        RunPath path = Path;
        InTheWay = TallNear.InTheWay(flight, s => path.At(s), pass, Math.Max(0, pass.LowFrom - pass.DownCells), Math.Max(ClearAlong, Math.Min(EndAlong, ClearAlong + pass.UpCells)));
        if (InTheWay == null) return null;
        double metres = TallThings.Of(InTheWay);
        if (Seen.Wants("aircraft.run-refused-tall", flight.Vehicle))
            Seen.Note("aircraft.run-refused-tall", flight.Vehicle, InTheWay.def.defName, values: new List<KeyValuePair<string, double>> { new("tall", metres), new("low", pass.LowMetres) });
        return "PhobosTall_RefuseRun".Translate(InTheWay.LabelShort.Named("THING"), metres.ToString("0").Named("METRES")).Resolve();
    }

    /// <summary>Lays a gun line's rounds; whether any is aimed beneath a mountain.</summary>
    bool LayRounds(Map map)
    {
        bool thick = false;
        IntVec3 last = IntVec3.Invalid;
        for (int i = 0; i < Plan.Gun.Rounds; i++)
        {
            RoundLanding landing = GunLineLanding.Where(map, Line, Plan.Gun, Kind, HeightCells, i);
            if (landing.Meets == RoundMeets.OffMap || landing.Cell == last) continue;
            last = landing.Cell;
            switch (landing.Meets)
            {
                case RoundMeets.Ground:
                    if (!Ground.Contains(landing.Cell))
                    {
                        Ground.Add(landing.Cell);
                        GroundRound.Add(i);
                    }
                    break;
                case RoundMeets.Wall:
                    if (!Walls.Contains(landing.Cell)) Walls.Add(landing.Cell);
                    break;
                default:
                    if (!Roofs.Contains(landing.Cell)) Roofs.Add(landing.Cell);
                    IntVec3 aim = GunLineLanding.CellAt(landing.AimX, landing.AimZ);
                    thick |= aim.InBounds(map) && aim.GetRoof(map) is { isThickRoof: true };
                    break;
            }
        }
        return thick;
    }

    /// <summary>Lays each thing she lets go, with what it reaches; whether any is aimed beneath a mountain.</summary>
    bool LayStores(CompPhobosFlight flight, RunStore store, Map map, RunAims? aims)
    {
        bool thick = false;
        double height = RunPlan.HeightMetres(flight, Kind);
        Notice = store.Holder.Notice(store.Def);
        if (Plan.Targeted) (ReachCells, SeekCells) = (store.Figures.reachCells, Kind.shape == RunShape.Seeker ? store.Figures.seekCells : 0f);
        for (int i = 0; i < Plan.Drops.Count; i++)
        {
            StoreLanding landing = ReleaseLanding.Where(map, Line, Plan, i, height, Speed, aims);
            Landings.Add(landing);
            if (landing.Meets == RoundMeets.OffMap) continue;
            thick |= landing.Cell.GetRoof(map) is { isThickRoof: true };
            if (Plan.Heavy && PhobosLargeBurst.Of(store.Def) is { } large)
            {
                Burst = LargeBurstPreview.Build(flight, this, large, HeavyRun.Steers(store.Figures, map), Friends);
                continue;
            }
            if (landing.Meets == RoundMeets.Wall && !Walls.Contains(landing.Cell)) Walls.Add(landing.Cell);
            else if (landing.Meets == RoundMeets.Roof && !Roofs.Contains(landing.Cell)) Roofs.Add(landing.Cell);
            ReleaseLanding.Reach(map, landing, store.Figures, Kind, Plan.StripShare, Plan.Duds);
        }
        if (Plan.Falls && Plan.Heavy) Warning = "PhobosBurst_WarnNoSignal".Translate(store.Label.Named("WEAPON")).Resolve();
        else if (Plan.Falls) Warning = "PhobosAttackRun_WarnNoSignal".Translate(store.Label.Named("WEAPON")).Resolve();
        else if (Plan.Targeted && store.Figures.guidance == StoreGuidance.Laser)
        {
            for (int i = 0; i < Landings.Count && Warning == null; i++)
            {
                if (!TargetLights.Lit(map, flight.Vehicle.Faction, Landings[i].Target, out string? why))
                    Warning = "PhobosAttackRun_WarnNoLight".Translate(TargetName(Landings[i].Target).Named("TARGET"), why!.Named("WHY"), store.Label.Named("WEAPON")).Resolve();
            }
        }
        return thick;
    }

    /// <summary>What a target is called: the thing, or "the spot" for bare ground.</summary>
    public static string TargetName(LocalTargetInfo target) => target.Thing is { } thing ? thing.LabelShort : "PhobosAttackRun_TheSpot".Translate().Resolve();

    /// <summary>Why a target cannot be struck from this line, or null: beyond the weapon's reach or too far off her nose as it leaves, or, for a
    /// missile that homes on a transmitter, nothing there that transmits.</summary>
    string? TargetRefusal(VehiclePawn vehicle, RunStore store)
    {
        for (int i = 0; i < Landings.Count; i++)
        {
            StoreLanding landing = Landings[i];
            NamedArgument target = TargetName(landing.Target).Named("TARGET");
            if (landing.Meets == RoundMeets.OffMap) return "PhobosAttackRun_RefuseOffMap".Translate().Resolve();
            if (Kind.shape == RunShape.Seeker && !GroundSeekers.Finds(vehicle.Map, vehicle.Faction, landing.Target.Thing))
                return (GroundSeekers.OwnSends(vehicle.Map, vehicle.Faction, landing.Target.Thing) ? "PhobosAttackRun_RefuseOwn" : "PhobosAttackRun_RefuseNotSending")
                    .Translate(target, store.Label.Named("WEAPON")).Resolve();
            if (!ReleaseRule.InsideReach(Line.Ahead(Plan.Drops[landing.Drop].leaves), landing.At.X, landing.At.Z, store.Figures.reachCells, Kind.noseDegrees))
                return "PhobosAttackRun_RefuseReach".Translate(target, store.Figures.reachCells.ToString("0").Named("REACH"), Kind.noseDegrees.ToString("0").Named("DEGREES")).Resolve();
        }
        return null;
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

    static readonly HashSet<Thing> counted = new();
    static readonly HashSet<IntVec3> strayed = new();

    static void CountFriends(RunLayout layout, Map map, VehiclePawn vehicle)
    {
        Faction ours = Faction.OfPlayer;
        counted.Clear();
        void Look(List<IntVec3> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                List<Thing> things = cells[i].GetThingList(map);
                for (int t = 0; t < things.Count; t++)
                {
                    Thing thing = things[t];
                    if (thing == vehicle) continue;
                    bool friend = thing switch
                    {
                        Pawn pawn => pawn.Faction == ours || pawn.HostFaction == ours,
                        Building building => building.Faction == ours,
                        _ => false,
                    };
                    if (friend && counted.Add(thing)) layout.Friends.Add(thing);
                }
            }
        }
        if (layout.Plan.Stores && layout.Plan.Wide > 0f)
        {
            // In the dark with no night sight, or pushed out of a hold unaimed, each may stray from its mark: whoever any of them could reach counts (AR48).
            strayed.Clear();
            var reach = new List<IntVec3>();
            for (int i = 0; i < layout.Landings.Count; i++)
            {
                foreach (IntVec3 cell in layout.Landings[i].Cells)
                {
                    foreach (IntVec3 near in GenRadial.RadialCellsAround(cell, layout.Plan.Wide, useCenter: true))
                    {
                        if (near.InBounds(map) && strayed.Add(near)) reach.Add(near);
                    }
                }
            }
            strayed.Clear();
            Look(reach);
        }
        else if (layout.Plan.Stores)
        {
            for (int i = 0; i < layout.Landings.Count; i++) Look(layout.Landings[i].Cells);
        }
        else
        {
            Look(layout.Ground);
            Look(layout.Walls);
        }
        counted.Clear();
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
}

using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// One bomb, rocket or missile on its way down (Framework 0.919.0; docs/development/aircraft-attack-runs.md, AR20 to AR25): where it left and how
/// high, where it is to land and when, and what guides it. Saved with its map.
/// </summary>
public sealed class StoreInAir : IExposable
{
    public ThingDef? store;
    public VehiclePawn? from;
    public Faction? faction;
    /// <summary>Where it left her and how high, metres; and where it comes down, with the way it flies.</summary>
    public float fromX, fromZ, fromHeight, toX, toZ, heading;
    public int leftTick, landTick;
    /// <summary>Its target, where it is guided to one, and the tick its guidance was lost; -1 while it has it.</summary>
    public LocalTargetInfo target = LocalTargetInfo.Invalid;
    public int blindSince = -1;
    /// <summary>What the plan fixed: the share of its strip of fire the weather leaves, and whether some bomblets fail.</summary>
    public float stripShare = 1f;
    public bool duds;
    /// <summary>Dropped, not aimed (Framework 0.929.0): it falls unarmed, whatever it is; and what it weighed then (Framework 0.963.0), 0 for its own Mass.</summary>
    public bool unarmed;
    public float kilograms;
    /// <summary>A heavy bomb's (Framework 0.962.0; RB17 to RB19): its mark, how far the wind its crew read carries it over the whole fall, cells east and north,
    /// and whether it bursts on the ground.</summary>
    public float markX, markZ, windX, windZ;
    public bool onGround;

    public PhobosStoreExtension? Figures => PhobosStoreExtension.Of(store);

    public float Through(int tick) => landTick <= leftTick ? 1f : Mathf.Clamp01((tick - leftTick) / (float)(landTick - leftTick));

    /// <summary>Where it comes down as things stand: on past its last aim point where it lost its guidance (AR24). A heavy bomb is moved as it falls instead.</summary>
    public FlightPose LandsAt
    {
        get
        {
            var aim = new FlightPose(toX, toZ, heading);
            return blindSince < 0 || Figures is not { kind.shape: not RunShape.Heavy } figures ? aim : aim.Ahead(ReleaseRule.DriftCells((landTick - blindSince) / 60.0, figures.driftCellsPerSecond));
        }
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref store, "store");
        Scribe_References.Look(ref from, "from");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref fromX, "fromX");
        Scribe_Values.Look(ref fromZ, "fromZ");
        Scribe_Values.Look(ref fromHeight, "fromHeight");
        Scribe_Values.Look(ref toX, "toX");
        Scribe_Values.Look(ref toZ, "toZ");
        Scribe_Values.Look(ref heading, "heading");
        Scribe_Values.Look(ref leftTick, "leftTick");
        Scribe_Values.Look(ref landTick, "landTick");
        Scribe_TargetInfo.Look(ref target, "target", LocalTargetInfo.Invalid);
        Scribe_Values.Look(ref blindSince, "blindSince", -1);
        Scribe_Values.Look(ref stripShare, "stripShare", 1f);
        Scribe_Values.Look(ref duds, "duds");
        Scribe_Values.Look(ref unarmed, "unarmed");
        Scribe_Values.Look(ref kilograms, "kilograms");
        Scribe_Values.Look(ref markX, "markX");
        Scribe_Values.Look(ref markZ, "markZ");
        Scribe_Values.Look(ref windX, "windX");
        Scribe_Values.Look(ref windZ, "windZ");
        Scribe_Values.Look(ref onGround, "onGround");
    }
}

/// <summary>Something still to come from one that has landed: a cell its front of fire reaches, or one of its bomblets. Saved with its map.</summary>
public sealed class StoreAfter : IExposable
{
    public ThingDef? store;
    public VehiclePawn? from;
    public Faction? faction;
    public IntVec3 cell;
    public int due;
    /// <summary>A bomblet's: whether it fails to go off, and whether it is heard.</summary>
    public bool fails, heard;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref store, "store");
        Scribe_References.Look(ref from, "from");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref cell, "cell");
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref fails, "fails");
        Scribe_Values.Look(ref heard, "heard");
    }
}

/// <summary>
/// The attack runs of a map: draws them on the map being looked at, and carries what they let go from the aircraft to its burst (Framework 0.919.0).
/// With nothing falling it costs one check a tick, and with no aircraft in the air and no button hovered two a frame.
/// </summary>
public sealed class MapComponent_PhobosAttackRuns : MapComponent
{
    /// <summary>How often a guided one looks for its light, its signal or its transmitter, ticks.</summary>
    internal const int GuideEveryTicks = 15;
    /// <summary>How far through its fall a case opens, and how long its bomblets then take to spread over their oval, ticks (authored).</summary>
    const float CaseOpens = 0.6f;
    const int BombletSpreadTicks = 40;
    const int TrailEveryTicks = 2;

    List<StoreInAir> falling = new();
    List<StoreAfter> after = new();

    public MapComponent_PhobosAttackRuns(Map map) : base(map) => Reports = new StrikeReports(map);

    /// <summary>What is still to be told of the runs over this map (Framework 0.940.0; JS15). Saved with it.</summary>
    public StrikeReports Reports { get; }

    public static MapComponent_PhobosAttackRuns? Of(Map? map) => RememberedPart.Of<MapComponent_PhobosAttackRuns>(map);

    /// <summary>What is in the air now, for the checks and the dev actions.</summary>
    public IReadOnlyList<StoreInAir> Falling => falling;

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref falling, "PhobosAttackRuns_Falling", LookMode.Deep);
        Scribe_Collections.Look(ref after, "PhobosAttackRuns_After", LookMode.Deep);
        Reports.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        falling ??= new List<StoreInAir>();
        after ??= new List<StoreAfter>();
        falling.RemoveAll(s => s?.store == null || (!s.unarmed && s.Figures?.kind == null));
        after.RemoveAll(a => a?.store == null);
    }

    /// <summary>One has left an aircraft.</summary>
    public void Add(StoreInAir store) => falling.Add(store);

    public override void MapComponentTick()
    {
        if (falling.Count == 0 && after.Count == 0 && Reports.Idle) return;
        int now = Find.TickManager.TicksGame;
        for (int i = falling.Count - 1; i >= 0; i--)
        {
            StoreInAir store = falling[i];
            if (store.unarmed)
            {
                if (now < store.landTick) continue;
                falling.RemoveAt(i);
                UnarmedFalls.Land(store, map);
                continue;
            }
            PhobosStoreExtension figures = store.Figures!;
            if (now < store.landTick)
            {
                if ((now - store.leftTick) % GuideEveryTicks == 0) Guide(store, figures, now);
                if (figures.trail && now % TrailEveryTicks == 0) Trail(store, now);
                continue;
            }
            falling.RemoveAt(i);
            Land(store, figures, now);
        }
        for (int i = after.Count - 1; i >= 0; i--)
        {
            if (now < after[i].due) continue;
            StoreAfter next = after[i];
            after.RemoveAt(i);
            if (PhobosStoreExtension.Of(next.store) is not { kind: { } kind } figures) continue;
            if (kind.shape == RunShape.Fire) Light(next, figures);
            else Bomblet(next, figures);
        }
        if (!Reports.Idle) Reports.Tick(now, Pending);
    }

    /// <summary>Whether something this aircraft let go is still to come down, to burn or to burst, or its burst is still being worked out.</summary>
    bool Pending(VehiclePawn? from) => falling.Exists(one => one.from == from) || after.Exists(one => one.from == from) || LargeBursts.Working(from);

    // ---- Guidance (AR24, AR25) ----

    /// <summary>A guided one follows its target while it has its light or its signal; one that homes on a transmitter that went quiet looks nearby for
    /// another. While it has nothing, it flies on, and lands long.</summary>
    void Guide(StoreInAir store, PhobosStoreExtension figures, int now)
    {
        if (figures.kind!.shape == RunShape.Heavy)
        {
            HeavyRun.Fall(store, figures, map, now);
            return;
        }
        if (!store.target.IsValid) return;
        bool has = figures.kind!.shape == RunShape.Seeker ? Homes(store, figures)
            : figures.guidance == StoreGuidance.Laser ? TargetLights.Lit(map, store.faction, store.target, out _) : NavigationSignal.On(map);
        if (!has)
        {
            if (store.blindSince >= 0) return;
            store.blindSince = now;
            if (Seen.Wants("aircraft.run-guidance", store.from, "lost")) Seen.Note("aircraft.run-guidance", store.from, Sent(store), "lost");
            return;
        }
        store.blindSince = -1;
        // A satellite's bomb flies to the place it was given as it left; the others follow what they are guided to.
        if (figures.guidance == StoreGuidance.Satellite) return;
        Vector3 at = ReleaseLanding.TargetPoint(store.target);
        (store.toX, store.toZ) = (at.x, at.z);
        store.heading = (float)FlightPathRule.HeadingTo(at.x - store.fromX, at.z - store.fromZ, store.heading);
    }

    bool Homes(StoreInAir store, PhobosStoreExtension figures)
    {
        if (GroundSeekers.Finds(map, store.faction, store.target.Thing)) return true;
        if (GroundSeekers.Nearest(map, store.faction, new Vector3(store.toX, 0f, store.toZ), figures.seekCells) is not { } other) return false;
        store.target = other;
        if (Seen.Wants("aircraft.run-guidance", store.from, "another")) Seen.Note("aircraft.run-guidance", store.from, other.def.defName, "another");
        return true;
    }

    // ---- Landing ----

    /// <summary>It comes down: a shield that stops what falls from the air stops it; a mountain's roof takes it; else a thin roof falls in and it
    /// does what its kind does.</summary>
    void Land(StoreInAir store, PhobosStoreExtension figures, int now)
    {
        FlightPose at = store.LandsAt;
        IntVec3 cell = GunLineLanding.CellAt(at.X, at.Z);
        if (!cell.InBounds(map)) return;
        RunShape shape = figures.kind!.shape;
        bool shielded = Shielded(cell, store.from, shape is RunShape.Rockets);
        // What stands there is noted before anything happens to it (Framework 0.940.0; JS15).
        Reports.ComesDown(store, figures, at, cell, shielded);
        if (shielded)
        {
            if (Seen.Wants("aircraft.run-shielded", store.from)) Seen.Note("aircraft.run-shielded", store.from, store.store?.label);
            return;
        }
        if (cell.GetRoof(map) is { isThickRoof: true })
        {
            FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), map, 3f, Color.grey);
            return;
        }
        if (shape == RunShape.Bomblets)
        {
            Scatter(store, figures, at, now);
            return;
        }
        if (shape == RunShape.Heavy && PhobosLargeBurst.Of(store.store) is { } large)
        {
            HeavyRun.Burst(store, figures, large, map, cell);
            return;
        }
        if (cell.Roofed(map) && cell.GetEdifice(map) is not { def.Fillage: FillCategory.Full }) RoofCollapserImmediate.DropRoofInCells(cell, map);
        Burst(cell, store.store!, figures, store.from, heard: true);
        if (shape == RunShape.Fire) Front(store, figures, at, now);
        if (Seen.Wants("aircraft.run-landed", store.from, shape.ToString()))
        {
            Seen.Note("aircraft.run-landed", store.from, Sent(store), shape.ToString(), new List<KeyValuePair<string, double>>
            {
                new("cellsOff", OffTarget(store, at)), new("blind", store.blindSince < 0 ? 0 : 1), new("radius", figures.blastRadius),
            });
        }
    }

    /// <summary>What it is, and the kind of thing it went for where it follows one, for a note.</summary>
    static string? Sent(StoreInAir store) => store.target.Thing is { } thing ? store.store?.label + " at " + thing.def.defName : store.store?.label;

    /// <summary>How far from where it was sent it came down, cells: from its target where it follows one.</summary>
    static double OffTarget(StoreInAir store, FlightPose at)
    {
        Vector3 wanted = store.target.IsValid && store.Figures?.guidance != StoreGuidance.Satellite ? ReleaseLanding.TargetPoint(store.target) : new Vector3(store.toX, 0f, store.toZ);
        double dx = at.X - wanted.x, dz = at.Z - wanted.z;
        return Math.Sqrt(dx * dx + dz * dz);
    }

    /// <summary>Whether a working shield over the cell stops it, as the game's own stop a bombardment: one against what falls from the air, or for
    /// a rocket, which comes in low, one against shots as well.</summary>
    bool Shielded(IntVec3 cell, Thing? from, bool low)
    {
        List<Thing> shields = map.listerThings.ThingsInGroup(ThingRequestGroup.ProjectileInterceptor);
        for (int i = 0; i < shields.Count; i++)
        {
            if (shields[i].TryGetComp<CompProjectileInterceptor>() is not { Active: true } shield) continue;
            CompProperties_ProjectileInterceptor props = shield.Props;
            if (!props.interceptAirProjectiles && !(low && props.interceptGroundProjectiles)) continue;
            if (!cell.InHorDistOf(shields[i].Position, props.radius)) continue;
            if (!props.interceptNonHostileProjectiles && (from == null || !from.HostileTo(shields[i]))) continue;
            Effecter effect = (props.interceptEffect ?? EffecterDefOf.Interceptor_BlockedProjectile).Spawn();
            effect.Trigger(new TargetInfo(cell, map), TargetInfo.Invalid);
            effect.Cleanup();
            return true;
        }
        return false;
    }

    void Burst(IntVec3 cell, ThingDef store, PhobosStoreExtension figures, Thing? from, bool heard)
    {
        if (figures.blastRadius <= 0f) return;
        GenExplosion.DoExplosion(cell, map, figures.blastRadius, figures.Damage, from, figures.damageAmount,
            CombatExtendedRules.BlastPenetrationForDamage(figures.damageAmount, OptionalMods.IsActive(OptionalMods.CombatExtended)),
            weapon: store, doSoundEffects: heard, screenShakeFactor: heard ? 1f : 0f);
    }

    /// <summary>The front of fire sets out along her path (AR22): each cell of the strip gets its fuel and its fire as the front reaches it.</summary>
    void Front(StoreInAir store, PhobosStoreExtension figures, FlightPose at, int now)
    {
        List<(IntVec3 Cell, double Along)> strip = ReleaseLanding.Strip(map, at, figures, store.stripShare);
        for (int i = 0; i < strip.Count; i++)
        {
            double from = strip[i].Along + figures.stripShortCells;
            after.Add(new StoreAfter
            {
                store = store.store, from = store.from, faction = store.faction, cell = strip[i].Cell,
                due = now + 1 + (int)(Math.Max(0, from) / figures.frontCellsPerSecond * 60),
            });
        }
        if (Seen.Wants("aircraft.run-fire-front", store.from))
        {
            Seen.Note("aircraft.run-fire-front", store.from, values: new List<KeyValuePair<string, double>>
            {
                new("cells", strip.Count), new("share", store.stripShare),
            });
        }
    }

    void Light(StoreAfter next, PhobosStoreExtension figures)
    {
        if (!next.cell.InBounds(map) || next.cell.Roofed(map)) return;
        FilthMaker.TryMakeFilth(next.cell, map, CrashDefOf.Filth_Fuel);
        // Rain that falls on it afterwards puts it out, by the game's own rule.
        bool lit = FireUtility.TryStartFireIn(next.cell, map, figures.fireSize, next.from);
        List<Thing> things = next.cell.GetThingList(map);
        for (int i = things.Count - 1; i >= 0; i--)
        {
            if (things[i] is Pawn { Spawned: true } pawn && !(pawn is VehiclePawn vehicle && FlightRegistry.InAir(vehicle))) pawn.TryAttachFire(figures.fireSize, next.from);
        }
        FleckMaker.ThrowFireGlow(next.cell.ToVector3Shifted(), map, 1.5f);
        if (lit && Seen.Wants("aircraft.run-fire-lit", next.from))
            Seen.Note("aircraft.run-fire-lit", next.from, values: new List<KeyValuePair<string, double>> { new("size", next.cell.GetFirstThing<Fire>(map)?.fireSize ?? 0f) });
    }

    /// <summary>The case is open: its bomblets come down over the oval one after another, by the fixed pattern (AR23).</summary>
    void Scatter(StoreInAir store, PhobosStoreExtension figures, FlightPose at, int now)
    {
        int index = 0, failing = 0;
        foreach (IntVec3 cell in ReleaseLanding.Bomblets(at, figures))
        {
            bool fails = ReleaseRule.Fails(index, figures.dudShare) && store.duds;
            if (cell.InBounds(map))
            {
                after.Add(new StoreAfter
                {
                    store = store.store, from = store.from, faction = store.faction, cell = cell, fails = fails, heard = index % figures.soundEvery == 0,
                    // Near the middle first, as the pattern runs outward; a few ticks between one and the next.
                    due = now + 1 + index * BombletSpreadTicks / Math.Max(1, figures.bomblets),
                });
                if (fails) failing++;
            }
            index++;
        }
        if (Seen.Wants("aircraft.run-bomblets", store.from, store.duds ? "duds" : "all"))
        {
            Seen.Note("aircraft.run-bomblets", store.from, variant: store.duds ? "duds" : "all",
                values: new List<KeyValuePair<string, double>> { new("bomblets", index), new("fail", failing) });
        }
    }

    void Bomblet(StoreAfter next, PhobosStoreExtension figures)
    {
        if (!next.cell.InBounds(map)) return;
        if (next.cell.Roofed(map))
        {
            // Spent on the roof: a bomblet is too light to break it.
            FleckMaker.ThrowMicroSparks(next.cell.ToVector3Shifted(), map);
            return;
        }
        // Where one that failed cannot lie, it goes off after all: nothing is lost unseen.
        if (next.fails && figures.dud is { } dud && Building_PhobosDud.Lies(map, next.cell, dud, next.faction)) return;
        Burst(next.cell, next.store!, figures, next.from, next.heard);
    }

    // ---- Drawing ----

    void Trail(StoreInAir store, int now)
    {
        if (map != Find.CurrentMap) return;
        Vector3 at = Place(store, now);
        if (at.ToIntVec3().InBounds(map)) FleckMaker.ThrowSmoke(at, map, 0.6f);
    }

    /// <summary>Where it is over the ground: evenly from where it left to where it lands.</summary>
    static Vector3 Place(StoreInAir store, int now)
    {
        float t = store.Through(now);
        FlightPose to = store.LandsAt;
        return new Vector3(Mathf.Lerp(store.fromX, (float)to.X, t), 0f, Mathf.Lerp(store.fromZ, (float)to.Z, t));
    }

    /// <summary>How high it is, metres: one with a motor comes down evenly, and so does one slowed by its parachute; the rest fall ever faster.</summary>
    static float Height(StoreInAir store, PhobosStoreExtension? figures, float through) =>
        store.fromHeight * (!store.unarmed && figures!.kind! is { storeSpeed: > 0f } or { shape: RunShape.Heavy } ? 1f - through : (float)ReleaseRule.HeightShare(through));

    public override void MapComponentUpdate()
    {
        if (map != Find.CurrentMap || WorldRendererUtility.WorldRendered) return;
        AttackRunView.Update(map);
        if (falling.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        for (int i = 0; i < falling.Count; i++) StoreDrawing.Draw(falling[i], Place(falling[i], now), Height(falling[i], falling[i].Figures, falling[i].Through(now)),
            falling[i].Through(now), CaseOpens);
    }

    public override void MapComponentOnGUI()
    {
        if (map != Find.CurrentMap || WorldRendererUtility.WorldRendered) return;
        AttackRunView.OnGUI(map);
        EmergencyDrawing.Words(map);
    }
}

/// <summary>Draws one bomb, rocket or missile in the air with its shadow; a case that has opened as its bomblets, drawing apart.</summary>
[StaticConstructorOnStartup]
public static class StoreDrawing
{
    static readonly Material Shadow = MaterialPool.MatFrom("Things/Skyfaller/SkyfallerShadowCircle", ShaderDatabase.Transparent);
    static readonly Material Canopy = MaterialPool.MatFrom("Phobos/VehicleSystems/Airdrop/CanopyOpen", ShaderDatabase.Cutout);
    /// <summary>The canopy that slows a heavy bomb: how wide it is beside the bomb's length, and how far behind it (authored).</summary>
    const float CanopyWidth = 1.3f, CanopyBehind = 1.15f;
    static readonly Material Bomblet = SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.15f, 0.15f, 0.14f));

    public static void Draw(StoreInAir store, Vector3 at, float heightMetres, float through, float opens)
    {
        if (store.store is not { } def) return;
        PhobosStoreExtension? figures = store.Figures;
        if (figures == null && !store.unarmed) return;
        // A pylon or a pod has no figures of a run: it falls at the size it lies on the ground.
        float width = figures?.drawWidth ?? def.graphicData?.drawSize.x ?? 1f, length = figures?.drawLength ?? def.graphicData?.drawSize.y ?? 1f;
        float air = AltitudeLayer.Skyfaller.AltitudeFor(), ground = AltitudeLayer.Shadows.AltitudeFor();
        (double ox, double oz) = FlightPathRule.ShadowOffset(1, heightMetres / FlightRules.MetresPerCell);
        if (!store.unarmed && figures!.kind!.shape == RunShape.Bomblets && through > opens)
        {
            // From where the case opened to its own cell, each on its own straight way.
            float apart = (through - opens) / Mathf.Max(0.01f, 1f - opens);
            foreach (IntVec3 cell in ReleaseLanding.Bomblets(store.LandsAt, figures))
            {
                Vector3 there = Vector3.Lerp(at, cell.ToVector3Shifted(), apart);
                there.y = air;
                Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(there, Quaternion.identity, new Vector3(0.18f, 1f, 0.18f)), Bomblet, 0);
            }
            return;
        }
        // A little larger the higher it is, as it is nearer the eye.
        float size = 1f + Mathf.Clamp01(heightMetres / 60f) * 0.35f;
        Quaternion turned = Quaternion.AngleAxis(store.heading, Vector3.up);
        var shadowAt = new Vector3(at.x + (float)ox, ground, at.z + (float)oz);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(shadowAt, turned, new Vector3(width, 1f, length)), Shadow, 0);
        // One its parachute slows trails it, over the bomb, as the canopy is higher (Framework 0.963.0; RB15). One that was shed never opens it.
        if (!store.unarmed && figures!.kind!.shape == RunShape.Heavy)
        {
            Vector3 behind = new Vector3(at.x, air + 0.02f, at.z) - turned * Vector3.forward * (length * size * CanopyBehind);
            GenDraw.DrawLineBetween(new Vector3(at.x, air + 0.01f, at.z), behind, SimpleColor.White, 0.06f);
            float wide = length * size * CanopyWidth;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(behind, turned, new Vector3(wide, 1f, wide)), Canopy, 0);
        }
        Material? picture = figures?.FallingPicture;
        if (picture != null) width = length;
        else if ((picture = def.graphic?.MatSingle) == null) return;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(new Vector3(at.x, air, at.z), turned, new Vector3(width * size, 1f, length * size)), picture, 0);
    }
}

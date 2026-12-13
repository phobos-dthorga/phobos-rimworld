using Phobos.Framework;
using Phobos.Framework.Launch;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio;

/// <summary>
/// A surface-to-air missile in flight over a map (Radio 0.85.0; docs/development/radar-and-air-defence.md, RD10; the owner's card of
/// 30 Nov 2026: "a missile you can see fly", the hit or miss decided as it arrives). Two ways to fly:
/// <list type="bullet">
/// <item>At a target over the map (an aircraft, a falling pod): it steers at where the target is each tick; on reaching it the hit is
/// rolled. A target gone before then (landed, left) is a miss.</item>
/// <item>Away, at a raid still on its way in: it flies off the map along the raid's bearing, and the hit is rolled as it leaves.</item>
/// </list>
/// <para>Cost: one small thing for a few seconds: a step, and a puff of smoke every third tick while on screen. Saved, so a save made while
/// one flies loads with it still flying.</para>
/// <para>Since Radio 0.426.0, a launcher that names a launch look (LK9 in docs/development/launch-kit.md; the owner's card of 13 Dec 2026: "A moving
/// play") has the launch kit light it and carry its flame and trail (<see cref="LaunchKit.Follow"/>), in place of the plain puffs. Its flight is
/// unchanged. The trail is not saved: after a load the kit takes it up again, lit and part burnt.</para>
/// </summary>
public class PhobosSamMissile : Thing, IPhobosLaunchCarrier
{
    private const int SmokeEveryTicks = 3;

    private Vector3 at;
    private Vector3 heading = Vector3.forward;
    private Thing? target;
    private Thing? launcher;
    private float chance;
    private float aircraftDamage;
    private float raidersPerHit;
    private bool away;
    private int raidHeldTick = -1;
    private int raidFireTick = -1;
    private int age;
    private SoundDef? hitSound;
    private Phobos.Framework.Rules.SeekerKind seeker;
    private PhobosLaunchLookDef? look;

    public override Vector3 DrawPos => new(at.x, def.Altitude, at.z);

    Vector3 IPhobosLaunchCarrier.FlightPos => at;
    Vector3 IPhobosLaunchCarrier.FlightHeading => heading;
    bool IPhobosLaunchCarrier.InFlight => Spawned;

    // Radio 0.443.0: what the radar scope and the emitter list read of a missile in flight (MissilesInFlight).
    internal Vector3 At => at;
    internal Vector3 Heading => heading;
    internal Thing? Target => target;
    internal Phobos.Framework.Rules.SeekerKind Seeker => seeker;
    /// <summary>Whose it is: its launcher's side, or its own.</summary>
    internal Faction? Side => launcher?.Faction ?? Faction;

    /// <summary>Launches a missile from a launcher at something over its map. Null when the launcher's Def names no missile.</summary>
    public static PhobosSamMissile? LaunchAt(CompSamLauncher launcher, Thing target, float chance)
    {
        PhobosSamMissile? missile = Make(launcher, chance);
        if (missile == null) return null;
        missile.target = target;
        missile.heading = Flat(target.DrawPos - missile.at);
        Spawn(missile, launcher);
        // Radio 0.237.0 (ACM14): an aircraft that dispenses by itself (any raider's) fires its salvo at the launch.
        if (RadioMod.Settings.samCountermeasures && target is Pawn) AirTargets.ShotAt?.Invoke(target);
        return missile;
    }

    /// <summary>Launches a missile from a launcher at a held raid on its way in: off the map, along the raid's bearing.</summary>
    public static PhobosSamMissile? LaunchAway(CompSamLauncher launcher, PhobosInboundRaid raid, float chance)
    {
        PhobosSamMissile? missile = Make(launcher, chance);
        if (missile == null) return null;
        missile.away = true;
        missile.raidHeldTick = raid.heldTick;
        missile.raidFireTick = raid.fireTick;
        missile.heading = Quaternion.AngleAxis(raid.bearing, Vector3.up) * Vector3.forward;
        return Spawn(missile, launcher);
    }

    /// <summary>Launches a missile off the map at something that is settled already (Radio 0.212.0): it only leaves.</summary>
    public static PhobosSamMissile? LaunchAway(CompSamLauncher launcher, float bearing)
    {
        PhobosSamMissile? missile = Make(launcher, 0f);
        if (missile == null) return null;
        missile.away = true;
        missile.heading = Quaternion.AngleAxis(bearing, Vector3.up) * Vector3.forward;
        return Spawn(missile, launcher);
    }

    private static PhobosSamMissile? Make(CompSamLauncher launcher, float chance)
    {
        CompProperties_SamLauncher props = launcher.Props;
        if (props.missileFlyingDef == null || !launcher.parent.Spawned) return null;
        if (ThingMaker.MakeThing(props.missileFlyingDef) is not PhobosSamMissile missile) return null;
        missile.at = launcher.parent.DrawPos;
        missile.launcher = launcher.parent;
        missile.chance = chance;
        missile.aircraftDamage = props.aircraftDamage;
        missile.raidersPerHit = props.raidersPerHit;
        missile.hitSound = props.hitSound;
        missile.seeker = props.seeker;
        missile.look = props.look;
        return missile;
    }

    private static PhobosSamMissile Spawn(PhobosSamMissile missile, CompSamLauncher launcher)
    {
        Map map = launcher.parent.Map;
        GenSpawn.Spawn(missile, launcher.parent.Position, map);
        launcher.Props.launchSound?.PlayOneShot(new TargetInfo(launcher.parent.Position, map));
        if (missile.look != null)
        {
            // Radio 0.426.0 (LK9): the kit lights it at the launcher, with its backblast, and carries its flame and trail.
            LaunchKit.Follow(map, missile, missile.look, launcher.parent as ThingWithComps);
            return missile;
        }
        FleckMaker.ThrowSmoke(missile.at, map, 1.5f);
        FleckMaker.ThrowLightningGlow(missile.at, map, 1.2f);
        return missile;
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        MissilesInFlight.Add(this);
        if (target != null) MapComponent_PhobosAirDefence.For(map).NoteEngaged(target);
        // The kit's trail is never saved: after a load it is taken up again, lit and part burnt, with no bursts (nothing is spawned here).
        if (respawningAfterLoad && look != null) LaunchKit.Follow(map, this, look, flown: System.Math.Max(1, age));
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        MissilesInFlight.Remove(this);
        base.DeSpawn(mode);
    }

    protected override void Tick()
    {
        base.Tick();
        if (!Spawned) return;
        Map map = Map;
        var rules = RadioRulesDef.Current;
        float step = Mathf.Max(0.1f, rules.samMissileCellsPerTick);
        age++;
        if (age > rules.samMissileMaxTicks)
        {
            Miss(map);
            return;
        }
        if (away)
        {
            at += heading * step;
            if (!at.ToIntVec3().InBounds(map))
            {
                LeftTheMap(map);
                return;
            }
        }
        else
        {
            if (target == null || !target.Spawned || target.Map != map)
            {
                Miss(map);
                return;
            }
            Vector3 to = target.DrawPos - at;
            to.y = 0f;
            if (to.magnitude <= step)
            {
                at = new Vector3(target.DrawPos.x, 0f, target.DrawPos.z);
                Arrive(map);
                return;
            }
            heading = to.normalized;
            at += heading * step;
            if (!at.ToIntVec3().InBounds(map))
            {
                Miss(map);
                return;
            }
        }
        IntVec3 cell = at.ToIntVec3();
        if (cell != Position) Position = cell;
        if (look == null && age % SmokeEveryTicks == 0 && at.ShouldSpawnMotesAt(map)) FleckMaker.ThrowSmoke(at - heading * 0.6f, map, 0.7f);
    }

    /// <summary>It reached its target over the map: the hit is rolled now.</summary>
    private void Arrive(Map map)
    {
        Thing hitThing = target!;
        MapComponent_PhobosAirDefence.For(map).NoteArrived(hitThing);
        bool aircraft = hitThing is Pawn;
        string kind = aircraft ? "aircraft" : "pod";
        if (Lured(hitThing, aircraft))
        {
            Burst(map, 1.5f, false);
            Destroy();
            return;
        }
        if (!Rand.Chance(chance))
        {
            if (Seen.Wants("radio.sam-miss", launcher, kind)) Seen.Note("radio.sam-miss", launcher, "at " + hitThing.LabelShort, kind);
            Burst(map, 1.5f, false);
            Destroy();
            return;
        }
        Burst(map, 3f, true);
        if (aircraft)
        {
            AirTargets.Hit?.Invoke(hitThing, aircraftDamage);
            // Radio 0.453.0: another side's battery hit one of the player's own; the crew knows it at once, warning receiver or none.
            if (hitThing.Faction == Faction.OfPlayer)
                Messages.Message("PhobosRadio_OwnAircraftHit".Translate(hitThing.LabelShort.Named("AIRCRAFT"), def.label.Named("MISSILE")).Resolve(),
                    new LookTargets(hitThing), MessageTypeDefOf.ThreatBig);
            if (Seen.Wants("radio.sam-hit", launcher, kind)) Seen.Note("radio.sam-hit", launcher, hitThing.LabelShort + ", " + aircraftDamage.ToString("0") + " damage", kind);
        }
        else
        {
            int downed = AirDefence.WreckFalling(hitThing);
            if (Seen.Wants("radio.sam-hit", launcher, kind)) Seen.Note("radio.sam-hit", launcher, hitThing.LabelShort + ", " + downed + " downed", kind);
        }
        Destroy();
    }

    /// <summary>
    /// Whether the aircraft's chaff or flares drew it off (Radio 0.237.0; ACM14): with the setting on, a missile that homes on heat or radar
    /// has one roll by D'thorga Framework's rule (<c>LureRule</c>) while the aircraft's salvo is in the air. A message says so; it bursts
    /// harmlessly beside the aircraft.
    /// </summary>
    private bool Lured(Thing aircraftThing, bool aircraft)
    {
        if (!aircraft || seeker == Phobos.Framework.Rules.SeekerKind.None || !RadioMod.Settings.samCountermeasures || AirTargets.Lure == null) return false;
        double lure = AirTargets.Lure(aircraftThing, seeker);
        if (lure <= 0.0 || !Rand.Chance((float)lure)) return false;
        Messages.Message((aircraftThing.Faction == Faction.OfPlayer ? "PhobosRadio_SamLuredOwn" : "PhobosRadio_SamLured").Translate(aircraftThing.LabelShort.Named("AIRCRAFT"), def.label.Named("MISSILE")).Resolve(),
            new LookTargets(aircraftThing), MessageTypeDefOf.NeutralEvent, false);
        if (Seen.Wants("radio.sam-lured", launcher, seeker.ToString())) Seen.Note("radio.sam-lured", launcher, "by " + aircraftThing.LabelShort, seeker.ToString());
        return true;
    }

    /// <summary>It left the map towards a raid on its way in: the hit is rolled now, and a hit thins the raid.</summary>
    private void LeftTheMap(Map map)
    {
        PhobosInboundRaid? raid = GameComponent_PhobosRadarWarnings.Current?.HeldAt(map, raidHeldTick, raidFireTick);
        if (raid != null && Find.TickManager.TicksGame < raid.fireTick) RadarWarning.ShotAtInbound(raid, Rand.Chance(chance), raidersPerHit, launcher);
        Destroy();
    }

    private void Miss(Map map)
    {
        MapComponent_PhobosAirDefence.For(map).NoteArrived(target);
        Burst(map, 1.5f, false);
        Destroy();
    }

    private void Burst(Map map, float size, bool hit)
    {
        if (!at.ToIntVec3().InBounds(map)) return;
        if (look is { burstSize: > 0f })
        {
            // Radio 0.430.0: the launch kit's burst, in full at a hit and at half for a miss or a lure, carried on by the missile's motion.
            LaunchKit.Burst(map, at, look, hit ? 1f : 0.5f, heading * RadioRulesDef.Current.samMissileCellsPerTick);
            if (hit) hitSound?.PlayOneShot(new TargetInfo(at.ToIntVec3(), map));
            return;
        }
        FleckMaker.ThrowLightningGlow(at, map, size);
        FleckMaker.ThrowSmoke(at, map, size);
        if (hit)
        {
            FleckMaker.Static(at, map, FleckDefOf.ExplosionFlash, size * 3f);
            hitSound?.PlayOneShot(new TargetInfo(at.ToIntVec3(), map));
        }
    }

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Vector2 size = def.graphicData?.drawSize ?? Vector2.one;
        var matrix = Matrix4x4.TRS(DrawPos, Quaternion.AngleAxis(heading.AngleFlat(), Vector3.up), new Vector3(size.x, 1f, size.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, Graphic.MatSingle, 0);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref at, "PhobosSam_At");
        Scribe_Values.Look(ref heading, "PhobosSam_Heading", Vector3.forward);
        Scribe_References.Look(ref target, "PhobosSam_Target");
        Scribe_References.Look(ref launcher, "PhobosSam_Launcher");
        Scribe_Values.Look(ref chance, "PhobosSam_Chance");
        Scribe_Values.Look(ref aircraftDamage, "PhobosSam_AircraftDamage");
        Scribe_Values.Look(ref raidersPerHit, "PhobosSam_RaidersPerHit");
        Scribe_Values.Look(ref away, "PhobosSam_Away");
        Scribe_Values.Look(ref raidHeldTick, "PhobosSam_RaidHeld", -1);
        Scribe_Values.Look(ref raidFireTick, "PhobosSam_RaidFire", -1);
        Scribe_Values.Look(ref age, "PhobosSam_Age");
        Scribe_Defs.Look(ref hitSound, "PhobosSam_HitSound");
        Scribe_Values.Look(ref seeker, "PhobosSam_Seeker", Phobos.Framework.Rules.SeekerKind.None);
        Scribe_Defs.Look(ref look, "PhobosSam_Look");
    }
}

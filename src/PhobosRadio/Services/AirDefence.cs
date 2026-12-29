using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How far a radar sees through the jammers round it (Radio 0.79.0, RD5), shared by search and fire-control radars (Radio 0.85.0).</summary>
public static class RadarJamming
{
    private static readonly List<Phobos.Framework.Emitters.Emitter> jammers = new();

    /// <summary>How much better than the reference radar one of this power and gain resists jamming, with how it hops between pulses (Radio 0.192.0, RU27).</summary>
    public static double Resistance(Thing radar, double peakWatts, double gainDbi) =>
        BurnThroughRule.PowerGainFactor(peakWatts, gainDbi, RadioRulesDef.Current.radarReferencePeakWatts, RadioRulesDef.Current.radarReferenceGainDbi)
        * RadarRule.SeesThroughFactor(RadioUpgrades.Figure(radar, RadioUpgrades.JamSpreadDb, 0f));

    /// <summary>What hopping would do, or does, to the jamming on a radar now, for the upgrades' window; null where it changes nothing or nothing jams it.</summary>
    public static string? HoppingNote(Thing radar, double throughMetres, UpgradeView without, UpgradeView with)
    {
        float before = without.Figure(RadioUpgrades.JamSpreadDb, 0f), after = with.Figure(RadioUpgrades.JamSpreadDb, 0f);
        if (before == after || double.IsPositiveInfinity(throughMetres)) return null;
        double bare = throughMetres / RadarRule.SeesThroughFactor(RadioUpgrades.Figure(radar, RadioUpgrades.JamSpreadDb, 0f));
        return "PhobosRadar_HoppingNote".Translate(AirDefence.Distance(bare * RadarRule.SeesThroughFactor(before)).Named("BEFORE"),
            AirDefence.Distance(bare * RadarRule.SeesThroughFactor(after)).Named("AFTER")).Resolve();
    }

    /// <summary>
    /// Of the hostile jammers within the rules' reach of this radar, the shortest burn-through range, in metres; infinite when none jams it.
    /// Cost: one pass over the map's jammers (a few); callers ask once a rare tick.
    /// </summary>
    public static double ThroughMetres(Thing radar, double resistance)
    {
        if (!radar.Spawned) return double.PositiveInfinity;
        var rules = RadioRulesDef.Current;
        double through = double.PositiveInfinity;
        jammers.Clear();
        RadarTargets.Jammers(radar.Map, jammers);
        Faction? own = radar.Faction;
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (Phobos.Framework.Emitters.Emitter field in jammers)
        {
            if (field.jamRadius <= 0f || field.source == radar) continue;
            if (field.faction != null && (field.faction == own || (own != null && !field.faction.HostileTo(own)))) continue;
            float dx = radar.DrawPos.x - field.centre.x, dz = radar.DrawPos.z - field.centre.z;
            double distance = Math.Sqrt(dx * dx + dz * dz);
            if (distance > rules.radarJamReachRadii * field.jamRadius) continue;
            through = Math.Min(through, BurnThroughRule.Range(distance, field.jamRadius, resistance) * metresPerCell);
        }
        return through;
    }
}

/// <summary>
/// What air defence fires at and what a hit does (Radio 0.85.0; docs/development/radar-and-air-defence.md, rows RD9 to RD11). The batteries
/// themselves are <see cref="MapComponent_PhobosAirDefence"/>'s.
/// </summary>
public static class AirDefence
{
    private static readonly List<Thing> aboard = new();
    private static readonly List<Func<Thing, Faction?>> fallingSources = new();
    private static Texture2D? holdFireIcon;

    /// <summary>The game's own hold-fire icon; the scope's if it is ever missing, never a red cross.</summary>
    public static Texture2D HoldFireIcon => holdFireIcon ??= ContentFinder<Texture2D>.Get("UI/Commands/HoldFire", false) ?? RadarSymbols.ScopeIcon;

    public static string Distance(double metres) => metres < 1000.0 ? metres.ToString("0") + " m" : (metres / 1000.0).ToString("0.#") + " km";

    public static bool AnyRoofOver(Thing thing)
    {
        foreach (IntVec3 cell in thing.OccupiedRect())
            if (thing.Map.roofGrid.Roofed(cell)) return true;
        return false;
    }

    /// <summary>
    /// A tie-in's way to name the faction a falling thing of another mod's carries (a salvager's dropship), where it holds no pawns the game's
    /// own way. Registered once at start-up; one that throws is dropped.
    /// </summary>
    public static void RegisterFalling(Func<Thing, Faction?> source)
    {
        if (!fallingSources.Contains(source)) fallingSources.Add(source);
    }

    /// <summary>The faction hostile to the player that a falling thing carries: the first hostile pawn's inside it, or a tie-in's answer.</summary>
    public static Faction? HostileAboard(Thing falling)
    {
        if (falling is IThingHolder holder)
        {
            aboard.Clear();
            ThingOwnerUtility.GetAllThingsRecursively(holder, aboard);
            foreach (Thing thing in aboard)
            {
                if (thing is Pawn { Faction: not null } pawn && pawn.Faction.HostileTo(Faction.OfPlayer))
                {
                    Faction found = pawn.Faction;
                    aboard.Clear();
                    return found;
                }
            }
            aboard.Clear();
        }
        for (int i = fallingSources.Count - 1; i >= 0; i--)
        {
            try
            {
                if (fallingSources[i](falling) is { } faction && faction.HostileTo(Faction.OfPlayer)) return faction;
            }
            catch (Exception error)
            {
                Log.Warning($"[PhobosRadio] A source of falling targets failed and is switched off: {error}");
                fallingSources.RemoveAt(i);
            }
        }
        return null;
    }

    /// <summary>
    /// Friend or foe (RD9): a battery fires at a hostile faction's thing once the radar has identified it, or the raid it came with; at once
    /// with the setting "Air defence fires at unidentified contacts" on. Never at anything not hostile.
    /// </summary>
    public static bool MayFireAt(Map map, Faction? faction, RadarIdentity identity)
    {
        if (faction == null || !faction.HostileTo(Faction.OfPlayer)) return false;
        if (identity == RadarIdentity.Hostile || RadioMod.Settings.airDefenceFiresAtUnidentified) return true;
        return GameComponent_PhobosRadarWarnings.Current?.IdentifiedFor(map, faction) == true;
    }

    /// <summary>
    /// A falling pod hit by a missile (the owner's card of 30 Nov 2026; the softer outcome of our parachute interception): it still comes
    /// down where it was going, and everyone inside lands downed [authored]. What it carries besides is not touched.
    /// </summary>
    public static int WreckFalling(Thing falling)
    {
        if (falling is not IThingHolder holder) return 0;
        aboard.Clear();
        ThingOwnerUtility.GetAllThingsRecursively(holder, aboard);
        int downed = 0;
        foreach (Thing thing in aboard)
        {
            if (thing is not Pawn pawn || pawn.Dead || pawn.Downed) continue;
            HealthUtility.DamageUntilDowned(pawn);
            downed++;
        }
        aboard.Clear();
        return downed;
    }

    /// <summary>
    /// A held raid on its way in, once every look of the warnings (250 ticks): the colony's batteries fire at it while it is inside their
    /// envelopes (the owner's card of 30 Nov 2026), with the setting "Air defence engages inbound raids on the world map" on.
    /// </summary>
    public static void EngageInbound(PhobosInboundRaid raid, int now)
    {
        if (!RadioMod.Settings.airDefenceEngagesInbound || raid.map == null) return;
        var defence = raid.map.GetComponent<MapComponent_PhobosAirDefence>();
        if (defence == null || !defence.AnyBattery) return;
        if (raid.faction == null || !raid.faction.HostileTo(Faction.OfPlayer)) return;
        if (!raid.identified && !RadioMod.Settings.airDefenceFiresAtUnidentified) return;
        defence.FireAtInbound(raid, now);
    }
}

/// <summary>
/// A colony's missile batteries (Radio 0.85.0; rows RD10 and RD11): its fire-control radars and launchers, and their firing.
/// <list type="bullet">
/// <item>Over the map: at hostile aircraft and falling pods the colony's search radars see (<see cref="MapComponent_PhobosRadar.OverMap"/>),
/// by systems that arm within the map's stand-in distance. A missile flies; the hit is rolled as it arrives.</item>
/// <item>On the world map: at a held drop or air raid while it is inside a system's envelope on its way in; each hit thins it
/// (<see cref="RadarWarning.ShotAtInbound"/>).</item>
/// </list>
/// <para>Cost: with no battery, two list counts a tick. With one, a look every <see cref="RadioRulesDef.samLookTicks"/> (15): first whether
/// any launcher is ready (a few), and only then the radar picture over the map (itself worked out at most every 30 ticks). The world-map
/// firing rides the warnings' own look, once every 250 ticks a held raid.</para>
/// </summary>
public class MapComponent_PhobosAirDefence : MapComponent
{
    private readonly List<CompFireControlRadar> controls = new();
    private readonly List<CompSamLauncher> launchers = new();
    private readonly HashSet<Thing> engaged = new();

    public MapComponent_PhobosAirDefence(Map map) : base(map) { }

    public static MapComponent_PhobosAirDefence For(Map map)
    {
        var defence = map.GetComponent<MapComponent_PhobosAirDefence>();
        if (defence == null)
        {
            defence = new MapComponent_PhobosAirDefence(map);
            map.components.Add(defence);
        }
        return defence;
    }

    public void Add(CompFireControlRadar control)
    {
        if (!controls.Contains(control)) controls.Add(control);
    }

    public void Remove(CompFireControlRadar control) => controls.Remove(control);

    public void Add(CompSamLauncher launcher)
    {
        if (!launchers.Contains(launcher)) launchers.Add(launcher);
    }

    public void Remove(CompSamLauncher launcher) => launchers.Remove(launcher);

    public bool AnyBattery => controls.Count > 0 && launchers.Count > 0;

    public IReadOnlyList<CompFireControlRadar> Controls => controls;

    public IReadOnlyList<CompSamLauncher> Launchers => launchers;

    /// <summary>A missile is on its way to this target, so no second is sent until it arrives (shoot, look, shoot).</summary>
    public void NoteEngaged(Thing target) => engaged.Add(target);

    public void NoteArrived(Thing? target)
    {
        if (target != null) engaged.Remove(target);
    }

    /// <summary>A launcher answers to a radar of its own system within reach, and of its own side (Radio 0.453.0: a town's batteries stand on
    /// maps the player's may also be on).</summary>
    public static bool Linked(CompFireControlRadar control, CompSamLauncher launcher) =>
        launcher.Props.system == control.Props.system && launcher.parent.Faction == control.parent.Faction
        && control.Reaches(launcher.parent.Position);

    /// <summary>Whether it is the player's: only the player's fire by the colony's radar picture, at raids on their way in and by mistake.</summary>
    static bool Ours(ThingComp comp) => comp.parent.Faction == Faction.OfPlayer;

    public IEnumerable<CompSamLauncher> LaunchersOf(CompFireControlRadar control)
    {
        foreach (CompSamLauncher launcher in launchers)
            if (Linked(control, launcher)) yield return launcher;
    }

    /// <summary>The fire-control radar a launcher answers to: one of its system within reach, a working one first.</summary>
    public CompFireControlRadar? ControlOf(CompSamLauncher launcher)
    {
        CompFireControlRadar? any = null;
        foreach (CompFireControlRadar control in controls)
        {
            if (!Linked(control, launcher)) continue;
            if (control.Working) return control;
            any ??= control;
        }
        return any;
    }

    /// <summary>The nearest fire-control radar of a launcher's own system and side, in reach or not; null with none on the map.</summary>
    public CompFireControlRadar? NearestOfItsKind(CompSamLauncher launcher)
    {
        CompFireControlRadar? nearest = null;
        foreach (CompFireControlRadar control in controls)
        {
            if (control.Props.system != launcher.Props.system || control.parent.Faction != launcher.parent.Faction) continue;
            if (nearest == null || launcher.parent.Position.DistanceToSquared(control.parent.Position) < launcher.parent.Position.DistanceToSquared(nearest.parent.Position))
                nearest = control;
        }
        return nearest;
    }

    /// <summary>A launch only the buried cables made possible, for the test list (Radio 0.551.0).</summary>
    private static void NoteCables(CompFireControlRadar control, CompSamLauncher launcher)
    {
        float cells = (launcher.parent.Position - control.parent.Position).LengthHorizontal;
        if (!control.ReachesWholeMap || cells <= control.LinkCells || !Seen.Wants("radio.launch-cables", launcher.parent)) return;
        Seen.Note("radio.launch-cables", launcher.parent, cells.ToString("0") + " cells from " + control.parent.LabelShort, null, new[]
        {
            new KeyValuePair<string, double>("cells", cells), new KeyValuePair<string, double>("beyond", cells - control.LinkCells),
        });
    }

    /// <summary>A battery that is free to fire at something this high, with a missile to fire, or null (Radio 0.212.0, FD22).</summary>
    public (CompFireControlRadar Control, CompSamLauncher Launcher)? ReadyFor(double heightMetres)
    {
        foreach (CompFireControlRadar control in controls)
        {
            if (!Ours(control) || !control.Working || control.HoldFire) continue;
            foreach (CompSamLauncher launcher in launchers)
                if (launcher.Working && launcher.Missiles > 0 && Linked(control, launcher) && heightMetres >= launcher.Props.minHeightMetres && heightMetres <= launcher.Props.maxHeightMetres) return (control, launcher);
        }
        return null;
    }

    /// <summary>It has taken a friend for an enemy: the missile leaves for somewhere off the map (Radio 0.212.0, FD22).</summary>
    public void FireByMistake(double heightMetres)
    {
        if (ReadyFor(heightMetres) is not { } battery) return;
        int now = Find.TickManager.TicksGame;
        float bearing = Rand.Range(0f, 360f);
        if (PhobosSamMissile.LaunchAway(battery.Launcher, bearing) == null) return;
        battery.Control.AimAt(bearing, now + battery.Launcher.Props.cycleTicks);
        battery.Launcher.Launched(now, bearing);
        Seen.Note("radio.own-battery-mistake", battery.Launcher.parent);
    }

    public override void MapComponentTick()
    {
        if (launchers.Count == 0 || controls.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if ((now + map.uniqueID) % Math.Max(1, RadioRulesDef.Current.samLookTicks) != 0) return;
        Look(now);
        LookForeign(now);
    }

    /// <summary>Whether a battery's camera sees this far from it what jamming hides from its radar (Radio 0.192.0, RU29).</summary>
    public bool CameraSees(IntVec3 at)
    {
        float metresPerCell = RadioMod.Settings.metresPerCell;
        foreach (CompFireControlRadar control in controls)
            if (Ours(control) && control.Working && control.CameraTracks((control.parent.Position - at).LengthHorizontal * metresPerCell)) return true;
        return false;
    }

    private bool AnyReadyOverMap(int now)
    {
        foreach (CompSamLauncher launcher in launchers)
            if (Ours(launcher) && launcher.FiresOverMap && launcher.Ready(now)) return true;
        return false;
    }

    private void Look(int now)
    {
        if (!AnyReadyOverMap(now)) return;
        var picture = MapComponent_PhobosRadar.For(map);
        List<RadarContact> seen = picture.OverMap();
        if (seen.Count == 0) return;
        var rules = RadioRulesDef.Current;
        double watch = picture.WatchSkill() != null ? rules.samWatchBonus : 0.0;
        engaged.RemoveWhere(t => !t.Spawned);
        foreach (RadarContact contact in seen)
        {
            if (contact.Key is not Thing target || !target.Spawned || target.Map != map || engaged.Contains(target)) continue;
            bool aircraft = contact.Kind == RadarContactKind.Aircraft;
            if (!aircraft && contact.Kind != RadarContactKind.Falling) continue;
            Faction? faction = aircraft ? contact.Faction : AirDefence.HostileAboard(target);
            if (!AirDefence.MayFireAt(map, faction, contact.Identity)) continue;
            TryLaunchAt(target, aircraft ? contact.HeightMetres : rules.samFallingMetres, aircraft, now, rules, watch);
        }
    }

    private bool TryLaunchAt(Thing target, double heightMetres, bool aircraft, int now, RadioRulesDef rules, double watch)
    {
        foreach (CompFireControlRadar control in controls)
            if (Ours(control) && TryLaunchFrom(control, target, heightMetres, aircraft, now, rules, watch) is not null) return true;
        return false;
    }

    /// <summary>One radar's try at a target: a missile from the nearest ready launcher of its battery whose envelope the target is in; the
    /// launcher, or null when this radar cannot.</summary>
    private CompSamLauncher? TryLaunchFrom(CompFireControlRadar control, Thing target, double heightMetres, bool aircraft, int now, RadioRulesDef rules, double watch)
    {
        float metresPerCell = RadioMod.Settings.metresPerCell;
        if (!control.Working || control.HoldFire || control.FreeChannels(now) == 0) return null;
        double away = (control.parent.Position - target.Position).LengthHorizontal * metresPerCell;
        if (!control.Tracks(away)) return null;
        CompSamLauncher? pick = null;
        float nearest = float.MaxValue;
        foreach (CompSamLauncher launcher in launchers)
        {
            if (!launcher.FiresOverMap || !launcher.Ready(now) || !Linked(control, launcher)) continue;
            float cells = (launcher.parent.Position - target.Position).LengthHorizontal;
            double ground = cells * metresPerCell;
            double slant = Math.Sqrt(ground * ground + heightMetres * heightMetres);
            CompProperties_SamLauncher p = launcher.Props;
            // Over a map the minimum range is not applied (the rules' simplification: the map stands for the last of the way in).
            if (!AirDefenceRule.InEnvelope(slant, heightMetres, 0.0, p.maxRangeMetres, p.minHeightMetres, p.maxHeightMetres)) continue;
            if (cells < nearest)
            {
                nearest = cells;
                pick = launcher;
            }
        }
        if (pick == null) return null;
        double chance = AirDefenceRule.HitChance(pick.Props.singleShotKill, aircraft ? rules.samAircraftTargetFactor : 1.0, 1.0, watch);
        if (PhobosSamMissile.LaunchAt(pick, target, (float)chance) == null) return null;
        int arrives = now + Mathf.CeilToInt(nearest / Mathf.Max(0.1f, rules.samMissileCellsPerTick)) + rules.samLookTicks;
        control.TryTakeChannel(now, arrives);
        control.AimAt((target.DrawPos - control.parent.DrawPos).AngleFlat(), arrives);
        pick.Launched(now, (target.DrawPos - pick.parent.DrawPos).AngleFlat());
        engaged.Add(target);
        NoteCables(control, pick);
        string kind = !Ours(control) ? "enemy" : aircraft ? "aircraft" : "pod";
        if (Seen.Wants("radio.sam-launch", pick.parent, kind))
            Seen.Note("radio.sam-launch", pick.parent, "at " + target.LabelShort + ", chance " + chance.ToString("0.00"), kind, new[] { new KeyValuePair<string, double>("chance", chance) });
        if (away > control.BurnThroughMetres && Seen.Wants("radio.camera-track", control.parent, "missile"))
            Seen.Note("radio.camera-track", control.parent, AirDefence.Distance(away) + " off, jammed past " + AirDefence.Distance(control.BurnThroughMetres), "missile");
        return pick;
    }

    private readonly List<MapRadarTarget> inAir = new();
    /// <summary>Which radar has told which aircraft's warning receiver it tracks it: [radar ID number, aircraft ID number]. Not saved: after a
    /// load a receiver tells it once more.</summary>
    private readonly HashSet<(int Radar, int Aircraft)> told = new();
    private readonly HashSet<(int Radar, int Aircraft)> trackedNow = new();

    /// <summary>
    /// Another faction's batteries on this map (Radio 0.453.0; RD14 on the map: a town's, put there as its map was made): each radar fires at the
    /// aircraft in the air over the map whose side is hostile to its own, through the jamming round it, as the player's fire. They know their
    /// enemies without asking, and no watch officer's skill is counted for them [agent's simplification].
    /// <para>Cost: nothing on a map with no other side's radar, or with none of the player's people or vehicles on it; otherwise one pass over
    /// what is in the air over the map each look (<see cref="RadioRulesDef.samLookTicks"/>), and a distance for each radar.</para>
    /// </summary>
    private void LookForeign(int now)
    {
        bool any = false;
        foreach (CompFireControlRadar control in controls)
            if (!Ours(control) && control.parent.Faction != null && control.Working) any = true;
        if (!any || map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer).Count == 0) return;
        inAir.Clear();
        RadarTargets.OverMap(map, inAir);
        trackedNow.Clear();
        if (inAir.Count > 0)
        {
            var rules = RadioRulesDef.Current;
            float metresPerCell = RadioMod.Settings.metresPerCell;
            engaged.RemoveWhere(t => !t.Spawned);
            foreach (MapRadarTarget target in inAir)
            {
                if (target.Kind != RadarContactKind.Aircraft || target.Faction is not { } theirs || !target.Thing.Spawned || target.Thing.Map != map) continue;
                foreach (CompFireControlRadar control in controls)
                {
                    if (Ours(control) || control.parent.Faction is not { } side || !control.Working || !theirs.HostileTo(side)) continue;
                    if (!control.Tracks((control.parent.Position - target.Thing.Position).LengthHorizontal * metresPerCell)) continue;
                    var pair = (control.parent.thingIDNumber, target.Thing.thingIDNumber);
                    trackedNow.Add(pair);
                    if (told.Add(pair)) TownBatteries.Tracked(target.Thing, control.parent);
                    if (engaged.Contains(target.Thing)) continue;
                    if (TryLaunchFrom(control, target.Thing, target.HeightMetres, true, now, rules, 0.0) is { } launcher)
                    {
                        TownBatteries.Launched(target.Thing, launcher.parent, launcher.Props.missileFlyingDef?.label ?? launcher.parent.def.label);
                        break;
                    }
                }
            }
        }
        // Out of a radar's track, a receiver tells of it again when it is tracked again.
        told.IntersectWith(trackedNow);
    }

    /// <summary>
    /// Fires one missile at a flight crossing the colony's air defence zone (Radio 0.483.0, AZ6): from the first working radar with a free channel whose launcher has the flight inside its
    /// envelope, off the map along its bearing. Returns the hit chance, for the zone to roll as the missile's own; null when no battery could fire.
    /// </summary>
    internal double? FireAtFlight(double groundMetres, double heightMetres, float bearing, int now)
    {
        var rules = RadioRulesDef.Current;
        double slant = Math.Sqrt(groundMetres * groundMetres + heightMetres * heightMetres);
        double watch = MapComponent_PhobosRadar.For(map).WatchSkill() != null ? rules.samWatchBonus : 0.0;
        foreach (CompFireControlRadar control in controls)
        {
            if (!Ours(control) || !control.Working || control.HoldFire || control.FreeChannels(now) == 0) continue;
            foreach (CompSamLauncher launcher in launchers)
            {
                if (!launcher.Ready(now) || !Linked(control, launcher)) continue;
                CompProperties_SamLauncher p = launcher.Props;
                if (!AirDefenceRule.InEnvelope(slant, heightMetres, p.minRangeMetres, p.maxRangeMetres, p.minHeightMetres, p.maxHeightMetres)) continue;
                if (PhobosSamMissile.LaunchAway(launcher, bearing) == null) return null;
                control.TryTakeChannel(now, now + p.cycleTicks);
                control.AimAt(bearing, now + p.cycleTicks);
                launcher.Launched(now, bearing);
                return AirDefenceRule.HitChance(p.singleShotKill, rules.samAircraftTargetFactor, 1.0, watch);
            }
        }
        return null;
    }

    /// <summary>
    /// Fires at a held raid on its way in: every fire-control radar with a free channel sends one missile from a ready launcher of its
    /// system whose envelope the raid is inside now, and that channel is busy for the launcher's cycle (fire, watch it arrive, fire again).
    /// </summary>
    internal void FireAtInbound(PhobosInboundRaid raid, int now)
    {
        var rules = RadioRulesDef.Current;
        double height = raid.air ? rules.radarAirRaidMetres : rules.radarDropCarrierMetres;
        double ground = raid.MetresOut;
        double slant = Math.Sqrt(ground * ground + height * height);
        double watch = MapComponent_PhobosRadar.For(map).WatchSkill() != null ? rules.samWatchBonus : 0.0;
        foreach (CompFireControlRadar control in controls)
        {
            if (!Ours(control) || !control.Working || control.HoldFire) continue;
            while (control.FreeChannels(now) > 0)
            {
                CompSamLauncher? pick = null;
                foreach (CompSamLauncher launcher in launchers)
                {
                    if (!launcher.Ready(now) || !Linked(control, launcher)) continue;
                    CompProperties_SamLauncher p = launcher.Props;
                    if (!AirDefenceRule.InEnvelope(slant, height, p.minRangeMetres, p.maxRangeMetres, p.minHeightMetres, p.maxHeightMetres)) continue;
                    pick = launcher;
                    break;
                }
                if (pick == null) break;
                double chance = AirDefenceRule.HitChance(pick.Props.singleShotKill, raid.air ? rules.samAirRaidTargetFactor : 1.0, 1.0, watch);
                if (PhobosSamMissile.LaunchAway(pick, raid, (float)chance) == null) return;
                control.TryTakeChannel(now, now + pick.Props.cycleTicks);
                control.AimAt(raid.bearing, now + pick.Props.cycleTicks);
                pick.Launched(now, raid.bearing);
                NoteCables(control, pick);
                string kind = raid.air ? "air" : "drop";
                if (Seen.Wants("radio.sam-launch-inbound", pick.parent, kind))
                    Seen.Note("radio.sam-launch-inbound", pick.parent, AirDefence.Distance(ground) + " out, chance " + chance.ToString("0.00"), kind);
            }
        }
    }
}

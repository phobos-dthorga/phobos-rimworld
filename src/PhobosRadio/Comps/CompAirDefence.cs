using Phobos.Framework.Buildings;
using System;
using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Emitters;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A battery's fire-control radar (Radio 0.85.0; docs/development/radar-and-air-defence.md, rows RD10 and RD11; the owner's card of
/// 30 Nov 2026: "primitive versions handling a single threat but with upgrades, come more benefits"). It guides the missiles of the
/// launchers of its own system within its link range, at as many targets at once as it has channels: one as built, more with upgrades.
/// A search radar finds the targets; this one only tracks what it is handed. XML first, so another modder adds a system with Defs.
/// </summary>
public class CompProperties_FireControlRadar : CompProperties
{
    /// <summary>The system it belongs to; it serves launchers naming the same one.</summary>
    public string system = "";
    /// <summary>Targets it guides missiles at at once, before upgrades.</summary>
    public int channels = 1;
    /// <summary>How far a launcher may stand from it, in cells [authored: the cable run of a battery].</summary>
    public float linkCells = 25f;
    /// <summary>Its peak power and antenna gain, for how well it sees through jamming (RD5's burn-through).</summary>
    public float peakPowerWatts = 10000f;
    public float antennaGainDbi = 30f;
    /// <summary>The frequency it works on, in MHz (Radio 0.572.0), for who listens for it; left at 0, it is taken as sending on every band.</summary>
    public float megahertz;
    public string bandLabel = "";
    IReadOnlyList<FloatRange>? mhz;
    /// <summary>Its frequency as the emitter list wants it.</summary>
    internal IReadOnlyList<FloatRange>? Mhz => mhz ??= RadarEmitters.At(megahertz);
    /// <summary>The dish or array, drawn over it: turned to its target while it tracks one, scanning slowly otherwise.</summary>
    public string? dishTexPath;
    public Vector2 dishDrawSize = new(2f, 2f);
    public Vector3 dishOffset = Vector3.zero;
    /// <summary>How fast it scans with nothing to track, in turns a real minute at every game speed (authored, for looks).</summary>
    public float scanTurnsPerMinute = 10f;
    /// <summary>How far a camera beside it tracks in clear weather, in metres (Radio 0.192.0, RU29): authored, half of its own missiles' reach.</summary>
    public float cameraMetres = 3400f;
    /// <summary>The camera's turning head, drawn with that upgrade and facing north as drawn; its stand is the upgrade's look.</summary>
    public string? cameraTexPath;
    public Vector2 cameraDrawSize = new(0.75f, 0.75f);
    public Vector3 cameraOffset = Vector3.zero;

    public CompProperties_FireControlRadar() => compClass = typeof(CompFireControlRadar);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (system.NullOrEmpty()) yield return $"{parentDef.defName}: CompProperties_FireControlRadar needs a system";
        if (channels < 1) yield return $"{parentDef.defName}: CompProperties_FireControlRadar needs at least one channel";
        if (megahertz < 0f) yield return $"{parentDef.defName}: CompProperties_FireControlRadar needs megahertz of 0 or more";
    }
}

/// <summary>
/// <para>Cost: a roof look and a pass over the map's jammers once a rare tick; the dish is one mesh a frame while on screen. The firing
/// itself is <see cref="MapComponent_PhobosAirDefence"/>'s.</para>
/// </summary>
public class CompFireControlRadar : ThingComp, IPhobosUpgradePicture, IPhobosUpgradeNote, IPhobosSendingBuilding
{
    /// <summary>The upgrades' figure: how many targets it guides at once.</summary>
    public const string ChannelsFigure = "fireChannels";

    private CompPowerTrader? power;
    private CompFlickable? flick;
    private bool roofed;
    private bool holdFire;
    private double burnThroughMetres = double.PositiveInfinity;
    private List<int> busyUntil = new();
    private float aimAngle;
    private int aimUntilTick = -1;
    private Material? dishMat;
    private Material? cameraMat;
    private bool clearForCamera;
    private readonly TurningPart turning = new();
    private readonly TurningPart cameraTurning = new();

    /// <summary>Not saved: read from the fitted upgrades as it spawns, so also after a load (<see cref="Look"/>).</summary>
    private bool wholeMap;

    /// <summary>Weather that costs a gunner more of their aim than this leaves (fog, mostly) hides a target from a camera too [authored].</summary>
    private const float ClearWeatherAccuracy = 0.95f;

    /// <summary>How fast a dish or a launcher's rails swing to a target, in degrees a tick (authored, for looks: the shot does not wait for them).</summary>
    internal const float AimDegreesPerTick = 3f;

    public CompProperties_FireControlRadar Props => (CompProperties_FireControlRadar)props;

    public bool Roofed => roofed;

    public bool HoldFire => holdFire;

    public bool Working => Transmitting && !roofed;

    /// <summary>It sends (Radio 0.572.0): powered and standing, tracking or only scanning, holding fire or not; a roof blinds it, it does not silence it.</summary>
    public bool Transmitting => parent.Spawned && (power == null || power.PowerOn) && (flick == null || flick.SwitchIsOn) && !parent.IsBrokenDown();

    Emitter IPhobosSendingBuilding.AsEmitter() => RadarEmitters.Of(parent, Props.Mhz, Props.peakPowerWatts, Props.antennaGainDbi, Transmitting);

    /// <summary>How far its launchers and guns may stand from it without buried cables, in cells.</summary>
    public float LinkCells => Props.linkCells;

    /// <summary>Whether cables buried to its launchers and guns let them stand anywhere on its map (Radio 0.551.0, RD37). Kept, since every look of a
    /// battery asks it: read again when an upgrade is fitted or taken off, and once a rare tick.</summary>
    public bool ReachesWholeMap => wholeMap;

    /// <summary>Whether it serves a launcher or gun standing here, on its own map.</summary>
    public bool Reaches(IntVec3 cell) => wholeMap || cell.InHorDistOf(parent.Position, Props.linkCells);

    /// <summary>How far it tracks through the jammers round it, in metres; infinite when none jams it.</summary>
    public double BurnThroughMetres => burnThroughMetres;

    public bool HasCamera => RadioUpgrades.Figure(parent, RadioUpgrades.OpticalTracker, 0f) >= 1f;

    /// <summary>Whether its camera follows something this far off: clear weather, day or night, and no jamming touches it (Radio 0.192.0, RU29).</summary>
    public bool CameraTracks(double metres) => clearForCamera && metres <= Props.cameraMetres && HasCamera;

    /// <summary>Whether it can hold a track on something this far off: through the jamming round it, or by its camera.</summary>
    public bool Tracks(double metres) => metres <= burnThroughMetres || CameraTracks(metres);

    public int Channels => Math.Max(1, Mathf.RoundToInt(RadioUpgrades.Figure(parent, ChannelsFigure, Props.channels)));

    public int FreeChannels(int now)
    {
        int channels = Channels;
        int busy = 0;
        for (int i = 0; i < busyUntil.Count && i < channels; i++)
            if (busyUntil[i] > now) busy++;
        return channels - busy;
    }

    /// <summary>Takes one channel until a tick; false when all are busy.</summary>
    public bool TryTakeChannel(int now, int untilTick)
    {
        int channels = Channels;
        while (busyUntil.Count < channels) busyUntil.Add(0);
        for (int i = 0; i < channels; i++)
        {
            if (busyUntil[i] > now) continue;
            busyUntil[i] = untilTick;
            return true;
        }
        return false;
    }

    /// <summary>Turns the dish to a bearing (degrees clockwise from north) until a tick.</summary>
    public void AimAt(float angle, int untilTick)
    {
        aimAngle = angle;
        aimUntilTick = untilTick;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        flick = parent.GetComp<CompFlickable>();
        Look();
        MapComponent_PhobosAirDefence.For(parent.Map).Add(this);
        SendingBuildings.Join(parent, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapComponent_PhobosAirDefence.For(map).Remove(this);
        SendingBuildings.Leave(this, map);
    }

    /// <summary>Destroyed on a town's map, a town's site's own radar takes its missiles off the world map (Radio 0.453.0).</summary>
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode is DestroyMode.KillFinalize or DestroyMode.KillFinalizeLeavingsOnly or DestroyMode.Deconstruct) Services.TownBatteries.Destroyed(parent, previousMap);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Look();
    }

    private void Look()
    {
        if (!parent.Spawned) return;
        roofed = AirDefence.AnyRoofOver(parent);
        wholeMap = RadioUpgrades.Figure(parent, RadioUpgrades.LaunchCables, 0f) >= 1f;
        burnThroughMetres = RadarJamming.ThroughMetres(parent, RadarJamming.Resistance(parent, Props.peakPowerWatts, Props.antennaGainDbi));
        WeatherManager weather = parent.Map.weatherManager;
        clearForCamera = weather.RainRate <= 0.01f && weather.SnowRate <= 0.01f && weather.CurWeatherAccuracyMultiplier >= ClearWeatherAccuracy;
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        RadioUpgrades.Notice(parent, signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) Look();
        SendingBuildings.Changed(parent);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref holdFire, "PhobosAirDefence_HoldFire");
        Scribe_Collections.Look(ref busyUntil, "PhobosAirDefence_BusyUntil", LookMode.Value);
        Scribe_Values.Look(ref aimAngle, "PhobosAirDefence_Aim");
        Scribe_Values.Look(ref aimUntilTick, "PhobosAirDefence_AimUntil", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) busyUntil ??= new List<int>();
    }

    public override void PostDraw()
    {
        base.PostDraw();
        UpgradeView view = UpgradeView.Now(parent);
        float startsAt = parent.thingIDNumber * 37f;
        bool aiming = Working && Find.TickManager.TicksGame <= aimUntilTick;
        if (ShowsDish(view))
        {
            dishMat ??= MaterialPool.MatFrom(Props.dishTexPath, ShaderDatabase.Cutout);
            DrawTurned(dishMat, Props.dishOffset, Props.dishDrawSize, !Working ? turning.Rest(startsAt) : aiming ? turning.Follow(parent, aimAngle, AimDegreesPerTick)
                : turning.Spin(parent, startsAt, Props.scanTurnsPerMinute));
        }
        if (!ShowsCamera(view)) return;
        cameraMat ??= MaterialPool.MatFrom(Props.cameraTexPath, ShaderDatabase.Cutout);
        // With nothing to follow it looks where it last did.
        float turned = cameraTurning.Follow(parent, aimAngle, AimDegreesPerTick);
        DrawTurned(cameraMat, Props.cameraOffset, Props.cameraDrawSize, turned);
        // Test row 1392: the camera drawn on the bearing of what is shot at, once it has swung there.
        if (aiming && Mathf.Abs(Mathf.DeltaAngle(turned, aimAngle)) < 3f && Seen.Wants("radio.camera-on-target", parent))
            Seen.Note("radio.camera-on-target", parent, null, null, new[] { new KeyValuePair<string, double>("cameraDegrees", Mathf.Repeat(turned, 360f)), new KeyValuePair<string, double>("targetDegrees", Mathf.Repeat(aimAngle, 360f)) });
    }

    /// <summary>A piece at its place on the picture, turned with the building (Radio 0.507.1); its angle is its own aim, never the building's.</summary>
    private void DrawTurned(Material mat, Vector3 offset, Vector2 size, float angle)
    {
        Vector3 pos = parent.DrawPos + BuildingFacing.Place(parent, offset);
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(size.x, 1f, size.y)), mat, 0);
    }

    /// <summary>The turning dish, but for a flat array, which turns nothing (Radio 0.192.0).</summary>
    private bool ShowsDish(UpgradeView view) => !Props.dishTexPath.NullOrEmpty() && view.Figure(RadioUpgrades.PhasedArray, 0f) < 1f;

    private bool ShowsCamera(UpgradeView view) => !Props.cameraTexPath.NullOrEmpty() && view.Figure(RadioUpgrades.OpticalTracker, 0f) >= 1f;

    /// <summary>The dish and the camera for the upgrades' window, facing north (Radio 0.192.0).</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (ShowsDish(view))
        {
            dishMat ??= MaterialPool.MatFrom(Props.dishTexPath, ShaderDatabase.Cutout);
            pieces.Add(new UpgradePiece(dishMat.mainTexture, new Vector2(Props.dishOffset.x, Props.dishOffset.z), Props.dishDrawSize, 0f, Color.white));
        }
        if (ShowsCamera(view))
        {
            cameraMat ??= MaterialPool.MatFrom(Props.cameraTexPath, ShaderDatabase.Cutout);
            pieces.Add(new UpgradePiece(cameraMat.mainTexture, new Vector2(Props.cameraOffset.x, Props.cameraOffset.z), Props.cameraDrawSize, 0f, Color.white));
        }
        return false;
    }

    /// <summary>How far it would track through the jamming on it now by hopping, and how far a camera here would see (Radio 0.192.0).</summary>
    public string? UpgradeNote(PhobosBuildingUpgradeDef def, UpgradeView without, UpgradeView with) =>
        without.Figure(RadioUpgrades.LaunchCables, 0f) != with.Figure(RadioUpgrades.LaunchCables, 0f) ? CablesNote() :
        without.Figure(RadioUpgrades.OpticalTracker, 0f) != with.Figure(RadioUpgrades.OpticalTracker, 0f)
            ? "PhobosAirDefence_CameraNote".Translate(AirDefence.Distance(Props.cameraMetres).Named("RANGE")).Resolve()
            : RadarJamming.HoppingNote(parent, burnThroughMetres, without, with);

    /// <summary>How many launchers of its kind stand on this map, and how many of them its ring reaches without cables.</summary>
    private string? CablesNote()
    {
        if (!parent.Spawned) return null;
        int all = 0, near = 0;
        foreach (CompSamLauncher launcher in MapComponent_PhobosAirDefence.For(parent.Map).Launchers)
        {
            if (launcher.Props.system != Props.system || launcher.parent.Faction != parent.Faction) continue;
            all++;
            if (launcher.parent.Position.InHorDistOf(parent.Position, Props.linkCells)) near++;
        }
        return "PhobosAirDefence_CablesNote".Translate(near.Named("NEAR"), all.Named("ALL")).Resolve();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (!parent.Spawned) return;
        if (!wholeMap && Props.linkCells < GenRadial.MaxRadialPatternRadius) GenDraw.DrawRadiusRing(parent.Position, Props.linkCells);
        foreach (CompSamLauncher launcher in MapComponent_PhobosAirDefence.For(parent.Map).LaunchersOf(this))
            GenDraw.DrawLineBetween(parent.TrueCenter(), launcher.parent.TrueCenter(), SimpleColor.Green);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        if (roofed) return "PhobosAirDefence_Roofed".Translate();
        if (!Working) return "PhobosAirDefence_Off".Translate();
        var defence = MapComponent_PhobosAirDefence.For(parent.Map);
        int launchers = 0, missiles = 0;
        foreach (CompSamLauncher launcher in defence.LaunchersOf(this))
        {
            launchers++;
            missiles += launcher.Missiles;
        }
        int channels = Channels;
        string text = "PhobosAirDefence_ControlInspect".Translate(Props.bandLabel.Named("BAND"),
            FreeChannels(Find.TickManager.TicksGame).Named("FREE"), channels.Named("CHANNELS"), launchers.Named("LAUNCHERS"), missiles.Named("MISSILES"));
        if (launchers == 0) text += "\n" + (wholeMap
            ? "PhobosAirDefence_ControlNoLauncherOnMap".Translate(LauncherName.Named("LAUNCHER"))
            : "PhobosAirDefence_ControlNoLauncher".Translate(LauncherName.Named("LAUNCHER"), Props.linkCells.ToString("0").Named("CELLS")));
        else if (MapComponent_PhobosRadar.For(parent.Map) is { WorkingRadarCount: 0, Passive.Count: 0 }) text += "\n" + "PhobosAirDefence_NoSearchRadar".Translate();
        if (wholeMap) text += "\n" + "PhobosAirDefence_ControlCables".Translate();
        int guns = RadarGuns.GunsWithin(this);
        if (guns > 0) text += "\n" + "PhobosAirDefence_ControlGuns".Translate(guns.Named("GUNS"));
        if (holdFire) text += "\n" + "PhobosAirDefence_HoldingFire".Translate();
        if (!double.IsPositiveInfinity(burnThroughMetres))
            text += "\n" + "PhobosAirDefence_Jammed".Translate(AirDefence.Distance(burnThroughMetres).Named("RANGE"));
        if (HasCamera)
            text += "\n" + (clearForCamera ? "PhobosAirDefence_CameraClear".Translate(AirDefence.Distance(Props.cameraMetres).Named("RANGE"))
                : "PhobosAirDefence_CameraBlind".Translate());
        return text;
    }

    private string LauncherName => BatteryKinds.Launchers(Props.system) is { Count: > 0 } kinds ? kinds[0].label : parent.def.label;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Phobos.Framework.Guide.Command_PhobosGuidedToggle(parent.def)
        {
            defaultLabel = "PhobosAirDefence_HoldFire".Translate(),
            defaultDesc = "PhobosAirDefence_HoldFireDesc".Translate(),
            icon = AirDefence.HoldFireIcon,
            isActive = () => holdFire,
            toggleAction = () => holdFire = !holdFire,
        };
    }
}

/// <summary>
/// A missile launcher (Radio 0.85.0; rows RD10 and RD11; the owner's cards of 30 Nov 2026: three systems with real envelopes, missiles as
/// items, a missile you can see fly). Its envelope is a least and greatest range and a lowest and highest height
/// (<see cref="Physics.AirDefenceRule.InEnvelope"/>), each with its source in the record. Its missiles are items hauled to it as fuel is
/// (the game's own refuelling, one missile a unit), one spent a shot. It fires only when a fire-control radar of its system within reach
/// has a free channel. XML first.
/// </summary>
public class CompProperties_SamLauncher : CompProperties
{
    public string system = "";
    public float minRangeMetres = 400f;
    public float maxRangeMetres = 6800f;
    public float minHeightMetres;
    public float maxHeightMetres = 3000f;
    /// <summary>One missile's chance to kill, before the target's own factor, jamming and the watch.</summary>
    public float singleShotKill = 0.5f;
    /// <summary>The raiders one hit accounts for when it thins a raid still on its way in [authored, by warhead].</summary>
    public float raidersPerHit = 1f;
    /// <summary>On the world map, how long one channel takes over a shot before the next: fire, watch it arrive, fire again [authored].</summary>
    public int cycleTicks = 500;
    /// <summary>The least time between two launches from this launcher, in ticks [authored].</summary>
    public int reloadTicks = 120;
    /// <summary>The damage a hit does to an aircraft over the map, through its parts [authored].</summary>
    public float aircraftDamage = 120f;
    /// <summary>The missile in flight: a thing of class <see cref="PhobosSamMissile"/>.</summary>
    public ThingDef? missileFlyingDef;
    /// <summary>What its missile homes on (Radio 0.237.0; ACM10 and ACM14 in docs/development/aircraft-countermeasures.md): flares lure a heat
    /// seeker (and confuse a tracker that follows the missile's own flare), chaff a radar-guided one; nothing lures one marked None.</summary>
    public Phobos.Framework.Rules.SeekerKind seeker = Phobos.Framework.Rules.SeekerKind.None;
    public SoundDef? launchSound;
    public SoundDef? hitSound;
    /// <summary>
    /// How its missile's launch and flight look, by the launch kit (Radio 0.426.0; docs/development/launch-kit.md, LK9; the owner's card of 13 Dec
    /// 2026: "A moving play"): a hot launch at the launcher, then the flame and trail carried behind the missile. None: the old plain puffs.
    /// </summary>
    public Phobos.Framework.Launch.PhobosLaunchLookDef? look;
    /// <summary>The rails, drawn over the base and trained to the target's bearing.</summary>
    public string? railsTexPath;
    public Vector2 railsDrawSize = new(2f, 2f);
    public Vector3 railsOffset = Vector3.zero;
    /// <summary>Where each loaded missile is drawn on the rails, from the rails' centre with the rails pointing north; one a missile loaded.</summary>
    public List<Vector3> missileOffsets = new();
    public Vector2 missileDrawSize = new(1f, 1f);
    /// <summary>A ready rack's places (Radio 0.192.0, RU31), from the launcher's centre: each shows a missile while it holds any, at this angle clockwise from
    /// north, and stands for this many. The rack itself is the upgrade's look.</summary>
    public List<Vector3> rackOffsets = new();
    public float rackAngle;
    public Vector2 rackMissileDrawSize = new(1f, 1f);
    public int rackMissilesAPlace = 2;

    public CompProperties_SamLauncher() => compClass = typeof(CompSamLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (system.NullOrEmpty()) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs a system";
        if (maxRangeMetres <= minRangeMetres) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs maxRangeMetres above minRangeMetres";
        if (maxHeightMetres <= minHeightMetres) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs maxHeightMetres above minHeightMetres";
        if (missileFlyingDef == null) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs a missileFlyingDef";
        if (look is { start: Phobos.Framework.Launch.LaunchStart.Cold })
            yield return $"{parentDef.defName}: a missile in flight lights at once, so its look must be a hot launch, not {look.defName}";
        if (parentDef.GetCompProperties<CompProperties_Refuelable>() == null)
            yield return $"{parentDef.defName}: a missile launcher needs CompProperties_Refuelable to hold its missiles";
    }
}

/// <summary>
/// <para>Cost: a roof look once a rare tick; the rails and its loaded missiles are a few meshes a frame while on screen.</para>
/// </summary>
public class CompSamLauncher : ThingComp, IPhobosUpgradePicture
{
    private CompPowerTrader? power;
    private CompFlickable? flick;
    private CompRefuelable? missiles;
    private bool roofed;
    private int nextLaunchTick;
    private float aimAngle;
    private Material? railsMat;
    private readonly TurningPart turning = new();
    private Material? missileMat;

    public CompProperties_SamLauncher Props => (CompProperties_SamLauncher)props;

    public bool Roofed => roofed;

    public bool Working => parent.Spawned && (power == null || power.PowerOn) && (flick == null || flick.SwitchIsOn) && !roofed && !parent.IsBrokenDown();

    /// <summary>Missiles on its rails now.</summary>
    public int Missiles => missiles == null ? 0 : Mathf.FloorToInt(missiles.Fuel + 0.01f);

    /// <summary>Missiles kept beside the rails (Radio 0.192.0, RU31).</summary>
    public bool HasRack => RadioUpgrades.Figure(parent, RadioUpgrades.ReadyRack, 0f) >= 1f;

    public bool Ready(int now) => Working && Missiles > 0 && now >= nextLaunchTick;

    /// <summary>Whether it may fire over the colony's own map: only a system that arms within the map's stand-in distance (the rules').</summary>
    public bool FiresOverMap => Props.minRangeMetres <= RadioRulesDef.Current.samMapMinimumRangeMetres;

    /// <summary>Spends one missile and trains the rails; the caller has checked <see cref="Ready"/>.</summary>
    public void Launched(int now, float angle)
    {
        missiles?.ConsumeFuel(1f);
        bool racked = HasRack;
        nextLaunchTick = now + (racked ? Props.reloadTicks / 2 : Props.reloadTicks);
        aimAngle = angle;
        if (racked && Missiles >= Props.missileOffsets.Count && Seen.Wants("radio.rack-reload", parent, parent.def.defName))
            Seen.Note("radio.rack-reload", parent, Missiles + " left", parent.def.defName);
    }

    /// <summary>
    /// With a ready rack it holds as many missiles again: this launcher alone is given its own copy of the refuelling figures, so the game's hauling, gauge and
    /// texts all follow. Taken off, what the rails cannot hold is put down beside it.
    /// </summary>
    private void FitRack()
    {
        if (missiles == null || parent.def.GetCompProperties<CompProperties_Refuelable>() is not { } own) return;
        if (HasRack)
        {
            if (missiles.props != own) return;
            CompProperties_Refuelable doubled = Gen.MemberwiseClone(own);
            doubled.fuelCapacity = own.fuelCapacity * 2f;
            missiles.props = doubled;
            return;
        }
        missiles.props = own;
        int over = Missiles - Mathf.RoundToInt(own.fuelCapacity);
        if (over <= 0 || !parent.Spawned || own.fuelFilter.AnyAllowedDef is not { } missile) return;
        missiles.ConsumeFuel(over);
        BuildingWorks.PutDown(new Dictionary<ThingDef, int> { [missile] = over }, parent.Position, parent.Map);
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) FitRack();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        flick = parent.GetComp<CompFlickable>();
        missiles = parent.GetComp<CompRefuelable>();
        FitRack();
        roofed = AirDefence.AnyRoofOver(parent);
        MapComponent_PhobosAirDefence.For(parent.Map).Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapComponent_PhobosAirDefence.For(map).Remove(this);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (parent.Spawned) roofed = AirDefence.AnyRoofOver(parent);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref nextLaunchTick, "PhobosAirDefence_NextLaunch");
        Scribe_Values.Look(ref aimAngle, "PhobosAirDefence_Aim");
    }

    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.railsTexPath.NullOrEmpty()) return;
        railsMat ??= MaterialPool.MatFrom(Props.railsTexPath, ShaderDatabase.Cutout);
        Quaternion turn = Quaternion.AngleAxis(turning.Follow(parent, aimAngle, CompFireControlRadar.AimDegreesPerTick), Vector3.up);
        // Places on the picture turn with the building (Radio 0.507.1); the rails' aim is their own.
        float facing = BuildingFacing.Angle(parent);
        Vector3 pos = parent.DrawPos + BuildingFacing.Place(Props.railsOffset, facing);
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, turn, new Vector3(Props.railsDrawSize.x, 1f, Props.railsDrawSize.y)), railsMat, 0);
        int held = Missiles;
        if (held == 0 || Props.missileFlyingDef?.graphicData?.texPath is not { } missileTex) return;
        missileMat ??= MaterialPool.MatFrom(missileTex, ShaderDatabase.Cutout);
        int loaded = AirDefenceRule.OnRails(held, Props.missileOffsets.Count);
        int racked = AirDefenceRule.FilledRackPlaces(held, Props.missileOffsets.Count, Props.rackOffsets.Count, Props.rackMissilesAPlace);
        for (int i = 0; i < racked; i++)
        {
            // On the rack, which is in the map's own mesh just over the launcher, and under the rails.
            Vector3 place = parent.DrawPos + BuildingFacing.Place(Props.rackOffsets[i], facing);
            place.y = parent.DrawPos.y + 0.05f;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(place, Quaternion.AngleAxis(Props.rackAngle + facing, Vector3.up),
                new Vector3(Props.rackMissileDrawSize.x, 1f, Props.rackMissileDrawSize.y)), missileMat, 0);
        }
        var size = new Vector3(Props.missileDrawSize.x, 1f, Props.missileDrawSize.y);
        for (int i = 0; i < loaded; i++)
        {
            Vector3 at = pos + turn * Props.missileOffsets[i];
            at.y = pos.y + 0.01f;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, turn, size), missileMat, 0);
        }
    }

    /// <summary>The rails and what is on them for the upgrades' window, facing north (Radio 0.192.0). The rack is a look; what it holds is stock, not shown.</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Props.railsTexPath.NullOrEmpty()) return false;
        railsMat ??= MaterialPool.MatFrom(Props.railsTexPath, ShaderDatabase.Cutout);
        pieces.Add(new UpgradePiece(railsMat.mainTexture, new Vector2(Props.railsOffset.x, Props.railsOffset.z), Props.railsDrawSize, 0f, Color.white));
        int loaded = AirDefenceRule.OnRails(Missiles, Props.missileOffsets.Count);
        if (loaded == 0 || Props.missileFlyingDef?.graphicData?.texPath is not { } missileTex) return false;
        missileMat ??= MaterialPool.MatFrom(missileTex, ShaderDatabase.Cutout);
        for (int i = 0; i < loaded; i++)
        {
            Vector3 at = Props.railsOffset + Props.missileOffsets[i];
            pieces.Add(new UpgradePiece(missileMat.mainTexture, new Vector2(at.x, at.z), Props.missileDrawSize, 0f, Color.white));
        }
        return false;
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        if (roofed) return "PhobosAirDefence_Roofed".Translate();
        string text = "PhobosAirDefence_LauncherInspect".Translate(AirDefence.Distance(Props.minRangeMetres).Named("MIN"),
            AirDefence.Distance(Props.maxRangeMetres).Named("MAX"), AirDefence.Distance(Props.minHeightMetres).Named("LOW"),
            AirDefence.Distance(Props.maxHeightMetres).Named("HIGH"));
        if (!FiresOverMap) text += "\n" + "PhobosAirDefence_LauncherNotOverMap".Translate();
        CompFireControlRadar? control = MapComponent_PhobosAirDefence.For(parent.Map).ControlOf(this);
        text += "\n" + (control == null ? Unguided()
            : (control.Working ? "PhobosAirDefence_LauncherLinked" : "PhobosAirDefence_LauncherControlOff").Translate(control.parent.LabelShort.Named("RADAR")).Resolve());
        return text;
    }

    /// <summary>Why no radar guides it, and what to build or move (Radio 0.551.0, RD37): the radar by the name the build menu gives it. For its inspect
    /// line and the alert.</summary>
    public string Unguided()
    {
        if (MapComponent_PhobosAirDefence.For(parent.Map).NearestOfItsKind(this) is { } far)
            return "PhobosAirDefence_LauncherTooFar".Translate(far.parent.LabelShort.Named("RADAR"),
                Mathf.CeilToInt((parent.Position - far.parent.Position).LengthHorizontal).Named("AWAY"), far.LinkCells.ToString("0").Named("CELLS")).Resolve();
        List<ThingDef> kinds = BatteryKinds.Controls(Props.system);
        return kinds.Count == 0 ? "PhobosAirDefence_LauncherNoControl".Translate().Resolve()
            : "PhobosAirDefence_LauncherNeeds".Translate(kinds[0].label.Named("RADAR"),
                (kinds[0].GetCompProperties<CompProperties_FireControlRadar>()?.linkCells ?? 0f).ToString("0").Named("CELLS")).Resolve();
    }
}

using System;
using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Rules;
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
    public string bandLabel = "";
    /// <summary>The dish or array, drawn over it: turned to its target while it tracks one, scanning slowly otherwise.</summary>
    public string? dishTexPath;
    public Vector2 dishDrawSize = new(2f, 2f);
    public Vector3 dishOffset = Vector3.zero;
    /// <summary>How fast it scans with nothing to track, in turns a real minute at every game speed (authored, for looks).</summary>
    public float scanTurnsPerMinute = 10f;

    public CompProperties_FireControlRadar() => compClass = typeof(CompFireControlRadar);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (system.NullOrEmpty()) yield return $"{parentDef.defName}: CompProperties_FireControlRadar needs a system";
        if (channels < 1) yield return $"{parentDef.defName}: CompProperties_FireControlRadar needs at least one channel";
    }
}

/// <summary>
/// <para>Cost: a roof look and a pass over the map's jammers once a rare tick; the dish is one mesh a frame while on screen. The firing
/// itself is <see cref="MapComponent_PhobosAirDefence"/>'s.</para>
/// </summary>
public class CompFireControlRadar : ThingComp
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
    private readonly TurningPart turning = new();

    /// <summary>How fast a dish or a launcher's rails swing to a target, in degrees a tick (authored, for looks: the shot does not wait for them).</summary>
    internal const float AimDegreesPerTick = 3f;

    public CompProperties_FireControlRadar Props => (CompProperties_FireControlRadar)props;

    public bool Roofed => roofed;

    public bool HoldFire => holdFire;

    public bool Working => parent.Spawned && (power == null || power.PowerOn) && (flick == null || flick.SwitchIsOn) && !roofed && !parent.IsBrokenDown();

    /// <summary>How far it tracks through the jammers round it, in metres; infinite when none jams it.</summary>
    public double BurnThroughMetres => burnThroughMetres;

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
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapComponent_PhobosAirDefence.For(map).Remove(this);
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
        burnThroughMetres = RadarJamming.ThroughMetres(parent, BurnThroughRule.PowerGainFactor(Props.peakPowerWatts, Props.antennaGainDbi,
            RadioRulesDef.Current.radarReferencePeakWatts, RadioRulesDef.Current.radarReferenceGainDbi));
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        RadioUpgrades.Notice(parent, signal);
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
        if (Props.dishTexPath.NullOrEmpty()) return;
        dishMat ??= MaterialPool.MatFrom(Props.dishTexPath, ShaderDatabase.Cutout);
        float startsAt = parent.thingIDNumber * 37f;
        float angle = !Working ? turning.Rest(startsAt)
            : Find.TickManager.TicksGame <= aimUntilTick ? turning.Follow(parent, aimAngle, AimDegreesPerTick)
            : turning.Spin(parent, startsAt, Props.scanTurnsPerMinute);
        Vector3 pos = parent.DrawPos + Props.dishOffset;
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        var matrix = Matrix4x4.TRS(pos, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(Props.dishDrawSize.x, 1f, Props.dishDrawSize.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, dishMat, 0);
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (!parent.Spawned) return;
        if (Props.linkCells < GenRadial.MaxRadialPatternRadius) GenDraw.DrawRadiusRing(parent.Position, Props.linkCells);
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
        if (launchers == 0) text += "\n" + "PhobosAirDefence_ControlNoLauncher".Translate(Props.linkCells.ToString("0").Named("CELLS"));
        else if (MapComponent_PhobosRadar.For(parent.Map).WorkingRadarCount == 0) text += "\n" + "PhobosAirDefence_NoSearchRadar".Translate();
        int guns = RadarGuns.GunsWithin(this);
        if (guns > 0) text += "\n" + "PhobosAirDefence_ControlGuns".Translate(guns.Named("GUNS"));
        if (holdFire) text += "\n" + "PhobosAirDefence_HoldingFire".Translate();
        if (!double.IsPositiveInfinity(burnThroughMetres))
            text += "\n" + "PhobosAirDefence_Jammed".Translate(AirDefence.Distance(burnThroughMetres).Named("RANGE"));
        return text;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Toggle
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
    public SoundDef? launchSound;
    public SoundDef? hitSound;
    /// <summary>The rails, drawn over the base and trained to the target's bearing.</summary>
    public string? railsTexPath;
    public Vector2 railsDrawSize = new(2f, 2f);
    public Vector3 railsOffset = Vector3.zero;
    /// <summary>Where each loaded missile is drawn on the rails, from the rails' centre with the rails pointing north; one a missile loaded.</summary>
    public List<Vector3> missileOffsets = new();
    public Vector2 missileDrawSize = new(1f, 1f);

    public CompProperties_SamLauncher() => compClass = typeof(CompSamLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (system.NullOrEmpty()) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs a system";
        if (maxRangeMetres <= minRangeMetres) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs maxRangeMetres above minRangeMetres";
        if (maxHeightMetres <= minHeightMetres) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs maxHeightMetres above minHeightMetres";
        if (missileFlyingDef == null) yield return $"{parentDef.defName}: CompProperties_SamLauncher needs a missileFlyingDef";
        if (parentDef.GetCompProperties<CompProperties_Refuelable>() == null)
            yield return $"{parentDef.defName}: a missile launcher needs CompProperties_Refuelable to hold its missiles";
    }
}

/// <summary>
/// <para>Cost: a roof look once a rare tick; the rails and its loaded missiles are a few meshes a frame while on screen.</para>
/// </summary>
public class CompSamLauncher : ThingComp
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

    public bool Ready(int now) => Working && Missiles > 0 && now >= nextLaunchTick;

    /// <summary>Whether it may fire over the colony's own map: only a system that arms within the map's stand-in distance (the rules').</summary>
    public bool FiresOverMap => Props.minRangeMetres <= RadioRulesDef.Current.samMapMinimumRangeMetres;

    /// <summary>Spends one missile and trains the rails; the caller has checked <see cref="Ready"/>.</summary>
    public void Launched(int now, float angle)
    {
        missiles?.ConsumeFuel(1f);
        nextLaunchTick = now + Props.reloadTicks;
        aimAngle = angle;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        flick = parent.GetComp<CompFlickable>();
        missiles = parent.GetComp<CompRefuelable>();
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
        Vector3 pos = parent.DrawPos + Props.railsOffset;
        pos.y = AltitudeLayer.BuildingOnTop.AltitudeFor();
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos, turn, new Vector3(Props.railsDrawSize.x, 1f, Props.railsDrawSize.y)), railsMat, 0);
        int loaded = Math.Min(Missiles, Props.missileOffsets.Count);
        if (loaded == 0 || Props.missileFlyingDef?.graphicData?.texPath is not { } missileTex) return;
        missileMat ??= MaterialPool.MatFrom(missileTex, ShaderDatabase.Cutout);
        var size = new Vector3(Props.missileDrawSize.x, 1f, Props.missileDrawSize.y);
        for (int i = 0; i < loaded; i++)
        {
            Vector3 at = pos + turn * Props.missileOffsets[i];
            at.y = pos.y + 0.01f;
            Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, turn, size), missileMat, 0);
        }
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
        text += "\n" + (control == null
            ? "PhobosAirDefence_LauncherNoControl".Translate()
            : "PhobosAirDefence_LauncherLinked".Translate(control.parent.LabelShort.Named("RADAR")));
        return text;
    }
}

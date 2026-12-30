using System;
using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Emitters;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A radar station (Radio 0.74.0; docs/development/radar-and-air-defence.md, row RD6). Its figures are the radar sum's
/// (<see cref="RadarRule"/>): a frequency, a peak power, one antenna that sends and hears, a receiver's bandwidth and noise figure, and the
/// height of its mast. XML first, so another modder adds a radar with a Def. Every figure on the shipped radars is authored and says so.
/// </summary>
public class CompProperties_Radar : CompProperties, IPhobosTallProps
{
    double IPhobosTallProps.TallMetres => mastMetres;

    public float megahertz = 3000f;
    public float peakPowerWatts = 100000f;
    public float antennaGainDbi = 33f;
    public float bandwidthHz = 1e6f;
    public float noiseFigureDb = 5f;
    /// <summary>The antenna's height above the ground, in metres, before any taller tower is fitted.</summary>
    public float mastMetres = 15f;
    /// <summary>The turning antenna's picture, drawn over the station while it has power; none draws nothing.</summary>
    public string? antennaTexPath;
    public Vector2 antennaDrawSize = new(3f, 3f);
    /// <summary>Where the antenna turns, from the station's centre, in cells.</summary>
    public Vector3 antennaOffset = Vector3.zero;
    /// <summary>Where it turns once a taller tower lifts it (Radio 0.192.0), from the station's centre, in cells.</summary>
    public Vector3 towerAntennaOffset = new(0f, 0f, 3.6f);
    /// <summary>How fast it turns, in turns a real minute at every game speed (authored, for looks; a real air search radar turns 5 to 15 times).</summary>
    public float turnsPerMinute = 12f;
    /// <summary>A short word for the band, for the inspect line ("S band").</summary>
    public string bandLabel = "";

    IReadOnlyList<FloatRange>? mhz;
    /// <summary>Its frequency as the emitter list wants it.</summary>
    internal IReadOnlyList<FloatRange>? Mhz => mhz ??= RadarEmitters.At(megahertz);

    public CompProperties_Radar() => compClass = typeof(CompRadar);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (megahertz <= 0) yield return $"{parentDef.defName}: CompProperties_Radar needs a positive megahertz";
        if (peakPowerWatts <= 0) yield return $"{parentDef.defName}: CompProperties_Radar needs a positive peakPowerWatts";
        if (bandwidthHz <= 0) yield return $"{parentDef.defName}: CompProperties_Radar needs a positive bandwidthHz";
    }
}

/// <summary>
/// A radar station on the map: it works while it has power and stands under open sky (RD3: any roof over it blinds it), and answers how far
/// it sees a target of a given size and height. The colony's radar picture is <see cref="MapComponent_PhobosRadar"/>'s.
/// <para>Cost: a roof look over its footprint once a rare tick; the antenna is one mesh drawn a frame while on screen; the sums are asked by
/// the radar picture only.</para>
/// </summary>
public class CompRadar : ThingComp, IPhobosUpgradePicture, IPhobosUpgradeNote, IPhobosSendingBuilding, IPhobosTall
{
    /// <summary>The taller tower's figure, the antenna's height in metres (RadioUpgrades.HeightMetres).</summary>
    public const string TowerFigure = RadioUpgrades.HeightMetres;
    /// <summary>The automatic plot extractor's figure: 1 when fitted.</summary>
    public const string PlotExtractorFigure = "plotExtractor";
    /// <summary>The data link's figure: 1 when fitted.</summary>
    public const string DataLinkFigure = "dataLink";

    private CompPowerTrader? power;
    private CompFlickable? flick;
    private bool roofed;
    private readonly TurningPart turning = new();
    private Material? antennaMat;
    private float rainMmPerHour;
    private double burnThroughMetres = double.PositiveInfinity;
    // Radio 0.334.0 (RD17): sending in short bursts, and what other factions' direction finders have on it.
    private bool bursts;
    private readonly EmitterHunt hunt = new();
    private static readonly CachedTexture BurstsIcon = new("Phobos/Radio/UI/SignalMarginal");

    public CompProperties_Radar Props => (CompProperties_Radar)props;

    /// <summary>Under a roof somewhere over its footprint, at its last look.</summary>
    public bool Roofed => roofed;

    public bool Powered => (power == null || power.PowerOn) && (flick == null || flick.SwitchIsOn) && !Services.RadioPulse.Tripped(parent);

    /// <summary>It has power and open sky, and, in short bursts, this is one of them (Radio 0.334.0, RD17): between bursts it sees nothing.</summary>
    public bool Working => Transmitting && !roofed;

    /// <summary>It sends at all: powered and standing, in bursts or not, roofed or not (a roof blinds it; it does not silence it). For being found.</summary>
    public bool Radiating => parent.Spawned && Powered && !parent.IsBrokenDown();

    /// <summary>It sends at this moment: between two bursts it is silent (Radio 0.572.0).</summary>
    public bool Transmitting => Radiating && (!bursts || InBurst);

    Emitter IPhobosSendingBuilding.AsEmitter() => RadarEmitters.Of(parent, Props.Mhz, Props.peakPowerWatts, Props.antennaGainDbi, Transmitting);

    /// <summary>Sending in short bursts (Radio 0.334.0, RD17): a burst each game hour [A], so it is found far more slowly and sees only in its bursts.</summary>
    public bool Bursts => bursts;

    /// <summary>What other factions' direction finders have on it (RD17; <see cref="JammerHunters"/>).</summary>
    internal EmitterHunt Hunt => hunt;

    /// <summary>Whether now is one of its bursts: the first part of each period, by the rules (<see cref="RadioRulesDef.radarBurstOnTicks"/>).</summary>
    private static bool InBurst
    {
        get
        {
            var rules = RadioRulesDef.Current;
            return Find.TickManager.TicksGame % Math.Max(1, rules.radarBurstEveryTicks) < rules.radarBurstOnTicks;
        }
    }

    /// <summary>The share of the time a radar in bursts sends, from the rules: what being found by it is multiplied by.</summary>
    public static float BurstShare
    {
        get
        {
            var rules = RadioRulesDef.Current;
            return Mathf.Clamp01(rules.radarBurstOnTicks / (float)Math.Max(1, rules.radarBurstEveryTicks));
        }
    }

    /// <summary>Switches short bursts on or off (RD17); the radar picture looks again.</summary>
    public void SetBursts(bool on)
    {
        bursts = on;
        if (parent.Spawned) MapComponent_PhobosRadar.For(parent.Map).MarkDirty();
        SendingBuildings.Changed(parent);
        if (on && Seen.Wants("radio.radar-bursts", parent)) Seen.Note("radio.radar-bursts", parent, "short bursts", parent.def.defName);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref bursts, "PhobosRadarBursts");
        hunt.Expose("PhobosRadarHuntTrail", "PhobosRadarHunter", "PhobosRadarHuntTold", "PhobosRadarHuntFixedUntil");
    }

    public bool HasPlotExtractor => RadioUpgrades.Figure(parent, PlotExtractorFigure, 0f) >= 1f;

    public bool HasDataLink => RadioUpgrades.Figure(parent, DataLinkFigure, 0f) >= 1f;

    /// <summary>The antenna's height over the plain: its mast (a taller tower if fitted) and its tile's hills.</summary>
    public double HeightMetres => HeightWith(RadioUpgrades.Figure(parent, TowerFigure, Props.mastMetres));

    // Radio 0.618.0 (HM411): how tall it stands is its mast or its tower, never the hills under it.
    Thing IPhobosTall.TallThing => parent;
    double IPhobosTall.TallMetres => RadioUpgrades.Figure(parent, TowerFigure, Props.mastMetres);

    private double HeightWith(float mastMetres) => mastMetres + (parent.Spawned ? RelayNode.SiteOf(parent.Map.Tile) : 0.0);

    /// <summary>The noise its receiver hears, in dBm.</summary>
    public double FloorDbm => NoiseFloor.ThermalDbm(Props.bandwidthHz, Props.noiseFigureDb);

    /// <summary>The rain falling on it at its last look, in mm/h (Radio 0.79.0, RD4): its map's rain, none in snow or below freezing.</summary>
    public float RainMmPerHour => rainMmPerHour;

    /// <summary>How far it sees through the jammers round it at its last look, in metres; infinite when none jams it (Radio 0.79.0, RD5).</summary>
    public double BurnThroughMetres => burnThroughMetres;

    /// <summary>
    /// How far it sees a target of this size at this height, in metres: the sum (a target among the ground's echoes needs more), the rain over
    /// its map out and back (RD4), the horizon, and no further than it sees through the jammers round it (RD5).
    /// </summary>
    public double SeesMetres(double squareMetres, double targetMetres) =>
        SeesMetres(squareMetres, targetMetres, HeightMetres, RadioUpgrades.Figure(parent, RadioUpgrades.MovingTargetFilter, 0f) >= 1f);

    /// <summary>The same with an antenna this high, and with or without the moving-target filter (Radio 0.192.0, RU26).</summary>
    private double SeesMetres(double squareMetres, double targetMetres, double heightMetres, bool tellsMoving)
    {
        var rules = RadioRulesDef.Current;
        double needed = RadarRule.FluctuatingTargetSnrDb + (targetMetres < rules.radarClutterMetres && !tellsMoving ? rules.radarClutterDb : 0.0);
        double clear = RadarRule.DetectionRangeMetres(Decibels.FromWatts(Props.peakPowerWatts), Props.antennaGainDbi, Props.megahertz, squareMetres,
            FloorDbm, needed);
        double wet = RadarRule.RangeInRainMetres(clear, Props.megahertz, rainMmPerHour, rules.radarRainCellKm * 1000.0);
        return Math.Min(RadarRule.SeenRangeMetres(wet, heightMetres, targetMetres), burnThroughMetres);
    }

    /// <summary>
    /// How far the sum alone lets it see a target of this size, in metres: no horizon, rain or clutter (Radio 0.96.0, for looking up into
    /// orbit, where the horizon is worked out from the orbit's height instead).
    /// </summary>
    public double ClearRangeMetres(double squareMetres) => RadarRule.DetectionRangeMetres(Decibels.FromWatts(Props.peakPowerWatts),
        Props.antennaGainDbi, Props.megahertz, squareMetres, FloorDbm, RadarRule.FluctuatingTargetSnrDb);

    /// <summary>How much better than the reference radar it resists jamming (the fourth root of its power and gain over the reference's, and of how thin its
    /// hopping spreads the jammer).</summary>
    public double JamResistance => RadarJamming.Resistance(parent, Props.peakPowerWatts, Props.antennaGainDbi);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        flick = parent.GetComp<CompFlickable>();
        LookAtRoof();
        LookAtWeatherAndJamming();
        MapComponent_PhobosRadar.For(parent.Map).Add(this);
        SendingBuildings.Join(parent, this);
        TallThings.Join(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapComponent_PhobosRadar.For(map).Remove(this);
        SendingBuildings.Leave(this, map);
        TallThings.Leave(this, map);
    }

    /// <summary>Destroyed, not only taken down: a fix on it goes with it (Radio 0.485.0), as it did when the comp held it.</summary>
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        hunt.Gone(parent);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        LookAtRoof();
        LookAtWeatherAndJamming();
        ObstructionLights();
    }

    /// <summary>
    /// Red obstruction lights on its mast (Radio 0.527.0, FX12 of docs/development/more-effects.md): from 30 m (the owner's card fx-mast-height),
    /// the mast's own height or the tower's, never the hills under it; at the antenna's drawn top, and part way up the tallest. They burn whether
    /// it works or not, as a mast's lights do, and draw nothing extra (a simplification).
    /// </summary>
    private void ObstructionLights()
    {
        if (!parent.Spawned) return;
        UpgradeView view = UpgradeView.Now(parent);
        BuildingFx.ObstructionLights(parent, view.Figure(TowerFigure, Props.mastMetres), OnTower(view) ? Props.towerAntennaOffset : Props.antennaOffset);
    }

    /// <summary>
    /// The rain on it and the jammers round it, once a rare tick (Radio 0.79.0): rain from its map's weather at Atmosphere Overhaul's 6 mm/h a
    /// unit of rain rate, none in snow or below freezing; and, of hostile jammers within the rules' reach, the shortest burn-through range.
    /// Cost: one weather read and one pass over the map's jammers (a few) every 250 ticks.
    /// </summary>
    private void LookAtWeatherAndJamming()
    {
        if (!parent.Spawned) return;
        var rules = RadioRulesDef.Current;
        Map map = parent.Map;
        float rain = BackboneWeather.RainRateOn(map) * rules.radarRainMmPerHourPerRainRate;
        double through = RadarJamming.ThroughMetres(parent, JamResistance);
        bool changed = Math.Abs(rain - rainMmPerHour) > 0.01f || !through.Equals(burnThroughMetres);
        rainMmPerHour = rain;
        burnThroughMetres = through;
        if (!changed) return;
        MapComponent_PhobosRadar.For(map).MarkDirty();
        if (rain > 0f && Seen.Wants("radio.radar-rain", parent))
            Seen.Note("radio.radar-rain", parent, rain.ToString("0.0") + " mm/h, " + Props.bandLabel);
        if (!double.IsPositiveInfinity(through) && Seen.Wants("radio.radar-jammed", parent))
            Seen.Note("radio.radar-jammed", parent, "sees through to " + (through / 1000.0).ToString("0.0") + " km");
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        RadioUpgrades.Notice(parent, signal);
        if (!parent.Spawned) return;
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) LookAtWeatherAndJamming();
        MapComponent_PhobosRadar.For(parent.Map).MarkDirty();
        // Power, its switch and a breakdown each come as a signal, with the state already changed.
        SendingBuildings.Changed(parent);
    }

    private void LookAtRoof()
    {
        if (!parent.Spawned) return;
        bool was = roofed;
        roofed = false;
        foreach (IntVec3 cell in parent.OccupiedRect())
        {
            if (parent.Map.roofGrid.Roofed(cell))
            {
                roofed = true;
                break;
            }
        }
        if (was != roofed) MapComponent_PhobosRadar.For(parent.Map).MarkDirty();
    }

    /// <summary>The turning antenna, drawn while it works; still, at its last bearing, while it does not.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (Props.antennaTexPath.NullOrEmpty()) return;
        antennaMat ??= MaterialPool.MatFrom(Props.antennaTexPath, ShaderDatabase.Cutout);
        float startsAt = parent.thingIDNumber * 37f;
        float angle = Working ? turning.Spin(parent, startsAt, Props.turnsPerMinute) : turning.Rest(startsAt);
        bool tower = OnTower(UpgradeView.Now(parent));
        Vector3 pos = parent.DrawPos + (tower ? Props.towerAntennaOffset : Props.antennaOffset);
        pos.y = tower ? AltitudeLayer.MetaOverlays.AltitudeFor() - 0.01f : AltitudeLayer.BuildingOnTop.AltitudeFor();
        var matrix = Matrix4x4.TRS(pos, Quaternion.AngleAxis(angle, Vector3.up), new Vector3(Props.antennaDrawSize.x, 1f, Props.antennaDrawSize.y));
        Graphics.DrawMesh(MeshPool.plane10, matrix, antennaMat, 0);
    }

    private bool OnTower(UpgradeView view) => view.Figure(TowerFigure, Props.mastMetres) > Props.mastMetres;

    /// <summary>The antenna for the upgrades' window, on its own mast or the tower's top (Radio 0.192.0).</summary>
    public bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Props.antennaTexPath.NullOrEmpty()) return false;
        antennaMat ??= MaterialPool.MatFrom(Props.antennaTexPath, ShaderDatabase.Cutout);
        Vector3 at = OnTower(view) ? Props.towerAntennaOffset : Props.antennaOffset;
        pieces.Add(new UpgradePiece(antennaMat.mainTexture, new Vector2(at.x, at.z), Props.antennaDrawSize, 0f, Color.white));
        return false;
    }

    /// <summary>
    /// What an upgrade does at this very station (Radio 0.192.0): how far off a low air raid is seen from a taller tower, or an aircraft among the ground's
    /// echoes with the filter; and, while something jams it, how far it would see through that.
    /// </summary>
    public string? UpgradeNote(PhobosBuildingUpgradeDef def, UpgradeView without, UpgradeView with)
    {
        if (!parent.Spawned) return null;
        var rules = RadioRulesDef.Current;
        double size = rules.radarAircraftSquareMetresPerBodySize * 5.0;
        double SeenAt(UpgradeView view, double targetMetres) =>
            SeesMetres(size, targetMetres, HeightWith(view.Figure(TowerFigure, Props.mastMetres)), view.Figure(RadioUpgrades.MovingTargetFilter, 0f) >= 1f);
        if (without.Figure(TowerFigure, Props.mastMetres) != with.Figure(TowerFigure, Props.mastMetres))
            return "PhobosRadar_TowerNote".Translate(AirDefence.Distance(SeenAt(without, rules.radarAirRaidMetres)).Named("BEFORE"),
                AirDefence.Distance(SeenAt(with, rules.radarAirRaidMetres)).Named("AFTER"), rules.radarAirRaidMetres.ToString("0").Named("HEIGHT")).Resolve();
        if (without.Figure(RadioUpgrades.MovingTargetFilter, 0f) != with.Figure(RadioUpgrades.MovingTargetFilter, 0f))
        {
            double low = rules.radarClutterMetres * 0.5;
            return "PhobosRadar_MovingTargetNote".Translate(AirDefence.Distance(SeenAt(without, low)).Named("BEFORE"),
                AirDefence.Distance(SeenAt(with, low)).Named("AFTER"), low.ToString("0").Named("HEIGHT"),
                AirDefence.Distance(SeesMetres(GroundTrafficTargets.OnFootSquareMetres, GroundTrafficTargets.HeightMetres, HeightWith(with.Figure(TowerFigure, Props.mastMetres)), true)).Named("FOOT")).Resolve();
        }
        return RadarJamming.HoppingNote(parent, burnThroughMetres, without, with);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        if (roofed) return "PhobosRadar_Roofed".Translate();
        if (bursts && Radiating && !Working)
            return Hunted("PhobosRadar_BetweenBursts".Translate((RadioRulesDef.Current.radarBurstEveryTicks / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")).Resolve());
        if (!Working) return Hunted("PhobosRadar_Off".Translate());
        var rules = RadioRulesDef.Current;
        double fighter = SeesMetres(5.0, 3000.0) / 1000.0;
        double drop = SeesMetres(10 * rules.radarDropPodSquareMetres, rules.radarDropCarrierMetres) / 1000.0;
        string text = "PhobosRadar_Inspect".Translate(Props.bandLabel.Named("BAND"), fighter.ToString("0").Named("FIGHTER"), drop.ToString("0").Named("DROP"),
            HeightMetres.ToString("0").Named("HEIGHT"));
        if (rainMmPerHour > 0f) text += "\n" + "PhobosRadar_InspectRain".Translate(rainMmPerHour.ToString("0").Named("RAIN"));
        if (!double.IsPositiveInfinity(burnThroughMetres))
            text += "\n" + "PhobosRadar_InspectJammed".Translate(AirDefence.Distance(burnThroughMetres).Named("RANGE"));
        if (bursts) text += "\n" + "PhobosRadar_InBursts".Translate();
        return Hunted(text);
    }

    /// <summary>Adds who has a bearing or a fix on it, when anybody has (RD17).</summary>
    private string Hunted(string text) => JammerHunters.InspectLine(hunt, parent, jammer: false) is { } line ? text + "\n" + line : text;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = "PhobosRadar_ScopeView".Translate(),
            defaultDesc = "PhobosRadar_ScopeViewDesc".Translate(),
            icon = RadarSymbols.ScopeIcon,
            action = () => Dialog_RadarScope.Open(parent.Map),
        };
        // Radio 0.334.0 (RD17): short bursts, so it is found far more slowly; it sees only in its bursts.
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadar_BurstsLabel".Translate(),
            defaultDesc = "PhobosRadar_BurstsDesc".Translate((BurstShare * 100f).ToString("0").Named("SHARE")),
            icon = BurstsIcon.Texture,
            isActive = () => bursts,
            toggleAction = () => SetBursts(!bursts),
        };
    }
}

/// <summary>
/// The radar console (Radio 0.74.0; the owner's word of 28 Nov 2026: "involve a console for the scope itself that operators will work from,
/// custom paid art and all"): a desk with screens where colonists keep watch, and where the scope opens. It shows every radar on its map and
/// every radar linked to it by data link. Without a console the radars still warn, on power alone (the owner's card of the same day).
/// </summary>
public class CompProperties_RadarConsole : CompProperties
{
    public CompProperties_RadarConsole() => compClass = typeof(CompRadarConsole);
}

public class CompRadarConsole : ThingComp
{
    private CompPowerTrader? power;

    public bool Working => parent.Spawned && (power == null || power.PowerOn) && !parent.IsBrokenDown() && !Services.RadioPulse.Tripped(parent);

    /// <summary>A bell that rings for what nobody is at the scope to see (Radio 0.192.0, RU28).</summary>
    public bool HasWatchAlarm => RadioUpgrades.Figure(parent, RadioUpgrades.WatchAlarm, 0f) >= 1f;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        MapComponent_PhobosRadar.For(parent.Map).Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapComponent_PhobosRadar.For(map).Remove(this);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        var picture = MapComponent_PhobosRadar.For(parent.Map);
        string text = "PhobosRadar_ConsoleInspect".Translate(picture.WorkingRadarCount.Named("RADARS"), picture.LinkedRadarCount.Named("LINKED"));
        if (picture.Passive.Count > 0) text += "\n" + "PhobosRadar_ScopePassive".Translate(picture.Passive.Count.Named("COUNT"));
        if (picture.OverHorizonPictures.Count(static far => far.Coming) is > 0 and int far) text += "\n" + "PhobosRadarSite_ConsoleInspect".Translate(far.Named("COUNT"));
        if (picture.OverHorizonPictures.Count(static elsewhere => elsewhere.Reaches && !elsewhere.Coming) is > 0 and int busy) text += "\n" + "PhobosRadarJob_ConsoleInspect".Translate(busy.Named("COUNT"));
        return text;
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (var gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var command = new Phobos.Framework.Guide.Command_PhobosGuided(parent.def)
        {
            defaultLabel = "PhobosRadar_Scope".Translate(),
            defaultDesc = "PhobosRadar_ScopeDesc".Translate(),
            icon = RadarSymbols.ScopeIcon,
            action = () => Dialog_RadarScope.Open(parent.Map),
        };
        if (!Working) command.Disable("PhobosRadar_ConsoleOff".Translate());
        yield return command;
        // Radio 0.205.0 (OH4): what each radar that sees over the horizon watches.
        if (Working)
            foreach (Gizmo job in UI.RadarJobView.AtConsole(parent.Map)) yield return job;
    }
}

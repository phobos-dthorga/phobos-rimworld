using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A jammer building's figures (slice 14 of the 6 Dec 2026 round; JAM1 and JAM2 in docs/development/radio-jammers.md): the watts it sends out,
/// whether it picks bands and how many at once, and how long it may send before it must rest to cool. Every figure is authored, set in its Def.
/// </summary>
public class CompProperties_Jammer : CompProperties
{
    /// <summary>The watts it sends out across the bands it covers, from its antenna.</summary>
    public float radiatedWatts = 400f;
    /// <summary>A band jammer (JAM2) picks whole bands; a barrage jammer (JAM1) covers every band people talk on.</summary>
    public bool picksBands;
    /// <summary>For a band jammer, how many bands at once: one aerial each.</summary>
    public int mostBands = 3;
    /// <summary>For a band jammer, the bands it starts on when built.</summary>
    public List<BandDef> startBands = new();
    /// <summary>How many hours of sending heat it from cold to its limit.</summary>
    public float hoursToHot = 12f;
    /// <summary>How many hours resting cool it from its limit to cold.</summary>
    public float hoursToCool = 4f;
    /// <summary>Once at its limit, it rests until it has cooled to this share.</summary>
    public float restUntil = 0.3f;
    /// <summary>The share of its full draw it takes on standby or resting: fans and the receivers.</summary>
    public float standbyShare = 0.1f;

    public CompProperties_Jammer() => compClass = typeof(CompJammer);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (radiatedWatts <= 0f) yield return "radiatedWatts must be above 0";
        if (picksBands && mostBands < 1) yield return "a band jammer needs mostBands of 1 or more";
        if (hoursToHot <= 0f || hoursToCool <= 0f) yield return "hoursToHot and hoursToCool must be above 0";
    }
}

/// <summary>
/// A jammer building (slice 14 of the 6 Dec 2026 round): while it has power, is switched to send and is not resting, it is an emitter on D'thorga
/// Framework's one list, so the radio's noise snapshot hears it as it hears the vehicles' jammers: noise spread over the bands it covers, drowning
/// every radio near enough, the colony's own included (noise is noise, EW5). It starts on standby, as the carried radars do. It heats while it
/// sends and must rest when hot. Every decision is <see cref="Jammers"/>'s; this keeps its state and shows it.
/// </summary>
public class CompJammer : ThingComp
{
    bool sending;
    float heat;
    bool resting;
    List<BandDef> bands = new();
    bool started;
    bool pending;
    CompPowerTrader? power;
    IReadOnlyList<FloatRange>? mhz;
    // Radio 0.248.0 (JAM3): a spot on one band, with the spot exciter fitted: on or off, its band, its place and its width (an index into the
    // rules' widths). Its bands are kept for when it goes back to them.
    bool spot;
    BandDef? spotBand;
    int spotStep = -1;
    int spotWidth;
    List<BandDef>? spotBands;
    // Radio 0.263.0 (JAM4): following, with the follower's receiver fitted; the hour it last listened (not saved: it listens again after a load).
    bool following;
    int followedHour = -1;
    // Radio 0.325.0 (slice 20): the aimed array's bearing, degrees clockwise from north (JAM6); over-printing our own broadcast (JAM10); the
    // places of the colony's own nets the protected gap notches out, one bit a place (JAM5: derived, never saved, gathered at the rare tick).
    float beamBearing;
    bool overPrinting;
    ulong gapSteps;
    // Radio 0.327.0 (slice 21): other factions finding it. The trail their direction finders have, in hours of sending at the reference watts; who
    // follows it; whether the player was told of their bearing; and until when they know its place (a game tick; 0: they do not).
    float huntTrail;
    Faction? hunter;
    bool huntTold;
    int huntFixedUntil;
    // Radio 0.328.0 (EW23): the hopping station's faction a follower rides, saved so a load keeps riding it.
    Faction? ridesHopsOf;

    /// <summary>The trail other factions' direction finders have on it, and who follows it (slice 21; <see cref="JammerHunters"/>).</summary>
    internal float HuntTrail { get => huntTrail; set => huntTrail = value; }
    internal Faction? Hunter { get => hunter; set => hunter = value; }
    internal bool HuntTold { get => huntTold; set => huntTold = value; }
    internal int HuntFixedUntil { get => huntFixedUntil; set => huntFixedUntil = value; }
    /// <summary>The faction whose hopping station this follower rides (EW23); null when it rides none.</summary>
    internal Faction? RidesHopsOf { get => ridesHopsOf; set => ridesHopsOf = value; }

    public CompProperties_Jammer Props => (CompProperties_Jammer)props;

    /// <summary>Switched to send (true) or on standby.</summary>
    public bool Sending => sending;
    /// <summary>How hot it is, from 0 (cold) to 1 (its limit).</summary>
    public float Heat => heat;
    /// <summary>Resting to cool, after reaching its limit.</summary>
    public bool Resting => resting;
    /// <summary>The bands a band jammer covers; empty for a barrage jammer, which covers them all.</summary>
    public IReadOnlyList<BandDef> Bands => bands;
    /// <summary>The frequencies it covers, as the emitter list wants them: null for every band; one slice for a spot (Radio 0.248.0).</summary>
    public IReadOnlyList<FloatRange>? Mhz => Spot ? mhz ??= Jammers.SliceRanges(spotBand!, SpotStep, spotWidth)
        : Props.picksBands ? mhz ??= Jammers.RangesFor(bands) : null;
    /// <summary>The watts it sends out now (Radio 0.325.0): its own, times an amplifier stage's, less the protected gap's share.</summary>
    public float Watts => Props.radiatedWatts * Figure(RadioUpgrades.JammerWattsFactor, 1f) * (1f - GapShare);
    /// <summary>How many hours of sending heat it to its limit: an amplifier stage heats it faster, cooling slower (Radio 0.325.0, JAM11).</summary>
    public float HoursToHot => Props.hoursToHot * Figure(RadioUpgrades.JammerCoolingFactor, 1f) / Mathf.Max(1f, Figure(RadioUpgrades.JammerWattsFactor, 1f));
    /// <summary>Its draw's share while sending: an amplifier stage draws as many times more as it sends (Radio 0.325.0).</summary>
    public float DrawFactor => Figure(RadioUpgrades.JammerWattsFactor, 1f);

    /// <summary>Whether the aimed array is fitted (Radio 0.325.0, JAM6), and its forward gain, half-power width and front-to-back ratio.</summary>
    public bool Aimed => BeamDbi > 0f;
    public float BeamDbi => Figure(RadioUpgrades.JammerBeamDbi, 0f);
    public float BeamWidth => Figure(RadioUpgrades.BeamWidthDegrees, 50f);
    public float FrontToBack => Figure(RadioUpgrades.FrontToBackDb, 20f);
    /// <summary>Where the beam points, degrees clockwise from north.</summary>
    public float BeamBearing => beamBearing;

    /// <summary>The radius it blinds radars across on the map, in cells; 0 without the radar horns (Radio 0.325.0, JAM7). A taller mast reaches
    /// further, and more watts further again, by the square root (the burn-through sum's jammer term falls as the square of distance).</summary>
    public float RadarCells => RadarReach(RadioUpgrades.RadarJamCells);
    /// <summary>The same, around its home on the world, in tiles.</summary>
    public float RadarTiles => RadarReach(RadioUpgrades.RadarJamTiles);
    float RadarReach(string key)
    {
        float radius = Figure(key, 0f);
        return radius <= 0f ? 0f : radius * Figure(RadioUpgrades.JammerMastFactor, 1f) * Mathf.Sqrt(Mathf.Max(1f, Figure(RadioUpgrades.JammerWattsFactor, 1f)));
    }

    /// <summary>The protected gap's notch, in dB; 0 without it (Radio 0.325.0, JAM5).</summary>
    public float GapNotchDb => Figure(RadioUpgrades.GapNotchDb, 0f);
    /// <summary>The colony's places it notches out, one bit a place.</summary>
    public ulong GapSteps => GapNotchDb > 0f ? gapSteps : 0UL;
    /// <summary>The share of its power the notches cost: a share each, never more than half [authored].</summary>
    public float GapShare => GapNotchDb <= 0f ? 0f : Mathf.Min(0.5f, Figure(RadioUpgrades.GapShareEach, 0.05f) * PlacesIn(gapSteps));

    /// <summary>Whether it plays our own broadcast over a pirate or propaganda station instead of noise (Radio 0.325.0, JAM10): it needs the spot exciter.</summary>
    public bool OverPrinting => overPrinting && SpotFitted;

    float Figure(string key, float own) => RadioUpgrades.Figure(parent, key, own);

    internal static int PlacesIn(ulong steps)
    {
        int count = 0;
        for (; steps != 0; steps &= steps - 1) count++;
        return count;
    }

    public bool HasPower => power is not { PowerOn: false } && !parent.IsBrokenDown() && !Services.RadioPulse.Tripped(parent);

    /// <summary>Whether it sends noise now: power, switched to send, not resting, and (for a band jammer) a band picked or a spot set.</summary>
    public bool Live => parent.Spawned && sending && !resting && HasPower && (!Props.picksBands || bands.Count > 0 || Spot);

    /// <summary>Whether the spot exciter is fitted (Radio 0.248.0, JAM3: the owner's choice, an upgrade on the band jammers).</summary>
    public bool SpotFitted => RadioUpgrades.Figure(parent, RadioUpgrades.SpotJammer, 0f) >= 1f;
    /// <summary>Whether it jams a spot now: switched to one, with the exciter still fitted.</summary>
    public bool Spot => spot && spotBand != null && SpotFitted;
    /// <summary>Whether the follower's receiver is fitted (Radio 0.263.0, JAM4: an upgrade on a band jammer with the spot exciter).</summary>
    public bool FollowerFitted => RadioUpgrades.Figure(parent, RadioUpgrades.FollowerJammer, 0f) >= 1f;
    /// <summary>Whether it follows now: switched to follow, with the exciter and the receiver still fitted.</summary>
    public bool Following => following && SpotFitted && FollowerFitted;
    /// <summary>The game hour it last listened for whom to follow.</summary>
    internal int FollowedHour { get => followedHour; set => followedHour = value; }
    /// <summary>The spot's band, or null.</summary>
    public BandDef? SpotBand => spotBand;
    /// <summary>The spot's place across its band, among the rules' places.</summary>
    public int SpotStep => spotStep >= 0 ? Mathf.Min(spotStep, BandPlaces.Count - 1) : BandPlaces.Count / 2;
    /// <summary>The spot's width, an index into the rules' widths.</summary>
    public int SpotWidth => spotWidth;
    /// <summary>The bands it covers now: the spot's one band, its picked bands, or none for a barrage jammer (which covers them all).</summary>
    internal IReadOnlyList<BandDef> CoveredBands => Spot ? spotBands ??= new List<BandDef> { spotBand! } : bands;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        if (!started)
        {
            started = true;
            if (Props.picksBands) bands.AddRange(Props.startBands.Take(Props.mostBands));
        }
        mhz = null;
        Jammers.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Jammers.Remove(this);
        RadioNet.For(map).MarkDirty();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref sending, "PhobosJammerSending");
        Scribe_Values.Look(ref heat, "PhobosJammerHeat");
        Scribe_Values.Look(ref resting, "PhobosJammerResting");
        Scribe_Values.Look(ref started, "PhobosJammerStarted");
        Scribe_Collections.Look(ref bands, "PhobosJammerBands", LookMode.Def);
        Scribe_Values.Look(ref spot, "PhobosJammerSpot");
        Scribe_Defs.Look(ref spotBand, "PhobosJammerSpotBand");
        Scribe_Values.Look(ref spotStep, "PhobosJammerSpotStep", -1);
        Scribe_Values.Look(ref spotWidth, "PhobosJammerSpotWidth");
        Scribe_Values.Look(ref following, "PhobosJammerFollowing");
        Scribe_Values.Look(ref beamBearing, "PhobosJammerBeamBearing");
        Scribe_Values.Look(ref overPrinting, "PhobosJammerOverPrinting");
        Scribe_Values.Look(ref huntTrail, "PhobosJammerHuntTrail");
        Scribe_References.Look(ref hunter, "PhobosJammerHunter");
        Scribe_Values.Look(ref huntTold, "PhobosJammerHuntTold");
        Scribe_Values.Look(ref huntFixedUntil, "PhobosJammerHuntFixedUntil");
        Scribe_References.Look(ref ridesHopsOf, "PhobosJammerRidesHopsOf");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            bands ??= new List<BandDef>();
            bands.RemoveAll(static band => band == null);
            mhz = null;
            spotBands = null;
        }
    }

    /// <summary>The spot exciter fitted or taken off: the frequencies it covers are worked out again, and the radio told.</summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal != Phobos.Framework.Upgrades.CompPhobosBuildingUpgrades.ChangedSignal) return;
        mhz = null;
        spotBands = null;
        pending = true;
    }

    // ---- Set by Jammers only ----

    internal void SetSending(bool on)
    {
        sending = on;
        pending = true;
    }

    internal void SetBands(IEnumerable<BandDef> picked)
    {
        bands = picked.ToList();
        mhz = null;
        pending = true;
    }

    internal void SetSpot(bool on, BandDef? band, int step, int width)
    {
        spot = on;
        spotBand = band;
        spotStep = step;
        spotWidth = width;
        mhz = null;
        spotBands = null;
        pending = true;
    }

    internal void SetFollowing(bool on)
    {
        following = on;
        followedHour = -1;
    }

    internal void SetBearing(float to)
    {
        beamBearing = to;
        pending = true;
    }

    internal void SetOverPrinting(bool on)
    {
        overPrinting = on;
        pending = true;
    }

    /// <summary>The colony's places the gap notches out, gathered at the rare tick; the radio told when they change.</summary>
    internal void SetGapSteps(ulong steps)
    {
        if (steps == gapSteps) return;
        gapSteps = steps;
        pending = true;
    }

    internal void SetHeat(float to, bool rest)
    {
        if (rest != resting) pending = true;
        heat = to;
        resting = rest;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned) return;
        Jammers.TickRare(this);
        // The game sets a machine's draw again whenever its net changes, so the standby draw is put on top here, as the telescope's radar is.
        if (power is { PowerOn: true }) power.PowerOutput = -power.Props.PowerConsumption * (Live ? DrawFactor : Props.standbyShare);
        // The emitter list keeps a map's emitters for a second, so the radio is told of a change at the next rare tick, after that has passed.
        if (pending)
        {
            pending = false;
            RadioNet.For(parent.Map).MarkDirty();
        }
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        return Jammers.InspectText(this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true }) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosJammer_Send".Translate(),
            defaultDesc = "PhobosJammer_SendDesc".Translate(Props.radiatedWatts.ToString("N0").Named("WATTS")),
            icon = parent.def.uiIcon,
            isActive = () => sending,
            toggleAction = () => Jammers.SetSending(this, !sending),
        };
        // Radio 0.325.0 (JAM6, JAM10): the beam and over-printing, also at the console.
        if (Aimed)
        {
            string desc = "PhobosJammer_TurnDesc".Translate(Jammers.BearingText(beamBearing).Named("BEARING")).Resolve();
            yield return new Command_Action { defaultLabel = "PhobosJammer_TurnLeft".Translate(), defaultDesc = desc, icon = TexUI.RotLeftTex, action = () => Jammers.TurnBeam(this, -1) };
            yield return new Command_Action { defaultLabel = "PhobosJammer_TurnRight".Translate(), defaultDesc = desc, icon = TexUI.RotRightTex, action = () => Jammers.TurnBeam(this, 1) };
        }
        if (Props.picksBands && SpotFitted)
            yield return new Command_Toggle
            {
                defaultLabel = "PhobosJammer_OverPrint".Translate(),
                defaultDesc = "PhobosJammer_OverPrintDesc".Translate(),
                icon = parent.def.uiIcon,
                isActive = () => OverPrinting,
                toggleAction = () => Jammers.ToggleOverPrint(this),
            };
    }
}

/// <summary>
/// The jammer console (slice 14 of the 6 Dec 2026 round; JAM12): a desk that opens the jamming console, the window that shows the whole spectrum,
/// sets every jammer on its map and lists who is drowned. It needs power to open. One console serves every jammer on its map [A], standing for
/// the cables a real one would run to each.
/// </summary>
public class CompJammerConsole : ThingComp
{
    CompPowerTrader? power;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!parent.Spawned || parent.Faction is not { IsPlayer: true }) yield break;
        var open = new Command_Action
        {
            defaultLabel = "PhobosJammer_OpenConsole".Translate(),
            defaultDesc = "PhobosJammer_OpenConsoleDesc".Translate(),
            icon = parent.def.uiIcon,
            action = () => UI.Window_JammerConsole.Open(parent),
        };
        if (power is { PowerOn: false } || parent.IsBrokenDown()) open.Disable("PhobosJammer_ConsoleNoPower".Translate());
        yield return open;
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        int count = Jammers.CountOn(parent.Map);
        return count == 0 ? "PhobosJammer_ConsoleNone".Translate().Resolve() : "PhobosJammer_ConsoleServes".Translate(count.Named("COUNT")).Resolve();
    }
}

using System.Collections.Generic;
using Phobos.Framework.Buildings;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>An antenna building: parameters, not a simulation, as the design says.</summary>
public class CompProperties_Antenna : CompProperties, IPhobosTallProps
{
    double IPhobosTallProps.TallMetres => heightMetres;

    public List<BandDef> bands = new();
    public float gainDbi;
    public float heightMetres = 3f;
    /// <summary>The antenna lies flat, as a dipole (Radio 0.62.0): HF's ground wave from it is horizontally polarised and dies within a few
    /// kilometres; its strength is the sky. Whips and masts stand upright (the default).</summary>
    public bool horizontal;
    /// <summary>
    /// A gain of its own on some bands, in dBi (Radio 0.88.0; docs/development/radio-hf-upgrades.md): where an antenna works several bands
    /// unevenly (a trap vertical, shortened on 80 m). A band not listed takes <see cref="gainDbi"/>.
    /// </summary>
    public List<BandGain> gainByBand = new();
    /// <summary>
    /// Its standing-wave ratio on some bands (Radio 0.97.0; docs/development/radio-hf-upgrades.md, the tuner and the SWR meter): where it is
    /// not resonant (the vertical, the long wire). A band not listed is matched (1:1, a simplification for a dipole on its own band).
    /// </summary>
    public List<BandSwr> swrByBand = new();
    /// <summary>A tuner at the antenna itself (Radio 0.97.0: the long wire's automatic tuner): the cable sees no mismatch, and the tuner costs
    /// <see cref="antennaTunerLossDb"/>.</summary>
    public bool tunerAtAntenna;
    public float antennaTunerLossDb = 0.5f;
    /// <summary>How much louder the colony's own noise is to this antenna, in dB (Radio 0.97.0: an upright vertical hears more of it than a
    /// flat wire up high; authored 3).</summary>
    public float noiseExtraDb;

    /// <summary>It is an upright wire with a long wire across its top (Radio 0.167.0, the inverted L): the taller its mast, the less of its power warms the ground
    /// (<see cref="WireAntennaRule.UprightGainDb"/>).</summary>
    public bool uprightWire;

    /// <summary>
    /// Its gain toward the sky, in dBi, with round waves as satellites send (Radio 0.155.0; docs/development/radio-orbit-gear.md, SG2 and SG4): an antenna
    /// that looks up. <see cref="gainDbi"/> is then what it hears along the ground. None by default: an antenna that looks along the ground.
    /// </summary>
    public float? skyGainDbi;
    /// <summary>How much less such an antenna hears at the horizon than overhead, in dB; 0 for one that is turned to what it hears.</summary>
    public float skyEdgeLossDb;
    /// <summary>Its gain toward the sky on bands where it differs (Radio 0.172.0: a dish gathers far more on 70 cm than on 2 m); the others take
    /// <see cref="skyGainDbi"/>.</summary>
    public List<BandGain> skyGainByBand = new();

    public bool LooksUp => skyGainDbi != null;

    /// <summary>Its SWR on a band: listed, else matched.</summary>
    public float SwrOn(BandDef band)
    {
        foreach (var entry in swrByBand) if (entry.band == band) return entry.swr;
        return 1f;
    }

    public CompProperties_Antenna() => compClass = typeof(CompAntenna);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (bands.Count == 0) yield return $"{parentDef.defName}: CompProperties_Antenna needs at least one band";
        if (heightMetres <= 0) yield return $"{parentDef.defName}: heightMetres must be positive";
        if (skyEdgeLossDb < 0) yield return $"{parentDef.defName}: skyEdgeLossDb must not be below 0";
        if (skyGainByBand.Count > 0 && skyGainDbi == null) yield return $"{parentDef.defName}: skyGainByBand differs from skyGainDbi, and there is none";
        if (skyGainByBand.Exists(entry => entry.band == null)) yield return $"{parentDef.defName}: an entry of skyGainByBand names no band";
    }
}

/// <summary>An antenna's standing-wave ratio on one band (Radio 0.97.0).</summary>
public class BandSwr
{
    public BandDef? band;
    public float swr = 1f;
}

/// <summary>An antenna's gain on one band (Radio 0.88.0).</summary>
public class BandGain
{
    public BandDef? band;
    public float gainDbi;
}

public class CompAntenna : ThingComp, IPhobosUpgradeNote, IPhobosTall
{
    public CompProperties_Antenna Props => (CompProperties_Antenna)props;

    // Radio 0.618.0 (HM411): the height its radio works by, with its taller pole or tower.
    Thing IPhobosTall.TallThing => parent;
    double IPhobosTall.TallMetres => RadioUpgrades.Figure(parent, RadioUpgrades.HeightMetres, Props.heightMetres);

    /// <summary>Whether it is there to be used (Radio 0.634.0): false for a stack's aerial whose upgrade is not fitted.</summary>
    public virtual bool Fitted => true;
    /// <summary>Whether its building has its height from this comp, and not from one of its own.</summary>
    protected virtual bool OwnHeight => true;
    /// <summary>Cable of its own between its building's foot and the antenna, beside the coax laid to it; none where the coax is all there is.</summary>
    public virtual FeedSegment? Riser => null;
    /// <summary>What soot on it costs each way, in dB.</summary>
    public virtual float SootDb => 0f;

    private readonly List<BandDef> bands = new();
    /// <summary>Which feeding <see cref="bands"/> was last filled for (1 as an upright, 2 otherwise; 0 for not yet): a cache, not saved,
    /// worked out again after any comp signal (an upgrade fitted or taken off) and at a spawn (Radio 0.580.0: the list was filled again at
    /// every read, thousands of times each round of the net).</summary>
    private byte bandsFor;

    private bool feedFlat;

    /// <summary>How a dipole with an upright feed is switched (Radio 0.167.0): as the upright, which it is until the player says otherwise, or as the dipole.</summary>
    public bool FeedSwitchedUpright => !feedFlat;

    /// <summary>Switches a dipole between its two feeds. The net works it in at once.</summary>
    public void SwitchFeed()
    {
        feedFlat = !feedFlat;
        RadioUpgrades.Notice(parent, CompPhobosBuildingUpgrades.ChangedSignal);
        if (parent.Spawned) parent.DirtyMapMesh(parent.Map);
        if (!feedFlat && Seen.Wants("radio.upright-feed", parent)) Seen.Note("radio.upright-feed", parent, "switched to the upright", parent.def.defName);
    }

    /// <summary>Radio 0.331.0: a mast built or loaded with the direction-finding array joins the sets that take bearings (a list, never a search).</summary>
    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        bandsFor = 0;
        DirectionFinding.MastChanged(parent);
        if (OwnHeight) TallThings.Join(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        DirectionFinding.MastChanged(parent);
        if (OwnHeight) TallThings.Leave(this, map);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref feedFlat, "PhobosAntenna_FeedFlat");
    }

    private static readonly CachedTexture FeedIcon = new("Phobos/Radio/Things/HfParts/HfAutoTuner");

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != RimWorld.Faction.OfPlayer || RadioUpgrades.Figure(parent, RadioUpgrades.UprightFeed, 0f) < 1f) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadio_UprightFeedLabel".Translate(),
            defaultDesc = "PhobosRadio_UprightFeedDesc".Translate(),
            icon = FeedIcon.Texture,
            isActive = () => FeedSwitchedUpright,
            toggleAction = SwitchFeed,
        };
    }

    /// <summary>What an upgrade would do to this antenna by the sky, in the player's words (Radio 0.167.0).</summary>
    public string? UpgradeNote(PhobosBuildingUpgradeDef def, UpgradeView without, UpgradeView with) => UI.AntennaText.UpgradeNote(this, without, with);

    /// <summary>Its gain toward the sky now, in dBi, or null: it does not look up, a roof is over it, or its mount has no power to turn it (Radio 0.155.0).</summary>
    public float? SkyGainDbi => Props.LooksUp && SkyFault == null ? Props.skyGainDbi : null;

    /// <summary>What keeps an antenna that looks up from hearing the sky, for the player, or null.</summary>
    public string? SkyFault => !Props.LooksUp || !parent.Spawned ? null
        : UnderRoof ? "PhobosRadioSky_UnderRoof".Translate().Resolve()
        : parent.GetComp<CompSkyMount>() is { HasPower: false } ? "PhobosRadioSky_NoPower".Translate().Resolve() : null;

    private bool UnderRoof
    {
        get
        {
            foreach (var cell in parent.OccupiedRect()) if (parent.Map.roofGrid.Roofed(cell)) return true;
            return false;
        }
    }

    /// <summary>The bands this antenna works: its own, and any its fitted upgrades add (Radio 0.49.0: the aviation antennas on a mast).</summary>
    public List<BandDef> Bands
    {
        get
        {
            // Fed as an upright, a dipole is one wire on its own band: any fan wires hang idle.
            bool upright = AntennaFigures.Now(this).FedUpright;
            byte wanted = upright ? (byte)1 : (byte)2;
            if (bandsFor != wanted)
            {
                if (upright)
                {
                    bands.Clear();
                    bands.AddRange(Props.bands);
                }
                else RadioUpgrades.BandsOf(parent, Props.bands, bands);
                bandsFor = wanted;
            }
            if (upright) return bands;
            if (bands.Count > Props.bands.Count && Seen.Wants("radio.aviation-bands", parent, "antenna"))
                Seen.Note("radio.aviation-bands", parent, bands.Count + " bands", "antenna");
            return bands;
        }
    }

    /// <summary>While selected, the map shows this antenna's coverage (Radio 0.2.0); the picture's own service does the work.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        if (!parent.Spawned || !Fitted || parent.Faction != RimWorld.Faction.OfPlayer) return;
        RadioCoverage.For(parent.Map).Show(parent);
        UI.RadioCoaxView.Draw(parent);
        // Radio 0.331.0: a mast's direction-finding array draws its bearings while it is selected.
        DirectionFinding.DrawFor(parent);
    }

    /// <summary>An upgrade fitted or taken off: the net and the picture work it in at once (Radio 0.4.0).</summary>
    public override void ReceiveCompSignal(string signal)
    {
        bandsFor = 0;
        RadioUpgrades.Notice(parent, signal);
        // Radio 0.331.0: a mast's direction-finding array joins or leaves the sets that take bearings.
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal) DirectionFinding.MastChanged(parent);
        // Radio 0.64.0: a dipole draws the mast its upgrade names, so its picture is printed again.
        if (parent is Building_PhobosDipole && parent.Spawned) parent.DirtyMapMesh(parent.Map);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return string.Empty;
        string line = RadioCoverage.For(parent.Map).InspectLine(parent) ?? string.Empty;
        // Radio 0.158.0: how noisy its place is, and whose noise it is.
        if (!Props.LooksUp) line = line.Length == 0 ? UI.NoiseText.Inspect(parent) : line + "\n" + UI.NoiseText.Inspect(parent);
        if (!Props.LooksUp) return line;
        string sky = SkyFault ?? "PhobosRadioSky_LooksUp".Translate().Resolve();
        return line.Length == 0 ? sky : line + "\n" + sky;
    }
}

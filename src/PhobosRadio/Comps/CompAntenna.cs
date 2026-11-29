using System.Collections.Generic;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio;

/// <summary>An antenna building: parameters, not a simulation, as the design says.</summary>
public class CompProperties_Antenna : CompProperties
{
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

public class CompAntenna : ThingComp
{
    public CompProperties_Antenna Props => (CompProperties_Antenna)props;

    private readonly List<BandDef> bands = new();

    /// <summary>The bands this antenna works: its own, and any its fitted upgrades add (Radio 0.49.0: the aviation antennas on a mast).</summary>
    public List<BandDef> Bands
    {
        get
        {
            RadioUpgrades.BandsOf(parent, Props.bands, bands);
            if (bands.Count > Props.bands.Count && Seen.Wants("radio.aviation-bands", parent, "antenna"))
                Seen.Note("radio.aviation-bands", parent, bands.Count + " bands", "antenna");
            return bands;
        }
    }

    /// <summary>While selected, the map shows this antenna's coverage (Radio 0.2.0); the picture's own service does the work.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        if (!parent.Spawned || parent.Faction != RimWorld.Faction.OfPlayer) return;
        RadioCoverage.For(parent.Map).Show(parent);
        UI.RadioCoaxView.Draw(parent);
    }

    /// <summary>An upgrade fitted or taken off: the net and the picture work it in at once (Radio 0.4.0).</summary>
    public override void ReceiveCompSignal(string signal)
    {
        RadioUpgrades.Notice(parent, signal);
        // Radio 0.64.0: a dipole draws the mast its upgrade names, so its picture is printed again.
        if (parent is Building_PhobosDipole && parent.Spawned) parent.DirtyMapMesh(parent.Map);
    }

    public override string CompInspectStringExtra() =>
        parent.Spawned ? RadioCoverage.For(parent.Map).InspectLine(parent) ?? string.Empty : string.Empty;
}

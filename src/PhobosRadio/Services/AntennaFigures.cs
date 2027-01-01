using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using RimWorld.Planet;

namespace Phobos.Radio.Services;

/// <summary>
/// What an antenna is with a set of upgrades on it (Radio 0.167.0): its height, how it lies, what it gains on each band and how it hears. The links read it as
/// the antenna stands, and the upgrades' window as it would be, so the two cannot tell the player different things.
/// </summary>
public readonly struct AntennaFigures
{
    /// <summary>What a dipole gains fed as an upright, in dBi, and how much more of the colony's noise it then hears, in dB: the inverted L's own two figures,
    /// as it is then the same antenna with its wire the other way about [authored].</summary>
    private const float UprightGainDbi = 0f, UprightNoiseExtraDb = 3f;
    /// <summary>The height those figures are for, in metres: the inverted L's own.</summary>
    private const float UprightOwnMetres = 10f;

    private readonly CompProperties_Antenna props;
    private readonly float gain, added, fanLoss, hearsOnlyGain;

    public float HeightMetres { get; }
    /// <summary>Its feed line runs as an upright now: it works its own band alone, low and far.</summary>
    public bool FedUpright { get; }
    public bool Horizontal { get; }
    public float NoiseExtraDb { get; }
    /// <summary>What wires laid under it add straight up, in dB.</summary>
    public float OverheadDb { get; }
    /// <summary>Its tuner stands at the antenna, so the cable sees no mismatch.</summary>
    public bool TunerAtAntenna { get; }
    /// <summary>A beam's width between half-power points and what it hears less behind; 0 for an antenna that is no beam.</summary>
    public float BeamWidthDegrees { get; }
    public float FrontToBackDb { get; }

    private AntennaFigures(CompAntenna antenna, UpgradeView view)
    {
        props = antenna.Props;
        HeightMetres = view.Figure(RadioUpgrades.HeightMetres, props.heightMetres);
        FedUpright = props.horizontal && view.Figure(RadioUpgrades.UprightFeed, 0f) >= 1f && antenna.FeedSwitchedUpright;
        Horizontal = props.horizontal && !FedUpright;
        NoiseExtraDb = FedUpright ? UprightNoiseExtraDb : props.noiseExtraDb;
        TunerAtAntenna = props.tunerAtAntenna || FedUpright;
        OverheadDb = Horizontal && view.Figure(RadioUpgrades.ReflectorWires, 0f) >= 1f
            ? (float)WireAntennaRule.ReflectorDb(antenna.parent.MapHeld?.Tile is { Valid: true } tile ? HfService.GroundAt(tile) : HfGround.Medium) : 0f;
        gain = FedUpright ? UprightGainDbi : view.Figure(RadioUpgrades.GainDbi, props.gainDbi);
        // Radio 0.194.0 (RU8): coils that lose nothing leave the hats nothing to save.
        added = view.Figure(RadioUpgrades.ColdCoils, 0f) >= 1f ? 0f : view.Figure(RadioUpgrades.GainAddedDb, 0f);
        added -= antenna.SootDb;
        fanLoss = view.Figure(RadioUpgrades.FanBandLossDb, 0f);
        // Radio 0.466.0: an aerial an upgrade adds for receive-only bands (the MF whip) has its own gain there; NaN with none.
        hearsOnlyGain = view.Figure(RadioUpgrades.ReceiveAerialGainDbi, float.NaN);
        CompProperties_Yagi? beam = antenna.parent.GetComp<CompYagi>()?.Props;
        BeamWidthDegrees = beam == null ? 0f : view.Figure(RadioUpgrades.BeamWidthDegrees, beam.halfPowerWidthDegrees);
        FrontToBackDb = beam == null ? 0f : view.Figure(RadioUpgrades.FrontToBackDb, beam.frontToBackDb);
    }

    public static AntennaFigures Now(CompAntenna antenna) => new(antenna, UpgradeView.Now(antenna.parent));

    public static AntennaFigures With(CompAntenna antenna, UpgradeView view) => new(antenna, view);

    /// <summary>Its gain on every band with no figure of its own, in dBi.</summary>
    public float GainDbi => gain + added;

    /// <summary>
    /// Its gain on a band, in dBi: its own figure there, a fan wire's a little under the dipole's (Radio 0.88.0), else the one gain; with what its improvements
    /// add, and what an upright wire gains by its height.
    /// </summary>
    public float GainOn(BandDef band)
    {
        float on = gain;
        if (!FedUpright)
        {
            if (fanLoss > 0f && !props.bands.Contains(band)) on = gain - fanLoss;
            if (band.upgradeHearsOnly && !float.IsNaN(hearsOnlyGain) && !props.bands.Contains(band)) on = hearsOnlyGain;
            foreach (BandGain entry in props.gainByBand) if (entry.band == band) on = entry.gainDbi;
        }
        double ownMetres = FedUpright ? UprightOwnMetres : props.uprightWire ? props.heightMetres : 0.0;
        if (ownMetres > 0.0 && ownMetres != HeightMetres) on += (float)WireAntennaRule.UprightGainDb(HeightMetres, ownMetres, band.centreMHz);
        return on + added;
    }

    /// <summary>What it sends toward a height above the horizon on an HF band, in dBi, with the ground under it.</summary>
    public double TowardDbi(BandDef band, double elevationDegrees) => GainOn(band)
        + Skywave.ElevationDb(Horizontal, HeightMetres, band.centreMHz, elevationDegrees) + WireAntennaRule.TowardDb(OverheadDb, elevationDegrees);
}

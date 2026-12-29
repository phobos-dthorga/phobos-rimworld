using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

public static partial class LinkBudgetService
{
    /// <summary>
    /// How much one end has to spare, in dB, as <paramref name="to"/> hears <paramref name="from"/> on one band <b>on a usual day</b> (Radio 0.608.0;
    /// docs/development/signals-intelligence-ledger.md): the same losses, antennas and need as every contact between tiles, in the sender's mode, with the usual sky's
    /// noise alone. No storm, flare, jammer, contest or neighbour's machine is in it, so a net's band and a message's hour come out the same whenever they are worked out,
    /// also after a load. Minus infinity where nothing carries. Ask it for another hour through <see cref="HfService.Ahead"/>.
    /// </summary>
    public static double UsualMarginDb(RelayNode from, RelayNode to, BandDef band, RadioRulesDef rules, double leastMetres)
    {
        if (band.Microwave || band.skyOnly || !WorldPlaces.SameLayer(from.Tile, to.Tile)) return double.NegativeInfinity;
        ModeDef mode = from.End.Mode;
        EndSide sending = from.End.Side(band), hearing = to.End.Side(band);
        double metres = System.Math.Max(leastMetres, WorldPlaces.TilesApart(from.Tile, to.Tile) * rules.metresPerWorldTile);
        double floor = NoiseFloor.TotalDbm(mode.bandwidthHz, to.End.NoiseFigureOn(band), double.NegativeInfinity);
        double loss, blocked = 0.0;
        if (band.path == BandPath.Hf)
        {
            double km = metres / rules.metresPerWorldTile * rules.hfMetresPerWorldTile / 1000.0;
            double? ground = HfService.GroundWaveDb(band, from.Tile, to.Tile, km, from.End.AntennaHeightMetres, to.End.AntennaHeightMetres, from.End.Horizontal, to.End.Horizontal);
            double? sky = HfService.SkywaveDb(band, from.Tile, to.Tile, km, from.End.AntennaHeightMetres, to.End.AntennaHeightMetres, from.End.Horizontal, to.End.Horizontal,
                from.End.OverheadDb, to.End.OverheadDb);
            if (ground is null && sky is null) return double.NegativeInfinity;
            loss = System.Math.Min(ground ?? double.PositiveInfinity, sky ?? double.PositiveInfinity);
            if (HfService.SkyNoiseDbm(band, to.Tile, mode.bandwidthHz) is { } noise) floor = Decibels.PowerSumDbm(floor, noise + to.End.NoiseToInputDb(band, hearing));
        }
        else
        {
            double heightA = from.End.AntennaHeightMetres + from.SiteMetres, heightB = to.End.AntennaHeightMetres + to.SiteMetres;
            double figure = metres <= Propagation.RadioHorizonMetres(heightA, heightB) ? WorldTerrain.Between(from.Tile, to.Tile, heightA, heightB, metres, rules).Figure
                : double.NegativeInfinity;
            WorldLosses(metres, band, heightA, heightB, figure, rules, out loss, out blocked);
        }
        return LinkMath.MarginDb(Inputs(sending, hearing, loss, blocked, floor, mode));
    }
}

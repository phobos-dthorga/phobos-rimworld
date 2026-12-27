using RimWorld;
using RimWorld.Planet;

namespace Phobos.Framework.Trade;

/// <summary>
/// A trader that is no town itself and sells at a town's prices (Framework 0.913.0; piece 9 of docs/development/world-industry-slice-4.md): a mine or a
/// farm of the town's, out on its land, and since Framework 0.936.0 a town's shop. D'thorga Signals and Society asks this for a trader it does not know, so a
/// mod's own trader takes a town's prices by answering it, with no reference to that mod; what is bought and sold there counts as that town's trade.
/// </summary>
public interface ITownPricedTrader : ITrader
{
    /// <summary>The town whose prices it sells at; null keeps the game's.</summary>
    Settlement? PricesOf { get; }
}

using RimWorld.Planet;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// A place that makes power for the lines beside other work of its own (Signals and Society 0.619.0; the first is a coal pit's power station, D'thorga Industry, docs/development/world/open-cut.md,
/// HM381): any mod's world object takes part by being one. The lines take what they need of it before any home sends, as from a place that only makes power.
/// <para><b>It tells the lines when it comes, goes or changes</b>: <see cref="WorldComponent_PhobosPowerLines.StationsChanged"/> as it is put on the map, taken off it, built or given up, and
/// <see cref="WorldComponent_PhobosPowerLines.Changed"/> when what it makes changes. Enemies who pull down power places leave it alone: what becomes of it is its own mod's to say.</para>
/// </summary>
public interface IPhobosPowerMaker
{
    PlanetTile Tile { get; }
    string LabelCap { get; }
    /// <summary>Whether it is built, so that it can make power at all.</summary>
    bool MakesPower { get; }
    /// <summary>What it makes now, in watts, whether anybody takes it or not.</summary>
    float PowerWatts { get; }
    /// <summary>What the lines take of it; written by the lines each time they are worked out.</summary>
    float PowerSends { set; get; }
}

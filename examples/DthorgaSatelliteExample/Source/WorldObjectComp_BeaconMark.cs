using RimWorld;
using RimWorld.Planet;
using Verse;

namespace DthorgaSatelliteExample;

/// <summary>The beacon's one part: how wide a ring it marks round the ground beneath it.</summary>
public class WorldObjectCompProperties_BeaconMark : WorldObjectCompProperties
{
    /// <summary>The ring's radius, in tiles.</summary>
    public int ringTiles = 2;

    public WorldObjectCompProperties_BeaconMark() => compClass = typeof(WorldObjectComp_BeaconMark);
}

/// <summary>
/// The beacon's one part, a comp on its world object: it marks the ground beneath it while the beacon is selected, and names it. It saves
/// nothing and does nothing each tick: the kit's base keeps the beacon over the tile beneath it, and this reads that tile.
/// </summary>
public class WorldObjectComp_BeaconMark : WorldObjectComp
{
    public WorldObjectCompProperties_BeaconMark Props => (WorldObjectCompProperties_BeaconMark)props;

    public override string CompInspectStringExtra() =>
        "DthorgaSatelliteExample_Beneath".Translate(Find.WorldGrid[parent.Tile].PrimaryBiome.LabelCap.Named("GROUND")).Resolve();

    public override void PostDrawExtraSelectionOverlays() => GenDraw.DrawWorldRadiusRing(parent.Tile, Props.ringTiles);
}

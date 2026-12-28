using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Sea;

/// <summary>
/// The watch a coastal town keeps on its own water (Framework 0.974.0; WM22 in docs/development/strategic-submarine-world.md): an array on the sea bed off its coast, one more
/// listener of the finding sums, and eyes on the shore for a boat on the surface. Towns of industrial level and up keep one, and so do the colony's own coastal homes. It
/// hears only what is in that town's water, and only what a side sends to sea to hide or to fight: the coasters come and go as they please.
/// <para>Cost: with each hourly look, one array read for each such vessel at sea. Only one in somebody's water makes a listener.</para>
/// </summary>
public static class ShoreWatch
{
    static readonly HashSet<int> watching = new();

    /// <summary>Called once, as the world part starts.</summary>
    internal static void Register() => SeaFinding.AddWatches(Watches);

    /// <summary>Whether a faction's towns keep a watch: people with industry. The colony's homes do.</summary>
    static bool Keeps(Faction faction) => faction.IsPlayer || faction is { defeated: false, Hidden: false } && faction.def.humanlikeFaction && faction.def.techLevel >= TechLevel.Industrial;

    /// <summary>The town whose own water a tile is, where it stands on the coast itself; null elsewhere, and for a town inland that only holds the shore.</summary>
    public static Settlement? TownOf(PlanetTile tile) =>
        Territory.TownAt(tile) is Settlement { Destroyed: false } town && Find.World.CoastDirectionAt(town.Tile).IsValid ? town : null;

    static IEnumerable<SeaListener> Watches(IReadOnlyList<SeaVessel> vessels)
    {
        if (!Territory.On) yield break;
        ForeignWaterFigures f = ForeignWaters.F;
        watching.Clear();
        foreach (SeaVessel vessel in vessels)
            if (Over(vessel) is { } town && watching.Add(town.ID))
                yield return new SeaListener(town.Tile, f.arrayDepthMetres, f.arrayGainDb, f.thresholdDb, double.NegativeInfinity, town.Faction, Known.Of(town), town, town.LabelCap, town);
    }

    /// <summary>The town that keeps watch over the water a vessel is in, or null: nobody's water, her own side's, or a town that keeps none.</summary>
    static Settlement? Over(SeaVessel vessel) =>
        vessel.Thing != null && vessel.Tile.Valid && Territory.HolderAt(vessel.Tile) is { } holder && holder != vessel.Faction && Keeps(holder) ? TownOf(vessel.Tile) : null;

    /// <summary>Eyes on the shore, with each hourly look: they know a boat on the surface for what she is, and nobody aboard can tell.</summary>
    internal static void LookOut(IReadOnlyList<SeaVessel> vessels)
    {
        if (!Territory.On) return;
        foreach (SeaVessel vessel in vessels)
            if (vessel.DepthMetres <= 0 && Over(vessel) is { } town && SeaFinding.Sees(town.Tile, vessel.Tile, SeaFinding.CoastEyeMetres))
                KnownArms.Locate(town.Faction, vessel.Thing, KnowledgeDefOf.PhobosFramework_WaySeenAtSea, told: false);
    }
}

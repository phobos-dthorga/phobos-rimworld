using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Lying at anchor off a coast (the strategic submarine, SB11; working boats, WB39's first step; docs/development/strategic-submarine-hull.md,
/// "Her berth and anchoring"). Where a coast cannot take a hull, or her crew would rather not go in, a convoy of boats stopped on the sea beside a
/// coast lies at anchor there: a place on the world map her people leave and come back to, with her crew aboard. A ship's boat split off the convoy,
/// or a helicopter, is the way ashore, since a boat's crew cannot walk off the sea. The town whose bay it is sees her come and go. It takes nothing
/// away, so it has no setting (designs.md). Saved on the convoy's own comp (<see cref="WorldObjectComp_PhobosVehicleCaravan"/>).
/// </summary>
public static class Anchorage
{
    static readonly List<PlanetTile> beside = new();

    /// <summary>Whether this tile is sea with land beside it: a coast to lie off.</summary>
    public static bool OffACoast(PlanetTile tile)
    {
        if (!tile.Valid || Find.WorldGrid[tile] is not { WaterCovered: true }) return false;
        beside.Clear();
        Find.WorldGrid.GetTileNeighbors(tile, beside);
        return beside.Any(static n => Find.WorldGrid[n] is { WaterCovered: false });
    }

    /// <summary>The town whose bay this is: of any side but the player's, on a coast, on a tile beside this one; null if none.</summary>
    public static Settlement? BayOf(PlanetTile tile)
    {
        Settlement? nearest = null;
        float best = float.MaxValue;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction == null || town.Faction.IsPlayer || town.Destroyed) continue;
            float apart = WorldPlaces.TilesApart(town.Tile, tile);
            if (apart > BayTiles || apart >= best || !Find.World.CoastDirectionAt(town.Tile).IsValid) continue;
            nearest = town;
            best = apart;
        }
        return nearest;
    }

    /// <summary>How far from a town's own tile its bay reaches, in tiles [A]: the tile beside it, with a little over for the globe's uneven tiles.</summary>
    public const float BayTiles = 1.5f;

    /// <summary>Why this convoy cannot lie at anchor here, or null. Only boats: a truck aboard has nowhere to go.</summary>
    public static string? Refusal(VehicleCaravan caravan)
    {
        if (VehicleMotion.Moving(caravan)) return "PhobosAnchor_Moving".Translate().Resolve();
        if (caravan.VehiclesListForReading.Any(v => !Moorings.IsBoat(v))) return "PhobosAnchor_NotOnlyBoats".Translate().Resolve();
        if (!OffACoast(caravan.Tile)) return "PhobosAnchor_NoCoast".Translate().Resolve();
        return null;
    }

    static string Names(VehicleCaravan caravan) => string.Join(", ", caravan.VehiclesListForReading.Where(Moorings.IsBoat).Select(static b => b.LabelShort));

    /// <summary>She lets go her anchor here; the town whose bay it is sees her.</summary>
    public static void LetGo(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan comp)
    {
        if (Refusal(caravan) != null || comp.Anchored) return;
        Settlement? town = BayOf(caravan.Tile);
        comp.Anchored = true;
        comp.AnchorTile = caravan.Tile;
        comp.AnchorBay = town;
        string names = Names(caravan);
        if (Seen.Wants("vehicles.anchor.let-go", caravan.VehiclesListForReading.FirstOrDefault(), town != null ? "bay" : "coast"))
            Seen.Note("vehicles.anchor.let-go", caravan.VehiclesListForReading.FirstOrDefault(), names, town != null ? "bay" : "coast");
        string text = town != null
            ? "PhobosAnchor_LetGoBay".Translate(names.Named("BOATS"), town.LabelCap.Named("TOWN")).Resolve()
            : "PhobosAnchor_LetGo".Translate(names.Named("BOATS")).Resolve();
        Messages.Message(text, caravan, MessageTypeDefOf.TaskCompletion, false);
    }

    /// <summary>She weighs anchor: by the player's order, or because her convoy is under way again (<see cref="Look"/>).</summary>
    public static void Weigh(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan comp, bool sailed)
    {
        if (!comp.Anchored) return;
        Settlement? town = comp.AnchorBay;
        comp.Anchored = false;
        comp.AnchorTile = PlanetTile.Invalid;
        comp.AnchorBay = null;
        string names = Names(caravan);
        if (Seen.Wants("vehicles.anchor.weighed", caravan.VehiclesListForReading.FirstOrDefault(), sailed ? "sailed" : "order"))
            Seen.Note("vehicles.anchor.weighed", caravan.VehiclesListForReading.FirstOrDefault(), names, sailed ? "sailed" : "order");
        string text = town is { Destroyed: false }
            ? "PhobosAnchor_WeighedBay".Translate(names.Named("BOATS"), town.LabelCap.Named("TOWN")).Resolve()
            : "PhobosAnchor_Weighed".Translate(names.Named("BOATS")).Resolve();
        Messages.Message(text, caravan, MessageTypeDefOf.SilentInput, false);
    }

    /// <summary>At the convoy's rare look: a convoy that is under way, or no longer where it let go, has weighed anchor.</summary>
    public static void Look(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan comp)
    {
        if (!comp.Anchored) return;
        if (VehicleMotion.Moving(caravan) || caravan.Tile != comp.AnchorTile) Weigh(caravan, comp, sailed: true);
    }

    /// <summary>The convoy's line while it lies at anchor: where, and the way ashore.</summary>
    public static string? Line(WorldObjectComp_PhobosVehicleCaravan comp)
    {
        if (!comp.Anchored) return null;
        return comp.AnchorBay is { Destroyed: false } town
            ? "PhobosAnchor_InspectBay".Translate(town.LabelCap.Named("TOWN")).Resolve()
            : "PhobosAnchor_Inspect".Translate().Resolve();
    }
}

/// <summary>The buttons on a convoy of boats (SB11): lie at anchor, or weigh anchor while she lies there. Presentation only.</summary>
public static class AnchorGizmos
{
    static readonly Texture2D LetGoIcon = KitIcons.Get("Phobos/Framework/UI/Sea/LieAtAnchor");
    static readonly Texture2D WeighIcon = KitIcons.Get("Phobos/Framework/UI/Sea/WeighAnchor");

    public static IEnumerable<Gizmo> For(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan comp)
    {
        // Hidden on a convoy with no boat: gear the convoy lacks (designs.md, "What is possible stays in view").
        if (caravan.Faction != Faction.OfPlayer || !caravan.VehiclesListForReading.Any(Moorings.IsBoat)) yield break;
        // Weigh anchor only while at anchor, Lie at anchor otherwise: a state and its partner (designs.md).
        if (comp.Anchored)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosAnchor_WeighGizmo".Translate(),
                defaultDesc = "PhobosAnchor_WeighGizmoDesc".Translate(),
                icon = WeighIcon,
                action = () => Anchorage.Weigh(caravan, comp, sailed: false),
            };
            yield break;
        }
        var letGo = new Command_Action
        {
            defaultLabel = "PhobosAnchor_Gizmo".Translate(),
            defaultDesc = "PhobosAnchor_GizmoDesc".Translate(),
            icon = LetGoIcon,
            action = () => Anchorage.LetGo(caravan, comp),
        };
        if (Anchorage.Refusal(caravan) is { } why) letGo.Disable(why);
        yield return letGo.In(BarFamilyDefOf.PhobosBar_Business, "boat.anchor");
    }
}

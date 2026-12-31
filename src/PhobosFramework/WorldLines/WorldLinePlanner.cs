using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// Planning a line on the world map (Framework 0.455.0; RP1; the owner's card: "Plan a route, then lay it"; for any kind of line since 0.853.0): the route to the tile under the mouse is drawn with what it takes; a
/// click says the whole of it, with each thing it could be laid with, and lets the player plan it, or go on from there to steer it. Presentation only: the <see cref="IWorldLineNet"/> decides.
/// </summary>
public static class WorldLinePlanner
{
    static readonly List<PlanetTile> settled = new();
    static PlanetTile lookedAt = PlanetTile.Invalid;
    static List<PlanetTile>? leg;
    static string label = "";

    /// <summary>Lets the player choose where a line goes from here.</summary>
    public static void Begin(IWorldLineNet net, PlanetTile from)
    {
        settled.Clear();
        settled.Add(from);
        Pick(net);
    }

    /// <summary>The best route to a place from the nearest of these, or of the standing line's ends, with nothing to pick.</summary>
    public static void PlanTo(IWorldLineNet net, PlanetTile to, IEnumerable<PlanetTile> from)
    {
        List<PlanetTile> starts = net.AllStretches.Where(static stretch => stretch.built).SelectMany(static stretch => new[] { stretch.a, stretch.b }).Concat(from)
            .Where(tile => WorldPlaces.SameLayer(tile, to)).Distinct().OrderBy(tile => WorldPlaces.TilesApart(tile, to)).ToList();
        if (starts.Count == 0 || WorldLineRoutes.Between(net.Kind, starts[0], to) is not { } way) NoRoute(net);
        else Show(net, way);
    }

    static void NoRoute(IWorldLineNet net) => Messages.Message(net.Kind.Texts.Of("NoRoute"), MessageTypeDefOf.RejectInput, historical: false);

    static void Pick(IWorldLineNet net)
    {
        (lookedAt, leg) = (PlanetTile.Invalid, null);
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target => Picked(net, target), canTargetTiles: true, mouseAttachment: net.Kind.pictures.Plan, closeWorldTabWhenFinished: false, onUpdate: () => Draw(net.Kind.look.Choosing),
            extraLabelGetter: target => Look(net, target.Tile), canSelectTarget: null, originForClosest: null, showCancelButton: true);
    }

    static string Look(IWorldLineNet net, PlanetTile tile)
    {
        if (tile == lookedAt) return label;
        (lookedAt, leg, label) = (tile, null, "");
        if (!tile.Valid || tile == settled[settled.Count - 1]) return label;
        leg = WorldLineRoutes.Between(net.Kind, settled[settled.Count - 1], tile);
        if (leg == null) return label = net.Kind.Texts.Of("NoRoute");
        WorldLineFigures figures = net.Figures(settled.Concat(leg.Skip(1)).ToList(), net.Materials[0]);
        label = net.Kind.Texts.Of("LookAt", figures.Tiles.Named("TILES"), WorldLineTexts.Cost(figures.Cost).Named("COST"));
        return net.RouteRefusal(figures) is { } why ? label += "\n" + why : label;
    }

    static void Draw(Material line)
    {
        Draw(settled, line);
        if (leg != null) Draw(leg, line);
    }

    static void Draw(List<PlanetTile> way, Material line)
    {
        for (int i = 1; i < way.Count; i++)
        {
            Vector3 a = Find.WorldGrid.GetTileCenter(way[i - 1]), b = Find.WorldGrid.GetTileCenter(way[i]);
            KitGlobe.Segment(a + a.normalized * 0.08f, b + b.normalized * 0.08f, line, 1.2f);
        }
    }

    static bool Picked(IWorldLineNet net, GlobalTargetInfo target)
    {
        Look(net, target.Tile);
        if (leg == null)
        {
            NoRoute(net);
            return false;
        }
        settled.AddRange(leg.Skip(1));
        Show(net, settled.ToList());
        return true;
    }

    /// <summary>The whole route in words, and what can be done with it.</summary>
    static void Show(IWorldLineNet net, List<PlanetTile> route)
    {
        WorldLineTexts texts = net.Kind.Texts;
        List<(PhobosWorldLineMaterialDef Material, WorldLineFigures Figures)> choices = net.Materials.Select(material => (material, net.Figures(route, material))).ToList();
        var node = new DiaNode(net.RouteText(route, choices));
        if (choices[0].Figures.Tiles > 0 && net.RouteRefusal(choices[0].Figures) == null)
            foreach ((PhobosWorldLineMaterialDef material, WorldLineFigures _) in choices)
                node.options.Add(new DiaOption(texts.Of("RoutePlan", material.label.Named("WIRE"))) { resolveTree = true, action = () => Plan(net, route, material) });
        node.options.Add(new DiaOption(texts.Of("RouteGoOn"))
        {
            resolveTree = true,
            action = () =>
            {
                settled.Clear();
                settled.AddRange(route);
                Pick(net);
            },
        });
        node.options.Add(new DiaOption(texts.Of("RouteDrop")) { resolveTree = true });
        Find.WindowStack.Add(new Dialog_NodeTree(node, delayInteractivity: false, radioMode: false, texts.Of("RouteTitle")));
    }

    static void Plan(IWorldLineNet net, List<PlanetTile> route, PhobosWorldLineMaterialDef material)
    {
        int planned = net.Plan(route, material);
        Messages.Message(net.Kind.Texts.Of("Planned", planned.Named("TILES")), new GlobalTargetInfo(route[0]), MessageTypeDefOf.TaskCompletion, historical: false);
        net.Planned(planned, material);
    }
}

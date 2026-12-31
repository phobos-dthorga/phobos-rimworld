using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.WorldLines;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Belts;

/// <summary>What a conveyor across the world map carries (D'thorga Industry 0.17.0; docs/development/world/open-cut.md, HM384). Goes on its <see cref="PhobosWorldLineDef"/>. All authored.</summary>
public class PhobosWorldBelt : DefModExtension
{
    /// <summary>What a belt over flat ground carries in a day, in kilograms.</summary>
    public float perDay = 8000f;
    /// <summary>The part of it over flat ground, small hills, large hills and mountains, by the steepest tile on the way.</summary>
    public List<float> slopes = new() { 1f, 0.8f, 0.6f, 0.35f };
    /// <summary>The most tiles from the pit to where it tips out.</summary>
    public int mostTiles = 10;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (perDay <= 0f || mostTiles < 1) yield return "a belt needs perDay above 0 and mostTiles of at least 1";
        if (slopes.Count == 0 || slopes.Exists(static share => share is <= 0f or > 1f)) yield return "a belt's slopes must be above 0 and not above 1";
    }
}

/// <summary>
/// A conveyor from a pit to a tipping house (D'thorga Industry 0.17.0; HM384 and HM385): what lies at the pit's loading place comes home by the hour, as much as the steepest tile lets over, what the pit can
/// spare and what there is room for. The belt itself holds nothing, a simplification: it either brings or stands still, so a cut one spills nothing.
/// <para><b>Cost</b>: once a game hour while there is a belt: one search along it from each tipping house.</para>
/// </summary>
public class WorldBeltWorker : WorldLineWorker
{
    static readonly PhobosWorldBelt usual = new();

    public PhobosWorldBelt Figures => Kind.GetModExtension<PhobosWorldBelt>() ?? usual;

    /// <summary>Every kind of belt there is.</summary>
    public static IEnumerable<PhobosWorldLineDef> Kinds => WorldComponent_PhobosWorldLines.Kinds.Where(static kind => typeof(WorldBeltWorker).IsAssignableFrom(kind.workerClass));

    IEnumerable<CompPhobosBeltHead> Heads => Find.Maps.SelectMany(static map => MapRegistry<CompPhobosBeltHead>.On(map)).Where(head => head.Props.line == Kind).OrderBy(static head => head.parent.thingIDNumber);

    /// <summary>Spoken of once a tipping house stands: a pit has a button of its own for it.</summary>
    public override bool Offered => Find.Maps.Exists(map => MapRegistry<CompPhobosBeltHead>.On(map).Any(head => head.Props.line == Kind));

    static int Steep(WorldStretch stretch) => System.Math.Max(WorldLineRoutes.Steepness(stretch.a), WorldLineRoutes.Steepness(stretch.b));

    static NamedArgument Much(double kilograms) => PitWords.Tonnes(kilograms).Named("AMOUNT");

    // ---- What it brings ----

    public override void Hour()
    {
        List<CompPhobosBeltHead> heads = Heads.ToList();
        if (heads.Count == 0) return;
        PhobosWorldBelt f = Figures;
        var nodes = new Dictionary<PlanetTile, int>();
        int Node(PlanetTile tile)
        {
            if (!nodes.TryGetValue(tile, out int node)) nodes[tile] = node = nodes.Count;
            return node;
        }
        List<BeltSpan> spans = Net.All.Where(static stretch => stretch.Live).Select(stretch => new BeltSpan { A = Node(stretch.a), B = Node(stretch.b), Steep = Steep(stretch) }).ToList();
        List<WorldObject_PhobosPit> pits = Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosPit>().Where(pit => nodes.ContainsKey(pit.Tile)).ToList();
        foreach (CompPhobosBeltHead head in heads)
        {
            Dictionary<int, List<BeltSpan>> ways = nodes.TryGetValue(head.Tile, out int home) ? BeltRule.Ways(home, spans) : new();
            head.Take(this, pits.Where(pit => ways.ContainsKey(nodes[pit.Tile])).Select(pit => (pit, ways[nodes[pit.Tile]])).OrderBy(static one => one.Item2.Count).ToList(), f);
        }
    }

    // ---- What it says ----

    double PerDay(IEnumerable<WorldStretch> way) => BeltRule.PerDay(Figures.perDay, way.Select(Steep), Figures.slopes);

    public override string? RouteRefusal(WorldLineFigures figures) =>
        figures.Way.Count > Figures.mostTiles ? Kind.Texts.Of("RouteTooLong", figures.Way.Count.Named("TILES"), Figures.mostTiles.Named("MOST")) : null;

    public override string MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures) =>
        Kind.Texts.Of("BeltRoute", material.LabelCap.Named("WIRE"), WorldLineTexts.Cost(figures.Cost).Named("COST"), Much(PerDay(figures.Way)));

    public override IEnumerable<string> RouteNotes(WorldLineFigures figures)
    {
        yield return Kind.Texts.Of("BeltRouteEnds");
    }

    public override WorldLineTile? Tile(WorldLineRun<WorldStretch> run) => new(Kind.Texts.Of("BeltTile"), Kind.Texts.Of("BeltTileValue", Much(PerDay(run.Stretches))), Kind.Texts.Of("BeltTileTip"));
}

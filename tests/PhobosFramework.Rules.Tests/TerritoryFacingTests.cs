using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Fronts and tension on land (TE17): which towns' land faces which, fronts set by it, and the border part by shared edges.</summary>
public class TerritoryFacingTests
{
    static readonly TerritoryFigures F = new() { fillWidth = 0, encloseGround = false, narrowSeaWidth = 0 };  // the facing of land before TE18's sharing of gaps

    /// <summary>A line of nodes, each beside the one before and after: land unless named impassable.</summary>
    static TerritoryGraph Line(int count, IEnumerable<int>? blocked = null)
    {
        var beside = new List<int[]>();
        for (int n = 0; n < count; n++)
            beside.Add(new[] { n - 1, n + 1 }.Where(x => x >= 0 && x < count).ToArray());
        var ground = Enumerable.Repeat(TerritoryGround.Land, count).ToArray();
        foreach (int b in blocked ?? Enumerable.Empty<int>()) ground[b] = TerritoryGround.Impassable;
        return TerritoryGraph.From(beside, Enumerable.Repeat(1f, count).ToArray(), ground);
    }

    static TerritorySeed Seed(int node, int holder, float reach = 1f, int age = 0) => new(node, holder, holder, age, reach);

    static TerritoryFacing Facing(TerritoryGraph graph, int wildSteps, params TerritorySeed[] seeds) =>
        TerritoryRule.Facing(graph, TerritoryRule.Spread(graph, seeds, F), wildSteps);

    [Fact]
    public void LandThatTouchesFaces()
    {
        // Each holds itself and one node either way: 3 to 5 and 6 to 8 touch at one edge.
        TerritoryFacing facing = Facing(Line(12), 0, Seed(4, 1), Seed(7, 2));
        Assert.True(facing.Faces(0, 1));
        Assert.Equal(1, facing.Between(1, 0));
        Assert.Equal(1, facing.BorderOf(2, 1));
    }

    [Fact]
    public void LandFacesAcrossSixStepsOfNobodysLandAndNoMore()
    {
        // 0 to 2 against 9 to 11: six nodes of nobody's land between (3 to 8).
        Assert.True(Facing(Line(20), 6, Seed(1, 1), Seed(10, 2)).Faces(0, 1));
        // 0 to 2 against 10 to 12: seven between.
        Assert.False(Facing(Line(20), 6, Seed(1, 1), Seed(11, 2)).Faces(0, 1));
    }

    [Fact]
    public void WithNoWildStepsOnlyTouchingLandFaces()
    {
        Assert.False(Facing(Line(20), 0, Seed(1, 1), Seed(6, 2)).Faces(0, 1));
    }

    [Fact]
    public void ImpassableGroundCarriesNoFacing()
    {
        Assert.False(Facing(Line(20, blocked: new[] { 5 }), 6, Seed(1, 1), Seed(10, 2)).Faces(0, 1));
    }

    [Fact]
    public void AWayAcrossWildLandCountsOnceForThePair()
    {
        // Both ways find the one edge; the pair keeps the more of the two, not their sum.
        TerritoryFacing facing = Facing(Line(20), 6, Seed(1, 1), Seed(10, 2));
        Assert.Equal(1, facing.Between(0, 1));
        Assert.Equal(1, facing.BorderOf(1, 2));
    }

    [Fact]
    public void TwoTownsOfOneHolderFaceButShareNoBorder()
    {
        TerritoryFacing facing = Facing(Line(12), 0, Seed(4, 1), Seed(7, 1, age: 1));
        Assert.True(facing.Faces(0, 1));
        Assert.Empty(facing.Holders);
    }

    [Fact]
    public void AHoldersBorderSumsItsTownsFacing()
    {
        // Holder 1's two towns each touch holder 2's town in the middle.
        TerritoryFacing facing = Facing(Line(12), 0, Seed(1, 1), Seed(4, 2), Seed(7, 1, age: 1));
        Assert.Equal(2, facing.BorderOf(1, 2));
    }

    [Fact]
    public void ATownIsNeverItsOwnFacing() => Assert.False(Facing(Line(12), 6, Seed(4, 1)).Faces(0, 0));

    // ---- Fronts by land ----

    static readonly WorldWarFigures W = new();

    [Fact]
    public void TownsThatDoNotFaceMakeNoFrontHoweverNear()
    {
        var towns = new[] { new FrontTown(1, 1, 100, false), new FrontTown(2, 2, 100, false) };
        WorldWarRule.Fronts(towns, static (_, _) => 5f, static _ => 0f, W, out int fronts, faces: static (_, _) => false);
        Assert.Equal(0, fronts);
    }

    [Fact]
    public void TownsThatFaceMakeAFrontEvenBeyondTheStrengthsReach()
    {
        var towns = new[] { new FrontTown(1, 1, 100, false), new FrontTown(2, 2, 100, false) };
        List<FrontFall> falls = WorldWarRule.Fronts(towns, static (_, _) => W.frontTiles + 10, static _ => 0f, W, out int fronts, faces: static (_, _) => true);
        Assert.Equal(2, fronts);
        // No strength reaches from beyond frontTiles, so neither falls.
        Assert.Empty(falls);
    }

    [Fact]
    public void StrengthStillReachesAFrontByDistanceFromTownsThatDoNotFace()
    {
        // Town 0 faces only town 1; town 2, of the same side as 1 and as near, adds its strength to the attack all the same.
        var towns = new[] { new FrontTown(1, 1, 100, false), new FrontTown(2, 2, 100, false), new FrontTown(2, 2, 100, false) };
        List<FrontFall> falls = WorldWarRule.Fronts(towns, static (_, _) => 0f, static _ => 0f, W, out int fronts,
            faces: static (a, b) => a + b == 1);
        Assert.Contains(falls, fall => fall.Town == 0 && fall.Attack == 200);
    }

    [Fact]
    public void WithoutFacingTheFrontIsByDistanceAsBefore()
    {
        var towns = new[] { new FrontTown(1, 1, 100, false), new FrontTown(2, 2, 100, false) };
        WorldWarRule.Fronts(towns, static (_, _) => 5f, static _ => 0f, W, out int fronts);
        Assert.Equal(2, fronts);
    }

    // ---- The border part by land ----

    static readonly WarFigures Wars = new();

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(30, 0.5)]
    [InlineData(60, 1.0)]
    [InlineData(500, 1.0)]
    [InlineData(-4, 0.0)]
    public void TheBorderIsFullAtSixtyEdges(int edges, double share) => Assert.Equal(share, WarTensionRule.BorderByLand(edges, Wars), 6);

    // ---- A world tile as ground ----

    [Fact]
    public void ATilesGroundIsAsTheGameCountsIt()
    {
        Assert.Equal(TerritoryGround.Water, WorldTileGroundRule.Ground(true, false, 1));
        Assert.Equal(TerritoryGround.Impassable, WorldTileGroundRule.Ground(false, true, 1));
        Assert.Equal(TerritoryGround.Impassable, WorldTileGroundRule.Ground(false, false, WorldTileGroundRule.ImpassableHills));
        Assert.Equal(TerritoryGround.Land, WorldTileGroundRule.Ground(false, false, 4));
    }

    [Theory]
    [InlineData(1, 0f)]
    [InlineData(2, 0.5f)]
    [InlineData(3, 1.5f)]
    [InlineData(4, 3f)]
    public void HillsAddTheGamesOwnFigures(int hills, float added) => Assert.Equal(2f + added, WorldTileGroundRule.Cost(2f, hills));

    [Fact]
    public void ATileWithNoBiomeCostsOne() => Assert.Equal(1f, WorldTileGroundRule.Cost(null, 1));
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Sea lanes, living region LR40 (docs/development/living-region.md, section H).</summary>
public class SeaLaneRuleTests
{
    [Fact]
    public void OpenDeepWaterCostsOne() => Assert.Equal(SeaLaneRule.OpenWaterCost, SeaLaneRule.EnterCost(0, 500));

    [Fact]
    public void ShoreAndShallowsCostMore()
    {
        Assert.Equal(1.0 + 2 * SeaLaneRule.ShoreCost, SeaLaneRule.EnterCost(2, 500));
        Assert.Equal(1.0 + SeaLaneRule.ShallowCost, SeaLaneRule.EnterCost(0, 20));
        Assert.True(SeaLaneRule.EnterCost(3, 20) > SeaLaneRule.EnterCost(0, 500));
        Assert.Equal(SeaLaneRule.OpenWaterCost, SeaLaneRule.EnterCost(-1, 500));
    }

    [Fact]
    public void OnlyShortLanesAreSailed()
    {
        Assert.False(SeaLaneRule.Sailable(0));
        Assert.True(SeaLaneRule.Sailable(1));
        Assert.True(SeaLaneRule.Sailable(SeaLaneRule.MostWaterTiles));
        Assert.False(SeaLaneRule.Sailable(SeaLaneRule.MostWaterTiles + 1));
    }

    /// <summary>
    /// A strip of sea three rows deep along a coast (row 0 against the land, rows 1 and 2 open and deep). A lane from one end of the shore row to
    /// the other leaves the shore and keeps to open water, as LR40 asks, coming back in only at the far port.
    /// </summary>
    [Fact]
    public void ALaneKeepsOffTheShore()
    {
        const int width = 12, rows = 3;
        int Id(int x, int y) => y * width + x;
        IEnumerable<int> Beside(int id)
        {
            int x = id % width, y = id / width;
            if (x > 0) yield return Id(x - 1, y);
            if (x < width - 1) yield return Id(x + 1, y);
            if (y > 0) yield return Id(x, y - 1);
            if (y < rows - 1) yield return Id(x, y + 1);
        }
        double Enter(int id) => id / width == 0 ? SeaLaneRule.EnterCost(1, 30) : SeaLaneRule.EnterCost(0, 500);
        int from = Id(0, 0), to = Id(width - 1, 0);
        List<int>? lane = TileRouteRule.Find(from, to, Beside, Enter, id => System.Math.Abs(id % width - (width - 1)) + id / width, SeaLaneRule.MostLooked);
        Assert.NotNull(lane);
        Assert.Equal(from, lane![0]);
        Assert.Equal(to, lane[^1]);
        // Only the two ends lie along the shore; the rest is out on the open rows.
        Assert.Equal(2, lane.Count(id => id / width == 0));
        Assert.True(SeaLaneRule.Sailable(lane.Count));
    }
}

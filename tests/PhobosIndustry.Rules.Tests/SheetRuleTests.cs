using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>Survey sheets bought and sold (D'thorga Industry 0.23.0; PR12).</summary>
public class SheetRuleTests
{
    [Theory]
    [InlineData(60, 1000, 60)]
    [InlineData(60, 359, 59)]
    [InlineData(60, 5, 0)]
    [InlineData(0, 1000, 0)]
    [InlineData(10, -3, 0)]
    public void A_town_pays_for_as_many_tiles_as_it_has_silver_for(int tiles, int silver, int paid) => Assert.Equal(paid, SheetRule.PaidFor(tiles, silver));

    [Fact]
    public void Nobody_makes_silver_by_carrying_one_tile_from_a_town_to_the_next() => Assert.True(SheetRule.SellTile < SheetRule.BuyTile);

    [Fact]
    public void A_sheet_of_more_ground_is_longer_on_the_air() => Assert.True(SheetRule.Kilobytes(60) > SheetRule.Kilobytes(3) && SheetRule.Kilobytes(0) > 0f);
}

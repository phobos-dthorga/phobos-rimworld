using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What is asked of towns by mail (Radio 0.191.0).</summary>
public class AskedRuleTests
{
    const long Day = 60000;

    [Fact]
    public void An_order_keeps_its_day_though_it_waited_for_its_hour()
    {
        Assert.Equal(107 * Day, AskedRule.NextAt(100 * Day, 100 * Day, 7, Day));
        Assert.Equal(107 * Day, AskedRule.NextAt(100 * Day, 101 * Day, 7, Day));
        // One held up for six days is not sent again the next.
        Assert.Equal(106 * Day + 7 * Day / 2, AskedRule.NextAt(100 * Day, 106 * Day, 7, Day));
    }

    [Fact]
    public void Prices_are_old_once_the_town_has_new_stock()
    {
        Assert.Equal(PriceAge.Fresh, AskedRule.AgeOf(30 * Day, 29 * Day));
        Assert.Equal(PriceAge.Old, AskedRule.AgeOf(30 * Day, 30 * Day));
        Assert.Equal(PriceAge.Fresh, AskedRule.AgeOf(0, 30 * Day));
    }

    [Fact]
    public void The_best_price_is_the_least_to_buy_at_and_the_most_to_sell_at()
    {
        float[] prices = { 0f, 4f, 2.5f, 6f };
        Assert.Equal(2, AskedRule.Best(prices, buying: true));
        Assert.Equal(3, AskedRule.Best(prices, buying: false));
        Assert.Equal(-1, AskedRule.Best(new[] { 0f, 4f }, buying: true));
        Assert.Equal(-1, AskedRule.Best(new[] { 4f, 4f }, buying: false));
        Assert.Equal(-1, AskedRule.Best(new float[0], buying: true));
    }

    [Fact]
    public void A_week_begins_at_midnight_and_has_a_look_every_two_hours()
    {
        long now = 200 * Day + 15000, midnight = AskedRule.Midnight(now, 6.0);
        Assert.Equal(200 * Day, midnight);
        Assert.Equal(midnight + 2500, AskedRule.TickOf(midnight, 0));
        Assert.Equal(midnight + Day + 2500, AskedRule.TickOf(midnight, AskedRule.Slots));
        Assert.True(AskedRule.TickOf(midnight, AskedRule.Looks - 1) < midnight + 7 * Day);
    }

    [Fact]
    public void The_longest_stretch_is_found_from_now_on()
    {
        var looks = Enumerable.Repeat(HfCarry.None, 12).ToArray();
        for (int i = 0; i < 4; i++) looks[i] = HfCarry.Speech;
        looks[6] = looks[7] = HfCarry.Speech;
        looks[8] = HfCarry.Morse;
        Assert.Equal((0, 4), AskedRule.LongestOpen(looks, 0, HfCarry.Speech));
        Assert.Equal((6, 2), AskedRule.LongestOpen(looks, 4, HfCarry.Speech));
        Assert.Equal((6, 3), AskedRule.LongestOpen(looks, 4, HfCarry.Morse));
        Assert.Equal((0, 0), AskedRule.LongestOpen(looks, 9, HfCarry.Morse));
    }

    [Fact]
    public void A_sketch_has_a_shore_ripples_and_signs_with_room_to_themselves()
    {
        const int Wide = 120, High = 60;
        var water = new bool[Wide * High];
        for (int y = 0; y < High; y++)
            for (int x = 60; x < Wide; x++) water[y * Wide + x] = true;
        var marks = new List<SketchMark>();
        for (int x = 4; x < 56; x += 3) marks.Add(new SketchMark(x, 30, x == 31 ? SketchGlyph.Peak : SketchGlyph.Trees, x));
        byte[] ink = SketchMapArt.Draw(Wide, High, water, marks);
        Assert.True(ink[5 * Wide + 59] > 200);
        Assert.True(ink[5 * Wide + 63] > 0 && ink[5 * Wide + 61] == 0);
        Assert.Equal(0, ink[5 * Wide + 100]);
        List<SketchMark> kept = SketchMapArt.Spaced(marks);
        Assert.Contains(kept, mark => mark.Glyph == SketchGlyph.Peak);
        Assert.InRange(kept.Count, 2, 4);
        for (int i = 1; i < kept.Count; i++)
            for (int j = 0; j < i; j++) Assert.True(System.Math.Abs(kept[i].X - kept[j].X) >= SketchMapArt.Room);
    }

    [Fact]
    public void A_sketch_of_nothing_but_sea_is_bare_and_signs_at_the_edge_do_no_harm()
    {
        var water = Enumerable.Repeat(true, 40 * 20).ToArray();
        Assert.All(SketchMapArt.Draw(40, 20, water, new List<SketchMark>()), pixel => Assert.Equal(0, pixel));
        SketchMapArt.Draw(40, 20, new bool[40 * 20], new[] { new SketchMark(-3, -3, SketchGlyph.Peak, 1), new SketchMark(39, 19, SketchGlyph.Mountain, 2) });
    }
}

using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Tests;

/// <summary>An aircraft's radar turned on another to jam it (JS17): what stands in the way, and how far the jammed one still sees.</summary>
public class RadarJamRuleTests
{
    // The F-35B's: 9,700 MHz, 4,000 W of noise, 36 dBi, from 9,000 m, so its horizon over a site's 12 m antenna is about 405 km.
    static readonly RadarJamLook Can = new(Open: true, RadarWorks: true, OwnMegahertz: 9700, TheirMegahertz: 9400, Metres: 150_000, HorizonMetres: 405_000, GroundBetween: false, Ahead: true);

    static double Raise(double kilometres, bool inLine) => RadarJamRule.RaiseDb(4000, 36, 9400, kilometres * 1000, inLine);

    [Fact]
    public void A_radar_near_her_own_frequency_ahead_and_in_view_can_be_jammed() => Assert.Equal(RadarJamWhy.None, RadarJamRule.Judge(Can));

    [Fact]
    public void Each_thing_in_the_way_is_named()
    {
        Assert.Equal(RadarJamWhy.NotOpen, RadarJamRule.Judge(Can with { Open = false }));
        Assert.Equal(RadarJamWhy.RadarOut, RadarJamRule.Judge(Can with { RadarWorks = false }));
        Assert.Equal(RadarJamWhy.OutOfBand, RadarJamRule.Judge(Can with { TheirMegahertz = 1300 }));
        Assert.Equal(RadarJamWhy.BehindHorizon, RadarJamRule.Judge(Can with { Metres = 420_000 }));
        Assert.Equal(RadarJamWhy.BehindGround, RadarJamRule.Judge(Can with { GroundBetween = true }));
        Assert.Equal(RadarJamWhy.NotAhead, RadarJamRule.Judge(Can with { Ahead = false }));
    }

    [Theory]
    [InlineData(8600, true)]
    [InlineData(10800, true)]
    [InlineData(8400, false)]
    [InlineData(5500, false)]
    public void Her_radar_sends_only_near_its_own_frequency(double megahertz, bool can) => Assert.Equal(can, RadarJamRule.InBand(9700, megahertz));

    [Fact]
    public void Quiet_is_said_before_anything_else() =>
        Assert.Equal(RadarJamWhy.NotOpen, RadarJamRule.Judge(new RadarJamLook(false, false, 9700, 1300, 1e9, 1, true, false)));

    [Fact]
    public void Twice_as_far_costs_six_decibels() => Assert.InRange(Raise(100, true) - Raise(200, true), 6.0, 6.1);

    [Fact]
    public void From_the_side_it_is_thirty_decibels_weaker() => Assert.InRange(Raise(100, true) - Raise(100, false), 29.9, 30.1);

    /// <summary>A medium-range site that sees a transport 150 km off, jammed from 100 km: what flies in line with her is seen from a few, the rest from under a tenth.</summary>
    [Fact]
    public void A_site_jammed_from_a_hundred_kilometres_sees_little()
    {
        double inLine = 150 * RadarJamRule.SeesShare(Raise(100, true)), aside = 150 * RadarJamRule.SeesShare(Raise(100, false));
        Assert.InRange(inLine, 1.5, 4.0);
        Assert.InRange(aside, 9.0, 20.0);
    }

    [Fact]
    public void Jamming_never_makes_a_radar_see_further()
    {
        Assert.Equal(1.0, RadarJamRule.SeesShare(0), 6);
        Assert.True(RadarJamRule.RaiseDb(0.000000001, 0, 9400, 1e9, false) >= 0.0);
    }

    [Fact]
    public void Nearer_than_the_sum_holds_it_stops_growing() => Assert.Equal(Raise(0.001, true), Raise(0.05, true), 6);

    [Theory]
    [InlineData(90, 94, true)]
    [InlineData(90, 96, false)]
    [InlineData(358, 2, true)]
    public void One_beam_holds_two_things_near_in_line(double one, double other, bool holds) => Assert.Equal(holds, RadarJamRule.InLine(one, other));
}

using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What an over-the-horizon radar makes of the HF bands (Radio 0.205.0).</summary>
public class SkyOpeningRuleTests
{
    static SkyOpening Of(string hours) => SkyOpeningRule.Of(hours.Select(static hour => hour switch { 'S' => HfCarry.Speech, 'M' => HfCarry.Morse, _ => HfCarry.None }).ToList());

    [Theory]
    [InlineData("SSS..", HfCarry.Speech, 3, false)]
    [InlineData("MSS..", HfCarry.Morse, 3, false)]
    [InlineData("SSSSS", HfCarry.Speech, 4, true)]
    public void An_open_band_says_how_long_yet(string hours, HfCarry now, int left, bool toTheEnd)
    {
        SkyOpening opening = Of(hours);
        Assert.True(opening.IsOpen);
        Assert.Equal((now, left, toTheEnd, 0), (opening.Now, opening.HoursLeft, opening.ToTheEnd, opening.OpensIn));
    }

    [Fact]
    public void A_shut_band_says_when_it_opens_and_for_what()
    {
        SkyOpening opening = Of("..MS.");
        Assert.False(opening.IsOpen);
        Assert.Equal((2, HfCarry.Morse), (opening.OpensIn, opening.Then));
    }

    [Theory]
    [InlineData("....")]
    [InlineData("")]
    public void One_that_stays_shut_says_so(string hours) => Assert.Equal(default, Of(hours));

    [Fact]
    public void The_band_to_call_on_is_the_highest_that_carries_speech()
    {
        Assert.Equal(2, SkyOpeningRule.Best(new[] { Of("S"), Of("M"), Of("S"), Of("M") }));
        Assert.Equal(1, SkyOpeningRule.Best(new[] { Of("M"), Of("M"), Of(".") }));
        Assert.Equal(-1, SkyOpeningRule.Best(new[] { Of("."), Of(".S") }));
    }

    [Theory]
    // The radar sees the ground from 500 to 3,000 km out on a quarter that looks east, so it looks through the sky from 250 to 1,500 km out.
    [InlineData(250, 90, true)]
    [InlineData(1500, 46, true)]
    [InlineData(200, 90, false)]
    [InlineData(1600, 90, false)]
    [InlineData(800, 140, false)]
    public void A_path_is_known_where_it_is_bent_in_the_sky_the_radar_looks_through(double km, double bearing, bool known) =>
        Assert.Equal(known, SkyOpeningRule.Through(km, bearing, 90, 90, 500, 3000));
}

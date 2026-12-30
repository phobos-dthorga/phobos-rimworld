using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>From how far a works is seen (docs/development/machines-and-chemistry/tall-things.md, HM420 to HM422). The distances are the horizon's own sum, 3.57 km
/// for the root of each metre at both ends.</summary>
public class PlumeSightRuleTests
{
    [Theory]
    [InlineData(8, 25, 10, 31.8)]     // a lime kiln, from a town's lookout
    [InlineData(8, 25, 2, 25.6)]      // the same, from the road
    [InlineData(60, 140, 10, 61.8)]   // a tall stack
    [InlineData(60, 140, 1.7, 55.1)]  // the record's figure: somebody standing on the ground
    public void By_day_the_top_of_the_plume_shows(double top, double rise, double eye, double km) =>
        Assert.Equal(km, PlumeSightRule.ReachKm(PlumeSightRule.DayMetres(top, rise), eye), 1);

    [Fact]
    public void No_plume_shows_nothing_by_day_however_tall() => Assert.Equal(0, PlumeSightRule.ReachKm(PlumeSightRule.DayMetres(90, 0), 10));

    [Fact]
    public void By_night_only_light_shows()
    {
        Assert.Equal(0, PlumeSightRule.NightMetres(20, shines: false, works: true, redLights: false));
        Assert.Equal(8, PlumeSightRule.NightMetres(8, shines: true, works: true, redLights: false));
        Assert.Equal(60, PlumeSightRule.NightMetres(60, shines: false, works: true, redLights: true));
        // Red lights over a works standing still tell nobody that it runs.
        Assert.Equal(0, PlumeSightRule.NightMetres(60, shines: false, works: false, redLights: true));
        Assert.True(PlumeSightRule.ReachKm(PlumeSightRule.NightMetres(8, true, true, false), 10) < PlumeSightRule.ReachKm(PlumeSightRule.DayMetres(8, 25), 10));
    }

    [Theory]
    [InlineData(0, 0, 1, false)]
    [InlineData(0.05, 0, 1, false)]
    [InlineData(0.5, 0, 1, true)]
    [InlineData(0, 0.5, 1, true)]
    [InlineData(0, 0, 0.5, true)]
    public void Rain_snow_and_fog_hide_it(double rain, double snow, double sight, bool hidden) => Assert.Equal(hidden, PlumeSightRule.Hidden(rain, snow, sight));

    [Fact]
    public void Its_kind_is_made_out_only_from_near()
    {
        Assert.Equal((true, true), PlumeSightRule.Sees(15, 32));
        Assert.Equal((true, false), PlumeSightRule.Sees(17, 32));
        Assert.Equal((false, false), PlumeSightRule.Sees(33, 32));
        Assert.Equal((false, false), PlumeSightRule.Sees(0, 0));
    }
}

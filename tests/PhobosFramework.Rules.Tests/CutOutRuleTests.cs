using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class CutOutRuleTests
{
    [Theory]
    [InlineData(false, false, 100, false)]   // hot, but not tripped yet
    [InlineData(false, true, 106, true)]     // trips
    [InlineData(true, false, 100, true)]     // under the trip level, not yet cool: still off
    [InlineData(true, false, 85, true)]
    [InlineData(true, false, 84.9, false)]   // cool: back
    public void It_trips_at_one_level_and_comes_back_well_below_it(bool was, bool trips, double reading, bool off) =>
        Assert.Equal(off, CutOutRule.CutOff(was, trips, reading, 85));

    /// <summary>The transformer's figures as its Def gives them: 40% of the gap closed each hour, warmed 65 degrees over the air at a full load.</summary>
    static double Settled(double air, double load)
    {
        double oil = air;
        for (int step = 0; step < 4000; step++) oil += 0.025 * (0.4 * (air - oil) + 26 * load * load);
        return oil;
    }

    [Theory]
    [InlineData(21, 1.0, 86)]     // a mild day at a full load: under the 95 where it is called hot
    [InlineData(35, 1.0, 100)]    // a hot day: hot, still working
    [InlineData(45, 1.0, 110)]    // a heat wave or a closed hot room: it cuts itself off at 105
    [InlineData(45, 0.6, 68.4)]   // the same day at 15,000 W: well within its means
    public void The_transformers_oil_settles_by_the_square_of_its_load(double air, double load, double expected) =>
        Assert.Equal(expected, Settled(air, load), 1);
}

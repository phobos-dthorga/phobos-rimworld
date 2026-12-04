using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>How far an old power line raises HF's noise (Radio 0.210.0; docs/development/remote-power.md, RP8), by the shipped figures.</summary>
public class LineHumRuleTests
{
    static double Db(double years, double mhz) => LineHumRule.Db(years, mhz, quietYears: 0.5, dbPerYear: 3, mostDb: 12, wholeBelowMHz: 10);

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    public void A_line_seen_to_lately_is_silent(double years) => Assert.Equal(0.0, Db(years, 3.6));

    [Fact]
    public void It_grows_with_the_years_up_to_the_most()
    {
        Assert.Equal(3.0, Db(1.5, 7.1), 6);
        Assert.Equal(6.0, Db(2.5, 7.1), 6);
        Assert.Equal(12.0, Db(40, 7.1), 6);
    }

    [Fact]
    public void The_low_bands_have_all_of_it_and_each_doubling_above_half()
    {
        Assert.Equal(Db(3, 1.8), Db(3, 10), 6);
        Assert.Equal(Db(3, 10) / 2, Db(3, 20), 6);
        Assert.True(Db(3, 28) < Db(3, 14));
    }

    [Fact]
    public void What_nobody_would_notice_is_nothing() => Assert.Equal(0.0, Db(0.6, 7.1));
}

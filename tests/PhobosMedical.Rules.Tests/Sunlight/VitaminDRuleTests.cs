using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Low vitamin D (PE36 of docs/development/strategic-submarine-people.md, slice sub-pe-s7).</summary>
public class VitaminDRuleTests
{
    [Fact]
    public void A_day_without_sun_or_tablet_rises_and_eight_weeks_make_a_full_deficit()
    {
        double severity = 0;
        for (int day = 0; day < 56; day++) severity = VitaminDRule.Day(severity, sunHours: 0, tablet: false);
        Assert.Equal(1.0, severity, 6);
        Assert.Equal(1.0, VitaminDRule.Day(1.0, 0, false), 6);
    }

    [Fact]
    public void Sun_takes_it_down_and_a_tablet_holds_it()
    {
        Assert.Equal(0.5 - VitaminDRule.FallPerDay, VitaminDRule.Day(0.5, VitaminDRule.SunHoursADay, tablet: false), 6);
        Assert.Equal(0.5 - VitaminDRule.FallPerDay, VitaminDRule.Day(0.5, 3, tablet: true), 6);
        Assert.Equal(0.5, VitaminDRule.Day(0.5, 0, tablet: true), 6);
        Assert.Equal(0, VitaminDRule.Day(0.05, 2, false), 6);
    }

    [Fact]
    public void Seven_days_of_sun_make_up_for_eight_weeks_without()
    {
        double severity = 1;
        for (int day = 0; day < 7; day++) severity = VitaminDRule.Day(severity, 1, false);
        Assert.Equal(0, severity, 6);
    }

    [Fact]
    public void Held_days_rise_by_the_days_without_a_tablet()
    {
        Assert.Equal(28 * VitaminDRule.RisePerDay, VitaminDRule.Held(0, 28, 0), 6);
        Assert.Equal(14 * VitaminDRule.RisePerDay, VitaminDRule.Held(0, 28, 14), 6);
        Assert.Equal(0.2, VitaminDRule.Held(0.2, 28, 40), 6);
        Assert.Equal(1, VitaminDRule.Held(0.9, 100, 0), 6);
        Assert.Equal(0, VitaminDRule.TabletsFor(0));
        Assert.Equal(3, VitaminDRule.TabletsFor(2.5));
        Assert.Equal(2, VitaminDRule.TabletsFor(2));
    }
}

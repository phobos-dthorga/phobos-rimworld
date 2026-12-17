using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MissileCruiseRuleTests
{
    [Fact]
    public void ItFliesForHoursAtItsSpeed()
    {
        // 2,200 km at 880 km an hour is 2.5 game hours, 6,250 ticks (TB19).
        Assert.Equal(2.5, MissileCruiseRule.FlightHours(2200, 880), 9);
        Assert.Equal(6250, MissileCruiseRule.FlightTicks(2200, 880));
    }

    [Fact]
    public void ItIsFarSlowerThanABallisticMissile()
    {
        Assert.True(MissileCruiseRule.FlightTicks(2000, 880) > 4 * BallisticRule.FlightTicks(2000));
    }

    [Fact]
    public void AFlightIsNeverLessThanATick()
    {
        Assert.Equal(1, MissileCruiseRule.FlightTicks(0, 880));
        Assert.Equal(1, MissileCruiseRule.FlightTicks(-10, 880));
        Assert.Equal(1, MissileCruiseRule.FlightTicks(500, 0));
    }
}

using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class IonosphereRuleTests
{
    private const double Earth = 6_371_000;
    private const double Layer = IonosphereRule.LayerHeightMetres;
    private static double Degrees(double d) => d * Math.PI / 180;

    [Fact]
    public void StraightUpTheLimitIsTheCriticalFrequency()
    {
        Assert.Equal(0.0, IonosphereRule.IncidenceRadians(Degrees(90), Earth, Layer), 9);
        Assert.Equal(7.0, IonosphereRule.CrossingMHz(7.0, Degrees(90), Earth, Layer), 6);
        Assert.Equal(0.0, IonosphereRule.PierceAngleRadians(Degrees(90), Earth, Layer), 9);
    }

    [Fact]
    public void LowOverTheHorizonItIsAboutThreeTimesAsMuch()
    {
        // sin i = 6371 cos 5 / 6671 = 0.9514, so cos i = 0.3079 and the secant 3.25.
        Assert.Equal(3.25, IonosphereRule.CrossingMHz(1.0, Degrees(5), Earth, Layer), 2);
        // The path meets the layer 90 - 5 - 72.0 = 13 degrees of arc from the station.
        Assert.Equal(13.0, IonosphereRule.PierceAngleRadians(Degrees(5), Earth, Layer) * 180 / Math.PI, 0);
    }

    [Fact]
    public void TwentyMetresGetsThroughOverheadButNotLowAtMidday()
    {
        // A busy midday sky of 9 MHz: 14.2 MHz passes straight up (9) and at 45 degrees (about 12.2), not at 10 degrees (about 26.5).
        Assert.True(14.2 >= IonosphereRule.CrossingMHz(9, Degrees(90), Earth, Layer));
        Assert.True(14.2 >= IonosphereRule.CrossingMHz(9, Degrees(45), Earth, Layer));
        Assert.False(14.2 >= IonosphereRule.CrossingMHz(9, Degrees(10), Earth, Layer));
        // A quiet night of 3 MHz lets 7 MHz through overhead.
        Assert.True(7.1 >= IonosphereRule.CrossingMHz(3, Degrees(80), Earth, Layer));
    }
}

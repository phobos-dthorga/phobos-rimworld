using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>
/// The passive radar's sum against Howland, Maksimiuk and Reitsma, "FM radio based bistatic radar" (IEE Proc. Radar Sonar Navig. 152 (3), June 2005).
/// </summary>
public class PassiveRadarRuleTests
{
    const double Ours = 70.0;   // a town's broadcast: 10 kW, in dBm
    static double Quiet => PassiveRadarRule.LeastEchoDbm(NoiseFloor.ThermalDbm(PassiveRadarRule.BandwidthHz, 5), 2.0, 1.0);

    static List<PassiveBroadcast> One(double km, double bearing = 0.0) => new() { new PassiveBroadcast(Ours, 100, km * 1000.0, bearing) };

    /// <summary>The paper's own station: 50 dBW radiated, 50 km behind the receiver, a 10 m² aircraft, followed to 150 km. The paper gives
    /// no noise figure for its receiver; with 5 dB the sum reaches there with some 11 dB in hand, which a town's own noise would take.</summary>
    [Fact]
    public void ThePapersAircraftIsFollowedAtAHundredAndFiftyKilometres()
    {
        double least = PassiveRadarRule.LeastEchoDbm(NoiseFloor.ThermalDbm(PassiveRadarRule.BandwidthHz, 5), 0, 0);
        double product = PassiveRadarRule.ReachProduct(80.0, 10.0, least);
        double spareDb = 20.0 * Math.Log10(product / (150e3 * 200e3));
        Assert.InRange(spareDb, 9.0, 13.0);
    }

    [Fact]
    public void AnEchoFallsWithBothWaysAlike()
    {
        Assert.Equal(6.02, PassiveRadarRule.EchoDbm(Ours, 10, 50e3, 20e3) - PassiveRadarRule.EchoDbm(Ours, 10, 100e3, 20e3), 2);
        Assert.Equal(6.02, PassiveRadarRule.EchoDbm(Ours, 10, 50e3, 20e3) - PassiveRadarRule.EchoDbm(Ours, 10, 50e3, 40e3), 2);
    }

    [Fact]
    public void AtItsReachTheEchoIsTheLeastItFollows()
    {
        double product = PassiveRadarRule.ReachProduct(Ours, 20, Quiet);
        Assert.Equal(Quiet, PassiveRadarRule.EchoDbm(Ours, 20, 100e3, product / 100e3), 6);
    }

    /// <summary>A ten-pod drop, 5 km up, with 15 dB of noise at the antenna: farther toward a near broadcast than away from it, and a near town better than a
    /// far one.</summary>
    [Fact]
    public void ItSeesFartherTowardTheBroadcastAndFromANearOne()
    {
        double toward = PassiveRadarRule.AlongMetres(One(60), 0, 20, Quiet + 15.0, 10, 5000, 100e3);
        double away = PassiveRadarRule.AlongMetres(One(60), 180, 20, Quiet + 15.0, 10, 5000, 100e3);
        double far = PassiveRadarRule.AlongMetres(One(300), 180, 20, Quiet + 15.0, 10, 5000, 100e3);
        Assert.True(toward > away, toward + " and " + away);
        Assert.True(away > far, away + " and " + far);
        Assert.InRange(far, 10e3, 60e3);
    }

    /// <summary>Twenty decibels of the colony's own noise leave a tenth of it, and forty next to nothing.</summary>
    [Fact]
    public void ANoisySiteLosesMostOfIt()
    {
        Assert.Equal(10.0, PassiveRadarRule.ReachProduct(Ours, 20, Quiet) / PassiveRadarRule.ReachProduct(Ours, 20, Quiet + 20.0), 6);
        Assert.True(PassiveRadarRule.AlongMetres(One(150), 180, 20, Quiet + 40.0, 10, 5000, 100e3) < 2000.0);
    }

    [Fact]
    public void NoBroadcastNoPictureAndNeverPastTheFarthest()
    {
        Assert.Equal(0.0, PassiveRadarRule.AlongMetres(new List<PassiveBroadcast>(), 0, 20, Quiet, 10, 5000, 100e3));
        Assert.True(PassiveRadarRule.AlongMetres(One(5), 0, 1e6, Quiet, 10, 5000, 100e3) <= 100e3);
    }

    /// <summary>A low flier hides behind the curve of the planet from a far broadcast, however strong its echo would be.</summary>
    [Fact]
    public void ALowFlierIsLostBelowTheBroadcastsHorizon()
    {
        Assert.Equal(0.0, PassiveRadarRule.AlongMetres(One(150), 180, 1000, Quiet, 10, 300, 100e3));
        Assert.True(PassiveRadarRule.AlongMetres(One(60), 180, 60, Quiet, 10, 300, 100e3) > 10e3);
    }
}

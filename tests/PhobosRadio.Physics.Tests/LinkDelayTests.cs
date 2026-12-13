using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The signal delay record's figures (docs/development/signal-delay.md, "The figures"), by arithmetic from the speed of light.</summary>
public class LinkDelayTests
{
    const double Geostationary = 35_786_000;
    const double PictureBps = 158_040;
    static readonly double PictureFrame = LinkDelay.FrameSeconds(64, PictureBps);

    static ChainDelay Chain(double[] metres, bool[] rebuilds, double frame) => LinkDelay.Of(metres, rebuilds, frame) ?? throw new InvalidOperationException();

    [Fact]
    public void GeostationaryOverheadIsAQuarterSecondOneWay()
    {
        ChainDelay delay = Chain(new[] { Geostationary, Geostationary }, new[] { false }, PictureFrame);
        Assert.Equal(0.239, delay.ThereSeconds, 3);
        Assert.Equal(0.477, delay.RoundTripSeconds, 3);
    }

    [Fact]
    public void LowOrbitOverheadIsUnderThreeMilliseconds() =>
        Assert.Equal(2.67e-3, Chain(new[] { 400_000.0, 400_000.0 }, new[] { false }, PictureFrame).ThereSeconds, 5);

    [Fact]
    public void LowOrbitAtTheEdgeOfAPassIsFifteenMilliseconds() =>
        Assert.Equal(15.3e-3, Chain(new[] { 2_290_000.0, 2_290_000.0 }, new[] { false }, PictureFrame).ThereSeconds, 4);

    [Fact]
    public void TheMoonbounceEchoTakesTwoAndAHalfSeconds() =>
        Assert.Equal(2.56, LinkDelay.Direct(384_400_000).RoundTripSeconds, 2);

    [Fact]
    public void AFrameAtControlSpeedTakesFarLongerThanAtPictureSpeed()
    {
        Assert.Equal(0.427, LinkDelay.FrameSeconds(64, 1200), 3);
        Assert.Equal(3.2e-3, PictureFrame, 4);
    }

    [Fact]
    public void ABentPipeAddsLightTimeOnly()
    {
        ChainDelay delay = Chain(new[] { Geostationary, Geostationary }, new[] { false }, LinkDelay.FrameSeconds(64, 1200));
        Assert.Equal(2 * Geostationary / EmeRule.SpeedOfLight, delay.ThereSeconds, 9);
    }

    [Fact]
    public void ADigitalRelayAddsOneFrameEachWay()
    {
        double frame = LinkDelay.FrameSeconds(64, 1200);
        ChainDelay heard = Chain(new[] { 30_000.0, 30_000.0 }, new[] { false }, frame);
        ChainDelay rebuilt = Chain(new[] { 30_000.0, 30_000.0 }, new[] { true }, frame);
        Assert.Equal(2 * frame, rebuilt.RoundTripSeconds - heard.RoundTripSeconds, 9);
    }

    [Fact]
    public void EveryHopOfAChainAddsAndTheLargestIsNamed()
    {
        // Ground relay, then up to a geostationary satellite and down: the satellite's way up is the largest (it holds the ground relay's frame too).
        ChainDelay delay = Chain(new[] { 40_000.0, Geostationary, Geostationary }, new[] { true, false }, PictureFrame);
        Assert.Equal(1, delay.LargestHop);
        Assert.Equal(2 * (40_000 + 2 * Geostationary) / EmeRule.SpeedOfLight + 2 * PictureFrame, delay.RoundTripSeconds, 9);
        Assert.Equal(delay.ThereSeconds, delay.BackSeconds);
    }

    [Fact]
    public void AnyLinkOnOneMapIsUnderAMillisecond()
    {
        // A map's far corner is a few kilometres; the hop between nearby world tiles is under 300 km (the record's table).
        Assert.True(LinkDelay.Direct(5_000).RoundTripSeconds < 1e-3);
        Assert.True(LinkDelay.Direct(299_000).ThereSeconds < 1e-3);
    }

    [Fact]
    public void NoLineGivesNoDelay()
    {
        Assert.Null(LinkDelay.Of(Array.Empty<double>(), Array.Empty<bool>(), PictureFrame));
        Assert.Null(LinkDelay.Of(new[] { 1000.0, double.PositiveInfinity }, new[] { false }, PictureFrame));
        Assert.Equal(double.PositiveInfinity, LinkDelay.FrameSeconds(64, 0));
    }
}

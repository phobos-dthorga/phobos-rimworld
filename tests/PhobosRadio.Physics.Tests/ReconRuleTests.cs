using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>A recon satellite's pictures as numbers (Radio 0.398.0; docs/development/recon-satellites.md, RS1, RS5, RS6 and RS9).</summary>
public class ReconRuleTests
{
    [Fact]
    public void TheCameraTakesNothingAtNight()
    {
        Assert.False(ReconRule.Lit(0.1, 0.3));
        Assert.Equal(0, ReconRule.Light(0.1, 0.3));
        Assert.True(ReconRule.Lit(0.3, 0.3));
        Assert.Equal(1, ReconRule.Light(1, 0.3), 6);
    }

    [Fact]
    public void AWideLookUnderTheTrackInFullSunIsTheMeasure()
    {
        Assert.Equal(1, ReconRule.Sharpness(ReconLook.Wide, 0, 1), 6);
        Assert.Equal(ReconRule.CloseSharpness, ReconRule.Sharpness(ReconLook.Close, 0, 1), 6);
    }

    [Fact]
    public void TheStripsEdgeAndALowSunMakeAPictureCoarser()
    {
        double middle = ReconRule.Sharpness(ReconLook.Wide, 0, 1);
        Assert.True(ReconRule.Sharpness(ReconLook.Wide, 0.5, 1) < middle);
        Assert.Equal(ReconRule.EdgeKeeps, ReconRule.Sharpness(ReconLook.Wide, 1, 1), 6);
        Assert.Equal(ReconRule.LowSunKeeps, ReconRule.Sharpness(ReconLook.Wide, 0, 0), 6);
        // Past the edge is the edge.
        Assert.Equal(ReconRule.Sharpness(ReconLook.Wide, 1, 1), ReconRule.Sharpness(ReconLook.Wide, 3, 1), 6);
    }

    [Fact]
    public void ATownShowsInAnyPictureAndAWreckOnlyInACloseLook()
    {
        // A town shows in every full picture, and in a quick look under the track in good light, but not in the quick look of a picture
        // from the strip's edge at dusk.
        double worstWide = ReconRule.Sharpness(ReconLook.Wide, 1, 0);
        Assert.True(ReconRule.Finds(ReconSeenKind.Town, worstWide));
        Assert.True(ReconRule.Finds(ReconSeenKind.Town, ReconRule.Quick(ReconRule.Sharpness(ReconLook.Wide, 0, 1))));
        Assert.False(ReconRule.Finds(ReconSeenKind.Town, ReconRule.Quick(worstWide)));
        Assert.False(ReconRule.Finds(ReconSeenKind.Wreck, ReconRule.Sharpness(ReconLook.Wide, 0, 1)));
        Assert.True(ReconRule.Finds(ReconSeenKind.Wreck, ReconRule.Sharpness(ReconLook.Close, 0, 1)));
        // A convoy shows in a good wide look, and not in its quick look.
        Assert.True(ReconRule.Finds(ReconSeenKind.Convoy, ReconRule.Sharpness(ReconLook.Wide, 0, 1)));
        Assert.False(ReconRule.Finds(ReconSeenKind.Convoy, ReconRule.Quick(ReconRule.Sharpness(ReconLook.Wide, 0, 1))));
    }

    [Fact]
    public void ASiegeShowsInAGoodWideLookAndHardshipOnlyInACloseOne()
    {
        Assert.True(ReconRule.ShowsSiege(ReconRule.Sharpness(ReconLook.Wide, 0, 1)));
        Assert.False(ReconRule.ShowsHardship(ReconRule.Sharpness(ReconLook.Wide, 0, 1)));
        Assert.True(ReconRule.ShowsHardship(ReconRule.Sharpness(ReconLook.Close, 0.5, 0.5)));
        Assert.False(ReconRule.ShowsSiege(ReconRule.Quick(ReconRule.Sharpness(ReconLook.Wide, 0, 1))));
    }

    [Fact]
    public void RoomIsMadeFromTheOldestPicturesNobodyAskedForAndNeverFromOnesOnTheirWay()
    {
        double mb = ReconRule.Bits(1);
        var aboard = new[] { (20 * mb, true, false), (20 * mb, false, true), (20 * mb, false, false), (20 * mb, false, false) };
        // 80 aboard in 100: a 20 fits with nothing gone.
        Assert.Empty(ReconRule.MakeRoom(aboard, 20 * mb, 100 * mb)!);
        // A 40: the oldest that may go, the third, goes; the tasked one and the one on its way stay.
        Assert.Equal(new[] { 2 }, ReconRule.MakeRoom(aboard, 40 * mb, 100 * mb));
        Assert.Equal(new[] { 2, 3 }, ReconRule.MakeRoom(aboard, 60 * mb, 100 * mb));
        // Nothing else may go: not taken, and nothing is dropped for it.
        Assert.Null(ReconRule.MakeRoom(aboard, 70 * mb, 100 * mb));
    }

    [Fact]
    public void TheMemoryWarnsOnlyWhenSomethingCouldBeLost()
    {
        Assert.True(ReconRule.NearlyFull(1990, 2000, 20, true));
        Assert.False(ReconRule.NearlyFull(1990, 2000, 20, false));
        Assert.False(ReconRule.NearlyFull(100, 2000, 20, true));
    }

    [Fact]
    public void ReadingTakesLongerForASharperPicture()
    {
        Assert.True(ReconRule.ReadHours(ReconLook.Wide, quick: true) < ReconRule.ReadHours(ReconLook.Wide, quick: false));
        Assert.True(ReconRule.ReadHours(ReconLook.Wide, quick: false) < ReconRule.ReadHours(ReconLook.Close, quick: false));
    }

    [Fact]
    public void ABroaderSweepPicturesMoreOftenAndANarrowerLessOften()
    {
        Assert.Equal(1, ReconRule.SweepWidth(ReconSweep.Standard) * ReconRule.SweepWait(ReconSweep.Standard), 6);
        Assert.True(ReconRule.SweepWidth(ReconSweep.Narrow) < 1 && ReconRule.SweepWait(ReconSweep.Narrow) > 1);
        Assert.True(ReconRule.SweepWidth(ReconSweep.Broad) > 1 && ReconRule.SweepWait(ReconSweep.Broad) < 1);
    }

    [Fact]
    public void ThePlaceOffTheTrackIsAShareOfTheHalfWidth()
    {
        Assert.Equal(0.5, ReconRule.OffTrack(0.01, 0.02), 6);
        Assert.Equal(1, ReconRule.OffTrack(0.05, 0.02), 6);
        Assert.Equal(1, ReconRule.OffTrack(0.01, 0), 6);
    }
}

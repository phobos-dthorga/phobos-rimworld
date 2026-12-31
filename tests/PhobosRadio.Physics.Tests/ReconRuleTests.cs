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

    // ---- The other payloads (Radio 0.402.0; RS2 to RS4) ----

    [Fact]
    public void OnlyTheCameraNeedsDaylight()
    {
        Assert.False(ReconRule.SeesInDark(ReconSense.Light));
        Assert.True(ReconRule.SeesInDark(ReconSense.Heat));
        Assert.True(ReconRule.SeesInDark(ReconSense.Radar));
        // At night (no light) heat and radar keep their whole share; the camera's figure falls to its low-sun floor.
        Assert.Equal(0.5, ReconRule.Sharpness(ReconSense.Heat, ReconLook.Wide, 0, 0, 0.5), 6);
        Assert.Equal(ReconRule.LowSunKeeps, ReconRule.Sharpness(ReconSense.Light, ReconLook.Wide, 0, 0, 1), 6);
    }

    [Fact]
    public void HeatFindsACampAndLosesARuin()
    {
        // A heat picture half as sharp as the camera's still finds a camp by its fires, where a cold ruin vanishes.
        Assert.True(ReconRule.Finds(ReconSeenKind.Camp, ReconSense.Heat, false, 0.5));
        Assert.False(ReconRule.Finds(ReconSeenKind.Ruin, ReconSense.Heat, false, 0.5));
        Assert.True(ReconRule.Plainness(ReconSeenKind.Camp, ReconSense.Heat, false) > ReconRule.Plainness(ReconSeenKind.Camp));
    }

    [Fact]
    public void RadarFindsMetalNotPeopleOnFoot()
    {
        Assert.True(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Radar, true, 0.75));
        Assert.False(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Radar, false, 0.75));
        // The camera does not tell a column of trucks from one on foot.
        Assert.Equal(ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, true), ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, false));
    }

    [Fact]
    public void HardTimesShowByLightAndHeatButNeverToRadar()
    {
        Assert.True(ReconRule.ShowsHardship(ReconSense.Light, 4));
        Assert.True(ReconRule.ShowsHardship(ReconSense.Heat, 4));
        Assert.False(ReconRule.ShowsHardship(ReconSense.Radar, 4));
    }

    [Fact]
    public void ASlantRangeIsTheHeightOverheadAndLongerOffToTheSide()
    {
        const double radius = 6_371_000, height = 500_000;
        Assert.Equal(height, ReconRule.SlantMetres(radius, height, 0), 3);
        Assert.True(ReconRule.SlantMetres(radius, height, 0.1) > height);
        Assert.True(ReconRule.InView(radius, height, 0.1));
        // About 22 degrees round the planet a 500 km orbit has set.
        Assert.False(ReconRule.InView(radius, height, 0.4));
    }

    [Fact]
    public void AFiveWattSetIsHeardClearlyFromALowOrbit()
    {
        // 5 W (37 dBm) through 0 dBi on 440 MHz, 500 km up: free space takes about 139.3 dB, so about -102.3 dBm, a clear signal.
        double dbm = ReconRule.HeardDbm(5, 0, 440, 500_000);
        Assert.Equal(-102.3, dbm, 1);
        Assert.Equal(ReconHeard.Clear, ReconRule.Heard(dbm));
        Assert.Null(ReconRule.Heard(ReconRule.ListenDbm - 1));
        Assert.Equal(ReconHeard.Strong, ReconRule.Heard(ReconRule.StrongDbm));
    }

    [Fact]
    public void ASignalsLogIsQuickToReadAndRadarSlow()
    {
        Assert.Equal(0.25, ReconRule.ReadHours(ReconSense.Signals, ReconLook.Wide, false), 6);
        Assert.Equal(1.5, ReconRule.ReadHours(ReconSense.Radar, ReconLook.Wide, false), 6);
        Assert.Equal(ReconRule.ReadHours(ReconLook.Close, false), ReconRule.ReadHours(ReconSense.Heat, ReconLook.Close, false), 6);
    }

    [Fact]
    public void A_work_up_finds_what_the_eye_misses_in_a_coarse_picture()
    {
        // A thing found by eye only at sharpness 1 is found by a machine at three quarters of it.
        Assert.False(ReconRule.Finds(ReconSeenKind.Town, ReconSense.Light, false, 0.8 / ReconRule.Plainness(ReconSeenKind.Town, ReconSense.Light, false)));
        Assert.True(ReconRule.Finds(ReconSeenKind.Town, ReconSense.Light, false, 0.8 / ReconRule.Plainness(ReconSeenKind.Town, ReconSense.Light, false), ReconRule.ByMachine));
    }

    [Fact]
    public void A_work_up_costs_its_picture_s_work()
    {
        Assert.Equal((50.0, 2.0, false), ReconRule.WorkUp(ReconLook.Wide, ReconSense.Light, false));
        Assert.Equal((500.0, 8.0, true), ReconRule.WorkUp(ReconLook.Close, ReconSense.Radar, false));
        Assert.Equal((80.0, 1.0, false), ReconRule.WorkUp(ReconLook.Wide, ReconSense.Signals, false));
        Assert.Equal((12.5, 2.0, false), ReconRule.WorkUp(ReconLook.Wide, ReconSense.Heat, true));
    }

    [Fact]
    public void Neural_analysis_finds_what_the_first_work_up_misses()
    {
        double sharp = 0.6 / ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, false);
        Assert.False(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Light, false, sharp, ReconRule.ByMachine));
        Assert.True(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Light, false, sharp, ReconRule.ByNeural));
    }

    [Fact]
    public void A_mind_reads_beyond_neural_analysis()
    {
        double sharp = 0.4 / ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, false);
        Assert.False(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Light, false, sharp, ReconRule.ByNeural));
        Assert.True(ReconRule.Finds(ReconSeenKind.Convoy, ReconSense.Light, false, sharp, ReconRule.ByMind));
    }

    [Fact]
    public void Joined_pictures_add_what_each_shows()
    {
        // A convoy of vehicles a coarse light picture and a coarse radar picture each miss by eye, found in the two together.
        double light = ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, true) * 0.6;
        double radar = ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Radar, true) * 0.2;
        Assert.True(light < ReconRule.ByEye && radar < ReconRule.ByEye);
        Assert.Equal(light + radar, ReconRule.Fused(new[] { (ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Light, true), 0.6),
            (ReconRule.Plainness(ReconSeenKind.Convoy, ReconSense.Radar, true), 0.2) }), 9);
        Assert.True(light + radar >= ReconRule.ByEye);
    }

    [Fact]
    public void A_fight_comes_first_then_what_a_hostile_faction_holds()
    {
        Assert.Equal(0, ReconRule.Threat(ReconSeenKind.Fight, false));
        Assert.Equal(1, ReconRule.Threat(ReconSeenKind.Camp, true));
        Assert.Equal(2, ReconRule.Threat(ReconSeenKind.Town, false));
    }

    /// <summary>Radio 0.633.0 (docs/development/world/prospecting.md, PR11): a strip as large as a wide look's own ground is a wide look's size, and grows by the tile.</summary>
    [Fact]
    public void A_strip_of_ground_takes_its_share_of_a_wide_look()
    {
        Assert.Equal(20, ReconRule.StripMegabytes(20, 2, 19), 9);
        Assert.Equal(40, ReconRule.StripMegabytes(20, 2, 38), 9);
        Assert.Equal(20, ReconRule.StripMegabytes(20, 0, 1), 9);
        Assert.Equal(0, ReconRule.StripMegabytes(20, 2, 0));
        // The largest area there is, by the camera, is within the memory of 2,000 MB.
        Assert.True(ReconRule.StripMegabytes(20, 2, 1261) < 2000);
    }

    [Theory]
    [InlineData(60, 50, 1, true)]
    [InlineData(60, 62, 1, false)]
    [InlineData(60, 62, 3, true)]
    [InlineData(60, -62, 1, false)]
    [InlineData(120, 62, 1, false)]
    [InlineData(97, 80, 1, true)]
    public void An_orbit_passes_over_country_no_farther_from_the_equator_than_it_leans(double lean, double latitude, double reach, bool passes) =>
        Assert.Equal(passes, ReconRule.PassesOver(lean * System.Math.PI / 180, latitude * System.Math.PI / 180, reach * System.Math.PI / 180));
}

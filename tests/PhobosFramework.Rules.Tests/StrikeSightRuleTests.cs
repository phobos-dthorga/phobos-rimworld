using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class StrikeSightRuleTests
{
    static StrikeView Day => new() { glow = 1, overMap = true, cells = 50, crew = true };

    [Fact]
    public void ACrewSeeByDayWithinTheirReach()
    {
        StrikeView view = Day;
        Assert.Equal((StrikeSeenBy.Crew, StrikeUnseen.None), StrikeSightRule.Sees(view));
        view.cells = StrikeSightRule.CrewCells + 1;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Far), StrikeSightRule.Sees(view));
    }

    [Fact]
    public void DarkHidesItFromEyesButNotFromACameraOrANightSight()
    {
        StrikeView view = Day;
        view.glow = 0.1;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Dark), StrikeSightRule.Sees(view));
        view.nightSight = true;
        Assert.Equal(StrikeSeenBy.Crew, StrikeSightRule.Sees(view).By);
        view.nightSight = false;
        view.cameraReach = 120;
        Assert.Equal(StrikeSeenBy.Camera, StrikeSightRule.Sees(view).By);
        // A fire lights what it burns.
        view.cameraReach = 0;
        view.glow = 0.6;
        Assert.Equal(StrikeSeenBy.Crew, StrikeSightRule.Sees(view).By);
    }

    [Fact]
    public void SmokeAndThickWeatherHideItFromEveryone()
    {
        StrikeView view = Day;
        view.cameraReach = 120;
        view.peopleNear = true;
        view.weather = true;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Weather), StrikeSightRule.Sees(view));
        view.smoke = true;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Smoke), StrikeSightRule.Sees(view));
    }

    [Fact]
    public void ACameraSeesPastEyesAndNotWhileKeptElsewhere()
    {
        StrikeView view = Day;
        (view.cells, view.cameraReach) = (110, 120);
        Assert.Equal(StrikeSeenBy.Camera, StrikeSightRule.Sees(view).By);
        view.cameraElsewhere = true;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.CameraElsewhere), StrikeSightRule.Sees(view));
        // Her crew still look for themselves.
        view.cells = 60;
        Assert.Equal(StrikeSeenBy.Crew, StrikeSightRule.Sees(view).By);
    }

    [Fact]
    public void PeopleNearByReportWhenSheIsGone()
    {
        StrikeView view = Day;
        view.overMap = false;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Far), StrikeSightRule.Sees(view));
        view.peopleNear = true;
        Assert.Equal(StrikeSeenBy.People, StrikeSightRule.Sees(view).By);
        view.glow = 0;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.Dark), StrikeSightRule.Sees(view));
    }

    [Fact]
    public void AnEmptyAircraftWithNoCameraSeesNothing()
    {
        StrikeView view = Day;
        view.crew = false;
        Assert.Equal((StrikeSeenBy.Nobody, StrikeUnseen.NoCrew), StrikeSightRule.Sees(view));
        view.cameraReach = 120;
        Assert.Equal(StrikeSeenBy.Camera, StrikeSightRule.Sees(view).By);
    }

    [Theory]
    [InlineData(StrikeSeenBy.Nobody, StrikeSeenBy.People, StrikeSeenBy.People)]
    [InlineData(StrikeSeenBy.Crew, StrikeSeenBy.Nobody, StrikeSeenBy.Crew)]
    [InlineData(StrikeSeenBy.Crew, StrikeSeenBy.Camera, StrikeSeenBy.Camera)]
    [InlineData(StrikeSeenBy.Nobody, StrikeSeenBy.Nobody, StrikeSeenBy.Nobody)]
    public void TheBetterLookIsKept(StrikeSeenBy a, StrikeSeenBy b, StrikeSeenBy best) => Assert.Equal(best, StrikeSightRule.Better(a, b));
}

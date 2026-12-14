using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AirZoneRuleTests
{
    [Fact]
    public void TheZoneIsHeldLandOrTheBandRoundAHome()
    {
        Assert.True(AirZoneRule.Inside(true, 50.0));
        Assert.True(AirZoneRule.Inside(false, AirZoneRule.BandTiles));
        Assert.False(AirZoneRule.Inside(false, AirZoneRule.BandTiles + 0.1));
    }

    [Fact]
    public void AnEnemyOrADefiantFactionNeverCalls()
    {
        Assert.Equal(ZoneEntry.Silent, AirZoneRule.Entry(enemy: true, defiant: false, answersEveryone: false, radarNamed: false, watchKept: true));
        Assert.Equal(ZoneEntry.Silent, AirZoneRule.Entry(enemy: false, defiant: true, answersEveryone: false, radarNamed: false, watchKept: true));
    }

    [Fact]
    public void AnyOtherCallsAndIsHeardOnlyWithAWatchKept()
    {
        Assert.Equal(ZoneEntry.Called, AirZoneRule.Entry(false, false, false, false, watchKept: true));
        Assert.Equal(ZoneEntry.Unheard, AirZoneRule.Entry(false, false, false, false, watchKept: false));
    }

    [Fact]
    public void ATransponderOrTheRadarNamesItWhateverItSaid()
    {
        Assert.Equal(ZoneEntry.Named, AirZoneRule.Entry(true, false, answersEveryone: true, radarNamed: false, watchKept: false));
        Assert.Equal(ZoneEntry.Named, AirZoneRule.Entry(false, true, answersEveryone: false, radarNamed: true, watchKept: false));
    }

    [Fact]
    public void ACalledOrNamedFriendIsNeverFiredOn()
    {
        Assert.False(AirZoneRule.Fires(false, ZoneEntry.Called, armed: true, closing: true));
        Assert.False(AirZoneRule.Fires(false, ZoneEntry.Named, armed: true, closing: true));
        Assert.Equal(IffVerdict.Identified, AirZoneRule.Judge(false, ZoneEntry.Called, true, true));
    }

    [Fact]
    public void ANamedEnemyIsFiredOn()
    {
        Assert.True(AirZoneRule.Fires(true, ZoneEntry.Named, armed: false, closing: false));
    }

    [Fact]
    public void ASilentNeutralIsFiredOnOnlyWhenItComesAtAHome()
    {
        Assert.False(AirZoneRule.Fires(false, ZoneEntry.Silent, armed: false, closing: false));
        Assert.False(AirZoneRule.Fires(false, ZoneEntry.Silent, armed: true, closing: false));
        Assert.True(AirZoneRule.Fires(false, ZoneEntry.Silent, armed: false, closing: true));
        Assert.Equal(IffVerdict.UnknownHarmless, AirZoneRule.Judge(false, ZoneEntry.Unheard, true, false));
    }

    [Fact]
    public void ASilentEnemyWarplaneIsFiredOn()
    {
        Assert.True(AirZoneRule.Fires(true, ZoneEntry.Silent, armed: true, closing: false));
        Assert.False(AirZoneRule.Fires(true, ZoneEntry.Silent, armed: false, closing: false));
    }

    [Fact]
    public void OnlyThoseNeitherAllyNorClientResentIt()
    {
        Assert.True(AirZoneRule.Resents(1, false, false));
        Assert.False(AirZoneRule.Resents(0, false, false));
        Assert.False(AirZoneRule.Resents(3, true, false));
        Assert.False(AirZoneRule.Resents(3, false, true));
    }

    [Fact]
    public void TheDefiantOneLikesTheColonyLeastAndTiesGoToTheLowestNumber()
    {
        Assert.Null(AirZoneRule.Defiant(new ZoneCandidate[0]));
        Assert.Equal(7, AirZoneRule.Defiant(new[] { new ZoneCandidate(9, 20), new ZoneCandidate(7, -10), new ZoneCandidate(3, 5) }));
        Assert.Equal(2, AirZoneRule.Defiant(new[] { new ZoneCandidate(5, 0), new ZoneCandidate(2, 0) }));
    }
}

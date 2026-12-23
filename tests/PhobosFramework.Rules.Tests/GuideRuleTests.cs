using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The in-game guide (Framework 0.718.0; docs/development/in-game-guide.md): which page a thing opens, pages changed since read, search.</summary>
public class GuideRuleTests
{
    [Theory]
    [InlineData("PhobosRadar_GapFiller", "PhobosRadar_GapFiller", true)]
    [InlineData("PhobosRadar_GapFiller", "PhobosRadar_GapFillerTall", false)]
    [InlineData("PhobosRadar_*", "PhobosRadar_GapFiller", true)]
    [InlineData("PhobosRadar_*", "PhobosRadar_", true)]
    [InlineData("PhobosRadar_*", "PhobosRadarConsole", false)]
    [InlineData("*Console", "PhobosRadarConsole", true)]
    [InlineData("Phobos*Radar*Console", "PhobosAirRadarScopeConsole", true)]
    [InlineData("Phobos*Radar*Console", "PhobosRadarConsoleTwo", false)]
    [InlineData("A*A", "A", false)]
    public void PatternsMatchWholeNames(string pattern, string name, bool matches) => Assert.Equal(matches, GuideRule.Matches(pattern, name));

    [Theory]
    [InlineData("https://example.org/blob/main/docs/player-guide/radar.md", "radar")]
    [InlineData("https://example.org/docs/player-guide/radio-hf.md#which-antenna", "radio-hf")]
    [InlineData("water-tap.md", "water-tap")]
    [InlineData("https://example.org/docs/player-guide/", null)]
    [InlineData("https://example.org/.md", null)]
    [InlineData("https://example.org/radar.html", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void AnAddressNamesItsPage(string? address, string? page) => Assert.Equal(page, GuideRule.PageOfAddress(address));

    static readonly GuideCover[] Covers =
    {
        new("radio", 40, "Phobos*", "read-this-first-gotchas"),
        new("radar", 46, "PhobosRadar_*", "read-this-first-gotchas"),
        new("radar", 46, "PhobosRadarConsole", "the-scope"),
        new("vehicles", 5, "PhobosRadar_Tall*", "towers"),
    };

    [Fact]
    public void AnExactNameBeatsEveryPattern() =>
        Assert.Equal(new GuidePlace("radar", "the-scope"), GuideRule.PlaceFor(Covers, "PhobosRadarConsole"));

    [Fact]
    public void TheNarrowestPatternWins()
    {
        Assert.Equal(new GuidePlace("radar", "read-this-first-gotchas"), GuideRule.PlaceFor(Covers, "PhobosRadar_GapFiller"));
        Assert.Equal(new GuidePlace("vehicles", "towers"), GuideRule.PlaceFor(Covers, "PhobosRadar_TallMast"));
        Assert.Equal(new GuidePlace("radio", "read-this-first-gotchas"), GuideRule.PlaceFor(Covers, "PhobosHandset"));
    }

    [Fact]
    public void ATieGoesToThePageEarlierInTheIndex()
    {
        var tied = new[] { new GuideCover("later", 9, "Kettle*", ""), new GuideCover("earlier", 2, "Kettle*", "top") };
        Assert.Equal(new GuidePlace("earlier", "top"), GuideRule.PlaceFor(tied, "KettleBig"));
    }

    [Fact]
    public void NothingCoversAStrangeName() => Assert.Null(GuideRule.PlaceFor(Covers, "Bed"));

    [Fact]
    public void OnlyAPageReadBeforeCanHaveChanged()
    {
        Assert.False(GuideRule.ChangedSinceRead(null, "abc"));
        Assert.False(GuideRule.ChangedSinceRead("abc", "abc"));
        Assert.True(GuideRule.ChangedSinceRead("abc", "def"));
    }

    [Fact]
    public void ASearchNeedsEveryWord()
    {
        Assert.True(GuideRule.Answers("", "anything"));
        Assert.True(GuideRule.Answers("  ROOF radar ", "Any roof over a radar stops it"));
        Assert.False(GuideRule.Answers("roof jammer", "Any roof over a radar stops it"));
    }
}

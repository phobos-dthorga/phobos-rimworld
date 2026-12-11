using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The news window (Framework 0.610.0; docs/development/mod-news.md): what opens at the main menu, what is counted as seen
/// without showing, and the archive's order.</summary>
public class NewsRuleTests
{
    static NewsItem Item(string name, string mod, string? version, int order = 0, bool major = true, int revision = 1) =>
        new(name, mod, order, version, revision, major);

    static readonly NewsItem RadioOld = Item("RadioOld", "Radio", "0.300.0", 2);
    static readonly NewsItem RadioNew = Item("RadioNew", "Radio", "0.396.0", 2);
    static readonly NewsItem FrameworkNew = Item("FrameworkNew", "Framework", "0.610.0", 1);
    static readonly NewsItem FrameworkMinor = Item("FrameworkMinor", "Framework", "0.611.0", 1, major: false);

    static List<string> Names(IEnumerable<NewsItem> items) => items.Select(i => i.Name).ToList();

    [Fact]
    public void ANewInstallShowsNothingAndCountsEverythingAsSeen()
    {
        NewsPlan plan = NewsRule.AtStartup(new Dictionary<string, int>(), new[] { RadioOld, RadioNew, FrameworkNew }, newInstall: true);
        Assert.Empty(plan.Show);
        Assert.Equal(new[] { "RadioOld", "RadioNew", "FrameworkNew" }, Names(plan.Quiet));
    }

    [Fact]
    public void AModNewToThePlayerShowsOnlyItsNewest()
    {
        NewsPlan plan = NewsRule.AtStartup(new Dictionary<string, int>(), new[] { RadioOld, RadioNew }, newInstall: false);
        Assert.Equal(new[] { "RadioNew" }, Names(plan.Show));
        Assert.Equal(new[] { "RadioOld" }, Names(plan.Quiet));
    }

    [Fact]
    public void AKnownModShowsEverythingNotSeenNewestFirst()
    {
        var older = Item("RadioOlder", "Radio", "0.200.0", 2);
        var seen = new Dictionary<string, int> { ["RadioOlder"] = 1 };
        NewsPlan plan = NewsRule.AtStartup(seen, new[] { older, RadioOld, RadioNew }, newInstall: false);
        Assert.Equal(new[] { "RadioNew", "RadioOld" }, Names(plan.Show));
        Assert.Empty(plan.Quiet);
    }

    [Fact]
    public void NewsSeenIsNotShownAgainUntilItsRevisionRises()
    {
        var seen = new Dictionary<string, int> { ["RadioNew"] = 1 };
        Assert.Empty(NewsRule.AtStartup(seen, new[] { RadioNew }, false).Show);
        Assert.Equal(new[] { "RadioNew" }, Names(NewsRule.AtStartup(seen, new[] { RadioNew with { Revision = 2 } }, false).Show));
    }

    [Fact]
    public void MinorNewsNeverOpensByItselfAndIsNotCountedAsSeen()
    {
        NewsPlan plan = NewsRule.AtStartup(new Dictionary<string, int>(), new[] { FrameworkMinor }, newInstall: false);
        Assert.Empty(plan.Show);
        Assert.Empty(plan.Quiet);
    }

    [Fact]
    public void NewsShowsModByModInTheLoadOrder()
    {
        var seen = new Dictionary<string, int> { ["RadioOlder"] = 1 };
        var older = Item("RadioOlder", "Radio", "0.200.0", 2);
        NewsPlan plan = NewsRule.AtStartup(seen, new[] { RadioOld, older, RadioNew, FrameworkNew }, false);
        Assert.Equal(new[] { "FrameworkNew", "RadioNew", "RadioOld" }, Names(plan.Show));
    }

    [Fact]
    public void TheArchiveHoldsEveryPieceModByModNewestFirst() =>
        Assert.Equal(new[] { "FrameworkMinor", "FrameworkNew", "RadioNew", "RadioOld" },
            Names(NewsRule.Archive(new[] { RadioOld, FrameworkNew, RadioNew, FrameworkMinor })));

    [Theory]
    [InlineData("0.610.0", "0.99.0", 1)]
    [InlineData("1.0", "1.0.0", -1)]
    [InlineData("v2.1", "2.0.9", 1)]
    [InlineData("1.2.0-beta", "1.2.0-alpha", 1)]
    [InlineData("1.2.0", "1.2.0-beta", -1)]
    [InlineData(null, "0.1", -1)]
    [InlineData(null, "", 0)]
    public void VersionsCompareNumbersAsNumbers(string? a, string? b, int sign) =>
        Assert.Equal(sign, System.Math.Sign(NewsRule.CompareVersions(a, b)));
}

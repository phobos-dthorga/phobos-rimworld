using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The setup wizard (Framework 0.362.0): pages due by version, the preset in use, the settings outside every preset; since round
/// two (10 Dec 2026), the questions shown by mods and pathways, the answer each play style picks, and broken pathways.</summary>
public class SetupRuleTests
{
    static readonly Dictionary<string, int> Seen = new() { ["Radio"] = 1, ["Farming"] = 2 };

    [Fact]
    public void APageNeverSeenIsDue() => Assert.True(SetupRule.Due(Seen, "Medical", 1));

    [Fact]
    public void APageSeenAtItsVersionIsNotDue() => Assert.False(SetupRule.Due(Seen, "Radio", 1));

    [Fact]
    public void APageWithANewerVersionIsDueAgain() => Assert.True(SetupRule.Due(Seen, "Radio", 2));

    [Fact]
    public void APageSeenAtANewerVersionIsNotDue() => Assert.False(SetupRule.Due(Seen, "Farming", 1));

    [Fact]
    public void DuePagesKeepTheirOrder() =>
        Assert.Equal(new[] { "Medical", "Radio" }, SetupRule.DuePages(Seen, new[] { ("Medical", 1), ("Farming", 2), ("Radio", 3) }));

    static readonly List<IReadOnlyList<(string, string)>> Presets = new()
    {
        new[] { ("drivetrain", "DisplayOnly"), ("parts", "false") },
        new[] { ("drivetrain", "Full"), ("parts", "true") },
        new[] { ("drivetrain", "Full"), ("parts", "true"), ("boilers", "true") },
    };

    [Fact]
    public void TheFirstPresetWhoseValuesAllHoldMatches()
    {
        var now = new Dictionary<string, string> { ["drivetrain"] = "Full", ["parts"] = "true", ["boilers"] = "false" };
        Assert.Equal(1, SetupRule.MatchingPreset(Presets, s => now.TryGetValue(s, out string? v) ? v : null));
    }

    [Fact]
    public void AMixOfPresetsMatchesNone()
    {
        var now = new Dictionary<string, string> { ["drivetrain"] = "DisplayOnly", ["parts"] = "true", ["boilers"] = "false" };
        Assert.Equal(-1, SetupRule.MatchingPreset(Presets, s => now.TryGetValue(s, out string? v) ? v : null));
    }

    [Fact]
    public void ASettingThatIsNotThereIsPassedOver()
    {
        var now = new Dictionary<string, string> { ["drivetrain"] = "Full", ["parts"] = "true" };
        Assert.Equal(1, SetupRule.MatchingPreset(Presets, s => now.TryGetValue(s, out string? v) ? v : null));
    }

    [Fact]
    public void APresetWithNothingReadableMatchesNothing() =>
        Assert.Equal(-1, SetupRule.MatchingPreset(Presets, _ => null));

    [Fact]
    public void ValuesCompareWithoutCase() =>
        Assert.Equal(0, SetupRule.MatchingPreset(Presets, s => s == "drivetrain" ? "displayonly" : "False"));

    [Fact]
    public void SettingsNoPresetSetsAreListed() =>
        Assert.Equal(new[] { "scope", "display" }, SetupRule.OutsidePresets(new[] { "scope", "drivetrain", "display", "boilers" }, Presets));

    static readonly HashSet<string> Loaded = new() { "SmashPhil.VehicleFramework", "wowgag.rimpacts" };
    static bool Active(string mod) => Loaded.Contains(mod);
    static readonly string[] Nothing = new string[0];

    [Fact]
    public void ModsAllowWhenAllAreLoaded() => Assert.True(SetupRule.ModsAllow(new[] { "SmashPhil.VehicleFramework" }, Nothing, Nothing, Active));

    [Fact]
    public void AMissingModStopsAQuestion() =>
        Assert.False(SetupRule.ModsAllow(new[] { "SmashPhil.VehicleFramework", "CETeam.CombatExtended" }, Nothing, Nothing, Active));

    [Fact]
    public void OneOfAnyIsEnough() => Assert.True(SetupRule.ModsAllow(Nothing, new[] { "CETeam.CombatExtended", "wowgag.rimpacts" }, Nothing, Active));

    [Fact]
    public void NoneOfAnyStopsAQuestion() => Assert.False(SetupRule.ModsAllow(Nothing, new[] { "CETeam.CombatExtended" }, Nothing, Active));

    [Fact]
    public void AnUnlessModStopsAQuestion() => Assert.False(SetupRule.ModsAllow(Nothing, Nothing, new[] { "wowgag.rimpacts" }, Active));

    static (string, IReadOnlyCollection<string>)[] When(string question, params string[] answers) => new[] { (question, (IReadOnlyCollection<string>)answers) };
    static readonly (string, IReadOnlyCollection<string>)[] Free = new (string, IReadOnlyCollection<string>)[0];

    static readonly List<(string, bool, IReadOnlyList<(string, IReadOnlyCollection<string>)>)> Pathway = new()
    {
        ("fly", true, Free),
        ("drones", true, When("fly", "yes")),
        ("droneRisk", true, When("drones", "yes")),
        ("ce", false, Free),
        ("ceSmoke", true, When("ce", "yes")),
        ("economy", true, Free),
    };

    static System.Func<string, string?> Chosen(Dictionary<string, string> chosen) => q => chosen.TryGetValue(q, out string? a) ? a : null;

    [Fact]
    public void AnAnswerLeadsOnDownItsPathway() =>
        Assert.Equal(new[] { "fly", "drones", "droneRisk", "economy" },
            SetupRule.Shown(Pathway, Chosen(new Dictionary<string, string> { ["fly"] = "yes", ["drones"] = "yes" })));

    [Fact]
    public void AnotherAnswerHidesWhatWaitsOnIt() =>
        Assert.Equal(new[] { "fly", "economy" }, SetupRule.Shown(Pathway, Chosen(new Dictionary<string, string> { ["fly"] = "no", ["drones"] = "yes" })));

    [Fact]
    public void AQuestionWhoseModIsMissingHidesItsFollowers() =>
        Assert.DoesNotContain("ceSmoke", SetupRule.Shown(Pathway, Chosen(new Dictionary<string, string> { ["ce"] = "yes" })));

    [Fact]
    public void AQuestionNotYetAnsweredLeadsNowhere() => Assert.Equal(new[] { "fly", "economy" }, SetupRule.Shown(Pathway, _ => null));

    static readonly List<(string, IReadOnlyCollection<string>, bool)> Answers = new()
    {
        ("off", new[] { SetupRule.Gentle }, false),
        ("on", Nothing, true),
        ("onAndExplode", new[] { SetupRule.Harsh }, false),
    };

    [Fact]
    public void AStyleTakesTheAnswerTaggedWithIt()
    {
        Assert.Equal("off", SetupRule.StyleAnswer(Answers, SetupRule.Gentle));
        Assert.Equal("onAndExplode", SetupRule.StyleAnswer(Answers, SetupRule.Harsh));
    }

    [Fact]
    public void AStyleNothingIsTaggedWithTakesTheRecommended() => Assert.Equal("on", SetupRule.StyleAnswer(Answers, SetupRule.Standard));

    [Fact]
    public void WithNothingRecommendedTheFirstAnswerIsTaken() =>
        Assert.Equal("a", SetupRule.StyleAnswer(new List<(string, IReadOnlyCollection<string>, bool)> { ("a", Nothing, false), ("b", Nothing, false) }, SetupRule.Harsh));

    [Fact]
    public void NoAnswersPickNothing() => Assert.Null(SetupRule.StyleAnswer(new List<(string, IReadOnlyCollection<string>, bool)>(), SetupRule.Standard));

    static readonly string[] YesNo = { "yes", "no" };

    [Fact]
    public void ASoundPathwayHasNoErrors() =>
        Assert.Empty(SetupRule.PathwayErrors(new List<(string, IReadOnlyCollection<string>, IReadOnlyList<(string, IReadOnlyCollection<string>)>)>
        {
            ("fly", YesNo, Free),
            ("drones", YesNo, When("fly", "yes")),
        }));

    [Fact]
    public void WaitingOnALaterQuestionIsAnError() =>
        Assert.Single(SetupRule.PathwayErrors(new List<(string, IReadOnlyCollection<string>, IReadOnlyList<(string, IReadOnlyCollection<string>)>)>
        {
            ("drones", YesNo, When("fly", "yes")),
            ("fly", YesNo, Free),
        }));

    [Fact]
    public void WaitingOnAnAnswerThatIsNotThereIsAnError() =>
        Assert.Contains("maybe", SetupRule.PathwayErrors(new List<(string, IReadOnlyCollection<string>, IReadOnlyList<(string, IReadOnlyCollection<string>)>)>
        {
            ("fly", YesNo, Free),
            ("drones", YesNo, When("fly", "maybe")),
        })[0]);

    [Theory]
    [InlineData(false, true, false, false, true)] // new after an update: asked, main or not
    [InlineData(false, false, false, true, false)] // seen before, and not asked for
    [InlineData(true, false, false, false, true)] // every question
    [InlineData(true, true, true, false, false)] // the short way leaves it to the play style
    [InlineData(true, true, true, true, true)]
    [InlineData(false, true, true, true, true)]
    [InlineData(false, false, true, true, false)]
    public void TheShortWayPutsOnlyTheMainQuestions(bool everything, bool due, bool shortWay, bool main, bool put) =>
        Assert.Equal(put, SetupRule.Put(everything, due, shortWay, main));

    [Fact]
    public void ThingsNotSeenKeepTheirOrder() => Assert.Equal(new[] { "rimpacts", "ce" }, SetupRule.NotSeen(new[] { "rimpacts", "Radio", "ce" }, Seen));
}

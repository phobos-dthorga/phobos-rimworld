using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The joint research fields' vote (docs/development/radio-data-links.md, DL89): each kind of evidence one vote, shared by strength.</summary>
public class EvidenceVoteRuleTests
{
    static int Order(string answer) => answer == "food" ? 0 : answer == "making" ? 1 : 2;

    [Fact]
    public void AVoteIsSharedByHowStronglyItPoints()
    {
        Dictionary<string, double> shares = EvidenceVoteRule.Shares(new Dictionary<string, double> { ["food"] = 3, ["making"] = 1, ["arms"] = 0 });
        Assert.Equal(0.75, shares["food"], 6);
        Assert.Equal(0.25, shares["making"], 6);
        Assert.False(shares.ContainsKey("arms"));
        Assert.Empty(EvidenceVoteRule.Shares(new Dictionary<string, double>()));
    }

    [Fact]
    public void ManyThingsUnlockedCountNoMoreThanOne()
    {
        // Crude distillation's case, at the default weights: a name pointing to food (2.5) is outvoted by its build tab's lean (1.5) and its description
        // (1.5) pointing to making, however many points each holds.
        var totals = new Dictionary<string, double>();
        EvidenceVoteRule.Add(totals, new Dictionary<string, double> { ["food"] = 2 }, 2.5);
        EvidenceVoteRule.Add(totals, new Dictionary<string, double> { ["making"] = 40 }, 1.5);
        EvidenceVoteRule.Add(totals, new Dictionary<string, double> { ["making"] = 1 }, 1.5);
        Assert.Equal("making", EvidenceVoteRule.Winner(totals, 0.75, Order));
    }

    [Fact]
    public void ATieGoesToTheFirstInOrderAndTooLittleIsGeneral()
    {
        var totals = new Dictionary<string, double> { ["making"] = 1, ["food"] = 1 };
        Assert.Equal("food", EvidenceVoteRule.Winner(totals, 0.75, Order));
        Assert.Null(EvidenceVoteRule.Winner(new Dictionary<string, double> { ["food"] = 0.5 }, 0.75, Order));
        Assert.Null(EvidenceVoteRule.Winner(new Dictionary<string, double>(), 0.75, Order));
    }

    [Fact]
    public void AKindWithNoWeightCastsNoVote()
    {
        var totals = new Dictionary<string, double>();
        EvidenceVoteRule.Add(totals, new Dictionary<string, double> { ["arms"] = 5 }, 0);
        Assert.Empty(totals);
    }
}

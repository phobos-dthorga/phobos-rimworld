using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class OrbitFilterRuleTests
{
    static readonly OrbitFilter AtFirst = new(Ours: true, Others: true, Dead: false, FaintElsewhere: false, HiddenKinds: new string[0]);
    static readonly OrbitFact Working = new(Ours: true, Kind: "Mail", Dead: false, Picked: false, RisesThere: true);

    [Fact]
    public void AtFirstOnlyTheDeadAreHidden()
    {
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working, AtFirst));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Ours = false }, AtFirst));
        Assert.Equal(OrbitShow.Hidden, OrbitFilterRule.Of(Working with { Dead = true }, AtFirst));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Dead = true }, AtFirst with { Dead = true }));
    }

    [Fact]
    public void WhoseItIsHidesOnlyThatSide()
    {
        Assert.Equal(OrbitShow.Hidden, OrbitFilterRule.Of(Working, AtFirst with { Ours = false }));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Ours = false }, AtFirst with { Ours = false }));
        Assert.Equal(OrbitShow.Hidden, OrbitFilterRule.Of(Working with { Ours = false }, AtFirst with { Others = false }));
    }

    [Fact]
    public void AHiddenKindIsHiddenForOursAloneAndANewKindAppears()
    {
        OrbitFilter noMail = AtFirst with { HiddenKinds = new[] { "Mail" } };
        Assert.Equal(OrbitShow.Hidden, OrbitFilterRule.Of(Working, noMail));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Ours = false }, noMail));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Kind = "New" }, noMail));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working with { Kind = "" }, AtFirst with { HiddenKinds = new[] { "" } }));
    }

    [Fact]
    public void OneThatNeverRisesThereIsFaintNotHiddenAndOnlyWhileAsked()
    {
        OrbitFact elsewhere = Working with { RisesThere = false };
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(elsewhere, AtFirst));
        Assert.Equal(OrbitShow.Faint, OrbitFilterRule.Of(elsewhere, AtFirst with { FaintElsewhere = true }));
        Assert.Equal(OrbitShow.Shown, OrbitFilterRule.Of(Working, AtFirst with { FaintElsewhere = true }));
        // Faint never brings back what another switch hides.
        Assert.Equal(OrbitShow.Hidden, OrbitFilterRule.Of(elsewhere with { Dead = true }, AtFirst with { FaintElsewhere = true }));
    }

    [Fact]
    public void TheSelectedOneIsAlwaysWhole()
    {
        var nothing = new OrbitFilter(false, false, false, true, new[] { "Mail" });
        OrbitShow show = OrbitFilterRule.Of(new OrbitFact(true, "Mail", Dead: true, Picked: true, RisesThere: false), nothing);
        Assert.Equal(OrbitShow.Picked, show);
        Assert.True(OrbitFilterRule.Line(show, on: false));
    }

    [Theory]
    [InlineData(OrbitShow.Hidden, true, false)]
    [InlineData(OrbitShow.Faint, true, true)]
    [InlineData(OrbitShow.Faint, false, false)]
    [InlineData(OrbitShow.Shown, true, true)]
    [InlineData(OrbitShow.Shown, false, false)]
    public void ALineFollowsItsMapsSwitch(OrbitShow show, bool on, bool drawn) => Assert.Equal(drawn, OrbitFilterRule.Line(show, on));
}

using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Asking code another mod wrote: one that fails rests, one that is slow is named, and the others go on (Framework 0.471.0; docs/development/radio-care-mail.md, CL43).</summary>
public class AskedCodeRuleTests
{
    readonly List<string> failed = new(), slow = new();
    double now;
    readonly AskedCodeRule<string> rule;

    public AskedCodeRuleTests() => rule = new AskedCodeRule<string>((key, error) => failed.Add(key + ": " + error.Message), (key, took) => slow.Add(key), () => now);

    int After(double milliseconds)
    {
        now += milliseconds;
        return 1;
    }

    [Fact]
    public void OneThatFailsIsNamedOnceAndNotAskedAgain_WhileTheOthersGoOn()
    {
        int asked = 0;
        for (int i = 0; i < 5; i++)
            Assert.Equal(-1, rule.Ask<int>("bad", () => { asked++; throw new InvalidOperationException("no"); }, -1, timed: false));
        Assert.Equal(1, asked);
        Assert.Equal(new[] { "bad: no" }, failed);
        Assert.True(rule.Rests("bad"));
        Assert.False(rule.Rests("good"));
        Assert.Equal(7, rule.Ask("good", () => 7, -1, timed: false));
    }

    [Fact]
    public void OneThatIsSlowIsNamedOnce_AndGoesOn()
    {
        for (int i = 1; i <= 10; i++)
        {
            Assert.Equal(1, rule.Ask("slow", () => After(AskedCodeRule<string>.SlowMs), 0, timed: true));
            Assert.Equal(i >= AskedCodeRule<string>.SlowTimes ? 1 : 0, slow.Count);
        }
        Assert.Empty(failed);
    }

    [Fact]
    public void TheFirstTimesAreNotHeldAgainstAnybody_AndNothingIsTimedUnlessAsked()
    {
        for (int i = 1; i < AskedCodeRule<string>.SlowTimes; i++) rule.Ask("starts slowly", () => After(100), 0, timed: true);
        for (int i = 0; i < 50; i++) rule.Ask("starts slowly", () => After(0.1), 0, timed: true);
        for (int i = 0; i < 50; i++) rule.Ask("nobody looks", () => After(100), 0, timed: false);
        Assert.Empty(slow);
    }

    [Fact]
    public void ALoadedSaveBeginsAgain()
    {
        rule.Ask<int>("bad", () => throw new InvalidOperationException("no"), 0, timed: false);
        rule.Clear();
        Assert.Equal(3, rule.Ask("bad", () => 3, 0, timed: false));
    }
}

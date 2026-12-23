using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Which seen-in-play notes need only a sample, and how many (Framework 0.863.0).</summary>
public class SeenSampleRuleTests
{
    [Theory]
    [InlineData("radio.machine-noise", true)]
    [InlineData("framework.standby.idle", true)]
    [InlineData("framework.standby.woke", true)]
    [InlineData("radio.machine-noise-merged", false)]
    [InlineData("Radio.Machine-Noise", false)]
    [InlineData("vehicles.field-refit", false)]
    public void Only_the_named_keys_are_sampled(string key, bool sampled) => Assert.Equal(sampled, SeenSampleRule.Sampled(key));

    [Fact]
    public void The_first_ten_things_of_a_case_are_noted()
    {
        int noted = 0;
        for (int thing = 0; thing < 300; thing++)
            if (!SeenSampleRule.Enough(noted)) noted++;
        Assert.Equal(10, noted);
    }
}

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
    // Framework 0.959.0: the keys noted once for each of dozens of things, as a save loads and in play.
    [InlineData("radio.machine-standby", true)]
    [InlineData("radio.engage-squelch", true)]
    [InlineData("patches.mech-power.standby", true)]
    [InlineData("radiation.course", true)]
    [InlineData("framework.recall-home", true)]
    [InlineData("radio.satellite-doppler", true)]
    [InlineData("radio.satellite-hop", true)]
    [InlineData("radio.air-company", true)]
    [InlineData("medical.nearest-left", true)]
    [InlineData("hygiene.bed-water", true)]
    // Their neighbours that expect figures stay whole: a note left out could be the fault.
    [InlineData("patches.mech-power.draw", false)]
    [InlineData("radiation.dose-taken", false)]
    [InlineData("radio.machine-noise-merged", false)]
    [InlineData("radio.radar-noise", false)]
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

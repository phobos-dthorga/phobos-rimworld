using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What a client state's people make of what they see at the colony (Radio 0.554.0).</summary>
public class ClientWitnessRuleTests
{
    const float Least = 20f;

    [Theory]
    [InlineData(0f, false)]
    [InlineData(20f, false)]
    [InlineData(20.1f, true)]
    [InlineData(100f, true)]
    public void AClientKeepsQuietWhileItStillDoesAsAsked(float loyalty, bool quiet) => Assert.Equal(quiet, ClientWitnessRule.KeepsQuiet(loyalty, Least));

    [Theory]
    [InlineData(-13, 32.2f, -10)]
    [InlineData(-20, 100f, -5)]
    [InlineData(-20, 20f, -20)]
    [InlineData(-20, 0f, -20)]
    [InlineData(-1, 100f, -1)]
    [InlineData(5, 100f, 5)]
    [InlineData(0, 100f, 0)]
    public void WrongsToItsOwnWeighLessTheMoreLoyalItIs(int loss, float loyalty, int expected) =>
        Assert.Equal(expected, ClientWitnessRule.OwnLoss(loss, loyalty, Least));
}

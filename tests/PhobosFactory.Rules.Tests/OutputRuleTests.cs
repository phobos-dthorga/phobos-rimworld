using Phobos.Factory.Rules;
using Xunit;

namespace Phobos.Factory.Rules.Tests;

public class OutputRuleTests
{
    private const int DeepHopper = 4; // Places on its one cell; VFE Factory's own hopper and bare floor have one.

    [Theory]
    [InlineData(1)]
    [InlineData(DeepHopper)]
    public void AHopperWithNoRoomIsLeftAlone(int places)
    {
        // The game puts a gun into a full cell all the same, and throws out what was there.
        Assert.Equal(OutputStep.Wait, OutputRule.NextStep(room: 0, begunByUs: false, madeFromMaterial: false, places));
        Assert.Equal(OutputStep.Wait, OutputRule.NextStep(room: 0, begunByUs: false, madeFromMaterial: true, places));
        Assert.Equal(OutputStep.Wait, OutputRule.NextStep(room: 0, begunByUs: true, madeFromMaterial: false, places));
    }

    [Fact]
    public void AnOrdinaryHopperIsPipeSystems()
    {
        Assert.Equal(OutputStep.PipeSystemPlaces, OutputRule.NextStep(room: 75, begunByUs: false, madeFromMaterial: false, 1));
        // One place left for a whole batch is still Pipe System's: it fills the stack and keeps count of the rest.
        Assert.Equal(OutputStep.PipeSystemPlaces, OutputRule.NextStep(room: 1, begunByUs: false, madeFromMaterial: false, 1));
    }

    [Fact]
    public void ADeepHopperIsOurs()
    {
        Assert.Equal(OutputStep.FillHopper, OutputRule.NextStep(room: 1, begunByUs: false, madeFromMaterial: false, DeepHopper));
        Assert.Equal(OutputStep.PipeSystemPlaces, OutputRule.NextStep(room: 4, begunByUs: false, madeFromMaterial: true, DeepHopper));
    }

    [Fact]
    public void ABatchWeBeganIsOursToFinishInAnyHopper() =>
        Assert.Equal(OutputStep.FillHopper, OutputRule.NextStep(room: 10, begunByUs: true, madeFromMaterial: false, 1));

    [Theory]
    [InlineData(DeepHopper, true)]
    [InlineData(1, false)]
    public void OnlyACellHoldingSeveralStacksTakesANewStack(int maxItemsInCell, bool fills) =>
        Assert.Equal(fills, OutputRule.FillsWholeCell(maxItemsInCell));

    [Theory]
    [InlineData(0, 65, 65)] // A human's meat, 75 of 140 out: Pipe System gets the rest, not the whole batch again.
    [InlineData(140, 65, 65)] // Its own count from before our step took over is never added.
    [InlineData(65, 0, 65)] // None of ours: Pipe System's stands.
    [InlineData(0, 0, 0)]
    public void ABatchPartWayOutAtTheUpdateComesOutOnce(int pipeSystems, int ours, int left) =>
        Assert.Equal(left, OutputRule.CarriedOver(pipeSystems, ours));

    [Fact]
    public void AGeneratedBillWaitsAtANumberTheItemCanReach()
    {
        Assert.Equal(1f, OutputRule.WaitLimit(75f, stackLimit: 1));
        Assert.Equal(25f, OutputRule.WaitLimit(75f, stackLimit: 25));
        Assert.Equal(75f, OutputRule.WaitLimit(75f, stackLimit: 500));
    }

    [Fact]
    public void AWaitLimitIsNeverZero() => Assert.Equal(1f, OutputRule.WaitLimit(0f, stackLimit: 75));

    [Theory]
    [InlineData(1f, 10, 1, 9f)] // A hand-held radio: the hopper fills to a stack of ten.
    [InlineData(1f, 1, 1, 1f)] // A gun never stacks: VFE's own limit stands.
    [InlineData(1f, 2, 1, 1f)] // Two to a stack: VFE's limit already fills it.
    [InlineData(30f, 25, 1, 30f)] // A limit already higher is never lowered.
    [InlineData(1f, 5, 5, 1f)] // A batch as big as a stack: nothing to raise.
    public void AMachiningBillFillsAStackOfWhatStacks(float vfeLimit, int stackLimit, int batch, float limit) =>
        Assert.Equal(limit, OutputRule.MachiningLimit(vfeLimit, stackLimit, batch));

    [Fact]
    public void ARaisedMachiningLimitFillsTheStackExactly()
    {
        // Pipe System merges while the stack holds no more than the limit, so the fullest stack is the limit plus one batch.
        Assert.Equal(10f, OutputRule.MachiningLimit(1f, stackLimit: 10, batch: 1) + 1);
    }
}

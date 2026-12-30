using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class HeapPictureRuleTests
{
    [Fact]
    public void An_empty_yard_shows_no_heap() => Assert.All(HeapPictureRule.Fill(new double[] { 0, 0, 0, 0 }, 25), heap => Assert.Equal(new BayHeap(-1, 0), heap));

    [Fact]
    public void A_full_yard_of_one_good_looks_full() => Assert.All(HeapPictureRule.Fill(new double[] { 0, 100, 0, 0 }, 25), heap => Assert.Equal(new BayHeap(1, 5), heap));

    [Fact]
    public void What_is_over_a_bay_never_takes_anothers_bay()
    {
        BayHeap[] heaps = HeapPictureRule.Fill(new double[] { 70, 10, 10, 10 }, 25);
        Assert.Equal(new[] { 0, 1, 2, 3 }, heaps.Select(heap => heap.Good));
        Assert.Equal(5, heaps[0].Size);
    }

    [Theory]
    [InlineData(0.001, 1)]
    [InlineData(0.08, 2)]
    [InlineData(0.28, 3)]
    [InlineData(0.52, 4)]
    [InlineData(0.80, 5)]
    [InlineData(3.0, 5)]
    public void A_larger_share_is_a_larger_heap(double share, int size) => Assert.Equal(size, HeapPictureRule.Size(share, 0));

    [Fact]
    public void A_stack_in_and_out_does_not_change_the_heap()
    {
        Assert.Equal(3, HeapPictureRule.Size(0.27, 3));
        Assert.Equal(2, HeapPictureRule.Size(0.27, 2));
        Assert.Equal(2, HeapPictureRule.Size(0.24, 3));
    }

    [Fact]
    public void Every_region_lies_on_its_sheet()
    {
        foreach (bool lying in new[] { false, true })
            for (int size = 1; size <= HeapPictureRule.Sizes; size++)
                for (int grain = 0; grain < 2; grain++)
                {
                    var (left, low, wide, high) = HeapPictureRule.Region(size, grain, lying);
                    Assert.True(left > 0 && low > 0 && left + wide < 1 && low + high < 1);
                }
    }
}

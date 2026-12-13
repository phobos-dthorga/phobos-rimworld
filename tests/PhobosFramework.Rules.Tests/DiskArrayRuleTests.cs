using System.Collections.Generic;
using Phobos.Framework.Computing;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>Disk arrays (Framework 0.661.0; docs/development/computers-kit.md, CK37).</summary>
public class DiskArrayRuleTests
{
    // Three hard disks of 500 GB at 100 MB a second, and one of 250 GB at 400 MB a second.
    static readonly List<StoreDisk> Three = new() { new(500, 100, 1), new(500, 100, 1), new(500, 100, 1) };
    static readonly List<StoreDisk> Mixed = new() { new(500, 100, 1), new(250, 400, 1) };
    const double Gb = 8e9, MbS = 8e6;

    [Fact]
    public void Separate_disks_are_the_store_as_before()
    {
        ArraySums sums = DiskArrayRule.Sum(DiskArray.Separate, Mixed, 2, 2, filling: false);
        Assert.Equal(750 * Gb, sums.RoomBits);
        Assert.Equal(100 * MbS, sums.BitsPerSecond);
        Assert.Equal(0, sums.CanLose);
    }

    [Fact]
    public void A_mirror_has_the_smallest_disks_room_and_can_lose_all_but_one()
    {
        ArraySums sums = DiskArrayRule.Sum(DiskArray.Mirrored, Three, 3, 3, filling: false);
        Assert.Equal(500 * Gb, sums.RoomBits);
        Assert.Equal(2, sums.CanLose);
        Assert.Equal(250 * Gb, DiskArrayRule.Sum(DiskArray.Mirrored, Mixed, 2, 2, false).RoomBits);
        Assert.True(DiskArrayRule.Holds(DiskArray.Mirrored, 3, 1));
        Assert.False(DiskArrayRule.Holds(DiskArray.Mirrored, 3, 0));
    }

    [Fact]
    public void A_checked_array_has_all_but_one_disks_room_and_can_lose_one()
    {
        ArraySums whole = DiskArrayRule.Sum(DiskArray.Checked, Three, 3, 3, filling: false);
        Assert.Equal(1000 * Gb, whole.RoomBits);
        Assert.Equal(200 * MbS, whole.BitsPerSecond);
        Assert.Equal(1, whole.CanLose);
        Assert.True(DiskArrayRule.Holds(DiskArray.Checked, 3, 2));
        Assert.False(DiskArrayRule.Holds(DiskArray.Checked, 3, 1));
    }

    [Fact]
    public void A_checked_array_short_of_a_disk_keeps_its_room_runs_slowly_and_can_lose_no_more()
    {
        var two = new List<StoreDisk> { new(500, 100, 1), new(500, 100, 0), new(500, 100, 1) };
        ArraySums shortOne = DiskArrayRule.Sum(DiskArray.Checked, two, 3, 2, filling: false);
        Assert.Equal(1000 * Gb, shortOne.RoomBits);
        Assert.Equal(200 * MbS * DiskArrayRule.ShortSpeedShare, shortOne.BitsPerSecond);
        Assert.Equal(0, shortOne.CanLose);
        Assert.Equal(200 * MbS * DiskArrayRule.ShortSpeedShare, DiskArrayRule.Sum(DiskArray.Checked, Three, 3, 3, filling: true).BitsPerSecond);
    }

    [Fact]
    public void Striping_alone_has_everything_and_loses_everything()
    {
        ArraySums sums = DiskArrayRule.Sum(DiskArray.Striped, Mixed, 2, 2, filling: false);
        Assert.Equal(500 * Gb, sums.RoomBits);
        Assert.Equal(200 * MbS, sums.BitsPerSecond);
        Assert.Equal(0, sums.CanLose);
        Assert.False(DiskArrayRule.Holds(DiskArray.Striped, 2, 1));
    }

    [Fact]
    public void Each_kind_needs_its_fewest_disks()
    {
        Assert.True(DiskArrayRule.Fits(DiskArray.Separate, 1));
        Assert.False(DiskArrayRule.Fits(DiskArray.Mirrored, 1));
        Assert.False(DiskArrayRule.Fits(DiskArray.Checked, 2));
        Assert.True(DiskArrayRule.Fits(DiskArray.Checked, 3));
        Assert.True(DiskArrayRule.Fits(DiskArray.Striped, 2));
    }

    [Fact]
    public void Filling_a_new_disk_writes_a_mirrors_whole_or_a_checked_arrays_share()
    {
        Assert.Equal(600, DiskArrayRule.FillBits(DiskArray.Mirrored, 600, 2, 2));
        Assert.Equal(300, DiskArrayRule.FillBits(DiskArray.Checked, 600, 3, 3));
        Assert.Equal(600, DiskArrayRule.FillBits(DiskArray.Checked, 600, 3, 4));
        Assert.Equal(0, DiskArrayRule.FillBits(DiskArray.Separate, 600, 1, 2));
    }

    [Fact]
    public void Files_lie_on_the_disk_where_they_start()
    {
        // Disks of 100 and 50: files of 60, 60 and 20 start at 0, 60 and 120, so on the first, the first and the second.
        Assert.Equal(new[] { 0, 0, 1 }, DiskArrayRule.Placement(new double[] { 60, 60, 20 }, new double[] { 100, 50 }));
        // A file starting past every disk is on none.
        Assert.Equal(new[] { 0, -1 }, DiskArrayRule.Placement(new double[] { 100, 10 }, new double[] { 100 }));
        Assert.Equal(new[] { -1 }, DiskArrayRule.Placement(new double[] { 10 }, new double[0]));
    }
}

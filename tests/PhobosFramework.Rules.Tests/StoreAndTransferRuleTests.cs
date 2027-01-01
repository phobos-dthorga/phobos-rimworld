using System.Collections.Generic;
using Phobos.Framework.Computing;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>The computers kit's store and transfer sums (Framework 0.640.0; docs/development/computers-kit.md, CK14 and CK17).</summary>
public class StoreAndTransferRuleTests
{
    static readonly List<StoredFile> Three = new() { new(40, false), new(30, true), new(20, false) };

    [Fact]
    public void Days_left_go_by_what_came_and_was_kept()
    {
        Assert.Equal(4, StoreRule.DaysLeft(60, 100, 100, 10)!.Value, 9);
        Assert.Equal(0, StoreRule.DaysLeft(120, 100, 100, 10)!.Value, 9);
        Assert.Null(StoreRule.DaysLeft(60, 100, 0, 10));
        Assert.Null(StoreRule.DaysLeft(0, 0, 100, 10));
    }

    [Fact]
    public void A_filling_store_is_told_of_once_until_there_is_room_again()
    {
        Assert.Equal((true, true), StoreRule.Warn(4, 0.9, false));
        Assert.Equal((false, true), StoreRule.Warn(3, 0.95, true));
        // A little better is not room to spare.
        Assert.Equal((false, true), StoreRule.Warn(8, 0.9, true));
        Assert.Equal((false, false), StoreRule.Warn(30, 0.9, true));
        Assert.Equal((false, false), StoreRule.Warn(null, 0.9, true));
        // A nearly empty store is never warned of.
        Assert.Equal((false, false), StoreRule.Warn(1, 0.2, false));
    }

    [Fact]
    public void A_file_that_fits_goes_in_under_every_setting()
    {
        foreach (StoreFull full in new[] { StoreFull.Waits, StoreFull.OldestGoes, StoreFull.Refused })
        {
            StoreAdmit admit = StoreRule.Admit(full, Three, 10, 100);
            Assert.True(admit.In);
            Assert.Empty(admit.Drop);
        }
    }

    [Fact]
    public void A_full_store_waits_loses_or_makes_room_as_set()
    {
        Assert.Equal(StoreAnswer.Waits, StoreRule.Admit(StoreFull.Waits, Three, 30, 100).Answer);
        Assert.Equal(StoreAnswer.Refused, StoreRule.Admit(StoreFull.Refused, Three, 30, 100).Answer);
        StoreAdmit room = StoreRule.Admit(StoreFull.OldestGoes, Three, 30, 100);
        Assert.True(room.In);
        // The oldest that may go is enough: the kept one stays, and the newest is not touched.
        Assert.Equal(new[] { 0 }, room.Drop);
    }

    [Fact]
    public void The_oldest_goes_past_a_kept_file()
    {
        // 90 used: room for 60 needs 50 out, so the 40 and then the 20 go; the kept 30 stays.
        Assert.Equal(new List<int> { 0, 2 }, StoreRule.MakeRoom(Three, 60, 100));
    }

    [Fact]
    public void Where_only_kept_files_are_left_nothing_goes_and_it_waits()
    {
        // Even with both loose files out, 30 kept and 80 new do not fit in 100.
        Assert.Null(StoreRule.MakeRoom(Three, 80, 100));
        StoreAdmit admit = StoreRule.Admit(StoreFull.OldestGoes, Three, 80, 100);
        Assert.Equal(StoreAnswer.Waits, admit.Answer);
        Assert.Empty(admit.Drop);
    }

    [Fact]
    public void Nearly_full_needs_something_that_could_go()
    {
        Assert.True(StoreRule.NearlyFull(95, 100, 10, anyLosable: true));
        Assert.False(StoreRule.NearlyFull(95, 100, 10, anyLosable: false));
        Assert.False(StoreRule.NearlyFull(50, 100, 10, anyLosable: true));
    }

    [Fact]
    public void A_transfer_moves_part_way_then_finishes_on_time()
    {
        var state = new TransferState(0, 100);
        Assert.False(TransferRule.Settle(ref state, 1000, 150, 10));
        Assert.Equal(500, state.Done);
        Assert.Equal(150, state.At);
        Assert.True(TransferRule.Settle(ref state, 1000, 400, 10));
        // Whole at tick 200, not at the look that found it so.
        Assert.Equal(200, state.At);
        Assert.Equal(1000, state.Done);
    }

    [Fact]
    public void A_transfer_with_no_speed_stays_put()
    {
        var state = new TransferState(10, 5);
        Assert.False(TransferRule.Settle(ref state, 100, 500, 0));
        Assert.Equal(new TransferState(10, 5), state);
        Assert.Null(TransferRule.TicksLeft(100, 10, 0));
        Assert.Equal(9, TransferRule.TicksLeft(100, 10, 10));
    }

    [Fact]
    public void Inside_a_home_the_slowest_link_sets_the_speed()
    {
        // A hard disk's 100 MB/s is 800 Mbit/s: slower than a gigabit cable, faster than an old tape.
        double disk = TransferRule.MegabytesPerSecond(100), cable = TransferRule.MegabitsPerSecond(1000), tape = TransferRule.MegabytesPerSecond(20);
        Assert.Equal(disk, TransferRule.Slowest(disk, cable, disk));
        Assert.Equal(tape, TransferRule.Slowest(disk, cable, tape));
        Assert.Equal(0, TransferRule.Slowest(disk, 0, disk));
    }

    [Fact]
    public void A_store_has_its_working_disks_room_at_the_slowest_ones_speed()
    {
        // A hard disk (500 GB, 100 MB/s) and an old tape (100 GB, 20 MB/s); a failed solid-state disk gives nothing.
        StoreDisks disks = StoreDiskRule.Sum(new[] { new StoreDisk(500, 100, 1), new StoreDisk(100, 20, 0.75), new StoreDisk(250, 400, 0) });
        Assert.Equal(600 * 8e9, disks.RoomBits);
        Assert.Equal(20 * 8e6, disks.SlowestBitsPerSecond);
        Assert.Equal(2, disks.Working);
        Assert.Equal(new StoreDisks(0, 0, 0), StoreDiskRule.Sum(new[] { new StoreDisk(250, 400, 0) }));
    }
}

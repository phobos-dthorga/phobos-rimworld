using System.Collections.Generic;

namespace Phobos.Framework.Computing;

/// <summary>
/// How a store's disks are joined (Framework 0.661.0; docs/development/computers-kit.md, CK37; the owner's cards of 13 Dec 2026, "A button on the
/// rack" and "One project, all three"). Saved by name.
/// </summary>
public enum DiskArray
{
    /// <summary>Each disk keeps its own files: room of all, speed of the slowest, and a failed disk loses what is on it.</summary>
    Separate,
    /// <summary>Every disk holds the same: room of the smallest, and it holds everything while one disk works.</summary>
    Mirrored,
    /// <summary>Striped with a spare disk's worth of checks (three or more): room of all but one, and it can lose any one disk.</summary>
    Checked,
    /// <summary>Striped only: room and speed of all, and any failure loses everything.</summary>
    Striped,
}

/// <summary>An array's room in bits, its speed in bits a second, and how many more of its disks may fail before it loses its files.</summary>
public readonly record struct ArraySums(double RoomBits, double BitsPerSecond, int CanLose);

/// <summary>
/// The sums of a disk array (Framework 0.661.0; CK37), game-free. An array is laid across <c>width</c> disks; <c>held</c> of them hold its data now
/// (fewer after a failure, until a new disk is filled). Room and speed follow the real kinds (RAID 1, 5 and 0), each from its smallest and slowest disk,
/// as real controllers lay them [C: a mixed array uses only the smallest disk's room on each].
/// </summary>
public static class DiskArrayRule
{
    /// <summary>A checked array short of a disk, or filling one, runs at half its speed [authored]: every read of the missing disk is worked out from the rest.</summary>
    public const double ShortSpeedShare = 0.5;

    /// <summary>The fewest disks each kind is made of.</summary>
    public static int Fewest(DiskArray kind) => kind switch
    {
        DiskArray.Mirrored => 2,
        DiskArray.Checked => 3,
        DiskArray.Striped => 2,
        _ => 1,
    };

    /// <summary>Whether it can be laid on this many working disks.</summary>
    public static bool Fits(DiskArray kind, int disks) => disks >= Fewest(kind);

    /// <summary>
    /// Room, speed and what it can lose, from its working disks. A separate store is <see cref="StoreDiskRule.Sum"/>'s. An array keeps the room of its
    /// whole width while short of a disk, since its files are still all on it.
    /// </summary>
    public static ArraySums Sum(DiskArray kind, IReadOnlyList<StoreDisk> disks, int width, int held, bool filling)
    {
        if (kind == DiskArray.Separate)
        {
            StoreDisks separate = StoreDiskRule.Sum(disks);
            return new ArraySums(separate.RoomBits, separate.SlowestBitsPerSecond, 0);
        }
        double smallest = double.MaxValue, slowest = double.MaxValue;
        int working = 0;
        foreach (StoreDisk disk in disks)
        {
            if (disk.Working <= 0) continue;
            smallest = System.Math.Min(smallest, disk.Gb * 8e9);
            slowest = System.Math.Min(slowest, disk.MbPerSecond * 8e6);
            working++;
        }
        if (working == 0 || held <= 0 || width <= 0) return new ArraySums(0, 0, 0);
        return kind switch
        {
            DiskArray.Mirrored => new ArraySums(smallest, slowest, held - 1),
            DiskArray.Checked => new ArraySums((width - 1) * smallest, (width - 1) * slowest * (held < width || filling ? ShortSpeedShare : 1), held < width ? 0 : 1),
            _ => new ArraySums(width * smallest, width * slowest, 0),
        };
    }

    /// <summary>Whether an array laid across <paramref name="width"/> disks still holds its files with <paramref name="held"/> of them left.</summary>
    public static bool Holds(DiskArray kind, int width, int held) => kind switch
    {
        DiskArray.Mirrored => held >= 1,
        DiskArray.Checked => held >= width - 1,
        DiskArray.Striped => held >= width,
        _ => true,
    };

    /// <summary>
    /// What filling new disks writes: a mirror copies everything onto the new disk, a checked array one disk's share, from the rest. Growing a checked array
    /// or a striped one onto more disks lays everything out again [simplification: a real controller's reshape is longer still].
    /// </summary>
    public static double FillBits(DiskArray kind, double usedBits, int width, int toWidth) => kind switch
    {
        DiskArray.Mirrored => usedBits,
        DiskArray.Checked when toWidth == width && width > 1 => usedBits / (width - 1),
        DiskArray.Separate => 0,
        _ => usedBits,
    };

    /// <summary>
    /// Which disk each file of a separate store is on (Framework 0.661.0; CK8, "a failed disk loses what only it held"): files are laid one after another
    /// in the order they came onto the store, filling the disks in their slot order; a file is on the disk where it starts. -1 for one past them all.
    /// </summary>
    public static int[] Placement(IReadOnlyList<double> fileBits, IReadOnlyList<double> diskBits)
    {
        var on = new int[fileBits.Count];
        double at = 0, end = diskBits.Count > 0 ? diskBits[0] : 0;
        int disk = 0;
        for (int i = 0; i < fileBits.Count; i++)
        {
            while (disk < diskBits.Count && at >= end)
            {
                disk++;
                if (disk < diskBits.Count) end += diskBits[disk];
            }
            on[i] = disk < diskBits.Count ? disk : -1;
            at += fileBits[i];
        }
        return on;
    }
}

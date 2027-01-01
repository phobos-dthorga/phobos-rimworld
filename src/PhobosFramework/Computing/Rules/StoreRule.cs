using System.Collections.Generic;

namespace Phobos.Framework.Computing;

/// <summary>
/// What a store does when a new file will not fit (Framework 0.640.0; docs/development/computers-kit.md, CK14, and the owner's card of 13 Dec
/// 2026: "Offer all three as settings, in the appropriate areas"). Saved by name.
/// </summary>
public enum StoreFull
{
    /// <summary>The new file waits where it came in (a home's radio station) until there is room. Nothing is lost.</summary>
    Waits,
    /// <summary>The oldest files nobody marked to keep make room for it, as a recon satellite's memory has since Radio 0.398.0 (RS6).</summary>
    OldestGoes,
    /// <summary>What does not fit is lost, and a message says what.</summary>
    Refused,
}

/// <summary>A file in a store, as the store's sums see it: its size, and whether it must not be pushed out to make room.</summary>
/// <param name="Bits">How much room it takes.</param>
/// <param name="Keep">Asked for, marked to keep, or partly sent: never pushed out.</param>
public readonly record struct StoredFile(double Bits, bool Keep);

/// <summary>What became of a new file: in, waiting, lost, or in once the files at <see cref="Drop"/> are gone.</summary>
public enum StoreAnswer { Fits, Waits, Refused }

/// <summary>A store's answer for a new file, and which files (by their place in the list given, oldest first) go to make room for it.</summary>
public readonly record struct StoreAdmit(StoreAnswer Answer, IReadOnlyList<int> Drop)
{
    public bool In => Answer == StoreAnswer.Fits;
}

/// <summary>
/// Room in a store (Framework 0.640.0; computers kit, CK14): a home server's disks, and a satellite's memory, which is a store of the same kind
/// (the owner's card of 13 Dec 2026, "Satellite memory as a disk"). Game-free.
/// <para>The make-room and nearly-full sums were the Radio's recon satellites' (Radio 0.398.0, RS6, then in ReconRule), moved here unchanged.</para>
/// </summary>
public static class StoreRule
{
    /// <summary>How much room the files take.</summary>
    public static double Used(IReadOnlyList<StoredFile> files)
    {
        double used = 0;
        foreach (StoredFile file in files) used += file.Bits;
        return used;
    }

    /// <summary>
    /// Making room for a new file of <paramref name="needBits"/>: which of the files go, oldest first, so it fits in <paramref name="roomBits"/>.
    /// Only files not marked <see cref="StoredFile.Keep"/> go. Null when even that leaves too little room, and nothing should go.
    /// </summary>
    /// <param name="files">The files in the store, oldest first.</param>
    public static List<int>? MakeRoom(IReadOnlyList<StoredFile> files, double needBits, double roomBits)
    {
        double used = Used(files);
        var drop = new List<int>();
        for (int i = 0; i < files.Count && used + needBits > roomBits; i++)
        {
            if (files[i].Keep) continue;
            drop.Add(i);
            used -= files[i].Bits;
        }
        return used + needBits <= roomBits ? drop : null;
    }

    /// <summary>
    /// Whether a store is near enough full that the next file of <paramref name="nextBits"/> will push out an older one unseen: the room left is
    /// less than that, and something that could go is in it.
    /// </summary>
    public static bool NearlyFull(double usedBits, double roomBits, double nextBits, bool anyLosable) =>
        anyLosable && roomBits - usedBits < nextBits;

    /// <summary>
    /// What a store does with a new file under its setting: in if it fits; otherwise it waits, the oldest that may go make room, or it is lost.
    /// Where the oldest cannot make room enough (all kept), nothing goes and the file waits or is lost as the store would with no room at all:
    /// <see cref="StoreFull.OldestGoes"/> then answers as <see cref="StoreFull.Waits"/> does, so nothing is lost for want of room it could not make.
    /// </summary>
    public static StoreAdmit Admit(StoreFull full, IReadOnlyList<StoredFile> files, double needBits, double roomBits)
    {
        if (Used(files) + needBits <= roomBits) return new StoreAdmit(StoreAnswer.Fits, System.Array.Empty<int>());
        return full switch
        {
            StoreFull.OldestGoes when MakeRoom(files, needBits, roomBits) is { } drop => new StoreAdmit(StoreAnswer.Fits, drop),
            StoreFull.Refused => new StoreAdmit(StoreAnswer.Refused, System.Array.Empty<int>()),
            _ => new StoreAdmit(StoreAnswer.Waits, System.Array.Empty<int>()),
        };
    }

    /// <summary>How many days back a store's pace is looked at, and how few days of room are worth a warning [A] (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF8).</summary>
    public const int PaceDays = 10, WarnDays = 5;

    /// <summary>A store emptier than this is never warned of, whatever its pace [A]: one large file in a nearly empty store is no trend.</summary>
    public const double WarnFrom = 0.5;

    /// <summary>
    /// How many days of room are left at the pace of the last days: what came in them and is still kept, a day. Null where nothing came, or there is no room to speak of.
    /// </summary>
    /// <param name="cameBits">The size of the files still kept that came in the days looked at.</param>
    /// <param name="days">How many days those were: fewer than <see cref="PaceDays"/> in a young colony.</param>
    public static double? DaysLeft(double usedBits, double roomBits, double cameBits, double days) =>
        roomBits <= 0 || cameBits <= 0 || days <= 0 ? null : System.Math.Max(0, roomBits - usedBits) / (cameBits / days);

    /// <summary>
    /// Whether the player is to be warned that a store is filling, and whether one already given still stands: given once as few days are left, and again only after there was room to
    /// spare in between.
    /// </summary>
    public static (bool Tell, bool Told) Warn(double? daysLeft, double share, bool told)
    {
        if (daysLeft is { } left && share >= WarnFrom && left <= WarnDays) return (!told, true);
        return (false, told && (daysLeft ?? double.MaxValue) <= WarnDays * 2 && share >= WarnFrom);
    }

    /// <summary>The share of a store in use, nought to one; nought for a store with no room.</summary>
    public static double Share(double usedBits, double roomBits) => roomBits > 0 ? System.Math.Clamp(usedBits / roomBits, 0, 1) : 0;
}

/// <summary>A disk of a store as its sums see it: its room, its speed, and how well it works (nought: failed).</summary>
public readonly record struct StoreDisk(double Gb, double MbPerSecond, double Working);

/// <summary>A store's disks together: their room in bits, the slowest working disk's speed in bits a second, and how many work.</summary>
public readonly record struct StoreDisks(double RoomBits, double SlowestBitsPerSecond, int Working);

public static class StoreDiskRule
{
    /// <summary>
    /// A store's room and speed from its disks (Framework 0.640.0; CK14): the room of every disk that works, and the slowest of their speeds, since a
    /// file may be on any of them [simplification: no striping before arrays, CK37]. A failed disk gives neither.
    /// </summary>
    public static StoreDisks Sum(IReadOnlyList<StoreDisk> disks)
    {
        double room = 0, slowest = double.MaxValue;
        int working = 0;
        foreach (StoreDisk disk in disks)
        {
            if (disk.Working <= 0) continue;
            room += disk.Gb * 8e9;
            slowest = System.Math.Min(slowest, disk.MbPerSecond * 8e6);
            working++;
        }
        return new StoreDisks(room, working > 0 ? slowest : 0, working);
    }
}

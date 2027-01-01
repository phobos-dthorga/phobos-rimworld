using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Machines;
using RimWorld;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// Copies of a home's files on a second rack (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF10): once a file is on the store, it goes on to the second rack
/// over the same network, what is kept for good first and then the oldest. A file the store loses that has a copy is not lost: it waits like a new one and comes to the store again in its
/// own time. Which kinds are copied is the player's. A second rack made the store brings its copies with it.
/// <para>Its disks are separate [simplification]: one that fails takes the newest copies with it, which are then made again while there is room.</para>
/// <para>Cost: nothing with no second rack. With one, its disks are summed and one file is moved on at the store's own look.</para>
/// </summary>
public sealed partial class MapComponent_PhobosDataStore
{
    // Saved: the rack, the names of the files on it, the kinds left out, and the copy under way.
    Thing? copyRack;
    List<string> onCopy = new();
    List<PhobosFileKindDef> notCopied = new();
    string secondCopying = "";
    double secondDone, secondAt;

    // Worked out at each look, never saved.
    HashSet<string>? copySet;
    double copyUsed, copyRoom;
    int copyWaiting;
    CopyWhy copyWhy = CopyWhy.NoRack;

    enum CopyWhy { None, NoRack, Off, NoDisks, NotJoined, StoreDown }

    /// <summary>The rack that holds the copies, while it stands here.</summary>
    public Thing? CopyRack => copyRack is { Spawned: true } standing && standing.Map == map ? standing : null;

    public bool IsCopyRack(Thing thing) => copyRack == thing;

    /// <summary>Why a rack cannot hold the copies of this home's files; null when it can.</summary>
    public string? CannotCopyTo(Thing thing) => Rack == null ? "PhobosCopies_NoStore".Translate().Resolve() : rack == thing ? "PhobosCopies_IsStore".Translate().Resolve() : null;

    /// <summary>Makes a rack hold the copies. They are made as the network carries them.</summary>
    public void KeepCopiesOn(Thing thing)
    {
        if (CannotCopyTo(thing) != null) return;
        ForgetCopies();
        copyRack = thing;
        secondAt = Find.TickManager.TicksGame;
        Changed();
        if (Seen.Wants("computing.copies-marked")) Seen.Note("computing.copies-marked", null, map.Parent.Label + ": " + thing.LabelShort);
    }

    public void StopCopies(Thing thing)
    {
        if (copyRack != thing) return;
        ForgetCopies();
        Changed();
    }

    void ForgetCopies()
    {
        copyRack = null;
        onCopy.Clear();
        copySet = null;
        secondCopying = "";
        secondDone = 0;
    }

    /// <summary>Whether a kind of file is copied, and choosing it. What is there already of a kind left out is let go at the next look.</summary>
    public bool Copies(PhobosFileKindDef kind) => !notCopied.Contains(kind);

    public void SetCopies(PhobosFileKindDef kind, bool on)
    {
        if (on) notCopied.Remove(kind);
        else if (!notCopied.Contains(kind)) notCopied.Add(kind);
        Changed();
    }

    /// <summary>Whether a file lies on the second rack too.</summary>
    public bool HasCopy(IDataFile file) => CopyRack != null && (copySet ??= new HashSet<string>(onCopy)).Contains(file.FileKey);

    /// <summary>Something spoiled a file on the store: with a copy it is not lost, and comes again. Whether it has one.</summary>
    public bool ComesBack(IDataFile file)
    {
        if (!HasCopy(file)) return false;
        onStore.Remove(file.FileKey);
        onSet = null;
        Changed();
        return true;
    }

    CopyWhy WhyNoCopies(out double slowest)
    {
        (copyRoom, slowest) = (0, double.MaxValue);
        if (CopyRack is not { } second) return CopyWhy.NoRack;
        if (second.TryGetComp<CompPhobosMachine>() is not { } machine) return CopyWhy.NoDisks;
        foreach (MachinePart part in machine.Parts)
        {
            if (part.working <= 0 || part.def?.GetModExtension<PhobosComputerPartExtension>() is not { role: PartRole.Storage } disk) continue;
            copyRoom += disk.storageGb * 8e9;
            slowest = Math.Min(slowest, TransferRule.MegabytesPerSecond(disk.storageMbPerSecond));
        }
        if (copyRoom <= 0) return CopyWhy.NoDisks;
        if (!machine.Running || machine.Shed) return CopyWhy.Off;
        if (why is not (StoreWhy.None or StoreWhy.NoWayIn)) return CopyWhy.StoreDown;
        return Network() is { } net && second.TryGetComp<CompPhobosDataPort>()?.Network(out _) == net ? CopyWhy.None : CopyWhy.NotJoined;
    }

    /// <summary>Lets go of copies whose file is gone or whose room is, and moves the one under way on to now.</summary>
    void LookAtCopies(List<(IDataFile File, IDataFileSource Source)> all, double now)
    {
        if (copyRack is { Destroyed: true }) ForgetCopies();
        copyWhy = WhyNoCopies(out double slowest);
        if (copyWhy == CopyWhy.NoRack) return;
        var byKey = new Dictionary<string, IDataFile>();
        foreach (var one in all)
            if (Copies(one.File.FileKind)) byKey[one.File.FileKey] = one.File;
        onCopy.RemoveAll(key => !byKey.ContainsKey(key));
        copyUsed = onCopy.Sum(key => byKey[key].FileBits);
        // A disk of its failed or was taken out: the newest copies go, and are made again while there is room.
        for (int i = onCopy.Count - 1; i >= 0 && copyUsed > copyRoom; i--)
        {
            copyUsed -= byKey[onCopy[i]].FileBits;
            onCopy.RemoveAt(i);
        }
        copySet = new HashSet<string>(onCopy);
        double bitsPerTick = copyWhy != CopyWhy.None ? 0
            : TransferRule.Slowest(sums.BitsPerSecond, slowest, TransferRule.MegabitsPerSecond(Network()?.SlowestMbitPerSecond ?? 0)) * TransferRule.SecondsPerTick;
        List<IDataFile> wanted = byKey.Values.Where(file => !copySet.Contains(file.FileKey) && OnStoreNow(file)).OrderByDescending(static file => file.FileKeep).ThenBy(static file => file.FileSince).ToList();
        copyWaiting = wanted.Count;
        foreach (IDataFile next in wanted.Take(MostPerLook))
        {
            if (copyUsed + next.FileBits > copyRoom) continue;
            if (next.FileKey != secondCopying) (secondCopying, secondDone, secondAt) = (next.FileKey, 0, Math.Max(secondAt, now - LookTicks));
            if (bitsPerTick <= 0) break;
            var copy = new TransferState(secondDone, secondAt);
            bool whole = TransferRule.Settle(ref copy, next.FileBits, now, bitsPerTick);
            (secondDone, secondAt) = (copy.Done, copy.At);
            if (!whole) return;
            onCopy.Add(next.FileKey);
            copySet.Add(next.FileKey);
            copyUsed += next.FileBits;
            copyWaiting--;
            (secondCopying, secondDone) = ("", 0);
            Version++;
            if (Seen.Wants("computing.file-copied", null, next.FileKind.NoteName)) Seen.Note("computing.file-copied", null, map.Parent.Label + ": " + next.FileLabel, next.FileKind.NoteName);
        }
        // Nothing moves, or nothing is left to move: no time is owed to what comes next.
        secondAt = now;
        if (bitsPerTick > 0) (secondCopying, secondDone) = ("", 0);
    }

    bool OnStoreNow(IDataFile file) => (onSet ??= new HashSet<string>(onStore)).Contains(file.FileKey);

    /// <summary>The copies in a line, for both racks' panes and the Files window; null with no second rack.</summary>
    public string? CopiesLine()
    {
        if (CopyRack == null) return null;
        if (dirty) Look();
        string line = "PhobosCopies_Line".Translate(onCopy.Count.Named("COUNT"), DataWords.Size(copyUsed).Named("USED"), DataWords.Size(copyRoom).Named("ROOM")).Resolve();
        string? wait = copyWhy switch
        {
            CopyWhy.Off => "PhobosCopies_Off".Translate().Resolve(),
            CopyWhy.NoDisks => "PhobosCopies_NoDisks".Translate().Resolve(),
            CopyWhy.NotJoined => "PhobosCopies_NotJoined".Translate().Resolve(),
            _ when copyWaiting > 0 && secondCopying.Length > 0 => "PhobosCopies_Making".Translate(copyWaiting.Named("COUNT")).Resolve(),
            _ when copyWaiting > 0 => "PhobosCopies_Full".Translate(copyWaiting.Named("COUNT")).Resolve(),
            _ => null,
        };
        return wait == null ? line : line + " " + wait;
    }

    void ExposeCopies()
    {
        Scribe_References.Look(ref copyRack, "PhobosStoreCopyRack");
        Scribe_Collections.Look(ref onCopy, "PhobosStoreCopies", LookMode.Value);
        Scribe_Collections.Look(ref notCopied, "PhobosStoreNotCopied", LookMode.Def);
        Scribe_Values.Look(ref secondCopying, "PhobosStoreSecondCopying", "");
        Scribe_Values.Look(ref secondDone, "PhobosStoreSecondDone");
        Scribe_Values.Look(ref secondAt, "PhobosStoreSecondAt");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        onCopy ??= new List<string>();
        notCopied ??= new List<PhobosFileKindDef>();
        notCopied.RemoveAll(static kind => kind == null);
        secondCopying ??= "";
        copySet = null;
    }
}

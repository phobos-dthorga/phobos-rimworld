using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Framework.Machines;
using LudeonTK;
using RimWorld;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>What a file is, for the words and the store's page (Framework 0.640.0; docs/development/computers-kit.md, CK13).</summary>
public enum DataFileKind { Picture, Mail, Copy }

/// <summary>
/// For modders (Framework 0.640.0; computers kit, CK13; the owner's card of 13 Dec 2026, "Files as one record"): one shape for every piece of data a
/// home keeps, whatever made it: a recon picture, a letter, a copy sent between homes. The store, the network and later the uses list them alike.
/// </summary>
public interface IDataFile
{
    /// <summary>Its name among a home's files, the same from load to load: a kind and a number, such as "picture:14".</summary>
    string FileKey { get; }
    /// <summary>What it is, as a player reads it.</summary>
    string FileLabel { get; }
    double FileBits { get; }
    DataFileKind FileKind { get; }
    /// <summary>When it was made or came, in ticks: the store takes the oldest first.</summary>
    long FileSince { get; }
    /// <summary>Asked for, marked to keep or pinned: never deleted to make room.</summary>
    bool FileKeep { get; }
}

/// <summary>For modders (Framework 0.640.0): a kind of file a home keeps, registered once (<see cref="DataFiles.Register"/>).</summary>
public interface IDataFileSource
{
    /// <summary>Adds the files kept at a home to the list.</summary>
    void FilesAt(Map home, List<IDataFile> into);
    /// <summary>Deletes a file to make room; whether it could.</summary>
    bool Drop(IDataFile file);
}

/// <summary>
/// The kinds of file a home keeps, and what a home's store does with a new one (Framework 0.640.0; CK13 to CK15). The Radio Framework registers its
/// recon pictures, and D'thorga Framework its mail, so the kit names neither.
/// <para>Cost: nothing at a home with no store. With one, a new file sums the home's files once.</para>
/// </summary>
public static class DataFiles
{
    static readonly List<IDataFileSource> sources = new();

    /// <summary>What a full store does: the Framework's setting, given here by the Framework (the kit reads no setting of its own).</summary>
    public static Func<StoreFull> Full = static () => StoreFull.Waits;

    public static void Register(IDataFileSource source)
    {
        if (!sources.Contains(source)) sources.Add(source);
    }

    /// <summary>Every file kept at a home, oldest first, with what keeps it.</summary>
    public static List<(IDataFile File, IDataFileSource Source)> At(Map home)
    {
        var all = new List<(IDataFile, IDataFileSource)>();
        var some = new List<IDataFile>();
        foreach (IDataFileSource source in sources)
        {
            some.Clear();
            source.FilesAt(home, some);
            foreach (IDataFile file in some) all.Add((file, source));
        }
        all.Sort(static (a, b) => a.Item1.FileSince != b.Item1.FileSince ? a.Item1.FileSince.CompareTo(b.Item1.FileSince) : string.CompareOrdinal(a.Item1.FileKey, b.Item1.FileKey));
        return all;
    }

    /// <summary>
    /// A new file comes to a home: whether it is kept. With no store that works, it is, as before the kit. With one, the store's setting says (CK14): a
    /// file that would not fit waits at the station; or the oldest files nobody keeps are deleted to make room, with a message; or it is lost, with a
    /// message. A file marked to keep is never lost on arrival: it waits instead.
    /// </summary>
    public static bool Arrive(Map? home, IDataFile file)
    {
        if (home?.GetComponent<MapComponent_PhobosDataStore>() is not { } store || !store.Works) return true;
        List<(IDataFile File, IDataFileSource Source)> files = At(home);
        StoreFull full = Full();
        if (file.FileKeep && full == StoreFull.Refused) full = StoreFull.Waits;
        StoreAdmit admit = StoreRule.Admit(full, files.ConvertAll(static one => new StoredFile(one.File.FileBits, one.File.FileKeep)), file.FileBits, store.RoomBits);
        if (admit.Answer == StoreAnswer.Refused)
        {
            Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreFull, "PhobosComputing_StoreRefused".Translate(file.FileLabel.Named("FILE"), home.Parent.LabelCap.Named("HOME")), store.Rack);
            if (Seen.Wants("computing.store-full", null, "refused")) Seen.Note("computing.store-full", null, home.Parent.Label + ": " + file.FileLabel, "refused");
            return false;
        }
        if (admit.Drop.Count > 0)
        {
            int gone = 0;
            foreach (int index in admit.Drop)
                if (files[index].Source.Drop(files[index].File)) gone++;
            if (gone > 0)
            {
                Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreFull, "PhobosComputing_StoreDropped".Translate(gone.Named("COUNT"), file.FileLabel.Named("FILE"), home.Parent.LabelCap.Named("HOME")), store.Rack);
                if (Seen.Wants("computing.store-full", null, "oldest")) Seen.Note("computing.store-full", null, home.Parent.Label + ": " + gone + " for " + file.FileLabel, "oldest");
            }
        }
        else if (admit.Answer == StoreAnswer.Waits && Seen.Wants("computing.store-full", null, "waits"))
            Seen.Note("computing.store-full", null, home.Parent.Label + ": " + file.FileLabel, "waits");
        store.Changed();
        return true;
    }

    /// <summary>Whether a file is on its home's store, and readable at any computer on the store's network (the owner's card of 13 Dec 2026, "Read anywhere").</summary>
    public static bool OnStore(Map? home, IDataFile file) => home?.GetComponent<MapComponent_PhobosDataStore>() is { } store && store.OnStore(file);
}

/// <summary>Why a home's store does not work, or what its files wait for.</summary>
public enum StoreWhy { None, NoStore, Off, NoDisks, NoWayIn }

/// <summary>
/// A home's store (Framework 0.640.0; computers kit, CK14, CK15 and CK17; the owner's cards of 13 Dec 2026, "A mark on any rack" and "Read anywhere"): a
/// server rack marked as the home's store. Its room is its working disks'. A home's files (<see cref="DataFiles"/>) come to it from the radio station
/// over the network, oldest first, at the slowest of the network and its slowest disk (<see cref="TransferRule"/>); one on the store can be used at
/// any computer on the store's network. Without a store, or while it does not work, every file is kept at the station, as before the kit.
/// <para>One a home [A]: the card said one a colony, but two homes have no cable between them, so each home's store serves that home. Marking another
/// rack makes it the store; its files come again from the station [simplification: the station keeps what it received until the store holds it].</para>
/// <para>Cost: nothing at a home with no store. With one, a look every <see cref="LookTicks"/> ticks: the home's files summed, and the file being
/// copied settled. Saved: the rack, the names of the files on it, and the copy under way.</para>
/// </summary>
public sealed class MapComponent_PhobosDataStore : MapComponent
{
    public const int LookTicks = 250;
    /// <summary>The most files one look settles, so a home with thousands of small letters copies them over several looks [authored].</summary>
    const int MostPerLook = 200;

    Thing? rack;
    List<string> onStore = new();
    string copying = "";
    double copyDone, copyAt;

    HashSet<string>? onSet;
    StoreDisks disks;
    double usedBits;
    int files, waiting;
    StoreWhy why = StoreWhy.NoStore;
    bool dirty = true;

    public MapComponent_PhobosDataStore(Map map) : base(map) { }

    /// <summary>The rack that is the home's store, while it stands here.</summary>
    public Thing? Rack => rack is { Spawned: true } standing && standing.Map == map ? standing : null;

    /// <summary>Whether the store holds files now: the rack stands, runs, and has a working disk. As at its last look, at most <see cref="LookTicks"/> old.</summary>
    public bool Works
    {
        get
        {
            if (dirty && rack != null) Look();
            return Rack != null && why is StoreWhy.None or StoreWhy.NoWayIn;
        }
    }

    public double RoomBits => Works ? Room : 0;

    /// <summary>The disks' room, or less while the dev action has made the store full (until the game is loaded again).</summary>
    double Room => testRoomBits is { } test ? System.Math.Min(test, disks.RoomBits) : disks.RoomBits;
    double? testRoomBits;

    /// <summary>For the test list (Framework 0.640.0): the store counts as full at what it holds now, until the game is loaded again. Saved nowhere.</summary>
    [DebugAction(DebugCategory.Name, "Computers: make the home's store full (test)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void MakeFull()
    {
        if (Find.CurrentMap?.GetComponent<MapComponent_PhobosDataStore>() is not { } store || store.Rack == null)
        {
            Messages.Message("No server rack is this home's store.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        store.Look();
        store.testRoomBits = store.usedBits;
        store.Changed();
    }

    public void Changed() => dirty = true;

    /// <summary>Makes a rack the home's store; its files come to it from the station.</summary>
    public void Mark(Thing thing)
    {
        rack = thing;
        onStore.Clear();
        onSet = null;
        copying = "";
        copyDone = 0;
        Changed();
        if (Seen.Wants("computing.store-marked")) Seen.Note("computing.store-marked", null, map.Parent.Label + ": " + thing.LabelShort);
    }

    public void Unmark(Thing thing)
    {
        if (rack != thing) return;
        rack = null;
        onStore.Clear();
        onSet = null;
        copying = "";
        Changed();
    }

    public bool IsStore(Thing thing) => rack == thing;

    public bool OnStore(IDataFile file)
    {
        if (!Works) return false;
        onSet ??= new HashSet<string>(onStore);
        return onSet.Contains(file.FileKey);
    }

    /// <summary>Whether a computer can use the store's files: it is the store, or on the store's network.</summary>
    public bool Reaches(Thing computer)
    {
        if (Rack is not { } store || !Works) return false;
        if (computer == store) return true;
        DataNetwork? here = computer.TryGetComp<CompPhobosDataPort>()?.Network(out _);
        return here != null && store.TryGetComp<CompPhobosDataPort>()?.Network(out _) == here;
    }

    CompPhobosMachine? Machine => Rack?.TryGetComp<CompPhobosMachine>();

    StoreWhy Why()
    {
        if (Rack is not { } store) return StoreWhy.NoStore;
        if (Machine is { } machine && (!machine.Running || machine.Shed)) return StoreWhy.Off;
        disks = Disks(store);
        if (disks.Working == 0) return StoreWhy.NoDisks;
        return Network() is { Gateways: > 0 } ? StoreWhy.None : StoreWhy.NoWayIn;
    }

    DataNetwork? Network() => Rack?.TryGetComp<CompPhobosDataPort>()?.Network(out _);

    StoreDisks Disks(Thing store)
    {
        var list = new List<StoreDisk>();
        if (store.TryGetComp<CompPhobosMachine>() is { } machine)
            foreach (MachinePart part in machine.Parts)
                if (part.def?.GetModExtension<PhobosComputerPartExtension>() is { role: PartRole.Storage } disk)
                    list.Add(new StoreDisk(disk.storageGb, disk.storageMbPerSecond, part.working));
        return StoreDiskRule.Sum(list);
    }

    public override void MapComponentTick()
    {
        if (rack == null || Find.TickManager.TicksGame % LookTicks != 0 && !dirty) return;
        Look();
    }

    /// <summary>Sums the home's files, and moves the copy under way on to now.</summary>
    void Look()
    {
        dirty = false;
        if (rack is { Destroyed: true }) rack = null;
        why = Why();
        List<(IDataFile File, IDataFileSource Source)> all = DataFiles.At(map);
        files = all.Count;
        if (why is StoreWhy.NoStore or StoreWhy.Off or StoreWhy.NoDisks)
        {
            waiting = files;
            usedBits = 0;
            return;
        }
        using (PhobosTiming.Measure("data store"))
        {
            var present = new HashSet<string>();
            foreach (var one in all) present.Add(one.File.FileKey);
            onStore.RemoveAll(key => !present.Contains(key));
            onSet = new HashSet<string>(onStore);
            usedBits = 0;
            foreach (var one in all)
                if (onSet.Contains(one.File.FileKey)) usedBits += one.File.FileBits;
            // A disk taken out or failed: the newest files on it no longer fit, and are kept at the station again [simplification].
            for (int i = all.Count - 1; i >= 0 && usedBits > Room; i--)
            {
                if (!onSet.Remove(all[i].File.FileKey)) continue;
                onStore.Remove(all[i].File.FileKey);
                usedBits -= all[i].File.FileBits;
            }
            double now = Find.TickManager.TicksGame;
            double bitsPerTick = why == StoreWhy.NoWayIn ? 0
                : TransferRule.Slowest(disks.SlowestBitsPerSecond, TransferRule.MegabitsPerSecond(Network()?.SlowestMbitPerSecond ?? 0)) * TransferRule.SecondsPerTick;
            for (int settled = 0; settled < MostPerLook; settled++)
            {
                IDataFile? next = Next(all);
                if (next == null)
                {
                    copying = "";
                    break;
                }
                if (next.FileKey != copying)
                {
                    copying = next.FileKey;
                    copyDone = 0;
                    copyAt = Math.Max(copyAt, now - LookTicks);
                }
                // With no way in, nothing moves, and the time is not owed to it when the way comes back.
                if (bitsPerTick <= 0)
                {
                    copyAt = now;
                    break;
                }
                var copy = new TransferState(copyDone, copyAt);
                bool whole = TransferRule.Settle(ref copy, next.FileBits, now, bitsPerTick);
                copyDone = copy.Done;
                copyAt = copy.At;
                if (!whole) break;
                onStore.Add(next.FileKey);
                onSet.Add(next.FileKey);
                usedBits += next.FileBits;
                copying = "";
                copyDone = 0;
                if (Seen.Wants("computing.store-copied", null, next.FileKind.ToString()))
                    Seen.Note("computing.store-copied", null, map.Parent.Label + ": " + next.FileLabel, next.FileKind.ToString());
            }
            if (copying.Length == 0) copyAt = now;
            waiting = files - onStore.Count;
        }
    }

    /// <summary>The oldest file not on the store that fits in the room left.</summary>
    IDataFile? Next(List<(IDataFile File, IDataFileSource Source)> all)
    {
        foreach (var one in all)
            if (!onSet!.Contains(one.File.FileKey) && usedBits + one.File.FileBits <= Room) return one.File;
        return null;
    }

    /// <summary>The store's line on its rack's pane.</summary>
    public string Line()
    {
        if (dirty) Look();
        var text = new StringBuilder("PhobosComputing_StoreLine".Translate(DataWords.Size(usedBits).Named("USED"), DataWords.Size(Room).Named("ROOM"),
            (files - waiting).Named("COUNT")).Resolve());
        string? wait = why switch
        {
            StoreWhy.Off => "PhobosComputing_StoreOff".Translate().Resolve(),
            StoreWhy.NoDisks => "PhobosComputing_StoreNoDisks".Translate().Resolve(),
            StoreWhy.NoWayIn when waiting > 0 => "PhobosComputing_StoreNoWayIn".Translate(waiting.Named("COUNT")).Resolve(),
            _ when copying.Length > 0 => "PhobosComputing_StoreCopying".Translate(waiting.Named("COUNT")).Resolve(),
            _ when waiting > 0 => "PhobosComputing_StoreFull".Translate(waiting.Named("COUNT")).Resolve(),
            _ => null,
        };
        if (wait != null) text.Append("\n" + wait);
        return text.ToString();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref rack, "PhobosStoreRack");
        Scribe_Collections.Look(ref onStore, "PhobosStoreFiles", LookMode.Value);
        Scribe_Values.Look(ref copying, "PhobosStoreCopying", "");
        Scribe_Values.Look(ref copyDone, "PhobosStoreCopyDone");
        Scribe_Values.Look(ref copyAt, "PhobosStoreCopyAt");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            onStore ??= new List<string>();
            copying ??= "";
            dirty = true;
        }
    }
}

/// <summary>Whether any mod brings a building that can be a home's store (Framework 0.640.0): the settings window shows the store's setting only then.</summary>
public static class DataStores
{
    static bool? anyRack;

    public static bool AnyRack => anyRack ??= DefDatabase<ThingDef>.AllDefsListForReading.Any(static def => def.GetModExtension<PhobosComputerChassisExtension>() is { holdsStore: true });
}

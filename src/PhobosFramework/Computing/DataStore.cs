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
    PhobosFileKindDef FileKind { get; }
    /// <summary>When it was made or came, in ticks: the store takes the oldest first.</summary>
    long FileSince { get; }
    /// <summary>Asked for, marked to keep or pinned: never deleted to make room.</summary>
    bool FileKeep { get; }
    /// <summary>
    /// Made by the dozen with nobody asking (Framework 0.1004.0): one that finds the store full waits at the station, and never pushes another file out or says a word, whatever the
    /// store's setting. Its own mod keeps their number down.
    /// </summary>
    bool FileQuiet => false;
    /// <summary>Whether the player can choose to keep it or let it go (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF7).</summary>
    bool FileCanKeep => false;
    /// <summary>The player's choice to keep it, for a file that can be.</summary>
    void KeepFile(bool keep) { }
    /// <summary>Whether it opens from the Files window, and opening it: in a window of its own mod's.</summary>
    bool FileOpens => false;
    void OpenFile() { }
}

/// <summary>For modders (Framework 0.640.0): a kind of file a home keeps, registered once (<see cref="DataFiles.Register"/>).</summary>
public interface IDataFileSource
{
    /// <summary>Adds the files kept at a home to the list.</summary>
    void FilesAt(Map home, List<IDataFile> into);
    /// <summary>Deletes a file to make room; whether it could.</summary>
    bool Drop(IDataFile file);
    /// <summary>
    /// The disk it was on failed (Framework 0.661.0; CK8, CK37; the owner's card of 13 Dec 2026, "Loses its files"): deletes it even where it is kept,
    /// unless the game still needs it (a letter with choices still to make). Whether it went; a file that did not goes back to waiting at the station.
    /// By default, as <see cref="Drop"/>.
    /// </summary>
    bool Lose(IDataFile file) => Drop(file);
}

/// <summary>A file as the Files window shows it.</summary>
/// <param name="Where">Where it lies, in words: a disk, the store, or the station.</param>
/// <param name="AgeTicks">How long ago it was made or came.</param>
/// <param name="Copied">Whether the second rack has a copy of it.</param>
public sealed record HomeFile(IDataFile File, IDataFileSource Source, string Label, PhobosFileKindDef Kind, double Bits, long AgeTicks, string Where, bool Copied = false);

/// <summary>What a home keeps, and the room for it.</summary>
/// <param name="AllBits">The size of every file, on the store or not.</param>
/// <param name="RoomBits">The store's room; nought where no store works.</param>
/// <param name="UsedBits">How much of that is in use.</param>
/// <param name="State">What is worth saying about the store; or null.</param>
/// <param name="Days">How long the room lasts, where that is worth saying.</param>
/// <param name="Copies">How the copies on a second rack stand; or null where there is none.</param>
public sealed record HomeFiles(string Home, double AllBits, double RoomBits, double UsedBits, string? State, string? Days, IReadOnlyList<HomeFile> Files, string? Copies = null);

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

    /// <summary>Opens a home's Files window (Framework 0.1064.0), given here by the Framework: it is made of the Framework's lists, which the kit does without.</summary>
    public static Action<Map> ShowFiles = static _ => { };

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
        if (file.FileQuiet || file.FileKeep && full == StoreFull.Refused) full = StoreFull.Waits;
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
public enum StoreWhy { None, NoStore, Off, NoDisks, TooFewDisks, NoWayIn }

/// <summary>
/// A home's store (Framework 0.640.0; computers kit, CK14, CK15 and CK17; the owner's cards of 13 Dec 2026, "A mark on any rack" and "Read anywhere"): a
/// server rack marked as the home's store. Its room is its working disks'. A home's files (<see cref="DataFiles"/>) come to it from the radio station
/// over the network, oldest first, at the slowest of the network and its disks (<see cref="TransferRule"/>); one on the store can be used at
/// any computer on the store's network. Without a store, or while it does not work, every file is kept at the station, as before the kit.
/// <para>One a home [A]: the card said one a colony, but two homes have no cable between them, so each home's store serves that home. Marking another
/// rack makes it the store; its files come again from the station [simplification: the station keeps what it received until the store holds it].</para>
/// <para>Arrays (Framework 0.661.0; CK8, CK37; the owner's cards of 13 Dec 2026, "Loses its files", "A button on the rack", "One project, all three"):
/// its disks are separate, mirrored, striped with a check or striped only (<see cref="DiskArrayRule"/>). A disk that fails loses the files on it
/// (separate), or everything once the array cannot spare it; a disk taken out by hand loses nothing, its files waiting at the station again
/// [simplification: the colonist copies them off first]. A disk fitted to an array short of one fills by itself, a transfer at the disks' speed.
/// A disk that fails in the moment between a look and a save is not seen to fail [simplification]: its files go back to waiting, as before arrays.</para>
/// <para>Cost: nothing at a home with no store. With one, a look every <see cref="LookTicks"/> ticks: the home's files summed, its disks compared
/// with the last look's, and the file being copied and the disk being filled settled. Saved: the rack, the names of the files on it, the copy under
/// way, the array's kind, width and disks holding it, and the fill under way.</para>
/// </summary>
public sealed partial class MapComponent_PhobosDataStore : MapComponent
{
    public const int LookTicks = 250;
    /// <summary>The most files one look settles, so a home with thousands of small letters copies them over several looks [authored].</summary>
    const int MostPerLook = 200;

    Thing? rack;
    List<string> onStore = new();
    string copying = "";
    double copyDone, copyAt;
    DiskArray array = DiskArray.Separate;
    int width, held, fillTo;
    bool filling;
    double fillDone, fillAt;

    HashSet<string>? onSet;
    /// <summary>The disks holding the store's files at the last look, in slot order; worked out again after a load from the first <see cref="held"/>.</summary>
    List<MachinePart>? members;
    List<MachinePart> working = new();
    ArraySums sums;
    double slowestDiskBitsPerSecond;
    double usedBits;
    int files, waiting;
    StoreWhy why = StoreWhy.NoStore;
    bool dirty = true;
    /// <summary>The player has been told that the store is filling, and there has been no room to spare since (Framework 0.1064.0). Saved.</summary>
    bool toldFilling;
    /// <summary>How many days of room are left at the store's pace, and when that was last worked out. Never saved.</summary>
    double? daysLeft;
    int paceAt = -PaceTicks;
    const int PaceTicks = GenDate.TicksPerHour;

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

    /// <summary>How its disks are joined.</summary>
    public DiskArray Array => array;

    /// <summary>The disks' room, or less while the dev action has made the store full (until the game is loaded again).</summary>
    double Room => testRoomBits is { } test ? System.Math.Min(test, sums.RoomBits) : sums.RoomBits;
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

    /// <summary>For the test list (Framework 0.661.0; CK37): the store's last working disk wears out at once, as if it had reached its whole life.</summary>
    [DebugAction(DebugCategory.Name, "Computers: fail a disk of the home's store (test)", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void FailDisk()
    {
        if (Find.CurrentMap?.GetComponent<MapComponent_PhobosDataStore>() is not { } store || store.Rack == null)
        {
            Messages.Message("No server rack is this home's store.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        store.Look();
        if (store.working.Count == 0)
        {
            Messages.Message("The home's store has no working disk.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        MachinePart disk = store.working[store.working.Count - 1];
        disk.wear = 1f;
        disk.working = 0f;
        store.Look();
    }

    public void Changed()
    {
        dirty = true;
        Version++;
    }

    /// <summary>Goes up when what the store holds may have changed, for a window that lists it.</summary>
    public int Version { get; private set; }

    /// <summary>Makes a rack the home's store; its files come to it from the station. Its disks start separate.</summary>
    public void Mark(Thing thing)
    {
        // Framework 0.1064.0 (DF10): the rack that held the copies becomes the store with them on it.
        List<string>? brought = IsCopyRack(thing) ? new List<string>(onCopy) : null;
        if (brought != null) ForgetCopies();
        rack = thing;
        Clear(DiskArray.Separate);
        if (brought != null) onStore.AddRange(brought);
        if (Seen.Wants("computing.store-marked")) Seen.Note("computing.store-marked", null, map.Parent.Label + ": " + thing.LabelShort);
    }

    public void Unmark(Thing thing)
    {
        if (rack != thing) return;
        rack = null;
        Clear(DiskArray.Separate);
    }

    /// <summary>Starts the store again empty, its disks joined as given: every file waits at the station and comes again.</summary>
    void Clear(DiskArray kind)
    {
        array = kind;
        onStore.Clear();
        onSet = null;
        copying = "";
        copyDone = 0;
        members = null;
        width = held = 0;
        filling = false;
        fillDone = 0;
        (daysLeft, toldFilling, paceAt) = (null, false, -PaceTicks);
        Changed();
    }

    /// <summary>Why the store's disks cannot be joined so now, or null: the research its rack names, and enough working disks.</summary>
    public string? CannotJoin(DiskArray kind)
    {
        if (kind == DiskArray.Separate || Rack is not { } store) return null;
        if (store.def.GetModExtension<PhobosComputerChassisExtension>()?.arraysResearch is { IsFinished: false } research)
            return "PhobosComputing_ArrayNeedsResearch".Translate(research.LabelCap.Named("RESEARCH")).Resolve();
        if (dirty) Look();
        if (!DiskArrayRule.Fits(kind, working.Count))
            return "PhobosComputing_ArrayTooFew".Translate(ArrayWord(kind).Named("ARRAY"), DiskArrayRule.Fewest(kind).Named("COUNT")).Resolve();
        return null;
    }

    /// <summary>Joins the store's disks anew (the owner's card "A button on the rack"): the store starts empty, and its files come again from the station.</summary>
    public void Join(DiskArray kind)
    {
        if (kind == array || CannotJoin(kind) != null) return;
        Clear(kind);
        if (Seen.Wants("computing.array-joined", Rack, kind.ToString())) Seen.Note("computing.array-joined", Rack, map.Parent.Label + ": " + kind, kind.ToString());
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
        if (Rack == null) return StoreWhy.NoStore;
        if (Machine is { } machine && (!machine.Running || machine.Shed)) return StoreWhy.Off;
        if (working.Count == 0) return StoreWhy.NoDisks;
        if (sums.RoomBits <= 0) return StoreWhy.TooFewDisks;
        return Network() is { Gateways: > 0 } ? StoreWhy.None : StoreWhy.NoWayIn;
    }

    DataNetwork? Network() => Rack?.TryGetComp<CompPhobosDataPort>()?.Network(out _);

    /// <summary>Its disks now: which work, and what has changed since the last look.</summary>
    void ReadDisks(List<(IDataFile File, IDataFileSource Source)> all)
    {
        var list = new List<StoreDisk>();
        working = new List<MachinePart>();
        slowestDiskBitsPerSecond = 0;
        if (Machine is { } machine)
        {
            double slowest = double.MaxValue;
            foreach (MachinePart part in machine.Parts)
            {
                if (part.def?.GetModExtension<PhobosComputerPartExtension>() is not { role: PartRole.Storage } disk) continue;
                list.Add(new StoreDisk(disk.storageGb, disk.storageMbPerSecond, part.working));
                if (part.working <= 0) continue;
                working.Add(part);
                slowest = Math.Min(slowest, disk.storageMbPerSecond * 8e6);
            }
            if (working.Count > 0) slowestDiskBitsPerSecond = slowest;
            Watch(machine, all);
        }
        sums = DiskArrayRule.Sum(array, list, width, held, filling);
    }

    /// <summary>Compares the working disks with the last look's: a disk that failed loses what it must, and a new disk fills an array short of one.</summary>
    void Watch(CompPhobosMachine machine, List<(IDataFile File, IDataFileSource Source)> all)
    {
        if (members == null)
        {
            // The first look since a load or a change: the disks holding the array are the first it held, as nothing has failed unseen.
            members = array == DiskArray.Separate ? new List<MachinePart>(working) : working.Take(held).ToList();
            if (array != DiskArray.Separate && held > 0) return;
        }
        var failed = new List<MachinePart>();
        int gone = 0;
        foreach (MachinePart part in members)
        {
            if (working.Contains(part)) continue;
            gone++;
            if (machine.Parts.Contains(part)) failed.Add(part);
        }
        if (array == DiskArray.Separate)
        {
            if (failed.Count > 0) LoseFrom(failed, all);
            members = new List<MachinePart>(working);
            return;
        }
        if (gone > 0 && members.Count > 0)
        {
            int left = members.Count - gone;
            if (!DiskArrayRule.Holds(array, width, left))
            {
                if (failed.Count > 0) LoseAll(all);
                else BackToWaiting();
                members.Clear();
                width = 0;
            }
            else
            {
                members.RemoveAll(part => !working.Contains(part));
                if (failed.Count > 0) Short(left);
            }
        }
        if (members.Count == 0)
        {
            // An empty array lays itself across what is there, at once: it holds nothing to fill.
            if (DiskArrayRule.Fits(array, working.Count))
            {
                members = new List<MachinePart>(working);
                width = members.Count;
            }
            filling = false;
        }
        else if (working.Count > members.Count && DiskArrayRule.Fits(array, working.Count))
        {
            if (!filling || fillTo != working.Count)
            {
                filling = true;
                fillTo = working.Count;
                fillDone = 0;
                fillAt = Find.TickManager.TicksGame;
            }
        }
        else filling = false;
        held = members.Count;
    }

    /// <summary>A separate store's failed disks lose the files on them (the owner's card "Loses its files").</summary>
    void LoseFrom(List<MachinePart> failed, List<(IDataFile File, IDataFileSource Source)> all)
    {
        var byKey = new Dictionary<string, (IDataFile File, IDataFileSource Source)>();
        foreach (var one in all) byKey[one.File.FileKey] = one;
        var stored = new List<(IDataFile File, IDataFileSource Source)>();
        foreach (string key in onStore)
            if (byKey.TryGetValue(key, out var one)) stored.Add(one);
        var bits = stored.ConvertAll(static one => one.File.FileBits);
        var room = members!.ConvertAll(static part => (part.def?.GetModExtension<PhobosComputerPartExtension>()?.storageGb ?? 0) * 8e9);
        int[] on = DiskArrayRule.Placement(bits, room);
        var lost = new List<(IDataFile File, IDataFileSource Source)>();
        for (int i = 0; i < stored.Count; i++)
            if (on[i] >= 0 && failed.Contains(members[on[i]])) lost.Add(stored[i]);
        Lose(lost, "PhobosComputing_DiskLost", "separate");
    }

    /// <summary>An array lost a disk it could not spare: every file on it is lost.</summary>
    void LoseAll(List<(IDataFile File, IDataFileSource Source)> all)
    {
        onSet ??= new HashSet<string>(onStore);
        var lost = all.FindAll(one => onSet.Contains(one.File.FileKey));
        Lose(lost, "PhobosComputing_ArrayLost", "array");
        BackToWaiting();
    }

    /// <summary>A disk taken out of an array that could not spare it: nothing is lost, and every file waits at the station again.</summary>
    void BackToWaiting()
    {
        onStore.Clear();
        onSet = null;
        copying = "";
        copyDone = 0;
    }

    void Lose(List<(IDataFile File, IDataFileSource Source)> lost, string key, string variant)
    {
        int kept = 0, back = 0;
        var gone = new SortedDictionary<PhobosFileKindDef, int>(PhobosFileKindDef.InOrder);
        foreach ((IDataFile file, IDataFileSource source) in lost)
        {
            onStore.Remove(file.FileKey);
            // Framework 0.1064.0 (DF10): one with a copy on the second rack is not lost.
            if (HasCopy(file))
            {
                back++;
                continue;
            }
            if (!source.Lose(file))
            {
                kept++;
                continue;
            }
            PhobosFileKindDef kind = file.FileKind;
            gone[kind] = gone.TryGetValue(kind, out int count) ? count + 1 : 1;
        }
        onSet = null;
        List<string> words = gone.Select(static one => one.Key.Counted(one.Value)).ToList();
        string text = words.Count == 0
            ? "PhobosComputing_DiskLostNothing".Translate(map.Parent.LabelCap.Named("HOME")).Resolve()
            : key == "PhobosComputing_ArrayLost"
                ? "PhobosComputing_ArrayLost".Translate(map.Parent.LabelCap.Named("HOME"), ArrayWord(array).Named("ARRAY"), words.ToCommaList(useAnd: true).Named("FILES")).Resolve()
                : "PhobosComputing_DiskLost".Translate(map.Parent.LabelCap.Named("HOME"), words.ToCommaList(useAnd: true).Named("FILES")).Resolve();
        if (back > 0) text += " " + "PhobosCopies_ComeBack".Translate(back.Named("COUNT")).Resolve();
        if (kept > 0) text += " " + "PhobosComputing_DiskLostKept".Translate(kept.Named("COUNT")).Resolve();
        Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreDisk, text, Rack);
        if (Seen.Wants("computing.disk-lost", Rack, variant)) Seen.Note("computing.disk-lost", Rack, map.Parent.Label + ": " + gone.Values.Sum() + " lost, " + kept + " kept", variant);
        if (back > 0 && Seen.Wants("computing.copies-came-back")) Seen.Note("computing.copies-came-back", null, map.Parent.Label, null, new[] { new KeyValuePair<string, double>("files", back) });
    }

    /// <summary>An array lost a disk it could spare.</summary>
    void Short(int left)
    {
        int canLose = array == DiskArray.Mirrored ? left - 1 : 0;
        Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreDisk,
            "PhobosComputing_ArrayShort".Translate(map.Parent.LabelCap.Named("HOME"), ArrayWord(array).Named("ARRAY"), canLose.Named("LOSE")), Rack);
        if (Seen.Wants("computing.array-short", Rack, array.ToString())) Seen.Note("computing.array-short", Rack, map.Parent.Label + ": " + left + " of " + width, array.ToString());
    }

    /// <summary>A kind of array as a player reads it.</summary>
    public static string ArrayWord(DiskArray kind) => kind switch
    {
        DiskArray.Mirrored => "PhobosComputing_ArrayMirrored".Translate().Resolve(),
        DiskArray.Checked => "PhobosComputing_ArrayChecked".Translate().Resolve(),
        DiskArray.Striped => "PhobosComputing_ArrayStriped".Translate().Resolve(),
        _ => "PhobosComputing_ArraySeparate".Translate().Resolve(),
    };

    public override void MapComponentTick()
    {
        if (rack == null || Find.TickManager.TicksGame % LookTicks != 0 && !dirty) return;
        Look();
    }

    /// <summary>Sums the home's files, watches its disks, and moves the copy and the fill under way on to now.</summary>
    void Look()
    {
        dirty = false;
        if (rack is { Destroyed: true }) rack = null;
        List<(IDataFile File, IDataFileSource Source)> all = DataFiles.At(map);
        double now = Find.TickManager.TicksGame;
        if (rack != null) ReadDisks(all);
        why = Why();
        files = all.Count;
        if (why is StoreWhy.NoStore or StoreWhy.Off or StoreWhy.NoDisks or StoreWhy.TooFewDisks)
        {
            waiting = files;
            usedBits = 0;
            fillAt = now;
            LookAtCopies(all, now);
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
            if (filling) Fill(now);
            double bitsPerTick = why == StoreWhy.NoWayIn ? 0
                : TransferRule.Slowest(sums.BitsPerSecond, TransferRule.MegabitsPerSecond(Network()?.SlowestMbitPerSecond ?? 0)) * TransferRule.SecondsPerTick;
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
                Version++;
                if (Seen.Wants("computing.store-copied", null, next.FileKind.NoteName))
                    Seen.Note("computing.store-copied", null, map.Parent.Label + ": " + next.FileLabel, next.FileKind.NoteName);
            }
            if (copying.Length == 0) copyAt = now;
            waiting = files - onStore.Count;
            LookAtCopies(all, now);
            Pace(all);
        }
    }

    /// <summary>Once an hour: how many days of room are left at the pace of the last days, and a warning, once, when they are few (Framework 0.1064.0; DF8).</summary>
    void Pace(List<(IDataFile File, IDataFileSource Source)> all)
    {
        int tick = Find.TickManager.TicksGame;
        if (tick - paceAt < PaceTicks) return;
        paceAt = tick;
        double days = Math.Clamp((double)tick / GenDate.TicksPerDay, 1, StoreRule.PaceDays), came = 0;
        long from = Find.TickManager.TicksAbs - (long)(days * GenDate.TicksPerDay);
        // Oldest first: only the newest need looking at.
        for (int i = all.Count - 1; i >= 0 && all[i].File.FileSince >= from; i--) came += all[i].File.FileBits;
        daysLeft = StoreRule.DaysLeft(usedBits, Room, came, days);
        (bool tell, toldFilling) = StoreRule.Warn(daysLeft, StoreRule.Share(usedBits, Room), toldFilling);
        if (!tell) return;
        Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreFull, "PhobosComputing_StoreFilling".Translate(map.Parent.LabelCap.Named("HOME"), DataWords.Size(Math.Max(0, Room - usedBits)).Named("FREE"),
            DaysWord(daysLeft!.Value).Named("DAYS")), Rack);
        if (Seen.Wants("computing.store-filling")) Seen.Note("computing.store-filling", null, map.Parent.Label, null, new[] { new KeyValuePair<string, double>("days", daysLeft.Value) });
    }

    static string DaysWord(double days) => ((int)(Math.Max(days, 0.1) * GenDate.TicksPerDay)).ToStringTicksToPeriod();

    /// <summary>The most days of room left that are worth a line on the rack's pane.</summary>
    const int DaysShown = 60;

    /// <summary>How long the room lasts at the store's pace, in words; null while there is plenty.</summary>
    string? DaysLine => daysLeft is { } left && left <= DaysShown ? "PhobosComputing_StoreDaysLeft".Translate(DaysWord(left).Named("DAYS"), StoreRule.PaceDays.Named("PACE")).Resolve() : null;

    /// <summary>
    /// Everything this home keeps, for the Files window (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF7): each file with where it lies. Worked out when it is
    /// asked for, and only then.
    /// </summary>
    public HomeFiles ReadFiles()
    {
        if (dirty && rack != null) Look();
        List<(IDataFile File, IDataFileSource Source)> all = DataFiles.At(map);
        bool works = Works;
        var on = new Dictionary<string, string>();
        if (works)
        {
            string array = "PhobosComputing_FileOnStore".Translate().Resolve();
            foreach (string key in onStore) on[key] = array;
            if (this.array == DiskArray.Separate && members is { Count: > 1 } disks)
            {
                var byKey = all.ToDictionary(static one => one.File.FileKey, static one => one.File.FileBits);
                List<string> stored = onStore.FindAll(byKey.ContainsKey);
                int[] places = DiskArrayRule.Placement(stored.ConvertAll(key => byKey[key]), disks.ConvertAll(static part => (part.def?.GetModExtension<PhobosComputerPartExtension>()?.storageGb ?? 0) * 8e9));
                for (int i = 0; i < stored.Count; i++)
                    if (places[i] >= 0) on[stored[i]] = "PhobosComputing_FileOnDisk".Translate((places[i] + 1).Named("NUMBER")).Resolve();
            }
        }
        string station = "PhobosComputing_FileAtStation".Translate().Resolve();
        long now = Find.TickManager.TicksAbs;
        List<HomeFile> rows = all.ConvertAll(one => new HomeFile(one.File, one.Source, one.File.FileLabel.CapitalizeFirst(), one.File.FileKind, one.File.FileBits, Math.Max(0, now - one.File.FileSince),
            on.TryGetValue(one.File.FileKey, out string? where) ? where
            : one.File.FileKey == copying && works ? "PhobosComputing_FileComing".Translate(DataWords.PartOf(copyDone, one.File.FileBits).Named("PART")).Resolve() : station, HasCopy(one.File)));
        return new HomeFiles(map.Parent.LabelCap, rows.Sum(static row => row.Bits), works ? Room : 0, works ? usedBits : 0, Rack == null ? "PhobosComputing_FilesNoStore".Translate().Resolve() : WaitLine(), works ? DaysLine : null, rows, CopiesLine());
    }

    /// <summary>Moves the filling of a new disk on to now, at the slowest working disk's speed; once whole, the array holds on every disk again.</summary>
    void Fill(double now)
    {
        fillAt = Math.Max(fillAt, now - LookTicks);
        var fill = new TransferState(fillDone, fillAt);
        bool whole = TransferRule.Settle(ref fill, DiskArrayRule.FillBits(array, usedBits, width, fillTo), now, slowestDiskBitsPerSecond * TransferRule.SecondsPerTick);
        fillDone = fill.Done;
        fillAt = fill.At;
        if (!whole) return;
        filling = false;
        fillDone = 0;
        members = new List<MachinePart>(working);
        width = held = members.Count;
        sums = DiskArrayRule.Sum(array, working.ConvertAll(Disk), width, held, filling);
        Notices.PhobosNotices.Send(ComputingNotices.PhobosComputing_StoreDisk,
            "PhobosComputing_ArrayFilled".Translate(map.Parent.LabelCap.Named("HOME"), ArrayWord(array).Named("ARRAY")), Rack);
        if (Seen.Wants("computing.array-filled", Rack, array.ToString())) Seen.Note("computing.array-filled", Rack, map.Parent.Label + ": " + width + " disks", array.ToString());
    }

    static StoreDisk Disk(MachinePart part) => part.def?.GetModExtension<PhobosComputerPartExtension>() is { } disk
        ? new StoreDisk(disk.storageGb, disk.storageMbPerSecond, part.working)
        : default;

    /// <summary>The oldest file not on the store that fits in the room left.</summary>
    IDataFile? Next(List<(IDataFile File, IDataFileSource Source)> all)
    {
        foreach (var one in all)
            if (!onSet!.Contains(one.File.FileKey) && usedBits + one.File.FileBits <= Room) return one.File;
        return null;
    }

    /// <summary>The store's lines on its rack's pane.</summary>
    public string Line()
    {
        if (dirty) Look();
        var text = new StringBuilder("PhobosComputing_StoreLine".Translate(DataWords.Size(usedBits).Named("USED"), DataWords.Size(Room).Named("ROOM"),
            (files - waiting).Named("COUNT")).Resolve());
        if (ArrayLine() is { } disks) text.Append("\n" + disks);
        if (Works && DaysLine is { } days) text.Append("\n" + days);
        if (WaitLine() is { } wait) text.Append("\n" + wait);
        if (CopiesLine() is { } copies) text.Append("\n" + copies);
        return text.ToString();
    }

    /// <summary>What keeps the home's files from being on the store, in words; null when nothing does.</summary>
    string? WaitLine() => why switch
    {
        StoreWhy.Off => "PhobosComputing_StoreOff".Translate().Resolve(),
        StoreWhy.NoDisks => "PhobosComputing_StoreNoDisks".Translate().Resolve(),
        StoreWhy.TooFewDisks => "PhobosComputing_ArrayTooFew".Translate(ArrayWord(array).Named("ARRAY"), DiskArrayRule.Fewest(array).Named("COUNT")).Resolve(),
        StoreWhy.NoWayIn when waiting > 0 => "PhobosComputing_StoreNoWayIn".Translate(waiting.Named("COUNT")).Resolve(),
        _ when copying.Length > 0 => "PhobosComputing_StoreCopying".Translate(waiting.Named("COUNT")).Resolve(),
        _ when waiting > 0 => "PhobosComputing_StoreFull".Translate(waiting.Named("COUNT")).Resolve(),
        _ => null,
    };

    /// <summary>How its disks are joined and what they can lose (CK16's "one copy only"; CK37's "can lose one disk").</summary>
    string? ArrayLine()
    {
        if (working.Count == 0 || why == StoreWhy.TooFewDisks) return null;
        if (filling)
            return "PhobosComputing_ArrayFilling".Translate(ArrayWord(array).Named("ARRAY"),
                DataWords.Size(fillDone).Named("DONE"), DataWords.Size(DiskArrayRule.FillBits(array, usedBits, width, fillTo)).Named("ALL")).Resolve();
        return array switch
        {
            DiskArray.Separate => "PhobosComputing_ArrayLineSeparate".Translate(working.Count.Named("COUNT")).Resolve(),
            DiskArray.Striped => "PhobosComputing_ArrayLineStriped".Translate(width.Named("COUNT")).Resolve(),
            _ when held < width => "PhobosComputing_ArrayLineShort".Translate(ArrayWord(array).Named("ARRAY"), held.Named("HELD"), width.Named("COUNT"), sums.CanLose.Named("LOSE")).Resolve(),
            _ => "PhobosComputing_ArrayLine".Translate(ArrayWord(array).Named("ARRAY"), width.Named("COUNT"), sums.CanLose.Named("LOSE")).Resolve(),
        };
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref rack, "PhobosStoreRack");
        Scribe_Collections.Look(ref onStore, "PhobosStoreFiles", LookMode.Value);
        Scribe_Values.Look(ref copying, "PhobosStoreCopying", "");
        Scribe_Values.Look(ref copyDone, "PhobosStoreCopyDone");
        Scribe_Values.Look(ref copyAt, "PhobosStoreCopyAt");
        // Framework 0.661.0 (CK37): an older save has none of these, and its disks are separate, as they were.
        if (Scribe.mode == LoadSaveMode.Saving && members != null) held = members.Count;
        Scribe_Values.Look(ref array, "PhobosStoreArray", DiskArray.Separate);
        Scribe_Values.Look(ref width, "PhobosStoreArrayWidth");
        Scribe_Values.Look(ref held, "PhobosStoreArrayHeld");
        Scribe_Values.Look(ref filling, "PhobosStoreFilling");
        Scribe_Values.Look(ref fillTo, "PhobosStoreFillTo");
        Scribe_Values.Look(ref fillDone, "PhobosStoreFillDone");
        Scribe_Values.Look(ref fillAt, "PhobosStoreFillAt");
        Scribe_Values.Look(ref toldFilling, "PhobosStoreToldFilling");
        ExposeCopies();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            onStore ??= new List<string>();
            copying ??= "";
            members = null;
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

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>Something that has come to a home as data and waits to be printed there. Saved.</summary>
public sealed class PrintWaiting : IExposable, IDataFile
{
    public SatelliteMailDef? def;
    public Thing? content;
    public MapParent? home;
    public string from = "?";
    /// <summary>Its number among the prints waiting, and when it came, in absolute ticks (Radio 0.429.0, for the home's store).</summary>
    public int id;
    public long arrived;

    // ---- As a file of its home's (Radio 0.429.0; the computers kit's CK13, the owner's card of 13 Dec 2026: "Copies, lessons, drawings") ----

    public string FileKey => "copy:" + id;
    public string FileLabel => content?.LabelNoCount ?? def?.label ?? "?";
    public double FileBits => def?.RequestBits ?? 0;
    public PhobosFileKindDef FileKind => RadioFileKinds.PhobosFile_Copy;
    public long FileSince => arrived;
    /// <summary>Drawings sent away whole (the set left the other home) are kept: deleting them would lose the only set.</summary>
    public bool FileKeep => def is { sendingTakesIt: true };

    /// <summary>The home it waits at; where that is gone (a gravship flew on), any other home (Radio 0.249.0: in orbit too).</summary>
    public Map? HomeMap => home is { HasMap: true } ? home.Map : Find.Maps.FirstOrDefault(static map => map.IsPlayerHome);

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_Deep.Look(ref content, "PhobosMailContent");
        Scribe_References.Look(ref home, "PhobosMailHome");
        Scribe_Values.Look(ref from, "PhobosMailFrom", "?");
        Scribe_Values.Look(ref id, "PhobosPrintId");
        Scribe_Values.Look(ref arrived, "PhobosPrintArrived");
    }
}

/// <summary>
/// What waits to be printed at a home, as files of that home (Radio 0.429.0; the computers kit's CK13 and CK15): on its store, if it has one that works,
/// and printed at any computer on the store's network as at a station's desk. Deleting one to make room loses that copy.
/// </summary>
public sealed class PrintFiles : IDataFileSource
{
    public static readonly PrintFiles Instance = new();

    public void FilesAt(Map home, List<IDataFile> into)
    {
        foreach (PrintWaiting print in HomePrinting.All)
            if (print.HomeMap == home) into.Add(print);
    }

    public bool Drop(IDataFile file) => file is PrintWaiting { FileKeep: false } print && HomePrinting.Lose(print);

    /// <summary>Its store's disk failed (Radio 0.451.0; CK37): a set of drawings is lost too, since it was the only set.</summary>
    public bool Lose(IDataFile file) => file is PrintWaiting print && HomePrinting.Lose(print);
}

/// <summary>
/// Printing what came as data, from another home (Radio 0.153.0; docs/development/radio-data-links.md) or from a town a paper was written with (0.161.0): Radio watch
/// work at a station's desk, with cloth or wood for the paper. Nothing is made from nothing: until the materials are there, it waits and says so.
/// <para>Cost: nothing while nothing waits.</para>
/// </summary>
public static class HomePrinting
{
    static List<PrintWaiting> waiting = new();
    static int nextId = 1;

    public static IReadOnlyList<PrintWaiting> All => waiting;

    public static void Clear()
    {
        waiting = new List<PrintWaiting>();
        nextId = 1;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosRadioPrintsWaiting", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosRadioPrintNextId", 1);
        waiting ??= new List<PrintWaiting>();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        waiting.RemoveAll(print => print?.content == null || print.def == null);
        // Saved before Radio 0.429.0: numbered now, in their order, so each is one file of its home's.
        foreach (PrintWaiting print in waiting)
            if (print.id <= 0) print.id = nextId++;
    }

    /// <summary>Takes in what a piece of mail brought: printed at once where its kind needs no materials, else it waits for someone to print it. <paramref name="words"/> came with it.</summary>
    public static void Take(SatelliteMailItem item, Map there, string words = "")
    {
        if (item.content is not { } content || item.def is not { } def) return;
        item.content = null;
        string from = item.HomeMap?.Parent.Label ?? "?";
        string text = "PhobosRadioHomes_Arrived".Translate(content.LabelNoCount.CapitalizeFirst().Named("THING"), there.Parent.LabelCap.Named("HOME"), from.Named("FROM")).Resolve();
        if (def.printCosts.Count == 0)
        {
            Place(content, there);
            RadioMail.Parcel(item, there, content, words, text);
            return;
        }
        if (!Wanted(def, content, there, from)) return;
        RadioMail.Parcel(item, there, content, words, ToPrint(def, text));
    }

    static string ToPrint(SatelliteMailDef def, string text) => text + " " + "PhobosRadioHomes_ToPrint".Translate(CostText(def).Named("COST")).Resolve();

    /// <summary>Something to be printed at a home with its kind's materials, and what is said of it.</summary>
    public static void Wait(SatelliteMailDef def, Thing content, Map there, string from, string text)
    {
        if (!Wanted(def, content, there, from)) return;
        Messages.Message(ToPrint(def, text), there.Parent, MessageTypeDefOf.PositiveEvent, historical: false);
    }

    /// <summary>
    /// A print comes to wait at a home: kept, unless the home's store is full and its setting loses what does not fit (Radio 0.429.0; the computers kit's
    /// CK14), when the copy is gone and the store's message says so.
    /// </summary>
    static bool Wanted(SatelliteMailDef def, Thing content, Map there, string from)
    {
        var print = new PrintWaiting { def = def, content = content, home = there.Parent, from = from, id = nextId++, arrived = Find.TickManager.TicksAbs };
        if (!DataFiles.Arrive(there, print))
        {
            NeverPrinted(content);
            content.Destroy();
            return false;
        }
        waiting.Add(print);
        return true;
    }

    /// <summary>Loses a print waiting, to make room on a full store (Radio 0.429.0); whether it was there.</summary>
    internal static bool Lose(PrintWaiting print)
    {
        if (!waiting.Remove(print)) return false;
        NeverPrinted(print.content);
        print.content?.Destroy();
        return true;
    }

    /// <summary>Something is lost before anybody printed it: a paper's other town still has it (Radio 0.586.0).</summary>
    static void NeverPrinted(Thing? content)
    {
        if (content is JointPaper paper) PaperPromises.Lost(paper, printed: false);
    }

    /// <summary>The next thing to print at a home, or null.</summary>
    public static PrintWaiting? Next(Map? map) => Next(map, onStoreOnly: false);

    /// <summary>The same, of those on the home's store only (Radio 0.429.0): for a computer on the store's network.</summary>
    public static PrintWaiting? Next(Map? map, bool onStoreOnly)
    {
        if (map == null) return null;
        // By index, not foreach: asking the store whether a file is on it can find a failed disk and lose files from this list mid-look.
        for (int i = 0; i < waiting.Count; i++)
            if (waiting[i] is { } print && print.HomeMap == map && (!onStoreOnly || DataFiles.OnStore(map, print))) return print;
        return null;
    }

    /// <summary>The next thing to print at this desk or computer (Radio 0.429.0): at a computer, only what is on the store.</summary>
    public static PrintWaiting? NextAt(Thing desk) => Next(desk.Map, StoreComputers.Is(desk));

    /// <summary>Any one of its materials, in words: "30 cloth or 20 wood".</summary>
    public static string CostText(SatelliteMailDef def) => def.printCosts.Select(cost => cost.count + " " + cost.thingDef.label).ToCommaListOr();

    /// <summary>The nearest stack that is enough to print it, of any one of its materials, with how much of it; null when there is none.</summary>
    public static (Thing Stack, int Count)? Material(Pawn pawn, SatelliteMailDef def)
    {
        foreach (ThingDefCountClass cost in def.printCosts)
            if (GenClosest.ClosestThingReachable(pawn.Position, pawn.Map, ThingRequest.ForDef(cost.thingDef), PathEndMode.ClosestTouch, TraverseParms.For(pawn),
                    validator: stack => stack.stackCount >= cost.count && !stack.IsForbidden(pawn) && pawn.CanReserve(stack, 1, cost.count)) is { } found) return (found, cost.count);
        return null;
    }

    /// <summary>A colonist has printed the next thing at their desk, from what they carried there.</summary>
    public static void Printed(Pawn printer, Thing desk)
    {
        if (NextAt(desk) is not { content: { } content, def: { } def } print) return;
        // Someone may have brought the last one's materials: what is carried must still be enough of one of this one's.
        if (printer.carryTracker.CarriedThing is not { } paper || !def.printCosts.Any(cost => cost.thingDef == paper.def && cost.count <= paper.stackCount)) return;
        paper.Destroy();
        waiting.Remove(print);
        GenPlace.TryPlaceThing(content, desk.Position, desk.Map, ThingPlaceMode.Near);
        def.Worker.Printed(content);
        string text = "PhobosRadioHomes_Printed".Translate(printer.LabelShort.Named("PAWN"), content.LabelNoCount.Named("THING"), print.from.Named("FROM")).Resolve();
        Messages.Message(text, content, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Talk, text);
        if (Seen.Wants("radio.home-data-printed", printer, def.defName)) Seen.Note("radio.home-data-printed", printer, content.LabelNoCount, def.defName);
        if (StoreComputers.Is(desk) && Seen.Wants("radio.printed-at-computer", printer)) Seen.Note("radio.printed-at-computer", printer, content.LabelNoCount + " at " + desk.LabelShort);
    }

    /// <summary>Puts a thing beside a home's station with power, or where its traders' goods land.</summary>
    public static void Place(Thing thing, Map home)
    {
        CompRadio? station = RadioNet.For(home).Stations.FirstOrDefault(each => RadioFlare.Works(each.parent));
        GenPlace.TryPlaceThing(thing, station?.parent.Position ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
    }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>Something that has come to a home as data and waits to be printed there. Saved.</summary>
public sealed class PrintWaiting : IExposable
{
    public SatelliteMailDef? def;
    public Thing? content;
    public MapParent? home;
    public string from = "?";

    /// <summary>The home it waits at; where that is gone (a gravship flew on), any other home on the ground.</summary>
    public Map? HomeMap => home is { HasMap: true } ? home.Map : Find.Maps.FirstOrDefault(map => map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile));

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosMailKind");
        Scribe_Deep.Look(ref content, "PhobosMailContent");
        Scribe_References.Look(ref home, "PhobosMailHome");
        Scribe_Values.Look(ref from, "PhobosMailFrom", "?");
    }
}

/// <summary>
/// Printing what came as data, from another home (Radio 0.153.0; docs/development/radio-data-links.md) or from a town a paper was written with (0.161.0): Radio watch
/// work at a station's desk, with cloth or wood for the paper. Nothing is made from nothing: until the materials are there, it waits and says so.
/// <para>Cost: nothing while nothing waits.</para>
/// </summary>
public static class HomePrinting
{
    static List<PrintWaiting> waiting = new();

    public static IReadOnlyList<PrintWaiting> All => waiting;

    public static void Clear() => waiting = new List<PrintWaiting>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref waiting, "PhobosRadioPrintsWaiting", LookMode.Deep);
        waiting ??= new List<PrintWaiting>();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) waiting.RemoveAll(print => print?.content == null || print.def == null);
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
        waiting.Add(new PrintWaiting { def = def, content = content, home = there.Parent, from = from });
        RadioMail.Parcel(item, there, content, words, ToPrint(def, text));
    }

    static string ToPrint(SatelliteMailDef def, string text) => text + " " + "PhobosRadioHomes_ToPrint".Translate(CostText(def).Named("COST")).Resolve();

    /// <summary>Something to be printed at a home with its kind's materials, and what is said of it.</summary>
    public static void Wait(SatelliteMailDef def, Thing content, Map there, string from, string text)
    {
        waiting.Add(new PrintWaiting { def = def, content = content, home = there.Parent, from = from });
        Messages.Message(ToPrint(def, text), there.Parent, MessageTypeDefOf.PositiveEvent, historical: false);
    }

    /// <summary>The next thing to print at a home, or null.</summary>
    public static PrintWaiting? Next(Map? map)
    {
        if (map == null) return null;
        foreach (PrintWaiting print in waiting)
            if (print.HomeMap == map) return print;
        return null;
    }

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
        if (Next(desk.Map) is not { content: { } content, def: { } def } print) return;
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
    }

    /// <summary>Puts a thing beside a home's station with power, or where its traders' goods land.</summary>
    public static void Place(Thing thing, Map home)
    {
        CompRadio? station = RadioNet.For(home).Stations.FirstOrDefault(each => RadioFlare.Works(each.parent));
        GenPlace.TryPlaceThing(thing, station?.parent.Position ?? DropCellFinder.TradeDropSpot(home), home, ThingPlaceMode.Near);
    }
}

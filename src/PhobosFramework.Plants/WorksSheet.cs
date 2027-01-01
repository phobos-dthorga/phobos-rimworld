using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A whole works as one sheet (Framework 0.1026.0; docs/development/machines-and-chemistry/running-a-works.md, HM334 to HM339): every plant and tank joined to one by
/// pipes, or by goods people carry from one's hatch to another's, the streams between them, and what holds the works back. Read off the map; it changes nothing.
/// The sums are <see cref="WorksSheetRule"/>'s, the drawing <see cref="WorksSheetView"/>'s.
/// </summary>
public sealed class WorksSheet
{
    /// <summary>What is written in a unit's box: what it gave out in a day, or, for one that gives nothing out, what it took in; and whether it has a window to open.</summary>
    public readonly record struct Face(string Name, bool Gives, double Kilograms, double Moles, bool Opens, CompPhobosPlant? Plant = null);

    /// <summary>What is written on a stream's line, and its colour. A heat main carries nothing to weigh: it has the kilowatts that pass now (Framework 0.1027.0), and a stream of goods has none.</summary>
    public readonly record struct Flow(string Label, Color Colour, double Kilograms, double Moles, double? Kilowatts = null);

    public readonly List<SheetUnit> Units = new();
    public readonly List<Face> Faces = new();
    public readonly List<SheetStream> Streams = new();
    public readonly List<Flow> Flows = new();
    public Holdup Holdup;
    /// <summary>The unit the sheet was opened from.</summary>
    public int From;
    /// <summary>The hours its figures cover: a day, or less since the game was loaded.</summary>
    public double Counted;

    /// <summary>Places the units and finds what holds them back, once all are added.</summary>
    public void Finish()
    {
        WorksSheetRule.Place(Units);
        Number();
        Holdup = WorksSheetRule.HoldsBack(Units, Streams);
    }

    /// <summary>Several of one name are numbered, from the top left on, so a sentence names one of them.</summary>
    void Number()
    {
        foreach (IGrouping<string, int> alike in Enumerable.Range(0, Units.Count).GroupBy(i => Faces[i].Name).Where(group => group.Count() > 1).ToList())
        {
            int number = 0;
            foreach (int i in alike.OrderBy(i => Units[i].Row).ThenBy(i => Units[i].Column))
                Faces[i] = Faces[i] with { Name = "PhobosWorks_Numbered".Translate(alike.Key.Named("UNIT"), (++number).Named("NUMBER")).Resolve() };
        }
    }

    // ---- Off the map ----

    /// <summary>One stream as it is gathered: which store of which plant each end is.</summary>
    sealed class Gathered
    {
        public readonly SheetStream Stream = new();
        public readonly List<(int plant, string vessel)> Stores = new();
        public string Label = "";
        public Color Colour;
        public StreamRoute Route;
        /// <summary>It is a heat main, not a good.</summary>
        public bool Heat;

        public void Join(int plant, string vessel, PortRole role)
        {
            Stream.Join(plant, role);
            if (!Stores.Contains((plant, vessel))) Stores.Add((plant, vessel));
        }
    }

    /// <summary>The works a plant belongs to, as it stands now.</summary>
    public static WorksSheet Of(CompPhobosPlant from)
    {
        (List<CompPhobosPlant> plants, List<Gathered> all, List<int> whole) = Gather(from);
        var sheet = new WorksSheet { From = whole.IndexOf(plants.IndexOf(from)), Counted = from.Run!.Book.Counted };
        List<Gathered> mine = all.Where(one => whole.Contains(one.Stream.Ends[0].unit)).ToList();
        foreach (int plant in whole) sheet.Add(plants[plant], mine.FindIndex(one => WaitsFor(plants[plant], plant, one)));
        foreach (Gathered one in mine)
        {
            (double kilograms, double moles) = Amount(plants, one);
            for (int e = 0; e < one.Stream.Ends.Count; e++) one.Stream.Ends[e] = (whole.IndexOf(one.Stream.Ends[e].unit), one.Stream.Ends[e].role);
            sheet.Streams.Add(one.Stream);
            sheet.Flows.Add(new Flow(one.Label, one.Colour, kilograms, moles, one.Heat ? Kilowatts(plants, one) : null));
        }
        sheet.Finish();
        return sheet;
    }

    /// <summary>Every plant and tank of the works a plant belongs to, itself among them (Framework 0.1034.0).</summary>
    public static List<CompPhobosPlant> Members(CompPhobosPlant from)
    {
        (List<CompPhobosPlant> plants, _, List<int> whole) = Gather(from);
        return whole.ConvertAll(i => plants[i]);
    }

    /// <summary>Every plant on the map, every stream between any of them, and which of the plants are of one works with this one.</summary>
    static (List<CompPhobosPlant> Plants, List<Gathered> Streams, List<int> Whole) Gather(CompPhobosPlant from)
    {
        Map map = from.parent.Map;
        List<CompPhobosPlant> plants = MapRegistry<ISteadyLook>.On(map).OfType<CompPhobosPlant>().Where(plant => plant.parent.Spawned && plant.Run != null).ToList();
        if (!plants.Contains(from)) plants.Add(from);
        var place = new Dictionary<CompPhobosPlant, int>();
        for (int i = 0; i < plants.Count; i++) place[plants[i]] = i;
        List<Gathered> all = Piped(map, place);
        all.AddRange(Carried(plants));
        all.AddRange(Chuted(plants, place));
        return (plants, all, WorksSheetRule.Whole(place[from], plants.Count, all.ConvertAll(one => one.Stream)));
    }

    void Add(CompPhobosPlant plant, int waitsFor)
    {
        Vector3 middle = plant.parent.TrueCenter();
        PlantStanding standing = plant.Standing;
        Units.Add(new SheetUnit { East = middle.x, North = middle.z, Cause = standing.Cause, Hours = plant.StandingHours, WaitsFor = waitsFor });
        PlantBook book = plant.Run!.Book;
        double kilogramsIn = 0, kilogramsOut = 0, molesIn = 0, molesOut = 0;
        foreach (PlantStream stream in book.Streams)
        {
            if (stream.In) (kilogramsIn, molesIn) = (kilogramsIn + book.PerDay(stream, false), molesIn + book.PerDay(stream, true));
            else (kilogramsOut, molesOut) = (kilogramsOut + book.PerDay(stream, false), molesOut + book.PerDay(stream, true));
        }
        bool gives = kilogramsOut > 0;
        Faces.Add(new Face(plant.PlainName, gives, gives ? kilogramsOut : kilogramsIn, gives ? molesOut : molesIn, plant.HasWindow, plant));
    }

    /// <summary>Whether a stream is the one that should fill the store a plant waits for.</summary>
    static bool WaitsFor(CompPhobosPlant plant, int at, Gathered one) =>
        plant.Standing is { Cause: PlantCause.NoFeed, Vessel: >= 0 } standing && one.Stores.Contains((at, plant.Run!.Spec.vessels[standing.Vessel].key))
        && one.Stream.Ends.Exists(end => end.unit == at && end.role != PortRole.Gives);

    /// <summary>What a stacker or a hoist carried is the same stream as what people do: goods from one machine to another.</summary>
    static bool Same(StreamRoute passed, StreamRoute drawn) => passed == drawn || (drawn == StreamRoute.Hands && passed == StreamRoute.Machine);

    /// <summary>What passed along a stream in a day, from the books of the plants it joins.</summary>
    static (double kilograms, double moles) Amount(List<CompPhobosPlant> plants, Gathered one)
    {
        double kilogramsIn = 0, kilogramsOut = 0, molesIn = 0, molesOut = 0;
        foreach ((int plant, string vessel) in one.Stores)
        {
            PlantBook book = plants[plant].Run!.Book;
            foreach (PlantStream stream in book.Streams)
            {
                if (!Same(stream.Route, one.Route) || stream.Vessel != vessel || stream.Good != one.Stream.Good) continue;
                if (stream.In) (kilogramsIn, molesIn) = (kilogramsIn + book.PerDay(stream, false), molesIn + book.PerDay(stream, true));
                else (kilogramsOut, molesOut) = (kilogramsOut + book.PerDay(stream, false), molesOut + book.PerDay(stream, true));
            }
        }
        return (WorksSheetRule.Passed(kilogramsOut, kilogramsIn, one.Stream.Carried), WorksSheetRule.Passed(molesOut, molesIn, one.Stream.Carried));
    }

    /// <summary>
    /// What passes along a heat main now, from what its plants gave and took at the last look: the larger, since a radiator or a let-down valve on it is no plant and
    /// has no place on the sheet.
    /// </summary>
    static double Kilowatts(List<CompPhobosPlant> plants, Gathered one)
    {
        double gave = 0, got = 0;
        foreach ((int plant, string vessel) in one.Stores)
        {
            foreach (HeatPort port in plants[plant].HeatPorts)
            {
                if (port.Port.vessel != vessel) continue;
                (gave, got) = (gave + port.Gave, got + port.Got);
            }
        }
        return WorksSheetRule.Passed(gave, got, carried: false);
    }

    static readonly PipeKind[] Kinds = (PipeKind[])Enum.GetValues(typeof(PipeKind));

    static List<Gathered> Piped(Map map, Dictionary<CompPhobosPlant, int> place)
    {
        var found = new List<Gathered>();
        foreach (PipeKind kind in Kinds)
        {
            foreach ((PhobosPipedDef good, List<(CompPhobosPlant machine, PlantPort port)> stores) in MapComponent_PhobosPipes.For(map, kind).Joins())
            {
                var one = new Gathered { Label = good.label, Colour = good.colour, Route = StreamRoute.Pipe, Heat = kind == PipeKind.Heat };
                one.Stream.Good = good.defName;
                foreach ((CompPhobosPlant machine, PlantPort port) in stores)
                {
                    if (place.TryGetValue(machine, out int at)) one.Join(at, port.vessel, port.role);
                }
                if (one.Stream.Ends.Count > 1) found.Add(one);
            }
        }
        return found;
    }

    /// <summary>What goes from one plant straight into another that stands against it (Framework 0.1050.0): a kiln's clinker into the mill.</summary>
    static List<Gathered> Chuted(List<CompPhobosPlant> plants, Dictionary<CompPhobosPlant, int> place)
    {
        var found = new List<Gathered>();
        for (int i = 0; i < plants.Count; i++)
        {
            if (plants[i].parent.GetComp<CompPhobosChute>() is not { } chute) continue;
            var one = new Gathered { Label = chute.Label, Route = StreamRoute.Pipe, Colour = DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(chute.Substance)?.colour ?? Color.white };
            one.Stream.Good = chute.Substance;
            foreach (CompPhobosPlant from in chute.Neighbours())
            {
                if (place.TryGetValue(from, out int at)) one.Join(at, chute.From, PortRole.Gives);
            }
            if (one.Stream.Ends.Count == 0) continue;
            one.Join(i, chute.Vessel, PortRole.Takes);
            found.Add(one);
        }
        return found;
    }

    /// <summary>Things that come out of one plant's hatch and that another's takes. Stores alone make no stream: two tanks of chemfuel have nothing to do with each other.</summary>
    static List<Gathered> Carried(List<CompPhobosPlant> plants)
    {
        var found = new Dictionary<ThingDef, Gathered>();
        for (int i = 0; i < plants.Count; i++)
        {
            CompPhobosPlant plant = plants[i];
            foreach (PlantHatch hatch in plant.Hatches)
            {
                if (!plant.Keeps(hatch)) continue;
                int held = hatch.both ? plant.HeldFor(hatch) : -1;
                for (int g = 0; g < hatch.goods.Count; g++)
                {
                    PlantGood good = hatch.goods[g];
                    if (good.thing is not { } thing || (hatch.both ? g != held : !hatch.gives && !plant.Uses(hatch, good))) continue;
                    if (!found.TryGetValue(thing, out Gathered? one))
                    {
                        found[thing] = one = new Gathered { Label = thing.label, Route = StreamRoute.Hands, Colour = thing.uiIconColor };
                        (one.Stream.Good, one.Stream.Carried) = (thing.defName, true);
                    }
                    one.Join(i, hatch.vessel, hatch.both ? PortRole.Holds : hatch.gives ? PortRole.Gives : PortRole.Takes);
                }
            }
        }
        return found.Values.Where(one => WorksSheetRule.Joins(one.Stream)).ToList();
    }
}

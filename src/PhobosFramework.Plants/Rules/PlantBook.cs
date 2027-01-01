using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>What a plant is doing, or what stops it (docs/development/machines-and-chemistry/running-a-works.md, HM330). The names go into saves.</summary>
public enum PlantCause
{
    /// <summary>It is a store: nothing in it works, so it is never stopped.</summary>
    None,
    Working,
    /// <summary>The player shut it off, or asks for no more batches.</summary>
    SwitchedOff,
    NoPower,
    /// <summary>A stage of its readings or a hard hit stopped it, or a part of it has failed.</summary>
    Broken,
    /// <summary>A person must do something: light its fire, bring what lies about the map.</summary>
    Hands,
    /// <summary>What it makes has nowhere to go.</summary>
    Full,
    NoFeed,
    /// <summary>Nothing is wanting and nothing is made yet: it warms up, or runs out what it holds.</summary>
    Warming,
    /// <summary>It makes heat, is hot, and nobody on its main asks for any (Framework 0.1027.0).</summary>
    NoTakers,
    /// <summary>It is shut for its turnaround (Framework 0.1027.0).</summary>
    Turnaround,
    /// <summary>It turned itself off to spare the batteries on its power line (Framework 0.1029.0).</summary>
    SparesBatteries,
    /// <summary>It works on heat from a main, or takes heat off one, and none comes (Framework 0.1040.0).</summary>
    NoHeat,
    /// <summary>It works for another building, which asks for nothing of it now (Framework 0.1069.0): a fusor with no batch to shine on.</summary>
    NotCalled,
}

/// <summary>By which way something came into a plant's store, or left it.</summary>
public enum StreamRoute
{
    Other,
    Pipe,
    Hands,
    /// <summary>The plant's own well.</summary>
    Well,
    /// <summary>Another mod's network: Rimefeller's oil, plumbing.</summary>
    Network,
    /// <summary>Used by the building the store is part of: a launch, a generator's burner.</summary>
    Used,
    /// <summary>Boiled off, leaked, let out or thrown away: neither in nor out.</summary>
    Lost,
    /// <summary>Carried by a machine: a stockyard's stacker, a hoist (Framework 0.1068.0).</summary>
    Machine,
}

/// <summary>The way something passed, and as what good (its Def's name; "" for the substance alone).</summary>
public readonly record struct Passage(StreamRoute Route, string Good = "")
{
    public static readonly Passage Lost = new(StreamRoute.Lost);
}

/// <summary>What a plant did in one quadrum.</summary>
public sealed class BookPage
{
    /// <summary>The quadrum, counted from the first of year 0.</summary>
    public int Quadrum;
    /// <summary>Kilograms of each substance that came into its stores, and that left them.</summary>
    public readonly Dictionary<string, double> In = new(StringComparer.Ordinal), Out = new(StringComparer.Ordinal);
    /// <summary>Kilowatt-hours of electricity used, of heat from its own fires, of heat given to its surroundings and taken from them.</summary>
    public double Power, Fuel, Given, Taken;
    /// <summary>Kilowatt-hours it gave to heat mains, and those it took from them (Framework 0.1027.0).</summary>
    public double ToMains, FromMains;
    /// <summary>Kilowatt-hours of electricity its turbines made (Framework 0.1040.0).</summary>
    public double MadePower;
    /// <summary>Kilograms boiled off, leaked or let out.</summary>
    public double Lost;
    /// <summary>
    /// What it asked of people and what it cost itself (Framework 0.1063.0; docs/development/world/scale-up.md, HM442): the hours people spent on it by hand, fetching for it
    /// counted in; the hours of mending and turnarounds; the runs between turnarounds its dirt built up by; and the health its parts lost, one being a part worn through.
    /// </summary>
    public double HandHours, MendHours, Dirt, Worn;
    /// <summary>The hours of each cause.</summary>
    public readonly double[] Hours = new double[Enum.GetValues<PlantCause>().Length];

    public double HoursOf(PlantCause cause) => Hours[(int)cause];

    /// <summary>The hours it could have worked: all it was looked at, but for a store's.</summary>
    public double AllHours()
    {
        double hours = 0;
        foreach (double each in Hours) hours += each;
        return hours;
    }

    /// <summary>Whether anything is written on it.</summary>
    public bool Empty => In.Count + Out.Count == 0 && Power + Fuel + Given + Taken + ToMains + FromMains + MadePower + Lost + HandHours + MendHours + Dirt + Worn <= 0 && AllHours() <= 0;

    /// <summary>Adds another page to this one: a year from its quadrums.</summary>
    public void Add(BookPage other)
    {
        foreach (KeyValuePair<string, double> one in other.In) Add(In, one.Key, one.Value);
        foreach (KeyValuePair<string, double> one in other.Out) Add(Out, one.Key, one.Value);
        Power += other.Power;
        Fuel += other.Fuel;
        Given += other.Given;
        Taken += other.Taken;
        ToMains += other.ToMains;
        FromMains += other.FromMains;
        MadePower += other.MadePower;
        Lost += other.Lost;
        HandHours += other.HandHours;
        MendHours += other.MendHours;
        Dirt += other.Dirt;
        Worn += other.Worn;
        for (int i = 0; i < Hours.Length; i++) Hours[i] += other.Hours[i];
    }

    internal static void Add(Dictionary<string, double> into, string key, double amount) => into[key] = into.GetValueOrDefault(key) + amount;
}

/// <summary>What passed one store of a plant one way as one good, over the last day (HM332). Kept hour by hour, and never saved.</summary>
public sealed class PlantStream
{
    const int Buckets = 24;

    public readonly string Vessel, Good;
    public readonly StreamRoute Route;
    /// <summary>Into the plant; otherwise out of it.</summary>
    public readonly bool In;
    readonly double[] kilograms = new double[Buckets], moles = new double[Buckets];
    long last;

    public PlantStream(string vessel, Passage by, bool into, long hour) => (Vessel, Good, Route, In, last) = (vessel, by.Good, by.Route, into, hour);

    internal void Add(long hour, double kilogram, double mole)
    {
        Turn(hour);
        kilograms[last % Buckets] += kilogram;
        moles[last % Buckets] += mole;
    }

    /// <summary>The kilograms, or the moles, that passed in the last day.</summary>
    public double Kilograms(long hour) => Sum(kilograms, hour);
    public double Moles(long hour) => Sum(moles, hour);

    double Sum(double[] of, long hour)
    {
        Turn(hour);
        double sum = 0;
        foreach (double each in of) sum += each;
        return sum;
    }

    /// <summary>Empties the hours gone by since the last look; a day or more, and all of them.</summary>
    void Turn(long hour)
    {
        for (long at = Math.Max(last + 1, hour - Buckets + 1); at <= hour; at++) kilograms[at % Buckets] = moles[at % Buckets] = 0;
        last = Math.Max(last, hour);
    }
}

/// <summary>
/// The book of a plant (Framework 0.1025.0; docs/development/machines-and-chemistry/running-a-works.md, HM330 to HM333): for each quadrum what came in and went out,
/// the power and fuel it used, the heat it gave and took, and the hours it worked or stood, by cause. Six quadrums are kept. Beside them is what passed each store in
/// the last day, by way and good, which is not saved. A plant with none of a thing writes nothing of it. Game-free.
/// </summary>
public sealed class PlantBook
{
    /// <summary>The last whole year, the quadrum before it, and the one under way.</summary>
    public const int Kept = 6;
    /// <summary>The quadrums of a year.</summary>
    public const int Year = 4;
    /// <summary>What is less than this passed nowhere, kilograms.</summary>
    const double Trace = 1e-9;
    const string PageLine = "page", SinceLine = "since", InWord = "in.", OutWord = "out.", HoursWord = "hours.", PowerWord = "power", FuelWord = "fuel", GivenWord = "given",
        TakenWord = "taken", ToMainsWord = "tomains", FromMainsWord = "frommains", MadePowerWord = "madepower", LostWord = "lost",
        HandHoursWord = "handhours", MendHoursWord = "mendhours", DirtWord = "dirt", WornWord = "worn";

    readonly List<BookPage> pages = new();
    readonly List<PlantStream> streams = new();
    double hour, began = -1;

    /// <summary>The pages kept, oldest first; the last is the quadrum under way.</summary>
    public IReadOnlyList<BookPage> Pages => pages;
    /// <summary>What passed each store in the last day. Counted since the plant was last loaded or built (<see cref="Counted"/>).</summary>
    public IReadOnlyList<PlantStream> Streams => streams;
    /// <summary>The game's tick the book was begun at, as the caller counts, or -1 for one not begun.</summary>
    public long Since { get; private set; } = -1;
    /// <summary>The hours the streams' figures cover: a day, or less since a load.</summary>
    public double Counted => began < 0 ? 0 : Math.Min(hour - began, 23 + (hour - Math.Floor(hour)));

    /// <summary>
    /// Says what time it is: call it at every look, before anything is booked. A new quadrum turns the page, and the oldest beyond <see cref="Kept"/> goes. A quadrum
    /// before the open one (the colony's ship went west over the date line) keeps the page as it is.
    /// </summary>
    public void Turn(long tick, int quadrum, double hours)
    {
        if (Since < 0) Since = tick;
        hour = Math.Max(hour, hours);
        if (began < 0) began = hour;
        if (pages.Count > 0 && pages[^1].Quadrum >= quadrum) return;
        // A quadrum in which nothing was written leaves no page behind.
        if (pages.Count > 0 && pages[^1].Empty) pages.RemoveAt(pages.Count - 1);
        pages.Add(new BookPage { Quadrum = quadrum });
        pages.RemoveAll(page => page.Quadrum <= quadrum - Kept);
    }

    /// <summary>The page being written, or null before the first look.</summary>
    BookPage? Open => pages.Count > 0 ? pages[^1] : null;

    /// <summary>Something passed a store: kilograms and moles above nothing came in, below it went out.</summary>
    public void Passed(string vessel, string substance, double kilograms, double moles, Passage by)
    {
        if (Open is not { } page || Math.Abs(kilograms) < Trace) return;
        if (by.Route == StreamRoute.Lost)
        {
            page.Lost += Math.Abs(kilograms);
            return;
        }
        bool into = kilograms > 0;
        BookPage.Add(into ? page.In : page.Out, substance, Math.Abs(kilograms));
        StreamOf(vessel, by, into).Add((long)hour, Math.Abs(kilograms), Math.Abs(moles));
    }

    PlantStream StreamOf(string vessel, Passage by, bool into)
    {
        foreach (PlantStream stream in streams)
        {
            if (stream.In == into && stream.Route == by.Route && stream.Vessel == vessel && stream.Good == by.Good) return stream;
        }
        var made = new PlantStream(vessel, by, into, (long)hour);
        streams.Add(made);
        return made;
    }

    /// <summary>Kilowatt-hours of electricity it used.</summary>
    public void Used(double kilowattHours)
    {
        if (Open is { } page && kilowattHours > 0) page.Power += kilowattHours;
    }

    /// <summary>Kilowatt-hours of electricity it made.</summary>
    public void Generated(double kilowattHours)
    {
        if (Open is { } page && kilowattHours > 0) page.MadePower += kilowattHours;
    }

    /// <summary>Kilowatt-hours its fires gave.</summary>
    public void Burnt(double kilowattHours)
    {
        if (Open is { } page && kilowattHours > 0) page.Fuel += kilowattHours;
    }

    /// <summary>Kilowatt-hours it gave to its surroundings; below nothing, took from them.</summary>
    public void Heat(double kilowattHours)
    {
        if (Open is not { } page) return;
        if (kilowattHours > 0) page.Given += kilowattHours;
        else page.Taken -= kilowattHours;
    }

    /// <summary>Kilowatt-hours it gave to a heat main; below nothing, took from one.</summary>
    public void Mains(double kilowattHours)
    {
        if (Open is not { } page) return;
        if (kilowattHours > 0) page.ToMains += kilowattHours;
        else page.FromMains -= kilowattHours;
    }

    /// <summary>Somebody spent these hours on it: by hand, or mending it.</summary>
    public void Worked(double hours, bool mending)
    {
        if (Open is not { } page || !(hours > 0)) return;
        if (mending) page.MendHours += hours;
        else page.HandHours += hours;
    }

    /// <summary>What its own work did to it: the runs its dirt built up by, and the health a part lost.</summary>
    public void Aged(double dirt, double worn)
    {
        if (Open is not { } page) return;
        page.Dirt += Math.Max(0, dirt);
        page.Worn += Math.Max(0, worn);
    }

    /// <summary>It stood so for these hours. A store has no hours.</summary>
    public void Stood(PlantCause cause, double hours)
    {
        if (Open is { } page && cause != PlantCause.None && hours > 0) page.Hours[(int)cause] += hours;
    }

    /// <summary>The kilograms, or moles, a day that passed one way by a stream's own figure, over the hours counted.</summary>
    public double PerDay(PlantStream stream, bool inMoles)
    {
        double counted = Counted;
        return counted <= 0 ? 0 : (inMoles ? stream.Moles((long)hour) : stream.Kilograms((long)hour)) * 24 / counted;
    }

    /// <summary>Several finished or open quadrums as one: <paramref name="count"/> of them, the last being <paramref name="back"/> before the one under way.</summary>
    public BookPage Sum(int back, int count)
    {
        var sum = new BookPage();
        if (pages.Count == 0) return sum;
        int last = pages[^1].Quadrum - back;
        sum.Quadrum = last;
        foreach (BookPage page in pages)
        {
            if (page.Quadrum <= last && page.Quadrum > last - count) sum.Add(page);
        }
        return sum;
    }

    // ---- The save ----

    /// <summary>The book as lines of text: a page a line, with only what is not nothing.</summary>
    public List<string> Write()
    {
        var lines = new List<string>();
        if (Since >= 0) lines.Add(SinceLine + " " + Since.ToString(CultureInfo.InvariantCulture));
        foreach (BookPage page in pages)
        {
            var line = new StringBuilder(PageLine).Append(' ').Append(page.Quadrum);
            foreach (KeyValuePair<string, double> one in page.In) Add(line, InWord + one.Key, one.Value);
            foreach (KeyValuePair<string, double> one in page.Out) Add(line, OutWord + one.Key, one.Value);
            Add(line, PowerWord, page.Power);
            Add(line, FuelWord, page.Fuel);
            Add(line, GivenWord, page.Given);
            Add(line, TakenWord, page.Taken);
            Add(line, ToMainsWord, page.ToMains);
            Add(line, FromMainsWord, page.FromMains);
            Add(line, MadePowerWord, page.MadePower);
            Add(line, LostWord, page.Lost);
            Add(line, HandHoursWord, page.HandHours);
            Add(line, MendHoursWord, page.MendHours);
            Add(line, DirtWord, page.Dirt);
            Add(line, WornWord, page.Worn);
            for (int i = 0; i < page.Hours.Length; i++) Add(line, HoursWord + (PlantCause)i, page.Hours[i]);
            lines.Add(line.ToString());
        }
        return lines;
    }

    /// <summary>Puts back what a save held. What it cannot read is passed over: a good a plant no longer has stays in its old pages.</summary>
    public void Read(IReadOnlyList<string> lines)
    {
        pages.Clear();
        foreach (string line in lines)
        {
            string[] words = (line ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2) continue;
            if (words[0] == SinceLine && long.TryParse(words[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long since)) Since = since;
            if (words[0] != PageLine || !int.TryParse(words[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int quadrum)) continue;
            var page = new BookPage { Quadrum = quadrum };
            for (int w = 2; w + 1 < words.Length; w += 2)
            {
                if (double.TryParse(words[w + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value) && value > 0) Put(page, words[w], value);
            }
            if (pages.Count == 0 || pages[^1].Quadrum < quadrum) pages.Add(page);
        }
    }

    static void Put(BookPage page, string word, double value)
    {
        if (word.StartsWith(InWord, StringComparison.Ordinal)) page.In[word[InWord.Length..]] = value;
        else if (word.StartsWith(OutWord, StringComparison.Ordinal)) page.Out[word[OutWord.Length..]] = value;
        else if (word.StartsWith(HoursWord, StringComparison.Ordinal))
        {
            if (Enum.TryParse(word[HoursWord.Length..], out PlantCause cause) && (int)cause < page.Hours.Length) page.Hours[(int)cause] = value;
        }
        else if (word == PowerWord) page.Power = value;
        else if (word == FuelWord) page.Fuel = value;
        else if (word == GivenWord) page.Given = value;
        else if (word == TakenWord) page.Taken = value;
        else if (word == ToMainsWord) page.ToMains = value;
        else if (word == FromMainsWord) page.FromMains = value;
        else if (word == MadePowerWord) page.MadePower = value;
        else if (word == LostWord) page.Lost = value;
        else if (word == HandHoursWord) page.HandHours = value;
        else if (word == MendHoursWord) page.MendHours = value;
        else if (word == DirtWord) page.Dirt = value;
        else if (word == WornWord) page.Worn = value;
    }

    /// <summary>Six figures: a tonne to the gram, and short in a save.</summary>
    static void Add(StringBuilder line, string name, double value)
    {
        if (value > 0) line.Append(' ').Append(name).Append(' ').Append(value.ToString("G6", CultureInfo.InvariantCulture));
    }
}

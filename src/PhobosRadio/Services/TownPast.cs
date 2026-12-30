using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One thing that happened in a town.</summary>
public sealed class TownEvent
{
    public int year;
    public PhobosTownEventDef def = null!;
    public int wording;
    /// <summary>Whom it was about, or (in play, Radio 0.208.0) the Def's name of the radio it was about; "" for neither.</summary>
    public string person = "";
    /// <summary>Whether somebody has told the colony.</summary>
    public bool told;

    /// <summary>How it is told, without the year.</summary>
    public string Words(Settlement town)
    {
        PhobosTownRadioPartDef? part = def.time == TownEventTime.InPlay ? DefDatabase<PhobosTownRadioPartDef>.GetNamedSilentFail(person) : null;
        return def.lines[UnityEngine.Mathf.Clamp(wording, 0, def.lines.Count - 1)].Formatted(town.Label.Named("TOWN"), person.Named("PERSON"), (part?.label ?? person).Named("PART"),
            (part?.SetLabel ?? person).Named("SET")).Resolve();
    }
}

/// <summary>
/// What towns remember (Radio 0.201.0; docs/development/living-region.md, LR31; the owner, 4 Dec 2026: "should we generate a back-history for towns going back to the year from when you started the
/// game?"): how a town began, its first radio, and a few things of the colony's own years that explain what it has on the air now. Nothing in it changes the town. What happens in play (0.208.0: <see cref="TownHappenings"/>) is remembered after it.
/// <para>Worked out from the town's and the world's numbers, when somebody first tells of it, and kept from then on, so neither a new version nor a change in the town rewrites
/// what the colony was told. A town nobody told of takes nothing in the save.</para>
/// <para>Cost: nothing each tick. A town's past is worked out once: one pass over some forty Defs a happening, and one over the years since the colony began.</para>
/// </summary>
public static class TownPast
{
    // Numbers of their own for each thing drawn from one town's.
    const int AgeSalt = 101, FoundingSalt = 103, RadioSalt = 107, RadioYearSalt = 109, CountSalt = 113, YearsSalt = 127, WhySalt = 131, LifeSalt = 137, WordsSalt = 139, NameSalt = 149, OrderSalt = 151, HardSalt = 157;
    const int Rolls = 10000;

    static double Roll(int seed, int also) => SeededPickRule.One(seed, also, Rolls) / (double)Rolls;

    /// <summary>The calendar's year the colony began in.</summary>
    static int ColonyYear => GenDate.Year(Find.TickManager.gameStartAbsTick, 0f);

    internal static int YearNow => GenDate.Year(Find.TickManager.TicksAbs, 0f);

    /// <summary>What a town's past is judged by.</summary>
    readonly record struct Facts(TownKind Kind, TechLevel Tech, bool Radio, List<PhobosTownRadioPartDef> Parts, TownRadios.Land Land, float Temperature);

    static bool Fits(PhobosTownEventDef def, in Facts of)
    {
        if (def.commonality <= 0f || of.Tech < def.minTechLevel || of.Tech > def.maxTechLevel || of.Kind.People < def.minPeople || of.Kind.People > def.maxPeople) return false;
        if (def.needsCoast && !of.Land.Coast || def.needsHills && !of.Land.Hills || def.needsLonely && !of.Land.Lonely || !def.temperature.Includes(of.Temperature)) return false;
        if (def.radio && !of.Radio) return false;
        foreach (PhobosTownRadioPartDef part in def.has)
            if (!of.Parts.Contains(part)) return false;
        foreach (PhobosTownRadioPartDef part in def.lacks)
            if (of.Parts.Contains(part)) return false;
        return true;
    }

    /// <summary>
    /// Whether a town has had a hard year (Radio 0.273.0, MA20): something happened in play this calendar year or last that broke its radio or cost it savings. Read from the past it
    /// keeps; a town nothing has happened to in play has had none.
    /// </summary>
    internal static bool HardYear(Settlement town) => Lately(town, static def => def.breaks != TownBreaks.None || def.savings.min < 0f);

    /// <summary>Whether a town has had a good year: something in play this calendar year or last added to its savings (Radio 0.273.0, MA20).</summary>
    internal static bool GoodYear(Settlement town) => Lately(town, static def => def.savings.max > 0f);

    static bool Lately(Settlement town, System.Func<PhobosTownEventDef, bool> fits)
    {
        if (TownRadios.HeldOf(town)?.past is not { } past) return false;
        int since = YearNow - 1;
        foreach (TownEvent each in past)
            if (each.def.time == TownEventTime.InPlay && each.year >= since && fits(each.def)) return true;
        return false;
    }

    /// <summary>A town's past as its numbers give it now, oldest first. Keeps nothing.</summary>
    internal static List<TownEvent> Make(Settlement town)
    {
        var past = new List<TownEvent>();
        if (TownKinds.Of(town) is not { } kind) return past;
        int seed = TownKinds.SeedOf(town);
        var facts = new Facts(kind, town.Faction.def.techLevel, SettlementRadios.KitOf(town) != null, TownRadios.OwnedBy(town), TownRadios.LandOf(town),
            WorldPlaces.OnSurface(town.Tile) ? Find.WorldGrid[town.Tile].temperature : 15f);

        void Add(int year, PhobosTownEventDef? def)
        {
            if (def == null) return;
            int own = Gen.HashCombineInt(seed, GenText.StableStringHash(def.defName));
            int wording = SeededPickRule.One(own, WordsSalt, def.lines.Count);
            past.Add(new TownEvent { year = year, def = def, wording = wording, person = def.lines[wording].Contains("{PERSON") ? NameOf(town.Faction, own) : "" });
        }

        PhobosTownEventDef? Pick(System.Predicate<PhobosTownEventDef> which, int salt)
        {
            List<PhobosTownEventDef> all = PhobosTownEventDef.All;
            Facts of = facts;
            var weights = all.Select(def => which(def) && !past.Exists(each => each.def == def) && Fits(def, of) ? def.commonality : 0.0).ToList();
            List<int> chosen = SeededPickRule.Weighted(Gen.HashCombineInt(seed, salt), weights, 1);
            return chosen.Count == 0 ? null : all[chosen[0]];
        }

        // Before the colony came. A town made since then began in the year the game made it.
        int colony = ColonyYear, last = YearNow - 1;
        bool late = town.creationGameTicks > GenDate.TicksPerDay;
        int founded = late ? GenDate.Year(GenDate.TickGameToAbs(town.creationGameTicks), 0f)
            : colony - TownPastRule.Age(Roll(seed, AgeSalt), (int)kind.Size, facts.Tech < TechLevel.Industrial);
        Add(founded, Pick(static def => def.time == TownEventTime.Founding, FoundingSalt));
        if (!late && facts.Radio && facts.Parts.Exists(static part => part.bands.Count > 0) && colony - 1 > founded)
            Add(founded + 1 + SeededPickRule.One(seed, RadioYearSalt, colony - 1 - founded), Pick(static def => def.time == TownEventTime.FirstRadio, RadioSalt));

        // Since then: hard years, which neighbours share; one reason for what they have or lack; and ordinary things.
        int from = System.Math.Max(colony, founded + 1), most = TownPastRule.Count(last - from + 1, Roll(seed, CountSalt)), before = past.Count;
        if (most <= 0) return past;
        UnityEngine.Vector3 at = Find.WorldGrid.GetTileCenter(town.Tile).normalized;
        int area = Gen.HashCombineInt(Find.World.info.Seed, TownPastRule.Area(at.x, at.y, at.z) + 1);
        List<PhobosTownEventDef> hard = PhobosTownEventDef.All.Where(static def => def.time == TownEventTime.HardYear).ToList();
        for (int year = last; year >= from && past.Count - before < System.Math.Max(1, most / 2); year--)
        {
            if (!TownPastRule.Hard(area, year) || Roll(Gen.HashCombineInt(seed, HardSalt), year) >= TownPastRule.Remembered) continue;
            List<int> what = SeededPickRule.Weighted(Gen.HashCombineInt(area, year), hard.Select(static def => (double)def.commonality).ToList(), 1);
            if (what.Count == 0 || !Fits(hard[what[0]], facts) || past.Exists(each => each.def == hard[what[0]] || each.def.cameOf == hard[what[0]])) continue;
            PhobosTownEventDef came = hard[what[0]];
            Add(year, Pick(def => def == came || def.cameOf == came, WhySalt) ?? came);
        }
        var taken = past.Select(static each => each.year).ToList();
        List<int> years = TownPastRule.Years(Gen.HashCombineInt(seed, YearsSalt), from, last, most - (past.Count - before), taken);
        for (int i = 0; i < years.Count; i++)
        {
            bool why = !past.Exists(static each => each.def.radio && each.def.time == TownEventTime.Since);
            PhobosTownEventDef? Since(bool radio) => Pick(def => def.time == TownEventTime.Since && def.cameOf == null && def.radio == radio, (radio ? WhySalt : LifeSalt) + 1000 * (i + 1));
            Add(years[i], why ? Since(true) ?? Since(false) : Since(false));
        }
        past.Sort(static (a, b) => a.year.CompareTo(b.year));
        return past;
    }

    /// <summary>A name of somebody there, always the same for one happening. The game's own dice are left as they were.</summary>
    internal static string NameOf(Faction faction, int seed)
    {
        Rand.PushState(Gen.HashCombineInt(seed, NameSalt));
        try
        {
            return WorldPost.NameFor(faction);
        }
        finally
        {
            Rand.PopState();
        }
    }

    /// <summary>A town's past, worked out and kept the first time it is asked for: what to call before anything in the town changes.</summary>
    internal static List<TownEvent> Keep(Settlement town, TownRadio held)
    {
        if (held.past != null) return held.past;
        held.past = Make(town);
        if (Seen.Wants("radio.town-past", null, held.past.Count > 2 ? "both times" : "before"))
            Seen.Note("radio.town-past", null, town.LabelCap + ": " + string.Join("; ", held.past.Select(static each => each.year + " " + each.def.label)), held.past.Count > 2 ? "both times" : "before");
        if (Seen.On) NoteNeighbours(town, held.past);
        return held.past;
    }

    /// <summary>Test row 1582: other towns whose pasts, each worked out and kept by itself, hold the same hard year, and how far off the nearest is. Only while notes are taken.</summary>
    static void NoteNeighbours(Settlement town, List<TownEvent> past)
    {
        if (!Seen.Wants("radio.town-hard-year")) return;
        foreach (TownEvent hard in past)
        {
            if (HardOf(hard) is not { } what) continue;
            List<Settlement> same = Find.WorldObjects.Settlements.Where(other => other != town && WorldPlaces.SameLayer(other.Tile, town.Tile)
                && TownRadios.HeldOf(other)?.past is { } theirs && theirs.Exists(each => each.year == hard.year && HardOf(each) == what)).ToList();
            if (same.Count == 0 || !Seen.On) continue;
            Seen.Note("radio.town-hard-year", null, what.label + " " + hard.year + ": " + town.LabelCap + ", " + string.Join(", ", same.Select(static each => each.LabelCap)), null, new[]
            {
                new KeyValuePair<string, double>("others", same.Count), new KeyValuePair<string, double>("nearestTiles", same.Min(other => WorldPlaces.TilesApart(other.Tile, town.Tile))),
            });
            return;
        }
    }

    /// <summary>The hard year a happening tells of, itself or what came of it; null for any other.</summary>
    static PhobosTownEventDef? HardOf(TownEvent of) => of.def.time == TownEventTime.HardYear ? of.def : of.def.cameOf is { time: TownEventTime.HardYear } came ? came : null;

    /// <summary>What is told next of a town: why its radio is as it is first, then the rest in an order of its own. Null with nothing left.</summary>
    internal static TownEvent? Next(Settlement town, TownRadio held)
    {
        int seed = Gen.HashCombineInt(TownKinds.SeedOf(town), OrderSalt);
        TownEvent? next = null;
        int best = int.MaxValue;
        foreach (TownEvent each in Keep(town, held))
        {
            int rank = (each.def.radio && each.def.time is TownEventTime.Since or TownEventTime.InPlay ? 0 : Rolls) + SeededPickRule.One(seed, GenText.StableStringHash(each.def.defName), Rolls);
            if (each.told || rank >= best) continue;
            best = rank;
            next = each;
        }
        return next;
    }

    /// <summary>The most things of play a town remembers: the oldest of them the colony was told goes first.</summary>
    const int MostInPlay = 8;

    /// <summary>Something happened in a town in play (Radio 0.208.0), and is remembered with the rest. <paramref name="about"/> is somebody, or a radio's Def name; null for somebody of theirs.</summary>
    internal static TownEvent Add(Settlement town, TownRadio held, PhobosTownEventDef def, string? about, bool told)
    {
        List<TownEvent> past = Keep(town, held);
        var now = new TownEvent { year = YearNow, def = def, wording = Rand.Range(0, def.lines.Count), person = about ?? NameOf(town.Faction, Rand.Int), told = told };
        past.Add(now);
        if (past.Count(static each => each.def.time == TownEventTime.InPlay) > MostInPlay)
        {
            int known = past.FindIndex(static each => each.def.time == TownEventTime.InPlay && each.told);
            past.RemoveAt(known >= 0 ? known : past.FindIndex(static each => each.def.time == TownEventTime.InPlay));
        }
        TownRadios.Changed();
        if (Seen.Wants("radio.town-happening", null, def.defName)) Seen.Note("radio.town-happening", null, town.LabelCap + ": " + now.Words(town), def.defName);
        // Radio 0.617.0 (GZ30): what the colony did for them is news in their paper.
        TownPapers.Helped(town, def);
        // Radio 0.269.0 (MA17): a town that has had the colony's mail writes of it.
        TownLetters.Happened(town, now);
        return now;
    }

    static readonly Dictionary<int, int> toldOn = new();

    public static void Clear() => toldOn.Clear();

    /// <summary>One more thing of a town's past is known. Null with nothing left, or where one was told today already and <paramref name="onceADay"/>.</summary>
    internal static string? Tell(Settlement town, TownRadio held, string how, bool onceADay = false)
    {
        int day = Find.TickManager.TicksGame / GenDate.TicksPerDay;
        if (onceADay && toldOn.TryGetValue(town.ID, out int on) && on == day || Next(town, held) is not { } next) return null;
        toldOn[town.ID] = day;
        next.told = true;
        TownRadios.Changed();
        if (Seen.Wants("radio.town-past-told", null, how)) Seen.Note("radio.town-past-told", null, town.LabelCap + ": " + next.year + " " + next.def.label, how);
        return Line(town, next);
    }

    /// <summary>A happening with its year, as somebody tells it.</summary>
    internal static string Line(Settlement town, TownEvent of) => "PhobosRadioTown_PastSaid".Translate(of.year.ToString().Named("YEAR"), of.Words(town).Named("WHAT")).Resolve();

    /// <summary>The first time the colony and a town talked, from its card, or null.</summary>
    internal static (int Year, string Words)? FirstTalk(Settlement town)
    {
        QslCard? first = RadioQsl.Cards.Where(card => card.Settlement == town && card.Kind != QslContact.Listener).OrderBy(static card => card.Tick).FirstOrDefault();
        if (first == null) return null;
        string words = first.Band != null ? "PhobosRadioTown_FirstTalkOn".Translate(first.Operator.Named("OPERATOR"), first.Band.label.Named("BAND")).Resolve()
            : "PhobosRadioTown_FirstTalk".Translate(first.Operator.Named("OPERATOR")).Resolve();
        return (GenDate.Year(first.Tick, 0f), words);
    }
}

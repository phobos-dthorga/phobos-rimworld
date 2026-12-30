using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How a town's paper came to the colony. Saved by name: never rename one.</summary>
public enum PaperWay
{
    None,
    /// <summary>Its front page was read out on the evening air.</summary>
    Air,
    /// <summary>Sent for nothing by a town that takes the colony's own.</summary>
    Swapped,
    /// <summary>Bought from a trader.</summary>
    Bought,
    /// <summary>A copy that came some other way, read by one of the colony's people.</summary>
    Read,
}

/// <summary>
/// One issue of a town's own paper (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ31), kept with its words, so it never changes once it is printed: whose it is, the day it is of, its
/// stories in print order, what the colony's own reader misses in it, and how much of it has reached the colony. Saved, in the archive and in each copy.
/// </summary>
public sealed class PhobosTownPaper : IExposable
{
    /// <summary>The town's world object number, its name then, its number for what it prints on which day, and its faction's number and name.</summary>
    public int town = -1, seed, faction = -1;
    public string townName = "", factionName = "", paper = "";
    public int number, day;
    public List<PaperStory> stories = new();
    /// <summary>What was left out and the colony knows of, in words; empty for nothing.</summary>
    public string note = "";
    /// <summary>What has come: nothing yet, the front page, or all of it.</summary>
    public int come;
    public PaperWay way;
    /// <summary>The day it came, or -1; and whether the player has had it open since.</summary>
    public int cameDay = -1;
    public bool looked;
    /// <summary>Who thinks better or worse of the colony for it, in words; empty where nobody does.</summary>
    public string thinks = "";
    public HashSet<int> readers = new();

    List<string>? storyLines;

    public bool Whole => come == 2;

    public bool Hostile => Find.FactionManager.AllFactionsListForReading.Find(each => each.loadID == faction) is { } theirs && theirs.HostileTo(Faction.OfPlayer);

    int NumberNow => TownPaperRule.Number(seed, Gazette.Today);

    /// <summary>Old once its town has printed two more, as a copy of the colony's own paper is.</summary>
    public bool Old => GazetteRule.IsOld(number, NumberNow);

    public bool InRack => GazetteRule.InRack(number, NumberNow);

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) storyLines = stories.ConvertAll(static each => each.ToField());
        Scribe_Values.Look(ref town, "PhobosPaper_Town", -1);
        Scribe_Values.Look(ref seed, "PhobosPaper_Seed");
        Scribe_Values.Look(ref faction, "PhobosPaper_Faction", -1);
        Scribe_Values.Look(ref townName, "PhobosPaper_TownName", "");
        Scribe_Values.Look(ref factionName, "PhobosPaper_FactionName", "");
        Scribe_Values.Look(ref paper, "PhobosPaper_Name", "");
        Scribe_Values.Look(ref number, "PhobosPaper_Number");
        Scribe_Values.Look(ref day, "PhobosPaper_Day");
        Scribe_Collections.Look(ref storyLines, "PhobosPaper_Stories", LookMode.Value);
        Scribe_Values.Look(ref note, "PhobosPaper_Note", "");
        Scribe_Values.Look(ref come, "PhobosPaper_Come");
        Scribe_Values.Look(ref way, "PhobosPaper_Way", PaperWay.None);
        Scribe_Values.Look(ref cameDay, "PhobosPaper_CameDay", -1);
        Scribe_Values.Look(ref looked, "PhobosPaper_Looked");
        Scribe_Values.Look(ref thinks, "PhobosPaper_Thinks", "");
        Scribe_Collections.Look(ref readers, "PhobosPaper_Readers", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            stories = (storyLines ?? new List<string>()).Select(PaperStory.FromField).OfType<PaperStory>().ToList();
            readers ??= new HashSet<int>();
        }
        if (Scribe.mode is LoadSaveMode.Saving or LoadSaveMode.PostLoadInit) storyLines = null;
    }
}

/// <summary>What the colony did that a paper would print. Saved by name: never rename one.</summary>
public enum PaperDeedKind
{
    /// <summary>People of a faction came to attack a home of the colony's and were beaten off.</summary>
    RaidBeaten,
    /// <summary>A missile of the colony's struck a town, and they know whose it was.</summary>
    Struck,
    /// <summary>The colony did a town some good.</summary>
    Helped,
}

/// <summary>One deed of the colony's, kept while it is news: what, when and where, whom it befell, and how many.</summary>
public sealed class PaperDeed : IExposable
{
    public PaperDeedKind kind;
    public int day;
    public PlanetTile tile = PlanetTile.Invalid;
    /// <summary>The faction it befell, by its number, and its name then.</summary>
    public int faction = -1;
    public string factionName = "";
    /// <summary>The town it befell, or -1; and its name, or the name of the home that was attacked.</summary>
    public int town = -1;
    public string place = "";
    public int count;
    /// <summary>For help: the happening's Def, whose own line the paper prints.</summary>
    public string def = "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref kind, "PhobosPaperDeed_Kind");
        Scribe_Values.Look(ref day, "PhobosPaperDeed_Day");
        Scribe_Values.Look(ref tile, "PhobosPaperDeed_Tile", PlanetTile.Invalid);
        Scribe_Values.Look(ref faction, "PhobosPaperDeed_Faction", -1);
        Scribe_Values.Look(ref factionName, "PhobosPaperDeed_FactionName", "");
        Scribe_Values.Look(ref town, "PhobosPaperDeed_Town", -1);
        Scribe_Values.Look(ref place, "PhobosPaperDeed_Place", "");
        Scribe_Values.Look(ref count, "PhobosPaperDeed_Count");
        Scribe_Values.Look(ref def, "PhobosPaperDeed_Def", "");
    }
}

/// <summary>
/// The towns' papers the colony knows of, the deeds of its own that are still news, and when each faction last thought better or worse of it for what it read (Radio 0.617.0). Nothing ticks.
/// </summary>
public sealed class GameComponent_PhobosTownPapers : GameComponent
{
    /// <summary>Every issue made and still kept, the oldest first. One no part of which has come is only a trader's or a raider's copy so far, and is shown nowhere.</summary>
    internal List<PhobosTownPaper> papers = new();
    internal List<PaperDeed> deeds = new();
    /// <summary>By a faction's number, the quadrum its goodwill last moved for a paper.</summary>
    internal Dictionary<int, int> moved = new();

    public GameComponent_PhobosTownPapers(Game game) => TownPapers.Clear();

    public static GameComponent_PhobosTownPapers? Current => RememberedPart.Of<GameComponent_PhobosTownPapers>(Verse.Current.Game);

    /// <summary>Raised whenever what a window shows has changed.</summary>
    public int Version { get; private set; }

    internal void Changed() => Version++;

    /// <summary>The issues some part of which has come, the newest first.</summary>
    public List<PhobosTownPaper> Come => papers.Where(static each => each.come > 0).OrderByDescending(static each => each.cameDay).ThenByDescending(static each => each.day)
        .ThenBy(static each => each.townName, StringComparer.CurrentCulture).ToList();

    public bool Any => papers.Exists(static each => each.come > 0);

    public int NotLookedAt => papers.Count(static each => each.come > 0 && !each.looked);

    internal PhobosTownPaper? Find(int town, int number) => papers.Find(each => each.town == town && each.number == number);

    internal void Add(PhobosTownPaper paper)
    {
        papers.Add(paper);
        // A copy nobody of ours has seen goes with its trader: the archive is for what came.
        papers.RemoveAll(static each => each.come == 0 && each.Old);
        PhobosTownPaperRulesDef rules = PhobosTownPaperRulesDef.Current;
        foreach (int i in TownPaperRule.Dropped(papers.ConvertAll(static each => each.town), rules.keepATown, rules.keepInAll).OrderByDescending(static i => i)) papers.RemoveAt(i);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref papers, "PhobosTownPapers", LookMode.Deep);
        Scribe_Collections.Look(ref deeds, "PhobosTownPaperDeeds", LookMode.Deep);
        Scribe_Collections.Look(ref moved, "PhobosTownPaperMoved", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        papers ??= new List<PhobosTownPaper>();
        deeds ??= new List<PaperDeed>();
        moved ??= new Dictionary<int, int>();
        papers.RemoveAll(static each => each == null);
        deeds.RemoveAll(static each => each == null);
        Changed();
    }
}

/// <summary>
/// The towns' own newspapers (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ31; the owner's five cards of 30 Dec 2026): which towns print, their newest issue, and what comes of one
/// reaching the colony. What a page says is <see cref="TownPaperWriter"/>'s.
/// <list type="bullet">
/// <item><b>Who prints</b>: every large town and city of a faction with industry, and each such faction's main town whatever its size.</item>
/// <item><b>An issue is made only when it first comes near the colony</b>: read out on the air to somebody listening, sent by a town that takes the colony's paper, or in a trader's or a raider's bag. It
/// tells of the world as it is on that day and is of that day; the town's next is out within five. So a paper nobody would ever read costs nothing.</item>
/// <item><b>What comes of it</b>: a colonist it names for something good is proud, the colony learns how the town fares, and those who read it think a point better or worse of the colony, once a
/// quadrum for each faction.</item>
/// </list>
/// <para>It alerts nobody: a paper goes to the archive and waits. Cost: nothing each tick. An issue is one look at the town's own notices, a few milliseconds at most [A], at most a few a day.</para>
/// </summary>
public static class TownPapers
{
    static GameComponent_PhobosTownPapers? Store => GameComponent_PhobosTownPapers.Current;

    static PhobosTownPaperRulesDef Rules => PhobosTownPaperRulesDef.Current;

    /// <summary>How many front pages each home took down, on which day of the game. Not saved: at worst a load gives an evening a few more.</summary>
    static readonly Dictionary<int, (int Day, int Count)> tonight = new();

    internal static void Clear()
    {
        tonight.Clear();
        TownPaperWriter.Clear();
    }

    /// <summary>Whether a town prints a paper of its own (the owner's card: "Large towns and cities").</summary>
    public static bool Prints(Settlement? town) =>
        town is { Destroyed: false, Faction: { IsPlayer: false, Hidden: false, temporary: false, defeated: false } faction } && faction.def.humanlikeFaction && faction.def.techLevel >= TechLevel.Industrial
        && WorldPlaces.OnSurface(town.Tile) && (GazetteTowns.SizeOf(town) >= (int)TownSize.LargeTown || SettlementRadios.IsMain(town));

    /// <summary>Every town that prints, in the world's own order.</summary>
    public static IEnumerable<Settlement> Printing => Find.WorldObjects.Settlements.Where(Prints);

    /// <summary>The issue a town has out today: the one made already, or made now. Null for a town that prints none.</summary>
    internal static PhobosTownPaper? NewestOf(Settlement town)
    {
        if (Store is not { } store || !Prints(town)) return null;
        int number = TownPaperRule.Number(TownKinds.SeedOf(town), Gazette.Today);
        if (store.Find(town.ID, number) is { } made) return made;
        PhobosTownPaper paper = TownPaperWriter.Write(town, number);
        store.Add(paper);
        if (Seen.Wants("radio.town-paper-written", null))
            Seen.Note("radio.town-paper-written", null, paper.paper + " #" + number + ", " + town.LabelCap, null, new[]
            {
                new KeyValuePair<string, double>("stories", paper.stories.Count), new KeyValuePair<string, double>("room", TownPaperRule.Room(GazetteTowns.SizeOf(town)) + 1),
            });
        return paper;
    }

    /// <summary>The newest issue of one of the towns that print, which one by a number; null where none does.</summary>
    internal static PhobosTownPaper? Some(int number) => Printing.ToList() is { Count: > 0 } towns ? NewestOf(towns[(int)((uint)number % towns.Count)]) : null;

    // ---- It comes ----

    /// <summary>
    /// A paper, or its front page, has come to the colony. What is new in it is read once, whatever ways the rest comes by later. Told by nobody; it waits in the archive.
    /// </summary>
    internal static void Came(PhobosTownPaper copy, bool whole, PaperWay way)
    {
        if (Store is not { } store) return;
        // A copy carries its issue; the archive's own is the one that counts.
        PhobosTownPaper? kept = store.Find(copy.town, copy.number);
        if (kept == null) store.Add(kept = copy);
        int now = whole ? 2 : 1;
        if (kept.come >= now) return;
        List<PaperStory> news = kept.come == 0 ? whole ? kept.stories.ToList() : kept.stories.Take(1).ToList() : kept.stories.Skip(1).ToList();
        (kept.come, kept.way, kept.cameDay, kept.looked) = (now, way, Gazette.Today, false);
        if (whole && Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == kept.town) is { } printed) LivingEconomy.SeenAt(printed, kept.day * GenDate.TicksPerDay);
        foreach (Pawn named in news.Select(static each => Gazette.PawnOf(each.Key)).OfType<Pawn>().Distinct())
        {
            Gazette.GivePride(named);
            if (Seen.Wants("radio.town-paper-pride", named)) Seen.Note("radio.town-paper-pride", named, kept.paper + " #" + kept.number);
        }
        Think(store, kept, TownPaperRule.Together(news.Select(static each => each.Opinion)));
        store.Changed();
        if (Seen.Wants("radio.town-paper-came", null, way.ToString()))
            Seen.Note("radio.town-paper-came", null, kept.paper + " #" + kept.number, way.ToString(),
                new[] { new KeyValuePair<string, double>("stories", kept.stories.Count), new KeyValuePair<string, double>("whole", whole ? 1 : 0), new KeyValuePair<string, double>("enemys", kept.Hostile ? 1 : 0) });
    }

    /// <summary>Those who read it think a point better or worse of the colony: its own faction, and any other with a town near that is not its enemy.</summary>
    static void Think(GameComponent_PhobosTownPapers store, PhobosTownPaper paper, PaperOpinion opinion)
    {
        if (opinion == PaperOpinion.None || Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == paper.town) is not { Faction: { } theirs } printed) return;
        int quadrum = Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;
        var readers = new HashSet<Faction> { theirs };
        foreach (Settlement near in Find.WorldObjects.Settlements)
            if (near.Faction is { IsPlayer: false } faction && !readers.Contains(faction) && !faction.HostileTo(theirs) && WorldPlaces.TilesApart(near.Tile, printed.Tile) <= Rules.readTiles) readers.Add(faction);
        var who = new List<string>();
        foreach (Faction faction in readers)
        {
            if (!faction.HasGoodwill || faction.Hidden) continue;
            int change = TownPaperRule.Goodwill(opinion, faction.PlayerGoodwill, quadrum, store.moved.TryGetValue(faction.loadID, out int last) ? last : null);
            if (change == 0 || !faction.CanChangeGoodwillFor(Faction.OfPlayer, change) || !faction.TryAffectGoodwillWith(Faction.OfPlayer, change, canSendMessage: false, canSendHostilityLetter: false)) continue;
            store.moved[faction.loadID] = quadrum;
            who.Add(faction.Name);
        }
        if (who.Count == 0) return;
        paper.thinks = (opinion == PaperOpinion.Better ? "PhobosPaper_ThinksBetter" : "PhobosPaper_ThinksWorse").Translate(who.ToCommaList(true).Named("FACTIONS")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosPaper_LogThinks".Translate(paper.paper.Named("PAPER"), paper.townName.Named("TOWN"), paper.thinks.Named("THINKS")).Resolve());
        if (Seen.Wants("radio.town-paper-goodwill", null, opinion.ToString()))
            Seen.Note("radio.town-paper-goodwill", null, paper.paper + ": " + string.Join(", ", who), opinion.ToString(), new[] { new KeyValuePair<string, double>("factions", who.Count) });
    }

    // ---- The ways it comes ----

    /// <summary>A town that takes the colony's paper has had the newest issue, and sends its own back for nothing (the owner's card: "Swapped for your gazette").</summary>
    internal static void Swap(Settlement town)
    {
        if (NewestOf(town) is { } paper) Came(paper, whole: true, PaperWay.Swapped);
    }

    /// <summary>A town's front page was read out, and somebody at this home listened and made it out. No more than a few an evening are taken down; one that has come already is no news.</summary>
    internal static void Heard(Settlement town, MapParent home)
    {
        if (Store is not { } store || !Prints(town)) return;
        int today = Gazette.Today, had = tonight.TryGetValue(home.ID, out (int Day, int Count) kept) && kept.Day == today ? kept.Count : 0;
        if (store.Find(town.ID, TownPaperRule.Number(TownKinds.SeedOf(town), today)) is { come: > 0 } || had >= Rules.heardAnEvening || NewestOf(town) is not { } paper) return;
        tonight[home.ID] = (today, had + 1);
        Came(paper, whole: false, PaperWay.Air);
    }

    /// <summary>What a trader from around here has in the bag: the nearest printing towns' papers, and the nearest one's that is hostile to the colony. Never an enemy's of the trader's own.</summary>
    internal static List<PhobosTownPaper> InTheBag(PlanetTile at, Faction? trader)
    {
        List<Settlement> near = Printing.Where(town => trader == null || town.Faction == trader || !town.Faction.HostileTo(trader)).Select(town => (Town: town, Tiles: WorldPlaces.TilesApart(at, town.Tile)))
            .Where(each => each.Tiles <= Rules.hearsTiles).OrderBy(static each => each.Tiles).ThenBy(static each => each.Town.ID).Select(static each => each.Town).ToList();
        List<Settlement> carried = near.Take(Rules.traderPapers).ToList();
        if (near.Find(static town => town.Faction.HostileTo(Faction.OfPlayer)) is { } enemy && !carried.Contains(enemy)) carried.Add(enemy);
        return carried.Select(NewestOf).OfType<PhobosTownPaper>().ToList();
    }

    /// <summary>Whoever carries a raid's radio has their town's newest paper on them, or their side's main town's where theirs prints none (the owner's card: "Carried by raiders").</summary>
    internal static void Carry(Pawn pawn, Settlement town)
    {
        if (pawn.inventory == null || Verse.Current.ProgramState != ProgramState.Playing) return;
        Settlement? prints = Prints(town) ? town : Find.WorldObjects.Settlements.FirstOrDefault(other => other.Faction == town.Faction && SettlementRadios.IsMain(other) && Prints(other));
        if (prints == null || NewestOf(prints) is not { } paper) return;
        TownPaperCopy copy = TownPaperCopy.Make(paper);
        if (!pawn.inventory.innerContainer.TryAdd(copy)) copy.Destroy();
        else if (Seen.Wants("radio.town-paper-carried", pawn)) Seen.Note("radio.town-paper-carried", pawn, paper.paper + " #" + paper.number + ", " + town.Faction.Name);
    }

    // ---- What the colony did ----

    static void Note(PaperDeed deed)
    {
        if (Store is not { } store || Verse.Current.ProgramState != ProgramState.Playing) return;
        int today = Gazette.Today;
        deed.day = today;
        store.deeds.RemoveAll(old => old.day < today - Rules.deedDays);
        // Two groups of one raid beaten the same day are one story.
        if (deed.kind == PaperDeedKind.RaidBeaten && store.deeds.Find(other => other.kind == deed.kind && other.day == today && other.faction == deed.faction && other.tile == deed.tile) is { } same)
            same.count += deed.count;
        else store.deeds.Add(deed);
        if (Seen.Wants("radio.town-paper-deed", null, deed.kind.ToString()))
            Seen.Note("radio.town-paper-deed", null, deed.factionName + ", " + deed.place, deed.kind.ToString(), new[] { new KeyValuePair<string, double>("count", deed.count) });
    }

    /// <summary>The deeds still worth printing, the newest first.</summary>
    internal static List<PaperDeed> Deeds => Store?.deeds.Where(static deed => deed.day >= Gazette.Today - Rules.deedDays).OrderByDescending(static deed => deed.day).ToList() ?? new List<PaperDeed>();

    /// <summary>A group that came to attack a home was beaten off. It is asked while the game is ending the group, so what it lost can still be read there.</summary>
    internal static void Repelled(Faction raiders, Map map) => Note(new PaperDeed
    {
        kind = PaperDeedKind.RaidBeaten, tile = map.Tile, faction = raiders.loadID, factionName = raiders.Name, place = map.Parent?.LabelCap ?? "",
        count = map.lordManager.lords.Where(group => group.faction == raiders && group.ownedPawns.Count == 0).Sum(static group => group.numPawnsLostViolently),
    });

    /// <summary>A missile of the colony's struck a town that can tell whose it was. Nobody prints what nobody knows.</summary>
    internal static void Struck(Settlement town, Phobos.Framework.Launch.WorldObject_PhobosMissile missile, int people)
    {
        if (missile.Faction is not { IsPlayer: true } || town.Faction is not { } theirs || Phobos.Framework.Launch.StrikeBlame.Of(missile, theirs) == LaidTo.Nobody) return;
        Note(new PaperDeed { kind = PaperDeedKind.Struck, tile = town.Tile, faction = theirs.loadID, factionName = theirs.Name, town = town.ID, place = town.LabelCap, count = people });
    }

    /// <summary>Something good happened in a town that the colony did, where its Def has a line for the paper.</summary>
    internal static void Helped(Settlement town, PhobosTownEventDef happened)
    {
        if (happened.paperLine.NullOrEmpty() || town.Faction is not { } theirs) return;
        Note(new PaperDeed { kind = PaperDeedKind.Helped, tile = town.Tile, faction = theirs.loadID, factionName = theirs.Name, town = town.ID, place = town.LabelCap, def = happened.defName });
    }
}

/// <summary>Hears of what the colony did, once at start-up.</summary>
[StaticConstructorOnStartup]
public static class TownPaperStartup
{
    static TownPaperStartup()
    {
        ColonyHarms.Repelled += TownPapers.Repelled;
        Phobos.Framework.Launch.MissileStrikes.StruckTown += TownPapers.Struck;
    }
}

/// <summary>
/// The towns' papers in a trader's stock (Radio 0.617.0, GZ31): one copy each of the newest issues from around where the trader is (<see cref="TownPapers.InTheBag"/>). No dice: which they are follows
/// from the map. A trader far from any town that prints has none.
/// </summary>
public class StockGenerator_PhobosTownPapers : StockGenerator
{
    public override IEnumerable<Thing> GenerateThings(PlanetTile forTile, Faction? faction = null)
    {
        if (!WorldPlaces.OnSurface(forTile) || GameComponent_PhobosTownPapers.Current == null) yield break;
        foreach (PhobosTownPaper paper in TownPapers.InTheBag(forTile, faction)) yield return TownPaperCopy.Make(paper);
    }

    public override bool HandlesThingDef(ThingDef thingDef) => thingDef == TownPaperDefOf.PhobosRadio_TownPaper;
}

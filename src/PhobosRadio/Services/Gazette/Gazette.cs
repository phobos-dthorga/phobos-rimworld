using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The colony's paper, as kept (Radio 0.405.0; docs/development/colony-gazette.md, GZ1, GZ4, GZ6, GZ8): the facts noted since the last issue, each heard
/// town's sums as the last issue read them, the colony's people as they were, the issues kept, the paper's name, and who has read which issue.
/// <b>Every story happened</b>: nothing here is rolled.
/// <para>Cost: nothing per tick. Once a game day, the notes older than <see cref="GazetteRule.MostDaysBack"/> days are let go. An event the economy or a
/// life already tells adds one short line. Writing an issue, once in five days or more: one pass over the notes, the game's tales of the period, the
/// colony's people and the heard towns. Saved: the notes (a few, cleared at each issue), one line a heard town, one line an issue kept (about 0.75 KB for
/// a full one, measured in the rule's tests), and the last ten issues' readers.</para>
/// </summary>
public sealed class GameComponent_PhobosGazette : GameComponent
{
    /// <summary>How many issues' readers are kept: enough for "news is news once" on any copy still fresh [A].</summary>
    const int ReadersKept = 10;

    internal List<GazetteStory> notes = new();
    internal List<GazetteIssue> issues = new();
    internal Dictionary<string, GazetteTotals> totals = new();
    /// <summary>The colony's people at the last issue: their ids and names, for arrivals and departures.</summary>
    internal Dictionary<int, string> people = new();
    internal Dictionary<int, HashSet<int>> readers = new();
    internal HashSet<int> prideGiven = new();
    /// <summary>What each town knows of the paper (GZ9 to GZ11, Radio 0.407.0), by its ID.</summary>
    internal Dictionary<int, GazetteReader> towns = new();
    /// <summary>The player's settings for the goods the paper may ask for (GZ11), by the need's defName; a good not here is asked for when short.</summary>
    internal Dictionary<string, int> needModes = new();
    internal string name = "";
    /// <summary>Whether the player has been asked to name the paper (GZ4): once, at the first issue.</summary>
    internal bool nameAsked;
    /// <summary>The day the last issue covered up to (exclusive); -1 before the paper began.</summary>
    internal int lastTo = -1;
    /// <summary>The number the last issue had, kept when the archive lets it go.</summary>
    internal int lastNumber;

    List<string>? noteLines, issueLines, totalLines, peopleLines, readerLines;
    List<int>? prideLines;
    List<string>? townLines, needLines;

    /// <summary>The game this component belongs to, so <see cref="Current"/> knows a kept one is still the playing game's.</summary>
    readonly Game owner;
    static GameComponent_PhobosGazette? kept;

    public GameComponent_PhobosGazette(Game game)
    {
        owner = game;
        kept = this;
    }

    /// <summary>
    /// The playing game's paper. Kept, not looked up each time: the stockpile and fuel filters ask it for every copy a hauler considers, and the
    /// game's own lookup walks every mod's components.
    /// </summary>
    public static GameComponent_PhobosGazette? Current
    {
        get
        {
            var game = Verse.Current.Game;
            if (game == null) return null;
            if (kept?.owner != game) kept = game.GetComponent<GameComponent_PhobosGazette>();
            return kept;
        }
    }

    /// <summary>Raised whenever what a window shows has changed.</summary>
    public int Version { get; private set; }

    internal void Changed() => Version++;

    public IReadOnlyList<GazetteIssue> Issues => issues;

    public GazetteIssue? Newest => issues.Count > 0 ? issues[issues.Count - 1] : null;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != 0) return;
        int today = Gazette.Today;
        if (lastTo < 0)
        {
            // The paper begins now: its first issue is due in five days, and the colony's people are counted as they are.
            lastTo = today;
            people = Gazette.PeopleNow();
            Changed();
        }
        notes.RemoveAll(note => note.Day < today - GazetteRule.MostDaysBack);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            noteLines = notes.Select(static n => n.ToField()).ToList();
            issueLines = issues.Select(static i => i.ToLine()).ToList();
            totalLines = totals.Select(static t => GazetteRule.Clean(t.Key) + ";" + GazetteRule.N(t.Value.RealGrowth) + ";" + GazetteRule.N(t.Value.OrdinaryGrowth) + ";"
                + GazetteRule.N(t.Value.FrostLost)).ToList();
            peopleLines = people.Select(static p => p.Key + ";" + GazetteRule.Clean(p.Value)).ToList();
            readerLines = readers.Select(static r => r.Key + ";" + string.Join(",", r.Value)).ToList();
            prideLines = prideGiven.ToList();
            townLines = towns.Values.Select(static t => t.ToLine()).ToList();
            needLines = needModes.Select(static n => n.Key + ";" + n.Value).ToList();
        }
        Scribe_Collections.Look(ref noteLines, "PhobosGazette_Notes", LookMode.Value);
        Scribe_Collections.Look(ref issueLines, "PhobosGazette_Issues", LookMode.Value);
        Scribe_Collections.Look(ref totalLines, "PhobosGazette_Totals", LookMode.Value);
        Scribe_Collections.Look(ref peopleLines, "PhobosGazette_People", LookMode.Value);
        Scribe_Collections.Look(ref readerLines, "PhobosGazette_Readers", LookMode.Value);
        Scribe_Collections.Look(ref prideLines, "PhobosGazette_Pride", LookMode.Value);
        Scribe_Collections.Look(ref townLines, "PhobosGazette_Towns", LookMode.Value);
        Scribe_Collections.Look(ref needLines, "PhobosGazette_Needs", LookMode.Value);
        Scribe_Values.Look(ref name, "PhobosGazette_Name", "");
        Scribe_Values.Look(ref nameAsked, "PhobosGazette_NameAsked");
        Scribe_Values.Look(ref lastTo, "PhobosGazette_LastTo", -1);
        Scribe_Values.Look(ref lastNumber, "PhobosGazette_LastNumber", 0);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            notes = (noteLines ?? new()).Select(GazetteStory.FromField).OfType<GazetteStory>().ToList();
            issues = (issueLines ?? new()).Select(GazetteIssue.Parse).OfType<GazetteIssue>().ToList();
            totals = new();
            foreach (string line in totalLines ?? new())
                if (line.Split(';') is { Length: 4 } t) totals[t[0]] = new GazetteTotals(GazetteRule.D(t[1]), GazetteRule.D(t[2]), GazetteRule.D(t[3]));
            people = new();
            foreach (string line in peopleLines ?? new())
                if (line.Split(';') is { Length: 2 } p && int.TryParse(p[0], out int id)) people[id] = p[1];
            readers = new();
            foreach (string line in readerLines ?? new())
                if (line.Split(';') is { Length: 2 } r && int.TryParse(r[0], out int issue))
                    readers[issue] = new HashSet<int>(r[1].Split(',').Select(static s => int.TryParse(s, out int id) ? id : -1).Where(static id => id >= 0));
            prideGiven = new HashSet<int>(prideLines ?? new());
            towns = new();
            foreach (string line in townLines ?? new())
                if (GazetteReader.Parse(line) is { } town) towns[town.town] = town;
            needModes = new();
            foreach (string line in needLines ?? new())
                if (line.Split(';') is { Length: 2 } n && int.TryParse(n[1], out int mode)) needModes[n[0]] = mode;
            Changed();
        }
        if (Scribe.mode == LoadSaveMode.Saving || Scribe.mode == LoadSaveMode.PostLoadInit)
            (noteLines, issueLines, totalLines, peopleLines, readerLines, prideLines, townLines, needLines) = (null, null, null, null, null, null, null, null);
    }

    /// <summary>A reader has read an issue through; only the last <see cref="ReadersKept"/> issues are remembered.</summary>
    internal bool MarkRead(int issue, Pawn reader)
    {
        if (!readers.TryGetValue(issue, out HashSet<int>? set)) readers[issue] = set = new HashSet<int>();
        bool first = set.Add(Persons.Of(reader));
        int newest = Newest?.number ?? issue;
        foreach (int old in readers.Keys.Where(k => k <= newest - ReadersKept).ToList()) readers.Remove(old);
        return first;
    }

    internal bool HasRead(int issue, Pawn reader) => readers.TryGetValue(issue, out HashSet<int>? set) && set.Contains(Persons.Of(reader));
}

/// <summary>
/// The colony's paper (Radio 0.405.0; docs/development/colony-gazette.md, slice 3): facts noted as they happen, and an issue written from them at the
/// typewriter desk. What the page says is <see cref="GazetteWords"/>'.
/// </summary>
public static class Gazette
{
    static GameComponent_PhobosGazette? Store => GameComponent_PhobosGazette.Current;

    /// <summary>The day of the game, counted from the colony's start, as the paper dates its facts.</summary>
    public static int Today => GenDate.DaysPassed;

    /// <summary>A day of the game from an absolute tick (a tale's date).</summary>
    static int DayOf(int ticksAbs) => (ticksAbs - Find.TickManager.gameStartAbsTick) / GenDate.TicksPerDay;

    /// <summary>Whether an issue is due: five days or more since the last.</summary>
    public static bool Due => Store is { lastTo: >= 0 } store && Today >= store.lastTo + GazetteRule.IssueDays;

    /// <summary>The days until the next issue is due; 0 when it is.</summary>
    public static int DaysToNext => Store is { lastTo: >= 0 } store ? Math.Max(0, store.lastTo + GazetteRule.IssueDays - Today) : GazetteRule.IssueDays;

    /// <summary>The paper's name: the player's, or "The <colony> Gazette" until they give one (GZ4).</summary>
    public static string Name => Store is { name.Length: > 0 } store ? store.name : DefaultName;

    public static string DefaultName => "PhobosGazette_DefaultName".Translate((Faction.OfPlayer?.Name ?? "?").Named("COLONY")).Resolve();

    public static bool Named => Store is { name.Length: > 0 };

    public static void Rename(string name)
    {
        if (Store is not { } store) return;
        store.name = string.IsNullOrWhiteSpace(name) || name == DefaultName ? "" : name.Trim();
        store.Changed();
    }

    public static int NewestNumber => Store?.lastNumber ?? 0;

    /// <summary>The newest issue written, as the printers print it (GZ19, GZ20), or null before the first.</summary>
    public static GazetteIssue? Newest => Store?.Newest;

    /// <summary>True once, at the first issue typed: the player is then asked to name the paper (GZ4), with "The <colony> Gazette" filled in.</summary>
    public static bool AskName()
    {
        if (Store is not { nameAsked: false } store) return false;
        store.nameAsked = true;
        return true;
    }

    // ---- Facts noted as they happen ----

    static void Note(GazetteStory story)
    {
        if (Store is not { } store || Verse.Current.ProgramState != ProgramState.Playing) return;
        store.notes.Add(story);
        if (Seen.Wants("radio.gazette-noted", null, story.Kind.ToString())) Seen.Note("radio.gazette-noted", null, story.Subject, story.Kind.ToString());
    }

    /// <summary>
    /// Something that happened at a town (the living economy's events). A town the colony has heard from is named; one it has not is "a town" and its way
    /// from home (AL5), and only what would reach a stranger is noted of it: its fall, a strike or a new owner, never its trade or its harvest.
    /// </summary>
    internal static void Town(Settlement town, GazetteKind kind, int lives = 0, double silver = 0, double figure = 0)
    {
        if (Store == null) return;
        bool heard = LivingEconomy.Known(town);
        if (!heard && GazetteRule.Tier(kind) != 0) return;
        Note(new GazetteStory(kind, Today, town.LabelCap, LivingEconomy.KeyOf(town), heard, lives, silver, figure, Way(town.Tile)));
    }

    /// <summary>
    /// A town's hall (IN46; Radio 0.543.0), for a town the colony has heard from: <paramref name="sentence"/> is the whole story with its reason, and
    /// <paramref name="silver"/> the worth of the goods it is about.
    /// </summary>
    internal static void Hall(Settlement town, GazetteKind kind, string sentence, double silver)
    {
        Map? home = Find.Maps.FirstOrDefault(static m => m.IsPlayerHome);
        double away = home == null ? 0.0 : Phobos.Framework.WorldMap.WorldPlaces.TilesApart(home.Tile, town.Tile);
        Note(new GazetteStory(kind, Today, town.LabelCap, LivingEconomy.KeyOf(town), true, 0, silver, away, sentence));
    }

    /// <summary>Traders talk about what the colony buys for a great work of its own (Radio 0.567.0; YD29): the whole sentence, and the worth of what was bought.</summary>
    internal static void Work(string work, string sentence, double silver) => Note(new GazetteStory(GazetteKind.WorkTalk, Today, work, "", true, 0, silver, 0, sentence));

    /// <summary>Another side held a boat of the colony's, or gave her back (Radio 0.589.0): the whole sentence.</summary>
    internal static void Boat(string boat, string sentence) => Note(new GazetteStory(GazetteKind.BoatHeld, Today, boat, "", true, 0, 0, 0, sentence));

    /// <summary>A missile boat of the colony's called at another side's port, or was refused there (Radio 0.592.0): the whole sentence.</summary>
    internal static void Port(string boat, string sentence) => Note(new GazetteStory(GazetteKind.PortCall, Today, boat, "", true, 0, 0, 0, sentence));

    /// <summary>Another side's yard took the colony's order for a boat, or handed one over (Radio 0.607.0; SO20): the whole sentence, and her price.</summary>
    internal static void Sold(string boat, string sentence, double silver) => Note(new GazetteStory(GazetteKind.BoatSold, Today, boat, "", true, 0, silver, 0, sentence));

    /// <summary>One of the colony's aircraft called Mayday and came down (Radio 0.594.0): the whole sentence.</summary>
    internal static void Mayday(string aircraft, string sentence) => Note(new GazetteStory(GazetteKind.Mayday, Today, aircraft, "", true, 0, 0, 0, sentence));

    /// <summary>A pit of the colony's burns (Radio 0.620.0): the whole sentence.</summary>
    internal static void Pit(string pit, string sentence) => Note(new GazetteStory(GazetteKind.PitFire, Today, pit, "", true, 0, 0, 0, sentence));

    /// <summary>Another side learnt that the colony used the bodies of the dead (Radio 0.628.0): the whole sentence.</summary>
    internal static void TheDead(string who, string sentence) => Note(new GazetteStory(GazetteKind.DeadUsed, Today, who, "", true, 0, 0, 0, sentence));

    /// <summary>A town that has gone, from its tile: it has no name to give any more unless the colony had heard it.</summary>
    internal static void Gone(string name, PlanetTile tile, bool heard) =>
        Note(new GazetteStory(GazetteKind.TownFallen, Today, name, "", heard, 0, 0, 0, Way(tile)));

    /// <summary>
    /// A World War's news (WW11): its prelude, its start, its peace or ceasefire, or a prelude that came to nothing. The stage is one of
    /// <see cref="WarStage"/>; <paramref name="who"/> and <paramref name="what"/> are its two sides (or the winner and the loser).
    /// </summary>
    internal static void War(string stage, string who, string what) => Note(new GazetteStory(GazetteKind.War, Today, who, stage, true, 0, 0, 0, what));

    /// <summary>The way from the colony's first home to a tile, as a number of the game's eight ways, kept so the page can say "to the north".</summary>
    static string Way(PlanetTile tile)
    {
        Map? home = Find.Maps.FirstOrDefault(static m => m.IsPlayerHome);
        return home == null || !tile.Valid ? "" : ((int)Find.WorldGrid.GetDirection8WayFromTo(home.Tile, tile)).ToString();
    }

    /// <summary>A life (LifeNews: a birth, a wedding, a death), noted as it happens.</summary>
    internal static void Life(LifeEvent life, Pawn one, Pawn? other)
    {
        if (Store == null || one.RaceProps?.Humanlike != true || one.Faction is not { IsPlayer: true }) return;
        switch (life)
        {
            case LifeEvent.Death:
                Note(new GazetteStory(GazetteKind.Death, Today, one.LabelShortCap, Key(one), true, 1, 0, 0));
                break;
            case LifeEvent.Birth when other != null:
                Note(new GazetteStory(GazetteKind.Birth, Today, other.LabelShortCap, Key(other), true, 1, 0, 0, one.LabelShortCap));
                break;
            case LifeEvent.Wedding when other != null:
                Note(new GazetteStory(GazetteKind.Wedding, Today, one.LabelShortCap, Key(one), true, 0, 0, 0, other.LabelShortCap));
                break;
        }
    }

    /// <summary>The death of one of the colony's of whom no body is left, known by number and name (Radio 0.636.0).</summary>
    internal static void Died(int person, string name)
    {
        if (Store != null) Note(new GazetteStory(GazetteKind.Death, Today, name, "p" + person, true, 1, 0, 0));
    }

    /// <summary>The key a colonist is printed under, so the page can find them again.</summary>
    public static string Key(Pawn pawn) => "p" + Persons.Of(pawn);

    // ---- Writing an issue ----

    /// <summary>The colony's people now: free colonists of the player's, wherever they are, by id and name. Each is counted by the body they live in, for whoever's body is
    /// borrowed for a while has not left; an old shell is nobody, and nor is an empty body somebody is awake in for a while.</summary>
    internal static Dictionary<int, string> PeopleNow() => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.Where(static p => p.RaceProps.Humanlike && !Persons.LeftBehind(p)
            && (Persons.Of(p) == Persons.SettledOf(p) || Store?.people.ContainsKey(Persons.SettledOf(p)) == true))
        .ToDictionary(Persons.SettledOf, static p => Persons.Of(p) != Persons.SettledOf(p) && Store?.people.TryGetValue(Persons.SettledOf(p), out string? name) == true ? name! : p.LabelShortCap);

    /// <summary>
    /// The issue due, written by <paramref name="editor"/>: the period's facts gathered and ranked by the rule (GZ1, GZ3), as many as their Intellectual
    /// skill fits (GZ2), kept in the archive for as many years as the almanac (GZ6). Null when there is no paper yet.
    /// </summary>
    public static GazetteIssue? Write(Pawn editor)
    {
        if (Store is not { lastTo: >= 0 } store) return null;
        int to = Today, from = Math.Max(store.lastTo, to - GazetteRule.MostDaysBack);
        var facts = new List<GazetteStory>(store.notes);
        Tales(from, to, facts);
        People(store, to, facts);
        Harvests(store, to, facts);
        int skill = editor.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0;
        GazetteIssue issue = GazetteRule.Write(store.lastNumber + 1, from, to, GazetteRule.FewHalls(facts, from, to), skill, editor.LabelShortCap);
        int halls = issue.stories.Count(static s => s.Kind is GazetteKind.HallOpened or GazetteKind.HallGrew or GazetteKind.HallClosed or GazetteKind.HallShort);
        if (halls > 0 && Seen.Wants("radio.gazette-halls", null))
            Seen.Note("radio.gazette-halls", null, "issue " + issue.number, null, new[] { new KeyValuePair<string, double>("halls", halls) });
        GazetteTowns.Fill(issue);
        TownBoards.Print(issue, editor.MapHeld);
        GazetteRule.Keep(store.issues, issue, RadioMod.Settings.almanacYears, GenDate.DaysPerYear);
        store.lastNumber = issue.number;
        store.lastTo = to;
        store.notes.RemoveAll(note => note.Day < to);
        store.Changed();
        if (Seen.Wants("radio.gazette-written", editor))
            Seen.Note("radio.gazette-written", editor, Name + " #" + issue.number, null, new[]
            {
                new KeyValuePair<string, double>("stories", issue.stories.Count), new KeyValuePair<string, double>("skill", skill),
                new KeyValuePair<string, double>("days", to - from),
            });
        return issue;
    }

    /// <summary>The game's own tales of the period whose Def says which story they are (<see cref="GazetteTaleExtension"/>): raids, threats killed, deeds, the sky.</summary>
    static void Tales(int from, int to, List<GazetteStory> facts)
    {
        foreach (Tale tale in Find.TaleManager.AllTalesListForReading)
        {
            if (tale.def.GetModExtension<GazetteTaleExtension>() is not { } said) continue;
            int day = DayOf(tale.date);
            if (day < from || day >= to) continue;
            Pawn? pawn = tale.DominantPawn;
            string detail = tale switch
            {
                Tale_SinglePawnAndDef single => single.defData?.def?.label ?? "",
                Tale_DoublePawnAndDef twice => twice.defData?.def?.label ?? "",
                _ => "",
            };
            switch (said.kind)
            {
                case GazetteKind.Raid:
                    // The raid's own pawn is a raider: the story is about the people who came.
                    if (pawn?.Faction is { IsPlayer: false } raiders) facts.Add(new GazetteStory(GazetteKind.Raid, day, raiders.Name, "f" + raiders.loadID, true, 0, 0, 0));
                    break;
                case GazetteKind.Sky:
                    facts.Add(new GazetteStory(GazetteKind.Sky, day, tale.def.LabelCap, "", true, 0, 0, 0));
                    break;
                default:
                    if (pawn is { Faction.IsPlayer: true } && pawn.RaceProps.Humanlike)
                        facts.Add(new GazetteStory(said.kind, day, pawn.LabelShortCap, Key(pawn), true, 0, 0, 0, detail.Length > 0 ? detail : tale.def.label));
                    break;
            }
        }
    }

    /// <summary>The colony's people come and gone since the last issue: those new and not born here arrived, and those gone and not dead left.</summary>
    static void People(GameComponent_PhobosGazette store, int to, List<GazetteStory> facts)
    {
        Dictionary<int, string> now = PeopleNow();
        var told = new HashSet<string>(facts.Where(static f => f.Kind is GazetteKind.Birth or GazetteKind.Death).Select(static f => f.Key));
        // Whoever has no body and is kept has not left: they are counted among the colony's until they wake, or are gone.
        foreach (KeyValuePair<int, string> one in store.people)
            if (!now.ContainsKey(one.Key) && Persons.Kept(one.Key)) now[one.Key] = one.Value;
        int day = Math.Max(0, to - 1);
        if (store.people.Count > 0 || store.lastNumber > 0)
        {
            foreach (KeyValuePair<int, string> one in now)
                if (!store.people.ContainsKey(one.Key) && !told.Contains("p" + one.Key)) facts.Add(new GazetteStory(GazetteKind.Arrival, day, one.Value, "p" + one.Key, true, 1, 0, 0));
            foreach (KeyValuePair<int, string> one in store.people)
                if (!now.ContainsKey(one.Key) && !told.Contains("p" + one.Key)) facts.Add(new GazetteStory(GazetteKind.Departure, day, one.Value, "p" + one.Key, true, 1, 0, 0));
        }
        store.people = now;
    }

    /// <summary>The heard towns' harvests and frost since the last issue, by the difference in their sums (the owner's card of 12 Dec 2026).</summary>
    static void Harvests(GameComponent_PhobosGazette store, int to, List<GazetteStory> facts)
    {
        if (!RadioMod.Settings.livingEconomy) return;
        int day = Math.Max(0, to - 1);
        var seen = new HashSet<string>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!LivingEconomy.Counts(town) || !LivingEconomy.Known(town) || LivingEconomy.Of(town) is not { } place) continue;
            string key = LivingEconomy.KeyOf(town);
            seen.Add(key);
            var now = new GazetteTotals(place.now.realGrowth, place.now.ordinaryGrowth, place.now.frostLost);
            if (store.totals.TryGetValue(key, out GazetteTotals was))
                facts.AddRange(GazetteRule.Harvest(GazetteRule.Since(was, now), day, town.LabelCap, key, true));
            store.totals[key] = now;
        }
        foreach (string gone in store.totals.Keys.Where(k => !seen.Contains(k)).ToList()) store.totals.Remove(gone);
    }

    // ---- Reading ----

    public static bool HasRead(int issue, Pawn reader) => Store?.HasRead(issue, reader) ?? false;

    public static bool IsOld(int issue) => GazetteRule.IsOld(issue, NewestNumber);

    /// <summary>Whether a copy of this issue belongs in a news rack: one of the newest five (GZ14).</summary>
    public static bool InRack(int issue) => GazetteRule.InRack(issue, NewestNumber);

    // ---- Filing old copies (GZ13) ----

    /// <summary>
    /// Puts the home's old copies, lying about or on shelves, into a newspaper file: the one given, else the first with room, else a new one where most
    /// of them are. Those beside it go in at once, the others when a hauler brings them. The doing is the Framework's, as for the research papers' folders.
    /// </summary>
    public static void FileOld(Map? map, GazetteFile? into)
    {
        if (map == null) return;
        List<GazetteCopy> old = BookHolders.At<GazetteCopy>(map, GazetteDefOf.PhobosRadio_GazetteCopy).Where(copy => copy.Old).OrderBy(copy => copy.Number).ToList();
        if (old.Count == 0)
        {
            Messages.Message("PhobosGazette_NoneOld".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        List<GazetteFile> files = BookHolders.At<GazetteFile>(map, GazetteDefOf.PhobosRadio_GazetteFile).ToList();
        into ??= files.FirstOrDefault(file => file.RoomLeft > 0);
        // A file keeps one copy of each back issue (Radio 0.406.0, once printers made dozens): an issue already in a file, or wanted by one, is not filed
        // again, and one copy is taken off a stack for it; the rest stay for the vat or the stove.
        var filed = new HashSet<int>(files.SelectMany(file => file.Copies.Concat(file.WantedBooks.OfType<GazetteCopy>())).Select(copy => copy.Number));
        var one = new List<GazetteCopy>();
        foreach (GazetteCopy copy in old)
        {
            if (!filed.Add(copy.Number)) continue;
            one.Add(copy.stackCount == 1 ? copy : OneOff(copy, map));
        }
        old = one;
        if (old.Count == 0)
        {
            Messages.Message("PhobosGazette_AllFiled".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        BooksPut put = BookHolders.PutTogether(old, into, static () => (GazetteFile)ThingMaker.MakeThing(GazetteDefOf.PhobosRadio_GazetteFile), FileReachCells);
        if (put.Holder is not GazetteFile file)
        {
            Messages.Message("PhobosGazette_FileNotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        string text = "PhobosGazette_Filed".Translate(put.Now.Named("COUNT"), file.RenamableLabel.Named("FILE")).Resolve();
        if (put.Later > 0) text += " " + "PhobosGazette_FileToBring".Translate(put.Later.Named("COUNT")).Resolve();
        if (put.NoRoom > 0) text += " " + "PhobosGazette_FileNoRoom".Translate(put.NoRoom.Named("COUNT"), file.Holds.Named("ROOM")).Resolve();
        Messages.Message(text, file, put.NoRoom > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, historical: false);
        if (put.Now > 0 && Seen.Wants("radio.gazette-filed", file, "at once"))
            Seen.Note("radio.gazette-filed", file, file.Title, "at once", new[] { new KeyValuePair<string, double>("copies", file.Copies.Count) });
    }

    /// <summary>One copy off a stack, laid beside it (or beside the shelf it stands on), so it can be filed while the rest stay.</summary>
    static GazetteCopy OneOff(GazetteCopy stack, Map map)
    {
        var piece = (GazetteCopy)stack.SplitOff(1);
        GenPlace.TryPlaceThing(piece, stack.PositionHeld, map, ThingPlaceMode.Near);
        return piece;
    }

    /// <summary>How near an old copy must be to go into a file at once, with nobody carrying it [A]: the research papers' reach.</summary>
    static float FileReachCells => RadioRulesDef.Current.paperReachCells;

    /// <summary>Takes every copy out of a file, back to its shelf while there is room and else beside it; the empty file is gone.</summary>
    public static void EmptyFile(GazetteFile file)
    {
        int taken = BookHolders.TakeOut(file, file.Copies.ToList());
        if (taken < 0) Messages.Message("PhobosGazette_FileNotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
        else Messages.Message("PhobosGazette_FileEmptied".Translate(taken.Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>
    /// A reader has read an issue through (GZ7, GZ8). The first reader of an issue brings its front-page pride: the colonist its front page names, if it
    /// is something to be proud of, and a smaller share for their friends. Once an issue; the thought does not stack past the newest.
    /// </summary>
    public static void Read(int number, Pawn reader)
    {
        if (Store is not { } store || !store.MarkRead(number, reader)) return;
        if (Seen.Wants("radio.gazette-read", reader)) Seen.Note("radio.gazette-read", reader, Name + " #" + number);
        Pride(number);
    }

    /// <summary>
    /// The colony has seen an issue, from its first copy read or read on the evening air (GZ8, GZ9): the colonist its front page names gets their pride if
    /// it is something to be proud of, and their friends a smaller share. Once an issue.
    /// </summary>
    public static void Pride(int number)
    {
        if (Store is not { } store || !store.prideGiven.Add(number)) return;
        store.Changed();
        if (store.issues.FirstOrDefault(i => i.number == number)?.Front is not { } front || !GazetteRule.Proud(front.Kind) || PawnOf(front.Key) is not { } named) return;
        GivePride(named);
        if (Seen.Wants("radio.gazette-pride", named)) Seen.Note("radio.gazette-pride", named, Name + " #" + number, front.Kind.ToString());
    }

    /// <summary>A colonist named for something good, in the colony's paper or in another town's (Radio 0.617.0): they are proud, and their friends a little.</summary>
    internal static void GivePride(Pawn named)
    {
        named.needs?.mood?.thoughts?.memories?.TryGainMemory(GazetteDefOf.PhobosRadio_InThePaper);
        foreach (Pawn friend in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            if (friend != named && friend.relations != null && friend.relations.OpinionOf(named) >= Pawn_RelationsTracker.FriendOpinionThreshold)
                friend.needs?.mood?.thoughts?.memories?.TryGainMemory(GazetteDefOf.PhobosRadio_FriendInThePaper, named);
    }

    /// <summary>A living colonist from the key the page prints them under.</summary>
    public static Pawn? PawnOf(string key) => key.Length > 1 && key[0] == 'p' && int.TryParse(key.Substring(1), out int id)
        ? Persons.Among(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists, id) : null;
}

/// <summary>Put on a tale's Def (in XML) to say which story of the colony's paper it is: a raid, a threat killed, a deed, the sky.</summary>
public class GazetteTaleExtension : DefModExtension
{
    public GazetteKind kind = GazetteKind.Deed;
}

/// <summary>The stages of a World War the gazette prints (WW11), kept as a story's key: never shown as they are.</summary>
public static class WarStage
{
    public const string Prelude = "prelude", Began = "began", Peace = "peace", Ceasefire = "ceasefire", Cooled = "cooled";
    /// <summary>Two neighbours' tension past half (WA10, Radio 0.456.0).</summary>
    public const string Tension = "tension";
    /// <summary>A war of ours begun from tension between two factions (WA10, Radio 0.458.0).</summary>
    public const string Declared = "declared";
    /// <summary>A town on a front of a war of ours besieged (WA10, Radio 0.459.0): who is the town, what its besieger.</summary>
    public const string Besieged = "besieged";
    /// <summary>A war of ours between two factions ended by terms (WA6, Radio 0.463.0): who is the side that won, what the other.</summary>
    public const string Settled = "settled";
    /// <summary>A treaty of the colony's signed or kept (DS13, Radio 0.480.0): who is the colony, what its partner.</summary>
    public const string Treaty = "treaty";
    /// <summary>A treaty of the colony's broken or lapsed (DS13): who is the colony, what its partner.</summary>
    public const string TreatyBroken = "treatyBroken";
    /// <summary>A faction's land grown by a tenth or more (territory, TE13; Radio 0.482.0): who is the faction, what the town that did it, or empty.</summary>
    public const string LandGrew = "landGrew";
    /// <summary>A faction's land shrunk by a tenth or more (TE13): who is the faction, what the town it lost, or empty.</summary>
    public const string LandShrank = "landShrank";
}

/// <summary>The newspaper's Defs, filled by the game at start-up. The attribute must sit on this class: on another, the game fills that
/// one instead and leaves these null (Radio 0.458.0 to 0.501.0; tests/test_defof_classes.py).</summary>
[DefOf]
public static class GazetteDefOf
{
    public static ThoughtDef PhobosRadio_InThePaper = null!;
    public static ThoughtDef PhobosRadio_FriendInThePaper = null!;
    public static ThingDef PhobosRadio_GazetteCopy = null!;
    public static ThingDef PhobosRadio_GazetteFile = null!;
    public static SoundDef PhobosRadio_PagesTurned = null!;
    public static ThingDef PhobosRadio_Newsprint = null!;
    public static ThingDef PhobosRadio_PrintingInk = null!;
    public static ThingDef PhobosRadio_Stencil = null!;
    public static ThingDef PhobosRadio_StencilSheet = null!;

    static GazetteDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GazetteDefOf));
}

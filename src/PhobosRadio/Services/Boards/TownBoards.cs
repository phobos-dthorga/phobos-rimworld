using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>
/// One notice on a town's board (Radio 0.590.0, RW29): what kind it is, who put it up, the day of the game it tells of, and what there is to tell. Its words are put together only when somebody reads
/// it, always the same way, so nothing of it is kept.
/// </summary>
public sealed class BoardNotice
{
    public readonly BoardNoticeDef Def;
    public readonly Settlement Poster;
    /// <summary>The day it tells of, as the colony's paper counts days; with <see cref="UpTo"/>, the earliest it can have been.</summary>
    public readonly int Day;
    public readonly bool UpTo;
    public readonly string Topic;
    /// <summary>Another place it tells of, if there is one.</summary>
    public readonly WorldObject? About;
    /// <summary>The same news as the colony's paper noted it, so that the paper does not print it twice.</summary>
    public readonly GazetteStory? Story;
    readonly Dictionary<string, string> say;
    string? words;

    public BoardNotice(BoardNoticeDef def, Settlement poster, int day, bool upTo, string topic, Dictionary<string, string> say, WorldObject? about = null, GazetteStory? story = null) =>
        (Def, Poster, Day, UpTo, Topic, this.say, About, Story) = (def, poster, day, upTo, topic, say, about, story);

    /// <summary>What the worker told, by name: what a list can be looked through by, before any words are made.</summary>
    public IReadOnlyDictionary<string, string> Facts => say;

    public string Words => words ??= TownBoards.Words(this, say);
}

/// <summary>What the boards are read by, once: the towns that have one within reach of a home's mail, what is so of each, and what has happened lately.</summary>
public sealed class BoardReading
{
    readonly TownTruths truths;
    readonly Dictionary<Settlement, List<TownTruth>> known = new();
    readonly HashSet<int> posting;
    List<GazetteStory>? stories;

    /// <summary>The towns whose boards are read.</summary>
    public IReadOnlyList<Settlement> Towns { get; }
    public int Today { get; } = Gazette.Today;
    public int SinceTurn { get; } = TownTruths.SinceTurn;

    /// <summary>With <paramref name="truths"/> of the same moment, what they have already worked out is not worked out again.</summary>
    public BoardReading(IReadOnlyList<Settlement> towns, TownTruths? truths = null)
    {
        this.truths = truths ?? new TownTruths();
        Towns = towns;
        posting = new HashSet<int>(towns.Select(static town => town.ID));
    }

    public IReadOnlyList<TownTruth> TruthsOf(Settlement town)
    {
        if (!known.TryGetValue(town, out List<TownTruth>? found)) known[town] = found = truths.Of(town);
        return found;
    }

    /// <summary>Whether a town has a board of its own here, and so speaks for itself.</summary>
    public bool Posts(Settlement town) => posting.Contains(town.ID);

    /// <summary>What has happened to towns lately, as far back as a notice may hang, the oldest first.</summary>
    public IReadOnlyList<GazetteStory> Stories => stories ??= TownTruths.Told(Today - 2 * TownBoardRule.Hangs).OrderBy(static story => story.Day).ToList();

    /// <summary>The town nearest a place whose board is read here, within so many tiles, and how far it is; null with none.</summary>
    public (Settlement Town, float Tiles)? Nearest(PlanetTile at, double within, Settlement? but = null)
    {
        Settlement? found = null;
        float least = float.PositiveInfinity;
        foreach (Settlement town in Towns)
            if (town != but && WorldPlaces.TilesApart(town.Tile, at) is var tiles && tiles < least && tiles <= within) (found, least) = (town, tiles);
        return found == null ? null : (found, least);
    }
}

/// <summary>Who has a notice of one kind up, and what it tells. This one never has any: a Def names one of its kinds.</summary>
public class BoardNoticeWorker
{
    public BoardNoticeDef Def = null!;

    /// <summary>Every notice of this kind that hangs now. Asked once a game hour while somebody reads the boards, and once an issue of the colony's paper; it may read, never change anything.</summary>
    public virtual IEnumerable<BoardNotice> Notices(BoardReading reading) => Enumerable.Empty<BoardNotice>();
}

/// <summary>
/// The towns' notice boards (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW29): what the world's small voices have to say, worked out from the world as it is whenever somebody
/// looks. <b>Nothing is saved, nothing is drawn for, and nothing ever alerts.</b> A tab of the Mail and data window shows them all, and each issue of the colony's paper prints a pick.
/// <para>Cost: nothing while nobody reads them. A look gathers every notice once a game hour while the tab is open (a few numbers a town, one pass over the world's deals), and puts into words only
/// those on the screen; an issue gathers once and words six at the most.</para>
/// </summary>
public static class TownBoards
{
    /// <summary>Every notice up in these towns, section by section and the newest first in each.</summary>
    public static List<BoardNotice> Read(IReadOnlyList<Settlement> towns, TownTruths? truths = null)
    {
        var found = new List<BoardNotice>();
        if (towns.Count == 0) return found;
        var reading = new BoardReading(towns, truths);
        foreach (BoardNoticeDef def in DefDatabase<BoardNoticeDef>.AllDefsListForReading)
        {
            if (OthersCode.Rests(def)) continue;
            found.AddRange(OthersCode.Ask(def, () => def.Worker.Notices(reading).Where(each => reading.Today - each.Day <= def.keepDays).ToList(), new List<BoardNotice>()));
        }
        return found.OrderBy(static each => each.Def.section!.order).ThenByDescending(static each => each.Day).ThenBy(static each => each.Poster.ID).ToList();
    }

    /// <summary>A notice in words: drawn with its town's number and its day, so it reads the same however often it is opened.</summary>
    internal static string Words(BoardNotice notice, Dictionary<string, string> say) =>
        Said(notice.Def, notice.Def.words!, "r_notice", notice.Poster, notice.Topic, say, TownBoardRule.Seed(notice.Poster.ID, notice.Day, GenText.StableStringHash(notice.Def.defName)));

    /// <summary>What a town says, by a pack of rules (Radio 0.617.0: its board and its paper alike): the facts given, the town, its faction and the season; the same seed always says the same.</summary>
    internal static string Said(Def asks, RulePackDef pack, string root, Settlement town, string topic, IReadOnlyDictionary<string, string> say, int seed)
    {
        GrammarRequest request = default;
        request.Includes.Add(pack);
        foreach (KeyValuePair<string, string> each in say)
        {
            request.Rules.Add(new Rule_String(each.Key, each.Value));
            // A choice of a word or two (a price that is low) can be asked for; a name cannot.
            if (each.Value.Length < 16) request.Constants[each.Key] = each.Value;
        }
        void Fact(string name, string text)
        {
            if (!say.ContainsKey(name)) request.Rules.Add(new Rule_String(name, text));
        }
        Fact("town", town.Label);
        Fact("faction", town.Faction?.Name ?? "?");
        Fact("season", GenLocalDate.Season(town.Tile).Label());
        request.Constants["topic"] = topic;
        Rand.PushState(seed);
        try
        {
            return OthersCode.Ask(asks, () => GrammarResolver.Resolve(root, request, "PhobosRadio town's words").Trim(), "");
        }
        finally
        {
            Rand.PopState();
        }
    }

    /// <summary>How long ago it was, as the board says it: "today", "3 days ago", or "in the last 9 days" where only that is known.</summary>
    public static string AgeText(int days, bool upTo) => (days <= 0 ? "PhobosBoard_Today".Translate() : upTo ? "PhobosBoard_InTheLast".Translate(days.Named("DAYS"))
        : days == 1 ? "PhobosBoard_Yesterday".Translate() : "PhobosBoard_DaysAgo".Translate(days.Named("DAYS"))).Resolve();

    /// <summary>
    /// The colony's paper prints a pick of the boards (RW29, the owner's "Both"): as many as the editor finds room for, of each section the newest, as that home reads them today; what the issue already
    /// tells is left out. The issue keeps the words, so a page never changes once it is printed.
    /// </summary>
    internal static void Print(GazetteIssue issue, Map? home)
    {
        if (home == null) return;
        List<BoardNotice> board = Read(SatelliteMail.Towns(home, small: true)).Where(each => each.Story == null || !issue.stories.Contains(each.Story)).ToList();
        int today = Gazette.Today;
        List<int> picked = TownBoardRule.Pick(board.Select((each, i) => new BoardWeighed(i, each.Def.section!.order, today - each.Day, WorldPlaces.TilesApart(home.Tile, each.Poster.Tile))),
            TownBoardRule.Printed(issue.skill));
        foreach (BoardNotice each in picked.Select(i => board[i]))
            if (each.Words.Length > 0) issue.board.Add(new GazetteNotice(each.Def.section!.defName, LivingEconomy.KeyOf(each.Poster), each.Poster.LabelCap, each.Day, each.UpTo, each.Words));
        if (issue.board.Count > 0 && Seen.Wants("radio.board-printed", null))
            Seen.Note("radio.board-printed", null, "issue " + issue.number, null, new[]
            {
                new KeyValuePair<string, double>("printed", issue.board.Count), new KeyValuePair<string, double>("over", Math.Max(0, issue.board.Count - TownBoardRule.Printed(issue.skill))),
                new KeyValuePair<string, double>("oldest", issue.board.Max(each => today - each.Day)),
            });
    }

    /// <summary>For testing: every notice that hangs now for a home, in words.</summary>
    internal static string All(Map home)
    {
        List<BoardNotice> board = Read(SatelliteMail.Towns(home, small: true));
        int today = Gazette.Today;
        return board.Count + " notices\n" + string.Join("\n", board.Select(each => $"[{each.Def.section!.label}] {each.Def.defName} at {each.Poster.LabelCap}, {AgeText(today - each.Day, each.UpTo)}: {each.Words}"));
    }
}

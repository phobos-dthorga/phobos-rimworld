using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a town's own paper says (Radio 0.617.0; docs/development/colony-gazette.md, GZ27, GZ28 and GZ30): what the town knows is so of itself, its neighbours and the wars, from the same places its
/// notice board reads (<see cref="TownBoards"/>), and what it has heard the colony did. Its slant orders that and leaves some of it out (<see cref="PhobosPaperSlantDef"/>). <b>Nothing is made up</b>: a
/// town may be wrong only by being late. The words are put together once, as the issue is made, and kept.
/// </summary>
internal static class TownPaperWriter
{
    // What a paper prints beside a town's own truths (TownTruths) and the things that befall its neighbours (GazetteKind's names). A Def's lists ask for them: never translated, never changed.
    const string AttackLost = "attacklost", RaidBeaten = "raidbeaten", StruckBy = "struckby", Helped = "helped", Reprint = "reprint", War = "war", Camp = "camp", Word = "word", Small = "small", Quiet = "quiet";

    /// <summary>The war news that is everybody's, wherever it is fought.</summary>
    static readonly string[] WorldStages = { WarStage.Prelude, WarStage.Began, WarStage.Peace, WarStage.Ceasefire, WarStage.Cooled };
    /// <summary>The war news that is only for those it is about.</summary>
    static readonly string[] SidesStages = { WarStage.Tension, WarStage.Declared, WarStage.Settled };

    /// <summary>A story, and what the colony's reader says if it is not there; null where nobody here could know.</summary>
    sealed record Fact(PaperStory Story, string? Missed);

    static (int Tick, TownTruths Truths)? moment;

    /// <summary>What is so of the world's towns at this moment, worked out once for all the issues made in it: a dozen towns swap papers in one evening, and the world's market is one pass for them all.</summary>
    static TownTruths Truths
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (moment is { } had && had.Tick == now) return had.Truths;
            var made = new TownTruths();
            moment = (now, made);
            return made;
        }
    }

    internal static void Clear() => moment = null;

    static PhobosTownPaperRulesDef Rules => PhobosTownPaperRulesDef.Current;

    internal static PhobosTownPaper Write(Settlement town, int number)
    {
        int seed = TownKinds.SeedOf(town), today = Gazette.Today;
        List<Fact> facts = Facts(town, today, out PaperStory? small);
        PhobosPaperSlantDef? slant = PhobosPaperSlantDef.Of(town.Faction);
        PaperPage page = TownPaperRule.Page(facts.Select(static (each, i) => new PaperWeighed(i, each.Story.Topic, each.Story.Day)), Rules.gravest, slant?.leads ?? new List<string>(),
            slant?.leavesOut ?? new List<string>(), TownPaperRule.Room(GazetteTowns.SizeOf(town)));
        List<PaperStory> stories = page.Printed.Select(i => facts[i].Story).ToList();
        if (stories.Count == 0) stories.Add(new PaperStory(Quiet, today, false, "", PaperOpinion.None, Say(town, Quiet, today, None)));
        // The small notice stands last, and takes no story's room.
        if (small != null) stories.Add(small);
        return new PhobosTownPaper
        {
            town = town.ID, seed = seed, faction = town.Faction.loadID, townName = town.LabelCap, factionName = town.Faction.Name, number = number, day = today, stories = stories,
            paper = NameOf(town, seed), note = string.Join(" ", page.LeftOut.Select(i => facts[i].Missed).OfType<string>().Distinct().Take(Rules.notesMost)),
        };
    }

    static readonly Dictionary<string, string> None = new();

    /// <summary>A paper's name, always the same for one town.</summary>
    static string NameOf(Settlement town, int seed) => TownBoards.Said(Rules, Rules.names, "r_name", town, "", None, TownBoardRule.Seed(seed, 0, 23)) is { Length: > 0 } name ? name
        : "PhobosPaper_PlainName".Translate(town.LabelCap.Named("TOWN")).Resolve();

    static string Say(Settlement town, string topic, int day, IReadOnlyDictionary<string, string> say) =>
        TownBoards.Said(Rules, Rules.words, "r_story", town, topic, say, TownBoardRule.Seed(town.ID, day, GenText.StableStringHash(topic)));

    /// <summary>What a reader of ours says of a gap: "Not a word about ...". Null for a topic nothing is said of.</summary>
    static string? Gap(string topic, int count = 0) => ("PhobosPaper_Missing_" + topic).CanTranslate() ? ("PhobosPaper_Missing_" + topic).Translate(count.Named("COUNT")).Resolve() : null;

    static List<Fact> Facts(Settlement town, int today, out PaperStory? small)
    {
        var found = new List<Fact>();
        string own = LivingEconomy.KeyOf(town);
        bool known = LivingEconomy.HeardNow(town);
        List<PaperDeed> deeds = TownPapers.Deeds;
        small = null;
        // What the town knows of the world, as its board has it. Asked of this town alone, so a far one and an enemy's answer too.
        foreach (BoardNotice notice in TownBoards.Read(new[] { town }, Truths))
        {
            if (notice.Def.Worker is BoardSmallNotice)
            {
                small ??= new PaperStory(Small, notice.Day, false, "", PaperOpinion.None, notice.Words);
                continue;
            }
            string topic = notice.Topic.Length == 0 ? Camp : notice.About is Settlement && (notice.Topic is TownTruths.Boom or TownTruths.Hard) ? Word : notice.Topic;
            // Struck by the colony, and they know it: that is the story, told below with whose it was.
            if (topic == TownTruths.Struck && deeds.Exists(deed => deed.kind == PaperDeedKind.Struck && deed.town == town.ID)) continue;
            string words = Rules.says.Contains(topic) ? Say(town, topic, notice.Day, notice.Facts) : notice.Words;
            if (words.Length == 0) continue;
            string key = notice.About switch { Settlement other => LivingEconomy.KeyOf(other), null when notice.Story == null => own, _ => "" };
            int count = notice.Facts.TryGetValue("count", out string? said) && int.TryParse(said, out int n) ? n : 0;
            found.Add(new Fact(new PaperStory(topic, notice.Day, notice.UpTo, key, PaperOpinion.None, words), known && key == own ? Gap(topic, count) : null));
        }
        foreach (GazetteStory story in TownTruths.Told(today - TownBoardRule.Hangs))
            if (story.Kind == GazetteKind.War && today > story.Day && (WorldStages.Contains(story.Key) || SidesStages.Contains(story.Key) && (story.Subject == town.Faction.Name || story.Detail == town.Faction.Name)))
                found.Add(new Fact(new PaperStory(War, story.Day, false, "", PaperOpinion.None, GazetteWords.Line(story).StripTags()), Gap(War)));
        foreach (PaperDeed deed in deeds)
            if (Deed(town, deed, today) is { } told) found.Add(told);
        // Named in it for something good, they are proud; for anything else the paper points at nobody.
        if (GazetteTowns.FrontKnownTo(town) is { } front)
            found.Add(new Fact(new PaperStory(Reprint, front.Day, false, GazetteRule.Proud(front.Kind) || Gazette.PawnOf(front.Key) == null ? front.Key : "", PaperOpinion.None,
                "PhobosPaper_Reprint".Translate(Gazette.Name.Named("PAPER"), GazetteWords.Line(front).Named("STORY")).Resolve().StripTags()), null));
        return found;
    }

    /// <summary>What a town makes of something the colony did, once word of it can have come; null for one that has not heard.</summary>
    static Fact? Deed(Settlement town, PaperDeed deed, int today)
    {
        float tiles = WorldPlaces.TilesApart(town.Tile, deed.tile);
        bool theirs = deed.faction == town.Faction.loadID;
        // Their own people bring it home, or their radio does, however far: within a day or two.
        if (theirs ? today < deed.day + 1 : tiles > Rules.hearsTiles || !TownBoardRule.HasHeard(tiles, deed.day, today)) return null;
        Faction? befell = Find.FactionManager.AllFactionsListForReading.Find(each => each.loadID == deed.faction);
        bool enemies = !theirs && befell != null && befell.HostileTo(town.Faction);
        var say = new Dictionary<string, string>
        {
            ["colony"] = Faction.OfPlayer.Name, ["place"] = deed.place, ["who"] = deed.factionName, ["count"] = deed.count.ToString(), ["many"] = deed.count switch { <= 0 => "none", 1 => "one", _ => "some" },
        };
        switch (deed.kind)
        {
            case PaperDeedKind.RaidBeaten when theirs:
                return Told(AttackLost, PaperOpinion.None, Gap(AttackLost, deed.count));
            case PaperDeedKind.RaidBeaten:
                return Told(RaidBeaten, enemies ? PaperOpinion.Better : PaperOpinion.None, null);
            case PaperDeedKind.Struck:
                // Whoever is at war with those it fell on thinks no worse of the colony for it.
                say["mine"] = deed.town == town.ID ? "yes" : "no";
                return Told(StruckBy, enemies ? PaperOpinion.None : PaperOpinion.Worse, Gap(StruckBy, deed.count));
            case PaperDeedKind.Helped when DefDatabase<PhobosTownEventDef>.GetNamedSilentFail(deed.def) is { } how && !how.paperLine.NullOrEmpty():
                return new Fact(new PaperStory(Helped, deed.day, false, "t" + deed.town, PaperOpinion.Better,
                    how.paperLine!.Formatted(deed.place.Named("TOWN"), Faction.OfPlayer.Name.Named("COLONY")).Resolve()), null);
            default:
                return null;
        }

        Fact Told(string topic, PaperOpinion opinion, string? missed) => new(new PaperStory(topic, deed.day, false, deed.town >= 0 ? "t" + deed.town : "", opinion, Say(town, topic, deed.day, say)), missed);
    }
}

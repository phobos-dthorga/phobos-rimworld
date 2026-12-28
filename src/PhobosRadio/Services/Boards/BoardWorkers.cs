using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A town's own news (Radio 0.590.0, RW29): a notice for each town of which one of the Def's topics is so now (<see cref="TownTruths"/>).</summary>
public class BoardOwnNews : BoardNoticeWorker
{
    public override IEnumerable<BoardNotice> Notices(BoardReading reading)
    {
        foreach (Settlement town in reading.Towns)
            foreach (TownTruth truth in reading.TruthsOf(town))
                if (Def.topics.Contains(truth.Topic))
                    yield return new BoardNotice(Def, town, reading.Today - truth.Days, truth.UpTo, truth.Topic, truth.Say, truth.About);
    }
}

/// <summary>
/// What has happened to a town with no board here, told by the nearest one that has (Radio 0.590.0, RW29): a far town's, a hostile one's, or one that is no more. It is told once word of it can have
/// come (<see cref="TownBoardRule.HasHeard"/>). A town that posts here speaks for itself.
/// </summary>
public class BoardNextTown : BoardNoticeWorker
{
    public override IEnumerable<BoardNotice> Notices(BoardReading reading)
    {
        var told = new HashSet<(GazetteKind, string)>();
        foreach (GazetteStory story in reading.Stories.Reverse())
        {
            if (!Def.events.Contains(story.Kind) || story.Subject.Length == 0 || !told.Add((story.Kind, story.Subject))) continue;
            Settlement? town = TownOf(story);
            if (town != null && reading.Posts(town)) continue;
            // A town that is gone has no tile any more: any town may tell of it, a few days later.
            (Settlement Town, float Tiles)? by = town != null ? reading.Nearest(town.Tile, double.PositiveInfinity) : Towards(reading, story);
            if (by is not var (poster, tiles) || !TownBoardRule.HasHeard(town != null ? tiles : FarTiles, story.Day, reading.Today)) continue;
            yield return new BoardNotice(Def, poster, story.Day, false, story.Kind.ToString(), new Dictionary<string, string>
            {
                ["other"] = story.Subject, ["count"] = story.Lives.ToString(),
            }, town, story);
        }
    }

    /// <summary>How far away a town that is no more is taken to have been [A].</summary>
    const double FarTiles = 2.0 * TownBoardRule.TilesADay;

    static Settlement? TownOf(GazetteStory story) => story.Key.Length > 1 && story.Key[0] == 't' && int.TryParse(story.Key.Substring(1), out int id)
        ? Find.WorldObjects.Settlements.FirstOrDefault(town => town.ID == id) : null;

    /// <summary>The town that lies the same way from the colony as the paper says the lost one did, or else any: the nearest of them.</summary>
    static (Settlement, float)? Towards(BoardReading reading, GazetteStory story)
    {
        if (Find.Maps.FirstOrDefault(static map => map.IsPlayerHome) is not { } home || reading.Towns.Count == 0) return null;
        Settlement poster = reading.Towns.OrderBy(town => ((int)Find.WorldGrid.GetDirection8WayFromTo(home.Tile, town.Tile)).ToString() == story.Detail ? 0 : 1)
            .ThenBy(town => WorldPlaces.TilesApart(home.Tile, town.Tile)).First();
        return (poster, 0f);
    }
}

/// <summary>
/// What a town believes of a neighbour's fortunes (Radio 0.590.0, RW29; the gazette's GZ28): word of a quadrum's turn takes days to travel, and until it comes a town goes on telling last quadrum's news.
/// So two towns can disagree with neither of them lying. A neighbour that has said the same on its own board is not told of again.
/// </summary>
public class BoardWordOfTown : BoardNoticeWorker
{
    public override IEnumerable<BoardNotice> Notices(BoardReading reading)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (!LivingEconomy.Counts(town) || LivingEconomy.Of(town) is not { verdicts.Count: > 0 } place) continue;
            EconomyVerdict now = place.verdicts[place.verdicts.Count - 1], last = place.verdicts.Count > 1 ? place.verdicts[place.verdicts.Count - 2] : EconomyVerdict.Normal;
            if (now == EconomyVerdict.Normal && last == EconomyVerdict.Normal || reading.Nearest(town.Tile, TownBoardRule.WordTiles, town) is not var (poster, tiles)) continue;
            (bool old, int days) = TownBoardRule.Believes(tiles, reading.SinceTurn, EconomyRule.QuadrumDays);
            EconomyVerdict believed = old ? last : now;
            if (believed == EconomyVerdict.Normal || believed == now && reading.Posts(town)) continue;
            yield return new BoardNotice(Def, poster, reading.Today - days, false, believed == EconomyVerdict.Boom ? TownTruths.Boom : TownTruths.Hard, new Dictionary<string, string>
            {
                ["other"] = town.LabelCap,
            }, town);
        }
    }
}

/// <summary>
/// Armed people camped near a town (Radio 0.590.0, RW29): a place on the world map that holds a threat, and whose people are the town's enemies or everybody's. It stands on the map for all to see; the
/// notice says who lives beside it.
/// </summary>
public class BoardCampNear : BoardNoticeWorker
{
    public override IEnumerable<BoardNotice> Notices(BoardReading reading)
    {
        foreach (Site site in Find.WorldObjects.Sites)
        {
            if (site.Destroyed || site.HasMap || site.Faction is not { IsPlayer: false } theirs || site.ActualThreatPoints <= 0f) continue;
            if (reading.Nearest(site.Tile, TownBoardRule.CampTiles) is not var (poster, tiles) || poster.Faction == null || !theirs.HostileTo(poster.Faction)) continue;
            yield return new BoardNotice(Def, poster, System.Math.Max(0, site.creationGameTicks / GenDate.TicksPerDay), false, "", new Dictionary<string, string>
            {
                ["who"] = theirs.Name, ["distance"] = WorldPlaces.DistanceText(tiles), ["way"] = Find.WorldGrid.GetDirection8WayFromTo(poster.Tile, site.Tile).LabelShort(),
            }, site);
        }
    }
}

/// <summary>
/// Small notices (Radio 0.590.0, RW29): a lost glove, a goat for sale to anybody but one. They claim nothing the world could show to be untrue, and give nobody a reason to do anything. Which town has
/// one up, and which of the Def's topics it is, follows from the town and the day.
/// </summary>
public class BoardSmallNotice : BoardNoticeWorker
{
    public override IEnumerable<BoardNotice> Notices(BoardReading reading)
    {
        if (Def.topics.Count == 0) yield break;
        // A Def of another mod's shares the towns with ours: each has its own, by its name.
        int kind = GenText.StableStringHash(Def.defName);
        foreach (Settlement town in reading.Towns)
            if (TownBoardRule.SmallSince(Gen.HashCombineInt(town.ID, kind), reading.Today) is { } since)
                yield return new BoardNotice(Def, town, since, false, Def.topics[TownBoardRule.Seed(town.ID, since, kind) % Def.topics.Count], new Dictionary<string, string>());
    }
}

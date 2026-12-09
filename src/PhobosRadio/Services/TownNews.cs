using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// News of a region by mail (Radio 0.191.0; docs/development/radio-mail.md, ML22): a few lines a town's operator writes about the place, and every one is so in this game: the weather at
/// their door, what their trader has and lacks and when more comes, what their neighbours deal in, whom their people are at war with, and who near them is no more.
/// <para>Cost: when an answer comes, one walk over the world's settlements and factions, and the trader's stock.</para>
/// </summary>
public static class TownNews
{
    /// <summary>How far a neighbour may live, and something be worth writing of, in tiles [authored].</summary>
    const float NearTiles = 45f;
    const int MostNeighbours = 3;

    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        List<string> lines = Lines(town, out string facts);
        PhobosMessage message = RadioMail.Brought(item, AskedDefOf.PhobosRadio_TownNews, town, home.Parent, item.ReplyBits, "PhobosRadioAsk_NewsSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            (words.Length > 0 ? words + "\n\n" : "") + string.Join("\n", lines));
        // Radio 0.267.0 (MA9): what it names, kept beside its words for the replies.
        message.data = facts;
        PhobosMail.Deliver(message);
        GroundTraffic.ToldOf(town);
        LivingEconomy.Heard(town);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioAsk_NewsLog".Translate(town.Label.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.mail-news")) Seen.Note("radio.mail-news", null, town.LabelCap + ": " + string.Join(" / ", lines), null, new[] { new KeyValuePair<string, double>("lines", lines.Count) });
    }

    /// <summary>A town that knows the colony well sends its news unasked (Radio 0.268.0; MA14, familiar): the same letter as one asked for, to the home nearest it with a station.</summary>
    internal static void Unasked(Settlement town, Map home)
    {
        List<string> lines = Lines(town, out string facts);
        var message = new PhobosMessage(AskedDefOf.PhobosRadio_TownNews, MailGrade.Routine, "PhobosRadioAsk_NewsSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            "PhobosRadioTrust_Unasked".Translate(town.LabelCap.Named("TOWN")).Resolve() + "\n\n" + string.Join("\n", lines)) { data = facts, isSealed = CodeBooks.Between(town, home.Parent) };
        PhobosMail.Deliver(message.From(town).To(home.Parent));
        GroundTraffic.ToldOf(town);
        LivingEconomy.Heard(town);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioTrust_UnaskedLog".Translate(town.Label.Named("TOWN")).Resolve());
        if (Seen.Wants("radio.trust-unasked-news")) Seen.Note("radio.trust-unasked-news", null, town.LabelCap + ": " + string.Join(" / ", lines));
    }

    /// <summary>Names kept beside a news letter's words (Radio 0.267.0, MA9), as <see cref="MailFactsRule"/> reads them: neighbours who trade, the weakened town, and what is short.</summary>
    public const string FactNear = "near", FactWeak = "weak", FactShort = "short";

    internal static List<string> Lines(Settlement town) => Lines(town, out _);

    /// <param name="facts">What the lines name, as data: <see cref="FactNear"/>, <see cref="FactWeak"/> and <see cref="FactShort"/>.</param>
    internal static List<string> Lines(Settlement town, out string facts)
    {
        var lines = new List<string> { Weather(town) };
        foreach (GameCondition condition in Find.World.gameConditionManager.ActiveConditions.Where(static condition => !condition.hideSource && condition.def.displayOnUI && !condition.LabelCap.NullOrEmpty()))
            lines.Add("PhobosRadioAsk_NewsCondition".Translate(condition.Label.Named("CONDITION")).Resolve());
        facts = "";
        Trade(town, lines, ref facts);
        Land(town, lines, ref facts);
        Neighbours(town, lines, ref facts);
        Quarrels(town, lines);
        // Radio 0.357.0 (LR38): its traders on the road, out and coming.
        GroundTraffic.NewsLines(town, lines);
        // Radio 0.367.0 (EC7): how times are there.
        LivingEconomy.NewsLines(town, lines);
        return lines;
    }

    static string Weather(Settlement town)
    {
        float now = Find.World.tileTemperatures.GetOutdoorTemp(town.Tile);
        string key = now <= -10f ? "bitter" : now < 5f ? "cold" : now < 26f ? "mild" : now < 36f ? "hot" : "burning";
        string how = key switch
        {
            "bitter" => "PhobosRadioAsk_NewsBitter".Translate().Resolve(),
            "cold" => "PhobosRadioAsk_NewsCold".Translate().Resolve(),
            "mild" => "PhobosRadioAsk_NewsMild".Translate().Resolve(),
            "hot" => "PhobosRadioAsk_NewsHot".Translate().Resolve(),
            _ => "PhobosRadioAsk_NewsBurning".Translate().Resolve(),
        };
        return "PhobosRadioAsk_NewsWeather".Translate(GenLocalDate.Season(town.Tile).Label().Named("SEASON"), now.ToStringTemperature("F0").Named("TEMPERATURE"), how.Named("HOW")).Resolve();
    }

    static void Trade(Settlement town, List<string> lines, ref string facts)
    {
        if (TownPrices.Refusal(town) != null || town.trader is not { TraderKind: not null } trader) return;
        if (RadioTradeNet.CallOut(town, RadioRulesDef.Current) is { } call)
        {
            lines.Add("PhobosRadioAsk_NewsTrade".Translate(call.Plenty.Named("PLENTY"), call.Short.Named("SHORT")).Resolve());
            facts = MailFactsRule.Set(facts, FactShort, RadioTradeNet.ShortOf(town, RadioRulesDef.Current).Select(static good => good.defName));
        }
        // Read once its stock has been: only then has the game settled when the next comes.
        int more = trader.NextRestockTick - Find.TickManager.TicksGame;
        if (more > 0) lines.Add("PhobosRadioAsk_NewsRestock".Translate(more.ToStringTicksToPeriod().Named("TIME")).Resolve());
    }

    /// <summary>Land at this grade or below is short of food, and at this grade or above has food to spare (Radio 0.269.0, MA20) [A]: the lowest and highest grades.</summary>
    internal const int PoorGrade = 0, RichGrade = 4;

    /// <summary>
    /// What the land gives them (MA20): poor land is short of food, and says so, which a reply can answer; rich land has food to spare. Since Radio 0.273.0 the year counts too: after
    /// a hard one (<see cref="TownPast.HardYear"/>) land a grade better is short as well, and rich land with a good one behind it says so.
    /// </summary>
    static void Land(Settlement town, List<string> lines, ref string facts)
    {
        if (LandQuality.Of(town.Tile) is not double score) return;
        int grade = LandQualityRule.Grade(score);
        bool hard = TownPast.HardYear(town);
        if (grade <= PoorGrade || hard && grade <= PoorGrade + 1)
        {
            lines.Add((grade <= PoorGrade && !hard ? "PhobosRadioAsk_NewsLandPoor" : "PhobosRadioAsk_NewsLandHardYear").Translate().Resolve());
            facts = MailFactsRule.Set(facts, FactShort, MailFactsRule.Get(facts, FactShort).Prepend(ThingDefOf.Pemmican.defName).Distinct().ToList());
            if (hard && Seen.Wants("radio.town-year", null, "hard")) Seen.Note("radio.town-year", null, town.LabelCap + ", grade " + grade, "hard");
        }
        else if (grade >= RichGrade)
        {
            bool good = !hard && TownPast.GoodYear(town);
            lines.Add((good ? "PhobosRadioAsk_NewsLandGoodYear" : "PhobosRadioAsk_NewsLandRich").Translate().Resolve());
            if (good && Seen.Wants("radio.town-year", null, "good")) Seen.Note("radio.town-year", null, town.LabelCap, "good");
        }
    }

    static void Neighbours(Settlement town, List<string> lines, ref string facts)
    {
        var near = Find.WorldObjects.Settlements.Where(other => other != town && other.Faction is { IsPlayer: false, Hidden: false } && WorldPlaces.SameLayer(town.Tile, other.Tile))
            .Select(other => (Town: other, Tiles: Find.WorldGrid.ApproxDistanceInTiles(town.Tile, other.Tile))).Where(static each => each.Tiles <= NearTiles).OrderBy(static each => each.Tiles).ToList();
        List<Settlement> dealers = near.Where(static each => TownPrices.Refusal(each.Town) == null).Take(MostNeighbours).Select(static each => each.Town).ToList();
        List<string> deal = dealers.Select(each => Neighbour(town, each)).ToList();
        facts = MailFactsRule.Set(facts, FactNear, dealers.Select(static each => each.ID.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        if (deal.Count > 0) lines.Add("PhobosRadioAsk_NewsNeighbours".Translate(deal.ToCommaList(useAnd: true).Named("LIST")).Resolve());
        if (near.FirstOrDefault(each => each.Town.Faction.HostileTo(town.Faction)).Town is { } enemy)
            lines.Add("PhobosRadioAsk_NewsEnemy".Translate(enemy.Faction.Name.Named("FACTION"), enemy.LabelCap.Named("TOWN"), WorldDistance.Text(WorldDistance.Km(town.Tile, enemy.Tile)).Named("KM"),
                RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(town.Tile, enemy.Tile)).Named("BEARING")).Resolve());
        DestroyedSettlement? gone = Find.WorldObjects.AllWorldObjects.OfType<DestroyedSettlement>().Where(ruin => WorldPlaces.SameLayer(town.Tile, ruin.Tile))
            .Select(ruin => (Ruin: ruin, Tiles: Find.WorldGrid.ApproxDistanceInTiles(town.Tile, ruin.Tile))).Where(static each => each.Tiles <= NearTiles).OrderBy(static each => each.Tiles).FirstOrDefault().Ruin;
        if (gone != null) lines.Add("PhobosRadioAsk_NewsRuin".Translate(WorldDistance.Where(gone.Tile).Named("PLACE")).Resolve());
        // Radio 0.253.0 (LM5): a neighbour still short of fighters after a beaten raid.
        if (TownLossNews.NeighbourLine(town, NearTiles, out Settlement? hurt) is { } weakened)
        {
            lines.Add(weakened);
            facts = MailFactsRule.Set(facts, FactWeak, new[] { hurt!.ID.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        }
    }

    /// <summary>
    /// A neighbour as the writer gives it (MA1, the owner's choice of 7 Dec 2026): "Toxo (a village, 120 km south)", its kind and where it lies from the town that writes. A
    /// town of no known kind is given by where alone. The trader's own label is not used: the game's settlement traders have none.
    /// </summary>
    static string Neighbour(Settlement town, Settlement other)
    {
        NamedArgument km = WorldDistance.Text(WorldDistance.Km(town.Tile, other.Tile)).Named("KM"), bearing = RadarWarning.CompassOf(Find.WorldGrid.GetHeadingFromTo(town.Tile, other.Tile)).Named("BEARING");
        TownKind? kind = TownKinds.Of(other);
        string said = kind != null
            ? "PhobosRadioAsk_NewsDeals".Translate(other.LabelCap.Named("TOWN"), kind.Def.Named("KIND"), km, bearing).Resolve()
            : "PhobosRadioAsk_NewsDealsWhere".Translate(other.LabelCap.Named("TOWN"), km, bearing).Resolve();
        string variant = kind != null ? "Kind" : "Where";
        if (Seen.Wants("radio.mail-news-neighbour", null, variant)) Seen.Note("radio.mail-news-neighbour", null, town.LabelCap + ": " + said, variant);
        return said;
    }

    static void Quarrels(Settlement town, List<string> lines)
    {
        if (town.Faction is not { } faction) return;
        List<Faction> others = Find.FactionManager.AllFactionsVisible.Where(other => other != faction && !other.IsPlayer && !other.defeated && other.def.humanlikeFaction).ToList();
        List<string> war = others.Where(other => other.HostileTo(faction)).Select(static other => other.Name).Take(MostNeighbours).ToList();
        if (war.Count > 0) lines.Add("PhobosRadioAsk_NewsWar".Translate(war.ToCommaList(useAnd: true).Named("LIST")).Resolve());
        List<string> allies = others.Where(other => other.RelationKindWith(faction) == FactionRelationKind.Ally).Select(static other => other.Name).Take(MostNeighbours).ToList();
        if (allies.Count > 0) lines.Add("PhobosRadioAsk_NewsAllies".Translate(allies.ToCommaList(useAnd: true).Named("LIST")).Resolve());
    }
}

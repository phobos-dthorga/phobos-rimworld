using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Mail;
using Phobos.Framework.Trade;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using Phobos.Radio;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>Tiles the colony has sold a faction the survey of. Saved with the surveys: never rename a key.</summary>
public sealed class SoldTiles : IExposable
{
    public Faction? faction;
    public HashSet<int> tiles = new();

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        byte[]? bits = Scribe.mode == LoadSaveMode.Saving ? ProspectRule.Pack(tiles) : null;
        DataExposeUtility.LookByteArray(ref bits, "tiles");
        if (Scribe.mode == LoadSaveMode.LoadingVars) tiles = ProspectRule.Unpack(bits);
    }
}

/// <summary>What a town would trade: a sheet of its own, or one of the colony's.</summary>
/// <param name="Tiles">What it would hold.</param>
/// <param name="Silver">What it costs, or brings.</param>
/// <param name="Refused">Why it cannot be sent for or sent now; null when it can.</param>
/// <param name="Kilobytes">How big the sheet is on the air.</param>
/// <param name="Takes">How long until it is done, in ticks, were it sent now; null where that is not known.</param>
public sealed record SheetOffer(IReadOnlyList<int> Tiles, int Silver, string? Refused, float Kilobytes = 0f, int? Takes = null);

/// <summary>
/// Survey sheets bought from towns and sold to them (D'thorga Industry 0.23.0; PR12 in docs/development/world/prospecting.md). A town that likes the colony well enough sells the
/// exact survey of the land its people hold round it, a sheet at a time, the nearest ground first; it buys the colony's surveys of land round it that its people do not hold and
/// were not sold before. Both go as data by the mail. <b>A bought sheet is not sold on</b>: whoever drew it would hear of it, and no town pays twice over.
/// <para>What a sheet says is the ground's own word, the same a walk would give. Cost: nothing but at the desk's page, where each town listed has the ground round it gone over once
/// every few seconds.</para>
/// </summary>
public static class SurveySheets
{
    static readonly char[] comma = { ',' };

    /// <summary>The towns the desk lists, nearest to a home first, with the home each would deal with.</summary>
    public static List<(Settlement Town, Map Home, float Away)> Towns()
    {
        PlanetLayer surface = Find.WorldGrid.Surface;
        List<Map> homes = Find.Maps.Where(map => map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == surface).ToList();
        var near = new List<(Settlement Town, Map Home, float Away)>();
        if (homes.Count == 0) return near;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Destroyed || town.Tile.Layer != surface || town.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer) || !FactionDoctors.Talks(faction)) continue;
            (Map? best, float away) = (null, 0f);
            foreach (Map home in homes)
                if (WorldPlaces.TilesApart(home.Tile, town.Tile) is var far && (best == null || far < away)) (best, away) = (home, far);
            if (away <= SheetRule.TownReach) near.Add((town, best!, away));
        }
        return near.OrderBy(static one => one.Away).Take(SheetRule.MostTowns).ToList();
    }

    /// <summary>The tiles round a town that pass, ring by ring, at most a sheet of them.</summary>
    static List<int> Round(Settlement town, int reach, Func<PlanetTile, int, bool> wanted)
    {
        var found = new List<int>();
        Find.WorldGrid.Surface.Filler.FloodFill(town.Tile, static _ => true, (tile, away) =>
        {
            if (away > reach || found.Count >= SheetRule.MostTiles) return true;
            if (GameComponent_PhobosGroundSurveys.Surveyable(tile) && wanted(tile, away)) found.Add(tile.tileId);
            return false;
        });
        return found;
    }

    /// <summary>Whether a tile so many tiles from a town is its people's land.</summary>
    static bool Holds(Settlement town, PlanetTile tile, int away) => Territory.On ? Territory.HolderAt(tile) == town.Faction : away <= SheetRule.PlainReach;

    /// <summary>What a town would sell: the ground its people hold round it that the colony has no exact survey of.</summary>
    public static SheetOffer ToBuy(Settlement town, Map home)
    {
        // D'thorga Industry 0.25.0 (files-and-sizes.md, DF6): a small sheet only grades each tile, so it holds no tile already looked at.
        bool rough = SatelliteMail.QualityOf(SheetDefOf.PhobosIndustry_BuySurveySheet) == MailQuality.Small;
        List<int> tiles = Round(town, SheetRule.OwnReach, (tile, away) => (rough ? GameComponent_PhobosGroundSurveys.Known(tile) == GroundKnown.Not : !GameComponent_PhobosGroundSurveys.Surveyed(tile)) && Holds(town, tile, away));
        (float times, float worth) = Level(SheetDefOf.PhobosIndustry_BuySurveySheet);
        int silver = SheetRule.Silver(tiles.Count, SheetRule.BuyTile, worth);
        float size = SheetRule.Kilobytes(tiles.Count, times);
        int? takes = null;
        string? refused = Kept() ?? (town.Faction.PlayerGoodwill < 0 ? "PhobosProspect_SheetCold".Translate(town.Faction.Name.Named("FACTION")).Resolve()
            : tiles.Count < SheetRule.LeastTiles ? "PhobosProspect_SheetNothingNew".Translate().Resolve()
            : Mail(SheetDefOf.PhobosIndustry_BuySurveySheet, town, home, WordKilobytes, size, out takes) ?? (TradeUtility.ColonyHasEnoughSilver(home, silver) ? null : "PhobosProspect_SheetSilver".Translate(silver.Named("SILVER")).Resolve()));
        return new SheetOffer(tiles, silver, refused, size, takes);
    }

    /// <summary>What a town would buy: the colony's own exact surveys of ground round it that its people do not hold and have not bought.</summary>
    public static SheetOffer ToSell(Settlement town, Map home)
    {
        if (GameComponent_PhobosGroundSurveys.Current is not { } surveys) return new SheetOffer(Array.Empty<int>(), 0, "");
        List<int> tiles = Round(town, SheetRule.CaresReach, (tile, away) => surveys.KnownOf(tile) == GroundKnown.Surveyed && !Holds(town, tile, away) && !surveys.Sold(town.Faction, tile.tileId));
        (float times, float worth) = Level(SheetDefOf.PhobosIndustry_SellSurveySheet);
        int has = TownSilver(town), paid = SheetRule.PaidFor(tiles.Count, has, worth);
        if (paid < tiles.Count) tiles.RemoveRange(paid, tiles.Count - paid);
        float size = SheetRule.Kilobytes(tiles.Count, times);
        int? takes = null;
        string? refused = Kept() ?? (paid < SheetRule.LeastTiles && has < SheetRule.LeastTiles * SheetRule.SellTile ? "PhobosProspect_SheetNoSilver".Translate().Resolve()
            : tiles.Count < SheetRule.LeastTiles ? "PhobosProspect_SheetNothingToSell".Translate().Resolve()
            : Mail(SheetDefOf.PhobosIndustry_SellSurveySheet, town, home, size, WordKilobytes, out takes));
        return new SheetOffer(tiles, SheetRule.Silver(tiles.Count, SheetRule.SellTile, worth), refused, size, takes);
    }

    /// <summary>The way with no sheet on it: a line or two.</summary>
    const float WordKilobytes = 1f;

    /// <summary>How many times the usual size and the usual price a sheet is, as it would be sent now.</summary>
    static (float Times, float Worth) Level(SatelliteMailDef def) => def.LevelOf(SatelliteMail.QualityOf(def)) is { } level ? (level.size, level.worth) : (1f, 1f);

    static string? Kept() => RealisticOres.Active ? "PhobosIndustry_SurveyScanner".Translate().Resolve() : null;

    /// <summary>Why a sheet cannot go or come by the mail now; null when it can.</summary>
    static string? Mail(SatelliteMailDef def, Settlement town, Map home, float there, float back, out int? takes)
    {
        takes = null;
        return SatelliteMail.Items.Any(item => item.town == town && item.def == def) ? "PhobosProspect_SheetUnderWay".Translate().Resolve() : SatelliteMail.SizedRefusal(def, home, town, there, back, SheetRule.Hours, out takes);
    }

    static int TownSilver(Settlement town) => SellerGoods.Ask(town.trader, IndustryMod.Logger, "Survey sheets", static stock => stock.Where(static thing => thing?.def == ThingDefOf.Silver).ToList())
        is { } silver ? Stacks.Count(silver) : 0;

    /// <summary>Sends for a town's sheet, and pays for it.</summary>
    public static void Buy(Settlement town, Map home)
    {
        SheetOffer offer = ToBuy(town, home);
        if (Said(offer.Refused, town)) return;
        if (Hand(SheetDefOf.PhobosIndustry_BuySurveySheet, town, home, offer) == null) return;
        TradeUtility.LaunchSilver(home, offer.Silver);
        Messages.Message("PhobosProspect_SheetSentFor".Translate(town.LabelCap.Named("TOWN"), offer.Tiles.Count.Named("COUNT"), offer.Silver.Named("SILVER")).Resolve(), town, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Sends a town the colony's sheet; it pays once it has read it.</summary>
    public static void Sell(Settlement town, Map home)
    {
        SheetOffer offer = ToSell(town, home);
        if (Said(offer.Refused, town)) return;
        if (Hand(SheetDefOf.PhobosIndustry_SellSurveySheet, town, home, offer) == null) return;
        Messages.Message("PhobosProspect_SheetSent".Translate(town.LabelCap.Named("TOWN"), offer.Tiles.Count.Named("COUNT"), offer.Silver.Named("SILVER")).Resolve(), town, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    // The desk may be a few seconds behind: whatever changed since is said, never passed over.
    static bool Said(string? refused, Settlement town)
    {
        if (refused == null) return false;
        Messages.Message(refused, town, MessageTypeDefOf.RejectInput, historical: false);
        return true;
    }

    static SatelliteMailItem? Hand(SatelliteMailDef def, Settlement town, Map home, SheetOffer offer)
    {
        if (SatelliteMail.SendSized(def, home, town, offer.Kilobytes, SheetRule.Hours) is not { } item) return null;
        // Only one of the two ways carries the sheet: the other is a line or two.
        (float sheet, bool buying) = (offer.Kilobytes, def == SheetDefOf.PhobosIndustry_BuySurveySheet);
        (item.kilobytes, item.replyKilobytes) = buying ? (WordKilobytes, sheet) : (sheet, WordKilobytes);
        item.data = offer.Silver.ToString(CultureInfo.InvariantCulture) + ":" + string.Join(",", offer.Tiles);
        return item;
    }

    static (int Silver, List<int> Tiles) Read(SatelliteMailItem item)
    {
        int colon = item.data.IndexOf(':');
        if (colon < 0 || !int.TryParse(item.data.Substring(0, colon), NumberStyles.Integer, CultureInfo.InvariantCulture, out int silver)) return (0, new List<int>());
        var tiles = new List<int>();
        foreach (string one in item.data.Substring(colon + 1).Split(comma, StringSplitOptions.RemoveEmptyEntries))
            if (int.TryParse(one, NumberStyles.Integer, CultureInfo.InvariantCulture, out int tile)) tiles.Add(tile);
        return (silver, tiles);
    }

    /// <summary>A town's sheet is home: its tiles are surveyed from now on.</summary>
    internal static void Bought(SatelliteMailItem item, Map home, Settlement town, string reply)
    {
        if (GameComponent_PhobosGroundSurveys.Current is not { } surveys) return;
        PlanetLayer surface = Find.WorldGrid.Surface;
        List<PlanetTile> tiles = Read(item).Tiles.Select(tile => new PlanetTile(tile, surface)).ToList();
        bool rough = item.quality == MailQuality.Small;
        List<PlanetTile> fresh = rough ? surveys.Look(tiles, GroundSurveyWay.FromSheet) : tiles.Where(tile => surveys.Add(tile, GroundSurveyWay.FromSheet)).ToList();
        surveys.NoteBought(fresh);
        List<(ProspectResource What, ProspectReading Reading)> best = SurveyNews.Best(tiles).Best;
        string found = best.Count == 0 ? "PhobosProspect_NothingRich".Translate().Resolve() : "PhobosProspect_BestSeen".Translate(SurveyWords.Graded(best).Named("FOUND")).Resolve();
        Letter(item, home, town, "PhobosProspect_SheetBoughtSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(),
            reply + "\n\n" + "PhobosProspect_SheetBought".Translate(tiles.Count.Named("COUNT"), fresh.Count.Named("NEW"), found.Named("FOUND")).Resolve());
        if (Seen.Wants("industry.sheet-traded", null, rough ? "bought small" : "bought"))
            Seen.Note("industry.sheet-traded", null, town.LabelCap + ": " + found, rough ? "bought small" : "bought", new[] { new KeyValuePair<string, double>("tiles", tiles.Count), new KeyValuePair<string, double>("new", fresh.Count) });
    }

    /// <summary>A town has read the colony's sheet, and pays for as much of it as it has silver for.</summary>
    internal static void Sold(SatelliteMailItem item, Map home, Settlement town, string reply)
    {
        if (GameComponent_PhobosGroundSurveys.Current is not { } surveys || town.Faction is not { } faction) return;
        List<int> tiles = Read(item).Tiles;
        int paid = SheetRule.PaidFor(tiles.Count, TownSilver(town), item.Worth), silver = SheetRule.Silver(paid, SheetRule.SellTile, item.Worth);
        if (silver > 0) SellerGoods.Ask(town.trader, IndustryMod.Logger, "Survey sheets", stock => Stacks.Spend(stock.Where(static thing => thing?.def == ThingDefOf.Silver).ToList(), silver));
        surveys.NoteSold(faction, tiles.Take(paid));
        Send(home, silver);
        PhobosMessage letter = Letter(item, home, town, "PhobosProspect_SheetSoldSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(), paid == 0 ? "PhobosProspect_SheetSoldNone".Translate().Resolve()
            : reply + "\n\n" + "PhobosProspect_SheetSold".Translate(paid.Named("COUNT"), silver.Named("SILVER")).Resolve());
        if (silver > 0) PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Silver, silver, town.LabelCap, town));
        if (Seen.Wants("industry.sheet-traded", null, "sold"))
            Seen.Note("industry.sheet-traded", null, town.LabelCap + ": " + silver + " silver", "sold", new[] { new KeyValuePair<string, double>("tiles", paid), new KeyValuePair<string, double>("silver", silver) });
    }

    /// <summary>A sheet that was paid for will not come after all: its silver comes back.</summary>
    internal static void Lost(SatelliteMailItem item)
    {
        int silver = Read(item).Silver;
        if (silver <= 0 || item.HomeMap is not { } home) return;
        Send(home, silver);
        Messages.Message("PhobosProspect_SheetLost".Translate(item.townName.Named("TOWN"), silver.Named("SILVER")).Resolve(), home.Parent, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("industry.sheet-traded", null, "lost")) Seen.Note("industry.sheet-traded", null, item.townName + ": " + silver + " silver back", "lost");
    }

    static PhobosMessage Letter(SatelliteMailItem item, Map home, Settlement town, string subject, string words)
    {
        PhobosMessage letter = RadioMail.Brought(item, RadioMailDefOf.PhobosRadio_Letter, town, home.Parent, item.ReplyBits, subject, words);
        PhobosMail.Deliver(letter);
        return letter;
    }

    static void Send(Map home, int silver)
    {
        if (silver > 0) DropPodUtility.DropThingsNear(DropCellFinder.TradeDropSpot(home), home, Stacks.Silver(silver), canRoofPunch: false, forbid: false);
    }
}

/// <summary>A town's sheet, sent for.</summary>
public class SatelliteMailBuySheet : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => SurveySheets.Bought(item, home, town, Reply(home, town));
    public override void Lost(SatelliteMailItem item) => SurveySheets.Lost(item);
}

/// <summary>The colony's sheet, sent to a town.</summary>
public class SatelliteMailSellSheet : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => SurveySheets.Sold(item, home, town, Reply(home, town));
}

[DefOf]
public static class SheetDefOf
{
    public static SatelliteMailDef PhobosIndustry_BuySurveySheet = null!;
    public static SatelliteMailDef PhobosIndustry_SellSurveySheet = null!;

    static SheetDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SheetDefOf));
}

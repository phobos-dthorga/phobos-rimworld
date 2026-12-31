using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>Who holds a part of the colony, or would buy one.</summary>
public sealed record ColonyPart(string Key, string Name, string Second, int Count, Color Colour);

/// <summary>What the colony's own page of the Market is drawn from, and where its clicks go: the game's own, or a scene's.</summary>
public interface IColonyDesk
{
    string? Closed { get; }
    /// <summary>The colony's price as a sheet: its past, its price now and the tiles.</summary>
    MarketSheet Sheet();
    /// <summary>How many shares the colony is cut into.</summary>
    int Shares { get; }
    IReadOnlyList<ColonyPart> Holders();
    IReadOnlyList<ColonyPart> Buyers();
    /// <summary>What must be known above all: a breach, or that others hold more than half.</summary>
    string? Warning { get; }
    OrderSum ToSell(string? buyer, int count);
    string Sell(string buyer, int count);
    OrderSum ToBuyBack(string holder, int count);
    string BuyBack(string holder, int count);
    int Owed { get; }
    string? PayRefusal { get; }
    string Pay();
}

/// <summary>The colony's page over the running game. Presentation only: it words what <see cref="ColonyShares"/> says and hands every click to it.</summary>
public sealed class LiveColonyDesk : IColonyDesk
{
    List<ColonyBuyer> buyers = new();

    public string? Closed => ColonyShares.On ? null : "PhobosColony_Off".Translate().Resolve();

    public int Shares => ColonyShares.F.shares;

    public string? Warning => ColonyShares.InBreach ? "PhobosColony_WarnBreach".Translate(ColonyShares.F.breachTimes.ToString("0.#").Named("TIMES")).Resolve() : ColonyShares.Ruled ? "PhobosColony_WarnRuled".Translate().Resolve() : null;

    public MarketSheet Sheet()
    {
        double yearly = ColonyShares.Yearly, price = ColonyShares.Price;
        int sold = ColonyShares.Sold, owed = ColonyShares.Owed;
        List<double> prices = ColonyShares.Store?.prices.ToList() ?? new List<double>();
        int newest = Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;
        string name = Faction.OfPlayer.HasName ? Faction.OfPlayer.Name : "PhobosColony_You".Translate().Resolve();
        return new MarketSheet(new MarketLine("", name, "", Faction.OfPlayer.Color, false) { Price = price, Change = prices.Count > 1 && prices[prices.Count - 2] > 0 ? prices[prices.Count - 1] / prices[prices.Count - 2] - 1 : 0 },
            prices, Array.Empty<EconomyCause>())
        {
            Now = price,
            When = index => GenDate.QuadrumDateStringAt((long)(newest - (prices.Count - 1 - index)) * GenDate.TicksPerQuadrum, 0f),
            Tiles = new List<KitTile>
            {
                new("PhobosColony_TilePrice".Translate(), MarketWords.Price(price), Color.white, "PhobosColony_TilePriceTip".Translate().Resolve()),
                new("PhobosColony_TileEarns".Translate(), ((int)yearly).ToString(), Color.white, "PhobosColony_TileEarnsTip".Translate().Resolve()),
                new("PhobosColony_TileOthers".Translate(), sold.ToString(), sold > 0 ? MarketHall.Brass : KitColours.Quiet, "PhobosColony_TileOthersTip".Translate(ColonyShares.F.shares.Named("ALL")).Resolve()),
                new("PhobosColony_TilePays".Translate(), ((int)Math.Round(ColonyShares.PaysAQuadrum(sold))).ToString(), Color.white, "PhobosColony_TilePaysTip".Translate().Resolve()),
                new("PhobosColony_TileOwed".Translate(), owed.ToString(), owed > 0 ? KitColours.Caution : KitColours.Quiet, "PhobosColony_TileOwedTip".Translate().Resolve()),
            },
        };
    }

    public IReadOnlyList<ColonyPart> Holders() => ColonyShares.Holders.OrderByDescending(static each => each.count).Select(static each => new ColonyPart(each.key, each.name,
        "PhobosColony_HolderLine".Translate(each.PaidEach.ToString("0.0").Named("PAID"), each.payouts.Named("PAYOUTS"), ((int)each.owed).Named("OWED")).Resolve(), each.count, each.faction?.Color ?? Color.gray)).ToList();

    public IReadOnlyList<ColonyPart> Buyers()
    {
        buyers = ColonyShares.Buyers();
        double price = ColonyShares.Price;
        return buyers.Select(each => new ColonyPart(each.Key, each.Name, "PhobosColony_BuyerLine".Translate(((int)each.Silver).Named("SILVER"), each.Account.townName.Named("TOWN")).Resolve(),
            ColonyShareRule.CanBuy(each.Silver, price), each.Faction.Color)).ToList();
    }

    ColonyBuyer? Buyer(string? key) => buyers.Find(each => each.Key == key);

    public OrderSum ToSell(string? buyer, int count) => ColonyShares.ToSell(Buyer(buyer), count);
    public string Sell(string buyer, int count) => ColonyShares.Sell(Buyer(buyer), count);
    public OrderSum ToBuyBack(string holder, int count) => ColonyShares.HolderOf(holder) is { } found ? ColonyShares.ToBuyBack(found, count) : default;
    public string BuyBack(string holder, int count) => ColonyShares.HolderOf(holder) is { } found ? ColonyShares.BuyBack(found, count) : "";
    public int Owed => ColonyShares.Owed;
    public string? PayRefusal => ColonyShares.PayRefusal();
    public string Pay() => ColonyShares.PayNow();
}

/// <summary>The colony's own page in the trading hall (Radio 0.631.0): its price and its past, who holds how much of it as one bar, and beside them the selling and the buying back.</summary>
sealed class ColonyRoom
{
    static readonly int[] Counts = { 50, 100, 250 };
    static readonly Color Own = new(0.42f, 0.55f, 0.38f);

    readonly IColonyDesk desk;
    MarketSheet? sheet;
    IReadOnlyList<ColonyPart> holders = Array.Empty<ColonyPart>(), buyers = Array.Empty<ColonyPart>();
    string? chosen;
    string told = "";
    int count = 1;
    bool back;
    float toldAt, listHigh;
    Vector2 scroll;

    public bool Stale { get; private set; } = true;

    public ColonyRoom(IColonyDesk desk) => this.desk = desk;

    public void Read()
    {
        Stale = false;
        if (desk.Closed != null) return;
        (sheet, holders, buyers) = (desk.Sheet(), desk.Holders(), desk.Buyers());
        if (holders.Count == 0) back = false;
        if (List.All(each => each.Key != chosen)) chosen = List.FirstOrDefault()?.Key;
    }

    IReadOnlyList<ColonyPart> List => back ? holders : buyers;

    void Say(string text)
    {
        (told, toldAt, Stale) = (text, MarketHall.Clock, true);
        SoundDefOf.Click.PlayOneShotOnCamera();
    }

    public void Draw(Rect rect)
    {
        if (Stale) Read();
        if (desk.Closed is { } closed)
        {
            using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, MarketHall.Ivory)) Widgets.Label(rect.ContractedBy(60f), closed);
            return;
        }
        if (sheet is not { } on) return;
        float rightWide = Mathf.Clamp(rect.width * 0.38f, 420f, 580f);
        Left(new Rect(rect.x, rect.y, rect.width - rightWide - 14f, rect.height), on);
        Right(new Rect(rect.xMax - rightWide, rect.y, rightWide, rect.height), on);
        if (Seen.Wants("radio.colony-room", null)) Seen.Note("radio.colony-room", null, holders.Count + " holders");
    }

    void Left(Rect rect, MarketSheet on)
    {
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft, Color.white)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, 32f), on.Line.Name.Truncate(rect.width));
        float y = rect.y + 34f;
        y += MarketHall.Words("PhobosColony_Intro".Translate().Resolve(), rect.x, y, rect.width, KitColours.Quiet) + 6f;
        if (desk.Warning is { } warning) y += MarketHall.Words(warning, rect.x, y, rect.width, KitColours.Caution) + 6f;
        y += KitTiles.Grid(new Rect(rect.x, y, rect.width, 0f), on.Tiles, on.Tiles.Count) + 8f;
        // Who holds it all, as one bar: the colony's own part, then each holder's.
        MarketHall.Caption(new Rect(rect.x, y, rect.width, 18f), "PhobosColony_WhoHolds".Translate());
        y += 20f;
        var bar = new Rect(rect.x, y, rect.width, 30f);
        int sold = holders.Sum(static each => each.Count);
        float x = bar.x;
        void Part(int shares, Color colour, string name)
        {
            float wide = bar.width * shares / Math.Max(1, desk.Shares);
            var part = new Rect(x, bar.y, wide, bar.height);
            Widgets.DrawBoxSolid(part.ContractedBy(0.5f, 0f), new Color(colour.r * 0.75f, colour.g * 0.75f, colour.b * 0.75f));
            string text = "PhobosColony_BarPart".Translate(name.Named("NAME"), shares.Named("COUNT")).Resolve();
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.white))
                if (Text.CalcSize(text).x < wide - 8f) Widgets.Label(part, text);
            if (Mouse.IsOver(part)) TooltipHandler.TipRegion(part, text);
            x += wide;
        }
        Part(desk.Shares - sold, Own, "PhobosColony_You".Translate().Resolve());
        foreach (ColonyPart each in holders) Part(each.Count, each.Colour, each.Name);
        MarketHall.Frame(bar);
        y += 40f;
        float graphHigh = Mathf.Max(140f, rect.yMax - y);
        MarketGraph.Draw(new Rect(rect.x, y, rect.width, graphHigh), on, 1f);
    }

    void Right(Rect rect, MarketSheet on)
    {
        const float High = 36f;
        float half = (rect.width - 6f) / 2f, y = rect.y + 2f;
        if (MarketHall.Button(new Rect(rect.x, y, half, High), "PhobosColony_TabSell".Translate(), !back)) Turn(false);
        if (MarketHall.Button(new Rect(rect.x + half + 6f, y, half, High), "PhobosColony_TabBack".Translate(), back, holders.Count > 0 ? null : "PhobosColony_NoHolders".Translate().Resolve())) Turn(true);
        y += High + 8f;
        MarketHall.Caption(new Rect(rect.x, y, rect.width, 18f), (back ? "PhobosColony_ListHolders" : "PhobosColony_ListBuyers").Translate());
        y += 20f;
        float foot = 214f + (desk.Owed > 0 ? 48f : 0f);
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y - foot);
        Widgets.DrawBoxSolid(outer, new Color(0.03f, 0.03f, 0.035f, 0.85f));
        MarketHall.Frame(outer);
        outer = outer.ContractedBy(3f);
        if (List.Count == 0) MarketHall.Words("PhobosColony_NoBuyers".Translate().Resolve(), outer.x + 10f, outer.y + 10f, outer.width - 20f, KitColours.Quiet);
        else
        {
            const float RowHigh = 44f;
            listHigh = List.Count * RowHigh;
            bool bars = listHigh > outer.height;
            var view = new Rect(0f, 0f, bars ? outer.width - 16f : outer.width, Mathf.Max(listHigh, outer.height));
            Widgets.BeginScrollView(outer, ref scroll, view, bars);
            try
            {
                for (int i = 0; i < List.Count; i++)
                {
                    var row = new Rect(0f, i * RowHigh, view.width, RowHigh);
                    if (row.yMax < scroll.y || row.y > scroll.y + outer.height) continue;
                    ColonyPart part = List[i];
                    if (part.Key == chosen) Widgets.DrawBoxSolid(row, new Color(0.80f, 0.64f, 0.33f, 0.20f));
                    else if (Mouse.IsOver(row)) Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.05f));
                    Widgets.DrawBoxSolid(new Rect(row.x, row.y + 5f, 4f, RowHigh - 10f), part.Colour);
                    using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, MarketHall.Ivory)) Widgets.Label(new Rect(12f, row.y + 2f, row.width - 130f, 22f), part.Name.Truncate(row.width - 130f));
                    using (new TextBlock(GameFont.Small, TextAnchor.UpperRight, MarketHall.Brass))
                        Widgets.Label(new Rect(row.xMax - 124f, row.y + 2f, 116f, 22f), (back ? "PhobosColony_Holds" : "PhobosColony_CouldBuy").Translate(part.Count.Named("COUNT")));
                    using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet)) Widgets.Label(new Rect(12f, row.y + 23f, row.width - 20f, 18f), part.Second.Truncate(row.width - 20f));
                    if (Widgets.ButtonInvisible(row)) (chosen, told) = (part.Key, "");
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }
        y = rect.yMax - foot + 8f;
        float each = (rect.width - 4f * Counts.Length) / (Counts.Length + 1);
        for (int i = 0; i <= Counts.Length; i++)
        {
            bool all = i == Counts.Length;
            if (MarketHall.Button(new Rect(rect.x + i * (each + 4f), y, each, 34f), all ? "PhobosColony_CountMost".Translate() : "PhobosColony_Count".Translate(Counts[i].Named("COUNT")), count == i)) count = i;
        }
        y += 40f;
        string name = List.FirstOrDefault(part => part.Key == chosen)?.Name ?? "";
        int asked = count < Counts.Length ? Counts[count] : desk.Shares;
        OrderSum sum = back ? desk.ToBuyBack(chosen ?? "", asked) : desk.ToSell(chosen, asked);
        string sentence = (back ? "PhobosColony_SentenceBack" : "PhobosColony_SentenceSell").Translate(sum.Count.Named("COUNT"), (name.Length == 0 ? "PhobosColony_Nobody".Translate().Resolve() : name).Named("NAME"), sum.Silver.Named("SILVER")).Resolve();
        if (MarketHall.Button(new Rect(rect.x, y, rect.width, 48f), sentence, refused: sum.Refused, strong: true)) Say(back ? desk.BuyBack(chosen!, asked) : desk.Sell(chosen!, asked));
        y += 54f;
        if (desk.Owed > 0)
        {
            if (MarketHall.Button(new Rect(rect.x, y, rect.width, 40f), "PhobosColony_PayButton".Translate(desk.Owed.Named("SILVER")).Resolve(), refused: desk.PayRefusal)) Say(desk.Pay());
            y += 48f;
        }
        if (sum.Refused is { } why) y += MarketHall.Words(why, rect.x, y, rect.width, KitColours.Caution) + 4f;
        else y += MarketHall.Words((back ? "PhobosColony_AfterBack" : "PhobosColony_AfterSell").Translate((sum.Count * 100f / Math.Max(1, desk.Shares)).ToString("0.#").Named("PART")).Resolve(), rect.x, y, rect.width, KitColours.Quiet) + 4f;
        if (told.Length > 0) MarketHall.Words(told, rect.x, y, rect.width, MarketHall.Clock - toldAt < 6f ? MarketWords.Steady : KitColours.Quiet);
    }

    void Turn(bool to)
    {
        (back, told, scroll) = (to, "", Vector2.zero);
        chosen = List.FirstOrDefault()?.Key;
    }
}

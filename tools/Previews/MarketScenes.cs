using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The Market over a made-up desk: towns, prices and holdings are the scene's own, the words and the drawing the mod's. The map needs a planet, so it isn't here.</summary>
public sealed class MarketScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        scenes.Window("market-board", "The Market: the board, a town whose shares are held", () => Open("t3"));
        scenes.Window("market-frozen", "The Market: shares frozen by a war, with leave to sell at half price", () => Open("t5"));
        scenes.Window("market-none", "The Market: a town none of the colony's credit unions sells", () => Open("t8"));
        scenes.Window("market-betting", "The Market's betting room: the tote board and a bet", () => Room(Window_PhobosMarket.Room.Betting));
        scenes.Window("market-slips", "The Market's betting room: the paper slips", () => Room(Window_PhobosMarket.Room.Betting, "Slips"));
        scenes.Window("market-people", "The Market's betting room: who may bet, and how they are", () => Room(Window_PhobosMarket.Room.Betting, "People"));
        scenes.Window("market-colony", "The Market: shares in the colony itself", () => Room(Window_PhobosMarket.Room.Colony));
    }

    static Window_PhobosMarket Room(Window_PhobosMarket.Room room, string side = null)
    {
        Open("t3");
        return new Window_PhobosMarket(new Desk(), "t3", room: room, side: side);
    }

    static Window_PhobosMarket Open(string key)
    {
        typeof(Window_PhobosMarket).Assembly.GetType("Phobos.Radio.UI.MarketHall")!.GetProperty("StillAt")!.SetValue(null, (float?)10f);
        return new Window_PhobosMarket(new Desk(), key);
    }

    sealed class Desk : IMarketDesk
    {
        static readonly string[] Names = { "Evene", "Port Marrow", "Karst", "Low Harrow", "Saltmere", "Anlium", "New Dunwich", "The Long Ford", "Oleander's Rest", "Brack", "Sumer Hold", "Whitewater", "Copper Tor", "Yarra's Bend", "Old Kestrel", "Dry Lake" };
        static readonly string[] Factions = { "Union of Low Valleys", "Salt Compact", "The Harrow League" };
        static readonly Color[] Colours = { new(.35f, .62f, .85f), new(.80f, .55f, .30f), new(.55f, .75f, .40f) };
        static readonly EconomyCause[] Causes = { EconomyCause.GoodHarvest, EconomyCause.Hit, EconomyCause.Frost, EconomyCause.TradeUp, EconomyCause.Stormbound, EconomyCause.War, EconomyCause.None };

        public int Version => 1;
        public string Closed => null;
        public string Date => "8 Septober, 5509";
        public string Turns => "PhobosMarket_Turns".Translate("6 days".Named("TIME")).Resolve();
        public bool HasMap => true;
        public MarketMap Map => null;
        public IBetDesk Bets { get; } = new BetScene();
        public IColonyDesk Colony { get; } = new ColonyScene();

        public IReadOnlyList<MarketLine> Lines() => Names.Select((name, i) => Line(i, name)).Concat(Factions.Select((name, i) => new MarketLine("f" + i, name, name, Colours[i], true)
        {
            Price = 10.4 + i * .3, Change = .006 * (i - 1), Heard = "PhobosMarket_HeardToday".Translate().Resolve(), Why = "PhobosMarket_WhyPapers".Translate().Resolve(), Sold = i == 0,
        })).ToList();

        static MarketLine Line(int i, string name)
        {
            List<double> prices = Prices(i);
            bool old = i % 4 == 3, never = i == 9;
            return new MarketLine("t" + i, name, Factions[i % 3], Colours[i % 3], false)
            {
                Price = never ? null : prices[prices.Count - 1], Change = never ? 0 : prices[prices.Count - 1] / prices[prices.Count - 2] - 1, Old = old || never,
                Heard = (never ? "PhobosMarket_NotHeard".Translate() : old ? "PhobosMarket_HeardOld".Translate("2".Named("COUNT")) : "PhobosMarket_HeardToday".Translate()).Resolve(),
                Cause = Causes[i % Causes.Length], Why = never ? "" : LivingEconomy.CauseText(Causes[i % Causes.Length]), Held = i == 3 ? 62 : i == 5 ? 40 : 0, Frozen = i == 5, Sold = i < 8 && i != 5 && i != 3 || i == 3, Away = i * 3,
            };
        }

        static List<double> Prices(int i)
        {
            var prices = new List<double>();
            double at = 10;
            for (int q = 0; q < 20; q++)
            {
                at = Math.Max(1.5, at + Math.Sin(q * .7 + i * 1.3) * .9 + Math.Cos(q * 1.9 + i) * .7);
                if (q == 12 && i % 3 == 0) at *= .72;
                prices.Add(at);
            }
            return prices;
        }

        public IReadOnlyList<MarketTapeItem> Tape() => Lines().Where(static each => each.Price != null).Take(9).Select(static each => new MarketTapeItem(each.Key,
            "PhobosMarket_TapeWhy".Translate(each.Name.Named("NAME"), MarketWords.Price(each.Price).Named("PRICE"), MarketWords.Move(each.Change).Named("MOVE"), each.Why.Named("WHY")).Resolve(), MarketWords.Way(each.Change))).ToList();

        public MarketSheet Sheet(string key)
        {
            MarketLine line = Lines().First(each => each.Key == key);
            int i = int.Parse(key.Substring(1));
            List<double> prices = Prices(i);
            bool held = line.Held > 0;
            return new MarketSheet(line, prices, prices.Select((_, q) => q == 12 ? EconomyCause.Hit : q % 5 == 4 ? EconomyCause.Frost : q % 3 == 2 ? EconomyCause.GoodHarvest : EconomyCause.None).ToList())
            {
                Now = line.Old ? null : prices[prices.Count - 1] * .97, When = q => "Septober " + (5504 + q / 4), PaidEach = held ? 10.9 : 0, FrozenFor = line.Frozen ? 3 : 0,
                Tiles = new List<KitTile>
                {
                    new("PhobosMarket_TilePrice".Translate(), MarketWords.Price(line.Price), Color.white), new("PhobosMarket_TileYield".Translate(), "1.1%", Color.white),
                    new("PhobosMarket_TileHeld".Translate(), line.Held.ToString(), Color.white), new("PhobosMarket_TileWorth".Translate(), held ? "574" : "-", Color.white),
                    new("PhobosMarket_TilePaidOut".Translate(), held ? "41" : "-", Color.white),
                },
                HeardFirst = i == 3 ? new[] { "PhobosMarket_HeardFrost".Translate("12%".Named("SHARE")).Resolve(), "PhobosMarket_HeardRobbed".Translate("310".Named("SILVER")).Resolve() } : Array.Empty<string>(),
                Sellers = line.Sold ? new[] { new MarketSeller(1, "Port Marrow", 1240, null), new MarketSeller(2, "Karst", 310, null) } : Array.Empty<MarketSeller>(),
                Note = line.Frozen ? "PhobosMarket_NoteHostile".Translate("The Harrow League".Named("FACTION"), "14".Named("SILVER"), "23 days".Named("TIME")).Resolve()
                    : line.Sold ? null : "PhobosMarket_NoteJoin".Translate(line.Name.Named("NAME"), "Copper Tor or Whitewater".Named("TOWNS")).Resolve(),
                Leave = line.Frozen ? ("PhobosMarket_LeaveButton".Translate("40".Named("COUNT"), "188".Named("SILVER")).Resolve(), null) : null,
            };
        }

        public IReadOnlyList<MarketOrderLine> Orders() => new[] { new MarketOrderLine(1, "PhobosMarket_LineBuy".Translate("24".Named("COUNT"), "Karst".Named("NAME")).Resolve()) };

        public OrderSum Sum(string key, int seller, bool buy, int amount) => key == "t3" ? new OrderSum(buy ? amount / 11 : amount, buy ? amount - 6 : amount * 10, amount / 20, null)
            : new OrderSum(23, 247, 11, key == "t5" ? "PhobosMarket_RefusedWar".Translate("Anlium".Named("NAME")).Resolve() : "PhobosMarket_RefusedNoSeller".Translate("Oleander's Rest".Named("NAME")).Resolve());

        public string Place(string key, int seller, bool buy, int amount, float worst) => "";
        public void Cancel(int order) { }
        public string Leave(string key) => "";
    }

    sealed class BetScene : IBetDesk
    {
        public string Closed => null;
        public (string Words, string Flaps) Clock => ("PhobosBet_ClockCloses".Translate().Resolve(), "PhobosBet_ClockFlaps".Translate("3".Named("DAYS"), "14".Named("HOURS")).Resolve());

        static BetLine Line(int id, string kind, string name, string other, string holder, string past, double yes, double no, int mine = 0)
        {
            var f = new BetFigures();
            string Say(string key) => (key + kind).Translate(name.Named("NAME"), other.Named("OTHER"), holder.Named("HOLDER")).Resolve();
            return new BetLine(id, "Port Marrow", Say("PhobosBet_Ask"), Say("PhobosBet_By"), past, yes, no, BetRule.Odds(yes, no, 0, f), BetRule.Odds(no, yes, 0, f)) { Open = true, YoursYes = mine };
        }

        static string Past(int count) => "PhobosBet_Past".Translate(count.ToString().Named("COUNT"), "8".Named("OF")).Resolve();

        public IReadOnlyList<BetLine> Lines() => new[]
        {
            Line(1, "HarvestFails", "Evene", "", "", Past(3), 412, 731, 50), Line(2, "HardTimes", "Low Harrow", "", "", Past(1), 122, 804), Line(3, "BetterThanUsual", "Oleander's Rest", "", "", Past(4), 588, 540),
            Line(4, "Holds", "Karst", "", "Union of Low Valleys", "PhobosBet_PastWar".Translate("78%".Named("PART")).Resolve(), 1204, 311), Line(5, "Peace", "Union of Low Valleys", "The Harrow League", "", "PhobosBet_PastWar".Translate("21%".Named("PART")).Resolve(), 190, 910),
            Line(6, "ColonyLoses", "", "", "", Past(2), 260, 702),
        };

        public IReadOnlyList<BetSlip> Slips()
        {
            string yes = "PhobosBet_Yes".Translate().Resolve(), no = "PhobosBet_No".Translate().Resolve();
            IReadOnlyList<BetLine> lines = Lines();
            return new[]
            {
                new BetSlip(lines[0].Ask, yes, 50, "", -1, 0), new BetSlip(lines[0].Ask, no, 5, "Engie", -1, 0), new BetSlip(lines[3].Ask, yes, 10, "Marisol", -1, 0),
                new BetSlip(lines[1].Ask, no, 100, "", 1, 131), new BetSlip(lines[4].Ask, yes, 5, "Old Benedikt", 0, 0), new BetSlip(lines[2].Ask, no, 5, "Tamsin", 2, 5),
            };
        }

        public IReadOnlyList<BetPerson> People() => new[]
        {
            new BetPerson(1, "Old Benedikt", 10, 14, 235, 2, "Can't leave it alone", false), new BetPerson(2, "Marisol", 10, 40, 95, 1, "Bets more than they meant to", true), new BetPerson(3, "Engie", 5, 12, 20, 0, "", false),
            new BetPerson(4, "Tamsin", 0, 0, 0, 0, "", false), new BetPerson(5, "Hollis", 0, 3, 10, 0, "", false),
        };

        public string Refusal(int id, int silver) => null;
        public int Back(int id, bool yes, int silver)
        {
            BetLine line = Lines().First(each => each.Id == id);
            return (int)(BetRule.Odds(yes ? line.Yes : line.No, yes ? line.No : line.Yes, silver, new BetFigures()) * silver);
        }
        public string Stake(int id, bool yes, int silver) => "";
        public IReadOnlyList<int> Allowances => new BetFigures().allowances;
        public int Allowance { get; set; } = 10;
        public void Bar(int person, bool barred) { }
    }

    sealed class ColonyScene : IColonyDesk
    {
        public string Closed => null;
        public int Shares => 1000;
        public string Warning => null;
        public int Owed => 37;
        public string PayRefusal => null;
        public string Pay() => "";

        public MarketSheet Sheet() => new(new MarketLine("", "House D'thorga", "", Color.white, false) { Price = 21.4, Change = .04 }, new List<double> { 9.2, 11.8, 14.1, 13.2, 16.8, 19.9, 17.4, 20.6 }, Array.Empty<EconomyCause>())
        {
            Now = 21.4, When = q => "Septober " + (5506 + q / 4),
            Tiles = new List<KitTile>
            {
                new("PhobosColony_TilePrice".Translate(), "21.4", Color.white), new("PhobosColony_TileEarns".Translate(), "8560", Color.white), new("PhobosColony_TileOthers".Translate(), "270", Color.white),
                new("PhobosColony_TilePays".Translate(), "58", Color.white), new("PhobosColony_TileOwed".Translate(), "37", Color.white),
            },
        };

        static string Holder(string paid, int payouts, int owed) => "PhobosColony_HolderLine".Translate(paid.Named("PAID"), payouts.ToString().Named("PAYOUTS"), owed.ToString().Named("OWED")).Resolve();
        static string Buyer(int silver, string town) => "PhobosColony_BuyerLine".Translate(silver.ToString().Named("SILVER"), town.Named("TOWN")).Resolve();

        public IReadOnlyList<ColonyPart> Holders() => new[] { new ColonyPart("t1", "Port Marrow", Holder("14.1", 96, 20), 170, new Color(.80f, .55f, .30f)), new ColonyPart("f0", "Union of Low Valleys", Holder("16.8", 41, 17), 100, new Color(.35f, .62f, .85f)) };

        public IReadOnlyList<ColonyPart> Buyers() => new[]
        {
            new ColonyPart("f1", "Salt Compact", Buyer(4210, "Port Marrow"), 196, new Color(.80f, .55f, .30f)), new ColonyPart("t4", "Saltmere", Buyer(1180, "Port Marrow"), 55, new Color(.80f, .55f, .30f)),
            new ColonyPart("t2", "Karst", Buyer(960, "Karst"), 44, new Color(.55f, .75f, .40f)), new ColonyPart("t0", "Evene", Buyer(730, "Port Marrow"), 34, new Color(.35f, .62f, .85f)), new ColonyPart("t6", "New Dunwich", Buyer(310, "Karst"), 14, new Color(.35f, .62f, .85f)),
        };

        public OrderSum ToSell(string buyer, int count) => new(Math.Min(count, 196), (int)(Math.Min(count, 196) * 21.4), 0, null);
        public string Sell(string buyer, int count) => "";
        public OrderSum ToBuyBack(string holder, int count) => new(count, count * 22, 0, null);
        public string BuyBack(string holder, int count) => "";
    }
}

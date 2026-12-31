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
}

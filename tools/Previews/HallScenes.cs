using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Industry.OwnHalls;
using Phobos.Industry.Pits;
using Phobos.Industry.ScaleUp;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>Halls of the colony's own (D'thorga Industry 0.27.0), from made-up figures, since a real hall needs a world. The words are the mod's own.</summary>
public sealed class HallScenes : IScenes
{
    const float Width = WITab_PhobosPit.PageWidth;

    public void Add(SceneList scenes)
    {
        scenes.Part("hall-page", "A tailors' hall at work, with people living there and hired hands", new Vector2(Width, 700f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Working()));
        scenes.Part("hall-page-silent", "A hall with no radio, still being built", new Vector2(Width, 560f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Silent()));
        scenes.Part("hall-ledger", "The Ledger's page with two halls and a pit", new Vector2(980f, 660f), static rect => HallLedger.Draw(rect.ContractedBy(10f), Rows(), 1, new HallLedgerDetail(Working(), Orders()), ""));
        scenes.Part("hall-ledger-town", "The Ledger's page with a hall in a friendly town", new Vector2(980f, 660f), static rect => HallLedger.Draw(rect.ContractedBy(10f), TownRows(), 4, new HallLedgerDetail(InTown(), TownOrders()), ""));
        scenes.Part("hall-ledger-empty", "The Ledger's page before there is a hall or a pit", new Vector2(980f, 300f), static rect => HallLedger.Draw(rect.ContractedBy(10f), new List<HallLedgerRow>(), -1, null,
            Say("LedgerNone", "150 wood and 50 steel".Named("COST"), 12.Named("PLACES"))));
        scenes.Window("works-plans", "Plans drawn from a steel converter, read for a works thirty times its size by a caravan that could build it", static () => new Dialog_PhobosPlans("Steel works", Pilot(), Planned, 30, static () => null));
        scenes.Part("works-page", "A steel works at work, a little short of hands", new Vector2(Width, 720f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), WorksAtWork()));
        scenes.Window("hall-goods", "The choice of what a hall makes", static () => new Dialog_PhobosHallGoods(Say("ChooseTitle", "tailors' hall".Named("HALL")), Goods(), Say("ChooseMore", 6.Named("COUNT"))));
    }

    static string W(string key, params NamedArgument[] with) => ("PhobosGreatWorks_" + key).Translate(with).Resolve();

    static List<PlansLine> Pilot() => new()
    {
        new(W("LineDrawn"), "12th of Jugust, 5506"), new(W("LineWorked"), W("WorkedShare", "83%".Named("SHARE"))), new(W("LineTook"), "48 pig iron and 1.9 liquid oxygen"), new(W("LineMade"), "46 steel"),
        new(W("LinePower"), "140 W"), new(W("LineHands"), W("HoursADay", "2.1".Named("HOURS"))),
    };

    static PlansShown Planned(int size, bool cooled)
    {
        string made = (46.0 * size * (cooled ? 1.0 : 0.941)).ToString("#,0") + " steel", power = (0.14 * size).ToString("0.#") + " kW", people = W("People", 2.Named("COUNT")), cost = "2,310 steel, 1,155 cement, 1,540 limestone blocks and 31 components";
        string title = W(cooled ? "TitleCooled" : "Title", size.Named("SIZE"), "steel converter".Named("PILOT"));
        return new PlansShown(W("Size", size.Named("SIZE")), new List<PlansLine>
        {
            new(W("LineTakes"), "1,440 pig iron and 57 liquid oxygen"), new(W("LineMakes"), made), new(W("LinePower"), power), new(W("LineHands"), people),
            cooled ? new(W("LineHeat"), W("HeatCooled")) : new(W("LineHeat"), W("HeatLost", "5.9%".Named("SHARE")), true), new(W("LineWear"), W("WearEach", 6.Named("COUNT"))),
            new(W("LineCost"), W("CostStages", cost.Named("COST"), 5.Named("STAGES"), 31.Named("DAYS"))),
        }, new List<PlansLine>
        {
            new(W("LineWorth"), W("WorthEach", "37,000".Named("MADE"), "29,800".Named("TAKEN"))), new(W("LineTowns"), W("TownsTake", 9.Named("TOWNS"), "310".Named("COUNT"), "steel".Named("WHAT"), "19,480".Named("MADE"))), new("", W("TooMuch"), true),
        }, W("Sum", title.Named("TITLE"), made.Named("MADE"), power.Named("POWER"), people.Named("PEOPLE"), cost.Named("COST"), 5.Named("STAGES")), true);
    }

    static string Say(string key, params NamedArgument[] with) => ("PhobosHall_" + key).Translate(with).Resolve();

    static string Pit(string key, params NamedArgument[] with) => ("PhobosPit_" + key).Translate(with).Resolve();

    static string T(string tonnes) => Pit("Tonnes", tonnes.Named("COUNT"));

    static string Silver(string count) => Say("Silver", count.Named("COUNT"));

    static PitPagePart Part(string key, params string[] lines) => new(Say("Part" + key), lines.ToList());

    static string Quadrum(string when, int pieces, string made, string used, string paid, string left) =>
        Say("Figures", Say(when).Named("WHEN"), pieces.Named("PIECES"), Silver(made).Named("MADE"), Silver(used).Named("USED"), Silver(paid).Named("PAID"), Silver(left).Named("LEFT"));

    static PitPage Working() => new("Tailors' hall", new List<PitPagePart>
    {
        Part("Making", Say("Makes", "duster".Named("WHAT"), Say("OneIn", "2".Named("DAYS")).Named("PACE")), Say("MadeFrom", "80 cloth".Named("GOODS")), Say("Skill", "Crafting 4".Named("SKILL"))),
        Part("People", Say("Places", 12.Named("PLACES")), Pit("PageHired", 4.Named("COUNT"), 4.Named("WANTED"), 12.Named("MOST")), Pit("PagePurse", 820.Named("SILVER"), "13 days".Named("TIME")),
            Pit("PageLives", 2.Named("COUNT"), "Twik and Agnesh".Named("PEOPLE")), Pit("PageLarder", "31".Named("DAYS"))),
        Part("In", "640 cloth and 90 devilstrand.", Say("BuysLine", 3.Named("DAYS"))),
        Part("Out", "5 dusters.", Say("LineStore", T("0.3").Named("KEPT"), T("8").Named("MOST")), Say("SellsOver", 5.Named("COUNT")) + " " + Say("TownsWant", 14.Named("COUNT"))),
        Part("Silver", Say("SilverGoes", 500.Named("SILVER"), "Port Kell".Named("TOWN")), Quadrum("QuadrumNow", 7, "1,420", "610", "360", "450"), Quadrum("QuadrumLast", 9, "1,830", "790", "430", "610") + " " + Say("FiguresSold", 9.Named("PIECES"), Silver("1,690").Named("SILVER")) + " " + Say("FiguresBought", Silver("540").Named("SILVER")) + " " + Say("FiguresHome", Silver("700").Named("SILVER"))),
    });

    static PitPage WorksAtWork() => new("Steel works", new List<PitPagePart>
    {
        Part("Making", Say("Makes", "steel".Named("WHAT"), Say("PerDay", "1,080".Named("COUNT")).Named("PACE")), W("Title", 30.Named("SIZE"), "steel converter".Named("PILOT")) + ".",
            W("RunDay", "1,440 pig iron and 57 liquid oxygen".Named("GOODS"), "1,299 steel and 210 slag".Named("MADE")), W("FullPower", "4.2 kW".Named("WATTS")), W("WearLine", 6.Named("COUNT"), 9.Named("HERE")), W("TipLine", 10.Named("DAYS"))),
        Part("People", W("Wants", 6.Named("COUNT"), 9.Named("PLACES"), "83%".Named("SHARE")), Pit("PageHired", 4.Named("COUNT"), 6.Named("WANTED"), 4.Named("MOST")), Pit("PagePurse", 420.Named("SILVER"), "7 days".Named("TIME")), Pit("PageLives", 2.Named("COUNT"), "Twik and Agnesh".Named("PEOPLE")), Pit("PageLarder", "31".Named("DAYS"))),
        Part("In", "9,600 pig iron, 380 liquid oxygen and 9 components.", Say("BuysLine", 3.Named("DAYS"))),
        Part("Out", "2,140 steel and 1,900 slag.", Say("LineStore", T("14").Named("KEPT"), T("41").Named("MOST")), Say("SellsOver", 1000.Named("COUNT")) + " " + Say("TownsWantNone")),
        Part("Silver", Quadrum("QuadrumNow", 11900, "22,600", "18,200", "360", "4,040")),
    });

    static PitPage Silent() => new("Foundry", new List<PitPagePart>
    {
        Part("Making", Say("Silent", "2 components and 40 steel".Named("COST")), Say("WhyInputs", Say("LackLike", 40.Named("COUNT"), "steel".Named("WHAT")).Named("GOODS")) + " " + Pit("AsOf", "9 days".Named("AGO")), Say("MadeFrom", "40 steel".Named("GOODS")), Say("KeepsAll"),
            "PhobosSite_Lacks".Translate("the second bay".Named("STAGE"), 3.Named("NUMBER"), 3.Named("ALL"), "0%".Named("DONE"), "350 steel, 6 components".Named("MISSING")).Resolve()),
        Part("People", Say("Places", 6.Named("PLACES")), Pit("PageHiredNone", 4.Named("MOST")), Pit("PageNobodyLives")),
        Part("In", Say("InNone")),
        Part("Out", Say("OutNone"), Say("LineStore", T("0").Named("KEPT"), T("3").Named("MOST"))),
    });

    static PitPage InTown() => new(Say("InTown", "Foundry".Named("HALL"), "Port Kell".Named("TOWN")), new List<PitPagePart>
    {
        Part("Making", Say("Makes", "steel longsword".Named("WHAT"), Say("OneIn", "2".Named("DAYS")).Named("PACE")), Say("MadeFrom", "100 steel".Named("GOODS")), Say("TownPower", "Port Kell".Named("TOWN")),
            Say("TownBuilds", "the second bay".Named("STAGE"), 2.Named("NUMBER"), 2.Named("ALL"), "40%".Named("DONE"))),
        Part("People", Say("Places", 8.Named("PLACES")), Say("PageHiredTown", 8.Named("COUNT"), 8.Named("WANTED"), 8.Named("MOST")), Pit("PagePurse", 1240.Named("SILVER"), "10 days".Named("TIME")), Pit("PageNobodyLives")),
        Part("In", "900 steel."),
        Part("Out", "2 steel longswords.", Say("LineStore", T("0.5").Named("KEPT"), T("3").Named("MOST"))),
        Part("Silver", Say("ShareLine", "Port Kell".Named("TOWN"), "22%".Named("SHARE")), Quadrum("QuadrumLast", 9, "2,830", "990", "1,030", "810") + " " + Say("FiguresShare", Silver("178").Named("SILVER"))),
    });

    static List<HallLedgerRow> TownRows() => Rows().Append(new HallLedgerRow(4, Say("InTown", "Foundry".Named("HALL"), "Port Kell".Named("TOWN")), Say("Makes", "steel longsword".Named("WHAT"), Say("OneIn", "2".Named("DAYS")).Named("PACE")), true)).ToList();

    static List<HallLedgerOrder> TownOrders()
    {
        List<HallLedgerOrder> orders = Orders();
        orders.Insert(3, new(Say("Share"), "", null, Nothing));
        orders.InsertRange(6, new HallLedgerOrder[] { new(Pit("Out"), "", null, Nothing), new(Say("Sale"), "", Say("SaleUnfinished"), Nothing), new(Say("Down"), "", null, Nothing) });
        return orders;
    }

    static List<HallLedgerRow> Rows() => new()
    {
        new(1, Far("Tailors' hall", "12 km"), Say("Makes", "duster".Named("WHAT"), Say("OneIn", "2".Named("DAYS")).Named("PACE")), true),
        new(2, Far("Foundry", "31 km"), Say("WhyInputs", Say("LackLike", 40.Named("COUNT"), "steel".Named("WHAT")).Named("GOODS")), false),
        new(3, Far("Brown coal pit", "18 km"), Pit("PageNow", T("3.8").Named("TONNES")), true),
    };

    static string Far(string hall, string far) => Say("FarFrom", hall.Named("HALL"), far.Named("FAR"), "Amber Eyrie".Named("HOME"));

    static List<HallLedgerOrder> Orders() => new()
    {
        new(Say("Good"), "", null, Nothing), new(Say("Keep"), "", null, Nothing), new(Say("Trade"), "", null, Nothing), new(Say("Close"), "", null, Nothing), new(Pit("Hire"), "", null, Nothing), new(Say("Show"), "", null, Nothing),
    };

    static void Nothing() { }

    static List<HallGoodRow> Goods() => new()
    {
        new(null, "Duster", "80 cloth", Say("OneIn", "2".Named("DAYS")), "Crafting 4", true, null, Say("TownsTake", 12.Named("COUNT"))),
        new(null, "Parka", "80 cloth", Say("OneIn", "2".Named("DAYS")), "Crafting 4", false, null, Say("TownsTakeNone")),
        new(null, "Button-down shirt", "45 cloth", Say("PerDay", "1.1".Named("COUNT")), null, false, null, Say("TownsTake", 31.Named("COUNT"))),
        new(null, "Flak vest", "60 steel, 30 cloth and 1 component", Say("OneIn", "3".Named("DAYS")), "Crafting 6, " + Say("NeedsPower"), false, null, Say("TownsTakeNone")),
        new(null, "Tribalwear", "60 cloth", Say("PerDay", "1.4".Named("COUNT")), null, false, null, Say("TownsTake", 8.Named("COUNT"))),
    };
}

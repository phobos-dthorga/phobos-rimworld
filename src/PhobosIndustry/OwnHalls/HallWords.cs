using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Framework.PowerLines;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>What is said of a hall of the colony's own (D'thorga Industry 0.27.0): its lines, its page and its reasons. Words only: nothing here changes a hall. Shares a pit's words for weights and times.</summary>
static class HallWords
{
    public static string Weight(double kilograms) => PitWords.Tonnes(kilograms);
    public static string Goods(IEnumerable<ThingDefCountClass> goods) => PitWords.Goods(goods);

    /// <summary>So many pieces a day, in figures that mean something: "3 a day", "one in 4 days".</summary>
    public static string PerDay(double pieces) => pieces <= 0.0 ? "PhobosHall_PerDayNone".Translate().Resolve()
        : pieces < 0.95 ? "PhobosHall_OneIn".Translate(Math.Max(1.0, Math.Round(1.0 / pieces)).ToString("0").Named("DAYS")).Resolve()
        : "PhobosHall_PerDay".Translate(pieces.ToString(pieces < 10.0 ? "0.#" : "#,0").Named("COUNT")).Resolve();

    static string Silver(double silver) => "PhobosHall_Silver".Translate(silver.ToString("#,0").Named("COUNT")).Resolve();

    static string Piles(IEnumerable<HallPile> piles) => piles.OrderByDescending(static pile => pile.Worth).Select(static pile => pile.count + " " + pile.Name).ToCommaList(useAnd: true);

    /// <summary>What a good is made from, by the cheapest of every choice: "40 steel".</summary>
    public static string Takes(HallWork work) => HallStoreRule.Cheapest(work.Ingredients) is not { } batch ? "" : batch.Takes.GroupBy(static take => take.Good)
        .Select(static same => same.Sum(static take => take.Each) + " " + (DefDatabase<ThingDef>.GetNamedSilentFail(same.Key)?.label ?? same.Key)).ToCommaList(useAnd: true);

    /// <summary>What lacks for a batch: each ingredient there is too little of, by the cheapest it could be.</summary>
    static string Lacks(WorldObject_PhobosHall hall, HallWork work)
    {
        var lacks = new List<string>();
        foreach (IReadOnlyList<HallNeed> options in work.Ingredients)
            if (HallStoreRule.Pick(new[] { options }, hall.Store.Count) == null && HallStoreRule.Cheapest(new[] { options }) is { } want)
                lacks.Add((options.Count > 1 ? "PhobosHall_LackLike" : "PhobosHall_LackOne").Translate(want.Takes[0].Each.Named("COUNT"), DefDatabase<ThingDef>.GetNamed(want.Takes[0].Good).label.Named("WHAT")).Resolve());
        return lacks.Count == 0 ? Takes(work) : lacks.ToCommaList(useAnd: true);
    }

    /// <summary>Why it stands still, as a sentence with what would mend it.</summary>
    public static string Why(WorldObject_PhobosHall hall, HallStop stop) => stop switch
    {
        HallStop.War => "PhobosHall_WhyWar".Translate((hall.Landlord?.Name ?? "PhobosHall_Somebody".Translate().Resolve()).Named("FACTION")).Resolve(),
        HallStop.Unknown => "PhobosHall_WhyUnknown".Translate().Resolve(),
        HallStop.Off => "PhobosHall_WhyOff".Translate().Resolve(),
        HallStop.Building => (hall.IsWorks ? "PhobosGreatWorks_WhyBuilding" : "PhobosHall_WhyBuilding").Translate().Resolve(),
        HallStop.Refit => "PhobosGreatWorks_RefitNow".Translate(hall.RefitLeft.Named("DAYS")).Resolve(),
        HallStop.Parts => "PhobosGreatWorks_WhyParts".Translate().Resolve(),
        HallStop.NoGood => "PhobosHall_WhyNoGood".Translate().Resolve(),
        HallStop.Food => "PhobosHall_WhyFood".Translate().Resolve(),
        HallStop.Pay when hall.Arrears => hall.ShareLine() ?? "",
        HallStop.Pay => "PhobosHall_WhyPay".Translate().Resolve(),
        HallStop.Nobody => "PhobosHall_WhyNobody".Translate().Resolve(),
        HallStop.Skill => "PhobosHall_WhySkill".Translate((hall.Work?.SkillText ?? "").Named("SKILL")).Resolve(),
        HallStop.Power => "PhobosHall_WhyPower".Translate(LineText.Watts(hall.WantsFromLines).Named("WATTS")).Resolve(),
        HallStop.Inputs when hall.Work is { Design: not null } run => (run.Days == 1 ? "PhobosGreatWorks_WhyInputsDay".Translate(Lacks(hall, run).Named("GOODS")) : "PhobosGreatWorks_WhyInputs".Translate(Lacks(hall, run).Named("GOODS"), run.Days.Named("DAYS"))).Resolve(),
        HallStop.Inputs => "PhobosHall_WhyInputs".Translate((hall.Work is { } work ? Lacks(hall, work) : "").Named("GOODS")).Resolve(),
        HallStop.Room => "PhobosHall_WhyRoom".Translate().Resolve(),
        HallStop.Enough when hall.Sells => "PhobosHall_WhyNoBuyer".Translate(hall.Store.CountAll(hall.Work?.Makes ?? ThingDefOf.Silver).Named("COUNT")).Resolve(),
        HallStop.Enough => "PhobosHall_WhyEnough".Translate(hall.Keep.Named("COUNT")).Resolve(),
        _ => "",
    };

    static string Since(int? since) => since is not { } at ? "" : " " + (at < 0 ? "PhobosPit_NeverHeard".Translate() : "PhobosPit_AsOf".Translate((Find.TickManager.TicksGame - at).ToStringTicksToPeriod(allowSeconds: false).Named("AGO"))).Resolve();

    /// <summary>One line on how it does: what it makes and how fast, or why it stands still.</summary>
    public static string Doing(WorldObject_PhobosHall hall)
    {
        HallKnown known = hall.Known;
        if (known.Stop != HallStop.None) return Why(hall, known.Stop) + Since(known.Since);
        if (hall.Work is not { } work) return "";
        return "PhobosHall_Makes".Translate(work.Makes.label.Named("WHAT"), (known.Since == null ? PerDay(hall.PerDay(work)) : PerDay(known.Lately)).Named("PACE")).Resolve() + Since(known.Since);
    }

    /// <summary>The short lines of its pane.</summary>
    public static IEnumerable<string> Lines(WorldObject_PhobosHall hall)
    {
        HallKnown known = hall.Known;
        if (hall.Places > 0 || known.Stop is not HallStop.Building) yield return Doing(hall);
        if (hall.Holds <= 0.0) yield break;
        yield return "PhobosHall_LineStore".Translate(Weight(known.Store.Kilograms).Named("KEPT"), Weight(hall.Holds).Named("MOST")).Resolve() + Since(known.Since);
    }

    /// <summary>The parts of its page: what it makes, who works there, goods in, goods out and the silver.</summary>
    public static PitPage Page(WorldObject_PhobosHall hall)
    {
        HallKnown known = hall.Known;
        HallWork? work = hall.Work;
        string since = Since(known.Since);
        var parts = new List<PitPagePart>();
        void Part(string heading, params string?[] lines)
        {
            List<string> said = lines.Where(static line => !line.NullOrEmpty()).Select(static line => line!).ToList();
            if (said.Count > 0) parts.Add(new PitPagePart(heading, said));
        }

        string? silent = known.Since == null ? null : "PhobosHall_Silent".Translate(Goods(hall.Hall.radioCost).Named("COST")).Resolve();
        string? stage = hall.Build.Finished ? null : hall.BuildingLine;
        string? keeps = work == null || hall.Sells ? null : hall.Keep > 0 ? "PhobosHall_KeepsUpTo".Translate(hall.Keep.Named("COUNT")).Resolve() : "PhobosHall_KeepsAll".Translate().Resolve();
        string? watts = work is not { WattsEach: > 0f } ? null : hall.PoweredByTown ? "PhobosHall_TownPower".Translate(hall.TownName.Named("TOWN")).Resolve()
            : "PhobosHall_Power".Translate(LineText.Watts(work.WattsEach).Named("WATTS")).Resolve();
        if (hall.IsWorks) Part("PhobosHall_PartMaking".Translate().Resolve(), hall.WorksLines().Prepend(Doing(hall)).Prepend(silent).Append(keeps).Append(stage).ToArray());
        else Part("PhobosHall_PartMaking".Translate().Resolve(), silent, Doing(hall), work == null ? null : "PhobosHall_MadeFrom".Translate(Takes(work).Named("GOODS")).Resolve(),
            work?.SkillText is { } asks ? "PhobosHall_Skill".Translate(asks.Named("SKILL")).Resolve() : null, watts, keeps, stage);

        List<string> people = hall.People.Lines();
        if (hall.Places > 0) people.Insert(0, hall.WorksPeople() ?? "PhobosHall_Places".Translate(hall.Places.Named("PLACES")).Resolve());
        Part("PhobosHall_PartPeople".Translate().Resolve(), people.ToArray());

        List<HallPile> goodsIn = known.Store.Piles.Where(pile => pile.stuff == null && work?.Uses(pile.good) == true).ToList();
        if (hall.Holds > 0.0)
        {
            Part("PhobosHall_PartIn".Translate().Resolve(), goodsIn.Count == 0 ? "PhobosHall_InNone".Translate().Resolve() : Piles(goodsIn) + "." + since, hall.Buys ? "PhobosHall_BuysLine".Translate(hall.Hall.buyDays.Named("DAYS")).Resolve() : null);
            List<HallPile> goodsOut = known.Store.Piles.Except(goodsIn).ToList();
            Part("PhobosHall_PartOut".Translate().Resolve(), goodsOut.Count == 0 ? "PhobosHall_OutNone".Translate().Resolve() : Piles(goodsOut) + "." + since,
                "PhobosHall_LineStore".Translate(Weight(known.Store.Kilograms).Named("KEPT"), Weight(hall.Holds).Named("MOST")).Resolve(), work != null && hall.Sells ? SellsLine(hall) : null);
        }
        if (hall.Quadrums.Count > 0 && known.Since == null) Part("PhobosHall_PartSilver".Translate().Resolve(), hall.Quadrums.Reverse().Select(static quadrum => Quadrum(quadrum)).Prepend(SilverLine(hall)).Prepend(hall.ShareLine()).ToArray());
        return new PitPage(hall.LabelCap, parts);
    }

    /// <summary>What it sells, and how many more towns would take: "Towns near would take 14 more this quadrum".</summary>
    static string SellsLine(WorldObject_PhobosHall hall) => (hall.Keep > 0 ? "PhobosHall_SellsOver" : "PhobosHall_SellsAll").Translate(hall.Keep.Named("COUNT")).Resolve() + " " + (TownTrade.Refusal
        ?? (hall.TownsWant > 0 ? "PhobosHall_TownsWant".Translate(hall.TownsWant.Named("COUNT")) : "PhobosHall_TownsWantNone".Translate()).Resolve());

    /// <summary>Where its silver goes, where any of it is to go anywhere.</summary>
    static string? SilverLine(WorldObject_PhobosHall hall) => hall.KeepSilver < 0 ? null : TownTrade.AccountNear(hall.Tile) is { } account
        ? "PhobosHall_SilverGoes".Translate(hall.KeepSilver.Named("SILVER"), account.townName.Named("TOWN")).Resolve() : "PhobosHall_SilverNoAccount".Translate().Resolve().CapitalizeFirst() + ".";

    /// <summary>A quadrum's figures: "This quadrum: 14 made, worth 980 silver, from goods worth 540; 120 paid. 320 left."</summary>
    static string Quadrum(HallQuadrum quadrum)
    {
        int ago = Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum - quadrum.quadrum;
        string when = ago <= 0 ? "PhobosHall_QuadrumNow".Translate().Resolve() : ago == 1 ? "PhobosHall_QuadrumLast".Translate().Resolve() : "PhobosHall_QuadrumsAgo".Translate(ago.Named("COUNT")).Resolve();
        return "PhobosHall_Figures".Translate(when.Named("WHEN"), quadrum.pieces.Named("PIECES"), Silver(quadrum.made).Named("MADE"), Silver(quadrum.used).Named("USED"), Silver(quadrum.paid).Named("PAID"), Silver(quadrum.Left).Named("LEFT")).Resolve()
            + (quadrum.sold > 0 ? " " + "PhobosHall_FiguresSold".Translate(quadrum.sold.Named("PIECES"), Silver(quadrum.soldFor).Named("SILVER")).Resolve() : "")
            + (quadrum.bought > 0 ? " " + "PhobosHall_FiguresBought".Translate(Silver(quadrum.bought).Named("SILVER")).Resolve() : "")
            + (quadrum.share > 0 ? " " + "PhobosHall_FiguresShare".Translate(Silver(quadrum.share).Named("SILVER")).Resolve() : "")
            + (quadrum.sentHome > 0 ? " " + "PhobosHall_FiguresHome".Translate(Silver(quadrum.sentHome).Named("SILVER")).Resolve() : "");
    }
}

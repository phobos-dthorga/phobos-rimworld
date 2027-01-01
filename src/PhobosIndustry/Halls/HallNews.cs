using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.Trade;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Halls;

/// <summary>A choice of a town's that its page and the world map tell of (0.5.0): a hall's, or a place's on its own land.</summary>
interface ITownWork
{
    /// <summary>Whether towns may take it at all now, so that what they lack for it is worth saying.</summary>
    bool On { get; }

    /// <summary>The work afoot, as a line: what, at which stage, and why. Null for nothing to say.</summary>
    string? Working(PhobosInitiativeWork work, string stage);
}

/// <summary>The words of a reason that halls and places share (0.5.0): what a town has, who wants what it would give, and the player's gifts.</summary>
static class TownWorkWords
{
    /// <summary>"It has hides to spare, and Bonna wants more leather": <paramref name="has"/>, and who is short of the family; the town itself for no buyer.</summary>
    public static string Both(string has, string family, string buyerKey)
    {
        NamedArgument goods = WorldIndustry.FamilyLabel(family).Named("GOODS");
        Settlement? buyer = buyerKey.NullOrEmpty() ? null : WorldIndustry.SettlementOf(buyerKey);
        // A town the colony never heard of is not named (AL5).
        string wants = buyerKey.NullOrEmpty() ? "PhobosIndustry_WhyOwnShort".Translate(goods).Resolve()
            : buyer != null && LivingEconomy.Known(buyer) ? "PhobosIndustry_WhyBuyer".Translate(buyer.LabelCap.Named("TOWN"), goods).Resolve()
            : "PhobosIndustry_WhyNeighbour".Translate(goods).Resolve();
        return "PhobosIndustry_WhyBoth".Translate(has.Named("HAS"), wants.Named("WANTS")).Resolve();
    }

    /// <summary>The words added to a reason when the town could not have paid without the player's gifts (IN8).</summary>
    public static string Gift(Settlement town, int cost) =>
        TownPurses.NeedsGift(town, cost) ? "PhobosIndustry_WhyGift".Translate(Faction.OfPlayer.Name.Named("COLONY")).Resolve() : "";
}

/// <summary>
/// What is said of towns' halls (world industry IN5 and IN46, slice 3 piece 5): the news of one opening, growing, slowing or closing, each with its reason;
/// the lines the Ledger's Industry page shows for a town; and the one line the world map gives. Words only: nothing here changes a hall.
/// </summary>
static class HallNews
{
    public static string SizeLabel(HallSize size) => size switch
    {
        HallSize.Large => "PhobosIndustry_SizeLarge".Translate().Resolve(),
        HallSize.Medium => "PhobosIndustry_SizeMedium".Translate().Resolve(),
        _ => "PhobosIndustry_SizeSmall".Translate().Resolve(),
    };

    static NamedArgument Hall(TownHall hall) => PhobosHallKindDef.LabelOf(hall.State.Kind).Named("HALL");
    static NamedArgument Town(Settlement town) => town.LabelCap.Named("TOWN");

    /// <summary>The worth of a hall's goods a quadrum: how large a story it is.</summary>
    static double Worth(TownHall hall) => PhobosHallKindDef.Of(hall.State.Kind)?.GoodsAt(hall.State.Size) ?? 0.0;

    static void Tell(Settlement town, TownHall hall, GazetteKind kind, string sentence, string variant)
    {
        bool told = TownWorksNews.Tell(town, kind, sentence, Worth(hall));
        if (Seen.Wants("industry.hall", null, variant))
            Seen.Note("industry.hall", null, town.LabelCap + ": " + sentence, variant, new[] { new KeyValuePair<string, double>("told", told ? 1 : 0) });
        // A gift of the player's paid for part of it: the reason names them (IN8).
        if (Seen.Wants("industry.gift-helped") && sentence.Contains("PhobosIndustry_WhyGift".Translate(Faction.OfPlayer.Name.Named("COLONY")).Resolve()))
            Seen.Note("industry.gift-helped", null, town.LabelCap + ": " + sentence, variant);
    }

    public static void Opened(Settlement town, TownHall hall)
    {
        string label = Find.ActiveLanguageWorker.WithIndefiniteArticle(PhobosHallKindDef.LabelOf(hall.State.Kind));
        Tell(town, hall, GazetteKind.HallOpened, "PhobosIndustry_NewsOpened".Translate(Town(town), label.Named("HALL"), hall.Why.Named("REASON")).Resolve(), "opened");
    }

    public static void Grew(Settlement town, TownHall hall, string why) => Tell(town, hall, GazetteKind.HallGrew,
        "PhobosIndustry_NewsGrew".Translate(Town(town), Hall(hall), SizeLabel(hall.State.Size).Named("SIZE"), why.Named("REASON")).Resolve(), "grew");

    public static void Closed(Settlement town, TownHall hall, string why, string variant) => Tell(town, hall, GazetteKind.HallClosed,
        "PhobosIndustry_NewsClosed".Translate(Town(town), Hall(hall), why.Named("REASON")).Resolve(), "closed, " + variant);

    public static void Slowed(Settlement town, TownHall hall) => Tell(town, hall, GazetteKind.HallShort,
        "PhobosIndustry_NewsSlowed".Translate(Town(town), Hall(hall), Share(hall).Named("SHARE"), Lack(town, hall).Named("REASON")).Resolve(), "slowed");

    static string Share(TownHall hall) => ((float)(hall.State.LastMet ?? 0.0)).ToStringPercent();

    /// <summary>What a hall is short of, and since whose deal broke, where one did (IN15).</summary>
    static string Lack(Settlement town, TownHall hall)
    {
        if (hall.State.Lacks.Length == 0) return "PhobosIndustry_WhyIdle".Translate().Resolve();
        NamedArgument input = WorldIndustry.FamilyLabel(hall.State.Lacks).Named("INPUT");
        return WorldIndustry.BrokeWith(town, hall.State.Lacks) is { } seller && LivingEconomy.Known(seller)
            ? "PhobosIndustry_LackSince".Translate(input, seller.LabelCap.Named("SELLER")).Resolve() : "PhobosIndustry_Lack".Translate(input).Resolve();
    }

    /// <summary>How a hall does now: new, in full, or at the share it got its inputs, with what it lacks.</summary>
    static string Doing(Settlement town, TownHall hall) => hall.State.LastMet is not { } met ? "PhobosIndustry_HallNew".Translate().Resolve()
        : met >= 0.995 ? "PhobosIndustry_HallFull".Translate().Resolve()
        : "PhobosIndustry_HallShort".Translate(Share(hall).Named("SHARE"), Lack(town, hall).Named("REASON")).Resolve();

    /// <summary>What a town is at work on, with its stage and reason; null for nothing.</summary>
    static string? Working(PhobosInitiativeBook? book)
    {
        if (book?.work is not { Def: { } def } work || def.Worker is not ITownWork own || def.StageIndex(work.stage) is not (>= 0 and int at)) return null;
        return own.Working(work, def.stages[at].label);
    }

    /// <summary>What a town would do and cannot, with the silver it is short; null for nothing.</summary>
    static string? Cannot(PhobosInitiativeBook? book)
    {
        if (book == null || book.whyNot.Length == 0 || InitiativePace.Current == InitiativePaceKind.Off || DefDatabase<PhobosInitiativeDef>.GetNamedSilentFail(book.whyNotChoice)?.Worker is not ITownWork { On: true }) return null;
        return (book.shortBy > 0 ? "PhobosIndustry_CannotShort".Translate(book.whyNot.Named("WHAT"), ((float)book.shortBy).ToStringMoney().Named("SILVER"))
            : "PhobosIndustry_Cannot".Translate(book.whyNot.Named("WHAT"))).Resolve();
    }

    // The words last made for a page and for the map, with the town and the moment. Both are asked for every frame they show, and change a few times a
    // quadrum, so they are made again once a second at most. Not saved.
    const float KeepSeconds = 1f;
    static int pageTown = -1, mapTown = -1;
    static float pageAt, mapAt;
    static IReadOnlyList<string> pageLines = new List<string>();
    static string? mapLine;

    public static void NewGame() => (pageTown, mapTown) = (-1, -1);

    public static IReadOnlyList<string> Lines(Settlement town)
    {
        float now = Time.realtimeSinceStartup;
        if (pageTown == town.ID && now - pageAt < KeepSeconds) return pageLines;
        (pageTown, pageAt) = (town.ID, now);
        return pageLines = MakeLines(town);
    }

    public static string? MapLine(Settlement town)
    {
        float now = Time.realtimeSinceStartup;
        if (mapTown == town.ID && now - mapAt < KeepSeconds) return mapLine;
        (mapTown, mapAt) = (town.ID, now);
        return mapLine = MakeMapLine(town);
    }

    /// <summary>The shop a hall sells from, where a mod gives its kind one (0.11.0: a shipyard's); null for most.</summary>
    static PhobosTownShopDef? SellsAt(Settlement town, TownHall hall)
    {
        string? family = PhobosHallKindDef.Of(hall.State.Kind)?.Family;
        return TownShops.ShopDefs.FirstOrDefault(shop => shop.hallMaking == family && shop.KeptAt(town));
    }

    /// <summary>The page's lines: each hall with its size, how it does and why it opened; each place on the world map likewise; the work afoot; what it would do and cannot.</summary>
    static IReadOnlyList<string> MakeLines(Settlement town)
    {
        var lines = new List<string>();
        foreach (TownHall hall in GameComponent_PhobosHalls.Current?.Of(town.ID) ?? new List<TownHall>())
        {
            lines.Add("PhobosIndustry_PageHall".Translate(PhobosHallKindDef.LabelOf(hall.State.Kind).CapitalizeFirst().Named("HALL"), SizeLabel(hall.State.Size).Named("SIZE"),
                Doing(town, hall).Named("DOING")).Resolve());
            if (hall.Why.Length > 0) lines.Add("PhobosIndustry_PageWhy".Translate(hall.Why.Named("REASON")).Resolve());
            if (SellsAt(town, hall) is { } shop) lines.Add("PhobosIndustry_PageSells".Translate(shop.label.Named("SHOP")).Resolve());
        }
        OwnHalls.TownHalls.PageLines(town, lines);
        Places.PlaceWords.PageLines(town, lines);
        if (Places.SmokeWords.Page(town) is { } smoke) lines.Add(smoke);
        PhobosInitiativeBook? book = GameComponent_PhobosInitiatives.Current?.BookOf(town.ID);
        if (Working(book) is { } work) lines.Add(work);
        else if (Cannot(book) is { } cannot)
        {
            lines.Add(cannot);
            string about = DefDatabase<PhobosInitiativeDef>.GetNamedSilentFail(book!.whyNotChoice)?.Worker is HallWorker ? "" : "place, ";
            if (Seen.Wants("industry.why-not", null, about + (book.shortBy > 0 ? "silver" : "goods")))
                Seen.Note("industry.why-not", null, town.LabelCap + ": " + cannot, about + (book.shortBy > 0 ? "silver" : "goods"),
                    new[] { new KeyValuePair<string, double>("short", book.shortBy) });
        }
        return lines;
    }

    /// <summary>The world map's one line: the work afoot, else its largest hall, else what it would do and cannot.</summary>
    static string? MakeMapLine(Settlement town)
    {
        PhobosInitiativeBook? book = GameComponent_PhobosInitiatives.Current?.BookOf(town.ID);
        string? line = Working(book);
        if (line == null)
        {
            TownHall? largest = null;
            foreach (TownHall hall in GameComponent_PhobosHalls.Current?.Of(town.ID) ?? new List<TownHall>())
                if (largest == null || hall.State.Size > largest.State.Size) largest = hall;
            line = largest == null ? Cannot(book)
                : largest.State.LastMet is < 0.995
                    ? "PhobosIndustry_MapShort".Translate(Hall(largest), Share(largest).Named("SHARE"), Lack(town, largest).Named("REASON")).Resolve()
                    : "PhobosIndustry_MapHall".Translate(Hall(largest), SizeLabel(largest.State.Size).Named("SIZE"), largest.Why.Named("REASON")).Resolve();
        }
        if (line != null && Seen.Wants("industry.map-line", null)) Seen.Note("industry.map-line", null, town.LabelCap + ": " + line);
        return line;
    }
}

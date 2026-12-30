using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using static Phobos.Framework.WorldLines.WorldLineCards;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// Every power line of the colony's in one window (Framework 0.455.0; docs/development/remote-power.md): what each home sends or takes, each line with what goes into it and what is lost, the towns that buy power or
/// would, and those to be asked for leave. Presentation only. Read again when something changes, and at most every 250 ticks.
/// </summary>
public class Window_PhobosPowerLines : KitPanel
{
    /// <summary>How far from a home or a line a town is still listed as one that would buy, and how many are.</summary>
    const float OfferTiles = 40f;
    const int MostOffers = 8;

    readonly KitScroll scroll = new();
    int readTick = -99999, readVersion = -1;
    List<PowerRun> runs = new();
    List<(Settlement Town, float Tiles)> buyers = new();
    List<(Settlement Town, int Price, string? Refusal)> asks = new();

    Window_PhobosPowerLines()
    {
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(780f, 700f);

    public static void Open() => Open(new Window_PhobosPowerLines());

    protected override string Title => "PhobosLine_Title".Translate();

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) { Close(); return; }
        Draw(lines, body);
    }

    void Read(WorldComponent_PhobosPowerLines lines)
    {
        int now = Find.TickManager.TicksGame;
        if (readVersion == lines.Version && now >= readTick && now - readTick < WorldComponent_PhobosPowerLines.Step) return;
        (readTick, readVersion) = (now, lines.Version);
        runs = lines.Runs().OrderBy(static run => run.Fallen == 0).ThenBy(static run => run.Built).ThenByDescending(static run => run.Into).ToList();
        asks = PowerTowns.ToAsk(lines).Select(town => (town, PowerTowns.LeavePrice(town, lines.Works.All), PowerTowns.LeaveRefusal(lines, town))).ToList();
        List<PlanetTile> ends = lines.Transformers.Select(static one => one.Tile).Concat(lines.Spans.SelectMany(static span => new[] { span.a, span.b })).Distinct().ToList();
        buyers = Find.WorldObjects.Settlements.Where(town => PowerTowns.Buys(town) && PowerTowns.ContractOf(lines, town) == null)
            .Select(town => (town, ends.Select(end => WorldPlaces.TilesApart(end, town.Tile)).DefaultIfEmpty(float.PositiveInfinity).Min())).Where(static one => one.Item2 <= OfferTiles)
            .OrderBy(static one => one.Item2).Take(MostOffers).ToList();
    }

    void Draw(WorldComponent_PhobosPowerLines lines, Rect inRect)
    {
        Read(lines);
        Rect view = scroll.Begin(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - CloseButSize.y - 8f));
        float y = 0f, width = view.width;
        List<CompPhobosTransformer> homes = lines.Transformers.ToList();
        y = Section(y, width, "PhobosLine_SectionHomes", homes.Count, "PhobosLine_NoHomes");
        foreach (CompPhobosTransformer home in homes) y = HomeRow(home, width, y);
        if (lines.Stations.Count + lines.MakersBeside.Count > 0)
        {
            y = Section(y + CardGap, width, "PhobosLine_SectionStations", lines.Stations.Count + lines.MakersBeside.Count, null);
            foreach (WorldObject_PhobosPowerStation station in lines.Stations) y = StationRow(station, width, y);
            foreach (IPhobosPowerMaker maker in lines.MakersBeside) y = MakerRow(maker, width, y);
        }
        if (asks.Count > 0)
        {
            y = Section(y + CardGap, width, "PhobosLine_SectionAsk", asks.Count, null);
            foreach ((Settlement town, int price, string? refusal) in asks) y = AskRow(lines, town, price, refusal, width, y);
        }
        y = Section(y + CardGap, width, "PhobosLine_SectionLines", runs.Count, "PhobosLine_NoLines");
        foreach (PowerRun run in runs) y = RunCard(lines, run, width, y);
        if (lines.Contracts.Count > 0)
        {
            y = Section(y + CardGap, width, "PhobosLine_SectionContracts", lines.Contracts.Count, null);
            foreach (PowerContract contract in lines.Contracts.ToList()) y = ContractCard(lines, contract, width, y);
        }
        y = Section(y + CardGap, width, "PhobosLine_SectionBuyers", buyers.Count, "PhobosLine_NoBuyers");
        foreach ((Settlement town, float tiles) in buyers) y = BuyerRow(lines, town, tiles, width, y);
        scroll.End(y + 8f);
    }

    static float Section(float y, float width, string key, int count, string? none)
    {
        y = KitRows.SectionBar(y, width, LineTextures.Window, key.Translate(), count.ToString());
        return count > 0 || none == null ? y : y + KitText.Empty(new Rect(4f, y, width - 8f, RowHeight), none.Translate());
    }

    /// <summary>A row's words, and under them, when a button of the row is refused, its reason (the kit's "words beside the button").</summary>
    static void WordsAndReason(float x, float y, float width, string text, string? refusal)
    {
        if (refusal == null)
        {
            Words(x, y, width, RowHeight, text);
            return;
        }
        Words(x, y, width, RowHeight - 14f, text);
        KitButtons.Reason(new Rect(x, y + RowHeight - 18f, width, 16f), refusal);
    }

    static float HomeRow(CompPhobosTransformer home, float width, float y)
    {
        bool short_ = home.mode == TransformerMode.Send && (home.Held || !home.PowerOn);
        Rect row = Row(y, width, RowHeight, home.mode == TransformerMode.Off ? PhobosWidgets.Off : short_ ? PhobosWidgets.Caution : PhobosWidgets.Good);
        string what = home.mode switch
        {
            TransformerMode.Off => "PhobosLine_StateOff".Translate().Resolve(),
            TransformerMode.Take => "PhobosLine_StateTakes".Translate(LineText.Watts(home.Flow).Named("WATTS"), LineText.Watts(home.watts).Named("SET")).Resolve(),
            _ when home.Held => "PhobosLine_StateHeld".Translate(home.keep.ToStringPercent().Named("SHARE")).Resolve(),
            _ when !home.PowerOn => "PhobosLine_StateNoPower".Translate(LineText.Watts(-home.Flow).Named("WATTS")).Resolve(),
            _ => "PhobosLine_StateSends".Translate(LineText.Watts(-home.Flow).Named("WATTS"), LineText.Watts(home.watts).Named("SET")).Resolve(),
        };
        Words(12f, y, 190f, RowHeight, home.parent.MapHeld?.Parent?.LabelCap ?? home.parent.LabelCap);
        Words(210f, y, width - 220f, RowHeight, what);
        TooltipHandler.TipRegion(row, what);
        if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(home.parent);
        return y + RowHeight + Gap;
    }

    static float StationRow(WorldObject_PhobosPowerStation station, float width, float y)
    {
        bool makes = station.Build.Standing is { makes: > 0f };
        Rect row = Row(y, width, RowHeight, !makes ? PhobosWidgets.Off : station.sends > 0f ? PhobosWidgets.Good : PhobosWidgets.Caution);
        string what = makes ? "PhobosLine_StationMakes".Translate(LineText.Watts(station.Watts).Named("WATTS"), LineText.Watts(station.sends).Named("SENT")).Resolve()
            : "PhobosLine_StationBuilding".Translate((station.Build.Done + 1).Named("NUMBER"), station.Kind.stages.Count.Named("ALL")).Resolve();
        Words(12f, y, 190f, RowHeight, station.LabelCap);
        Words(210f, y, width - 220f, RowHeight, what);
        TooltipHandler.TipRegion(row, station.GetInspectString());
        if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(station);
        return y + RowHeight + Gap;
    }

    static float MakerRow(IPhobosPowerMaker maker, float width, float y)
    {
        Rect row = Row(y, width, RowHeight, maker.PowerWatts <= 0f ? PhobosWidgets.Off : maker.PowerSends > 0f ? PhobosWidgets.Good : PhobosWidgets.Caution);
        Words(12f, y, 190f, RowHeight, maker.LabelCap);
        Words(210f, y, width - 220f, RowHeight, "PhobosLine_StationMakes".Translate(LineText.Watts(maker.PowerWatts).Named("WATTS"), LineText.Watts(maker.PowerSends).Named("SENT")).Resolve());
        if (maker is not WorldObject place) return y + RowHeight + Gap;
        TooltipHandler.TipRegion(row, place.GetInspectString());
        if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(place);
        return y + RowHeight + Gap;
    }

    static float AskRow(WorldComponent_PhobosPowerLines lines, Settlement town, int price, string? refusal, float width, float y)
    {
        Row(y, width, RowHeight, PhobosWidgets.Caution);
        float right = width - 8f, at = y + (RowHeight - ButtonHeight) / 2f;
        if (Button(ref right, at, "PhobosLine_Ask".Translate(price.Named("SILVER")), "PhobosLine_AskTip".Translate(town.LabelCap.Named("TOWN"), (-PhobosPowerLineRulesDef.Current.crossedGoodwill).Named("GOODWILL")), refusal))
            PowerTowns.AskLeave(lines, town);
        if (Button(ref right, at, "PhobosLine_Show".Translate(), "PhobosLine_ShowTip".Translate())) CameraJumper.TryJumpAndSelect(town);
        WordsAndReason(12f, y, right - 12f, "PhobosLine_AskRow".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve(), refusal);
        return y + RowHeight + Gap;
    }

    static float RunCard(WorldComponent_PhobosPowerLines lines, PowerRun run, float width, float y)
    {
        bool carries = run.Into > 0f;
        PowerLineWorks net = lines.NetOf(run.First);
        var tiles = new List<WorldLineTile>
        {
            Laid(net.Texts, run, "PhobosLine_TileWireTip".Translate(WorldPlaces.DistanceText(run.Stretches.Count).Named("DISTANCE"), run.Ohms.ToString("N0").Named("OHMS"),
                LineText.Watts((float)PowerLineRule.Carries(run.Ohms, PhobosPowerLineRulesDef.Current.volts)).Named("MOST")).Resolve()),
        };
        if (run.Built)
        {
            tiles.Add(new WorldLineTile("PhobosLine_TileInto".Translate(), LineText.Watts(run.Into), "PhobosLine_TileIntoTip".Translate().Resolve()));
            // More than the wire itself would lose: somebody may be helping themselves, and this is all the player is told of it.
            bool odd = run.Lost > run.Warms + 1f;
            string tip = "PhobosLine_TileLostTip".Translate().Resolve();
            // Only a line that can be seen to says when it last was: a cable under the sea never is (Radio 0.579.1).
            if (net.Kind.fallChancePerDay > 0f) tip += "\n\n" + "PhobosLine_TileLostSeenTo".Translate(run.YearsUntended.ToString("0.0").Named("YEARS")).Resolve();
            if (odd) tip += "\n\n" + "PhobosLine_TileLostOdd".Translate(LineText.Watts(run.Warms).Named("WARMS")).Resolve();
            tiles.Add(new WorldLineTile("PhobosLine_TileLost".Translate(), carries ? LineText.Watts(run.Lost) : "-", tip, odd ? PhobosWidgets.Caution : null));
        }
        else tiles.Add(Needs(net.Texts, run));
        return Run(net, run, carries ? ("PhobosLine_RunCarries".Translate(), PhobosWidgets.Good) : ("PhobosLine_RunIdle".Translate(), PhobosWidgets.Off), tiles, width, y);
    }

    static float ContractCard(WorldComponent_PhobosPowerLines lines, PowerContract contract, float width, float y)
    {
        if (contract.town is not { } town) return y;
        int now = Find.TickManager.TicksGame;
        Color colour = !contract.Started ? PhobosWidgets.Off : contract.Dark ? PhobosWidgets.Bad : contract.endsTick >= 0 ? PhobosWidgets.Caution : PhobosWidgets.Good;
        string title = "PhobosLine_ContractTitle".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve();
        string state = !contract.Started ? "PhobosLine_ContractWaits".Translate().Resolve() : contract.Dark ? "PhobosLine_ContractDark".Translate((now - contract.darkTick).ToStringTicksToPeriod().Named("TIME")).Resolve()
            : contract.endsTick >= 0 ? "PhobosLine_ContractEnds".Translate((contract.endsTick - now).ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosLine_ContractRuns".Translate().Resolve();
        var tiles = new[]
        {
            new WorldLineTile("PhobosLine_TileGets".Translate(), LineText.Watts(contract.gets), "PhobosLine_TileGetsTip".Translate(LineText.Watts(contract.watts).Named("AGREED")).Resolve()),
            new WorldLineTile("PhobosLine_TilePays".Translate(), "PhobosLine_PerDay".Translate(contract.SilverPerDay.ToString("0.#").Named("SILVER")).Resolve(),
                "PhobosLine_TilePaysTip".Translate(contract.silverPerKilowattDay.ToString("0.#").Named("SILVER"), contract.earned.ToString("N0").Named("EARNED")).Resolve()),
            new WorldLineTile("PhobosLine_TileOwed".Translate(), contract.owed.ToString("0"), "PhobosLine_TileOwedTip".Translate(PhobosPowerLineRulesDef.Current.sendDays.ToString("0").Named("DAYS"),
                PhobosPowerLineRulesDef.Current.sendLeastSilver.Named("SILVER")).Resolve()),
        };
        float right = width - 8f, buttons = Card(title, state, colour, tiles, width, y, titleReserve: 210f);
        if (contract.endsTick < 0 && Button(ref right, buttons, "PhobosLine_GiveNotice".Translate(),
                "PhobosLine_GiveNoticeTip".Translate(PhobosPowerLineRulesDef.Current.noticeDays.ToString("0.#").Named("DAYS")), PowerTowns.TalkRefusal(town)))
            PowerTowns.GiveNotice(lines, contract);
        if (Button(ref right, buttons, "PhobosLine_Show".Translate(), "PhobosLine_ShowTip".Translate())) CameraJumper.TryJumpAndSelect(town);
        return y + CardHeight + CardGap;
    }

    static float BuyerRow(WorldComponent_PhobosPowerLines lines, Settlement town, float tiles, float width, float y)
    {
        bool joined = lines.TouchingAll(town.Tile).Any();
        Row(y, width, RowHeight, joined ? PhobosWidgets.Good : PhobosWidgets.Off);
        float right = width - 8f, at = y + (RowHeight - ButtonHeight) / 2f;
        string? talk = PowerTowns.TalkRefusal(town);
        if (Button(ref right, at, "PhobosLine_Offer".Translate(), "PhobosLine_OfferDesc".Translate(), talk)) Find.WindowStack.Add(new FloatMenu(LineButtons.Offers(lines, town)));
        if (!joined && Button(ref right, at, "PhobosLine_PlanThere".Translate(), "PhobosLine_PlanThereTip".Translate())) lines.Works.PlanTo(town.Tile);
        int wants = PowerTowns.WantsWatts(town);
        string text = "PhobosLine_BuyerRow".Translate(town.LabelCap.Named("TOWN"), tiles.ToString("0").Named("TILES"), LineText.Watts(wants).Named("WATTS"),
            PowerContractRule.Pay(wants, 1, PowerTowns.PriceOf(town)).ToString("0").Named("SILVER")).Resolve();
        WordsAndReason(12f, y, right - 12f, text, talk);
        var words = new Rect(0f, y, right, RowHeight);
        TooltipHandler.TipRegion(words, text + "\n" + town.Faction.Name);
        if (Widgets.ButtonInvisible(words)) CameraJumper.TryJumpAndSelect(town);
        return y + RowHeight + Gap;
    }
}

/// <summary>Says which stretches are down, and which towns sit in the dark, until somebody sees to them (Framework 0.455.0).</summary>
public class Alert_PhobosPowerLines : Alert
{
    readonly List<GlobalTargetInfo> where = new();
    string text = "";

    public Alert_PhobosPowerLines() => defaultPriority = AlertPriority.Medium;

    public override string GetLabel() => "PhobosLine_Alert".Translate();

    public override TaggedString GetExplanation() => "PhobosLine_AlertText".Translate() + "\n\n" + text;

    public override AlertReport GetReport()
    {
        where.Clear();
        if (WorldComponent_PhobosPowerLines.Current is not { InUse: true } lines) return false;
        var said = new List<string>();
        foreach (PowerSpan span in lines.Spans)
        {
            if (!span.down || span.takeDown) continue;
            where.Add(new GlobalTargetInfo(span.a));
            said.Add("  - " + "PhobosLine_AlertFallen".Translate(WorldPlaces.Describe(span.a).Named("PLACE")).Resolve());
        }
        foreach (PowerContract contract in lines.Contracts)
        {
            if (!contract.Dark || contract.town == null) continue;
            where.Add(contract.town);
            said.Add("  - " + "PhobosLine_AlertDark".Translate(contract.town.LabelCap.Named("TOWN")).Resolve());
        }
        text = string.Join("\n", said);
        return where.Count == 0 ? false : AlertReport.CulpritsAre(where);
    }
}

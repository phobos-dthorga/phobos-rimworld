using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// Every power line of the colony's in one window (Framework 0.455.0; docs/development/remote-power.md): what each home sends or takes, each line with what goes into it and what is lost, the towns that buy power or
/// would, and those to be asked for leave. Presentation only. Read again when something changes, and at most every 250 ticks.
/// </summary>
public class Window_PhobosPowerLines : Window
{
    const string Key = "The power lines window";
    const float RowHeight = 34f, CardHeight = 84f, TileHeight = 40f, Gap = 4f, CardGap = 8f, ButtonHeight = 26f, ButtonWidth = 150f;
    /// <summary>How far from a home or a line a town is still listed as one that would buy, and how many are.</summary>
    const float OfferTiles = 40f;
    const int MostOffers = 8;

    Vector2 scroll;
    float viewHeight = 600f;
    int readTick = -99999, readVersion = -1;
    List<PowerRun> runs = new();
    List<(Settlement Town, float Tiles)> buyers = new();
    List<(Settlement Town, int Price, string? Refusal)> asks = new();

    Window_PhobosPowerLines()
    {
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        forcePause = false;
        preventCameraMotion = false;
    }

    public override Vector2 InitialSize => new(780f, 700f);

    public static void Open()
    {
        Find.WindowStack.TryRemove(typeof(Window_PhobosPowerLines), doCloseSound: false);
        Find.WindowStack.Add(new Window_PhobosPowerLines());
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (WorldComponent_PhobosPowerLines.Current is not { } lines) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(lines, inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Read(WorldComponent_PhobosPowerLines lines)
    {
        int now = Find.TickManager.TicksGame;
        if (readVersion == lines.Version && now >= readTick && now - readTick < WorldComponent_PhobosPowerLines.Step) return;
        (readTick, readVersion) = (now, lines.Version);
        runs = lines.Runs().OrderBy(static run => run.Fallen == 0).ThenBy(static run => run.Built).ThenByDescending(static run => run.Into).ToList();
        asks = PowerTowns.ToAsk(lines).Select(town => (town, PowerTowns.LeavePrice(town, lines.Spans), PowerTowns.LeaveRefusal(lines, town))).ToList();
        List<PlanetTile> ends = lines.Transformers.Select(static one => one.Tile).Concat(lines.Spans.SelectMany(static span => new[] { span.a, span.b })).Distinct().ToList();
        buyers = Find.WorldObjects.Settlements.Where(town => PowerTowns.Buys(town) && PowerTowns.ContractOf(lines, town) == null)
            .Select(town => (town, ends.Select(end => WorldPlaces.TilesApart(end, town.Tile)).DefaultIfEmpty(float.PositiveInfinity).Min())).Where(static one => one.Item2 <= OfferTiles)
            .OrderBy(static one => one.Item2).Take(MostOffers).ToList();
    }

    void Draw(WorldComponent_PhobosPowerLines lines, Rect inRect)
    {
        Read(lines);
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 40f, 34f), "PhobosLine_Title".Translate());
        var body = new Rect(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f - CloseButSize.y - 8f);
        var view = new Rect(0f, 0f, body.width - 16f, viewHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = 0f, width = view.width;
        List<CompPhobosTransformer> homes = lines.Transformers.ToList();
        y = Section(y, width, "PhobosLine_SectionHomes", homes.Count, "PhobosLine_NoHomes");
        foreach (CompPhobosTransformer home in homes) y = HomeRow(home, width, y);
        if (lines.Stations.Count > 0)
        {
            y = Section(y + CardGap, width, "PhobosLine_SectionStations", lines.Stations.Count, null);
            foreach (WorldObject_PhobosPowerStation station in lines.Stations) y = StationRow(station, width, y);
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
        Widgets.EndScrollView();
        viewHeight = y + 8f;
    }

    static float Section(float y, float width, string key, int count, string? none)
    {
        y = PhobosRows.SectionBar(y, width, LineTextures.Window, key.Translate(), count.ToString());
        return count > 0 || none == null ? y : y + PhobosWidgets.WrappedLine(8f, y, width - 16f, none.Translate()) + 4f;
    }

    static bool Button(ref float right, float y, string label, string tip, string? refusal = null)
    {
        var rect = new Rect(right - ButtonWidth, y, ButtonWidth, ButtonHeight);
        right -= ButtonWidth + 6f;
        TooltipHandler.TipRegion(rect, refusal == null ? tip : tip + "\n\n" + refusal);
        return Widgets.ButtonText(rect, label, active: refusal == null) && refusal == null;
    }

    static Rect Row(float y, float width, float height, Color edge)
    {
        var row = new Rect(0f, y, width, height);
        Widgets.DrawBoxSolid(row, new Color(1f, 1f, 1f, 0.03f));
        PhobosRows.Edge(row, edge);
        return row;
    }

    static void Words(float x, float y, float width, float height, string text, Color? colour = null)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour ?? Color.white)) Widgets.Label(new Rect(x, y, width, height), text.Truncate(width));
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

    static float AskRow(WorldComponent_PhobosPowerLines lines, Settlement town, int price, string? refusal, float width, float y)
    {
        Row(y, width, RowHeight, PhobosWidgets.Caution);
        float right = width - 8f, at = y + (RowHeight - ButtonHeight) / 2f;
        if (Button(ref right, at, "PhobosLine_Ask".Translate(price.Named("SILVER")), "PhobosLine_AskTip".Translate(town.LabelCap.Named("TOWN"), (-PhobosPowerLineRulesDef.Current.crossedGoodwill).Named("GOODWILL")), refusal))
            PowerTowns.AskLeave(lines, town);
        if (Button(ref right, at, "PhobosLine_Show".Translate(), "PhobosLine_ShowTip".Translate())) CameraJumper.TryJumpAndSelect(town);
        Words(12f, y, right - 12f, RowHeight, "PhobosLine_AskRow".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve());
        return y + RowHeight + Gap;
    }

    static float RunCard(WorldComponent_PhobosPowerLines lines, PowerRun run, float width, float y)
    {
        bool carries = run.Into > 0f;
        Color colour = !run.Built ? PhobosWidgets.Off : run.Fallen > 0 ? PhobosWidgets.Bad : run.TakeDown ? PhobosWidgets.Caution : carries ? PhobosWidgets.Good : PhobosWidgets.Off;
        Row(y, width, CardHeight, colour);
        string title = "PhobosLine_RunTitle".Translate(PowerLinePlaces.Name(run.From).Named("FROM"), PowerLinePlaces.Name(run.To).Named("TO")).Resolve();
        Words(12f, y, width - 180f, 32f, title, new Color(1f, 0.85f, 0.5f));
        string state = (!run.Built ? "PhobosLine_RunPlanned" : run.Fallen > 0 ? "PhobosLine_RunFallen" : run.TakeDown ? "PhobosLine_RunLeaving" : carries ? "PhobosLine_RunCarries" : "PhobosLine_RunIdle")
            .Translate(run.Fallen.Named("COUNT")).Resolve();
        PhobosRows.Pill(Mathf.Min(width - 170f, 20f + Text.CalcSize(title).x), y + (32f - PhobosRows.PillHeight) / 2f, state, colour);
        float at = y + 36f, x = 8f, wide = (width - 16f - 2f * ButtonWidth - 6f - 3f * Gap - 8f) / 3f;
        void Tile(string label, string value, string? tip = null, Color? ink = null)
        {
            PhobosRows.Tile(new Rect(x, at, wide, TileHeight), label, value, ink ?? Color.white, tip);
            x += wide + Gap;
        }
        Tile("PhobosLine_TileWire".Translate(), "PhobosLine_TileWireValue".Translate(run.Spans.Count.Named("TILES"), run.First.wire!.label.Named("WIRE")).Resolve(),
            "PhobosLine_TileWireTip".Translate(WorldPlaces.DistanceText(run.Spans.Count).Named("DISTANCE"), run.Ohms.ToString("N0").Named("OHMS"),
                LineText.Watts((float)PowerLineRule.Carries(run.Ohms, PhobosPowerLineRulesDef.Current.volts)).Named("MOST")).Resolve());
        if (run.Built)
        {
            Tile("PhobosLine_TileInto".Translate(), LineText.Watts(run.Into), "PhobosLine_TileIntoTip".Translate().Resolve());
            // More than the wire itself would lose: somebody may be helping themselves, and this is all the player is told of it.
            bool odd = run.Lost > run.Warms + 1f;
            string tip = "PhobosLine_TileLostTip".Translate(run.Spans.Max(static span => span.YearsUntended).ToString("0.0").Named("YEARS")).Resolve();
            if (odd) tip += "\n\n" + "PhobosLine_TileLostOdd".Translate(LineText.Watts(run.Warms).Named("WARMS")).Resolve();
            Tile("PhobosLine_TileLost".Translate(), carries ? LineText.Watts(run.Lost) : "-", tip, odd ? PhobosWidgets.Caution : null);
        }
        else
        {
            IEnumerable<ThingDefCountClass> cost = run.Spans.SelectMany(static span => span.Cost).GroupBy(static one => one.thingDef).Select(static what => new ThingDefCountClass(what.Key, what.Sum(static one => one.count)));
            Tile("PhobosLine_TileNeeds".Translate(), LineText.Cost(cost), "PhobosLine_TileNeedsTip".Translate().Resolve());
        }
        float right = width - 8f, buttons = y + CardHeight - ButtonHeight - 14f;
        if (!run.Built)
        {
            if (Button(ref right, buttons, "PhobosLine_Drop".Translate(), "PhobosLine_DropTip".Translate())) lines.Remove(run.Spans);
        }
        else if (run.TakeDown)
        {
            if (Button(ref right, buttons, "PhobosLine_KeepLine".Translate(), "PhobosLine_KeepLineTip".Translate())) lines.Remove(run.Spans, remove: false);
        }
        else if (Button(ref right, buttons, "PhobosLine_TakeDown".Translate(), "PhobosLine_TakeDownTip".Translate(PhobosPowerLineRulesDef.Current.takeDownReturns.ToStringPercent().Named("SHARE")))) lines.Remove(run.Spans);
        if (Button(ref right, buttons, "PhobosLine_Show".Translate(), "PhobosLine_ShowTip".Translate()))
            CameraJumper.TryJump(new GlobalTargetInfo((run.Spans.FirstOrDefault(static span => span.down) ?? run.Spans[run.Spans.Count / 2]).a));
        return y + CardHeight + CardGap;
    }

    static float ContractCard(WorldComponent_PhobosPowerLines lines, PowerContract contract, float width, float y)
    {
        if (contract.town is not { } town) return y;
        int now = Find.TickManager.TicksGame;
        Color colour = !contract.Started ? PhobosWidgets.Off : contract.Dark ? PhobosWidgets.Bad : contract.endsTick >= 0 ? PhobosWidgets.Caution : PhobosWidgets.Good;
        Row(y, width, CardHeight, colour);
        string title = "PhobosLine_ContractTitle".Translate(town.LabelCap.Named("TOWN"), town.Faction.Name.Named("FACTION")).Resolve();
        Words(12f, y, width - 220f, 32f, title, new Color(1f, 0.85f, 0.5f));
        string state = !contract.Started ? "PhobosLine_ContractWaits".Translate().Resolve() : contract.Dark ? "PhobosLine_ContractDark".Translate((now - contract.darkTick).ToStringTicksToPeriod().Named("TIME")).Resolve()
            : contract.endsTick >= 0 ? "PhobosLine_ContractEnds".Translate((contract.endsTick - now).ToStringTicksToPeriod().Named("TIME")).Resolve() : "PhobosLine_ContractRuns".Translate().Resolve();
        PhobosRows.Pill(Mathf.Min(width - 210f, 20f + Text.CalcSize(title).x), y + (32f - PhobosRows.PillHeight) / 2f, state, colour);
        float at = y + 36f, x = 8f, wide = (width - 16f - 2f * ButtonWidth - 6f - 3f * Gap - 8f) / 3f;
        void Tile(string label, string value, string tip)
        {
            PhobosRows.Tile(new Rect(x, at, wide, TileHeight), label, value, Color.white, tip);
            x += wide + Gap;
        }
        Tile("PhobosLine_TileGets".Translate(), LineText.Watts(contract.gets), "PhobosLine_TileGetsTip".Translate(LineText.Watts(contract.watts).Named("AGREED")).Resolve());
        Tile("PhobosLine_TilePays".Translate(), "PhobosLine_PerDay".Translate(contract.SilverPerDay.ToString("0.#").Named("SILVER")).Resolve(),
            "PhobosLine_TilePaysTip".Translate(contract.silverPerKilowattDay.ToString("0.#").Named("SILVER"), contract.earned.ToString("N0").Named("EARNED")).Resolve());
        Tile("PhobosLine_TileOwed".Translate(), contract.owed.ToString("0"), "PhobosLine_TileOwedTip".Translate(PhobosPowerLineRulesDef.Current.sendDays.ToString("0").Named("DAYS"),
            PhobosPowerLineRulesDef.Current.sendLeastSilver.Named("SILVER")).Resolve());
        float right = width - 8f, buttons = y + CardHeight - ButtonHeight - 14f;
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
        if (Button(ref right, at, "PhobosLine_Offer".Translate(), "PhobosLine_OfferDesc".Translate(), PowerTowns.TalkRefusal(town))) Find.WindowStack.Add(new FloatMenu(LineButtons.Offers(lines, town)));
        if (!joined && Button(ref right, at, "PhobosLine_PlanThere".Translate(), "PhobosLine_PlanThereTip".Translate())) LinePlanner.PlanTo(lines, town.Tile);
        int wants = PowerTowns.WantsWatts(town);
        string text = "PhobosLine_BuyerRow".Translate(town.LabelCap.Named("TOWN"), tiles.ToString("0").Named("TILES"), LineText.Watts(wants).Named("WATTS"),
            PowerContractRule.Pay(wants, 1, PowerTowns.PriceOf(town)).ToString("0").Named("SILVER")).Resolve();
        Words(12f, y, right - 12f, RowHeight, text);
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

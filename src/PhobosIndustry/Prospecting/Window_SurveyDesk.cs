using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>
/// The survey desk (D'thorga Industry 0.21.0; PR6 and PR17 in docs/development/world/prospecting.md): one panel beside the world map, with a page each for the finds, where to look next,
/// sending somebody over an area (0.22.0) and the recon satellites. Presentation only: everything is <see cref="ISurveyDesk"/>'s.
/// </summary>
public sealed class Window_SurveyDesk : KitEdgePanel
{
    public enum Page { Finds, Next, Send, Sheets, Satellites }

    const string StripKey = "PhobosIndustry_SurveyDesk";
    const float Icon = 34f, Line = 24f, RowHeight = 44f, Gap = 6f, PillWidth = 54f;
    /// <summary>The most rows of pictures shown before the grid scrolls.</summary>
    const int MostIconRows = 4;

    static readonly ReconSweep[] Sweeps = { ReconSweep.Narrow, ReconSweep.Standard, ReconSweep.Broad };
    static readonly SatellitesShown[] Choices = { SatellitesShown.All, SatellitesShown.Recon, SatellitesShown.Mine, SatellitesShown.None };

    readonly ISurveyDesk desk;
    readonly KitView[] pages;
    readonly KitKeyEntry[] key;
    readonly KitScroll grid = new(), list = new(), sky = new(), send = new(), sheets = new();
    readonly QuickSearchWidget search = new();
    readonly List<SurveyThing> shown = new();
    SurveyOrder order = SurveyOrder.Best;

    public Window_SurveyDesk() : this(new SurveyDesk()) { }

    public Window_SurveyDesk(ISurveyDesk desk)
    {
        this.desk = desk;
        pages = new[]
        {
            new KitView(nameof(Page.Finds), "PhobosProspect_PageFinds".Translate(), "PhobosProspect_PageFindsTip".Translate()),
            new KitView(nameof(Page.Next), "PhobosProspect_PageNext".Translate(), "PhobosProspect_PageNextTip".Translate()),
            new KitView(nameof(Page.Send), "PhobosProspect_PageSend".Translate(), "PhobosProspect_PageSendTip".Translate()),
            new KitView(nameof(Page.Sheets), "PhobosProspect_PageSheets".Translate(), "PhobosProspect_PageSheetsTip".Translate()),
            new KitView(nameof(Page.Satellites), "PhobosProspect_PageSatellites".Translate(), "PhobosProspect_PageSatellitesTip".Translate()),
        };
        key = new[]
        {
            new KitKeyEntry(ProspectColours.Rich, SurveyDesk.GradeWord(GroundGrade.Rich)), new KitKeyEntry(ProspectColours.Fair, SurveyDesk.GradeWord(GroundGrade.Fair)),
            new KitKeyEntry(ProspectColours.Poor, SurveyDesk.GradeWord(GroundGrade.Poor)), new KitKeyEntry(ProspectColours.None, "PhobosProspect_KeyNone".Translate()),
            new KitKeyEntry(ProspectColours.Could, "PhobosProspect_KeyCould".Translate(), KitKeyShape.Line), new KitKeyEntry(ProspectColours.Fair, "PhobosProspect_KeyEstimate".Translate(), KitKeyShape.Mark),
        };
    }

    /// <summary>Opens the desk at a page, or closes it when it is open.</summary>
    public static void Press()
    {
        if (Find.WindowStack.IsOpen<Window_SurveyDesk>()) Find.WindowStack.TryRemove(typeof(Window_SurveyDesk));
        else OpenAt(null);
    }

    /// <summary>Opens the desk ready to send somebody over the country round a tile.</summary>
    public static void OpenToSend(PlanetTile centre)
    {
        Find.WindowStack.TryRemove(typeof(Window_SurveyDesk));
        new SurveyDesk().AreaAt(centre.tileId);
        OpenAt(Page.Send);
    }

    /// <summary>Whether the page that sends somebody is open now.</summary>
    public static bool Sending => Find.WindowStack.WindowOfType<Window_SurveyDesk>() is { page: nameof(Page.Send) };

    // The page shown last. Not saved.
    string page = "";

    public static void OpenAt(Page? page)
    {
        if (page is { } at) KitViews.Choose(StripKey, at.ToString());
        Open(new Window_SurveyDesk());
        if (Seen.Wants("industry.survey-desk")) Seen.Note("industry.survey-desk");
    }

    /// <summary>For a drawing of one page outside the game.</summary>
    public static void Show(Page page) => KitViews.Choose(StripKey, page.ToString());

    protected override string Title => "PhobosProspect_Desk".Translate();
    protected override string GuideName => "survey desk";
    protected override float WantedWidth => 460f;
    protected override bool Tall => true;
    protected override bool StillWanted => Current.ProgramState != ProgramState.Playing || WorldRendererUtility.WorldSelected;

    protected override void DrawBody(Rect body, Rect whole)
    {
        page = KitViews.Strip(new Rect(body.x, body.y, body.width, Line), StripKey, pages);
        var room = new Rect(body.x, body.y + Line + Gap, body.width, body.height - Line - Gap);
        if (page == nameof(Page.Satellites)) DrawSky(room);
        else if (page == nameof(Page.Send)) DrawSend(room);
        else if (page == nameof(Page.Sheets)) DrawSheets(room);
        else DrawGround(room, page == nameof(Page.Finds));
    }

    // ---- Finds, and where to look next ----

    void DrawGround(Rect rect, bool finds)
    {
        float y = Pick(rect);
        if (desk.Chosen.Length == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 60f), "PhobosProspect_PickOne".Translate());
            return;
        }
        float third = (rect.width - 2f * Gap) / 3f;
        if (KitRows.Switch(new Rect(rect.x, y, third, Line), "PhobosProspect_OnMap".Translate(), desk.OnMap, "PhobosProspect_OnMapTip".Translate())) desk.OnMap = !desk.OnMap;
        if (KitRows.Toggle(new Rect(rect.x + third + Gap, y, third, Line), "PhobosProspect_BestFirst".Translate(), order == SurveyOrder.Best)) Order(SurveyOrder.Best);
        if (KitRows.Toggle(new Rect(rect.x + 2f * (third + Gap), y, third, Line), "PhobosProspect_NearestFirst".Translate(), order == SurveyOrder.Nearest)) Order(SurveyOrder.Nearest);
        y += Line + Gap;
        y += KitKey.Draw(new Rect(rect.x, y, rect.width, 100f), key) + Gap;
        if (!finds) y = DrawEstimate(rect, y);

        (IReadOnlyList<SurveyRow> rows, int all) = finds ? desk.Finds(order) : desk.Next(order);
        string count = desk.Working ? "PhobosProspect_StillReading".Translate().Resolve() : all > rows.Count ? "PhobosProspect_ShownOf".Translate(rows.Count.Named("SHOWN"), all.Named("ALL")).Resolve() : all.ToString();
        y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, 0f), null, (finds ? "PhobosProspect_SectionFinds" : "PhobosProspect_SectionNext").Translate(), count);
        (int surveyed, int looked) = desk.Known;
        string foot = "PhobosProspect_KnownFoot".Translate(surveyed.Named("SURVEYED"), looked.Named("LOOKED")).Resolve();
        var outRect = new Rect(rect.x, y, rect.width, rect.yMax - y - 20f);
        KitText.Cut(new Rect(rect.x, rect.yMax - 18f, rect.width, 18f), foot, GameFont.Tiny, KitColours.Quiet);
        if (rows.Count == 0)
        {
            if (!desk.Working) KitText.Empty(outRect, (finds ? "PhobosProspect_NoFinds" : "PhobosProspect_NoNext").Translate());
            return;
        }
        Rect view = list.Begin(outRect);
        for (int i = 0; i < rows.Count; i++)
        {
            float at = i * RowHeight;
            if (list.InView(at, RowHeight)) DrawRow(new Rect(0f, at, view.width, RowHeight), rows[i], i);
        }
        list.End(rows.Count * RowHeight);
    }

    /// <summary>How the estimates of the chosen resource stand, and the button that orders one or calls it off. Answers where the next thing goes.</summary>
    float DrawEstimate(Rect rect, float y)
    {
        const float button = 110f;
        DeskEstimate one = desk.Estimate;
        string says = one.Part == null && one.Refused is { } why ? one.Says + " " + why : one.Says;
        float wide = rect.width - button - Gap, tall = Mathf.Max(26f, Tiny(says, wide) + (one.Part == null ? 0f : 8f));
        Wrap(new Rect(rect.x, y, wide, tall), says, one.Part != null ? Color.white : KitColours.Quiet);
        if (one.Part is { } part) KitRows.ThinBar(new Rect(rect.x, y + tall - 5f, wide, 5f), part, KitColours.Good);
        var act = new Rect(rect.xMax - button, y, button, 26f);
        if (one.Part != null ? KitButtons.Act(act, "PhobosProspect_CallOff".Translate(), null, "PhobosProspect_EstimateOffTip".Translate())
            : KitButtons.Act(act, "PhobosProspect_EstimateOrder".Translate(), one.Refused, "PhobosProspect_EstimateTip".Translate())) desk.PressEstimate();
        return y + tall + Gap;
    }

    void Order(SurveyOrder by)
    {
        order = by;
        list.ToTop();
    }

    void DrawRow(Rect row, SurveyRow one, int index)
    {
        KitRows.Row(row, index);
        bool could = one.Mark == ProspectMark.Could;
        Color colour = could ? KitColours.Quiet : ProspectColours.Of(one.Grade);
        KitRows.Edge(row, colour);
        KitRows.Pill(new Rect(row.x + 10f, row.y + (RowHeight - 18f) / 2f, PillWidth, 18f), could ? "PhobosProspect_PillCould".Translate().Resolve() : SurveyDesk.GradeWord(one.Grade), colour);
        var here = new Rect(row.xMax - 30f, row.y + (RowHeight - 24f) / 2f, 24f, 24f);
        float x = row.x + 10f + PillWidth + 10f, width = here.x - x - 6f;
        KitText.Cut(new Rect(x, row.y + 3f, width, 21f), one.Where, tip: false);
        KitText.Cut(new Rect(x, row.y + 23f, width, 18f), one.Says + "  ·  " + one.Ground, GameFont.Tiny, one.Exact ? Color.white : KitColours.Quiet);
        TooltipHandler.TipRegion(here, "PhobosProspect_SendHereTip".Translate());
        if (Widgets.ButtonImage(here, SurveyDeskButton.Icon))
        {
            desk.AreaAt(one.Tile);
            KitViews.Choose(StripKey, nameof(Page.Send));
        }
        else if (Widgets.ButtonInvisible(row)) desk.GoTo(one.Tile);
    }

    /// <summary>The resources as pictures, with a search over them. Answers where the next thing goes.</summary>
    float Pick(Rect rect)
    {
        search.OnGUI(new Rect(rect.x, rect.y, rect.width * 0.5f, Line), null);
        string chosen = desk.Chosen, name = "";
        shown.Clear();
        foreach (SurveyThing one in desk.Things)
        {
            if (one.Key == chosen) name = one.Label;
            if (!search.filter.Active || search.filter.Matches(one.Label)) shown.Add(one);
        }
        if (name.Length > 0) KitText.Cut(new Rect(rect.x + rect.width * 0.5f + 10f, rect.y, rect.width * 0.5f - 10f, Line), name, anchor: TextAnchor.MiddleRight, bold: true);
        float y = rect.y + Line + Gap;
        int across = Mathf.Max(1, Mathf.FloorToInt((rect.width - GenUI.ScrollBarWidth) / Icon)), rows = Mathf.CeilToInt(shown.Count / (float)across);
        float height = Mathf.Clamp(rows, 1, MostIconRows) * Icon;
        grid.Begin(new Rect(rect.x, y, rect.width, height));
        for (int i = 0; i < shown.Count; i++)
        {
            SurveyThing one = shown[i];
            var at = new Rect(i % across * Icon, i / across * Icon, Icon, Icon);
            if (!grid.InView(at.y, Icon)) continue;
            if (one.Key == chosen) Widgets.DrawHighlightSelected(at);
            Widgets.DrawHighlightIfMouseover(at);
            GUI.color = one.Tint;
            GUI.DrawTexture(at.ContractedBy(4f), one.Icon, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            TooltipHandler.TipRegion(at, one.Label);
            if (!Widgets.ButtonInvisible(at)) continue;
            desk.Choose(one.Key == chosen ? "" : one.Key);
            list.ToTop();
        }
        grid.End(rows * Icon);
        return y + height + Gap;
    }

    // ---- Sending somebody over an area ----

    void DrawSend(Rect rect)
    {
        const float button = 110f;
        float y = rect.y;
        string? area = desk.Area;
        float wide = rect.width - button - Gap, tall = Mathf.Max(26f, Tiny(area, wide));
        if (area == null) KitText.Cut(new Rect(rect.x, y, wide, 26f), "PhobosProspect_AreaNone".Translate(), colour: KitColours.Quiet);
        else Wrap(new Rect(rect.x, y, wide, tall), area, Color.white);
        if (KitButtons.Act(new Rect(rect.xMax - button, y, button, 26f), "PhobosProspect_AreaPick".Translate(), null, "PhobosProspect_AreaPickTip".Translate())) desk.PickArea();
        y += tall + Gap;
        int count = SurveyDesk.Sizes.Length;
        float each = (rect.width - (count - 1) * Gap) / count;
        for (int i = 0; i < count; i++)
            if (KitRows.Toggle(new Rect(rect.x + i * (each + Gap), y, each, Line), "PhobosProspect_AreaSize".Translate(SurveyDesk.Sizes[i].Named("TILES")), desk.Size == SurveyDesk.Sizes[i])) desk.Size = SurveyDesk.Sizes[i];
        y += Line + Gap;
        float half = (rect.width - Gap) / 2f;
        if (KitRows.Switch(new Rect(rect.x, y, half, Line), "PhobosProspect_Every".Translate(), desk.Every, "PhobosProspect_EveryTip".Translate())) desk.Every = !desk.Every;
        if (KitRows.Switch(new Rect(rect.x + half + Gap, y, half, Line), "PhobosProspect_ThenHome".Translate(), desk.ThenHome, "PhobosProspect_ThenHomeTip".Translate())) desk.ThenHome = !desk.ThenHome;
        y += Line + Gap;
        string sought = "";
        foreach (SurveyThing one in desk.Things)
            if (one.Key == desk.Chosen) sought = one.Label;
        string seeks = (sought.Length > 0 ? "PhobosProspect_SendSeeks".Translate(sought.Named("WHAT")) : "PhobosProspect_SendSeeksAny".Translate()).Resolve();
        tall = Tiny(seeks, rect.width);
        Wrap(new Rect(rect.x, y, rect.width, tall), seeks, KitColours.Quiet);
        y += tall + Gap;

        Rect view = send.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = 0f;
        foreach (DeskWay way in desk.Ways)
        {
            at = KitRows.SectionBar(at, view.width, null, way.Title, way.Parties.Count.ToString());
            tall = Tiny(way.Tip, view.width - 8f);
            Wrap(new Rect(4f, at, view.width - 8f, tall), way.Tip, KitColours.Quiet);
            at += tall + 4f;
            float row;
            for (int i = 0; i < way.Parties.Count; i++, at += row)
                if (send.InView(at, row = Mathf.Max(46f, 24f + Tiny(Said(way.Parties[i]), view.width - PartyLeft - PartyButton - Gap - 4f) + 5f))) DrawParty(new Rect(0f, at, view.width, row), way.Id, way.Parties[i], i, area != null);
            at += Gap;
        }
        send.End(at);
    }

    const float PartyLeft = 46f, PartyButton = 74f;

    /// <summary>What a party's row says beneath its name: why it cannot go, or what it would take.</summary>
    static string Said(SurveyParty one) => one.Refused ?? one.Says;

    /// <summary>How high some small text is when it wraps; nothing for no text.</summary>
    static float Tiny(string? text, float width)
    {
        if (string.IsNullOrEmpty(text)) return 0f;
        using (new TextBlock(GameFont.Tiny)) return Text.CalcHeight(text, width);
    }

    static void Wrap(Rect rect, string text, Color colour)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, colour)) Widgets.Label(rect, text);
    }

    void DrawParty(Rect row, int way, SurveyParty one, int index, bool picked)
    {
        KitRows.Row(row, index);
        if (one.OnOrder) KitRows.Edge(row, KitColours.Good);
        Picture(new Rect(row.x + 8f, row.y + 8f, 30f, 30f), one.Icon, one.Tint);
        var act = new Rect(row.xMax - PartyButton - 4f, row.y + 10f, PartyButton, 26f);
        float x = row.x + PartyLeft, width = act.x - x - Gap;
        KitText.Cut(new Rect(x, row.y + 3f, width, 21f), one.Name, bold: true);
        Wrap(new Rect(x, row.y + 24f, width, row.height - 24f), Said(one), one.Refused != null ? KitColours.Caution : KitColours.Quiet);
        bool pressed = one.OnOrder ? KitButtons.Act(act, "PhobosProspect_CallOff".Translate(), null, "PhobosProspect_CallOffTip".Translate())
            : KitButtons.Act(act, "PhobosProspect_Send".Translate(), one.Refused ?? (picked ? null : "PhobosProspect_AreaNone".Translate().Resolve()), one.Says);
        if (pressed && one.OnOrder) desk.CallOff(way, one.Id);
        else if (pressed) desk.Send(way, one.Id);
        else if (Widgets.ButtonInvisible(new Rect(row.x, row.y, act.x - row.x, row.height))) desk.GoToParty(one);
    }

    // ---- Survey sheets ----

    void DrawSheets(Rect rect)
    {
        string about = "PhobosProspect_SheetsAbout".Translate();
        float tall = Tiny(about, rect.width);
        Wrap(new Rect(rect.x, rect.y, rect.width, tall), about, KitColours.Quiet);
        float half = (rect.width - Gap) / 2f;
        Copy(new Rect(rect.x, rect.y + tall + Gap, half, Line), true);
        Copy(new Rect(rect.x + half + Gap, rect.y + tall + Gap, half, Line), false);
        tall += Gap + Line;
        var room = new Rect(rect.x, rect.y + tall + Gap, rect.width, rect.height - tall - Gap);
        IReadOnlyList<DeskSheetTown> towns = desk.Sheets;
        if (towns.Count == 0)
        {
            KitText.Empty(room, "PhobosProspect_SheetsNobody".Translate());
            return;
        }
        Rect view = sheets.Begin(room);
        float at = 0f, wide = view.width - PartyLeft - PartyButton - Gap - 4f;
        for (int i = 0; i < towns.Count; i++)
        {
            DeskSheetTown one = towns[i];
            float buy = Mathf.Max(28f, Tiny(Told(one.Buy, one.NoBuy), wide)), sell = Mathf.Max(28f, Tiny(Told(one.Sell, one.NoSell), wide)), height = 46f + buy + sell + 2f * Gap;
            if (sheets.InView(at, height)) DrawTown(new Rect(0f, at, view.width, height), one, i, wide, buy, sell);
            at += height;
        }
        sheets.End(at);

        void Copy(Rect button, bool buying)
        {
            TooltipHandler.TipRegion(button, "PhobosProspect_SheetCopyTip".Translate());
            if (Widgets.ButtonText(button, (buying ? "PhobosProspect_SheetCopyBuy" : "PhobosProspect_SheetCopySell").Translate(desk.SheetCopy(buying).Named("QUALITY")))) desk.PickSheetCopy(buying);
        }
    }

    /// <summary>What a sheet would hold and cost, and why it cannot be had when it cannot.</summary>
    static string Told(string says, string? refused) => refused is not { Length: > 0 } ? says : says.Length > 0 ? says + " " + refused : refused;

    void DrawTown(Rect row, DeskSheetTown one, int index, float wide, float buy, float sell)
    {
        KitRows.Row(row, index);
        var head = new Rect(row.x, row.y, row.width, 44f);
        Picture(new Rect(row.x + 8f, row.y + 7f, 30f, 30f), one.Icon, one.Tint);
        KitText.Cut(new Rect(row.x + PartyLeft, row.y + 3f, row.width - PartyLeft - 4f, 21f), one.Name, bold: true);
        KitText.Cut(new Rect(row.x + PartyLeft, row.y + 23f, row.width - PartyLeft - 4f, 18f), one.Where, GameFont.Tiny, KitColours.Quiet);
        if (Widgets.ButtonInvisible(head)) desk.GoToTown(one.Id);
        float y = row.y + 46f;
        if (Offer(y, buy, one.Buy, one.NoBuy, "PhobosProspect_SheetBuy".Translate(), "PhobosProspect_SheetBuyTip".Translate())) desk.BuySheet(one.Id);
        if (Offer(y + buy + Gap, sell, one.Sell, one.NoSell, "PhobosProspect_SheetSell".Translate(), "PhobosProspect_SheetSellTip".Translate())) desk.SellSheet(one.Id);

        bool Offer(float top, float tall, string says, string? refused, string label, string tip)
        {
            Wrap(new Rect(row.x + PartyLeft, top, wide, tall), Told(says, refused), refused == null ? Color.white : KitColours.Quiet);
            return KitButtons.Act(new Rect(row.xMax - PartyButton - 4f, top, PartyButton, 26f), label, refused, tip);
        }
    }

    // ---- Satellites ----

    void DrawSky(Rect rect)
    {
        float y = rect.y;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(new Rect(rect.x, y, rect.width, 18f), "PhobosProspect_MapShows".Translate());
        y += 18f;
        float each = (rect.width - 3f * Gap) / 4f;
        for (int i = 0; i < Choices.Length; i++)
            if (KitRows.Toggle(new Rect(rect.x + i * (each + Gap), y, each, Line), SatelliteView.Words(Choices[i]).CapitalizeFirst(), desk.Shown == Choices[i])) desk.Shown = Choices[i];
        y += Line + Gap;

        Rect view = sky.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = KitRows.SectionBar(0f, view.width, null, "PhobosProspect_SectionOurs".Translate(), desk.Satellites.Count.ToString());
        if (desk.Satellites.Count == 0) at += KitText.Empty(new Rect(0f, at, view.width, 60f), "PhobosProspect_NoRecon".Translate()) + Gap;
        for (int i = 0; i < desk.Satellites.Count; i++) at = DrawSatellite(desk.Satellites[i], i, at, view.width);
        if (desk.Watchers.Count > 0)
        {
            at = KitRows.SectionBar(at + Gap, view.width, null, "PhobosProspect_SectionOthers".Translate(), desk.Watchers.Count.ToString());
            for (int i = 0; i < desk.Watchers.Count; i++)
            {
                DeskWatcher one = desk.Watchers[i];
                var row = new Rect(0f, at, view.width, 30f);
                if (sky.InView(at, 30f))
                {
                    KitRows.Row(row, i);
                    Picture(new Rect(4f, at + 3f, 24f, 24f), one.Icon, one.Tint);
                    KitText.Cut(new Rect(36f, at, view.width - 160f, 30f), one.Name);
                    KitText.Cut(new Rect(view.width - 122f, at, 118f, 30f), one.Over, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
                    if (Widgets.ButtonInvisible(row)) desk.GoToSatellite(one.Id);
                }
                at += 30f;
            }
        }
        sky.End(at);
    }

    float DrawSatellite(DeskSatellite one, int index, float y, float width)
    {
        const float left = 44f;
        float top = y, inner = width - left - 6f;
        var head = new Rect(0f, y, width, 26f);
        Picture(new Rect(4f, y + 2f, 34f, 34f), one.Icon, Color.white);
        Widgets.DrawHighlightIfMouseover(head);
        KitText.Cut(new Rect(left, y, inner * 0.6f, 26f), one.Name, bold: true);
        KitText.Cut(new Rect(left + inner * 0.6f, y, inner * 0.4f, 26f), one.Over, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
        if (Widgets.ButtonInvisible(head)) desk.GoToSatellite(one.Id);
        y += 26f;
        KitRows.ThinBar(new Rect(left, y + 2f, inner, 5f), one.Memory, one.Memory > 0.9f ? KitColours.Bad : one.Memory > 0.7f ? KitColours.Caution : KitColours.Good);
        y += 9f;
        string state = "PhobosProspect_SatMemory".Translate(one.Memory.ToStringPercent("F0").Named("FULL"), one.Pictures.Named("COUNT")).Resolve() + "  ·  "
            + "PhobosProspect_SatAsked".Translate(one.Asked.Named("COUNT")).Resolve() + "  ·  " + "PhobosProspect_SatTurns".Translate(one.TurnsLeft.Named("COUNT")).Resolve();
        KitText.Cut(new Rect(left, y, inner, 18f), one.Refused ?? state, GameFont.Tiny, one.Refused != null ? KitColours.Caution : KitColours.Quiet);
        y += 20f;
        y = Toggles(left, y, inner, "PhobosProspect_SatSweep".Translate(), Sweeps.Length, i => (("PhobosRadioRecon_Sweep" + Sweeps[i]).Translate(), one.Sweep == Sweeps[i]), i => desk.Sweep(one.Id, Sweeps[i]), either: false);
        y = Toggles(left, y, inner, "PhobosProspect_SatSenses".Translate(), one.Senses.Count, i => (one.Senses[i].Label, one.Senses[i].On), i => desk.Switch(one.Id, one.Senses[i].Sense, !one.Senses[i].On), either: true);
        float half = (inner - Gap) / 2f;
        if (KitButtons.Act(new Rect(left, y, half, 26f), "PhobosProspect_SatAsk".Translate(), one.Refused, "PhobosProspect_SatAskTip".Translate())) desk.AskCloseLook(one.Id);
        if (KitButtons.Act(new Rect(left + half + Gap, y, half, 26f), "PhobosProspect_SatForget".Translate(), one.Asked == 0 ? "PhobosProspect_SatNothingAsked".Translate().Resolve() : null,
            "PhobosProspect_SatForgetTip".Translate())) desk.ForgetAsked(one.Id);
        y += 26f + 10f;
        Widgets.DrawBoxSolid(new Rect(0f, y - 4f, width, 1f), new Color(1f, 1f, 1f, 0.1f));
        return Mathf.Max(y, top + 40f);
    }

    /// <summary>A line of small toggles after a word: one of a set, or each on or off by itself.</summary>
    static float Toggles(float x, float y, float width, string word, int count, System.Func<int, (string Label, bool On)> read, System.Action<int> press, bool either)
    {
        const float wordWidth = 62f, high = 20f;
        KitText.Cut(new Rect(x, y, wordWidth, high), word, GameFont.Tiny, KitColours.Quiet);
        float each = (width - wordWidth - Gap * (count - 1)) / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            (string label, bool on) = read(i);
            var at = new Rect(x + wordWidth + i * (each + Gap), y, each, high);
            if (either ? KitRows.Switch(at, label, on) : KitRows.Toggle(at, label, on)) press(i);
        }
        return y + high + Gap;
    }

    static void Picture(Rect at, Texture2D icon, Color tint)
    {
        GUI.color = tint;
        GUI.DrawTexture(at, icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }
}

/// <summary>The survey desk's small button among the world map's own (PR6), always shown: the desk says what to do when nothing is known yet.</summary>
[StaticConstructorOnStartup]
static class SurveyDeskButton
{
    public static readonly Texture2D Icon = KitIcons.Get("Phobos/Industry/UI/SurveyDesk", "UI/Designators/Mine");

    static SurveyDeskButton() => KitWorldButtons.Add(new KitWorldButton("PhobosIndustry_SurveyDesk", Icon,
        static () => "PhobosProspect_DeskButtonTip".Translate().Resolve(), Window_SurveyDesk.Press, null, static () => Find.WindowStack.IsOpen<Window_SurveyDesk>()));
}

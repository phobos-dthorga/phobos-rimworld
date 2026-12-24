using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Radio calls window (Radio 0.254.0, MC6 and MC8; docs/development/radio-menus-clear.md, "Look"): a station's calls in one place, for a long
/// look where the menus are for a quick call. The front panel across the top (the station's callsign, how many factions it reaches, the HF
/// bands as pips lit while open); beneath it the world map, with a line to each town in reach in the colour of how good it is, and beside it
/// what is on the air now as small cards with time left; then the factions under the shared search and order bar, in three groups: in reach,
/// hostile and in reach, and out of reach with the reason first. Who calls is chosen at its foot. A row's Call sends that colonist to this
/// desk, as the desk's own menu does.
/// <para>Radio 0.265.0 (MC8's hand-held way in): opened from a colonist's hand-held, the window calls on the go instead. That colonist calls,
/// from where they stand, through the station their radio reaches (<see cref="CallBook.OnTheGo"/>, the hand-held menu's own list); the front
/// panel is that station's, and a card's Call opens the hand-held's own line for it. Who calls is not changed there: it is their radio.</para>
/// <para>Presentation only: the rows are <see cref="CallBook"/>'s, what is on the air <see cref="OnAirNow"/>'s, a call the desk job's.</para>
/// <para>Cost: nothing while shut. Open, its rows are read again every <see cref="ReadTicks"/> ticks or when the net recomputes, through the
/// searches the faction calls already keep; only the rows in view are drawn; the map is the mail window's picture, drawn only while open.</para>
/// </summary>
public sealed class Window_RadioCalls : KitPanel
{
    const string CallsList = "PhobosRadioCalls";
    const int ReadTicks = 60;
    const float Gap = 8f, RowHigh = 30f, CardHigh = 66f, AirWidth = 300f, FootHigh = 34f, CallWidth = 90f, PipWidth = 30f;
    /// <summary>How far the HF board looks, as its own tab starts: the pips only say open or shut.</summary>
    const int PipsDayKm = 2000;

    static readonly Color CardPaper = new(0.92f, 0.88f, 0.79f), CardInk = new(0.13f, 0.11f, 0.09f), CardInkSoft = new(0.36f, 0.32f, 0.27f),
        ShipBlue = new(0.45f, 0.66f, 0.92f), PipShut = new(0.20f, 0.18f, 0.15f);

    CompRadio? station;
    /// <summary>The colonist calling on the go, when opened from a hand-held (Radio 0.265.0); null at a desk.</summary>
    readonly Pawn? onTheGo;
    /// <summary>The desk, or the station carrying a call on the go (null while none does).</summary>
    Thing? Desk => station?.parent;
    Map? home;
    string? noCarrier;
    Pawn? caller;
    MailMap? map;
    readonly KitScroll scroll = new();
    PhobosListBar<CallRow>? bar;
    List<CallRow> rows = new();
    List<OnAirItem> onAir = new();
    readonly List<MailMapPlace> places = new();
    readonly List<MailMapWay> ways = new();
    readonly Dictionary<Faction, MailMapWay> wayOf = new();
    IReadOnlyList<HfBoardBand> pips = Array.Empty<HfBoardBand>();
    bool hf;
    int readTick = -99999, netVersion = -1, rowsVersion, closedSeen = -1;
    Faction? chosen, hovered;

    Window_RadioCalls(CompRadio station, Pawn? caller)
    {
        this.station = station;
        home = station.parent.Map;
        this.caller = caller ?? BestCaller(home);
    }

    Window_RadioCalls(Pawn pawn)
    {
        onTheGo = caller = pawn;
        home = RadioRoutes.CallMap(pawn) ?? pawn.Map;
        station = CallBook.CarrierOnTheGo(pawn, out noCarrier)?.TryGetComp<CompRadio>();
    }

    protected override Vector2 WantedSize => new(1100f, 900f);

    protected override string Title => onTheGo != null
        ? "PhobosRadioCallsWin_TitleOnTheGo".Translate(onTheGo.LabelShort.Named("PAWN")).Resolve()
        : "PhobosRadioCallsWin_Title".Translate((Desk?.LabelShortCap ?? "").Named("STATION")).Resolve();

    /// <summary>Opens the calls window at a station, with a colonist to call, or the best talker free on its map.</summary>
    public static void Open(CompRadio station, Pawn? caller = null) => Open(new Window_RadioCalls(station, caller));

    /// <summary>Opens the calls window from a colonist's hand-held: they call on the go, from where they stand (Radio 0.265.0).</summary>
    public static void OpenOnTheGo(Pawn pawn)
    {
        if (!pawn.Spawned || pawn.Map == null) return;
        Open(new Window_RadioCalls(pawn));
        if (Seen.Wants("radio.calls-window-go", pawn)) Seen.Note("radio.calls-window-go", pawn, "opened", "Opened");
    }

    /// <summary>The station's button.</summary>
    public static Command_Action Button(CompRadio station) => new Phobos.Framework.Guide.Command_PhobosGuided(station.parent.def)
    {
        defaultLabel = "PhobosRadioCallsWin_Button".Translate(),
        defaultDesc = "PhobosRadioCallsWin_ButtonDesc".Translate(),
        icon = RadioTextures.RadioCalls,
        action = () => Open(station, Find.Selector.SelectedPawns.FirstOrDefault(pawn => pawn.IsColonistPlayerControlled && pawn.Map == station.parent.Map)),
    };

    public override void PostClose()
    {
        base.PostClose();
        map?.Free();
        map = null;
    }

    // ---- Reading ----

    PhobosListBar<CallRow> Bar => bar ??= new PhobosListBar<CallRow>(CallsList, new[]
    {
        new ListOrder<CallRow>("line", "PhobosRadioCallsWin_ByLine".Translate(), static (a, b) => LineOf(b).CompareTo(LineOf(a))),
        new("faction", "PhobosRadioList_ByFaction".Translate(), static (a, b) => string.Compare(a.Faction.Name, b.Faction.Name, StringComparison.CurrentCultureIgnoreCase)),
        new("distance", "PhobosRadioList_ByDistance".Translate(), static (a, b) => a.Km.CompareTo(b.Km)),
    }, static (row, looked) => ListViewRule.Matches(looked, row.Faction.Name, row.Settlement?.Label ?? "", row.Why ?? ""),
        static (a, b) => string.Compare(a.Faction.Name, b.Faction.Name, StringComparison.CurrentCultureIgnoreCase), () => scroll.ToTop());

    static int LineOf(CallRow row) => row.Link is { } link ? (int)RadioDiplomacy.Line(link) : -1;

    void Read()
    {
        int now = Find.TickManager.TicksGame;
        if (home == null) return;
        int version = RadioNet.For(home).Version;
        // A call closed since the last read (Radio 0.362.1): its caller is free now, even with the game paused.
        if (now - readTick < ReadTicks && now >= readTick && version == netVersion && RadioCallDialog.Closed == closedSeen) return;
        (readTick, netVersion, closedSeen) = (now, version, RadioCallDialog.Closed);
        if (onTheGo != null)
        {
            // On the go: where they call from and the station that carries it can change as they walk.
            home = RadioRoutes.CallMap(onTheGo) ?? onTheGo.Map ?? home;
            station = CallBook.CarrierOnTheGo(onTheGo, out noCarrier)?.TryGetComp<CompRadio>();
            rows = CallBook.OnTheGo(onTheGo, home);
        }
        else
        {
            if (caller is { } who && (who.Dead || who.Map != home || !who.IsColonistPlayerControlled)) caller = BestCaller(home);
            rows = CallBook.AtDesk(Desk!, caller);
        }
        rowsVersion++;
        onAir = OnAirNow.For(home);
        hf = station != null && station.Bands.Any(band => band.path == BandPath.Hf);
        pips = hf ? HfBoard.Of(station!, PipsDayKm).Bands : Array.Empty<HfBoardBand>();
        ReadMap();
        Thing? noted = Desk ?? onTheGo;
        if (noted != null && Seen.Wants("radio.calls-window", noted)) Seen.Note("radio.calls-window", noted, rows.Count(row => row.Reached) + " in reach, " + onAir.Count + " on the air");
        if (noted != null && onAir.Count > 0 && Seen.Wants("radio.on-air-now", noted)) Seen.Note("radio.on-air-now", noted, string.Join(", ", onAir.Select(item => item.Kind)));
    }

    void ReadMap()
    {
        places.Clear();
        ways.Clear();
        wayOf.Clear();
        PlanetTile home = this.home!.Tile;
        if (this.home.Parent is { } own) places.Add(new MailMapPlace(own, own.LabelCap, own.Faction?.Color ?? Color.white, true, 0, own.LabelCap));
        foreach (CallRow row in rows)
        {
            if (row.Settlement is not { Destroyed: false } town) continue;
            string tip = row.Link is { } link ? FactionCallText.Call(link, home) : row.Faction.Name + ": " + row.Why;
            places.Add(new MailMapPlace(town, town.LabelCap, row.Reached ? row.Faction.Color : KitColours.Dim, false, 0, tip));
            if (row.Link is not { } reached) continue;
            var way = new MailMapWay(new List<MailMapLeg> { new(home, town.Tile, RadioPathView.OutcomeColor(RadioDiplomacy.Line(reached)), reached.Way != null) }, null, null, tip);
            ways.Add(way);
            wayOf[row.Faction] = way;
        }
        foreach (OnAirItem item in onAir)
            if (item.Tile.Valid)
                places.Add(new MailMapPlace(null, item.Call, KindColour(item.Kind), false, 0, item.Call + ", " + item.What) { Tile = item.Tile });
        var tiles = new List<PlanetTile> { home };
        tiles.AddRange(ways.Select(way => way.Legs[0].To));
        tiles.AddRange(onAir.Where(item => item.Tile.Valid).Select(item => item.Tile));
        map?.Show(tiles);
    }

    // ---- Drawing ----

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (onTheGo != null ? onTheGo.Dead || !onTheGo.Spawned || !onTheGo.IsColonistPlayerControlled
            : station == null || !station.parent.Spawned || station.parent.Faction != Faction.OfPlayer) { Close(); return; }
        Read();
        float y = body.y;
        y = FrontPanel(new Rect(body.x, y, body.width, 2f * StationPanel.Margin + StationPanel.LcdHeight)) + Gap;
        float middleHigh = Mathf.Clamp(body.height * 0.32f, 190f, 270f);
        var middle = new Rect(body.x, y, body.width, middleHigh);
        var mapRect = new Rect(middle.x, middle.y, middle.width - AirWidth - Gap, middle.height);
        map ??= NewMap(mapRect.width / (mapRect.height - MailMap.FootHigh));
        MailMapWay? shown = hovered is { } over && wayOf.TryGetValue(over, out MailMapWay? lit) ? lit : chosen is { } picked && wayOf.TryGetValue(picked, out MailMapWay? kept) ? kept : null;
        if (map.Draw(mapRect, places, ways, chosen != null ? rows.FirstOrDefault(row => row.Faction == chosen)?.Settlement : null, shown, Array.Empty<PlanetTile>(), null) is { } clicked)
            chosen = rows.FirstOrDefault(row => row.Settlement == clicked.Place)?.Faction;
        OnAir(new Rect(mapRect.xMax + Gap, middle.y, AirWidth, middle.height));
        y = middle.yMax + Gap;
        var foot = new Rect(body.x, body.yMax - FootHigh, body.width, FootHigh);
        Factions(new Rect(body.x, y, body.width, foot.y - Gap - y));
        Foot(foot);
    }

    MailMap NewMap(float aspect)
    {
        readTick = -99999;
        return new MailMap(aspect) { OwnLegend = Legend };
    }

    /// <summary>The station's front panel: its callsign, how many factions it reaches, what is on the air, the hour, and the HF bands as pips.</summary>
    float FrontPanel(Rect panel)
    {
        StationPanel.Plate(panel);
        string call = QslCalls.Home(home!.Tile);
        int reached = rows.Count(row => row.Reached);
        Rect lcd = StationPanel.Display(panel, call.Length > 0 ? call : Desk?.LabelShortCap ?? onTheGo?.LabelShortCap ?? "",
            "PhobosRadioCallsWin_PanelReach".Translate(reached.Named("COUNT")).Resolve(),
            onAir.Count > 0 ? "PhobosRadioCallsWin_PanelOnAir".Translate(onAir.Count.Named("COUNT")).Resolve() : "PhobosRadioCallsWin_PanelQuiet".Translate().Resolve(),
            "PhobosRadioHf_PanelHour".Translate("PhobosRadioHf_Hour".Translate(((int)HfForecast.LocalHour(home)).ToString("00").Named("HOUR")).Named("HOUR")).Resolve());
        Rect line = StationPanel.DisplayLine(lcd);
        if (!hf)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.AmberDim)) Widgets.Label(line, "PhobosRadioCallsWin_PanelNoHf".Translate());
        }
        else
        {
            float x = line.x;
            foreach (HfBoardBand band in pips)
            {
                bool open = band.FarthestKm > 0;
                var pip = new Rect(x, line.y + 3f, PipWidth - 4f, line.height - 6f);
                Color colour = HfRose.ColorOf(band.Index);
                Widgets.DrawBoxSolid(pip, open ? colour : PipShut);
                GUI.color = open ? Color.white : colour;
                Widgets.DrawBox(pip);
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, open ? Color.black : colour)) Widgets.Label(pip, band.Band.ShortLabel);
                GUI.color = Color.white;
                if (Mouse.IsOver(pip))
                    TooltipHandler.TipRegion(pip, (open ? "PhobosRadioCallsWin_PipOpen" : "PhobosRadioCallsWin_PipShut")
                        .Translate(band.Band.LabelCap.Named("BAND"), WorldDistance.Text(band.FarthestKm).Named("KM")).Resolve());
                x += PipWidth;
            }
        }
        StationPanel.Lamp(line, "PhobosRadioCallsWin_Lamp".Translate(), onAir.Count > 0, StationPanel.OnAir, "PhobosRadioCallsWin_LampTip".Translate());
        return panel.yMax;
    }

    /// <summary>What is on the air now, as small cards: callsign, what it is, time left as a bar, and a Call (or Hail) button.</summary>
    void OnAir(Rect rect)
    {
        Widgets.DrawBoxSolid(rect, new Color(0.035f, 0.047f, 0.063f));
        // A section bar draws from x 0: in a group of its own it lines up with the cards.
        Widgets.BeginGroup(rect);
        try
        {
            float y = KitRows.SectionBar(0f, rect.width, RadioTextures.CallsOnAir, "PhobosRadioCallsWin_OnAir".Translate(), onAir.Count.ToString());
            if (onAir.Count == 0)
            {
                KitText.Empty(new Rect(6f, y, rect.width - 12f, rect.height - y), "PhobosRadioCallsWin_OnAirNone".Translate());
                return;
            }
            int fits = Mathf.Max(1, (int)((rect.height - y) / (CardHigh + 4f)));
            for (int i = 0; i < onAir.Count && i < fits; i++)
            {
                var card = new Rect(4f, y + i * (CardHigh + 4f), rect.width - 8f, CardHigh);
                if (i == fits - 1 && onAir.Count > fits)
                {
                    KitText.Quiet(card, "PhobosRadioCallsWin_OnAirMore".Translate((onAir.Count - i).Named("COUNT")));
                    break;
                }
                Card(card, onAir[i]);
            }
        }
        finally
        {
            Widgets.EndGroup();
        }
    }

    void Card(Rect card, OnAirItem item)
    {
        Color kind = KindColour(item.Kind);
        Widgets.DrawBoxSolid(card, CardPaper);
        Widgets.DrawBoxSolid(new Rect(card.x, card.y, 6f, card.height), kind);
        GUI.color = CardInk;
        Widgets.DrawBox(card);
        GUI.color = Color.white;
        var inner = new Rect(card.x + 12f, card.y + 3f, card.width - CallWidth - 22f, card.height - 6f);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, CardInk)) Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), item.Call.Truncate(inner.width));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, CardInkSoft)) Widgets.Label(new Rect(inner.x, inner.y + 27f, inner.width, 16f), item.What.Truncate(inner.width));
        KitRows.ThinBar(new Rect(inner.x, inner.yMax - 12f, inner.width * 0.55f, 5f), item.ShareLeft, kind);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, CardInkSoft))
            Widgets.Label(new Rect(inner.x + inner.width * 0.55f + 6f, inner.yMax - 17f, inner.width * 0.45f, 16f),
                "PhobosRadioCallsWin_Left".Translate(item.TicksLeft.ToStringTicksToPeriod().Named("TIME")).Resolve());
        TooltipHandler.TipRegion(card, item.Call + "\n" + item.What);
        var button = new Rect(card.xMax - CallWidth - 6f, card.y + (card.height - 28f) / 2f, CallWidth, 28f);
        string? refused = item.NeedsHf && !hf ? "PhobosRadioDx_NoHf".Translate().Resolve() : caller == null ? "PhobosRadioCallsWin_NoCaller".Translate().Resolve() : null;
        string label = (item.Kind == OnAirKind.Ship ? "PhobosRadioCallsWin_Hail" : "PhobosRadioCallsWin_Call").Translate();
        if (KitButtons.Act(button, label, refused)) Work(item);
    }

    /// <summary>The menu that works this one from this station, with its own refusals: the same lines as the station's right-click.</summary>
    void Work(OnAirItem item)
    {
        if (caller is not { } who) return;
        if (onTheGo != null)
        {
            // On the go: the hand-held's own line for it, with its own refusals.
            List<FloatMenuOption> going = HandheldCalls.OnAirOf(onTheGo, item.Kind);
            if (going.Count > 0) Find.WindowStack.Add(new FloatMenu(going));
            return;
        }
        if (station == null) return;
        List<FloatMenuOption> options = item.Kind switch
        {
            OnAirKind.Rare => Phobos.Radio.Work.CallRareStationMenu.For(station, who).ToList(),
            OnAirKind.Expedition => Phobos.Radio.Work.WorkExpeditionMenu.For(station, who).ToList(),
            OnAirKind.Contest => Phobos.Radio.Work.WorkContestMenu.For(station, who).ToList(),
            _ => Phobos.Radio.Work.HailShipMenu.For(station.parent, who).ToList(),
        };
        if (options.Count == 0)
        {
            Messages.Message("PhobosRadioCallsWin_NothingHere".Translate(item.Call.Named("CALL"), station.parent.LabelShort.Named("STATION")), station.parent,
                MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>The factions, under the shared bar: in reach, hostile and in reach, then out of reach with the reason first.</summary>
    void Factions(Rect rect)
    {
        PhobosListBar<CallRow> list = Bar;
        list.Refresh(rows, rowsVersion);
        float top = rect.y + list.Draw(new Rect(rect.x, rect.y, Mathf.Min(rect.width, 560f), 0f)) + 4f;
        var outer = new Rect(rect.x, top, rect.width, rect.yMax - top);
        IReadOnlyList<CallRow> shown = list.Shown;
        if (shown.Count == 0)
        {
            KitText.Empty(outer, (rows.Count == 0 ? "PhobosRadioCallsWin_NoFactions" : "PhobosRadioList_NoneShownRows").Translate());
            return;
        }
        string? refused = onTheGo != null ? null
            : caller is { } who && Desk != null ? CallBook.Refusal(Desk, who) : "PhobosRadioCallsWin_NoCaller".Translate().Resolve();
        hovered = null;
        Rect view = scroll.Begin(outer);
        float y = 0f;
        y = Group(view.width, y, RadioTextures.RadioCalls, "PhobosRadioCallsWin_InReach".Translate(), shown.Where(row => row.Reached && !row.Hostile).ToList(), refused);
        y = Group(view.width, y, RadioTextures.RadioCalls, "PhobosRadioCallsWin_Hostile".Translate(), shown.Where(row => row.Reached && row.Hostile).ToList(), refused);
        y = Group(view.width, y, RadioTextures.CallsOutOfReach, "PhobosRadioCallsWin_OutOfReach".Translate(), shown.Where(row => !row.Reached).ToList(), refused);
        scroll.End(y);
    }

    float Group(float width, float y, Texture2D icon, string label, List<CallRow> group, string? refused)
    {
        if (group.Count == 0) return y;
        y = KitRows.SectionBar(y, width, icon, label, group.Count.ToString());
        for (int i = 0; i < group.Count; i++, y += RowHigh)
            if (scroll.InView(y, RowHigh)) Row(new Rect(0f, y, width, RowHigh), i, group[i], refused);
        return y + 6f;
    }

    void Row(Rect row, int index, CallRow call, string? refused)
    {
        KitRows.Row(row, index, call.Faction == chosen);
        if (Mouse.IsOver(row)) hovered = call.Faction;
        KitRows.Edge(row, call.Reached ? call.Faction.Color : KitColours.Caution);
        StationPanel.FactionIcon(call.Faction, new Rect(row.x + 8f, row.y + 5f, 20f, 20f));
        string place = call.Settlement != null ? call.Faction.Name + ", " + call.Settlement.LabelCap : call.Faction.Name;
        string km = call.Settlement != null ? "PhobosRadioCallsWin_Km".Translate(WorldDistance.Text(call.Km).Named("KM")).Resolve() : "";
        float x = row.x + 34f;
        if (call.Link is not { } link)
        {
            // Out of reach: the reason first, with what would help, then who.
            float whyWidth = row.width * 0.58f;
            KitButtons.Reason(new Rect(x, row.y, whyWidth, row.height), call.Why ?? "");
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, KitColours.Quiet))
                Widgets.Label(new Rect(x + whyWidth + 8f, row.y, row.xMax - x - whyWidth - 14f, row.height), (place + (km.Length > 0 ? "  ·  " + km : "")).Truncate(row.xMax - x - whyWidth - 14f));
            return;
        }
        float nameWidth = row.width * 0.40f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.white)) Widgets.Label(new Rect(x, row.y, nameWidth, row.height), place.Truncate(nameWidth));
        x += nameWidth + 6f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, KitColours.Quiet)) Widgets.Label(new Rect(x, row.y, 70f, row.height), km);
        x += 78f;
        LinkOutcome outcome = RadioDiplomacy.Line(link);
        x += KitRows.Pill(x, row.y + (row.height - KitRows.PillHeight) / 2f, LinkText.OutcomeLabel(outcome), RadioPathView.OutcomeColor(outcome)) + 8f;
        string through = call.Via is not { } via ? "" : onTheGo != null ? HandheldCalls.ThroughText(onTheGo, via)
            : "PhobosRadioGo_Through".Translate(via.LabelShort.Named("STATION")).Resolve();
        string route = (link.ByCable ? "PhobosRadioCable_Short".Translate().Resolve() : link.Band?.ShortLabel ?? "") + (through.Length > 0 ? "  ·  " + through : "");
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
            Widgets.Label(new Rect(x, row.y, row.xMax - CallWidth - 12f - x, row.height), route.Truncate(row.xMax - CallWidth - 12f - x));
        string tip = FactionCallText.Call(link, home!.Tile);
        var button = new Rect(row.xMax - CallWidth - 6f, row.y + 2f, CallWidth, row.height - 4f);
        TooltipHandler.TipRegion(new Rect(row.x, row.y, button.x - row.x, row.height), tip);
        if (KitButtons.Act(button, "PhobosRadioCallsWin_Call".Translate(), call.Refused ?? refused, tip) && caller is { } who)
        {
            if (onTheGo != null)
            {
                CallBook.CallOnTheGo(onTheGo, call.Faction);
                if (Seen.Wants("radio.calls-window-go", onTheGo, "Call")) Seen.Note("radio.calls-window-go", onTheGo, call.Faction.Name, "Call");
            }
            else if (Desk != null)
            {
                CallBook.Call(Desk, who, call.Faction);
                if (Seen.Wants("radio.calls-window-call", Desk)) Seen.Note("radio.calls-window-call", Desk, call.Faction.Name);
            }
        }
        if (Widgets.ButtonInvisible(new Rect(row.x, row.y, button.x - row.x, row.height), doMouseoverSound: false)) chosen = call.Faction;
    }

    /// <summary>Who calls: a colonist on this map, chosen from a menu.</summary>
    void Foot(Rect foot)
    {
        Widgets.DrawBoxSolid(foot, new Color(0f, 0f, 0f, 0.25f));
        float x = foot.x + 6f;
        if (caller != null)
        {
            Widgets.ThingIcon(new Rect(x, foot.y + 3f, foot.height - 6f, foot.height - 6f), caller);
            x += foot.height;
        }
        string who = caller != null
            ? "PhobosRadioCallsWin_Caller".Translate(caller.LabelShort.Named("PAWN"), (caller.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).Named("SOCIAL")).Resolve()
            : "PhobosRadioCallsWin_NoCaller".Translate().Resolve();
        if (onTheGo != null)
        {
            // On the go the caller is the radio's own colonist: they call from where they stand, through the station named, or are told why not.
            who = Desk is { } carrier
                ? "PhobosRadioCallsWin_CallerOnTheGo".Translate(onTheGo.LabelShort.Named("PAWN"), HandheldCalls.ThroughText(onTheGo, carrier).Named("THROUGH")).Resolve()
                : onTheGo.LabelShort + ": " + (noCarrier ?? "");
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(x, foot.y, foot.width * 0.75f, foot.height), who.Truncate(foot.width * 0.75f));
        var change = new Rect(foot.xMax - 186f, foot.y + 3f, 180f, foot.height - 6f);
        if (!KitButtons.Act(change, "PhobosRadioCallsWin_ChangeCaller".Translate(), onTheGo != null ? "PhobosRadioCallsWin_CallerIsRadio".Translate(onTheGo.LabelShort.Named("PAWN")).Resolve() : null)
            || home == null) return;
        List<FloatMenuOption> options = Callers(home)
            .Select(pawn => new FloatMenuOption(pawn.LabelShort + " (" + (pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0) + ")", () =>
            {
                caller = pawn;
                readTick = -99999;
            }, pawn, Color.white)).ToList();
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioCallsWin_NoCaller".Translate(), null));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void Legend(Rect foot)
    {
        float x = foot.x + 8f;
        foreach (LinkOutcome outcome in new[] { LinkOutcome.Clean, LinkOutcome.Workable, LinkOutcome.Marginal })
        {
            Color colour = RadioPathView.OutcomeColor(outcome);
            Widgets.DrawBoxSolid(new Rect(x, foot.center.y - 1f, 18f, 2f), colour);
            x += 22f;
            string word = LinkText.OutcomeLabel(outcome);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Color.white))
            {
                float wide = Text.CalcSize(word).x + 4f;
                Widgets.Label(new Rect(x, foot.y, wide, foot.height), word);
                x += wide + 12f;
            }
        }
    }

    static Color KindColour(OnAirKind kind) => kind switch
    {
        OnAirKind.Rare => StationPanel.OnAir,
        OnAirKind.Expedition => KitColours.Caution,
        OnAirKind.Contest => KitColours.Good,
        _ => ShipBlue,
    };

    /// <summary>The colonists on a map who could call: free to be ordered and able to talk, the best talkers first.</summary>
    static IEnumerable<Pawn> Callers(Map map) => map.mapPawns.FreeColonistsSpawned
        .Where(pawn => !pawn.Downed && RadioUsers.Able(pawn))
        .OrderByDescending(pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0);

    static Pawn? BestCaller(Map map) => Callers(map).FirstOrDefault();
}

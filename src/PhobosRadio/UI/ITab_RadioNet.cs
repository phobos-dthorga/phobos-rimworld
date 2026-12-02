using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The station's Net tab: every radio on the map against this station.
/// <para>Radio 0.143.0, the new look (the owner, 3 Dec 2026: "desperately needs to be brought in-line with the other UIs of our Radio mod";
/// docs/development/radio-visuals.md, "The Net tab's new look"): the station's front panel, as the Log tab's, with an on-air lamp and how many
/// radios have each outcome; the channels as blocks in their kind's colour, a slot for each radio that can share one; and the radios in three
/// lists, those on a channel first, each with a portrait, its outcome and an S-meter. Presentation only: it reads <see cref="NetRoster"/>.</para>
/// <para>Cost: nothing until it is open. Open, the page is put together about once a second (<see cref="NetRoster"/>), and only the rows in
/// view are drawn.</para>
/// </summary>
public class ITab_RadioNet : StationTab
{
    private const string GuardKey = "The radio's Net tab";
    private const float ShareBarHeight = 5f;
    private const float LampWidth = 62f;

    private static readonly Color OnAir = new(0.80f, 0.17f, 0.13f);
    private static readonly Color OnAirInk = new(1f, 0.93f, 0.88f);
    /// <summary>The lamp's red, light enough to read on the red a sending row is washed in.</summary>
    private static readonly Color SendingInk = new(1f, 0.52f, 0.45f);
    private static readonly Color Neutral = new(0.64f, 0.64f, 0.64f);

    /// <summary>The outcomes as the panel counts them, best first.</summary>
    private static readonly LinkOutcome[] BestFirst = { LinkOutcome.Clean, LinkOutcome.Workable, LinkOutcome.Marginal, LinkOutcome.NoContact };

    private Vector2 scroll;
    private float viewHeight = 600f;

    public ITab_RadioNet() : base(560f, "PhobosRadio_TabNet") { }

    protected override void FillTab()
    {
        if (SelThing is not { Spawned: true } station || station.TryGetComp<CompRadio>() is not { } radio) return;
        var outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(10f);
        if (UiGuard.Resting(GuardKey))
        {
            UiGuard.Fallback(outer);
            return;
        }
        float width = outer.width - 16f;
        Widgets.BeginScrollView(outer, ref scroll, new Rect(0f, 0f, width, viewHeight));
        try
        {
            RadioNet net = RadioNet.For(station.Map);
            NetPage page = NetRoster.Of(station, net);
            float y = FrontPanel(station, radio, net, page, width, 0f);
            if (!page.Works) y = LinkSheetView.Note("PhobosRadio_StationWaitingPower".Translate(), PhobosWidgets.Bad, width, y);
            else
            {
                y = ChannelBlocks(station, net, page, width, y);
                y = Radios(station, net, page, width, y, scroll.y, scroll.y + outer.height);
            }
            viewHeight = y + 10f;
            if (Seen.Wants("radio.net-tab-look", station, RadioMod.Settings.displayMode.ToString()))
                Seen.Note("radio.net-tab-look", station, page.Places[(int)NetPlace.OnChannel] + " of " + page.Rows.Count + " on a channel",
                    RadioMod.Settings.displayMode.ToString());
        }
        catch (System.Exception e) { UiGuard.Report(GuardKey, e); }
        finally
        {
            Widgets.EndScrollView();
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            GUI.color = Color.white;
        }
    }

    // ---------- the front panel ----------

    /// <summary>The station's front panel: the callsign and how many radios are on it, its antennas, the power it sends, the on-air lamp, and
    /// how many radios have each outcome.</summary>
    private static float FrontPanel(Thing station, CompRadio radio, RadioNet net, NetPage page, float width, float y)
    {
        var panel = new Rect(0f, y, width, StationPanel.Margin + StationPanel.LcdHeight + 6f + StationPanel.CounterHeight + 6f + ShareBarHeight + StationPanel.Margin);
        StationPanel.Plate(panel);
        string call = QslCalls.Home(station.Map.Tile);
        string count = page.Works
            ? "PhobosRadioNet_PanelCount".Translate(page.Places[(int)NetPlace.OnChannel].Named("INTOUCH"), page.Rows.Count.Named("TOTAL"))
            : "PhobosRadioNet_PanelOff".Translate();
        // An antenna's line is worked out with the links, which a station that is off has none of.
        Rect lcd = StationPanel.Display(panel, call.Length > 0 ? call : station.LabelShortCap, count, page.Works ? net.AntennaLine(station) : "", "");
        Rect line = StationPanel.DisplayLine(lcd);
        StationPanel.PowerLine(radio, new Rect(line.x, line.y, line.width - LampWidth - 6f, line.height));
        Lamp(new Rect(line.xMax - LampWidth, line.y + 2f, LampWidth, 17f), page.Works && net.StationKeyed(station), station);

        float countersEnd = StationPanel.Counters(lcd, lcd.yMax + 6f, BestFirst.Select(outcome =>
            (page.Outcomes[(int)outcome], LinkText.OutcomeLabel(outcome).CapitalizeFirst(),
                page.Outcomes[(int)outcome] > 0 ? RadioPathView.OutcomeColor(outcome) : ColoredText.SubtleGrayColor)).ToArray());
        ShareBar(new Rect(lcd.x, countersEnd + 6f, lcd.width, ShareBarHeight), page);
        return panel.yMax + 8f;
    }

    /// <summary>The on-air lamp: lit red while the station is answering anyone.</summary>
    private static void Lamp(Rect rect, bool lit, Thing station)
    {
        if (lit) Widgets.DrawBoxSolid(rect, OnAir);
        GUI.color = lit ? OnAirInk : StationPanel.AmberDim;
        Widgets.DrawBox(rect);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, lit ? OnAirInk : StationPanel.AmberDim))
            Widgets.Label(rect, "PhobosRadioNet_OnAir".Translate());
        GUI.color = Color.white;
        TooltipHandler.TipRegionByKey(rect, "PhobosRadioNet_OnAirTip");
        if (lit) Seen.Note("radio.net-tab-on-air", station);
    }

    /// <summary>The radios' outcomes as shares of one bar, best at the left.</summary>
    private static void ShareBar(Rect rect, NetPage page)
    {
        Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.35f));
        if (page.Rows.Count == 0) return;
        float x = rect.x;
        foreach (LinkOutcome outcome in BestFirst)
        {
            float share = rect.width * page.Outcomes[(int)outcome] / page.Rows.Count;
            if (share <= 0f) continue;
            Widgets.DrawBoxSolid(new Rect(x, rect.y, Mathf.Max(1f, share - 1f), rect.height), RadioPathView.OutcomeColor(outcome));
            x += share;
        }
    }

    // ---------- the channels ----------

    private const float BlockHeight = 50f;
    private const float BlockGap = 4f;

    /// <summary>The station's channels as blocks: each use in its kind's colour with a slot for each radio that can share it, the one sending
    /// now lit and named, and the free channels in grey.</summary>
    private static float ChannelBlocks(Thing station, RadioNet net, NetPage page, float width, float y)
    {
        StationChannels channels = page.Channels;
        y = PhobosRows.SectionBar(y, width, RadioTextures.Signal, "PhobosRadioNet_Channels".Translate(),
            "PhobosRadioNet_ChannelsCount".Translate(channels.InUse.Named("INUSE"), channels.Channels.Named("CHANNELS")));
        if (channels.Channels <= 0) return StationPanel.DimLine(width, y, "PhobosRadioNet_NoChannels".Translate());
        int perRow = channels.Channels <= 4 ? channels.Channels : channels.Channels <= 8 ? 4 : 6;
        float unit = (width - (perRow - 1) * BlockGap) / perRow;
        float x = 0f;
        foreach (NetUse use in page.Uses)
        {
            float blockWidth = Mathf.Min(width, use.Width * unit + (use.Width - 1) * BlockGap);
            if (x > 0f && x + blockWidth > width + 0.5f)
            {
                x = 0f;
                y += BlockHeight + BlockGap;
            }
            Block(new Rect(x, y, blockWidth, BlockHeight), station, net, page, use);
            x += blockWidth + BlockGap;
        }
        y += BlockHeight + 3f;

        // The width, and the room left for each kind in use: as many more could join before anyone waits.
        var line = new StringBuilder("PhobosRadioNet_Width".Translate(WidthKHz(channels).Named("WIDTH")).Resolve());
        foreach (KindLedger kind in channels.Kinds)
            if (kind.Served > 0) line.Append("  ·  ").Append("PhobosRadioNet_Room".Translate(kind.Kind.LabelCap.Named("KIND"), kind.Room.Named("ROOM")).Resolve());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
        {
            string text = line.ToString();
            float height = Text.CalcHeight(text, width - 8f);
            Widgets.Label(new Rect(4f, y, width - 8f, height), text);
            return y + height + 8f;
        }
    }

    private static string WidthKHz(StationChannels channels) =>
        ((channels.WidthHz > 0 ? channels.WidthHz : RadioRulesDef.Current.channelWidthHz) / 1000f).ToString("0.#");

    private static void Block(Rect rect, Thing station, RadioNet net, NetPage page, NetUse use)
    {
        string number = use.Width > 1
            ? "PhobosRadioNet_ChannelSpan".Translate((use.Start + 1).Named("FIRST"), (use.Start + use.Width).Named("LAST"))
            : "PhobosRadioNet_Channel".Translate((use.Start + 1).Named("CHANNEL"));
        if (use.Kind == null)
        {
            Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.20f));
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            Widgets.DrawBox(rect);
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
            {
                Widgets.Label(new Rect(rect.x + 9f, rect.y + 2f, rect.width - 12f, 16f), number);
                Widgets.Label(new Rect(rect.x + 9f, rect.y + 30f, rect.width - 12f, 16f), "PhobosRadioNet_Free".Translate());
            }
            return;
        }

        Color colour = ChannelKindLook.Of(use.Kind);
        int sending = -1;
        for (int i = 0; i < use.Radios.Count && sending < 0; i++) if (NetRoster.Speaking(station, net, use.Radios[i])) sending = i;
        Widgets.DrawBoxSolid(rect, new Color(colour.r, colour.g, colour.b, sending >= 0 ? 0.26f : 0.12f));
        PhobosRows.Edge(rect, colour);
        Widgets.DrawHighlightIfMouseover(rect);

        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, ColoredText.SubtleGrayColor))
        {
            string sharing = use.Turns > 1 ? "PhobosRadioNet_Sharing".Translate(use.Sharing.Named("SHARING"), use.Turns.Named("TURNS")).Resolve() : "";
            Widgets.Label(new Rect(rect.x, rect.y + 2f, rect.width - 6f, 16f), sharing);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(rect.x + 9f, rect.y + 2f, rect.width - 12f, 16f), "<b>" + number + "</b>");

        Slots(new Rect(rect.x + 9f, rect.y + 20f, rect.width - 16f, 7f), use, sending, colour);

        string under = sending >= 0 ? use.Radios[sending].Name : use.Kind.LabelCap.Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, sending >= 0 ? StationPanel.Amber : colour))
            Widgets.Label(new Rect(rect.x + 9f, rect.y + 30f, rect.width - 14f, 16f), under.Truncate(rect.width - 14f));
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, BlockTip(page, use, number));
    }

    /// <summary>A slot for each radio that can share the channel, filled for those that do; past a dozen, a bar.</summary>
    private static void Slots(Rect rect, NetUse use, int sending, Color colour)
    {
        if (use.Turns > 12)
        {
            PhobosRows.ThinBar(new Rect(rect.x, rect.y + 2f, rect.width, 3f), (float)use.Sharing / use.Turns, colour);
            return;
        }
        float slot = (rect.width - (use.Turns - 1) * 2f) / use.Turns;
        for (int i = 0; i < use.Turns; i++)
            Widgets.DrawBoxSolid(new Rect(rect.x + i * (slot + 2f), rect.y, slot, rect.height),
                i == sending ? StationPanel.Amber : i < use.Sharing ? new Color(colour.r, colour.g, colour.b, 0.75f) : new Color(0f, 0f, 0f, 0.35f));
    }

    private static string BlockTip(NetPage page, NetUse use, string number)
    {
        var tip = new StringBuilder();
        tip.Append((number + ": " + use.Kind!.label).Colorize(ColoredText.TipSectionTitleColor));
        tip.Append('\n').Append(use.Kind.description);
        if (use.Radios.Count > 0)
            tip.Append("\n\n").Append("PhobosRadioNet_BlockWho".Translate(string.Join(", ", use.Radios.Select(row => row.Name)).Named("NAMES")).Resolve());
        tip.Append('\n').Append("PhobosRadioNet_Room".Translate(use.Kind.LabelCap.Named("KIND"), page.Channels.Of(use.Kind).Room.Named("ROOM")).Resolve());
        return tip.ToString();
    }

    // ---------- the radios ----------

    private const float RowHeight = 42f;
    private const float PortraitSize = 34f;
    private const float TextLeft = 50f;

    private static float Radios(Thing station, RadioNet net, NetPage page, float width, float y, float top, float bottom)
    {
        if (page.Rows.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadio_StationNoRadios".Translate());
        int at = 0;
        foreach (NetPlace place in System.Enum.GetValues<NetPlace>())
        {
            int count = page.Places[(int)place];
            // The first list always shows, so that nobody being on a channel is said and not merely absent.
            if (count == 0 && place != NetPlace.OnChannel) continue;
            y = PhobosRows.SectionBar(y, width, PlaceIcon(place), PlaceLabel(place), count.ToString());
            if (count == 0)
            {
                y = StationPanel.DimLine(width, y, "PhobosRadioNet_NobodyOn".Translate());
                continue;
            }
            for (int i = 0; i < count; i++, at++)
            {
                if (y + RowHeight >= top && y <= bottom) Row(new Rect(0f, y, width, RowHeight), station, net, page.Rows[at], i % 2 == 1);
                y += RowHeight;
            }
            y += 6f;
        }
        return y;
    }

    private static Texture2D PlaceIcon(NetPlace place) => place switch
    {
        NetPlace.OnChannel => RadioLogIcons.Friends,
        NetPlace.InReach => RadioLogIcons.Reach,
        _ => RadioTextures.SignalFor(LinkOutcome.NoContact),
    };

    private static string PlaceLabel(NetPlace place) => place switch
    {
        NetPlace.OnChannel => "PhobosRadioNet_ListOn".Translate(),
        NetPlace.InReach => "PhobosRadioNet_ListInReach".Translate(),
        _ => "PhobosRadioNet_ListOut".Translate(),
    };

    /// <summary>One radio: who has it, its outcome and what it is doing, then its figures, or why it fails; at the right, the station's S-meter
    /// on it. A click opens the link window; one on the portrait finds them on the map.</summary>
    private static void Row(Rect row, Thing station, RadioNet net, NetRow radio, bool shaded)
    {
        LinkEvaluation link = radio.Link;
        Color outcome = RadioPathView.OutcomeColor(link.Outcome);
        bool sending = NetRoster.Speaking(station, net, radio);
        if (shaded) Widgets.DrawAltRect(row);
        if (sending) Widgets.DrawBoxSolid(row, new Color(OnAir.r, OnAir.g, OnAir.b, 0.14f));
        Widgets.DrawHighlightIfMouseover(row);
        PhobosRows.Edge(row, outcome);

        var portrait = new Rect(row.x + 8f, row.y + 4f, PortraitSize, PortraitSize);
        Portrait(portrait, radio.Shown, sending ? OnAir : new Color(1f, 1f, 1f, 0.10f));

        float right = row.width - StationPanel.MeterWidth - 46f;
        float x = row.x + TextLeft;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            // Room is kept for the outcome's pill, which every row has. Cut short before it is made bold, so the bold's own marks are never cut;
            // bold is a little wider than what Truncate measures.
            float nameWidth = Text.CalcSize("<b>" + radio.Name + "</b>").x + 2f;
            float most = right - x - 90f;
            string name = nameWidth <= most ? radio.Name : radio.Name.Truncate(most * 0.9f);
            nameWidth = Mathf.Min(nameWidth, most);
            Widgets.Label(new Rect(x, row.y + 2f, nameWidth, 22f), "<b>" + name + "</b>");
            x += nameWidth + 8f;
        }
        x += PhobosRows.Pill(x, row.y + 5f, LinkText.OutcomeLabel(link.Outcome), outcome) + 4f;
        if (sending) PillIfRoom(ref x, row.y + 5f, right, "PhobosRadioNet_Sending".Translate(), SendingInk);
        if (radio.WaitsForOperator) PillIfRoom(ref x, row.y + 5f, right, "PhobosRadioNet_WaitsForOperator".Translate(), PhobosWidgets.Caution);
        if (radio.Busy) PillIfRoom(ref x, row.y + 5f, right, "PhobosRadioNet_Busy".Translate(), PhobosWidgets.Caution);
        if (radio.StandingBy) PillIfRoom(ref x, row.y + 5f, right, "PhobosRadioNet_StandingBy".Translate(), Neutral);

        Figures(radio, link, row.x + TextLeft, row.y + 23f, right);
        StationPanel.Meter(new Rect(row.width - StationPanel.MeterWidth - 10f, row.y + 6f, StationPanel.MeterWidth, 30f), NetRoster.Meter(link),
            NotHeard(link) ? "PhobosRadioNet_NotHeard".Translate() : null);

        if (Mouse.IsOver(portrait))
        {
            TooltipHandler.TipRegion(portrait, "PhobosRadioNet_Find".Translate(radio.Name.Named("NAME")));
            if (Widgets.ButtonInvisible(portrait)) CameraJumper.TryJumpAndSelect(radio.Shown);
            return;
        }
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, RowTip(radio, link));
        if (Widgets.ButtonInvisible(row)) Find.WindowStack.Add(new Dialog_LinkBudget(radio.Name, () => Current(net, station, radio.Radio)));
    }

    /// <summary>No contact, and nothing of them arrives here either: the meter says so in place of its lowest word or figure.</summary>
    private static bool NotHeard(LinkEvaluation link) => link.Outcome == LinkOutcome.NoContact && NetRoster.Meter(link).Lit == 0;

    private static void Portrait(Rect rect, Thing shown, Color frame)
    {
        Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.25f));
        if (shown is Pawn { RaceProps.Humanlike: true } pawn)
            GUI.DrawTexture(rect, PortraitsCache.Get(pawn, new Vector2(PortraitSize, PortraitSize), Rot4.South, default, 1.25f));
        else Widgets.ThingIcon(rect.ContractedBy(2f), shown);
        GUI.color = frame;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    /// <summary>A row's second line. In touch: its channel, what is to spare (never in Plain), the band, the distance and the station it is on.
    /// Out of touch: why first, as that is what there is to do something about.</summary>
    private static void Figures(NetRow radio, LinkEvaluation link, float x, float y, float right)
    {
        bool plain = RadioMod.Settings.displayMode == DisplayMode.Plain;
        if (!link.InTouch)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
            {
                string why = LinkText.PlainReason(link).CapitalizeFirst();
                float whyWidth = Mathf.Min(Text.CalcSize(why).x + 6f, right - x);
                Widgets.Label(new Rect(x, y, whyWidth, 16f), why.Truncate(whyWidth));
                x += whyWidth;
            }
        }
        if (radio.Channel >= 0) TagIfRoom(ref x, y, right, "PhobosRadioNet_Channel".Translate((radio.Channel + 1).Named("CHANNEL")));
        if (radio.ServedBy != null) TagIfRoom(ref x, y, right, "PhobosRadioNet_OnOther".Translate(radio.ServedBy.LabelShort.Named("STATION")));
        if (!plain) TagIfRoom(ref x, y, right, SpareText(link.MarginDb));
        TagIfRoom(ref x, y, right, LinkSheetView.Distance(link.DistanceMetres));
        if (!plain) TagIfRoom(ref x, y, right, link.Band.LabelCap.Resolve());
        if (radio.BestHere) TagIfRoom(ref x, y, right, "PhobosRadioNet_BestHere".Translate());
    }

    /// <summary>The margin in words: so many decibels to spare, or so many short. Whole ones, or a tenth when it is close.</summary>
    private static string SpareText(double marginDb)
    {
        double size = System.Math.Abs(marginDb);
        string db = size.ToString(size < 10.0 ? "0.0" : "0");
        return marginDb >= 0.0 ? "PhobosRadioNet_Spare".Translate(db.Named("DB")).Resolve() : "PhobosRadioNet_Short".Translate(db.Named("DB")).Resolve();
    }

    private static void TagIfRoom(ref float x, float y, float right, string text)
    {
        using (new TextBlock(GameFont.Tiny))
            if (x + Text.CalcSize(text).x + 8f > right) return;
        x += PhobosRows.Tag(x, y, text) + 4f;
    }

    private static void PillIfRoom(ref float x, float y, float right, string text, Color colour)
    {
        using (new TextBlock(GameFont.Tiny))
            if (x + Text.CalcSize(text).x + 10f > right) return;
        x += PhobosRows.Pill(x, y, text, colour) + 4f;
    }

    /// <summary>Everything a row may have had no room for: its state in a sentence, the meter, the link's figures, and what a click does.</summary>
    private static string RowTip(NetRow radio, LinkEvaluation link)
    {
        var tip = new StringBuilder();
        tip.Append((radio.Name + ": " + LinkText.OutcomeLabel(link.Outcome)).Colorize(RadioPathView.OutcomeColor(link.Outcome)));
        if (!link.InTouch) tip.Append('\n').Append("PhobosRadio_PlainReason".Translate(LinkText.PlainReason(link).Named("REASON")).Resolve());
        if (RadioMod.Settings.displayMode != DisplayMode.Plain) tip.Append('\n').Append(LinkText.OperatorSummary(link));
        if (radio.Busy) tip.Append("\n\n").Append("PhobosRadio_NetBusy".Translate().Resolve());
        if (radio.StandingBy) tip.Append("\n\n").Append("PhobosRadio_StandingBy".Translate().Resolve());
        if (radio.WaitsForOperator) tip.Append("\n\n").Append("PhobosRadio_WaitingOperator".Translate().Resolve());
        if (radio.ServedBy != null) tip.Append("\n\n").Append("PhobosRadioNet_OnOtherTip".Translate(radio.ServedBy.LabelShort.Named("STATION")).Resolve());
        if (!NotHeard(link)) tip.Append("\n\n").Append(StationPanel.MeterTip(NetRoster.Meter(link), radio.Name, link.Budget.Forward.ReceivedDbm, link.Band.centreMHz));
        tip.Append("\n\n").Append("PhobosRadioNet_RowTipClick".Translate().Resolve());
        return tip.ToString();
    }

    private static LinkEvaluation? Current(RadioNet net, Thing station, Thing radio)
    {
        foreach (LinkEvaluation link in net.PairsFor(station)) if (link.A.Thing == radio) return link;
        return null;
    }
}

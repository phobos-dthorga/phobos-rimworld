using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Phobos.Framework.Interface;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The station's Log tab (Radio 0.38.0; docs/development/radio-logbook-qsl-sstv-morse.md): the awards, the QSL cards drawn in code, the
/// colony's radio friends, the settlements in reach, and the log, newest first.
/// <para>Radio 0.93.0, the new look (the owner's cards of 30 Nov 2026: the game's own look with one bold station front panel; the log by day or
/// as a logbook's columns, switchable): a front panel with the callsign, locator, time in UTC and the power the station sends through its
/// amplifiers; rows with faction colours, portraits and an S-meter; and a log drawn only where it is in view, laid out once each time it changes.
/// Presentation only: it reads <see cref="StationLogbook"/>, the log and the cards, and changes nothing but the player's view.</para>
/// <para>Cost: nothing until it is open. Open, what is in view is drawn each frame; the log is measured once each time an entry is written,
/// the station's power once every few seconds and the settlements in reach once a game hour (<see cref="StationLogbook"/>).</para>
/// </summary>
public class ITab_RadioLog : StationTab
{
    // Radio 0.58.0: room for the callsign, the locator, the time and the note.
    internal const float CardWidth = 268f;
    internal const float CardHeight = 184f;
    private const float Gap = 8f;
    private const string GuardKey = "The radio's Log tab";

    private static readonly Color Gilt = new(0.85f, 0.68f, 0.23f);
    private static readonly Color GiltFill = new(0.16f, 0.14f, 0.08f);
    private static readonly Color GiltInk = new(0.95f, 0.89f, 0.74f);
    private static readonly Color FriendBar = new(0.36f, 0.62f, 0.80f);
    private static readonly Color Neutral = new(0.64f, 0.64f, 0.64f);

    private Vector2 scroll;
    private float viewHeight = 600f;

    public ITab_RadioLog() : base(520f, "PhobosRadioLog_Tab") { }

    protected override void FillTab()
    {
        if (SelThing is not { Spawned: true } station || station.TryGetComp<CompRadio>() is not { } radio) return;
        if (UiGuard.Resting(GuardKey)) return;
        var outer = new Rect(0f, 0f, size.x, size.y).ContractedBy(10f);
        float width = outer.width - 16f;
        Widgets.BeginScrollView(outer, ref scroll, new Rect(0f, 0f, width, viewHeight));
        try
        {
            float top = scroll.y, bottom = scroll.y + outer.height;
            float y = FrontPanel(station, radio, width, 0f);
            y = Cards(width, y);
            y = Friends(station.Map, width, y);
            y = Reach(station.Map, width, y);
            y = Log(station, width, y, top, bottom);
            viewHeight = y + 10f;
            // Radio 0.217.0: a mark on the log's strip was clicked; its line comes to the middle.
            if (goTo is { } line)
            {
                scroll.y = Mathf.Clamp(line - outer.height / 2f, 0f, Mathf.Max(0f, viewHeight - outer.height));
                goTo = null;
            }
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

    private const float PlaqueHeight = 34f;

    /// <summary>The station's front panel: an amber display with the callsign, the time in UTC, the locator, the date and the power sent; the
    /// counters; and each award as a framed certificate.</summary>
    private static float FrontPanel(Thing station, CompRadio radio, float width, float y)
    {
        Map map = station.Map;
        int awards = RadioQsl.Awards.Count;
        int plaqueRows = (awards + 1) / 2;
        float height = StationPanel.Margin + StationPanel.LcdHeight + 6f + StationPanel.CounterHeight + 10f + (awards > 0 ? plaqueRows * (PlaqueHeight + 6f) : 20f);
        var panel = new Rect(0f, y, width, height);
        StationPanel.Plate(panel);

        string call = QslCalls.Home(map.Tile);
        int abs = Find.TickManager.TicksAbs;
        Rect lcd = StationPanel.Display(panel, call.Length > 0 ? call : "—", "PhobosRadioLog_PanelUtc".Translate(StationLogbook.Utc(abs).Named("TIME")),
            "PhobosRadioLog_PanelGrid".Translate(QslCalls.Locator(map.Tile).Named("GRID"), station.LabelShort.Named("STATION")),
            GenDate.DateFullStringAt(abs, Find.WorldGrid.LongLatOf(map.Tile)));
        StationPanel.PowerLine(radio, StationPanel.DisplayLine(lcd));
        if (call.Length > 0 && Seen.Wants("radio.log-tab-panel", station)) Seen.Note("radio.log-tab-panel", station, call);

        int friends = FriendsOf(map).Count(held => held.friendship.Friend != null);
        float countersEnd = StationPanel.Counters(lcd, lcd.yMax + 6f,
            (RadioQsl.Cards.Count, "PhobosRadioLog_CountCards".Translate(), Color.white),
            (awards, "PhobosRadioLog_CountAwards".Translate(), Color.white),
            (friends, "PhobosRadioLog_CountFriends".Translate(), Color.white),
            (StationLogbook.Reach(map).Count, "PhobosRadioLog_CountReach".Translate(), Color.white));

        // The awards, two to a row.
        float plaqueY = countersEnd + 10f;
        if (awards == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.gray))
                Widgets.Label(new Rect(lcd.x, plaqueY, lcd.width, 18f), "PhobosRadioLog_NoAwards".Translate());
        }
        float plaqueWidth = (lcd.width - 6f) / 2f;
        for (int i = 0; i < awards; i++)
        {
            var plaque = new Rect(lcd.x + i % 2 * (plaqueWidth + 6f), plaqueY + i / 2 * (PlaqueHeight + 6f), plaqueWidth, PlaqueHeight);
            PhobosRows.Plaque(plaque, RadioLogIcons.Award, RadioQsl.AwardLabel(RadioQsl.Awards[i]), Gilt, GiltFill, GiltInk);
        }
        return panel.yMax + 8f;
    }

    // ---------- the cards ----------

    private static float Cards(float width, float y)
    {
        const float AlbumWidth = 130f;
        int count = RadioQsl.Cards.Count;
        float barY = y;
        y = PhobosRows.SectionBar(y, width, RadioLogIcons.Card, "PhobosRadioLog_CardsHeading".Translate(), count.ToString(), AlbumWidth + 8f);
        // Radio 0.71.0: the album, every card sorted as the player likes.
        if (count > 0 && Widgets.ButtonText(new Rect(width - AlbumWidth - 44f, barY + 2f, AlbumWidth, PhobosRows.SectionHeight - 4f),
                "PhobosRadioQsl_OpenAlbum".Translate()))
            Find.WindowStack.Add(new Dialog_QslAlbum());
        // Radio 0.133.0 (SS6): the SSTV pictures, beside the cards.
        if (RadioSstv.Album.Count > 0 && Widgets.ButtonText(new Rect(width - 2f * AlbumWidth - 52f, barY + 2f, AlbumWidth, PhobosRows.SectionHeight - 4f),
                "PhobosRadioSstv_OpenAlbum".Translate(RadioSstv.Album.Count.Named("COUNT"))))
            Find.WindowStack.Add(new Dialog_SstvAlbum());
        if (count == 0) return StationPanel.DimLine(width, y, "PhobosRadioLog_NoCards".Translate());
        int perRow = Mathf.Max(1, (int)((width + Gap) / (CardWidth + Gap)));
        for (int i = 0; i < count; i++)
        {
            int col = i % perRow;
            if (i > 0 && col == 0) y += CardHeight + Gap;
            DrawCard(new Rect(col * (CardWidth + Gap), y, CardWidth, CardHeight), RadioQsl.Cards[i]);
        }
        return y + CardHeight + Gap;
    }

    // ---------- radio friends ----------

    private const float FriendRowHeight = 42f;

    /// <summary>The colonists with a radio friend, looked for once a game second while the tab is open (Radio 0.189.1). The game goes through
    /// everything on the map that can hold a person each time it is asked for its colonists, and the tab asked twice every time it was drawn.</summary>
    private static readonly TickCache<int, List<(Pawn colonist, RadioFriendship friendship)>> friendsOn = new(GenTicks.TicksPerRealSecond, 16);

    private static List<(Pawn colonist, RadioFriendship friendship)> FriendsOf(Map map)
    {
        if (friendsOn.TryGet(map.uniqueID, out var held)) return held;
        held = new List<(Pawn colonist, RadioFriendship friendship)>();
        foreach (Pawn colonist in map.mapPawns.FreeColonists)
            if (RadioFriends.Of(colonist) is { Friend: not null } friendship) held.Add((colonist, friendship));
        friendsOn.Set(map.uniqueID, held);
        return held;
    }

    private static float Friends(Map map, float width, float y)
    {
        var held = FriendsOf(map).Where(h => h.friendship.Friend != null).ToList();
        y = PhobosRows.SectionBar(y, width, RadioLogIcons.Friends, "PhobosRadioLog_Friends".Translate(), held.Count.ToString());
        if (held.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadioLog_NoFriends".Translate());
        RadioRulesDef rules = RadioRulesDef.Current;
        for (int i = 0; i < held.Count; i++)
        {
            (Pawn colonist, RadioFriendship friendship) = held[i];
            Pawn friend = friendship.Friend;
            var row = new Rect(0f, y, width, FriendRowHeight);
            if (i % 2 == 1) Widgets.DrawAltRect(row);
            Widgets.DrawHighlightIfMouseover(row);
            GUI.DrawTexture(new Rect(6f, y + 4f, 34f, 34f), PortraitsCache.Get(colonist, new Vector2(34f, 34f), Rot4.South, default, 1.25f));
            int stage = RadioFriends.Stage(friendship.Hours);
            string stageText = StageText(stage);
            string next = stage >= 2
                ? "PhobosRadioLog_FriendClosest".Translate().Resolve()
                : "PhobosRadioLog_FriendNext".Translate(Mathf.CeilToInt((stage == 0 ? rules.friendHours : rules.friendCloseHours) - friendship.Hours).Named("HOURS"),
                    StageText(stage + 1).Named("STAGE")).Resolve();
            Faction? faction = friend.Faction;
            string factionName = faction == null ? "?" : faction.Name.Colorize(faction.Color);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
                Widgets.Label(new Rect(48f, y + 2f, width - 48f - 30f, 22f), "PhobosRadioLog_FriendRow".Translate(
                    colonist.LabelShort.Colorize(ColoredText.NameColor).Named("COLONIST"), friend.LabelShort.Named("FRIEND"), factionName.Named("FACTION")).Resolve());
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(48f, y + 21f, width - 48f - 30f, 16f), "PhobosRadioLog_FriendSub".Translate(stageText.CapitalizeFirst().Named("STAGE"),
                    friendship.Hours.ToString("0").Named("HOURS"), next.Named("NEXT")).Resolve());
            float low = stage == 0 ? 0f : rules.friendHours;
            float high = stage == 0 ? rules.friendHours : rules.friendCloseHours;
            float share = stage >= 2 ? 1f : (friendship.Hours - low) / Mathf.Max(1f, high - low);
            PhobosRows.ThinBar(new Rect(48f, y + FriendRowHeight - 5f, width - 48f - 34f, 3f), share, FriendBar);
            StationPanel.FactionIcon(faction, new Rect(width - 26f, y + 11f, 20f, 20f));
            y += FriendRowHeight;
        }
        return y + 6f;
    }

    private static string StageText(int stage) => stage switch
    {
        0 => "PhobosRadioLog_FriendStage0".Translate().Resolve(),
        1 => "PhobosRadioLog_FriendStage1".Translate().Resolve(),
        _ => "PhobosRadioLog_FriendStage2".Translate().Resolve(),
    };

    // ---------- settlements in reach ----------

    private const float ReachRowHeight = 42f;

    private static float Reach(Map map, float width, float y)
    {
        IReadOnlyList<ReachRow> rows = StationLogbook.Reach(map);
        y = PhobosRows.SectionBar(y, width, RadioLogIcons.Reach, "PhobosRadioLog_InReach".Translate(), rows.Count.ToString());
        if (rows.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadioLog_NoneInReach".Translate());
        for (int i = 0; i < rows.Count; i++)
        {
            ReachRow reach = rows[i];
            FactionDoctorLink link = reach.Link;
            Faction faction = link.Faction;
            // Radio 0.215.0 (docs/development/history-views.md, HV4): under it, how well they were heard over the last fifteen days.
            string past = SignalBook.Town(map, faction);
            float high = ReachRowHeight + (SignalPicture.Has(past) ? SignalPicture.Height + 5f : 0f);
            var row = new Rect(0f, y, width, high);
            if (i % 2 == 1) Widgets.DrawAltRect(row);
            Widgets.DrawHighlightIfMouseover(row);
            PhobosRows.Edge(row, faction.Color);
            StationPanel.FactionIcon(faction, new Rect(9f, y + 9f, 24f, 24f));

            float x = 40f;
            float textRight = width - StationPanel.MeterWidth - 34f;
            string name = faction.Name.Colorize(faction.Color);
            float nameWidth;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            {
                nameWidth = Mathf.Min(Text.CalcSize(faction.Name).x, textRight - x - 70f);
                Widgets.Label(new Rect(x, y + 3f, nameWidth + 4f, 22f), "<b>" + name + "</b>");
            }
            bool ally = reach.Standing == FactionStanding.Ally;
            PhobosRows.Pill(x + nameWidth + 10f, y + 5f, ally ? "PhobosRadioLog_StandingAlly".Translate() : "PhobosRadioLog_StandingNeutral".Translate(),
                ally ? PhobosWidgets.Good : Neutral);

            // The second line: the place, then the band and mode, the relays, and what we send.
            string place = link.Settlement.LabelCap + AreaText(reach.Area);
            float lineY = y + 23f;
            float placeWidth;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
            {
                placeWidth = Mathf.Min(Text.CalcSize(place).x + 6f, textRight - x - 10f);
                Widgets.Label(new Rect(x, lineY, placeWidth, 16f), place.Truncate(placeWidth));
            }
            float tagX = x + placeWidth;
            if (link.Band != null && link.Mode != null && tagX < textRight)
                tagX += PhobosRows.Tag(tagX, lineY, "PhobosRadioLog_BandMode".Translate(link.Band.LabelCap.Named("BAND"), link.Mode.label.Named("MODE"))) + 4f;
            if (link.Relays > 0 && tagX < textRight)
                tagX += PhobosRows.Tag(tagX, lineY, link.Relays == 1 ? "PhobosRadioLog_ViaOne".Translate() : "PhobosRadioLog_ViaMany".Translate(link.Relays.Named("COUNT"))) + 4f;
            if (link.TransmitWatts > 0f && tagX < textRight)
                PhobosRows.Tag(tagX, lineY, "PhobosRadioLog_SentAt".Translate(StationPanel.Watts(link.TransmitWatts).Named("WATTS")));

            Meter(new Rect(width - StationPanel.MeterWidth - 10f, y + 6f, StationPanel.MeterWidth, 30f), link);
            var signal = new Rect(x, y + ReachRowHeight, width - x - 10f, SignalPicture.Height);
            if (high > ReachRowHeight) SignalPicture.Draw(signal, past);
            if (Mouse.IsOver(row) && !(high > ReachRowHeight && Mouse.IsOver(signal))) TooltipHandler.TipRegion(row, ReachTip(link));
            if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(link.Settlement);
            y += high;
        }
        return y + 6f;
    }

    /// <summary>The S-meter for a settlement's link, where the reach search worked one out.</summary>
    private static void Meter(Rect rect, FactionDoctorLink link)
    {
        if (StationLogbook.Meter(link) is not { } reading) return;
        StationPanel.Meter(rect, reading);
        if (Seen.Wants("radio.log-tab-smeter", null, reading.AtOrOverS9 ? "over-s9" : "below-s9"))
            Seen.Note("radio.log-tab-smeter", null, link.Settlement.LabelCap + ": " + StationPanel.ReadingText(reading), reading.AtOrOverS9 ? "over-s9" : "below-s9",
                new[] { new KeyValuePair<string, double>("receivedDbm", link.ReceivedDbm), new KeyValuePair<string, double>("units", reading.Units) });
    }

    private static string ReachTip(FactionDoctorLink link)
    {
        string place = link.Settlement.LabelCap;
        string tip = "PhobosRadioLog_ReachTipJump".Translate(place.Named("PLACE")).Resolve();
        return StationLogbook.Meter(link) is { } reading
            ? StationPanel.MeterTip(reading, place, link.ReceivedDbm, link.Band!.centreMHz) + "\n\n" + tip
            : tip;
    }

    // ---------- the log ----------

    private const float DayHeight = 24f;
    private const float HourWidth = 30f;
    private const float KindIconSize = 16f;
    private const float EntryLeast = 22f;
    private const float ToggleWidth = 74f;

    /// <summary>The log's columns in the logbook view, as a station log is ruled: date, UTC, call, band, mode, report, power; the remarks take
    /// the rest of the width.</summary>
    private static readonly float[] ColumnWidths = { 48f, 38f, 52f, 40f, 34f, 28f, 36f };

    /// <summary>One line of the laid-out log: a day's heading, or an entry with what it shows.</summary>
    private sealed class LogLine
    {
        public bool Day;
        public string Text = "";
        public string Hour = "";
        public float Height;
        public RadioLogEntry? Entry;
        public string[] Cells = System.Array.Empty<string>();
    }

    // The log as last laid out, kept until an entry is written, the width or the view changes, or another map's station is shown.
    private static int laidVersion = -1;
    private static float laidWidth = -1f;
    private static bool laidColumns;
    private static Map? laidMap;
    private static readonly List<LogLine> lines = new();

    /// <summary>The line a click on the strip goes to, with how long it stands out (Radio 0.217.0), and where the tab should scroll to.</summary>
    private static RadioLogEntry? sought;
    private static float soughtUntil;
    private static float? goTo;

    /// <summary>The name of the log's list, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="RadioLogEntry"/>.</summary>
    public const string LogList = "PhobosRadio.Station.Log";

    private static PhobosListBar<RadioLogEntry>? logBar;
    private static int logFiltersVersion = -1;
    private static Game? logFiltersGame;

    private static PhobosListBar<RadioLogEntry> LogBar => logBar ??= new PhobosListBar<RadioLogEntry>(LogList, new[]
    {
        new ListOrder<RadioLogEntry>("when", "PhobosRadioList_ByDate".Translate(), static (a, b) => a.Tick.CompareTo(b.Tick), reversedFirst: true),
        new("call", "PhobosRadioList_ByCall".Translate(), static (a, b) => string.Compare(a.Call, b.Call, System.StringComparison.OrdinalIgnoreCase)),
    }, static (entry, looked) => ListViewRule.Matches(looked, entry.Text, entry.Call, entry.Faction?.Name), static (a, b) => b.Tick.CompareTo(a.Tick));

    /// <summary>What can be ticked in the log: the sorts of line it holds now, and the factions they were with. Made again only when a line is written.</summary>
    private static void LogFilters(PhobosListBar<RadioLogEntry> bar)
    {
        if (logFiltersVersion == RadioLog.Version && logFiltersGame == Current.Game) return;
        (logFiltersVersion, logFiltersGame) = (RadioLog.Version, Current.Game);
        var filters = new List<ListFilter<RadioLogEntry>>();
        string kinds = "PhobosRadioList_GroupLogKind".Translate(), whom = "PhobosRadioList_GroupWithWhom".Translate();
        foreach (RadioLogKind kind in RadioLog.Entries.Select(static entry => entry.Kind).Distinct().OrderBy(static kind => (int)kind))
            filters.Add(new ListFilter<RadioLogEntry>("kind", kinds, kind.ToString(), RadioLogIcons.KindLabel(kind), entry => entry.Kind == kind));
        foreach (Faction faction in RadioLog.Entries.Select(static entry => entry.Faction).OfType<Faction>().Distinct().OrderBy(static faction => faction.Name))
            filters.Add(new ListFilter<RadioLogEntry>("whom", whom, faction.GetUniqueLoadID(), faction.Name, entry => entry.Faction == faction));
        ListViewRule.AddPair(filters, "contact", "PhobosRadioList_GroupContact".Translate(), "PhobosRadioList_Contact".Translate(), "PhobosRadioList_NoContact".Translate(), static entry => entry.Call.Length > 0);
        bar.SetFilters(filters, "kind", "whom");
    }

    private static float Log(Thing station, float width, float y, float top, float bottom)
    {
        bool columns = RadioMod.Settings.logbookColumns;
        float barY = y;
        y = PhobosRows.SectionBar(y, width, RadioLogIcons.Log, "PhobosRadioLog_Entries".Translate(), RadioLog.Entries.Count.ToString(), 2f * ToggleWidth + 8f);
        // The view's toggle, in the bar: by day, or the logbook's columns. The owner's card: both, switchable, remembered.
        float toggleX = width - 2f * ToggleWidth - 44f;
        if (PhobosRows.Toggle(new Rect(toggleX, barY + 3f, ToggleWidth, PhobosRows.SectionHeight - 6f), "PhobosRadioLog_ViewByDay".Translate(), !columns,
                "PhobosRadioLog_ViewByDayTip".Translate()))
            RadioMod.RememberLogbookColumns(false);
        if (PhobosRows.Toggle(new Rect(toggleX + ToggleWidth + 2f, barY + 3f, ToggleWidth, PhobosRows.SectionHeight - 6f), "PhobosRadioLog_ViewLogbook".Translate(), columns,
                "PhobosRadioLog_ViewLogbookTip".Translate()))
            RadioMod.RememberLogbookColumns(true);
        if (RadioLog.Entries.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadioLog_NoEntries".Translate());

        PhobosListBar<RadioLogEntry> bar = LogBar;
        LogFilters(bar);
        // A change of search, order or tick lays the log out again, as a new line does.
        bool worked = bar.Refresh(RadioLog.Entries, RadioLog.Version);
        y += bar.Draw(new Rect(0f, y, width, 0f));
        if (worked || laidVersion != RadioLog.Version || laidWidth != width || laidColumns != columns || laidMap != station.Map) LayOut(station.Map, width, columns, bar.Shown);
        if (Seen.Wants("radio.log-tab-view", station, columns ? "columns" : "by-day"))
            Seen.Note("radio.log-tab-view", station, columns ? "logbook columns" : "by day", columns ? "columns" : "by-day");
        // Radio 0.217.0 (docs/development/history-views.md, HV7): the same lines as a strip of time.
        y = LogStripView.Draw(station.Map, width, y, out RadioLogEntry? clicked);
        if (clicked != null) (sought, soughtUntil) = (clicked, Time.realtimeSinceStartup + 4f);
        if (bar.Shown.Count == 0) return StationPanel.DimLine(width, y, "PhobosRadioList_NoneShownRows".Translate());
        if (columns) y = ColumnHeadings(width, y);
        bool shaded = false;
        foreach (LogLine line in lines)
        {
            bool inView = y + line.Height >= top && y <= bottom;
            if (line.Day)
            {
                if (inView)
                {
                    var heading = new Rect(0f, y, width, DayHeight);
                    Widgets.DrawLightHighlight(heading);
                    using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Gilt))
                        Widgets.Label(new Rect(8f, y, width - 16f, DayHeight), line.Text);
                }
                y += DayHeight + 2f;
                shaded = false;
                continue;
            }
            if (clicked != null && line.Entry == clicked) goTo = y + line.Height / 2f;
            if (inView) DrawEntry(line, width, y, shaded, columns);
            if (inView && line.Entry == sought && Time.realtimeSinceStartup < soughtUntil) Widgets.DrawHighlightSelected(new Rect(0f, y, width, line.Height));
            shaded = !shaded;
            y += line.Height + 2f;
        }
        return y + 4f;
    }

    private static float ColumnHeadings(float width, float y)
    {
        string[] headings =
        {
            "PhobosRadioLog_ColDate".Translate(), "PhobosRadioLog_ColUtc".Translate(), "PhobosRadioLog_ColCall".Translate(),
            "PhobosRadioLog_ColBand".Translate(), "PhobosRadioLog_ColMode".Translate(), "PhobosRadioLog_ColReport".Translate(),
            "PhobosRadioLog_ColPower".Translate(), "PhobosRadioLog_ColRemarks".Translate(),
        };
        var rect = new Rect(0f, y, width, 18f);
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.04f));
        float x = PhobosRows.EdgeWidth + 3f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Gilt))
        {
            for (int i = 0; i < headings.Length; i++)
            {
                float columnWidth = i < ColumnWidths.Length ? ColumnWidths[i] : width - x;
                Widgets.Label(new Rect(x, y, columnWidth, 18f), headings[i]);
                x += columnWidth;
            }
        }
        return y + 20f;
    }

    private static void DrawEntry(LogLine line, float width, float y, bool shaded, bool columns)
    {
        RadioLogEntry entry = line.Entry!;
        var row = new Rect(0f, y, width, line.Height);
        if (shaded) Widgets.DrawAltRect(row);
        Widgets.DrawHighlightIfMouseover(row);
        PhobosRows.Edge(row, RadioLogIcons.ColourOf(entry));
        if (columns)
        {
            float x = PhobosRows.EdgeWidth + 3f;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft))
            {
                for (int i = 0; i < line.Cells.Length; i++)
                {
                    GUI.color = line.Cells[i].Length > 0 ? Color.white : ColoredText.SubtleGrayColor;
                    Widgets.Label(new Rect(x, y + 2f, ColumnWidths[i], line.Height), line.Cells[i].Length > 0 ? line.Cells[i] : "·");
                    x += ColumnWidths[i];
                }
                GUI.color = Color.white;
                Widgets.Label(new Rect(x, y + 2f, width - x - 4f, line.Height), line.Text);
            }
        }
        else
        {
            float x = PhobosRows.EdgeWidth + 4f;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(x, y + 3f, HourWidth, line.Height), line.Hour);
            x += HourWidth + 6f;
            GUI.DrawTexture(new Rect(x, y + 3f, KindIconSize, KindIconSize), RadioLogIcons.IconOf(entry.Kind), ScaleMode.ScaleToFit);
            x += KindIconSize + 6f;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
                Widgets.Label(new Rect(x, y, width - x - 4f, line.Height), line.Text);
        }
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, RadioLogIcons.KindLabel(entry.Kind));
    }

    /// <summary>The log as lines, newest first: by day, a heading wherever the day changes (as it was where the station is), then each entry
    /// with its hour; as a logbook, each entry with its cells. Colonists' and factions' names are coloured as the game colours them.</summary>
    private static void LayOut(Map map, float width, bool columns, IReadOnlyList<RadioLogEntry> shown)
    {
        laidVersion = RadioLog.Version;
        laidWidth = width;
        laidColumns = columns;
        laidMap = map;
        lines.Clear();
        Vector2 longLat = Find.WorldGrid.LongLatOf(map.Tile);
        Regex? names = NamePattern(map, out Dictionary<string, Color> colours);
        float remarksWidth = width - PhobosRows.EdgeWidth - 3f - ColumnWidths.Sum() - 4f;
        float textWidth = width - PhobosRows.EdgeWidth - 4f - HourWidth - 6f - KindIconSize - 6f - 4f;
        string? day = null;
        foreach (RadioLogEntry entry in shown)
        {
            long abs = GenDate.TickGameToAbs(entry.Tick);
            string text = names == null ? entry.Text : names.Replace(entry.Text, m => colours.TryGetValue(m.Value, out Color c) ? m.Value.Colorize(c) : m.Value);
            if (columns)
            {
                string[] cells =
                {
                    (GenDate.DayOfQuadrum(abs, longLat.x) + 1) + " " + ShortQuadrum(GenDate.Quadrum(abs, longLat.x)),
                    StationLogbook.Utc((int)abs),
                    entry.Call,
                    entry.Band?.LabelCap.Resolve() ?? "",
                    entry.Mode?.label ?? "",
                    entry.Report,
                    entry.Watts > 0f ? StationPanel.Watts(entry.Watts) : "",
                };
                float rowHeight;
                using (new TextBlock(GameFont.Tiny)) rowHeight = Mathf.Max(Text.CalcHeight(text, remarksWidth) + 4f, 18f);
                lines.Add(new LogLine { Text = text, Height = rowHeight, Entry = entry, Cells = cells });
                continue;
            }
            string entryDay = GenDate.DateFullStringAt(abs, longLat);
            if (entryDay != day)
            {
                day = entryDay;
                lines.Add(new LogLine { Day = true, Text = entryDay, Height = DayHeight });
            }
            float entryHeight;
            using (new TextBlock(GameFont.Small)) entryHeight = Mathf.Max(Text.CalcHeight(text, textWidth), EntryLeast);
            lines.Add(new LogLine { Text = text, Hour = GenDate.HourOfDay(abs, longLat.x) + "h", Height = entryHeight, Entry = entry });
        }
    }

    /// <summary>A quadrum's name cut to three letters for the logbook's date column, "Jug".</summary>
    private static string ShortQuadrum(Quadrum quadrum)
    {
        string label = quadrum.Label();
        return label.Length > 3 ? label.Substring(0, 3).CapitalizeFirst() : label.CapitalizeFirst();
    }

    /// <summary>One pattern for every name worth colouring in the log: the map's colonists, in the game's colour for a name, and the factions
    /// that talk, in their own colours. Whole words only. Null when there is none.</summary>
    private static Regex? NamePattern(Map map, out Dictionary<string, Color> colours)
    {
        colours = new Dictionary<string, Color>();
        foreach (Pawn colonist in map.mapPawns.FreeColonists)
            if (colonist.LabelShort is { Length: > 1 } name) colours[name] = ColoredText.NameColor;
        foreach (Faction faction in Find.FactionManager.AllFactionsVisible)
            if (!faction.IsPlayer && faction.Name is { Length: > 1 } name) colours[name] = faction.Color;
        if (colours.Count == 0) return null;
        string alternatives = string.Join("|", colours.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape));
        return new Regex(@"(?<!\w)(?:" + alternatives + @")(?!\w)", RegexOptions.CultureInvariant);
    }

    // ---------- the QSL cards (unchanged since Radio 0.71.0; the album draws them too) ----------

    /// <summary>Cards turned over to their back this session (Radio 0.59.0); a card shows its front until clicked.</summary>
    private static readonly HashSet<string> turned = new();

    /// <summary>A QSL card (Radio 0.59.0, part B): its front, the station's home painted with the callsign across it, or its back, what the
    /// contact was, on the stock of the sender's tech level; a click turns it over.</summary>
    internal static void DrawCard(Rect rect, QslCard card)
    {
        card.FillIn();
        string key = (card.Settlement?.ID ?? -1) + ":" + card.Tick;
        bool back = turned.Contains(key);
        Stock(card, out Color paper, out Color ink, out Color edge, out int edgeWidth);
        if (back) DrawBack(rect, card, paper, ink);
        else DrawFront(rect, card);
        GUI.color = edge;
        Widgets.DrawBox(rect, edgeWidth);
        GUI.color = Color.white;
        TooltipHandler.TipRegion(rect, "PhobosRadioQsl_TurnOver".Translate());
        if (Widgets.ButtonInvisible(rect))
        {
            if (!turned.Add(key)) turned.Remove(key);
            Verse.Sound.SoundStarter.PlayOneShotOnCamera(SoundDefOf.Click);
        }
    }

    private static void Stock(QslCard card, out Color paper, out Color ink, out Color edge, out int edgeWidth) =>
        (paper, ink, edge, edgeWidth) = PaperStock.Of(card.Faction?.def.techLevel ?? TechLevel.Industrial, card.Faction?.Color ?? Color.gray, card.Faction?.def.HasRoyalTitles == true);

    private static void DrawFront(Rect rect, QslCard card)
    {
        GUI.DrawTexture(rect, QslCardArt.Front(card), ScaleMode.ScaleAndCrop);
        Text.Font = GameFont.Medium;
        string call = card.Call.Length > 0 ? card.Call : card.Place;
        Shadowed(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 60f, 30f), call, Color.white);
        Text.Font = GameFont.Tiny;
        Shadowed(new Rect(rect.x + 10f, rect.y + 36f, rect.width - 60f, 18f), card.Place, Color.white);
        if (card.Grid.Length > 0) Shadowed(new Rect(rect.x + 10f, rect.yMax - 22f, 120f, 18f), card.Grid, Color.white);
        // The faction's icon as a stamp, and with Ideology its primary ideology's symbol beside it.
        var stamp = new Rect(rect.xMax - 46f, rect.y + 8f, 36f, 36f);
        Widgets.DrawBoxSolid(stamp, new Color(0.95f, 0.93f, 0.86f, 0.9f));
        if (card.Faction?.def.FactionIcon is { } icon)
        {
            GUI.color = card.Faction.Color;
            GUI.DrawTexture(stamp.ContractedBy(4f), icon);
        }
        if (ModsConfig.IdeologyActive && card.Faction?.ideos?.PrimaryIdeo is { } ideo && ideo.Icon != null)
        {
            GUI.color = ideo.Color;
            GUI.DrawTexture(new Rect(stamp.x - 30f, stamp.y + 8f, 24f, 24f), ideo.Icon);
        }
        GUI.color = Color.white;
        Text.Font = GameFont.Small;
        if (card.Call.Length > 0 && Seen.Wants("radio.qsl-card-front", variant: Phobos.Framework.Rules.CardArtRule.Stock((int)(card.Faction?.def.techLevel ?? TechLevel.Industrial)).ToString()))
            Seen.Note("radio.qsl-card-front", null, card.Call + ", " + card.Place,
                Phobos.Framework.Rules.CardArtRule.Stock((int)(card.Faction?.def.techLevel ?? TechLevel.Industrial)).ToString());
    }

    private static void Shadowed(Rect rect, string text, Color colour)
    {
        GUI.color = new Color(0f, 0f, 0f, 0.75f);
        Widgets.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text.Truncate(rect.width));
        GUI.color = colour;
        Widgets.Label(rect, text.Truncate(rect.width));
        GUI.color = Color.white;
    }

    /// <summary>The back: the callsign, then what the contact was, in the stock's ink, and the operator's signature.</summary>
    private static void DrawBack(Rect rect, QslCard card, Color paper, Color ink)
    {
        Widgets.DrawBoxSolid(rect, paper);
        Color colour = card.Faction?.Color ?? Color.gray;
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, 6f, rect.height), colour);
        GUI.color = ink;
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(rect.x + 14f, rect.y + 6f, rect.width - 22f, 24f), (card.Call.Length > 0 ? card.Call + "  " + card.Place : card.Place).Truncate(rect.width - 22f));
        // Radio 0.65.0: the named place the callsign's prefix comes from, under it.
        if (card.Area.Length > 0)
        {
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(rect.x + 14f, rect.y + 24f, rect.width - 22f, 16f), AreaText(card.Area).Truncate(rect.width - 22f));
            if (Seen.Wants("radio.qsl-card-area")) Seen.Note("radio.qsl-card-area", null, card.Call + ", " + card.Area);
        }
        Text.Font = GameFont.Tiny;
        // Radio 0.57.1: dated where the card was sent from, as the log dates its lines where the station is (the owner's game, 28 Nov
        // 2026: a card dated at longitude 0 read a day before the contact); the colony's home if the settlement is gone.
        RimWorld.Planet.PlanetTile? at = card.Settlement?.Tile ?? Find.AnyPlayerHomeMap?.Tile;
        string date = GenDate.DateFullStringAt(card.Tick, at is { Valid: true } tile ? Find.WorldGrid.LongLatOf(tile) : Vector2.zero);
        // Radio 0.58.0: the time in UTC as the operators log it (longitude 0, the game's own day), the locator and a note for what the
        // contact was.
        string time = StationLogbook.Utc(card.Tick);
        string note = QslNote(card);
        // Radio 0.62.0: the band and mode, the relays, and the player's own callsign when one is set, on every card, old ones too.
        string worked = card.Band != null && card.Mode != null
            ? "PhobosRadioQsl_WorkedOn".Translate(card.Band.LabelCap.Named("BAND"), card.Mode.label.Named("MODE")).Resolve()
            : "";
        if (card.Relays == 1) worked += "PhobosRadioQsl_ViaOne".Translate().Resolve();
        else if (card.Relays > 1) worked += "PhobosRadioQsl_ViaMany".Translate(card.Relays.Named("COUNT")).Resolve();
        string own = Phobos.Radio.Physics.QslRule.CleanCallsign(RadioMod.Settings.ownCallsign);
        string ourCall = own.Length > 0 ? own : card.OurCall.Length > 0 ? card.OurCall : "?";
        string lines = (card.Kind == QslContact.Ship ? "PhobosRadioQsl_CardTextShip" : "PhobosRadioQsl_CardText").Translate(card.Operator.Named("OPERATOR"), card.Report.Named("REPORT"), WorldDistance.Text(card.Kilometres).Named("KM"),
            date.Named("DATE"), card.From.Named("FACTION"), ourCall.Named("OURCALL"),
            time.Named("UTC"), (card.Grid.Length > 0 ? card.Grid : "?").Named("GRID"), note.Named("NOTE"), worked.Named("WORKED")).Resolve();
        if (card.Band != null && Seen.Wants("radio.qsl-card-band", variant: card.Mode?.defName))
            Seen.Note("radio.qsl-card-band", null, card.Call + ": " + worked + card.Report, card.Mode?.defName);
        GUI.color = ink;
        // Radio 0.136.2 (the owner's album, 2 Dec 2026): under the area line where there is one, which the text printed over.
        float top = card.Area.Length > 0 ? 41f : 30f;
        Widgets.Label(new Rect(rect.x + 14f, rect.y + top, rect.width - 22f, rect.height - top - 4f), lines);
        if (Seen.Wants("radio.qsl-card-km")) Seen.Note("radio.qsl-card-km", null, card.Call + ": " + card.Tiles + " tiles, " + WorldDistance.Text(WorldDistance.KmOfTiles(card.Tiles)) + " km");
        Text.Font = GameFont.Small;
        // The operator's signature, a pen squiggle seeded by the name (CardArtRule.Signature).
        PenSignature.Draw(new Rect(rect.xMax - 96f, rect.yMax - 30f, 86f, 22f), card.Operator, new Color(ink.r, ink.g, ink.b, 0.85f));
        GUI.color = Color.white;
        if (card.Call.Length > 0 && Seen.Wants("radio.qsl-card-drawn", variant: card.Kind.ToString()))
            Seen.Note("radio.qsl-card-drawn", null, card.Call + " " + card.Grid, card.Kind.ToString());
    }

    /// <summary>Notes a card may carry for its kind of contact (Radio 0.58.0): authored lines in the language files, three of each.</summary>
    private const int NotesPerKind = 3;

    /// <summary>The card's note: one of its kind's lines, the same each time for the same card.</summary>
    private static string QslNote(QslCard card) =>
        ("PhobosRadioQsl_Note" + card.Kind + Phobos.Radio.Physics.QslRule.Pick((card.Settlement?.ID ?? 0) * 31 + card.Tick, NotesPerKind)).Translate().Resolve();

    /// <summary>A place's area as the logbook and the card name it (Radio 0.65.0), or nothing where none is near.</summary>
    private static string AreaText(string area) =>
        area.Length > 0 ? "PhobosRadioQsl_Area".Translate(area.Named("AREA")).Resolve() : "";
}

/// <summary>
/// The Log tab's icons and colours (Radio 0.93.0): the radio's own shipped pictures, and the game's book (TexButton.IconBook), so no new art is
/// needed; a picture that fails to load falls back to the radio's own signal icon, never the game's red X. Proper small icons of ours are
/// queued for a local night run.
/// </summary>
[StaticConstructorOnStartup]
public static class RadioLogIcons
{
    private static readonly Texture2D Fallback = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/Signal", false) ?? BaseContent.WhiteTex;
    public static readonly Texture2D Award = Load("Phobos/Radio/Things/QslCertificate");
    public static readonly Texture2D Card = Load("Phobos/Radio/Things/QslCard");
    public static readonly Texture2D Friends = Load("Phobos/Radio/Things/Handheld");
    public static readonly Texture2D Reach = Load("Phobos/Radio/Things/Mast");
    public static readonly Texture2D Log = TexButton.IconBook ?? Fallback;
    private static readonly Texture2D Medical = Load("Phobos/Radio/Things/MedicalChest");
    private static readonly Texture2D Station = Load("Phobos/Radio/Things/BaseStation");
    private static readonly Texture2D Signal = Fallback;

    private static Texture2D Load(string path) => ContentFinder<Texture2D>.Get(path, false) ?? Fallback;

    public static Texture2D IconOf(RadioLogKind kind) => kind switch
    {
        RadioLogKind.Advice or RadioLogKind.FactionHelp or RadioLogKind.Medevac => Medical,
        RadioLogKind.Friend or RadioLogKind.Talk or RadioLogKind.Urgent => Friends,
        RadioLogKind.Lesson => Log,
        RadioLogKind.Neighbour or RadioLogKind.Watch => Station,
        RadioLogKind.Qsl => Card,
        RadioLogKind.Award => Award,
        RadioLogKind.Diplomacy => Reach,
        _ => Signal,
    };

    // The kinds' colours (agent's choice, from the mock-up the owner approved): urgent red, watch amber, cards and awards gilt, a faction's
    // own colour for diplomacy where the entry knows its faction.
    private static readonly Color Gilt = new(0.85f, 0.68f, 0.23f);
    private static readonly Color Friendly = new(0.84f, 0.50f, 0.63f);
    private static readonly Color Lesson = new(0.45f, 0.62f, 0.85f);
    private static readonly Color Neighbour = new(0.40f, 0.75f, 0.75f);
    private static readonly Color World = new(0.48f, 0.65f, 0.78f);
    private static readonly Color Diplomacy = new(0.60f, 0.65f, 0.35f);

    public static Color ColourOf(RadioLogEntry entry) => entry.Kind switch
    {
        RadioLogKind.Urgent => PhobosWidgets.Bad,
        RadioLogKind.Watch => PhobosWidgets.Caution,
        RadioLogKind.Qsl or RadioLogKind.Award => Gilt,
        RadioLogKind.Advice or RadioLogKind.FactionHelp or RadioLogKind.Medevac => PhobosWidgets.Good,
        RadioLogKind.Friend or RadioLogKind.Talk => Friendly,
        RadioLogKind.Lesson => Lesson,
        RadioLogKind.Neighbour => Neighbour,
        RadioLogKind.Diplomacy => entry.Faction?.Color ?? Diplomacy,
        _ => World,
    };

    public static string KindLabel(RadioLogKind kind) => kind switch
    {
        RadioLogKind.Advice => "PhobosRadioLog_KindAdvice".Translate(),
        RadioLogKind.FactionHelp => "PhobosRadioLog_KindFactionHelp".Translate(),
        RadioLogKind.Friend => "PhobosRadioLog_KindFriend".Translate(),
        RadioLogKind.Lesson => "PhobosRadioLog_KindLesson".Translate(),
        RadioLogKind.Neighbour => "PhobosRadioLog_KindNeighbour".Translate(),
        RadioLogKind.Medevac => "PhobosRadioLog_KindMedevac".Translate(),
        RadioLogKind.Qsl => "PhobosRadioLog_KindQsl".Translate(),
        RadioLogKind.Award => "PhobosRadioLog_KindAward".Translate(),
        RadioLogKind.Diplomacy => "PhobosRadioLog_KindDiplomacy".Translate(),
        RadioLogKind.Talk => "PhobosRadioLog_KindTalk".Translate(),
        RadioLogKind.Watch => "PhobosRadioLog_KindWatch".Translate(),
        RadioLogKind.Urgent => "PhobosRadioLog_KindUrgent".Translate(),
        _ => "PhobosRadioLog_KindWorld".Translate(),
    };
}

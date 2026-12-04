using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The station's HF band panel (Radio 0.62.0; the owner's cards 13 and 18 of 28 Nov 2026): VOACAP's forecast for each HF band the colony's
/// stations work, from <see cref="HfForecast"/>: dev mode only in Radio 0.62.0, shown to every player since 0.64.0, when skywave came
/// into play.
/// <para>Radio 0.147.0, the new look (the owner, 3 Dec 2026; docs/development/radio-visuals.md, "The HF bands tab's new look"): the station's front
/// panel with how many bands are open, the sunspots on a meter and a flare lamp; a board of the bands against the distances, each band glowing
/// in its own colour (the world map's) where it is open; the same sky round the clock for the distance picked; and the beacons heard, with the
/// steps of each. Presentation only: it reads <see cref="HfBoard"/>; the distance picked is the player's view and is not saved.</para>
/// <para>Cost: nothing until it is open. Open, the page is put together about once a second, the day's picture is painted once a game hour,
/// and only what is in view is drawn.</para>
/// </summary>
public class ITab_RadioHfBands : StationTab
{
    private const string GuardKey = "The radio's HF bands tab";
    private const float NameWidth = 58f;
    private const float HoursWidth = 72f;
    private const float CellHeight = 22f;
    private const float RibbonHeight = 16f;
    private const float SkyHeight = 8f;
    private const float BeaconRowHeight = 26f;
    /// <summary>How many points across each hour of the day's picture has.</summary>
    private const int PointsPerHour = 6;
    /// <summary>Under this share of days a band is drawn, and said, to be shut (agent's choice: one day in ten).</summary>
    private const double ShutShare = 0.1;
    /// <summary>How much of a band's glow Morse alone has beside speech, on the day's ribbons.</summary>
    private const double MorseGlow = 0.35;

    private static readonly Color Shut = new(0.09f, 0.11f, 0.13f);
    private static readonly Color FlareLamp = new(0.85f, 0.40f, 0.10f);
    private static readonly Color SunOff = new(0.20f, 0.17f, 0.12f);
    private static readonly Color Night = new(0.10f, 0.13f, 0.28f);
    private static readonly Color DayLight = new(0.98f, 0.82f, 0.45f);
    private static readonly Color Ink = new(0.62f, 0.66f, 0.72f);

    /// <summary>The distance whose day is shown, in km (agent default: a far town by day, a near one by night).</summary>
    private static int dayKm = 2000;

    private Vector2 scroll;
    private float viewHeight = 600f;
    private Texture2D? dayPicture;
    /// <summary>The day the picture was painted from: a new one each game hour, and for each distance.</summary>
    private HfForecast.DayOutlook? dayPainted;

    public ITab_RadioHfBands() : base(560f, "PhobosRadioHf_Tab") { }

    public override bool IsVisible =>
        SelThing?.TryGetComp<CompRadio>() is { Props.isStation: true } radio && radio.Bands.Any(b => b.path == BandPath.Hf);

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
            HfBoardPage page = HfBoard.Of(radio, dayKm);
            float y = FrontPanel(station, page, width);
            if (!page.Works) y = LinkSheetView.Note("PhobosRadio_StationWaitingPower".Translate(), PhobosWidgets.Bad, width, y);
            // Radio 0.72.0: a solar flare blacks out the sunlit side.
            if (page.Flare) y = LinkSheetView.Note("PhobosRadioHf_Flare".Translate(), FlareLamp, width, y);
            if (page.Bands.Count == 0) y = LinkSheetView.Note("PhobosRadioHf_NoTables".Translate(), PhobosWidgets.Bad, width, y);
            else
            {
                y = Board(page, width, y);
                // Radio 0.202.0: a radar that is heard on these bands, and whose it is.
                y = RadarNoiseView.Panel(station, page.Bands, width, y);
                // Radio 0.210.0: an old power line that hums here.
                y = LineHumView.Panel(station, page.Bands, width, y);
                y = Day(station.Map, page, width, y);
                // Radio 0.215.0 (docs/development/history-views.md, HV4): under the forecast, what the beacon monitor really heard.
                y = HeardByHourView.Panel(station.Map, page, width, y, NameWidth, HoursWidth);
                // Radio 0.205.0: what a radar hears of the same bands today.
                y = RadarBandsView.Panel(station.Map, width, y);
            }
            if (page.Works) y = Heard(page, width, y, scroll.y, scroll.y + outer.height);
            viewHeight = y + 10f;
            Note(station, page);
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

    private static void Note(Thing station, HfBoardPage page)
    {
        if (page.Bands.Count > 0 && Seen.Wants("radio.hf-band-panel", station))
            Seen.Note("radio.hf-band-panel", station, page.Bands.Count + " bands, sunspots " + page.Sunspots.ToString("0"));
        if (page.Monitor && Seen.Wants("radio.beacon-monitor", station)) Seen.Note("radio.beacon-monitor", station);
        string depth = RadioMod.Settings.displayMode.ToString();
        if (page.Bands.Count > 0 && Seen.Wants("radio.hf-board-look", station, depth))
            Seen.Note("radio.hf-board-look", station, page.OpenBands + " of " + page.Bands.Count + " bands open", depth);
    }

    // ---------- the front panel ----------

    /// <summary>The station's front panel: its callsign, how many bands are open, the band that reaches farthest, the hour here, the sunspots on a
    /// meter, and a lamp lit in a solar flare.</summary>
    private static float FrontPanel(Thing station, HfBoardPage page, float width)
    {
        var panel = new Rect(0f, 0f, width, 2f * StationPanel.Margin + StationPanel.LcdHeight);
        StationPanel.Plate(panel);
        string call = QslCalls.Home(station.Map.Tile);
        string best = page.Best is { } band
            ? "PhobosRadioHf_PanelBest".Translate(band.Band.ShortLabel.Named("BAND"), band.FarthestKm.ToString("N0").Named("KM")).Resolve()
            : "PhobosRadioHf_PanelShut".Translate().Resolve();
        Rect lcd = StationPanel.Display(panel, call.Length > 0 ? call : station.LabelShortCap,
            page.Works ? "PhobosRadioHf_PanelOpen".Translate(page.OpenBands.Named("OPEN"), page.Bands.Count.Named("BANDS")) : "PhobosRadioNet_PanelOff".Translate(),
            best, "PhobosRadioHf_PanelHour".Translate(HourText((int)HfForecast.LocalHour(station.Map)).Named("HOUR")));
        Rect line = StationPanel.DisplayLine(lcd);
        var sun = new Rect(line.x, line.y, line.width - StationPanel.LampWidth - 6f, line.height);
        string label = "PhobosRadioHf_PanelSun".Translate();
        float x = sun.x;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.AmberDim))
        {
            float labelWidth = Text.CalcSize(label).x + 8f;
            Widgets.Label(new Rect(x, sun.y, labelWidth, sun.height), label);
            x += labelWidth;
        }
        const int Segments = 12;
        int lit = Mathf.Clamp(Mathf.RoundToInt((float)(page.Sunspots / SolarCycle.BusySunspots) * Segments), 0, Segments);
        PhobosRows.SegmentMeter(new Rect(x, sun.y + 4f, StationPanel.MeterWidth, 14f), lit, Segments, Segments, StationPanel.AmberDim, StationPanel.AmberDim, SunOff);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.Amber))
            Widgets.Label(new Rect(x + StationPanel.MeterWidth + 8f, sun.y, 60f, sun.height), page.Sunspots.ToString("0"));
        if (Mouse.IsOver(sun))
            TooltipHandler.TipRegion(sun, "PhobosRadioHf_PanelSunTip".Translate(RadioRulesDef.Current.hfSolarCycleYears.ToString("0.#").Named("YEARS")));
        StationPanel.Lamp(line, "PhobosRadioHf_FlareLamp".Translate(), page.Flare, FlareLamp, "PhobosRadioHf_FlareLampTip".Translate());
        return panel.yMax + 8f;
    }

    // ---------- the board: bands against distances ----------

    /// <summary>The bands against the distances, this hour: a band glows in its own colour where it is open, brighter the more days it is.</summary>
    private static float Board(HfBoardPage page, float width, float y)
    {
        y = PhobosRows.SectionBar(y, width, RadioTextures.Signal, "PhobosRadioHf_Board".Translate(),
            "PhobosRadioHf_PanelOpen".Translate(page.OpenBands.Named("OPEN"), page.Bands.Count.Named("BANDS")));
        bool plain = RadioMod.Settings.displayMode == DisplayMode.Plain;
        IReadOnlyList<int> distances = HfForecast.DistancesKm;
        float cell = (width - NameWidth) / distances.Count;

        // Each distance is a button: it picks whose day is drawn below.
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(4f, y, NameWidth, 18f), "PhobosRadioHf_Km".Translate());
        for (int i = 0; i < distances.Count; i++)
            if (PhobosRows.Toggle(new Rect(NameWidth + i * cell + 1f, y, cell - 2f, 18f), distances[i].ToString("N0"), distances[i] == page.DayKm,
                    "PhobosRadioHf_PickDay".Translate(distances[i].ToString("N0").Named("KM"))))
                dayKm = distances[i];
        y += 21f;

        // In a flare with the sun up here the sky is blacked out, so the forecast is dimmed: it says what comes back after it.
        float strength = page.DarkHere ? 0.35f : 1f;
        bool anyWithout = false;
        foreach (HfBoardBand band in page.Bands)
        {
            Color colour = HfRose.ColorOf(band.Index);
            BandName(band, colour, new Rect(0f, y, NameWidth - 3f, CellHeight - 2f), plain);
            anyWithout |= band.Antennas.Count == 0;
            for (int i = 0; i < band.Outlook.ByDistance.Count && i < distances.Count; i++)
            {
                HfForecast.Reach reach = band.Outlook.ByDistance[i];
                var box = new Rect(NameWidth + i * cell + 1f, y, cell - 2f, CellHeight - 2f);
                double share = reach.HasPath ? reach.OpenShare : 0.0;
                // Filled for speech; for Morse alone, an outline.
                bool morse = reach.Carry == HfCarry.Morse && share >= ShutShare;
                Widgets.DrawBoxSolid(box, Glow(colour, share * strength * (morse ? 0.12 : 1.0)));
                if (morse)
                {
                    GUI.color = Glow(colour, share * strength);
                    Widgets.DrawBox(box);
                    GUI.color = Color.white;
                }
                bool open = reach.Open;
                string text = plain ? PlainShare(share, open, morse) : share < ShutShare ? "–" : "PhobosRadioHf_Percent".Translate((share * 100).ToString("0").Named("PERCENT")).Resolve();
                using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, open ? Color.white : new Color(1f, 1f, 1f, share < ShutShare ? 0.28f : 0.60f)))
                    Widgets.Label(box, open ? "<b>" + text + "</b>" : text);
                if (!Mouse.IsOver(box)) continue;
                Widgets.DrawHighlight(box);
                TooltipHandler.TipRegion(box, CellTip(band.Band, reach));
            }
            y += CellHeight;
        }
        return Small((anyWithout ? "PhobosRadioHf_BoardKeyGrey" : "PhobosRadioHf_BoardKey").Translate(), width, y + 1f);
    }

    /// <summary>A band's name beside its row, in grey where this station has no antenna for it; what it hears and has for it in the tooltip.</summary>
    private static void BandName(HfBoardBand band, Color colour, Rect rect, bool plain)
    {
        bool has = band.Antennas.Count > 0;
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.04f));
        PhobosRows.Edge(rect, colour);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, has ? Color.white : new Color(1f, 1f, 1f, 0.42f)))
            Widgets.Label(new Rect(rect.x + 8f, rect.y, rect.width - 8f, rect.height), band.Band.ShortLabel.Truncate(rect.width - 8f));
        RadarNoiseView.Mark(rect, band.Radar);
        if (!Mouse.IsOver(rect)) return;
        var tip = new StringBuilder();
        tip.Append(band.Band.LabelCap.Resolve().Colorize(ColoredText.TipSectionTitleColor)).Append('\n').Append(band.Band.description);
        tip.Append("\n\n").Append(has
            ? "PhobosRadioHf_TipAntennas".Translate(string.Join(", ", band.Antennas).Named("ANTENNAS")).Resolve()
            : "PhobosRadioHf_TipNoAntenna".Translate().Resolve());
        if (!plain && !double.IsNaN(band.Outlook.NoiseDbm))
            tip.Append("\n\n").Append("PhobosRadioHf_TipNoise".Translate(StationPanel.ReadingText(SMeter.Read(band.Outlook.NoiseDbm, band.Band.centreMHz)).Named("READING"),
                band.Outlook.NoiseDbm.ToString("0").Named("NOISE"), (band.Outlook.BandwidthHz / 1000.0).ToString("0.#").Named("KHZ")).Resolve());
        TooltipHandler.TipRegion(rect, tip + RadarNoiseView.Tip(band.Radar) + LineHumView.Tip(band.HumDb));
    }

    private static string CellTip(BandDef band, HfForecast.Reach reach)
    {
        string km = reach.Km.ToString("N0");
        if (!reach.HasPath)
            return (reach.OpenShare >= ShutShare ? "PhobosRadioHf_TipWeak" : "PhobosRadioHf_TipNoPath").Translate(band.LabelCap.Named("BAND"), km.Named("KM"));
        string tip = (reach.Carry == HfCarry.Speech ? "PhobosRadioHf_TipCell" : "PhobosRadioHf_TipCellMorse").Translate(band.LabelCap.Named("BAND"), km.Named("KM"), (reach.OpenShare * 100).ToString("0").Named("PERCENT"));
        return RadioMod.Settings.displayMode == DisplayMode.Plain
            ? tip
            : tip + "\n\n" + "PhobosRadioHf_TipMuf".Translate(reach.MufMHz.ToString("0.0").Named("MUF"), band.centreMHz.ToString("0.0").Named("MHZ"));
    }

    private static string PlainShare(double share, bool open, bool morse) =>
        (open ? morse ? "PhobosRadioHf_PlainMorse" : "PhobosRadioHf_PlainOpen" : share >= ShutShare ? "PhobosRadioHf_PlainMaybe" : "PhobosRadioHf_PlainShut").Translate();

    /// <summary>A band's colour by the share of days it is open: dark when shut, full when it is open every day.</summary>
    private static Color Glow(Color colour, double share) => Color.Lerp(Shut, new Color(colour.r * 0.82f, colour.g * 0.82f, colour.b * 0.82f), Mathf.Pow((float)share, 0.85f));

    // ---------- the day ----------

    /// <summary>The bands round the clock for the distance picked: a ribbon each in its colour under a strip of day and night, the hour it is now
    /// marked, and when each is open at its right.</summary>
    private float Day(Map map, HfBoardPage page, float width, float y)
    {
        y = PhobosRows.SectionBar(y + 2f, width, RadioLogIcons.Reach, "PhobosRadioHf_Day".Translate(page.DayKm.ToString("N0").Named("KM")));
        if (dayPicture == null || !ReferenceEquals(dayPainted, page.Bands[0].Day)) PaintDay(page);
        float chartWidth = width - NameWidth - HoursWidth;
        var chart = new Rect(NameWidth, y, chartWidth, SkyHeight + 2f + page.Bands.Count * RibbonHeight);
        GUI.DrawTexture(chart, dayPicture, ScaleMode.StretchToFill);

        float now = chart.x + chart.width * HfForecast.LocalHour(map) / 24f;
        for (int hour = 6; hour < 24; hour += 6) Widgets.DrawBoxSolid(new Rect(chart.x + chart.width * hour / 24f, chart.y, 1f, chart.height), new Color(0f, 0f, 0f, 0.45f));
        float ribbon = chart.y + SkyHeight + 2f;
        foreach (HfBoardBand band in page.Bands)
        {
            Widgets.DrawBoxSolid(new Rect(chart.x, ribbon + RibbonHeight - 1f, chart.width, 1f), new Color(0f, 0f, 0f, 0.65f));
            Color colour = HfRose.ColorOf(band.Index);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, colour)) Widgets.Label(new Rect(8f, ribbon, NameWidth - 8f, RibbonHeight), band.Band.ShortLabel.Truncate(NameWidth - 8f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, band.Open.Never ? Ink : Color.white))
                Widgets.Label(new Rect(chart.xMax, ribbon, HoursWidth - 4f, RibbonHeight), OpenText(band.Open));
            ribbon += RibbonHeight;
        }
        Widgets.DrawBoxSolid(new Rect(now - 1f, chart.y - 2f, 2f, chart.height + 4f), StationPanel.Amber);
        if (Mouse.IsOver(chart)) DayTip(page, chart);

        y = chart.yMax + 2f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, Ink))
            for (int hour = 0; hour <= 24; hour += 6)
            {
                float at = chart.x + chart.width * hour / 24f;
                // The hour now takes the place of one it would print over.
                if (Mathf.Abs(at - now) > 34f) Widgets.Label(new Rect(at - 30f, y, 60f, 16f), HourText(hour % 24));
            }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, StationPanel.Amber))
            Widgets.Label(new Rect(now - 30f, y, 60f, 16f), "PhobosRadioHf_Now".Translate());
        return Small("PhobosRadioHf_DayKey".Translate(), width, y + 17f);
    }

    private static void DayTip(HfBoardPage page, Rect chart)
    {
        Vector2 mouse = Event.current.mousePosition;
        int hour = Mathf.Clamp((int)((mouse.x - chart.x) / chart.width * 24f), 0, 23);
        int row = Mathf.FloorToInt((mouse.y - chart.y - SkyHeight - 2f) / RibbonHeight);
        if (row < 0 || row >= page.Bands.Count || page.Bands[row].Day is not { } day) return;
        HfBoardBand band = page.Bands[row];
        TooltipHandler.TipRegion(chart, "PhobosRadioHf_TipHour".Translate(band.Band.LabelCap.Named("BAND"), HourText(hour).Named("HOUR"),
            page.DayKm.ToString("N0").Named("KM"), (day.ByHour[hour] * 100).ToString("0").Named("PERCENT"))
            + (day.ByHour[hour] > 0 && day.Speech[hour] <= 0 ? " " + "PhobosRadioHf_TipHourMorse".Translate().Resolve() : ""));
    }

    /// <summary>The day's picture: a strip of day and night, then a ribbon a band, each hour running into the next.</summary>
    private void PaintDay(HfBoardPage page)
    {
        dayPainted = page.Bands[0].Day;
        const int Wide = 24 * PointsPerHour;
        int high = (int)SkyHeight + 2 + page.Bands.Count * (int)RibbonHeight;
        if (dayPicture == null || dayPicture.height != high)
        {
            if (dayPicture != null) Object.Destroy(dayPicture);
            dayPicture = new Texture2D(Wide, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        }
        var points = new Color32[Wide * high];
        for (int x = 0; x < Wide; x++)
        {
            double hour = (x + 0.5) / PointsPerHour;
            Color32 sky = page.Daylight.Count == 24 ? Color.Lerp(Night, DayLight, (float)HfDayRule.At(page.Daylight, hour)) : Night;
            // Rows run from the picture's foot up, so the first band is the last painted.
            for (int down = 0; down < high; down++)
            {
                Color32 colour;
                if (down < SkyHeight) colour = sky;
                else if (down < SkyHeight + 2f) colour = Shut;
                else
                {
                    HfBoardBand band = page.Bands[Mathf.Min(page.Bands.Count - 1, (down - (int)SkyHeight - 2) / (int)RibbonHeight)];
                    colour = band.Day is { } day
                        ? Glow(HfRose.ColorOf(band.Index), HfDayRule.At(day.Speech, hour) * (1 - MorseGlow) + HfDayRule.At(day.ByHour, hour) * MorseGlow)
                        : Shut;
                }
                points[(high - 1 - down) * Wide + x] = colour;
            }
        }
        dayPicture.SetPixels32(points);
        dayPicture.Apply(false);
    }

    private static string HourText(int hour) => "PhobosRadioHf_Hour".Translate(hour.ToString("00").Named("HOUR"));

    private static string OpenText(OpenHours open) => open.Never ? "PhobosRadioHf_OpenNever".Translate()
        : open.Always ? "PhobosRadioHf_OpenAlways".Translate()
        : "PhobosRadioHf_OpenFrom".Translate(open.From.ToString("00").Named("FROM"), open.Until.ToString("00").Named("UNTIL"));

    // ---------- what the beacon monitor hears ----------

    /// <summary>Today's real openings, by the beacon monitor (Radio 0.89.0; the planet's beacon chain since 0.112.0): each beacon heard with the
    /// steps of its power heard on each band, then the towns heard on the bands that have no beacons.</summary>
    private static float Heard(HfBoardPage page, float width, float y, float top, float bottom)
    {
        y = PhobosRows.SectionBar(y + 2f, width, RadioLogIcons.Friends, "PhobosRadioHf_Beacons".Translate(),
            page.Monitor ? "PhobosRadioHf_BeaconsCount".Translate(page.Beacons.Count.Named("HEARD"), page.ChainCount.Named("COUNT")) : null);
        if (!page.Monitor) return StationPanel.DimLine(width, y, "PhobosRadioHf_NoMonitor".Translate());
        if (page.Beacons.Count == 0) y = StationPanel.DimLine(width, y, "PhobosRadioHf_NoBeacons".Translate());
        else y = Beacons(page, width, y, top, bottom);
        if (page.Towns.Count == 0) return y;

        y = PhobosRows.SectionBar(y + 2f, width, RadioLogIcons.Reach, "PhobosRadioHf_Towns".Translate());
        foreach (HfForecast.HeardNow heard in page.Towns)
        {
            Color colour = HfRose.ColorOf(IndexOf(page, heard.Band));
            string places = heard.Places.Count > 0 ? string.Join(", ", heard.Places) : "PhobosRadioHf_TownsNone".Translate().Resolve();
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft))
            {
                float height = Mathf.Max(18f, Text.CalcHeight(places, width - NameWidth - 4f) + 2f);
                PhobosRows.Edge(new Rect(0f, y, width, height), colour);
                GUI.color = colour;
                Widgets.Label(new Rect(8f, y, NameWidth - 8f, height), heard.Band.ShortLabel.Truncate(NameWidth - 8f));
                GUI.color = heard.Places.Count > 0 ? Color.white : Ink;
                Widgets.Label(new Rect(NameWidth, y, width - NameWidth - 4f, height), places);
                GUI.color = Color.white;
                y += height + 2f;
            }
        }
        return y + 4f;
    }

    private static float Beacons(HfBoardPage page, float width, float y, float top, float bottom)
    {
        const float Cell = 46f;
        float cells = width - page.BeaconBands.Count * Cell;
        for (int i = 0; i < page.BeaconBands.Count; i++)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, HfRose.ColorOf(IndexOf(page, page.BeaconBands[i]))))
                Widgets.Label(new Rect(cells + i * Cell, y, Cell, 18f), page.BeaconBands[i].ShortLabel);
        y += 19f;
        for (int b = 0; b < page.Beacons.Count; b++, y += BeaconRowHeight)
        {
            if (y + BeaconRowHeight < top || y > bottom) continue;
            HfBoardBeacon beacon = page.Beacons[b];
            var row = new Rect(0f, y, width, BeaconRowHeight);
            if (b % 2 == 1) Widgets.DrawAltRect(row);
            Widgets.DrawHighlightIfMouseover(row);
            StationPanel.FactionIcon(beacon.Settlement.Faction, new Rect(6f, y + 4f, 18f, 18f));
            float x = 30f;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, StationPanel.Amber))
            {
                float callWidth = Text.CalcSize(beacon.Call).x + 8f;
                Widgets.Label(new Rect(x, y, callWidth, BeaconRowHeight), beacon.Call);
                x += callWidth;
            }
            string km = "PhobosRadioHf_KmAway".Translate(beacon.Km.ToString("N0").Named("KM"));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ColoredText.SubtleGrayColor))
            {
                float kmWidth = Text.CalcSize(km).x + 8f;
                float placeWidth = Mathf.Max(20f, cells - x - kmWidth - 4f);
                Widgets.Label(new Rect(x, y, placeWidth, BeaconRowHeight), beacon.Settlement.LabelCap.Truncate(placeWidth));
                Text.Anchor = TextAnchor.MiddleRight;
                Widgets.Label(new Rect(cells - kmWidth - 6f, y, kmWidth, BeaconRowHeight), km);
            }
            for (int i = 0; i < beacon.WeakestWatts.Count; i++)
                Steps(new Rect(cells + i * Cell + 6f, y + 6f, Cell - 12f, BeaconRowHeight - 12f), beacon.WeakestWatts[i], HfRose.ColorOf(IndexOf(page, page.BeaconBands[i])));
            if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, BeaconTip(page, beacon));
            if (Widgets.ButtonInvisible(row)) CameraJumper.TryJumpAndSelect(beacon.Settlement);
        }
        return Small("PhobosRadioHf_BeaconsKey".Translate(), width, y + 2f);
    }

    /// <summary>A beacon's four dashes on one band, 100 to 0.1 watts, each lit that is heard.</summary>
    private static void Steps(Rect rect, double weakestWatts, Color colour)
    {
        float wide = (rect.width - (BeaconRule.StepsWatts.Length - 1) * 2f) / BeaconRule.StepsWatts.Length;
        for (int i = 0; i < BeaconRule.StepsWatts.Length; i++)
        {
            bool lit = weakestWatts > 0 && BeaconRule.StepsWatts[i] >= weakestWatts * 0.999;
            Widgets.DrawBoxSolid(new Rect(rect.x + i * (wide + 2f), rect.y, wide, rect.height), lit ? colour : new Color(1f, 1f, 1f, 0.06f));
        }
    }

    private static string BeaconTip(HfBoardPage page, HfBoardBeacon beacon)
    {
        var tip = new StringBuilder();
        tip.Append("PhobosRadioHf_BeaconAt".Translate(beacon.Call.Named("CALL"), beacon.Settlement.LabelCap.Named("PLACE"), beacon.Km.ToString("N0").Named("KM")).Resolve()
            .Colorize(ColoredText.TipSectionTitleColor));
        for (int i = 0; i < beacon.WeakestWatts.Count; i++)
            if (beacon.WeakestWatts[i] > 0)
                tip.Append('\n').Append("PhobosRadioHf_BeaconDown".Translate(page.BeaconBands[i].LabelCap.Named("BAND"), RadioBeacons.Watts(beacon.WeakestWatts[i]).Named("WATTS")).Resolve());
        return tip.Append("\n\n").Append("PhobosRadioHf_BeaconFind".Translate().Resolve()).ToString();
    }

    private static int IndexOf(HfBoardPage page, BandDef band) => page.Bands.FirstOrDefault(b => b.Band == band)?.Index ?? 0;

    /// <summary>A small grey sentence across the width, as tall as it needs; returns the y below it.</summary>
    private static float Small(string text, float width, float y)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
        {
            float height = Text.CalcHeight(text, width - 8f);
            Widgets.Label(new Rect(4f, y, width - 8f, height), text);
            return y + height + 6f;
        }
    }
}

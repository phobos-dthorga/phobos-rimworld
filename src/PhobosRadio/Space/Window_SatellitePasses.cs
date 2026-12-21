using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Every satellite of the player's crossing the sky of every home (Radio 0.103.0; redrawn as the sky arc in 0.144.0, docs/development/radio-data-links.md,
/// DL10, DL11 and DL53): the pass under way or the next one, how high it climbs, and for one that carries mail what the pass carries each way.
/// Since Radio 0.418.0 (RS7) a recon satellite's own fast downlink has a row of its own beside the 70 cm take, or a note of what the home lacks.
/// Presentation only: the figures are <see cref="SatelliteSky"/>'s, read again at most every 250 ticks.
/// </summary>
public class Window_SatellitePasses : KitPanel
{
    const float SkyWidth = 400f, SkyHeight = 176f, SpeedsHeight = 46f, HeaderHeight = 30f, CardGap = 12f, NeverHeight = 22f, FastRowHeight = 44f;

    Vector2 scroll;
    readonly List<SkyCard> cards = new();
    readonly List<string> never = new();
    int readTick = -99999;
    /// <summary>Whether the passes that carry most come first, rather than the soonest.</summary>
    bool byTake;

    public Window_SatellitePasses()
    {
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(760f, 700f);

    /// <summary>The button that opens it, for a satellite on the world map and for the silo.</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosRadioSat_PassesLabel".Translate(),
        defaultDesc = "PhobosRadioSat_PassesDesc".Translate(),
        icon = SatelliteTextures.Passes,
        action = Open,
    };

    public static void Open()
    {
        Find.WindowStack.Add(new Window_SatellitePasses());
        if (Seen.Wants("radio.satellite-passes")) Seen.Note("radio.satellite-passes", null, "opened");
    }

    void Read()
    {
        readTick = Find.TickManager.TicksGame;
        cards.Clear();
        never.Clear();
        List<IGroundSite> sites = GroundStations.Sites().ToList();
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            foreach (Map map in Find.Maps)
                if (SatelliteSky.HomeUnder(map)) Add(new SkyCard(satellite, map));
            // Radio 0.179.0: over each far ground station, for those that carry mail.
            if (satellite.Payload.CarriesData)
                foreach (IGroundSite site in sites) Add(new SkyCard(satellite, site));
        }
        Sort();
        if (cards.FirstOrDefault(card => card.Figures != null) is { Figures: { } figures } one && Seen.Wants("radio.sky-arc", null, one.Satellite.Geostationary ? "geostationary" : "low"))
            Seen.Note("radio.sky-arc", null, one.Satellite.Label + " over " + one.Place, one.Satellite.Geostationary ? "geostationary" : "low",
                new[] { new KeyValuePair<string, double>("downMegabytes", figures.DownBits / 8e6), new KeyValuePair<string, double>("upMegabytes", figures.UpBits / 8e6) });
        if (Seen.Wants("radio.fast-downlink-shown", null, "passes") && cards.FirstOrDefault(card => card.Fast != null) is { Fast: { } fast } heard)
            Seen.Note("radio.fast-downlink-shown", null, heard.Satellite.Label + " over " + heard.Place + " by " + heard.FastStation, "passes",
                new[] { new KeyValuePair<string, double>("passMegabytes", fast.DownBits / 8e6), new KeyValuePair<string, double>("dayMegabytes", fast.DayDownBits / 8e6) });
    }

    void Add(SkyCard card)
    {
        if (card.Track != null) cards.Add(card);
        else never.Add("PhobosRadioSat_PassNeverLine".Translate(card.Satellite.Label.Named("SATELLITE"),
            (card.Satellite.Geostationary ? "PhobosRadioSat_PassNeverLow" : "PhobosRadioSat_PassNever").Translate(card.Place.Named("HOME")).Named("WHY")).Resolve());
    }

    void Sort()
    {
        // Radio 0.235.0: by what a day's passes carry, since with the planet turning they differ.
        // Radio 0.418.0: a card's take is the more of its two ways down, as the pictures go by whichever carries more.
        List<SkyCard> sorted = (byTake ? cards.OrderByDescending(card => System.Math.Max(card.Figures?.DayDownBits ?? -1, card.Fast?.DayDownBits ?? -1)).ThenBy(card => card.RisesInTicks)
            : cards.OrderBy(card => card.UpNow ? -1 : card.RisesInTicks).ThenByDescending(card => card.Figures?.DownBits ?? -1)).ToList();
        cards.Clear();
        cards.AddRange(sorted);
    }

    protected override void DrawBody(Rect body, Rect whole) => Draw(whole);

    void Draw(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= WorldObject_PhobosSatellite.LookTicks || now < readTick || cards.Any(card => card.Satellite.Destroyed)) Read();
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioSat_PassesTitle".Translate());
        Text.Font = GameFont.Small;
        var body = new Rect(inRect.x, inRect.y + 40f, inRect.width, inRect.height - 40f - CloseButSize.y - 8f);
        // Radio 0.238.0 (SPL5): the planner, beside the sorting.
        if (Widgets.ButtonText(new Rect(inRect.xMax - 420f, inRect.y + 6f, 110f, 22f), "PhobosLaunchCtl_ButtonLabel".Translate())) Window_LaunchControl.Open("passes");
        if (cards.Count == 0 && never.Count == 0)
        {
            Widgets.Label(body, "PhobosRadioSat_PassesNone".Translate());
            return;
        }
        if (cards.Count > 1)
        {
            if (KitRows.Toggle(new Rect(inRect.xMax - 300f, inRect.y + 6f, 120f, 22f), "PhobosRadioSat_SortSoonest".Translate(), !byTake, "PhobosRadioSat_SortSoonestTip".Translate()))
            {
                byTake = false;
                Sort();
            }
            if (KitRows.Toggle(new Rect(inRect.xMax - 176f, inRect.y + 6f, 140f, 22f), "PhobosRadioSat_SortMost".Translate(), byTake, "PhobosRadioSat_SortMostTip".Translate()))
            {
                byTake = true;
                Sort();
            }
        }
        float width = body.width - 16f;
        var view = new Rect(0f, 0f, width, cards.Sum(CardHeight) + never.Count * NeverHeight + 6f);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = 0f;
        foreach (SkyCard card in cards)
        {
            float height = CardHeight(card);
            // Only what is on screen is drawn.
            if (y + height >= scroll.y && y <= scroll.y + body.height) Card(new Rect(0f, y, width, height - CardGap), card);
            y += height;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, PhobosWidgets.Off))
            foreach (string line in never)
            {
                Widgets.Label(new Rect(4f, y, width - 8f, NeverHeight), line);
                y += NeverHeight;
            }
        Widgets.EndScrollView();
    }

    static bool ShowsSpeeds(SkyCard card) => card.Figures != null && !card.Track!.Always;

    static float CardHeight(SkyCard card) => HeaderHeight + SkyHeight + (ShowsSpeeds(card) ? SpeedsHeight + 2f : 0f) + (card.Fast != null ? FastRowHeight : 0f) + CardGap;

    static void Card(Rect rect, SkyCard card)
    {
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.03f));
        KitRows.Edge(rect, card.Satellite.Silent ? PhobosWidgets.Off : card.UpNow ? PhobosWidgets.Good : SkyArc.DownColour);
        float x = rect.x + 10f;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, new Color(1f, 0.85f, 0.5f)))
        {
            string title = "PhobosRadioSat_CardTitle".Translate(card.Satellite.Label.Named("CALL"), card.Place.Named("HOME")).Resolve();
            Widgets.Label(new Rect(x, rect.y, 420f, HeaderHeight), title.Truncate(420f));
            x += Mathf.Min(420f, Text.CalcSize(title).x) + 12f;
        }
        (string word, Color colour) = card.Satellite.Silent ? ("PhobosRadioSat_PillSilent".Translate().Resolve(), PhobosWidgets.Off)
            : card.Track!.Always ? ("PhobosRadioSat_PillAlways".Translate().Resolve(), PhobosWidgets.Good)
            : card.UpNow ? ("PhobosRadioSat_PillNow".Translate().Resolve(), PhobosWidgets.Good)
            : ("PhobosRadioSat_PillNext".Translate(card.RisesInTicks.ToStringTicksToPeriod().Named("TIME")).Resolve(), PhobosWidgets.Caution);
        KitRows.Pill(x, rect.y + (HeaderHeight - KitRows.PillHeight) / 2f, word, colour);

        var sky = new Rect(rect.x + 8f, rect.y + HeaderHeight, SkyWidth, SkyHeight);
        SkyArc.DrawSky(sky, card);
        if (ShowsSpeeds(card)) SkyArc.DrawSpeeds(new Rect(sky.x, sky.yMax + 2f, SkyWidth, SpeedsHeight), card);
        Tiles(new Rect(sky.xMax + 10f, sky.y, rect.xMax - sky.xMax - 16f, rect.yMax - sky.y), card);
    }

    static void Tiles(Rect rect, SkyCard card)
    {
        const float Gap = 4f, High = 40f;
        float wide = (rect.width - Gap) / 2f;
        int at = 0;
        void Tile(string label, string value, Color colour, string? tip = null)
        {
            KitRows.Tile(new Rect(rect.x + at % 2 * (wide + Gap), rect.y + at / 2 * (High + Gap), wide, High), label, value, colour, tip);
            at++;
        }
        // Radio 0.235.0: with the planet turning each pass differs, so the card's own pass.
        double clock = SatelliteSky.Clock(card.Satellite);
        Tile("PhobosRadioSat_TileHighest".Translate(), RadioUnits.Degrees((card.Track!.HighestOf(clock) * Mathf.Rad2Deg).ToString("0")), Color.white, "PhobosRadioSat_TileHighestTip".Translate());
        if (card.Track.Always) Tile("PhobosRadioSat_TileLasts".Translate(), "PhobosRadioSat_Always".Translate(), Color.white);
        else if (card.UpNow) Tile("PhobosRadioSat_TileLeft".Translate(), ((int)(card.Sets - SatelliteSky.Clock(card.Satellite))).ToStringTicksToPeriod(), PhobosWidgets.Good);
        else Tile("PhobosRadioSat_TileLasts".Translate(), ((int)(card.Sets - card.Rises)).ToStringTicksToPeriod(), Color.white);
        if (card.Figures is { } figures)
        {
            bool always = card.Track.Always;
            string each = (always ? "PhobosRadioSat_TakeHourTip" : "PhobosRadioSat_TakePassTip").Translate().Resolve();
            (double passDown, double passUp) = figures.PassAt(clock);
            Tile("PhobosRadioSat_TileDown".Translate(), RadioData.Size(passDown), SkyArc.DownColour, each);
            Tile("PhobosRadioSat_TileUp".Translate(), RadioData.Size(passUp), SkyArc.UpColour, each);
            if (card.UpNow && !card.Satellite.Silent)
            {
                (double down, double up) = figures.SpeedAt(SatelliteSky.Clock(card.Satellite));
                Tile("PhobosRadioSat_TileNowDown".Translate(), down > 0 ? RadioData.Speed(down) : "PhobosRadio_DataNone".Translate().Resolve(), SkyArc.DownColour);
                Tile("PhobosRadioSat_TileNowUp".Translate(), up > 0 ? RadioData.Speed(up) : "PhobosRadio_DataNone".Translate().Resolve(), SkyArc.UpColour);
            }
            else if (!always)
            {
                Tile("PhobosRadioSat_TileDayDown".Translate(), RadioData.Size(figures.DayDownBits), SkyArc.DownColour, "PhobosRadioSat_TileDayTip".Translate());
                Tile("PhobosRadioSat_TileDayUp".Translate(), RadioData.Size(figures.DayUpBits), SkyArc.UpColour, "PhobosRadioSat_TileDayTip".Translate());
            }
        }
        // Radio 0.418.0 (RS7): the satellite's own fast downlink, down only, beside the 70 cm take.
        if (card.Fast is { } fast)
        {
            if (at % 2 == 1) at++;
            string tip = "PhobosRadioSat_TileFastTip".Translate(card.FastStation!.Named("STATION")).Resolve();
            Tile("PhobosRadioSat_TileFast".Translate(), RadioData.Size(card.Track.Always ? fast.DownBits : fast.PassAt(clock).Down), SkyArc.DownColour, tip);
            if (card.UpNow && !card.Satellite.Silent && !card.Track.Always)
            {
                double down = fast.SpeedAt(clock).Down;
                Tile("PhobosRadioSat_TileFastNow".Translate(), down > 0 ? RadioData.Speed(down) : "PhobosRadio_DataNone".Translate().Resolve(), SkyArc.DownColour, tip);
            }
            else if (!card.Track.Always) Tile("PhobosRadioSat_TileFastDay".Translate(), RadioData.Size(fast.DayDownBits), SkyArc.DownColour, "PhobosRadioSat_TileDayTip".Translate());
        }
        string note = card.Why is { } why ? "PhobosRadioSat_NoteNoLink".Translate(why.Named("WHY")).Resolve()
            : (card.Satellite.GetComponent<Recon.WorldObjectComp_ReconCamera>() != null ? "PhobosRadioRecon_PassNote" : card.Satellite.Payload.telescope != null ? "PhobosRadioSky_PassNote" : card.Satellite.Payload.CarriesMail ? "PhobosRadioSat_NoteMail" : "PhobosRadioSat_NoteVoice").Translate().Resolve();
        if (card.OnBy != null) note = card.OnBy;
        if (card.AlongGround) note += " " + "PhobosRadioSky_LooksAlong".Translate().Resolve();
        if (card.FastMissing) note += " " + "PhobosRadioSky_FastDownNone".Translate(card.Place.Named("HOME")).Resolve();
        float top = rect.y + (at + 1) / 2 * (High + Gap) + 2f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet)) Widgets.Label(new Rect(rect.x, top, rect.width, rect.yMax - top), note);
    }
}

/// <summary>The satellites' button pictures: the night run's icons when shipped, else the satellite's own picture (never the red X).</summary>
[StaticConstructorOnStartup]
public static class SatelliteTextures
{
    static Texture2D Or(string path, string fallback) =>
        KitIcons.Get(path, fallback);

    public static readonly Texture2D Passes = Or("Phobos/Radio/Satellites/Passes", "Phobos/Radio/Things/Satellites/Satellite");
    public static readonly Texture2D Launch = Or("Phobos/Radio/Satellites/Launch", "Phobos/Radio/Things/Satellites/LaunchSilo");
    /// <summary>A hop from one satellite to another, on the link sheet (Radio 0.107.4).</summary>
    public static readonly Texture2D Crosslink = Or("Phobos/Radio/Satellites/Crosslink", "Phobos/Radio/Things/Satellites/Satellite");
    /// <summary>A satellite, in the sky and in lists (Radio 0.144.0): its icon on the world map.</summary>
    public static readonly Texture2D Satellite = Or("Phobos/Radio/Satellites/Satellite", "Phobos/Radio/Things/Satellites/Satellite");
    /// <summary>The station's mail button (Radio 0.144.0): the game's own letter, else the passes' picture.</summary>
    public static readonly Texture2D Mail = Or("UI/Letters/LetterUnopened", "Phobos/Radio/Satellites/Passes");
    /// <summary>The planner's button (Radio 0.238.0): its own icon from a night run once made, else the passes' picture.</summary>
    public static readonly Texture2D Planner = Or("Phobos/Radio/Satellites/Planner", "Phobos/Radio/Satellites/Passes");
}

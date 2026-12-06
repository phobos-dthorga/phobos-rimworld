using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The satellite planner (slice 15 of the 6 Dec 2026 round; SPL5, SPL7 and SPL10 in docs/development/satellite-planner.md): a window on the
/// UI kit with three views. <b>Globe</b>: each satellite's kind and footprint, and while the view is open, their tracks and footprints on the
/// world map (<see cref="SatellitePlannerGlobe"/>). <b>Cover</b>: for each home and far ground station, a time strip of the next day with a
/// bar per satellite while it is up, the constellation's sum on top and its gaps marked. <b>Fleet</b>: each satellite's battery, the day it
/// will be worn, how long it may last after (the death rule's mean) and the replacements due in order. Presentation only: the figures are
/// <see cref="SatelliteSky"/>'s and the rules', read again at most every 250 ticks.
/// <para>Cost: nothing while closed. Open, the cover view walks each satellite's kept passes for a day over each place every 250 ticks (a few
/// passes each); the globe view's tracks are worked out every 250 ticks, 120 points a lap for two laps a satellite.</para>
/// </summary>
public class Window_SatellitePlanner : KitPanel
{
    public const string ViewStrip = "satellite-planner";
    const float RowHeight = 24f, LabelWidth = 190f, StripGap = 3f, ReadEvery = WorldObject_PhobosSatellite.LookTicks;
    /// <summary>How many hours the strip's divisions stand for.</summary>
    const int DivisionHours = 6;

    static readonly string[] ViewKeys = { "globe", "cover", "fleet" };
    KitView[]? views;
    Vector2 scroll;
    int readTick = -99999;
    string readView = "";
    readonly List<PlaceCover> places = new();
    readonly List<FleetLine> fleet = new();

    sealed class PlaceCover
    {
        public string Label = "";
        public readonly List<KitSpan> All = new();
        public readonly List<(WorldObject_PhobosSatellite Satellite, List<KitSpan> Spans)> Bars = new();
        public float Covered, Gap;
    }

    sealed class FleetLine
    {
        public WorldObject_PhobosSatellite Satellite = null!;
        public string State = "", Worn = "", After = "";
        public double WornInDays;
    }

    public Window_SatellitePlanner()
    {
        doCloseButton = true;
    }

    protected override Vector2 WantedSize => new(820f, 680f);

    protected override string? Title => "PhobosSatPlan_Title".Translate();

    /// <summary>Whether its globe view is showing, so the world map draws the tracks.</summary>
    public bool ShowsGlobe => KitViews.Chosen(ViewStrip, Views) == "globe";

    KitView[] Views => views ??= ViewKeys.Select(static key => new KitView(key, ("PhobosSatPlan_View_" + key).Translate(), ("PhobosSatPlan_View_" + key + "Tip").Translate())).ToArray();

    /// <summary>The button that opens it: on the passes window, the silo and each satellite.</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosSatPlan_ButtonLabel".Translate(),
        defaultDesc = "PhobosSatPlan_ButtonDesc".Translate(),
        icon = SatelliteTextures.Planner,
        action = Open,
    };

    public static void Open()
    {
        if (Find.WindowStack.WindowOfType<Window_SatellitePlanner>() is { } open)
        {
            Find.WindowStack.Notify_ClickedInsideWindow(open);
            return;
        }
        Find.WindowStack.Add(new Window_SatellitePlanner());
        if (Seen.Wants("radio.satellite-planner")) Seen.Note("radio.satellite-planner", null, Satellites.InOrbit().Count() + " in orbit");
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        string view = KitViews.Strip(new Rect(body.x, body.y, body.width, KitViews.Height), ViewStrip, Views);
        int now = Find.TickManager.TicksGame;
        if (view != readView || now - readTick >= ReadEvery || now < readTick) Read(view);
        var rest = new Rect(body.x, body.y + KitViews.Height + 8f, body.width, body.height - KitViews.Height - 8f - CloseButSize.y - 8f);
        if (!Satellites.InOrbit().Any())
        {
            KitText.Empty(rest, "PhobosSatPlan_None".Translate());
            return;
        }
        switch (view)
        {
            case "cover": DrawCover(rest); break;
            case "fleet": DrawFleet(rest); break;
            default: DrawGlobe(rest); break;
        }
    }

    void Read(string view)
    {
        readTick = Find.TickManager.TicksGame;
        readView = view;
        if (view == "cover") ReadCover();
        else if (view == "fleet") ReadFleet();
    }

    // ===== Globe (SPL5) =====

    void DrawGlobe(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_GlobeNote".Translate()) + 6f;
        if (Widgets.ButtonText(new Rect(rect.x, y, 220f, 28f), "PhobosSatPlan_ShowWorld".Translate()))
        {
            CameraJumper.TryShowWorld();
            if (Seen.Wants("radio.satellite-planner-globe")) Seen.Note("radio.satellite-planner-globe", null, Satellites.InOrbit().Count() + " drawn");
        }
        y += 36f;
        Legend(new Rect(rect.x, y, rect.width, RowHeight));
        y += RowHeight + 6f;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        List<WorldObject_PhobosSatellite> satellites = Satellites.InOrbit().ToList();
        var view = new Rect(0f, 0f, list.width - 16f, satellites.Count * RowHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < satellites.Count; i++)
        {
            WorldObject_PhobosSatellite satellite = satellites[i];
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, SatellitePlannerGlobe.ColourOf(satellite));
            string line = "PhobosSatPlan_GlobeRow".Translate(satellite.Label.Named("SATELLITE"), KindOf(satellite).Named("KIND"),
                RadioUnits.Distance(satellite.HeightMetres).Named("HEIGHT"), RadioUnits.Distance(SatellitePlannerGlobe.FootprintMetres(satellite)).Named("REACH")).Resolve();
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 8f, row.height), line);
            Widgets.DrawHighlightIfMouseover(row);
            if (Widgets.ButtonInvisible(row)) KitGlobe.JumpTo(new GlobalTargetInfo(satellite));
        }
        Widgets.EndScrollView();
    }

    static void Legend(Rect rect)
    {
        float x = rect.x;
        foreach (SatellitePlannerGlobe.Kind kind in System.Enum.GetValues(typeof(SatellitePlannerGlobe.Kind)))
        {
            string label = ("PhobosSatPlan_Kind_" + kind).Translate();
            float width = Text.CalcSize(label).x + 26f;
            Widgets.DrawBoxSolid(new Rect(x, rect.y + 6f, 12f, 12f), SatellitePlannerGlobe.ColourOf(kind));
            Widgets.Label(new Rect(x + 16f, rect.y, width, rect.height), label);
            x += width + 8f;
        }
    }

    static string KindOf(WorldObject_PhobosSatellite satellite) => ("PhobosSatPlan_Kind_" + SatellitePlannerGlobe.KindOf(satellite)).Translate();

    // ===== Cover over a day (SPL7) =====

    void ReadCover()
    {
        places.Clear();
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile)) places.Add(CoverOver(map.Parent.LabelCap, map.Tile));
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) places.Add(CoverOver(place.LabelCap, place.Tile));
        if (places.Count > 0 && Seen.Wants("radio.satellite-cover"))
            Seen.Note("radio.satellite-cover", null, places[0].Label + ": " + places[0].Covered.ToStringPercent() + " covered", null,
                new[] { new KeyValuePair<string, double>("places", places.Count), new KeyValuePair<string, double>("covered", places[0].Covered) });
    }

    /// <summary>Over the next day from now: each satellite's passes over the tile as spans, from its kept day of passes.</summary>
    static PlaceCover CoverOver(string label, PlanetTile tile)
    {
        var cover = new PlaceCover { Label = label };
        double day = GenDate.TicksPerDay;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || SatelliteSky.Track(satellite, tile) is not { } track) continue;
            var spans = new List<KitSpan>();
            Color colour = SatellitePlannerGlobe.ColourOf(satellite);
            if (track.Always) spans.Add(new KitSpan(0f, 1f, colour));
            else
            {
                double start = SatelliteSky.Clock(satellite), end = start + day, at = start;
                for (int guard = 0; guard < 256; guard++)
                {
                    SkyPass pass = track.PassOf(at);
                    if (pass.Rises >= end || pass.Sets <= at) break;
                    spans.Add(new KitSpan((float)((System.Math.Max(pass.Rises, start) - start) / day), (float)((System.Math.Min(pass.Sets, end) - start) / day), colour));
                    at = pass.Sets + 1.0;
                }
            }
            if (spans.Count == 0) continue;
            cover.Bars.Add((satellite, spans));
            cover.All.AddRange(spans.Select(static s => new KitSpan(s.From, s.To, KitColours.Good)));
        }
        cover.Covered = KitTimeStrip.Covered(cover.All);
        cover.Gap = KitTimeStrip.LongestGap(cover.All);
        return cover;
    }

    void DrawCover(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_CoverNote".Translate()) + 4f;
        float stripWidth = rect.width - LabelWidth - 24f;
        // The hours along the top: now, then every six hours.
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
            for (int h = 0; h < 24; h += DivisionHours)
                Widgets.Label(new Rect(rect.x + LabelWidth + stripWidth * h / 24f, y, 80f, 18f),
                    h == 0 ? "PhobosSatPlan_Now".Translate().Resolve() : "PhobosSatPlan_HoursOn".Translate(h.Named("HOURS")).Resolve());
        y += 18f;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        float height = places.Sum(static p => PlaceHeight(p));
        var view = new Rect(0f, 0f, list.width - 16f, height);
        Widgets.BeginScrollView(list, ref scroll, view);
        float at = 0f;
        foreach (PlaceCover place in places)
        {
            float h = PlaceHeight(place);
            if (at + h >= scroll.y && at <= scroll.y + list.height) DrawPlace(new Rect(0f, at, view.width, h), place, stripWidth);
            at += h;
        }
        Widgets.EndScrollView();
    }

    static float PlaceHeight(PlaceCover place) => RowHeight + 6f + System.Math.Max(1, place.Bars.Count) * (KitTimeStrip.Height + StripGap) + 10f;

    static void DrawPlace(Rect rect, PlaceCover place, float stripWidth)
    {
        string sum = place.Bars.Count == 0 ? "PhobosSatPlan_CoverNever".Translate().Resolve()
            : "PhobosSatPlan_CoverSum".Translate((place.Covered * 24f).ToString("0.#").Named("HOURS"), (place.Gap * 24f).ToString("0.#").Named("GAP")).Resolve();
        Widgets.Label(new Rect(rect.x, rect.y, LabelWidth - 6f, RowHeight), place.Label.Truncate(LabelWidth - 6f));
        KitTimeStrip.Draw(new Rect(rect.x + LabelWidth, rect.y + 4f, stripWidth, KitTimeStrip.Height), place.All, 0f, 24 / DivisionHours, markGaps: true);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, place.Gap > 0.5f ? KitColours.Caution : KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 8f, rect.y + RowHeight, LabelWidth - 14f, 40f), sum);
        float y = rect.y + RowHeight + 6f;
        foreach ((WorldObject_PhobosSatellite satellite, List<KitSpan> spans) in place.Bars)
        {
            var bar = new Rect(rect.x + LabelWidth, y, stripWidth, KitTimeStrip.Height);
            KitTimeStrip.Draw(bar, spans, -1f, 24 / DivisionHours);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
                Widgets.Label(new Rect(bar.xMax + 4f, y, 120f, KitTimeStrip.Height), satellite.Label);
            TooltipHandler.TipRegion(bar, satellite.Label);
            y += KitTimeStrip.Height + StripGap;
        }
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 4f, rect.width, 1f), new Color(1f, 1f, 1f, 0.08f));
    }

    // ===== The fleet (SPL10) =====

    void ReadFleet()
    {
        fleet.Clear();
        RadioRulesDef rules = RadioRulesDef.Current;
        long now = Find.TickManager.TicksAbs;
        Vector2 longLat = Find.AnyPlayerHomeMap is { } home ? Find.WorldGrid.LongLatOf(home.Tile) : Vector2.zero;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            var line = new FleetLine { Satellite = satellite, State = satellite.LifeText() };
            if (satellite.Dead)
            {
                line.Worn = "PhobosSatPlan_FleetDead".Translate().Resolve();
                line.WornInDays = -1.0;
            }
            else if (!RadioMod.Settings.satellitesAge)
            {
                line.Worn = "PhobosSatPlan_FleetNoAge".Translate().Resolve();
                line.WornInDays = double.PositiveInfinity;
            }
            else
            {
                double days = SatelliteLifeRule.DaysUntilWorn(satellite.Battery, rules.satelliteWornBattery, rules.satelliteBatteryWearPerDay);
                line.WornInDays = days;
                line.Worn = days <= 0.0 ? "PhobosSatPlan_FleetWornNow".Translate().Resolve()
                    : "PhobosSatPlan_FleetWornOn".Translate(GenDate.DateFullStringAt(now + (long)(days * GenDate.TicksPerDay), longLat).Named("DATE"),
                        ((float)days).ToString("0").Named("DAYS")).Resolve();
                if (satellite.Life == WorldObject_PhobosSatellite.SatelliteLife.Sound)
                    line.After = "PhobosSatPlan_FleetAfter".Translate(rules.satelliteDeathMeanDays.ToString("0").Named("DAYS")).Resolve();
            }
            fleet.Add(line);
        }
        fleet.Sort(static (a, b) => a.WornInDays.CompareTo(b.WornInDays));
        if (fleet.Count > 0 && Seen.Wants("radio.satellite-fleet"))
            Seen.Note("radio.satellite-fleet", null, fleet[0].Satellite.Label + ": " + fleet[0].Worn, null,
                new[] { new KeyValuePair<string, double>("satellites", fleet.Count), new KeyValuePair<string, double>("firstWornDays", double.IsInfinity(fleet[0].WornInDays) ? -1 : fleet[0].WornInDays) });
    }

    void DrawFleet(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_FleetNote".Translate()) + 6f;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        const float LineHeight = 3f * 20f + 8f;
        var view = new Rect(0f, 0f, list.width - 16f, fleet.Count * LineHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < fleet.Count; i++)
        {
            FleetLine line = fleet[i];
            var row = new Rect(0f, i * LineHeight, view.width, LineHeight - 4f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, line.WornInDays < 0.0 ? KitColours.Bad : line.WornInDays < 30.0 ? KitColours.Caution : SatellitePlannerGlobe.ColourOf(line.Satellite));
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, 200f, 20f), line.Satellite.Label + ", " + KindOf(line.Satellite));
            KitRows.ThinBar(new Rect(row.x + 220f, row.y + 9f, 160f, 6f), line.Satellite.Battery,
                line.Satellite.Battery < RadioRulesDef.Current.satelliteWornBattery ? KitColours.Caution : KitColours.Good);
            using (new TextBlock(KitColours.Quiet))
            {
                Widgets.Label(new Rect(row.x + 390f, row.y + 2f, row.width - 390f, 20f), line.State);
                Widgets.Label(new Rect(row.x + 8f, row.y + 22f, row.width - 8f, 20f), line.Worn);
                if (!line.After.NullOrEmpty()) Widgets.Label(new Rect(row.x + 8f, row.y + 42f, row.width - 8f, 20f), line.After);
            }
            Widgets.DrawHighlightIfMouseover(row);
            if (Widgets.ButtonInvisible(row)) KitGlobe.JumpTo(new GlobalTargetInfo(line.Satellite));
        }
        Widgets.EndScrollView();
    }
}

/// <summary>
/// The planner's globe on the world map (slice 15 of the 6 Dec 2026 round; SPL5): while the planner's globe view is open, each circling
/// satellite's track over the next two laps, over the turning ground, and every satellite's footprint now (where it stands at least the
/// rules' least elevation up), in its kind's colour; the homes and far ground stations marked. A click on a satellite itself selects it [A].
/// <para>Cost: nothing while the planner is closed or on another view. Open on the globe, each track's 240 points are worked out every 250
/// ticks and drawn as short lines each frame; a footprint is 72 short lines.</para>
/// </summary>
public static class SatellitePlannerGlobe
{
    /// <summary>What a satellite is for, by its colour on the planner.</summary>
    public enum Kind { Voice, Mail, Telescope, Geostationary }

    const int PointsPerLap = 120, Laps = 2, RefreshTicks = WorldObject_PhobosSatellite.LookTicks;
    const float TrackWidth = 0.5f, FootprintWidth = 0.35f;

    static readonly Dictionary<WorldObject_PhobosSatellite, Vector3[]> tracks = new();
    static int readTick = -99999;

    public static Kind KindOf(WorldObject_PhobosSatellite satellite) =>
        satellite.Geostationary ? Kind.Geostationary : satellite.Payload.telescope != null ? Kind.Telescope : satellite.Payload.CarriesMail ? Kind.Mail : Kind.Voice;

    /// <summary>A kind's colour [A]: the HF rose's own palette, so the radio's world-map pictures agree.</summary>
    public static Color ColourOf(Kind kind) => kind switch
    {
        Kind.Geostationary => HfRose.ColorOf(8),
        Kind.Telescope => HfRose.ColorOf(2),
        Kind.Mail => HfRose.ColorOf(6),
        _ => HfRose.ColorOf(4),
    };

    public static Color ColourOf(WorldObject_PhobosSatellite satellite) => satellite.Dead ? KitColours.Dim : ColourOf(KindOf(satellite));

    /// <summary>How far over the ground, from the point beneath it, it stands at least the least elevation up, in metres.</summary>
    public static double FootprintMetres(WorldObject_PhobosSatellite satellite)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        return SkyTrack.WidestAngle(rules.orbitPlanetRadiusMetres, satellite.HeightMetres, rules.orbitMinElevationDegrees * Mathf.Deg2Rad) * rules.orbitPlanetRadiusMetres;
    }

    /// <summary>Draws it, from the world map's update, while the planner is open on its globe view.</summary>
    public static void Draw()
    {
        if (Find.WindowStack.WindowOfType<Window_SatellitePlanner>() is not { ShowsGlobe: true }) return;
        float radius = Find.WorldGrid.Surface.Radius;
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= RefreshTicks || now < readTick) Read(radius);
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            Material material = KitGlobe.LineMaterial(ColourOf(satellite));
            if (tracks.TryGetValue(satellite, out Vector3[]? points))
                for (int i = 1; i < points.Length; i++) KitGlobe.Segment(points[i - 1], points[i], material, TrackWidth);
            float degrees = (float)(FootprintMetres(satellite) / rules.orbitPlanetRadiusMetres * Mathf.Rad2Deg);
            KitGlobe.Ring(satellite.Direction * radius, degrees, radius, material, FootprintWidth);
        }
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome) KitGlobe.Mark(Place(map.Parent, KitLabelShow.Always));
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) KitGlobe.Mark(Place(place, KitLabelShow.OnHover));
    }

    static KitGlobeMark Place(WorldObject place, KitLabelShow show) => new(("satellite-planner", place.ID), Find.WorldGrid.GetTileCenter(place.Tile), place.Tile)
    {
        Label = place.LabelCap,
        LabelShow = show,
        Colour = Color.white,
        Size = 12f,
        Real = new GlobalTargetInfo(place),
    };

    /// <summary>Each circling satellite's track from now over the next laps, a little above the ground.</summary>
    static void Read(float radius)
    {
        readTick = Find.TickManager.TicksGame;
        tracks.Clear();
        long now = Find.TickManager.TicksAbs;
        int lap = Satellites.LapTicks;
        float lifted = radius + KitGlobe.Lift;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (!satellite.Moves) continue;
            var points = new Vector3[PointsPerLap * Laps + 1];
            for (int i = 0; i < points.Length; i++) points[i] = satellite.DirectionAt(now + (long)i * lap / PointsPerLap) * lifted;
            tracks[satellite] = points;
        }
        if (Seen.Wants("radio.satellite-planner-globe", null, "tracks")) Seen.Note("radio.satellite-planner-globe", null, tracks.Count + " tracks", "tracks");
    }
}

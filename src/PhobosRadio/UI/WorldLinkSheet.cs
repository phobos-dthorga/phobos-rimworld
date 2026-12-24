using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.UI;

/// <summary>
/// The side view of one hop between world tiles (Radio 0.48.0; the owner's pick of 27 Nov 2026, "Path profile"; the radio visuals record's
/// RV4, between tiles): the first end on the left and the second on the right, each aerial on its tile's high ground; between them the
/// ground of each tile on the way, raised by the planet's bulge so the line between the aerials is drawn straight; the ground that decides
/// in orange. The line is coloured by how good the link is. Presentation only, from the hop's <see cref="WorldLinkPath"/>; it costs
/// nothing while the window is shut. A hop with an end in space is <see cref="SkySideProfile"/>'s to draw (Radio 0.151.1).
/// </summary>
public static class WorldPathProfile
{
    public const float Height = 150f;
    private const float LeftMargin = 52f;
    private const float RightMargin = 14f;
    private const float TopMargin = 12f;
    private const float BottomMargin = 24f;
    /// <summary>The one line of labels the bottom margin was sized for; a second line takes its height from the plot.</summary>
    private const float LabelLine = 18f;
    private const float MinScaleMetres = 40f;

    private static readonly Color Background = new(0.05f, 0.06f, 0.08f);
    private static readonly Color Grid = new(0.18f, 0.22f, 0.27f);
    private static readonly Color Planet = new(0.16f, 0.19f, 0.14f);
    private static readonly Color Hills = new(0.34f, 0.36f, 0.33f);
    private static readonly Color Muted = new(0.58f, 0.63f, 0.70f);
    private static readonly Color Aerial = Color.white;

    public static void Draw(Rect rect, WorldLinkPath path, DisplayMode depth)
    {
        Widgets.DrawBoxSolid(rect, Background);
        // Radio 0.476.1: the two ends and the distance under the picture take a second line when they would run into each other.
        string fromLabel = WorldLinkText.EndLabel(path.A.Label, path.HeightAMetres), apart = WorldLinkText.Apart(path);
        string toLabel = WorldLinkText.EndLabel(path.B.Label, path.HeightBMetres);
        float plotWidth = rect.width - LeftMargin - RightMargin;
        float labelHeight = KitText.SpreadHeight(plotWidth, fromLabel, apart, toLabel);
        float bottom = BottomMargin - LabelLine + labelHeight;
        var plot = new Rect(rect.x + LeftMargin, rect.y + TopMargin, plotWidth, rect.height - TopMargin - bottom);
        int between = path.Ground.Count;
        // Where each tile on the way stands, and how high its ground is drawn: the planet's bulge there, then its hills.
        float highest = Mathf.Max((float)path.HeightAMetres, (float)path.HeightBMetres);
        for (int i = 0; i < between; i++) highest = Mathf.Max(highest, (float)(Bulge(path, i) + path.Ground[i]));
        // Radio 0.187.0: past the horizon by the air, the two beams meet high over the middle of the way.
        ScatterGeometry? round = path.Link?.Scatter?.Geometry;
        double roundAt = round is { } met && path.Metres > 0 ? met.FromAMetres / path.Metres : 0.0;
        double roundUp = round is { } over ? path.HeightAMetres + (path.HeightBMetres - path.HeightAMetres) * roundAt + over.OverLineMetres : 0.0;
        highest = Mathf.Max(highest, (float)roundUp);
        float topMetres = Mathf.Max(MinScaleMetres, highest * 1.15f);
        float Y(double metres) => plot.yMax - Mathf.Clamp01((float)metres / topMetres) * plot.height;
        float X(double fraction) => plot.x + (float)fraction * plot.width;
        float slot = plot.width / (between + 1);

        Text.Font = GameFont.Tiny;
        Text.Anchor = TextAnchor.MiddleRight;
        foreach (float metres in new[] { 0f, Mathf.Round(topMetres / 2f), Mathf.Floor(topMetres) })
        {
            float y = Y(metres);
            Widgets.DrawLine(new Vector2(plot.x, y), new Vector2(plot.xMax, y), Grid, 1f);
            GUI.color = Muted;
            Widgets.Label(new Rect(rect.x, y - 9f, LeftMargin - 6f, 18f), "PhobosRadio_ProfileMetres".Translate(metres.ToString("0").Named("METRES")));
        }
        GUI.color = Color.white;

        for (int i = 0; i < between; i++)
        {
            float centre = X((i + 1) / (double)(between + 1));
            float left = Mathf.Max(plot.x, centre - slot / 2f);
            float width = Mathf.Max(1f, Mathf.Min(slot, plot.xMax - left) - (slot > 3f ? 1f : 0f));
            double bulge = Bulge(path, i);
            float bulgeTop = Y(bulge);
            if (bulge > 0) Widgets.DrawBoxSolid(new Rect(left, bulgeTop, width, plot.yMax - bulgeTop), Planet);
            if (path.Ground[i] <= 0) continue;
            float hillTop = Y(bulge + path.Ground[i]);
            Widgets.DrawBoxSolid(new Rect(left, hillTop, width, bulgeTop - hillTop),
                i == path.EdgeIndex && path.TerrainLossDb > 0 ? RadioPathView.CrossingColor(CrossingKind.Built) : Hills);
        }
        Widgets.DrawBoxSolid(new Rect(plot.x, plot.yMax, plot.width, 3f), Planet);

        // The two ends on their own high ground, then the line between the aerials.
        Vector2 topA = End(X(0), plot, Y, path.A.Airborne ? 0 : path.A.SiteMetres, path.HeightAMetres, slot, path.A.Airborne);
        Vector2 topB = End(X(1), plot, Y, path.B.Airborne ? 0 : path.B.SiteMetres, path.HeightBMetres, slot, path.B.Airborne);
        if (round is { } crossing)
        {
            var top = new Vector2(X(roundAt), Y(roundUp));
            Widgets.DrawLine(topA, top, RadioPathView.OutcomeColor(path.Outcome), 2f);
            Widgets.DrawLine(top, topB, RadioPathView.OutcomeColor(path.Outcome), 2f);
            string high = "PhobosRadioMw_ProfileScatter".Translate(crossing.HeightMetres.ToString("0").Named("METRES"));
            float wide = Text.CalcSize(high).x + 6f;
            var label = new Rect(Mathf.Clamp(top.x - wide / 2f, plot.x, plot.xMax - wide), Mathf.Min(top.y + 6f, plot.yMax - 18f), wide, 16f);
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.DrawBoxSolid(label, new Color(0f, 0f, 0f, 0.6f));
            GUI.color = Muted;
            Widgets.Label(label, high);
            GUI.color = Color.white;
        }
        else Widgets.DrawLine(topA, topB, RadioPathView.OutcomeColor(path.Outcome), 2f);

        if (depth == DisplayMode.Engineer && path.EdgeIndex >= 0 && path.TerrainLossDb > 0)
        {
            string cost = "PhobosRadioWorld_ProfileEdge".Translate(path.TerrainLossDb.ToString("0").Named("LOSS"));
            float width = Text.CalcSize(cost).x + 6f;
            float centre = X((path.EdgeIndex + 1) / (double)(between + 1));
            float left = Mathf.Clamp(centre - width / 2f, plot.x, plot.xMax - width);
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.DrawBoxSolid(new Rect(left, plot.y + 2f, width, 16f), new Color(0f, 0f, 0f, 0.6f));
            GUI.color = RadioPathView.CrossingColor(CrossingKind.Built);
            Widgets.Label(new Rect(left, plot.y + 2f, width, 16f), cost);
            GUI.color = Color.white;
        }

        KitText.Spread(new Rect(plot.x, rect.yMax - labelHeight - 2f, plot.width, labelHeight), fromLabel, apart, toLabel, Muted);
        GUI.color = Color.white;
        Text.Anchor = TextAnchor.UpperLeft;
        Text.Font = GameFont.Small;
    }

    /// <summary>The planet's bulge under tile i of the way, the tiles taken as evenly spaced, as a contact takes them.</summary>
    static double Bulge(WorldLinkPath path, int i)
    {
        double fromA = path.Metres * (i + 1) / (path.Ground.Count + 1);
        return TerrainRule.BulgeMetres(fromA, path.Metres - fromA);
    }

    /// <summary>An end: its tile's high ground, and its aerial on top, drawn at least a few pixels tall so it is seen. Returns the aerial's tip.</summary>
    static Vector2 End(float x, Rect plot, Func<double, float> y, double siteMetres, double tipMetres, float slot, bool airborne)
    {
        float half = Mathf.Clamp(slot / 2f, 2f, 10f);
        float left = Mathf.Clamp(x - half, plot.x, plot.xMax - half * 2f);
        float siteTop = y(siteMetres);
        if (siteMetres > 0) Widgets.DrawBoxSolid(new Rect(left, siteTop, half * 2f, plot.yMax - siteTop), Hills);
        float tip = Mathf.Min(y(tipMetres), siteTop - 6f);
        float at = Mathf.Clamp(x, plot.x + 1f, plot.xMax - 1f);
        // An end in the air floats: its marker alone, no mast down to the ground.
        if (!airborne) Widgets.DrawLine(new Vector2(at, siteTop), new Vector2(at, tip), Aerial, 2f);
        Widgets.DrawBoxSolid(new Rect(at - 3f, tip - 3f, 6f, 6f), Aerial);
        return new Vector2(at, tip);
    }
}

/// <summary>Turns a hop between tiles into words at the chosen depth (Radio 0.48.0). Presentation only; nothing here decides.</summary>
public static class WorldLinkText
{
    public static string Km(double metres) => (metres / 1000.0).ToString(metres < 9500 ? "0.#" : "0");

    /// <summary>Whether the hop has ground worth naming: something stands high enough to cost signal on its band.</summary>
    public static bool HasGround(WorldLinkPath path) => path.EdgeIndex >= 0 && path.Blocking.Any && (path.TerrainLossDb > 0 || path.OverHorizon && path.Blocking.OverLineMetres > 0);

    static NamedArgument Ground(WorldLinkPath path) => WorldTerrain.GroundLabel(path.Blocking.Tile).Named("GROUND");
    static NamedArgument Away(WorldLinkPath path) => WorldDistance.Text(path.RealKm(path.EdgeFromAMetres)).Named("AWAY");

    /// <summary>How far apart the two ends are: the real distance, with the radio's own beside it where the world is squeezed for it (Radio
    /// 0.136.2; the owner's card of 2 Dec 2026).</summary>
    public static string Apart(WorldLinkPath path) => path.Squeezed
        ? "PhobosRadioWorld_ProfileDistanceBoth".Translate(WorldDistance.Text(path.RealKm(path.Metres)).Named("KM"), Km(path.Metres).Named("RADIOKM")).Resolve()
        : "PhobosRadioWorld_ProfileDistance".Translate(Km(path.ShownMetres).Named("KM")).Resolve();

    /// <summary>An end on the ground, under a side view: its name and how high its aerial stands.</summary>
    public static string EndLabel(string name, double heightMetres) =>
        "PhobosRadioWorld_ProfileEnd".Translate(name.Named("NAME"), heightMetres.ToString("0").Named("HEIGHT")).Resolve();

    /// <summary>How high something in space is, beside it in the side view.</summary>
    public static string HighUp(double heightMetres) => "PhobosRadioWorld_SkyHeight".Translate((heightMetres / 1000.0).ToString("N0").Named("KM")).Resolve();

    /// <summary>How high the end in space stands above the other's horizon, in degrees.</summary>
    public static double Degrees(SkySideView sky) => sky.ElevationRadians * 180.0 / Math.PI;
    static NamedArgument From(WorldLinkPath path) => path.A.Label.Named("FROM");

    /// <summary>Why a hop is not in touch, in plain words; or, in touch, what the ground costs it, if anything. Null with nothing to say.</summary>
    public static string? Reason(WorldLinkPath path, RadioRulesDef rules)
    {
        if (path.Sky is { } sky && double.IsInfinity(path.Metres)) return OutOfSight(path, sky, rules);
        if (path.Link == null) return "PhobosRadioWorld_ReasonBands".Translate();
        if (path.Link.Scatter != null) return (path.Link.MarginDb >= 0 ? "PhobosRadioMw_ScatterWay" : "PhobosRadioMw_ScatterWeak").Translate().Resolve();
        // Radio 0.151.0: a microwave link carries data with any signal to spare at all, and rain may be what is in its way.
        if (path.Link.Band.Microwave && !path.OverHorizon)
        {
            double fade = BackboneWeather.FadeDb(path.Link.Band, path.A.Tile, path.B.Tile, path.Metres, rules);
            if (path.Link.MarginDb < 0 && path.Link.MarginDb + fade >= 0) return BackboneText.Reason(BackboneState.Rain, "");
            if (path.Link.MarginDb >= 0 && fade >= 1) return "PhobosRadioMw_RainCosts".Translate().Resolve();
            if (path.Link.MarginDb >= 0 && path.TerrainLossDb < 1) return null;
            if (path.Link.MarginDb >= 0) return "PhobosRadioWorld_GroundCosts".Translate(Ground(path), Away(path), From(path)).Resolve();
        }
        if (path.Link.InTouch)
            return path.TerrainLossDb >= 1 ? "PhobosRadioWorld_GroundCosts".Translate(Ground(path), Away(path), From(path)).Resolve() : null;
        if (path.OverHorizon)
        {
            string horizon = "PhobosRadioWorld_ReasonHorizon".Translate(Apart(path).Named("APART"), Km(path.HorizonMetres).Named("HORIZON")).Resolve();
            return HasGround(path) ? horizon + " " + "PhobosRadioWorld_ReasonHorizonGround".Translate(Ground(path), Away(path), From(path)).Resolve() : horizon;
        }
        if (path.GroundLosesIt(rules)) return "PhobosRadioWorld_ReasonGround".Translate(Ground(path), Away(path), From(path)).Resolve();
        string weak = "PhobosRadioWorld_ReasonWeak".Translate(WorldDistance.Text(path.RealKm(path.Metres)).Named("KM")).Resolve();
        // Radio 0.155.0: up there, an antenna that looks along the ground may be what is in its way.
        if (path.Link.OverheadLossDb >= 3)
            weak += " " + "PhobosRadioSky_ReasonOverhead".Translate().Resolve();
        return path.TerrainLossDb >= 1 ? weak + " " + "PhobosRadioWorld_GroundCosts".Translate(Ground(path), Away(path), From(path)).Resolve() : weak;
    }

    /// <summary>Why no line stands to or between things in space (Radio 0.151.1): the planet is in the way, or the satellite is too low in that sky.</summary>
    static string OutOfSight(WorldLinkPath path, SkySideView sky, RadioRulesDef rules)
    {
        if (sky.BothUp) return "PhobosRadioWorld_ReasonPlanet".Translate(path.A.Label.Named("FROM"), path.B.Label.Named("TO")).Resolve();
        NamedArgument satellite = (sky.AUp ? path.A : path.B).Label.Named("SATELLITE"), place = (sky.AUp ? path.B : path.A).Label.Named("PLACE");
        double degrees = Degrees(sky);
        return degrees < 0 ? "PhobosRadioWorld_ReasonSet".Translate(satellite, place).Resolve()
            : "PhobosRadioWorld_ReasonLow".Translate(satellite, place, degrees.ToString("0").Named("DEGREES"),
                rules.orbitMinElevationDegrees.ToString("0").Named("NEED")).Resolve();
    }

    /// <summary>The same two terms on a hop to or between things in space.</summary>
    public static string? SkyTermName(string key) =>
        key == LinkDirection.KeyObstruction ? "PhobosRadioWorld_TermSkyClear".Translate().Resolve()
        : key == LinkDirection.KeyPath ? "PhobosRadioWorld_TermSkyPath".Translate().Resolve()
        : key == LinkDirection.KeyTransmitAntenna ? "PhobosRadioSky_TermTransmitAntenna".Translate().Resolve()
        : key == LinkDirection.KeyReceiveAntenna ? "PhobosRadioSky_TermReceiveAntenna".Translate().Resolve()
        : null;

    /// <summary>The two terms that mean something else between tiles, renamed (the ground, and the distance's own law); null for the rest.</summary>
    public static string? TermName(string key, BandDef band) =>
        key == LinkDirection.KeyObstruction ? (band.Microwave ? "PhobosRadioMw_TermGround".Translate() : "PhobosRadioWorld_TermGround".Translate()).Resolve()
        : key == LinkDirection.KeyPath ? "PhobosRadioWorld_TermPath".Translate().Resolve()
        : null;

    /// <summary>What the ground costs a hop, for the Operator depth, or null where nothing stands near the line.</summary>
    public static string? GroundLine(WorldLinkPath path)
    {
        if (path.EdgeIndex < 0 || path.TerrainLossDb <= 0) return null;
        return path.Blocking.OverLineMetres > 0
            ? "PhobosRadioWorld_OperatorGroundOver".Translate(Ground(path), Away(path), From(path),
                path.Blocking.OverLineMetres.ToString("0").Named("OVER"), path.TerrainLossDb.ToString("0.0").Named("LOSS")).Resolve()
            : "PhobosRadioWorld_OperatorGroundNear".Translate(Ground(path), Away(path), From(path),
                (-path.Blocking.OverLineMetres).ToString("0").Named("UNDER"), path.TerrainLossDb.ToString("0.0").Named("LOSS")).Resolve();
    }
}

/// <summary>
/// One hop between world tiles in the map link window's look (Radio 0.99.0; the owner's card of 30 Nov 2026, "Yes, same look"): the
/// verdict, the reason or what the ground costs as a note, tiles with what is to spare, how far above the noise, the distance and the
/// radio horizon, the antennas, and in Engineer both directions' tables with the ground and distance named as they mean between tiles.
/// Plain shows no decibel. Presentation only, built from <see cref="LinkSheetView"/>'s pieces.
/// </summary>
public static class WorldLinkView
{
    public static float Draw(WorldLinkPath path, DisplayMode depth, float width, float y)
    {
        LinkEvaluation? link = path.Link;
        y = LinkSheetView.Verdict(path.Outcome, link == null ? "" : LinkSheetView.BandText(link, depth), width, y);
        // The reason a hop fails, or in Plain what the ground costs it; Operator and Engineer give the ground in figures instead.
        bool inTouch = link?.InTouch == true;
        if ((!inTouch || depth == DisplayMode.Plain) && WorldLinkText.Reason(path, RadioRulesDef.Current) is { } reason)
            y = LinkSheetView.Note(reason, inTouch ? PhobosWidgets.Caution : PhobosWidgets.Bad, width, y);
        // Test row 884: out of touch, the sheet gives its reason.
        if (!inTouch && Seen.On)
        {
            string? why = WorldLinkText.Reason(path, RadioRulesDef.Current);
            if (Seen.WantsResult("radio.world-sheet-reason", why != null, null, depth.ToString())) Seen.Result("radio.world-sheet-reason", why != null, null, why, depth.ToString());
        }
        // Beside the horizon it is weighed against, so on the same scale, and named as the radio's where the world is squeezed for it.
        var distance = path.Squeezed
            ? new SheetTile("PhobosRadioWorld_TileRadioDistance".Translate(), LinkSheetView.Distance(path.Metres), Color.white, "PhobosRadioWorld_TileRadioDistanceTip".Translate())
            : new SheetTile("PhobosRadio_SheetTileDistance".Translate(), LinkSheetView.Distance(path.ShownMetres), Color.white);
        // Radio 0.151.1: to space it is how high the satellite stands that counts, and between satellites how near the ground the line comes.
        var horizon = path.Sky is { } sky ? SkyTile(sky) : new SheetTile("PhobosRadioWorld_TileHorizon".Translate(), LinkSheetView.Distance(path.HorizonMetres),
            path.OverHorizon ? PhobosWidgets.Caution : Color.white, "PhobosRadioWorld_TileHorizonTip".Translate());
        if (depth == DisplayMode.Plain || link == null)
        {
            y = LinkSheetView.Tiles(new[] { distance, horizon }, width, y);
            // Radio 0.142.0 (DL1): the link as data, in Plain too.
            if (link != null) y = LinkSheetView.Tiles(LinkSheetView.DataTiles(link, path.A.Label, path.B.Label, depth), width, y);
        }
        else
        {
            y = LinkSheetView.Tiles(new[] { LinkSheetView.Spare(link), LinkSheetView.AboveNoise(link), distance, horizon }, width, y);
            y = LinkSheetView.Tiles(LinkSheetView.DataTiles(link, path.A.Label, path.B.Label, depth), width, y);
            if (WorldLinkText.GroundLine(path) is { } ground) y = LinkSheetView.Note(ground, PhobosWidgets.Caution, width, y);
            y = LinkSheetView.Antennas(link.A.AntennaLabel, link.B.AntennaLabel, width, y);
            if (depth == DisplayMode.Engineer)
                y = LinkSheetView.Tables(link, "PhobosRadioWorld_Direction".Translate(path.A.Label.Named("FROM"), path.B.Label.Named("TO")).Resolve(),
                    "PhobosRadioWorld_Direction".Translate(path.B.Label.Named("FROM"), path.A.Label.Named("TO")).Resolve(),
                    key => path.Sky != null ? WorldLinkText.SkyTermName(key) : WorldLinkText.TermName(key, link.Band), width, y);
        }
        if (Seen.Wants("radio.world-sheet-look", null, depth.ToString()))
            Seen.Note("radio.world-sheet-look", null, path.A.Label + " to " + path.B.Label, depth.ToString());
        return y;
    }

    static SheetTile SkyTile(SkySideView sky)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (sky.BothUp)
            return new SheetTile("PhobosRadioWorld_TileClear".Translate(), LinkSheetView.Distance(Math.Max(0.0, sky.LowestMetres)),
                sky.LowestMetres < rules.crosslinkGrazingMetres ? PhobosWidgets.Caution : Color.white,
                "PhobosRadioWorld_TileClearTip".Translate((rules.crosslinkGrazingMetres / 1000f).ToString("0").Named("NEED")));
        double degrees = WorldLinkText.Degrees(sky);
        return new SheetTile("PhobosRadioWorld_TileInTheSky".Translate(), "PhobosRadioWorld_Degrees".Translate(degrees.ToString("0").Named("DEGREES")),
            degrees < rules.orbitMinElevationDegrees ? PhobosWidgets.Caution : Color.white,
            "PhobosRadioWorld_TileInTheSkyTip".Translate(rules.orbitMinElevationDegrees.ToString("0").Named("NEED")));
    }
}

/// <summary>
/// The link sheet for a call between world tiles (Radio 0.48.0): each hop of the way home, with its side view, its words at the player's
/// display mode (one level deeper on request, as the map's sheet), and a button that shows the ground in the way on the globe. It reads
/// what its opener hands it each frame, so it follows the caravan. Presentation only.
/// </summary>
public class Dialog_WorldLink : KitPanel
{
    const float HopGap = 14f;

    readonly string title;
    readonly Func<IReadOnlyList<WorldLinkPath>> hops;
    DisplayMode depth;
    Vector2 scroll;
    float viewHeight = 500f;

    public Dialog_WorldLink(string title, Func<IReadOnlyList<WorldLinkPath>> hops)
    {
        this.title = title;
        this.hops = hops;
        depth = RadioMod.Settings.displayMode;
    }

    protected override Vector2 WantedSize => new(700f, 640f);

    protected override string Title => title;

    protected override void DrawBody(Rect inRect, Rect whole) => Contents(inRect);

    void Contents(Rect inRect)
    {
        IReadOnlyList<WorldLinkPath> current = hops();
        var body = new Rect(0f, inRect.y, inRect.width, inRect.height - 40f);
        var view = new Rect(0f, 0f, body.width - 20f, viewHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = 0f;
        if (current.Count == 0)
        {
            Widgets.Label(new Rect(0f, y, view.width, 40f), "PhobosRadioWorld_NoPath".Translate());
            y += 40f;
        }
        y = RoundTrip(current, view.width, y);
        for (int i = 0; i < current.Count; i++)
        {
            WorldLinkPath hop = current[i];
            // Radio 0.99.0: a heading bar with the hop's signal bars, its side view, then the sheet in the map window's look.
            string heading = "PhobosRadioWorld_HopTitle".Translate(hop.A.Label.Named("FROM"), hop.B.Label.Named("TO"));
            y = KitRows.SectionBar(y, view.width, RadioTextures.SignalFor(hop.Outcome), heading,
                current.Count > 1 ? "PhobosRadioWorld_HopCount".Translate((i + 1).Named("HOP"), current.Count.Named("HOPS")).Resolve() : null);
            // Radio 0.107.4: a hop from one satellite to another (a crosslink) says so, with its own picture.
            if (hop.A.Owner is ISpaceNode && hop.B.Owner is ISpaceNode)
            {
                GUI.DrawTexture(new Rect(0f, y + 1f, 24f, 24f), SatelliteTextures.Crosslink);
                Widgets.Label(new Rect(30f, y + 3f, view.width - 30f, 24f),
                    "PhobosRadioWorld_CrosslinkHop".Translate((hop.Metres / 1000.0).ToString("0").Named("KM")));
                y += 30f;
            }
            float tall = hop.Sky != null ? SkySideProfile.Height : WorldPathProfile.Height;
            var picture = new Rect(0f, y, view.width, tall);
            if (hop.Sky is { } sky) SkySideProfile.Draw(picture, hop, sky);
            else WorldPathProfile.Draw(picture, hop, depth);
            y += tall + 8f;
            y = WorldLinkView.Draw(hop, depth, view.width, y);
            if (WorldLinkText.HasGround(hop))
            {
                var show = new Rect(0f, y, 220f, 28f);
                if (Widgets.ButtonText(show, "PhobosRadioWorld_ShowGround".Translate())) CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(hop.Blocking.Tile));
                TooltipHandler.TipRegion(show, "PhobosRadioWorld_ShowGroundTip".Translate());
                y += 32f;
            }
            y += HopGap;
        }
        Widgets.EndScrollView();
        viewHeight = y;
        Text.Font = GameFont.Small;
        Text.Anchor = TextAnchor.UpperLeft;
        GUI.color = Color.white;

        // Radio 0.99.0: the depth, one toggle each, as the map's link window has them.
        float buttonsY = inRect.yMax - 32f;
        DepthToggles.Draw(0f, buttonsY + 4f, 24f, ref depth);
        if (Widgets.ButtonText(new Rect(inRect.width - 120f, buttonsY, 120f, 32f), "CloseButton".Translate())) Close();
    }

    /// <summary>
    /// The whole way's round trip (Radio 0.461.0; docs/development/signal-delay.md, LT2), naming the hop that adds most where there is more than one: always
    /// in Operator and Engineer, in Plain only once people would notice it. Nothing where a hop has no line. Worked out here, while the window is open.
    /// </summary>
    float RoundTrip(IReadOnlyList<WorldLinkPath> current, float width, float y)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        if (RoundTrips.Of(current, rules) is not { } delay) return y;
        bool felt = RoundTrips.Felt(delay, rules);
        if (depth == DisplayMode.Plain && !felt) return y;
        NamedArgument time = LinkSheetView.Delay(delay.RoundTripSeconds).Named("TIME");
        WorldLinkPath most = current[delay.LargestHop];
        string text = current.Count > 1
            ? "PhobosRadioWorld_RoundTripMost".Translate(time, most.A.Label.Named("FROM"), most.B.Label.Named("TO")).Resolve()
            : "PhobosRadioWorld_RoundTrip".Translate(time).Resolve();
        string variant = felt ? "felt" : "short";
        if (Seen.Wants("radio.round-trip", null, variant))
            Seen.Note("radio.round-trip", null, most.A.Label + " to " + most.B.Label, variant,
                new[] { new KeyValuePair<string, double>("seconds", delay.RoundTripSeconds), new KeyValuePair<string, double>("hops", current.Count) });
        return LinkSheetView.Note(text, felt ? PhobosWidgets.Caution : ColoredText.SubtleGrayColor, width, y);
    }

}

/// <summary>
/// The Radio button of a caravan on the world map (Radio 0.48.0): the signal bars a hand-held has on a map, by how well the caravan
/// reaches home, opening the link sheet between tiles. A tie-in that knows the caravan's chain home hands it over; nothing here decides.
/// </summary>
public static class WorldLinkGizmo
{
    public static Gizmo Make(string place, LinkOutcome? outcome, string? line, Func<IReadOnlyList<WorldLinkPath>> hops)
    {
        return new Command_Action
        {
            defaultLabel = "PhobosRadio_GizmoLabel".Translate(LinkText.OutcomeLabel(outcome ?? LinkOutcome.NoContact).ToString().Named("OUTCOME")),
            defaultDesc = "PhobosRadioWorld_GizmoDesc".Translate((line ?? "").Named("LINE")).Resolve().Trim(),
            icon = RadioTextures.SignalFor(outcome),
            action = () =>
            {
                Find.WindowStack.Add(new Dialog_WorldLink("PhobosRadioWorld_SheetTitle".Translate(place.Named("PLACE")), hops));
                Seen.Note("radio.world-link-sheet", null, place);
            },
        };
    }
}

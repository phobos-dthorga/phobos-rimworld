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

    static readonly string[] ViewKeys = { "globe", "cover", "needs", "trial", "plans", "fleet" };
    /// <summary>How far one press moves a geostationary slot, in degrees [authored].</summary>
    const float SlotStep = 5f;
    /// <summary>A pale white for the trial satellite, on the strips and the globe.</summary>
    internal static readonly Color TrialColour = new(1f, 1f, 1f, 0.55f);
    KitView[]? views;
    Vector2 scroll;
    int readTick = -99999;
    string readView = "";
    readonly List<PlaceCover> places = new();
    readonly List<FleetLine> fleet = new();
    readonly List<NeedLine> needs = new();
    int trialRead = -1;

    /// <summary>The place launch windows are sought for (SPL9), and what was found.</summary>
    PlanetTile windowPlace = PlanetTile.Invalid;
    string windowPlaceLabel = "";
    List<LaunchWindows.Window> windows = new();
    int windowsFor = -1;

    /// <summary>The satellite being tried (SPL8), while the planner is open; null until one is started.</summary>
    public TrialSatellite? Trial { get; private set; }

    sealed class NeedLine
    {
        public string Label = "";
        public PlanetTile Tile;
        public PlannedPlace? Planned;
        public bool WantsVoice = true, WantsData = true;
        public float Voice, VoiceGap, Data, DataGap, VoiceTrial = -1f, DataTrial = -1f;
    }

    sealed class PlaceCover
    {
        public string Label = "";
        public readonly List<KitSpan> All = new();
        public readonly List<(WorldObject_PhobosSatellite Satellite, List<KitSpan> Spans)> Bars = new();
        public float Covered, Gap;
        /// <summary>The trial satellite's bar (SPL8), and the sum with it; null with none.</summary>
        public List<KitSpan>? Trial;
        public float CoveredWithTrial, GapWithTrial;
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
    public bool ShowsGlobe => KitViews.Chosen(ViewStrip, Views) is "globe" or "trial";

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
        if (view != readView || now - readTick >= ReadEvery || now < readTick || (Trial != null && Trial.Version != trialRead)) Read(view);
        var rest = new Rect(body.x, body.y + KitViews.Height + 8f, body.width, body.height - KitViews.Height - 8f - CloseButSize.y - 8f);
        if (!Satellites.InOrbit().Any())
        {
            KitText.Empty(rest, "PhobosSatPlan_None".Translate());
            return;
        }
        switch (view)
        {
            case "cover": DrawCover(rest); break;
            case "needs": DrawNeeds(rest); break;
            case "trial": DrawTrial(rest); break;
            case "plans": DrawPlans(rest); break;
            case "fleet": DrawFleet(rest); break;
            default: DrawGlobe(rest); break;
        }
    }

    void Read(string view)
    {
        readTick = Find.TickManager.TicksGame;
        readView = view;
        trialRead = Trial?.Version ?? -1;
        if (view == "cover") ReadCover();
        else if (view == "fleet") ReadFleet();
        else if (view is "needs" or "trial") ReadNeeds();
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
            if (map.IsPlayerHome && WorldPlaces.OnSurface(map.Tile)) places.Add(CoverOver(map.Parent.LabelCap, map.Tile, Trial));
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) places.Add(CoverOver(place.LabelCap, place.Tile, Trial));
        // Radio 0.239.0 (SPL6): the places the player plans for.
        if (WorldComponent_PhobosSatellitePlans.Current is { } plans)
            foreach (PlannedPlace planned in plans.Places) places.Add(CoverOver(planned.label, planned.tile, Trial));
        if (places.Count > 0 && Seen.Wants("radio.satellite-cover"))
            Seen.Note("radio.satellite-cover", null, places[0].Label + ": " + places[0].Covered.ToStringPercent() + " covered", null,
                new[] { new KeyValuePair<string, double>("places", places.Count), new KeyValuePair<string, double>("covered", places[0].Covered) });
    }

    /// <summary>Over the next day from now: each satellite's passes over the tile as spans, from its kept day of passes; with a trial satellite,
    /// its bar too and the sum with it.</summary>
    static PlaceCover CoverOver(string label, PlanetTile tile, TrialSatellite? trial)
    {
        var cover = new PlaceCover { Label = label };
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || SatelliteSky.Track(satellite, tile) is not { } track) continue;
            List<KitSpan> spans = SpansOver(track, SatelliteSky.Clock(satellite), double.NegativeInfinity, SatellitePlannerGlobe.ColourOf(satellite));
            if (spans.Count == 0) continue;
            cover.Bars.Add((satellite, spans));
            cover.All.AddRange(spans.Select(static s => new KitSpan(s.From, s.To, KitColours.Good)));
        }
        cover.Covered = KitTimeStrip.Covered(cover.All);
        cover.Gap = KitTimeStrip.LongestGap(cover.All);
        if (trial?.Track(tile) is { } ghost)
        {
            cover.Trial = SpansOver(ghost, trial.Clock(Find.TickManager.TicksAbs), 0.0, TrialColour);
            var with = new List<KitSpan>(cover.All);
            with.AddRange(cover.Trial);
            cover.CoveredWithTrial = KitTimeStrip.Covered(with);
            cover.GapWithTrial = KitTimeStrip.LongestGap(with);
        }
        return cover;
    }

    /// <summary>
    /// A track's passes over the next day as spans of it, starting at its clock now (<paramref name="start"/>) and never before its clock reads
    /// <paramref name="earliest"/> (a trial satellite's launch).
    /// </summary>
    internal static List<KitSpan> SpansOver(SkyTrack track, double start, double earliest, Color colour)
    {
        var spans = new List<KitSpan>();
        double day = GenDate.TicksPerDay, end = start + day, from = System.Math.Max(start, earliest);
        if (from >= end) return spans;
        if (track.Always)
        {
            spans.Add(new KitSpan((float)((from - start) / day), 1f, colour));
            return spans;
        }
        double at = from;
        for (int guard = 0; guard < 256; guard++)
        {
            SkyPass pass = track.PassOf(at);
            if (pass.Rises >= end || pass.Sets <= at) break;
            spans.Add(new KitSpan((float)((System.Math.Max(pass.Rises, from) - start) / day), (float)((System.Math.Min(pass.Sets, end) - start) / day), colour));
            at = pass.Sets + 1.0;
        }
        return spans;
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

    static float PlaceHeight(PlaceCover place) => RowHeight + 6f + System.Math.Max(1, place.Bars.Count + (place.Trial != null ? 1 : 0)) * (KitTimeStrip.Height + StripGap) + 24f;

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
        // Radio 0.239.0 (SPL8): the trial satellite's bar, and what it adds.
        if (place.Trial != null)
        {
            var bar = new Rect(rect.x + LabelWidth, y, stripWidth, KitTimeStrip.Height);
            KitTimeStrip.Draw(bar, place.Trial, -1f, 24 / DivisionHours);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Color.white))
                Widgets.Label(new Rect(bar.xMax + 4f, y, 120f, KitTimeStrip.Height), "PhobosSatPlan_TrialShort".Translate());
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
                Widgets.Label(new Rect(rect.x + LabelWidth, y + KitTimeStrip.Height + 2f, stripWidth, 18f), "PhobosSatPlan_CoverWithTrial".Translate(
                    (place.CoveredWithTrial * 24f).ToString("0.#").Named("HOURS"), (place.GapWithTrial * 24f).ToString("0.#").Named("GAP")).Resolve());
        }
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 4f, rect.width, 1f), new Color(1f, 1f, 1f, 0.08f));
    }

    // ===== Needs (SPL6) =====

    void ReadNeeds()
    {
        needs.Clear();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
            if (settlement.Faction == Faction.OfPlayer && WorldPlaces.OnSurface(settlement.Tile)) needs.Add(NeedOver(settlement.LabelCap, settlement.Tile, null, Trial));
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) needs.Add(NeedOver(place.LabelCap, place.Tile, null, Trial, voice: false));
        if (WorldComponent_PhobosSatellitePlans.Current is { } plans)
            foreach (PlannedPlace planned in plans.Places) needs.Add(NeedOver(planned.label, planned.tile, planned, Trial));
        if (needs.Count > 0 && Seen.Wants("radio.satellite-needs"))
            Seen.Note("radio.satellite-needs", null, needs.Count + " places", null, new[] { new KeyValuePair<string, double>("places", needs.Count) });
    }

    /// <summary>
    /// What a place gets over the next day [A]: talk by the satellites that relay calls, and mail and data by those that carry it, each as the
    /// share of the day covered and the longest gap; with a trial satellite, the same with it. A far ground station needs data only.
    /// </summary>
    static NeedLine NeedOver(string label, PlanetTile tile, PlannedPlace? planned, TrialSatellite? trial, bool voice = true)
    {
        var line = new NeedLine { Label = label, Tile = tile, Planned = planned, WantsVoice = planned?.voice ?? voice, WantsData = planned?.data ?? true };
        var talk = new List<KitSpan>();
        var data = new List<KitSpan>();
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || SatelliteSky.Track(satellite, tile) is not { } track) continue;
            List<KitSpan> spans = SpansOver(track, SatelliteSky.Clock(satellite), double.NegativeInfinity, Color.white);
            if (satellite.Payload.relaysCalls) talk.AddRange(spans);
            if (satellite.Payload.CarriesData) data.AddRange(spans);
        }
        (line.Voice, line.VoiceGap) = (KitTimeStrip.Covered(talk), KitTimeStrip.LongestGap(talk));
        (line.Data, line.DataGap) = (KitTimeStrip.Covered(data), KitTimeStrip.LongestGap(data));
        if (trial?.Track(tile) is { } ghost)
        {
            List<KitSpan> spans = SpansOver(ghost, trial.Clock(Find.TickManager.TicksAbs), 0.0, Color.white);
            if (trial.Payload.relaysCalls) line.VoiceTrial = KitTimeStrip.Covered(talk.Concat(spans).ToList());
            if (trial.Payload.CarriesData) line.DataTrial = KitTimeStrip.Covered(data.Concat(spans).ToList());
        }
        return line;
    }

    void DrawNeeds(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width - 230f, 60f), "PhobosSatPlan_NeedsNote".Translate()) + 6f;
        if (Widgets.ButtonText(new Rect(rect.xMax - 220f, rect.y, 220f, 28f), "PhobosSatPlan_AddPlace".Translate())) PickPlace();
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        const float LineHeight = 2f * 20f + 10f;
        var view = new Rect(0f, 0f, list.width - 16f, needs.Count * LineHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < needs.Count; i++)
        {
            NeedLine line = needs[i];
            var row = new Rect(0f, i * LineHeight, view.width, LineHeight - 4f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            bool short_ = (line.WantsVoice && line.Voice < 0.5f) || (line.WantsData && line.Data <= 0f);
            KitRows.Edge(row, short_ ? KitColours.Caution : KitColours.Good);
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, 220f, 20f), line.Label.Truncate(220f));
            float x = row.x + 236f;
            if (line.WantsVoice) Need(new Rect(x, row.y + 2f, 250f, 40f), "PhobosSatPlan_NeedVoice", line.Voice, line.VoiceGap, line.VoiceTrial);
            if (line.WantsData) Need(new Rect(x + 256f, row.y + 2f, 250f, 40f), "PhobosSatPlan_NeedData", line.Data, line.DataGap, line.DataTrial);
            if (line.Planned is { } planned)
            {
                var buttons = new Rect(row.x + 8f, row.y + 22f, 220f, 22f);
                if (KitRows.Toggle(new Rect(buttons.x, buttons.y, 64f, 20f), "PhobosSatPlan_NeedVoiceShort".Translate(), planned.voice)) planned.voice = !planned.voice;
                if (KitRows.Toggle(new Rect(buttons.x + 68f, buttons.y, 64f, 20f), "PhobosSatPlan_NeedDataShort".Translate(), planned.data)) planned.data = !planned.data;
                if (Widgets.ButtonText(new Rect(buttons.x + 136f, buttons.y, 76f, 20f), "PhobosSatPlan_RemovePlace".Translate()))
                {
                    WorldComponent_PhobosSatellitePlans.Current?.Remove(planned);
                    readTick = -99999;
                }
            }
        }
        Widgets.EndScrollView();
    }

    static void Need(Rect rect, string key, float covered, float gap, float withTrial)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, covered <= 0f ? KitColours.Bad : covered < 0.5f ? KitColours.Caution : Color.white))
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 20f), key.Translate((covered * 24f).ToString("0.#").Named("HOURS"), (gap * 24f).ToString("0.#").Named("GAP")));
        if (withTrial >= 0f)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
                Widgets.Label(new Rect(rect.x, rect.y + 20f, rect.width, 18f), "PhobosSatPlan_NeedWithTrial".Translate((withTrial * 24f).ToString("0.#").Named("HOURS")));
    }

    /// <summary>Picks a tile on the world map for a planned place.</summary>
    void PickPlace()
    {
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target =>
        {
            if (!target.Tile.Valid || !WorldPlaces.OnSurface(target.Tile)) return false;
            WorldComponent_PhobosSatellitePlans.Current?.Add(target.Tile);
            readTick = -99999;
            return true;
        }, canTargetTiles: true, mouseAttachment: SatelliteTextures.Planner, closeWorldTabWhenFinished: false);
    }

    // ===== A trial satellite (SPL8) =====

    void DrawTrial(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_TrialNote".Translate()) + 6f;
        List<Building> silos = SatelliteChoices.Silos().ToList();
        if (silos.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 40f), "PhobosSatPlan_TrialNoSilo".Translate());
            return;
        }
        if (Trial == null || Trial.Silo.Destroyed)
        {
            if (Widgets.ButtonText(new Rect(rect.x, y, 220f, 28f), "PhobosSatPlan_TrialStart".Translate()))
            {
                Trial = new TrialSatellite(SatelliteChoices.Kinds()[0], silos[0]);
                if (Seen.Wants("radio.satellite-trial")) Seen.Note("radio.satellite-trial", null, Trial.Kind.label);
            }
            return;
        }
        TrialSatellite trial = Trial;
        float x = rect.x;
        if (Widgets.ButtonText(new Rect(x, y, 220f, 28f), trial.Kind.LabelCap))
            Find.WindowStack.Add(new FloatMenu(SatelliteChoices.Kinds().Select(kind => new FloatMenuOption(kind.LabelCap, () => trial.SetKind(kind))).ToList()));
        x += 226f;
        if (Widgets.ButtonText(new Rect(x, y, 220f, 28f), "PhobosSatPlan_TrialSilo".Translate((trial.Silo.Map?.Parent?.LabelCap ?? "?").Named("PLACE"))))
            Find.WindowStack.Add(new FloatMenu(silos.Select(silo => new FloatMenuOption(silo.Map.Parent.LabelCap + ": " + silo.LabelCap, () => trial.SetSilo(silo))).ToList()));
        x += 226f;
        if (Widgets.ButtonText(new Rect(x, y, 120f, 28f), "PhobosSatPlan_TrialClear".Translate()))
        {
            Trial = null;
            return;
        }
        y += 36f;
        if (!trial.Geostationary)
        {
            Widgets.Label(new Rect(rect.x, y + 4f, 220f, 24f), "PhobosSatPlan_TrialHeading".Translate(trial.HeadingDegrees.ToString("0").Named("DEGREES")));
            if (Widgets.ButtonText(new Rect(rect.x + 226f, y, 40f, 28f), "-")) trial.Turn(-TrialSatellite.HeadingStep);
            if (Widgets.ButtonText(new Rect(rect.x + 270f, y, 40f, 28f), "+")) trial.Turn(TrialSatellite.HeadingStep);
            // Radio 0.240.0 (SPL12): what the heading makes of the orbit.
            using (new TextBlock(KitColours.Quiet))
                Widgets.Label(new Rect(rect.x + 320f, y + 4f, rect.width - 320f, 24f), "PhobosSatPlan_Inclination".Translate(trial.InclinationDegrees.ToString("0").Named("DEGREES")));
            y += 34f;
        }
        else
        {
            // Radio 0.240.0 (SPL13): a geostationary slot within reach of the silo.
            Widgets.Label(new Rect(rect.x, y + 4f, 220f, 24f), trial.SlotDegrees == 0f ? "PhobosSatPlan_SlotOver".Translate().Resolve()
                : (trial.SlotDegrees > 0f ? "PhobosSatPlan_SlotEast" : "PhobosSatPlan_SlotWest").Translate(Mathf.Abs(trial.SlotDegrees).ToString("0").Named("DEGREES")).Resolve());
            if (Widgets.ButtonText(new Rect(rect.x + 226f, y, 40f, 28f), "-")) trial.Slide(-SlotStep);
            if (Widgets.ButtonText(new Rect(rect.x + 270f, y, 40f, 28f), "+")) trial.Slide(SlotStep);
            using (new TextBlock(KitColours.Quiet))
                Widgets.Label(new Rect(rect.x + 320f, y + 4f, rect.width - 320f, 24f), "PhobosSatPlan_SlotReach".Translate(RadioRulesDef.Current.satelliteGeoSlotReachDegrees.ToString("0").Named("DEGREES")));
            y += 34f;
        }
        Widgets.Label(new Rect(rect.x, y + 4f, 220f, 24f), trial.HoursAway < 0.05f ? "PhobosSatPlan_TrialLaunchNow".Translate()
            : "PhobosSatPlan_TrialLaunchIn".Translate(trial.HoursAway.ToString("0").Named("HOURS")));
        if (Widgets.ButtonText(new Rect(rect.x + 226f, y, 40f, 28f), "-")) trial.Shift(-1);
        if (Widgets.ButtonText(new Rect(rect.x + 270f, y, 40f, 28f), "+")) trial.Shift(1);
        y += 38f;
        // The keyboard (the owner prefers it): the arrows turn the heading and move the launch.
        if (Event.current.type == EventType.KeyDown)
        {
            if (Event.current.keyCode == KeyCode.LeftArrow && !trial.Geostationary) { trial.Turn(-TrialSatellite.HeadingStep); Event.current.Use(); }
            else if (Event.current.keyCode == KeyCode.RightArrow && !trial.Geostationary) { trial.Turn(TrialSatellite.HeadingStep); Event.current.Use(); }
            else if (Event.current.keyCode == KeyCode.UpArrow) { trial.Shift(1); Event.current.Use(); }
            else if (Event.current.keyCode == KeyCode.DownArrow) { trial.Shift(-1); Event.current.Use(); }
        }
        y = DrawWindows(new Rect(rect.x, y, rect.width, rect.yMax - y), trial);
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 40f), "PhobosSatPlan_TrialAdds".Translate()) + 4f;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        var view = new Rect(0f, 0f, list.width - 16f, needs.Count * RowHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < needs.Count; i++)
        {
            NeedLine line = needs[i];
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            string voice = line.VoiceTrial >= 0f && line.WantsVoice ? "PhobosSatPlan_TrialAddsVoice".Translate(((line.VoiceTrial - line.Voice) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "";
            string data = line.DataTrial >= 0f && line.WantsData ? "PhobosSatPlan_TrialAddsData".Translate(((line.DataTrial - line.Data) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "";
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 8f, row.height), line.Label + ": " + (voice + " " + data).Trim());
        }
        Widgets.EndScrollView();
    }

    /// <summary>Launch windows for a place (SPL9): the place, the search, the best heading, and each window with a button to plan it. Returns the y below.</summary>
    float DrawWindows(Rect rect, TrialSatellite trial)
    {
        float y = rect.y;
        bool data = !trial.Payload.relaysCalls;
        if (Widgets.ButtonText(new Rect(rect.x, y, 260f, 28f), windowPlace.Valid ? "PhobosSatPlan_WindowsFor".Translate(windowPlaceLabel.Named("PLACE")).Resolve() : "PhobosSatPlan_WindowsPick".Translate().Resolve()))
            Find.WindowStack.Add(new FloatMenu(needs.Where(static n => n.Tile.Valid).Select(n => new FloatMenuOption(n.Label, () =>
            {
                (windowPlace, windowPlaceLabel) = (n.Tile, n.Label);
                windows.Clear();
            })).ToList()));
        if (windowPlace.Valid)
        {
            if (Widgets.ButtonText(new Rect(rect.x + 266f, y, 180f, 28f), "PhobosSatPlan_FindWindows".Translate()))
            {
                windows = LaunchWindows.For(trial, windowPlace, data);
                windowsFor = trial.Version;
                if (Seen.Wants("radio.satellite-windows")) Seen.Note("radio.satellite-windows", null, windows.Count + " windows for " + windowPlaceLabel);
            }
            if (!trial.Geostationary && Widgets.ButtonText(new Rect(rect.x + 452f, y, 180f, 28f), "PhobosSatPlan_BestHeading".Translate()))
            {
                LaunchWindows.BestHeading(trial, windowPlace, data);
                windows = LaunchWindows.For(trial, windowPlace, data);
                windowsFor = trial.Version;
                if (Seen.Wants("radio.satellite-windows", null, "heading")) Seen.Note("radio.satellite-windows", null, "best heading " + trial.HeadingDegrees.ToString("0"), "heading");
            }
        }
        y += 34f;
        if (windows.Count > 0 && windowsFor != trial.Version)
        {
            using (new TextBlock(KitColours.Dim)) Widgets.Label(new Rect(rect.x, y, rect.width, 22f), "PhobosSatPlan_WindowsStale".Translate());
            y += 24f;
        }
        else
        {
            long now = Find.TickManager.TicksAbs;
            Vector2 longLat = Find.WorldGrid.LongLatOf(windowPlace.Valid ? windowPlace : trial.SiloTile);
            foreach (LaunchWindows.Window window in windows)
            {
                string when = "PhobosSatPlan_WindowLine".Translate(((window.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"),
                    GenDate.HourOfDay(window.Tick, longLat.x).Named("HOUR"), window.CoveredHours.ToString("0.#").Named("COVERED"), window.GapHours.ToString("0.#").Named("GAP")).Resolve();
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width - 200f, 24f), when);
                if (Widgets.ButtonText(new Rect(rect.xMax - 196f, y, 90f, 26f), "PhobosSatPlan_UseWindow".Translate())) trial.SetLaunch(window.Tick);
                if (Widgets.ButtonText(new Rect(rect.xMax - 100f, y, 96f, 26f), "PhobosSatPlan_PlanWindow".Translate()))
                {
                    WorldComponent_PhobosSatellitePlans.Current?.Plan(trial, window.Tick);
                    Messages.Message("PhobosSatPlan_Planned".Translate(trial.Kind.LabelCap.Named("KIND")), MessageTypeDefOf.TaskCompletion, false);
                }
                y += 28f;
            }
        }
        return y + 4f;
    }

    // ===== Planned launches (SPL11) =====

    void DrawPlans(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_PlansNote".Translate()) + 6f;
        IReadOnlyList<PlannedLaunch> launches = WorldComponent_PhobosSatellitePlans.Current?.Launches ?? System.Array.Empty<PlannedLaunch>();
        if (launches.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 40f), "PhobosSatPlan_PlansNone".Translate());
            return;
        }
        long now = Find.TickManager.TicksAbs;
        const float LineHeight = 2f * 22f + 8f;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        var view = new Rect(0f, 0f, list.width - 16f, launches.Count * LineHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        PlannedLaunch? remove = null;
        for (int i = 0; i < launches.Count; i++)
        {
            PlannedLaunch launch = launches[i];
            var row = new Rect(0f, i * LineHeight, view.width, LineHeight - 4f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, launch.order ? KitColours.Good : KitColours.Quiet);
            string where = launch.kind is { } kind && PhobosSatellitePayload.Of(kind).geostationary
                ? (launch.slotDegrees == 0f ? "PhobosSatPlan_SlotOver".Translate().Resolve() : (launch.slotDegrees > 0f ? "PhobosSatPlan_SlotEast" : "PhobosSatPlan_SlotWest").Translate(Mathf.Abs(launch.slotDegrees).ToString("0").Named("DEGREES")).Resolve())
                : "PhobosSatPlan_TrialHeading".Translate(launch.headingDegrees.ToString("0").Named("DEGREES")).Resolve();
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 8f, 22f), "PhobosSatPlan_PlanLine".Translate((launch.kind?.LabelCap.ToString() ?? "?").Named("KIND"), (launch.silo?.Map?.Parent?.LabelCap ?? "?").Named("PLACE"), where.Named("WHERE"),
                ((launch.tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")).Resolve());
            if (KitRows.Toggle(new Rect(row.x + 8f, row.y + 24f, 200f, 20f), "PhobosSatPlan_Order".Translate(), launch.order, "PhobosSatPlan_OrderTip".Translate())) launch.order = !launch.order;
            if (Widgets.ButtonText(new Rect(row.x + 216f, row.y + 24f, 90f, 20f), "PhobosSatPlan_RemovePlace".Translate())) remove = launch;
        }
        Widgets.EndScrollView();
        if (remove != null) WorldComponent_PhobosSatellitePlans.Current?.Remove(remove);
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
    static Vector3[] trialPoints = System.Array.Empty<Vector3>();
    static int trialVersion = -1;

    /// <summary>The trial satellite's track from its launch (or now, once due) over the next laps.</summary>
    static void ReadTrial(TrialSatellite trial, float radius)
    {
        trialVersion = trial.Version;
        if (trial.Geostationary)
        {
            trialPoints = System.Array.Empty<Vector3>();
            return;
        }
        long from = System.Math.Max(Find.TickManager.TicksAbs, trial.LaunchTick);
        int lap = Satellites.LapTicks;
        float lifted = radius + KitGlobe.Lift;
        trialPoints = new Vector3[PointsPerLap * Laps + 1];
        for (int i = 0; i < trialPoints.Length; i++) trialPoints[i] = trial.DirectionAt(from + (long)i * lap / PointsPerLap) * lifted;
    }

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
        // Radio 0.239.0 (SPL8): the trial satellite, pale, from its launch on.
        if (Find.WindowStack.WindowOfType<Window_SatellitePlanner>()?.Trial is { } trial)
        {
            Material ghost = KitGlobe.LineMaterial(Window_SatellitePlanner.TrialColour);
            if (trial.Version != trialVersion) ReadTrial(trial, radius);
            for (int i = 1; i < trialPoints.Length; i++) KitGlobe.Segment(trialPoints[i - 1], trialPoints[i], ghost, TrackWidth);
            KitGlobe.Ring(trial.DirectionAt(System.Math.Max(Find.TickManager.TicksAbs, trial.LaunchTick)) * radius,
                (float)(SkyTrack.WidestAngle(rules.orbitPlanetRadiusMetres, trial.HeightMetres, rules.orbitMinElevationDegrees * Mathf.Deg2Rad) * Mathf.Rad2Deg), radius, ghost, FootprintWidth);
        }
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome) KitGlobe.Mark(Place(map.Parent, KitLabelShow.Always));
        // Radio 0.239.0 (SPL6): the places planned for.
        if (WorldComponent_PhobosSatellitePlans.Current is { } plans)
            foreach (PlannedPlace planned in plans.Places)
                if (planned.tile.Valid)
                    KitGlobe.Mark(new KitGlobeMark(("satellite-planner-planned", planned.tile), Find.WorldGrid.GetTileCenter(planned.tile), planned.tile)
                    {
                        Label = planned.label,
                        LabelShow = KitLabelShow.Always,
                        Colour = KitColours.Caution,
                        Size = 12f,
                    });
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
        trialVersion = -1;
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

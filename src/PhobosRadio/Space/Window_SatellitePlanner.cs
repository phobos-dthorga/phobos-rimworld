using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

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
    /// <summary>A pale white for the trial satellite, on the strips and the globe: the satellite kit's (SK10).</summary>
    internal static readonly Color TrialColour = SpaceGlobe.TrialColour;
    KitView[]? views;
    Vector2 scroll;
    int readTick = -99999;
    string readView = "";
    /// <summary>Each place's cover over a day: the satellite kit's (SK10, Radio 0.395.0).</summary>
    readonly List<SpaceCoverPlace> places = new();
    readonly List<FleetLine> fleet = new();
    List<SatelliteNeed> needs = new();
    /// <summary>Other mods' needs with a column (Radio 0.395.0, SK10): for each need line, each such need's share of the day served and its longest gap.</summary>
    readonly List<SpaceNeed> otherNeeds = new();
    readonly Dictionary<SatelliteNeed, List<(float Covered, float Gap)>> otherCover = new();
    int trialRead = -1;

    /// <summary>The place launch windows are sought for (SPL9), and what was found.</summary>
    PlanetTile windowPlace = PlanetTile.Invalid;
    string windowPlaceLabel = "";
    List<LaunchWindow> windows = new();
    int windowsFor = -1;
    /// <summary>What already covered the place when the windows were found (Radio 0.316.0).</summary>
    SpaceWindows.Before windowsBefore;

    /// <summary>What a planned launch's line says of how it stands (LC5, LC12a), and the silos a plan kept to the wrong one could move to.</summary>
    sealed class PlanSays
    {
        public string Words = "";
        public bool Amber;
        public List<Building> Others = null!;
    }

    /// <summary>Each planned launch's, read with the view, so it is right within 250 ticks of a silo being loaded or emptied.</summary>
    readonly Dictionary<PhobosOrbitMission, PlanSays> planSays = new();

    /// <summary>The boats a trial could go from (LC13), read with the Trial view.</summary>
    List<Thing> boats = new();

    /// <summary>The satellite being tried (SPL8), while the planner is open; null until one is started.</summary>
    public TrialSatellite? Trial { get; private set; }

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
        // An older save's planned launches, where the planner is opened before the game has run (LC14a).
        WorldComponent_PhobosSatellitePlans.Current?.CarryOver();
        Find.WindowStack.Add(new Window_SatellitePlanner());
        if (Seen.Wants("radio.satellite-planner")) Seen.Note("radio.satellite-planner", null, Satellites.InOrbit().Count() + " in orbit");
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        string view = KitViews.Strip(new Rect(body.x, body.y, body.width, KitViews.Height), ViewStrip, Views);
        int now = Find.TickManager.TicksGame;
        if (view != readView || now - readTick >= ReadEvery || now < readTick || (Trial != null && Trial.Version != trialRead)) Read(view);
        var rest = new Rect(body.x, body.y + KitViews.Height + 8f, body.width, body.height - KitViews.Height - 8f - CloseButSize.y - 8f);
        if (!Satellites.InOrbit().Any() && !Recon.Watchers.Known().Any())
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
        Trial?.Follow();
        trialRead = Trial?.Version ?? -1;
        if (view == "cover") ReadCover();
        else if (view == "fleet") ReadFleet();
        else if (view is "needs" or "trial") ReadNeeds();
        else if (view == "plans") ReadPlans();
        if (view == "trial") boats = SatelliteChoices.Boats();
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
        // Radio 0.413.0 (RS21): others' recon satellites the colony knows of, below its own, with their next pass.
        List<Recon.WorldObject_PhobosWatcherSatellite> theirs = Recon.Watchers.Known().ToList();
        var view = new Rect(0f, 0f, list.width - 16f, (satellites.Count + theirs.Count) * RowHeight);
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
        for (int j = 0; j < theirs.Count; j++)
        {
            Recon.WorldObject_PhobosWatcherSatellite other = theirs[j];
            int i = satellites.Count + j;
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, SpaceGlobe.ColourOf(other));
            string pass = Recon.Watchers.PassText(other).Split('\n')[0];
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 8f, row.height),
                "PhobosSatPlan_GlobeRowTheirs".Translate(other.Label.Named("SATELLITE"), pass.Named("PASS")).Resolve());
            TooltipHandler.TipRegion(row, Recon.Watchers.PassText(other));
            Widgets.DrawHighlightIfMouseover(row);
            if (Widgets.ButtonInvisible(row)) KitGlobe.JumpTo(new GlobalTargetInfo(other));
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
            if (SatelliteSky.HomeUnder(map)) places.Add(SpaceCover.Over(map.Parent.LabelCap, map.Tile, Trial));
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) places.Add(SpaceCover.Over(place.LabelCap, place.Tile, Trial));
        // Radio 0.239.0 (SPL6): the places the player plans for.
        if (WorldComponent_PhobosSatellitePlans.Current is { } plans)
            foreach (PlannedPlace planned in plans.Places) places.Add(SpaceCover.Over(planned.label, planned.tile, Trial));
        if (places.Count > 0 && Seen.Wants("radio.satellite-cover"))
            Seen.Note("radio.satellite-cover", null, places[0].Label + ": " + places[0].Covered.ToStringPercent() + " covered", null,
                new[] { new KeyValuePair<string, double>("places", places.Count), new KeyValuePair<string, double>("covered", places[0].Covered) });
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
        foreach (SpaceCoverPlace place in places)
        {
            float h = PlaceHeight(place);
            if (at + h >= scroll.y && at <= scroll.y + list.height) DrawPlace(new Rect(0f, at, view.width, h), place, stripWidth);
            at += h;
        }
        Widgets.EndScrollView();
    }

    static float PlaceHeight(SpaceCoverPlace place) => RowHeight + 6f + System.Math.Max(1, place.Bars.Count + (place.Trial != null ? 1 : 0)) * (KitTimeStrip.Height + StripGap) + 24f;

    static void DrawPlace(Rect rect, SpaceCoverPlace place, float stripWidth)
    {
        string sum = place.Bars.Count == 0 ? "PhobosSatPlan_CoverNever".Translate().Resolve()
            : "PhobosSatPlan_CoverSum".Translate((place.Covered * 24f).ToString("0.#").Named("HOURS"), (place.Gap * 24f).ToString("0.#").Named("GAP")).Resolve();
        Widgets.Label(new Rect(rect.x, rect.y, LabelWidth - 6f, RowHeight), place.Label.Truncate(LabelWidth - 6f));
        KitTimeStrip.Draw(new Rect(rect.x + LabelWidth, rect.y + 4f, stripWidth, KitTimeStrip.Height), place.All, 0f, 24 / DivisionHours, markGaps: true);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, place.Gap > 0.5f ? KitColours.Caution : KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 8f, rect.y + RowHeight, LabelWidth - 14f, 40f), sum);
        float y = rect.y + RowHeight + 6f;
        foreach ((WorldObject_PhobosSpaceThing satellite, List<KitSpan> spans) in place.Bars)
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
        needs = SatelliteNeeds.Read(Trial);
        // Radio 0.395.0 (SK10): a need another mod registers with the satellite kit, with a name, is a column of its own. None: nothing is worked out.
        otherNeeds.Clear();
        otherCover.Clear();
        foreach (SpaceNeed need in SpaceNeeds.All)
            if (need.Label != null && need != LaunchWindows.Talk && need != LaunchWindows.Data) otherNeeds.Add(need);
        if (otherNeeds.Count > 0)
            foreach (SatelliteNeed line in needs)
                if (line.Tile.Valid) otherCover[line] = otherNeeds.Select(need => SpaceCover.NeedOver(line.Tile, need)).ToList();
        if (needs.Count > 0 && Seen.Wants("radio.satellite-needs"))
            Seen.Note("radio.satellite-needs", null, needs.Count + " places", null, new[] { new KeyValuePair<string, double>("places", needs.Count) });
        // Radio 0.418.0 (RS7): a home's fast downlink line, once one is shown.
        if (Seen.Wants("radio.fast-downlink-shown", null, "planner") && needs.FirstOrDefault(static line => line.FastDown.Length > 0) is { } fast)
            Seen.Note("radio.fast-downlink-shown", null, fast.Label + ": " + fast.FastDown, "planner");
        // The needs owed from slice 16 (Radio 0.256.0): towns, aircraft and telescopes, each noted once it is seen.
        foreach (SatelliteNeedKind kind in new[] { SatelliteNeedKind.Town, SatelliteNeedKind.Aircraft, SatelliteNeedKind.Telescope })
            if (Seen.Wants("radio.satellite-needs-more", null, kind.ToString()) && needs.Count(line => line.Kind == kind) is > 0 and var count)
                Seen.Note("radio.satellite-needs-more", null, count + " " + kind, kind.ToString(), new[] { new KeyValuePair<string, double>("lines", count) });
    }

    void DrawNeeds(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width - 230f, 60f), "PhobosSatPlan_NeedsNote".Translate()) + 6f;
        if (Widgets.ButtonText(new Rect(rect.xMax - 220f, rect.y, 220f, 28f), "PhobosSatPlan_AddPlace".Translate())) PickPlace();
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        // Each other mod's need adds a line under every place (Radio 0.395.0, SK10); a fast downlink one more (Radio 0.418.0, RS7).
        float fastHeight = needs.Any(static line => line.FastDown.Length > 0) ? 18f : 0f;
        float LineHeight = 2f * 20f + 10f + fastHeight + otherNeeds.Count * 18f;
        var view = new Rect(0f, 0f, list.width - 16f, needs.Count * LineHeight);
        Widgets.BeginScrollView(list, ref scroll, view);
        for (int i = 0; i < needs.Count; i++)
        {
            SatelliteNeed line = needs[i];
            var row = new Rect(0f, i * LineHeight, view.width, LineHeight - 4f);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, line.Short ? KitColours.Caution : KitColours.Good);
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, 220f, 20f), KindLabel(line).Truncate(220f));
            if (line.Note.Length > 0 && line.Planned == null)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
                    Widgets.Label(new Rect(row.x + 8f, row.y + 22f, 220f, 20f), line.Note.Truncate(220f));
            float x = row.x + 236f;
            if (line.WantsVoice) Need(new Rect(x, row.y + 2f, 250f, 40f), "PhobosSatPlan_NeedVoice", line.Voice, line.VoiceGap, line.VoiceTrial);
            if (line.WantsData) Need(new Rect(x + 256f, row.y + 2f, 250f, 40f), "PhobosSatPlan_NeedData", line.Data, line.DataGap, line.DataTrial);
            if (line.FastDown.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, line.FastMissing ? KitColours.Caution : KitColours.Quiet))
                {
                    var fastRect = new Rect(x, row.y + 46f, row.width - x, 18f);
                    Widgets.Label(fastRect, line.FastDown.Truncate(fastRect.width));
                    TooltipHandler.TipRegion(fastRect, line.FastDown);
                }
            if (otherCover.TryGetValue(line, out List<(float Covered, float Gap)>? others))
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
                    for (int k = 0; k < others.Count; k++)
                        Widgets.Label(new Rect(x, row.y + 46f + fastHeight + k * 18f, row.width - x, 18f), "PhobosSatPlan_NeedOther".Translate(otherNeeds[k].Label!().Named("NEED"),
                            (others[k].Covered * 24f).ToString("0.#").Named("HOURS"), (others[k].Gap * 24f).ToString("0.#").Named("GAP")));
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

    /// <summary>A need's name, with what kind of need it is where that is not plain from the name.</summary>
    static string KindLabel(SatelliteNeed line) => line.Kind switch
    {
        SatelliteNeedKind.Town => "PhobosSatPlan_NeedTown".Translate(line.Label.Named("NAME")).Resolve(),
        SatelliteNeedKind.Aircraft => "PhobosSatPlan_NeedAircraft".Translate(line.Label.Named("NAME")).Resolve(),
        SatelliteNeedKind.Telescope => "PhobosSatPlan_NeedTelescopeName".Translate(line.Label.Named("NAME")).Resolve(),
        _ => line.Label,
    };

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
        List<Building> silos = SatelliteChoices.SilosInOrder();
        if (silos.Count == 0 && boats.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 40f), "PhobosSatPlan_TrialNoSilo".Translate());
            return;
        }
        if (Trial == null || Trial.Gone)
        {
            if (Widgets.ButtonText(new Rect(rect.x, y, 220f, 28f), "PhobosSatPlan_TrialStart".Translate()))
            {
                Trial = SatelliteChoices.NewTrial(boats);
                if (Trial == null) return;
                if (Seen.Wants("radio.satellite-trial")) Seen.Note("radio.satellite-trial", null, Trial.Kind.label);
                if (silos.FirstOrDefault(silo => silo.Map == Trial.Home && SatelliteChoices.HeldBy(silo) == Trial.Kind) is { } holding && Seen.Wants("radio.silo-trial-loaded", holding))
                    Seen.Note("radio.silo-trial-loaded", holding, SiloLines.Name(holding) + ": " + Trial.Kind.label);
            }
            return;
        }
        TrialSatellite trial = Trial;
        float x = rect.x;
        if (Widgets.ButtonText(new Rect(x, y, 220f, 28f), trial.Kind.LabelCap))
            // Radio 0.394.0 (SK10): each with its kind's icon, in its planner colour.
            Find.WindowStack.Add(new FloatMenu(SatelliteChoices.Kinds().Select(kind => new FloatMenuOption(kind.LabelCap, () => trial.SetKind(kind),
                PhobosSatellitePayload.Of(kind).Kind.Icon, PhobosSatellitePayload.Of(kind).Kind.plannerColour)).ToList()));
        x += 226f;
        string from = "PhobosSatPlan_TrialSilo".Translate(SiloLines.From(trial).Named("PLACE")).Resolve();
        var siloButton = new Rect(x, y, 220f, 28f);
        TooltipHandler.TipRegion(siloButton, from + "\n\n" + SiloLines.ContentsOf(trial, silos));
        if (Widgets.ButtonText(siloButton, from.Truncate(210f))) OfferPlaces(trial, silos);
        x += 226f;
        if (Widgets.ButtonText(new Rect(x, y, 120f, 28f), "PhobosSatPlan_TrialClear".Translate()))
        {
            Trial = null;
            return;
        }
        // LC3: this silo would not launch it as it stands; say so beside the choice.
        if (SiloLines.TrialNote(trial, silos) is { } note) KitButtons.Reason(new Rect(x + 128f, y, rect.xMax - x - 128f, 28f), note);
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
            SatelliteNeed line = needs[i];
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            string voice = line.VoiceTrial >= 0f && line.WantsVoice ? "PhobosSatPlan_TrialAddsVoice".Translate(((line.VoiceTrial - line.Voice) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "";
            string data = line.DataTrial >= 0f && line.WantsData ? "PhobosSatPlan_TrialAddsData".Translate(((line.DataTrial - line.Data) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "";
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 8f, row.height), line.Label + ": " + (voice + " " + data).Trim());
        }
        Widgets.EndScrollView();
    }

    /// <summary>Where a trial may go from (LC8, LC13): any silo of a home, one silo by its number with what it holds (LC2), or a boat with a satellite in
    /// a tube.</summary>
    void OfferPlaces(TrialSatellite trial, List<Building> silos)
    {
        // Each silo with its place too, once more than one home has silos.
        List<Map> homes = silos.Select(static silo => silo.Map).Distinct().ToList();
        var options = homes.Select(home => new FloatMenuOption(SiloLines.AnyAt(home).CapitalizeFirst(), () => trial.SetHome(home))).ToList();
        options.AddRange(silos.Select(silo => new FloatMenuOption(SiloLines.MenuRow(silo, homes.Count > 1), () => trial.SetSilo(silo))));
        options.AddRange(SatelliteChoices.Boats().Select(boat => new FloatMenuOption("PhobosSatSilo_BoatRow".Translate(boat.LabelShortCap.Named("BOAT"),
            SatelliteChoices.Aboard(boat).Select(static held => held.label).ToCommaList(useAnd: true).Named("KINDS")).Resolve(), () => trial.SetHull(boat))));
        Find.WindowStack.Add(new FloatMenu(options));
        if (silos.Count > 1 && Seen.Wants("radio.silo-menu"))
            Seen.Note("radio.silo-menu", null, string.Join("; ", silos.Select(silo => SiloLines.Name(silo) + " " + SiloLines.Contents(silo))), null,
                new[] { new KeyValuePair<string, double>("silos", silos.Count) });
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
                windowsBefore = LaunchWindows.Already(windowPlace, data);
                windowsFor = trial.Version;
                if (Seen.Wants("radio.satellite-windows")) Seen.Note("radio.satellite-windows", null, windows.Count + " windows for " + windowPlaceLabel);
                if (windowsBefore.AllDay && Seen.Wants("radio.satellite-windows", null, "already"))
                    Seen.Note("radio.satellite-windows", null, windowPlaceLabel + " covered all day by " + string.Join(", ", windowsBefore.NeverSet), "already");
            }
            if (!trial.Geostationary && Widgets.ButtonText(new Rect(rect.x + 452f, y, 180f, 28f), "PhobosSatPlan_BestHeading".Translate()))
            {
                LaunchWindows.BestHeading(trial, windowPlace, data);
                windows = LaunchWindows.For(trial, windowPlace, data);
                windowsBefore = LaunchWindows.Already(windowPlace, data);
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
            Vector2 longLat = Find.WorldGrid.LongLatOf(windowPlace.Valid ? windowPlace : trial.FromTile);
            // Radio 0.316.0: covered all day already, every window reads alike; say why, and that they are ranked by the trial's own hours.
            if (windows.Count > 0 && windowsBefore.AllDay)
            {
                string why = windowsBefore.NeverSet.Count > 0
                    ? "PhobosSatPlan_AlreadyNeverSets".Translate(windowPlaceLabel.Named("PLACE"), string.Join(", ", windowsBefore.NeverSet).Named("SATELLITES")).Resolve()
                    : "PhobosSatPlan_AlreadyAllDay".Translate(windowPlaceLabel.Named("PLACE")).Resolve();
                y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), why) + 4f;
            }
            foreach (LaunchWindow window in windows)
            {
                string when = "PhobosSatPlan_WindowLine".Translate(((window.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"),
                    GenDate.HourOfDay(window.Tick, longLat.x).Named("HOUR"), window.CoveredHours.ToString("0.#").Named("COVERED"), window.GapHours.ToString("0.#").Named("GAP"),
                    window.OwnHours.ToString("0.#").Named("OWN")).Resolve();
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width - 200f, 24f), when);
                if (Widgets.ButtonText(new Rect(rect.xMax - 196f, y, 90f, 26f), "PhobosSatPlan_UseWindow".Translate())) trial.SetLaunch(window.Tick);
                if (Widgets.ButtonText(new Rect(rect.xMax - 100f, y, 96f, 26f), "PhobosSatPlan_PlanWindow".Translate()))
                {
                    if (WorldComponent_PhobosSatellitePlans.Current?.Plan(trial, window.Tick) != null) Messages.Message("PhobosSatPlan_Planned".Translate(trial.Kind.LabelCap.Named("KIND")), MessageTypeDefOf.TaskCompletion, false);
                }
                y += 28f;
            }
        }
        return y + 4f;
    }

    // ===== Planned launches (SPL11) =====

    /// <summary>The Radio's planned launches (Radio 0.537.0, LC14a): the missions that put a satellite of ours in orbit.</summary>
    static List<PhobosOrbitMission> Planned() => WorldComponent_PhobosMissions.Current?.Missions.OfType<PhobosOrbitMission>()
        .Where(static mission => mission.item?.HasModExtension<PhobosSatellitePayload>() == true).ToList() ?? new List<PhobosOrbitMission>();

    void ReadPlans()
    {
        planSays.Clear();
        List<Building> silos = SatelliteChoices.SilosInOrder();
        foreach (PhobosOrbitMission mission in Planned())
        {
            MissionStanding standing = mission.kind!.Worker.Look(mission);
            string? mismatch = SiloLines.Mismatch(mission);
            var says = new PlanSays
            {
                // A silo that holds something else says which and what differs; otherwise the mission's own words.
                Words = mismatch ?? standing.Says,
                Amber = mission.heldSince >= 0 || standing.State is MissionPads.Missing or MissionPads.None,
                Others = mismatch == null ? new List<Building>() : SiloLines.Matching(mission, silos),
            };
            if (mismatch != null)
            {
                says.Amber = true;
                if (says.Others.Count == 0) says.Words += " " + "PhobosSatSilo_NoOther".Translate().Resolve();
                if (Seen.Wants("radio.silo-mismatch", mission.pinned)) Seen.Note("radio.silo-mismatch", mission.pinned, mismatch);
            }
            // LC14a: an older plan let go of its silo as it carried over, and why.
            if (mission.unpinnedHeld is { } held)
                says.Words += " " + "PhobosSatPlan_Unpinned".Translate((mission.unpinnedPad ?? "?").Named("SILO"), held.label.Named("KIND")).Resolve();
            planSays[mission] = says;
        }
    }

    /// <summary>The most silos offered as a button each; more go in one menu.</summary>
    const int MostMoveButtons = 4;

    void KeepTo(PhobosOrbitMission mission, Building? silo)
    {
        WorldComponent_PhobosSatellitePlans.Current?.KeepTo(mission, silo);
        readTick = -99999;
    }

    /// <summary>The silos that hold what a plan wants, each a button that moves the plan there (LC5).</summary>
    void DrawMoves(Rect rect, PhobosOrbitMission mission, List<Building> others)
    {
        if (others.Count > MostMoveButtons)
        {
            if (Widgets.ButtonText(new Rect(rect.x, rect.y, 220f, rect.height), "PhobosSatSilo_MoveToOne".Translate(others.Count.Named("COUNT"))))
                Find.WindowStack.Add(new FloatMenu(others.Select(silo => new FloatMenuOption(SiloLines.MenuRow(silo, false), () => KeepTo(mission, silo))).ToList()));
            return;
        }
        float width = rect.width / MostMoveButtons;
        for (int i = 0; i < others.Count; i++)
        {
            Building silo = others[i];
            var button = new Rect(rect.x + i * width, rect.y, width - 6f, rect.height);
            string label = "PhobosSatSilo_MoveTo".Translate(SiloLines.Name(silo).Named("SILO")).Resolve();
            TooltipHandler.TipRegion(button, label + "\n\n" + SiloLines.Contents(silo).CapitalizeFirst());
            if (Widgets.ButtonText(button, label.Truncate(width - 16f))) KeepTo(mission, silo);
        }
    }

    /// <summary>How long a plan may be held (LC12a), offered as the rule's few steps.</summary>
    static void OfferLimits(PhobosOrbitMission mission) => Find.WindowStack.Add(new FloatMenu(MissionRule.HoldLimits.Select(hours => new FloatMenuOption(
        (hours == 0 ? "PhobosSatPlan_HoldNot".Translate() : "PhobosSatPlan_HoldHours".Translate(hours.Named("HOURS"))).Resolve(), () => mission.holdLimitHours = hours)).ToList()));

    /// <summary>Which silo a plan goes from (LC8): any of its home, or one.</summary>
    void OfferSilos(PhobosOrbitMission mission)
    {
        var options = new List<FloatMenuOption> { new("PhobosSatPlan_AnySilo".Translate(), () => KeepTo(mission, null)) };
        foreach (Building silo in SatelliteChoices.SilosInOrder().Where(silo => silo.Map.Parent == mission.home))
            options.Add(new FloatMenuOption(SiloLines.MenuRow(silo, false), () => KeepTo(mission, silo)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void DrawPlans(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_PlansNote".Translate()) + 6f;
        List<PhobosOrbitMission> missions = Planned();
        if (missions.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 40f), "PhobosSatPlan_PlansNone".Translate());
            return;
        }
        long now = Find.TickManager.TicksAbs;
        const float LineHeight = 3f * 22f + 8f, MovesHeight = 24f;
        if (missions.Any(mission => !planSays.ContainsKey(mission))) ReadPlans();
        float Height(PhobosOrbitMission mission) => planSays[mission].Others.Count == 0 ? LineHeight : LineHeight + MovesHeight;
        var list = new Rect(rect.x, y, rect.width, rect.yMax - y);
        var view = new Rect(0f, 0f, list.width - 16f, missions.Sum(Height));
        Widgets.BeginScrollView(list, ref scroll, view);
        PhobosOrbitMission? remove = null;
        float top = 0f;
        for (int i = 0; i < missions.Count; i++)
        {
            PhobosOrbitMission mission = missions[i];
            PlanSays says = planSays[mission];
            var row = new Rect(0f, top, view.width, Height(mission) - 4f);
            top += Height(mission);
            if (i % 2 == 1) Widgets.DrawLightHighlight(row);
            KitRows.Edge(row, says.Amber ? KitColours.Caution : mission.order ? KitColours.Good : KitColours.Quiet);
            string where = mission.item is { } kind && PhobosSatellitePayload.Of(kind).Kind.geostationary
                ? (mission.slotDegrees == 0f ? "PhobosSatPlan_SlotOver".Translate().Resolve() : (mission.slotDegrees > 0f ? "PhobosSatPlan_SlotEast" : "PhobosSatPlan_SlotWest").Translate(Mathf.Abs(mission.slotDegrees).ToString("0").Named("DEGREES")).Resolve())
                : "PhobosSatPlan_TrialHeading".Translate(mission.headingDegrees.ToString("0").Named("DEGREES")).Resolve();
            NamedArgument package = SiloLines.Package(mission.item, mission.fitted).CapitalizeFirst().Named("KIND"),
                from = (mission.pinned is Building kept ? SiloLines.NameAndPlace(kept) : mission.Place).Named("PLACE");
            float hours = (mission.tick - now) / (float)GenDate.TicksPerHour;
            string line = (mission.heldSince >= 0
                ? "PhobosSatPlan_PlanLineHeld".Translate(package, from, where.Named("WHERE"), Mathf.Max(0f, mission.holdLimitHours + hours).ToString("0.#").Named("HOURS"))
                : "PhobosSatPlan_PlanLine".Translate(package, from, where.Named("WHERE"), hours.ToString("0.#").Named("HOURS"))).Resolve();
            var words = new Rect(row.x + 8f, row.y + 2f, row.width - 8f, 22f);
            Widgets.Label(words, line.Truncate(words.width));
            TooltipHandler.TipRegion(words, line);
            float x = row.x + 8f, buttons = row.y + 24f;
            if (KitRows.Toggle(new Rect(x, buttons, 190f, 20f), "PhobosSatPlan_Order".Translate(), mission.order, "PhobosSatPlan_OrderTip".Translate()))
            {
                mission.order = !mission.order;
                readTick = -99999;
            }
            x += 198f;
            // LC12a: how long it may be held, on the plan's own line (the owner's card lc-s2-limit-where).
            var limit = new Rect(x, buttons, 160f, 20f);
            TooltipHandler.TipRegion(limit, "PhobosSatPlan_HoldTip".Translate());
            if (Widgets.ButtonText(limit, (mission.holdLimitHours == 0 ? "PhobosSatPlan_HoldNot".Translate() : "PhobosSatPlan_HoldHours".Translate(mission.holdLimitHours.Named("HOURS"))).Resolve()))
                OfferLimits(mission);
            x += 166f;
            if (mission.hull == null)
            {
                var silo = new Rect(x, buttons, 200f, 20f);
                string which = mission.pinned is Building only ? "PhobosSatPlan_OnlySilo".Translate(SiloLines.Name(only).Named("SILO")).Resolve() : "PhobosSatPlan_AnySilo".Translate().Resolve();
                TooltipHandler.TipRegion(silo, which + "\n\n" + "PhobosSatPlan_SiloTip".Translate());
                if (Widgets.ButtonText(silo, which.Truncate(190f))) OfferSilos(mission);
                x += 206f;
            }
            if (Widgets.ButtonText(new Rect(x, buttons, 90f, 20f), "PhobosSatPlan_RemovePlace".Translate())) remove = mission;
            // How it stands now, with the reason in words (LC5).
            var state = new Rect(row.x + 8f, row.y + 46f, row.width - 8f, 20f);
            if (says.Amber) KitButtons.Reason(state, says.Words);
            else
            {
                using (new TextBlock(KitColours.Quiet)) Widgets.Label(state, says.Words.Truncate(state.width));
                TooltipHandler.TipRegion(state, says.Words);
            }
            if (says.Others.Count > 0) DrawMoves(new Rect(row.x + 8f, row.y + 70f, row.width - 12f, 20f), mission, says.Others);
        }
        Widgets.EndScrollView();
        if (remove != null) WorldComponent_PhobosMissions.Current?.Remove(remove);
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
            else if (!satellite.Ages)
            {
                line.Worn = "PhobosSatPlan_FleetNoAge".Translate().Resolve();
                line.WornInDays = double.PositiveInfinity;
            }
            else
            {
                double days = satellite.WornInDays;
                line.WornInDays = days;
                line.Worn = days <= 0.0 ? "PhobosSatPlan_FleetWornNow".Translate().Resolve()
                    : "PhobosSatPlan_FleetWornOn".Translate(GenDate.DateFullStringAt(now + (long)(days * GenDate.TicksPerDay), longLat).Named("DATE"),
                        ((float)days).ToString("0").Named("DAYS")).Resolve();
                if (satellite.Life == SpaceLife.Sound)
                    line.After = "PhobosSatPlan_FleetAfter".Translate(satellite.Wear!.deathMeanDays.ToString("0").Named("DAYS")).Resolve();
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
                line.Satellite.Worn ? KitColours.Caution : KitColours.Good);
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
/// <para>Since Radio 0.394.0 the tracks, footprints and the trial satellite are drawn by the satellite kit's <see cref="SpaceGlobe"/> (SK10 in
/// docs/development/satellite-kit.md), in each kind's planner colour, so another mod's things in orbit are drawn with ours; the Radio marks its
/// places and keeps its legend.</para>
/// <para>Cost: nothing while the planner is closed or on another view. Open on the globe, each track's 240 points are worked out every 250
/// ticks and drawn as short lines each frame; a footprint is 72 short lines.</para>
/// </summary>
public static class SatellitePlannerGlobe
{
    /// <summary>What a satellite is for, by its colour on the planner.</summary>
    public enum Kind { Voice, Mail, Telescope, Geostationary, Recon }

    public static Kind KindOf(WorldObject_PhobosSatellite satellite) =>
        satellite.Geostationary ? Kind.Geostationary : satellite.GetComponent<Recon.WorldObjectComp_ReconCamera>() != null ? Kind.Recon : satellite.Payload.telescope != null ? Kind.Telescope : satellite.Payload.CarriesMail ? Kind.Mail : Kind.Voice;

    /// <summary>A legend entry's colour: its kind Def's planner colour (Radio 0.394.0; the HF rose's palette before, the same colours).</summary>
    public static Color ColourOf(Kind kind) => (kind switch
    {
        Kind.Geostationary => RadioSatelliteDefOf.PhobosRadio_SpaceKindGeo,
        Kind.Telescope => RadioSatelliteDefOf.PhobosRadio_SpaceKindTelescope,
        // Radio 0.398.0: the recon satellite's.
        Kind.Recon => RadioSatelliteDefOf.PhobosRadio_SpaceKindRecon,
        Kind.Mail => RadioSatelliteDefOf.PhobosRadio_SpaceKindMail,
        _ => RadioSatelliteDefOf.PhobosRadio_SpaceKindSatellite,
    }).plannerColour;

    public static Color ColourOf(WorldObject_PhobosSatellite satellite) => SpaceGlobe.ColourOf(satellite);

    /// <summary>How far over the ground, from the point beneath it, it stands at least the least elevation up, in metres.</summary>
    public static double FootprintMetres(WorldObject_PhobosSatellite satellite) => SpaceGlobe.FootprintMetres(satellite.HeightMetres, SatelliteSky.Sky);

    /// <summary>Draws it, from the world map's update, while the planner is open on its globe view.</summary>
    public static void Draw()
    {
        if (Find.WindowStack.WindowOfType<Window_SatellitePlanner>() is not { ShowsGlobe: true } planner) return;
        // The satellite kit draws every thing in orbit and the trial satellite (SK10).
        SpaceGlobe.Draw(SatelliteSky.Sky, planner.Trial);
        if (Seen.Wants("radio.satellite-planner-globe", null, "tracks")) Seen.Note("radio.satellite-planner-globe", null, SpaceGlobe.TracksDrawn + " tracks", "tracks");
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
}

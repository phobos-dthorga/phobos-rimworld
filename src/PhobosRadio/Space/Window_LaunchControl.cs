using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Launch control (slice lc-s5 of docs/development/launch-control.md, Radio 0.538.0): one panel at the right edge of the screen for every launcher, in place
/// of the satellite planner. At the top, always, <b>one timeline</b> (<see cref="LaunchTimeline"/>) and under it <b>the mission chosen</b> with its buttons;
/// then either <b>Pads</b>, the board of every home's and boat's launch points (<see cref="LaunchBoard"/>), or <b>Plan a launch</b>, four steps down its
/// side: What for, What, Where to (with the flat map, a strip of the whole planet) and When. A strike is planned in the same four steps (Radio 0.539.0,
/// LC23; Window_LaunchControl.Strike.cs). With a boat that has launch tubes there is a third, her page (Radio 0.541.0, LC24; Window_LaunchControl.Boat.cs). On a colony's map it is the same window, narrow, with that
/// colony's pads alone (LC17); it changes with the view, keeping the trial and the chosen mission. The game's globe draws the tracks while it is open on the
/// world map (<see cref="LaunchControlMarks"/>).
/// <para>Presentation only: every button is one call to <see cref="WorldComponent_PhobosSatellitePlans"/>, <see cref="WorldComponent_PhobosMissions"/> or
/// the trial, as the planner's were. The keyboard, while the mouse is over the panel: the arrows are its own and the camera stands still; on the board they
/// move the chosen pad and Enter goes to it; in Where to, left and right turn the heading and up and down move the time; Tab moves between the steps; Enter
/// in When plans.</para>
/// <para>Cost: nothing while shut. Open, the board and the timeline every 250 ticks, the needs every 250 ticks while the steps are shown, the flat map's
/// painting and the searches on the kit's budget (2 ms a frame, 10 ms paused), only while Where to is shown.</para>
/// </summary>
public sealed partial class Window_LaunchControl : KitEdgePanel
{
    public const string ViewStrip = "launch-control";
    const float WorldWidth = 640f, ColonyWidth = 420f, StepsWidth = 150f, LineHeight = 22f, Gap = 6f;
    /// <summary>How many lanes the timeline shows before it scrolls (authored).</summary>
    const int LanesShown = 6;
    /// <summary>How far one press moves a geostationary slot, in degrees [authored], as the planner's did.</summary>
    const float SlotStep = 5f;
    /// <summary>How many other launch times are offered behind the button.</summary>
    const int OtherTimes = 3;

    static readonly string[] StepKeys = { "PhobosLaunchCtl_StepWhatFor", "PhobosLaunchCtl_StepWhat", "PhobosLaunchCtl_StepWhere", "PhobosLaunchCtl_StepWhen" };

    readonly LaunchBoard board = new();
    readonly LaunchTimeline timeline = new();
    readonly KitScroll boardScroll = new(), laneScroll = new(), stepsScroll = new(), listScroll = new();
    KitView[]? views, boatViews;
    string[]? stepLabels;
    int days = 1, step, needsTick = -99999, holdHours = MissionRule.DefaultHoldHours;
    bool order = true;
    KitBoardPlace? selected;
    PhobosMission? chosen;
    List<SatelliteNeed> needs = new();
    readonly List<SpaceNeed> otherNeeds = new();
    readonly Dictionary<SatelliteNeed, List<(float Covered, float Gap)>> otherCover = new();
    List<Thing> boats = new();
    SpaceWindowSearch? search, headingSearch;
    PlanetTile searchedFor = PlanetTile.Invalid;
    /// <summary>Where the last search found the trial never in view: the nearest slot that would be, or null.</summary>
    float? slotInView;
    KitMap? flat;

    /// <summary>The satellite being tried, while launch control is open; null until one is started.</summary>
    public TrialSatellite? Trial { get; private set; }

    /// <summary>The place chosen in the first step, for the timeline's cover and the third step; the first home until one is picked.</summary>
    public PlanetTile ChosenPlace { get; private set; } = PlanetTile.Invalid;
    string placeLabel = "";

    /// <summary>Whether it stands on the world map now, the whole panel; on a colony's map it is narrow.</summary>
    public bool OnWorld => WorldRendererUtility.WorldSelected;

    Window_LaunchControl() { }

    protected override float WantedWidth => OnWorld ? WorldWidth : ColonyWidth;

    protected override string? Title => "PhobosLaunchCtl_Title".Translate();

    /// <summary>The views offered: a boat's page only while there is a boat to show (LC24).</summary>
    KitView[] Views
    {
        get
        {
            views ??= new[]
            {
                new KitView("pads", "PhobosLaunchCtl_ViewPads".Translate(), "PhobosLaunchCtl_ViewPadsTip".Translate()),
                new KitView("plan", "PhobosLaunchCtl_ViewPlan".Translate(), "PhobosLaunchCtl_ViewPlanTip".Translate()),
            };
            if (PageBoats.Count == 0) return views;
            return boatViews ??= views.Append(new KitView("boat", "PhobosLaunchCtl_ViewBoat".Translate(), "PhobosLaunchCtl_ViewBoatTip".Translate())).ToArray();
        }
    }

    List<Thing> pageBoats = new();
    int pageBoatsTick = -99999;

    /// <summary>The boats with a page of their own, looked at again every 250 ticks among those the board found.</summary>
    List<Thing> PageBoats
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - pageBoatsTick >= LaunchBoard.ReadEvery || now < pageBoatsTick) (pageBoatsTick, pageBoats) = (now, LaunchBoatPage.WithPage(LaunchBoard.Boats()));
            return pageBoats;
        }
    }

    string[] StepLabels => stepLabels ??= StepKeys.Select(static key => key.Translate().Resolve()).ToArray();

    /// <summary>The button that opens it: on a launch point, a satellite and the passes window. Players read "Launch control".</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosLaunchCtl_ButtonLabel".Translate(),
        defaultDesc = "PhobosLaunchCtl_ButtonDesc".Translate(),
        icon = SatelliteTextures.Planner,
        action = () => Open("button"),
    };

    /// <summary>Opens it, or brings it to the front; <paramref name="from"/> says where from, for the seen-in-play note.</summary>
    public static void Open(string from = "button")
    {
        if (Find.WindowStack.WindowOfType<Window_LaunchControl>() is { } open)
        {
            Find.WindowStack.Notify_ClickedInsideWindow(open);
            return;
        }
        // An older save's planned launches, where it is opened before the game has run (LC14a).
        WorldComponent_PhobosSatellitePlans.Current?.CarryOver();
        LaunchBoard.Boats(again: true);
        Find.WindowStack.Add(new Window_LaunchControl());
        if (Seen.Wants("radio.launch-control", null, from)) Seen.Note("radio.launch-control", null, "opened from " + from, from);
    }

    /// <summary>Opened from the start-up screens' check: the whole panel.</summary>
    public static void Open() => Open("screens");

    public static bool Showing => Find.WindowStack?.WindowOfType<Window_LaunchControl>() != null;

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        // The arrows are the panel's only while the mouse is over it (the owner's card lc-s5-arrows); elsewhere the camera has them.
        preventCameraMotion = windowRect.Contains(Verse.UI.MousePositionOnUIInverted);
    }

    public override void PostClose()
    {
        base.PostClose();
        flat?.Free();
        flat = null;
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        Read();
        float y = body.y;
        // ---- One timeline, always at the top ----
        y = DrawHead(new Rect(body.x, y, body.width, KitViews.Height));
        int shown = Mathf.Clamp(timeline.Lanes.Count, 1, LanesShown);
        var lanes = new Rect(body.x, y, body.width, KitTimeLanes.HeightOf(shown));
        int span = days * GenDate.TicksPerDay;
        KitTimeLanes.Draw(lanes, timeline.Lanes, timeline.FromTick, span, laneScroll);
        ClickOnLanes(lanes, span);
        y = lanes.yMax + Gap;
        // ---- The mission chosen ----
        y = DrawChosen(new Rect(body.x, y, body.width, 3f * LineHeight + 8f)) + Gap;
        var rest = new Rect(body.x, y, body.width, body.yMax - y);
        if (!OnWorld)
        {
            // The narrow board on a colony's map (LC17): its pads only, and Plan a launch goes to the world map.
            if (Widgets.ButtonText(new Rect(rest.x, rest.y, 200f, 26f), "PhobosLaunchCtl_PlanOnWorld".Translate()))
            {
                KitViews.Choose(ViewStrip, "plan");
                CameraJumper.TryShowWorld();
            }
            DrawBoard(new Rect(rest.x, rest.y + 32f, rest.width, rest.height - 32f));
            return;
        }
        string view = KitViews.Strip(new Rect(rest.x, rest.y, rest.width, KitViews.Height), ViewStrip, Views);
        rest = new Rect(rest.x, rest.y + KitViews.Height + Gap, rest.width, rest.height - KitViews.Height - Gap);
        if (view == "plan") DrawPlan(rest);
        else if (view == "boat") DrawBoat(rest);
        else DrawBoard(rest);
    }

    void Read()
    {
        Map? only = OnWorld ? null : Find.CurrentMap;
        board.Read(only);
        Trial?.Follow();
        if (Trial is { Gone: true }) Trial = null;
        if (Strike is { Gone: true }) Strike = null;
        if (!ChosenPlace.Valid)
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && map.Parent != null)
                {
                    (ChosenPlace, placeLabel) = (map.Tile, map.Parent.LabelCap);
                    break;
                }
        if (LaunchControlFilter.Current is { } filter) timeline.Read(days, ChosenPlace, placeLabel, Trial, filter);
        if (chosen != null && WorldComponent_PhobosMissions.Current?.Missions.Contains(chosen) != true) chosen = null;
        chosen ??= timeline.Missions.FirstOrDefault();
        if (!OnWorld && Seen.Wants("radio.launch-control-narrow"))
            Seen.Note("radio.launch-control-narrow", null, board.All.Count() + " pads on " + (only?.Parent?.LabelCap ?? "?"));
    }

    /// <summary>A click on the missions' lane chooses the mission nearest it (the lanes themselves only draw); <paramref name="lane"/> is as wide as its strip.</summary>
    void ClickOnMissions(Rect lane, int span)
    {
        Event now = Event.current;
        if (now.type != EventType.MouseDown || now.button != 0 || !lane.Contains(now.mousePosition) || timeline.Missions.Count == 0) return;
        long toGame = Find.TickManager.TicksGame - Find.TickManager.TicksAbs;
        double at = timeline.FromTick + (now.mousePosition.x - lane.x) / lane.width * span;
        PhobosMission nearest = timeline.Missions.OrderBy(mission => System.Math.Abs(mission.tick + toGame - at)).First();
        if (System.Math.Abs(nearest.tick + toGame - at) > span * 0.03) return;
        chosen = nearest;
        selected = board.PlaceOf(board.All.FirstOrDefault(pad => pad.Next == nearest)?.Point);
        now.Use();
    }

    // ===== The mission chosen (LC21) =====

    float DrawChosen(Rect rect)
    {
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.03f));
        if (chosen is not { } mission)
        {
            KitText.Empty(rect, "PhobosLaunchCtl_NoMissions".Translate());
            return rect.yMax;
        }
        long now = Find.TickManager.TicksAbs;
        MissionStanding standing = mission.kind!.Worker.Look(mission);
        string? mismatch = SiloLines.Mismatch(mission);
        bool amber = mismatch != null || mission.heldSince >= 0 || standing.State is MissionPads.Missing or MissionPads.None;
        KitRows.Edge(rect, amber ? KitColours.Caution : mission.order ? KitColours.Good : KitColours.Quiet);
        string line = PlanLine(mission, now);
        var words = new Rect(rect.x + 8f, rect.y + 2f, rect.width - 76f, LineHeight);
        Widgets.Label(words, line.Truncate(words.width));
        TooltipHandler.TipRegion(words, line);
        // The missions one by one, by the keyboard's mouse too.
        int at = timeline.Missions.IndexOf(mission);
        if (timeline.Missions.Count > 1)
        {
            if (Widgets.ButtonText(new Rect(rect.xMax - 64f, rect.y + 2f, 28f, 20f), "<")) chosen = timeline.Missions[(at - 1 + timeline.Missions.Count) % timeline.Missions.Count];
            if (Widgets.ButtonText(new Rect(rect.xMax - 32f, rect.y + 2f, 28f, 20f), ">")) chosen = timeline.Missions[(at + 1) % timeline.Missions.Count];
        }
        float x = rect.x + 8f, buttons = rect.y + LineHeight + 2f;
        var strike = mission as PhobosStrikeMission;
        if (KitRows.Switch(new Rect(x, buttons, 150f, 20f), OrderWords(strike != null), mission.order, OrderTip(strike != null)))
        {
            mission.order = !mission.order;
            board.Stale();
        }
        x += 154f;
        var limit = new Rect(x, buttons, 120f, 20f);
        TooltipHandler.TipRegion(limit, "PhobosSatPlan_HoldTip".Translate());
        int least = mission.kind.Worker.LeastHoldHours;
        if (Widgets.ButtonText(limit, HoldWords(mission.kind.Worker.HoldHours(mission)))) OfferLimits(hours => mission.holdLimitHours = hours, least);
        x += 124f;
        if (strike != null) DrawChosenStrike(strike, x, buttons);
        else if (mission.hull == null)
        {
            var silo = new Rect(x, buttons, 140f, 20f);
            string which = mission.pinned is Building only ? "PhobosSatPlan_OnlySilo".Translate(SiloLines.Name(only).Named("SILO")).Resolve() : "PhobosSatPlan_AnySilo".Translate().Resolve();
            TooltipHandler.TipRegion(silo, which + "\n\n" + "PhobosSatPlan_SiloTip".Translate());
            if (Widgets.ButtonText(silo, which.Truncate(130f))) OfferSilos(mission);
            x += 144f;
        }
        List<Building> others = mismatch == null ? new List<Building>() : SiloLines.Matching(mission, SatelliteChoices.SilosInOrder());
        // One silo that holds the right satellite is named on its button ("Move to silo 4"); several are offered in a menu.
        if (others.Count == 1)
        {
            string label = "PhobosSatSilo_MoveTo".Translate(SiloLines.Name(others[0]).Named("SILO")).Resolve();
            var move = new Rect(x, buttons, 110f, 20f);
            TooltipHandler.TipRegion(move, label + "\n\n" + SiloLines.Contents(others[0]).CapitalizeFirst());
            if (Widgets.ButtonText(move, label.Truncate(100f))) KeepTo(mission, others[0]);
        }
        else if (others.Count > 1 && Widgets.ButtonText(new Rect(x, buttons, 110f, 20f), "PhobosSatSilo_MoveToOne".Translate(others.Count.Named("COUNT")).Truncate(100f)))
            Find.WindowStack.Add(new FloatMenu(others.Select(silo => new FloatMenuOption(SiloLines.MenuRow(silo, false), () => KeepTo(mission, silo))).ToList()));
        if (Widgets.ButtonText(new Rect(rect.xMax - 76f, buttons, 72f, 20f), "PhobosSatPlan_RemovePlace".Translate()))
        {
            WorldComponent_PhobosMissions.Current?.Remove(mission);
            chosen = null;
            timeline.Stale();
            board.Stale();
            return rect.yMax;
        }
        // How it stands now, with the reason in words (LC5).
        string says = mismatch ?? standing.Says;
        if (mismatch != null && others.Count == 0) says += " " + "PhobosSatSilo_NoOther".Translate().Resolve();
        if (mission.unpinnedHeld is { } held) says += " " + "PhobosSatPlan_Unpinned".Translate((mission.unpinnedPad ?? "?").Named("SILO"), held.label.Named("KIND")).Resolve();
        var state = new Rect(rect.x + 8f, rect.y + 2f * LineHeight + 4f, rect.width - 12f, LineHeight);
        if (amber) KitButtons.Reason(state, says);
        else
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(state, says.Truncate(state.width));
            TooltipHandler.TipRegion(state, says);
        }
        if (mismatch != null && Seen.Wants("radio.silo-mismatch", mission.pinned)) Seen.Note("radio.silo-mismatch", mission.pinned, mismatch);
        return rect.yMax;
    }

    /// <summary>A planned launch's line, as the planner's Plans view had it: its package, from where, its heading or slot, and when.</summary>
    static string PlanLine(PhobosMission mission, long now)
    {
        if (mission is PhobosStrikeMission strike) return StrikeLine(strike, now);
        string where = mission is PhobosOrbitMission orbit && mission.item is { } kind && PhobosSatellitePayload.Of(kind) is { } payload
            ? payload.Kind.geostationary ? Slot(orbit.slotDegrees) : "PhobosSatPlan_TrialHeading".Translate(orbit.headingDegrees.ToString("0").Named("DEGREES")).Resolve()
            : "";
        NamedArgument package = SiloLines.Package(mission.item, mission.fitted).CapitalizeFirst().Named("KIND"),
            from = (mission.pinned is Building kept ? SiloLines.NameAndPlace(kept) : mission.Place).Named("PLACE");
        float hours = (mission.tick - now) / (float)GenDate.TicksPerHour;
        return (mission.heldSince >= 0
            ? "PhobosSatPlan_PlanLineHeld".Translate(package, from, where.Named("WHERE"), Mathf.Max(0f, mission.holdLimitHours + hours).ToString("0.#").Named("HOURS"))
            : "PhobosSatPlan_PlanLine".Translate(package, from, where.Named("WHERE"), hours.ToString("0.#").Named("HOURS"))).Resolve();
    }

    static string Slot(float degrees) => degrees == 0f ? "PhobosSatPlan_SlotOver".Translate().Resolve()
        : (degrees > 0f ? "PhobosSatPlan_SlotEast" : "PhobosSatPlan_SlotWest").Translate(Mathf.Abs(degrees).ToString("0").Named("DEGREES")).Resolve();

    static string HoldWords(int hours) => (hours == 0 ? "PhobosSatPlan_HoldNot".Translate() : "PhobosSatPlan_HoldHours".Translate(hours.Named("HOURS"))).Resolve();

    /// <summary>How long a plan may be held (LC12a), offered as the rule's few steps.</summary>
    static void OfferLimits(System.Action<int> set, int least = 0) =>
        Find.WindowStack.Add(new FloatMenu(MissionRule.HoldLimits.Where(hours => hours >= least).Select(hours => new FloatMenuOption(HoldWords(hours), () => set(hours))).ToList()));

    void KeepTo(PhobosMission mission, Building? silo)
    {
        WorldComponent_PhobosSatellitePlans.Current?.KeepTo(mission, silo);
        board.Stale();
    }

    /// <summary>Which silo a plan goes from (LC8): any of its home, or one.</summary>
    void OfferSilos(PhobosMission mission)
    {
        var options = new List<FloatMenuOption> { new("PhobosSatPlan_AnySilo".Translate(), () => KeepTo(mission, null)) };
        foreach (Building silo in SatelliteChoices.SilosInOrder().Where(silo => silo.Map.Parent == mission.home))
            options.Add(new FloatMenuOption(SiloLines.MenuRow(silo, false), () => KeepTo(mission, silo)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    // ===== The pad board (LC19, LC20) =====

    void DrawBoard(Rect rect)
    {
        if (board.Groups.Count == 0)
        {
            KitText.Empty(rect, "PhobosLaunchCtl_NoPads".Translate());
            return;
        }
        KitBoardEvent did = KitBoard.Draw(rect, board.Groups, boardScroll, selected, keys: preventCameraMotion);
        if (did.Act == KitBoardAct.Nothing || board.At(did.Place) is not { } pad) return;
        selected = did.Place;
        if (pad.Next != null) chosen = pad.Next;
        if (did.Act == KitBoardAct.Jump)
        {
            // Jumped to on its map; launch control stays open and changes with the view.
            if (pad.Point.Owner is { Spawned: true } owner) CameraJumper.TryJumpAndSelect(owner);
            else CameraJumper.TryJumpAndSelect(pad.Point.Owner);
        }
    }

    // ===== Plan a launch: four steps (LC22) =====

    void DrawPlan(Rect rect)
    {
        int now = Find.TickManager.TicksGame;
        if (forStrike) Strike?.Follow();
        else if (now - needsTick >= LaunchTimeline.ReadEvery || now < needsTick)
        {
            needsTick = now;
            needs = SatelliteNeeds.Read(Trial);
            boats = SatelliteChoices.Boats();
            if (needs.Count > 0 && Seen.Wants("radio.satellite-needs"))
                Seen.Note("radio.satellite-needs", null, needs.Count + " places", null, new[] { new KeyValuePair<string, double>("places", needs.Count) });
            // A need another mod registers with the satellite kit, with a name, is a line of its own under each place (Radio 0.395.0, SK10).
            otherNeeds.Clear();
            otherCover.Clear();
            foreach (SpaceNeed need in SpaceNeeds.All)
                if (need.Label != null && need != LaunchWindows.Talk && need != LaunchWindows.Data) otherNeeds.Add(need);
            if (otherNeeds.Count > 0)
                foreach (SatelliteNeed line in needs)
                    if (line.Tile.Valid) otherCover[line] = otherNeeds.Select(need => SpaceCover.NeedOver(line.Tile, need)).ToList();
            // A home's fast downlink line, once one is shown (Radio 0.418.0, RS7).
            if (Seen.Wants("radio.fast-downlink-shown", null, "planner") && needs.FirstOrDefault(static line => line.FastDown.Length > 0) is { } fast)
                Seen.Note("radio.fast-downlink-shown", null, fast.Label + ": " + fast.FastDown, "planner");
            // Towns, aircraft and telescopes, each noted once it is seen (Radio 0.256.0).
            foreach (SatelliteNeedKind kind in new[] { SatelliteNeedKind.Town, SatelliteNeedKind.Aircraft, SatelliteNeedKind.Telescope })
                if (Seen.Wants("radio.satellite-needs-more", null, kind.ToString()) && needs.Count(line => line.Kind == kind) is > 0 and var count)
                    Seen.Note("radio.satellite-needs-more", null, count + " " + kind, kind.ToString(), new[] { new KeyValuePair<string, double>("lines", count) });
        }
        int clicked = KitSteps.List(new Rect(rect.x, rect.y, StepsWidth, rect.height), StepLabels, step, stepsScroll);
        if (clicked >= 0) step = clicked;
        Keys();
        var content = new Rect(rect.x + StepsWidth + 8f, rect.y, rect.width - StepsWidth - 8f, rect.height);
        if (step == 0) content.yMin += DrawKindChoice(content);
        if (forStrike)
        {
            DrawStrikeStep(content);
            return;
        }
        switch (step)
        {
            case 0: DrawWhatFor(content); break;
            case 1: DrawWhat(content); break;
            case 2: DrawWhere(content); break;
            default: DrawWhen(content); break;
        }
    }

    /// <summary>The keyboard, while the mouse is over the panel: Tab moves between the steps, the arrows turn and move the trial, Enter plans.</summary>
    void Keys()
    {
        Event now = Event.current;
        if (now.type != EventType.KeyDown || !preventCameraMotion) return;
        if (now.keyCode == KeyCode.Tab)
        {
            step = (step + (now.shift ? StepKeys.Length - 1 : 1)) % StepKeys.Length;
            now.Use();
            return;
        }
        if (forStrike)
        {
            StrikeKeys(now);
            return;
        }
        if (Trial is not { } trial) return;
        if (step == 2)
        {
            if (now.keyCode == KeyCode.LeftArrow) { Aim(trial, -1); now.Use(); }
            else if (now.keyCode == KeyCode.RightArrow) { Aim(trial, 1); now.Use(); }
            else if (now.keyCode == KeyCode.UpArrow) { trial.Shift(1); now.Use(); }
            else if (now.keyCode == KeyCode.DownArrow) { trial.Shift(-1); now.Use(); }
        }
        else if (step == 3 && now.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
        {
            PlanIt(trial);
            now.Use();
        }
    }

    static void Aim(TrialSatellite trial, int by)
    {
        if (trial.Geostationary) trial.Slide(by * SlotStep);
        else trial.Turn(by * TrialSatellite.HeadingStep);
    }

    // ---- 1. What for ----

    void DrawWhatFor(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosLaunchCtl_WhatForNote".Translate()) + 4f;
        if (Widgets.ButtonText(new Rect(rect.x, y, 200f, 24f), "PhobosSatPlan_AddPlace".Translate())) PickPlace();
        y += 30f;
        // A fast downlink line where a home has one (RS7), and a line for each other mod's need (SK10).
        float fastHeight = needs.Any(static line => line.FastDown.Length > 0) ? 18f : 0f;
        float Row = 2f * 20f + 8f + fastHeight + otherNeeds.Count * 18f;
        Rect view = listScroll.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = 0f;
        foreach (SatelliteNeed line in needs)
        {
            var row = new Rect(0f, at, view.width, Row - 4f);
            at += Row;
            if (!listScroll.InView(row.y, Row)) continue;
            KitRows.Row(row, (int)(row.y / Row), selected: line.Tile == ChosenPlace);
            KitRows.Edge(row, line.Short ? KitColours.Caution : KitColours.Good);
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width * 0.45f, 20f), KindLabel(line).Truncate(row.width * 0.45f));
            float x = row.x + 8f + row.width * 0.45f, wide = row.width * 0.55f - 12f;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
            {
                if (line.WantsVoice) Widgets.Label(new Rect(x, row.y + 2f, wide, 18f), Need("PhobosSatPlan_NeedVoice", line.Voice, line.VoiceGap, line.VoiceTrial));
                if (line.WantsData) Widgets.Label(new Rect(x, row.y + 20f, wide, 18f), Need("PhobosSatPlan_NeedData", line.Data, line.DataGap, line.DataTrial));
            }
            if (line.FastDown.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, line.FastMissing ? KitColours.Caution : KitColours.Quiet))
                {
                    var fastRect = new Rect(row.x + 8f, row.y + 44f, row.width - 16f, 18f);
                    Widgets.Label(fastRect, line.FastDown.Truncate(fastRect.width));
                    TooltipHandler.TipRegion(fastRect, line.FastDown);
                }
            if (otherCover.TryGetValue(line, out List<(float Covered, float Gap)>? others))
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
                    for (int k = 0; k < others.Count; k++)
                        Widgets.Label(new Rect(row.x + 8f, row.y + 44f + fastHeight + k * 18f, row.width - 16f, 18f), "PhobosSatPlan_NeedOther".Translate(otherNeeds[k].Label!().Named("NEED"),
                            (others[k].Covered * 24f).ToString("0.#").Named("HOURS"), (others[k].Gap * 24f).ToString("0.#").Named("GAP")));
            if (line.Planned is { } planned)
            {
                if (KitRows.Switch(new Rect(row.x + 8f, row.y + 22f, 56f, 18f), "PhobosSatPlan_NeedVoiceShort".Translate(), planned.voice)) planned.voice = !planned.voice;
                if (KitRows.Switch(new Rect(row.x + 68f, row.y + 22f, 56f, 18f), "PhobosSatPlan_NeedDataShort".Translate(), planned.data)) planned.data = !planned.data;
                if (Widgets.ButtonText(new Rect(row.x + 128f, row.y + 22f, 70f, 18f), "PhobosSatPlan_RemovePlace".Translate()))
                {
                    WorldComponent_PhobosSatellitePlans.Current?.Remove(planned);
                    needsTick = -99999;
                    continue;
                }
            }
            else if (line.Note.Length > 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet))
                    Widgets.Label(new Rect(row.x + 8f, row.y + 22f, row.width * 0.45f, 18f), line.Note.Truncate(row.width * 0.45f));
            if (line.Tile.Valid && Widgets.ButtonInvisible(row))
            {
                (ChosenPlace, placeLabel) = (line.Tile, line.Label);
                timeline.Stale();
            }
        }
        listScroll.End(at);
    }

    static string Need(string key, float covered, float gap, float withTrial) =>
        key.Translate((covered * 24f).ToString("0.#").Named("HOURS"), (gap * 24f).ToString("0.#").Named("GAP")).Resolve()
        + (withTrial >= 0f ? " " + "PhobosSatPlan_NeedWithTrial".Translate((withTrial * 24f).ToString("0.#").Named("HOURS")).Resolve() : "");

    /// <summary>A need's name, with what kind of need it is where that is not plain from the name.</summary>
    static string KindLabel(SatelliteNeed line) => line.Kind switch
    {
        SatelliteNeedKind.Town => "PhobosSatPlan_NeedTown".Translate(line.Label.Named("NAME")).Resolve(),
        SatelliteNeedKind.Aircraft => "PhobosSatPlan_NeedAircraft".Translate(line.Label.Named("NAME")).Resolve(),
        SatelliteNeedKind.Telescope => "PhobosSatPlan_NeedTelescopeName".Translate(line.Label.Named("NAME")).Resolve(),
        _ => line.Label,
    };

    /// <summary>Picks a tile on the world map for a planned place.</summary>
    void PickPlace()
    {
        StopBoxing();
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target =>
        {
            if (!target.Tile.Valid || !Framework.WorldMap.WorldPlaces.OnSurface(target.Tile)) return false;
            WorldComponent_PhobosSatellitePlans.Current?.Add(target.Tile);
            needsTick = -99999;
            return true;
        }, canTargetTiles: true, mouseAttachment: SatelliteTextures.Planner, closeWorldTabWhenFinished: false);
    }

    // ---- 2. What ----

    void DrawWhat(Rect rect)
    {
        float y = rect.y;
        List<Building> silos = SatelliteChoices.SilosInOrder();
        if (silos.Count == 0 && boats.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 60f), "PhobosSatPlan_TrialNoSilo".Translate());
            return;
        }
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosLaunchCtl_WhatNote".Translate()) + 4f;
        // What the homes and boats hold first, each with how many are loaded; the rest greyed.
        var loaded = new Dictionary<ThingDef, int>();
        foreach (LaunchBoardPad pad in board.All)
            if (pad.Point.Held is { } held) loaded[held] = loaded.TryGetValue(held, out int count) ? count + 1 : 1;
        List<ThingDef> kinds = SatelliteChoices.Kinds().OrderByDescending(kind => loaded.ContainsKey(kind)).ThenBy(static kind => kind.label).ToList();
        float listBottom = rect.yMax - 70f;
        Rect view = listScroll.Begin(new Rect(rect.x, y, rect.width, listBottom - y));
        for (int i = 0; i < kinds.Count; i++)
        {
            ThingDef kind = kinds[i];
            var row = new Rect(0f, i * 26f, view.width, 24f);
            if (!listScroll.InView(row.y, 26f)) continue;
            bool has = loaded.TryGetValue(kind, out int count);
            KitRows.Row(row, i, selected: Trial?.Kind == kind);
            Widgets.DrawTextureFitted(new Rect(row.x + 4f, row.y + 2f, 20f, 20f), kind.uiIcon, 1f);
            using (new TextBlock(has ? Color.white : KitColours.Dim))
            {
                Widgets.Label(new Rect(row.x + 30f, row.y + 2f, row.width * 0.55f, 22f), kind.LabelCap.Resolve().Truncate(row.width * 0.55f));
                Widgets.Label(new Rect(row.x + 30f + row.width * 0.55f, row.y + 2f, row.width * 0.45f - 34f, 22f),
                    (has ? "PhobosLaunchCtl_Loaded".Translate(count.Named("COUNT")) : "PhobosLaunchCtl_NoneLoaded".Translate()).Resolve());
            }
            if (Widgets.ButtonInvisible(row)) Choose(kind, silos);
        }
        listScroll.End(kinds.Count * 26f);
        y = listBottom + 6f;
        if (Trial is not { } trial) return;
        // From: any silo of a home, one silo, or a boat (the Trial view's menu).
        string from = "PhobosSatPlan_TrialSilo".Translate(SiloLines.From(trial).Named("PLACE")).Resolve();
        var fromButton = new Rect(rect.x, y, 240f, 26f);
        TooltipHandler.TipRegion(fromButton, from + "\n\n" + SiloLines.ContentsOf(trial, silos));
        if (Widgets.ButtonText(fromButton, from.Truncate(230f))) OfferPlaces(trial, silos);
        if (Widgets.ButtonText(new Rect(rect.xMax - 100f, y, 100f, 26f), "PhobosSatPlan_TrialClear".Translate()))
        {
            Trial = null;
            return;
        }
        // LC3: this silo would not launch it as it stands; say so beside the choice.
        if (SiloLines.TrialNote(trial, silos) is { } note) KitButtons.Reason(new Rect(rect.x, y + 30f, rect.width, 26f), note);
    }

    void Choose(ThingDef kind, List<Building> silos)
    {
        if (Trial == null)
        {
            Trial = SatelliteChoices.NewTrial(boats);
            if (Trial == null) return;
            if (Seen.Wants("radio.satellite-trial")) Seen.Note("radio.satellite-trial", null, Trial.Kind.label);
        }
        Trial.SetKind(kind);
        if (silos.FirstOrDefault(silo => silo.Map == Trial.Home && SatelliteChoices.HeldBy(silo) == kind) is { } holding && Seen.Wants("radio.silo-trial-loaded", holding))
            Seen.Note("radio.silo-trial-loaded", holding, SiloLines.Name(holding) + ": " + kind.label);
    }

    /// <summary>Where a trial may go from (LC8, LC13): any silo of a home, one silo by its number with what it holds (LC2), or a boat with a satellite in a tube.</summary>
    void OfferPlaces(TrialSatellite trial, List<Building> silos)
    {
        List<Map> homes = silos.Select(static silo => silo.Map).Distinct().ToList();
        var options = homes.Select(home => new FloatMenuOption(SiloLines.AnyAt(home).CapitalizeFirst(), () => trial.SetHome(home))).ToList();
        options.AddRange(silos.Select(silo => new FloatMenuOption(SiloLines.MenuRow(silo, homes.Count > 1), () => trial.SetSilo(silo))));
        options.AddRange(boats.Select(boat => new FloatMenuOption("PhobosSatSilo_BoatRow".Translate(boat.LabelShortCap.Named("BOAT"),
            SatelliteChoices.Aboard(boat).Select(static held => held.label).ToCommaList(useAnd: true).Named("KINDS")).Resolve(), () => trial.SetHull(boat))));
        Find.WindowStack.Add(new FloatMenu(options));
        if (silos.Count > 1 && Seen.Wants("radio.silo-menu"))
            Seen.Note("radio.silo-menu", null, string.Join("; ", silos.Select(silo => SiloLines.Name(silo) + " " + SiloLines.Contents(silo))), null,
                new[] { new KeyValuePair<string, double>("silos", silos.Count) });
    }

    bool NoTrial(Rect rect)
    {
        if (Trial != null) return false;
        KitText.Empty(new Rect(rect.x, rect.y, rect.width, 60f), "PhobosLaunchCtl_ChooseWhatFirst".Translate());
        return true;
    }

    // ---- 3. Where to ----

    void DrawWhere(Rect rect)
    {
        if (NoTrial(rect)) return;
        TrialSatellite trial = Trial!;
        float y = rect.y;
        string aim = trial.Geostationary ? Slot(trial.SlotDegrees) : "PhobosSatPlan_TrialHeading".Translate(trial.HeadingDegrees.ToString("0").Named("DEGREES")).Resolve();
        Widgets.Label(new Rect(rect.x, y + 3f, 170f, 24f), aim);
        if (Widgets.ButtonText(new Rect(rect.x + 172f, y, 32f, 24f), "-")) Aim(trial, -1);
        if (Widgets.ButtonText(new Rect(rect.x + 208f, y, 32f, 24f), "+")) Aim(trial, 1);
        // One short line that fits beside the buttons; the whole of it in its tip.
        var note = new Rect(rect.x + 248f, y + 3f, rect.width - 248f, 24f);
        NamedArgument degrees = (trial.Geostationary ? trial.SlotReachDegrees : trial.InclinationDegrees).ToString("0").Named("DEGREES");
        using (new TextBlock(KitColours.Quiet))
            Widgets.Label(note, (trial.Geostationary ? "PhobosLaunchCtl_SlotReachShort".Translate(degrees) : "PhobosLaunchCtl_InclinationShort".Translate(degrees)).Resolve());
        TooltipHandler.TipRegion(note, trial.Geostationary ? "PhobosSatPlan_SlotReach".Translate(degrees) : "PhobosSatPlan_Inclination".Translate(degrees));
        y += 30f;
        // What it gives the chosen place.
        if (needs.FirstOrDefault(line => line.Tile == ChosenPlace) is { } line)
        {
            string gives = (line.WantsVoice && line.VoiceTrial >= 0f ? "PhobosSatPlan_TrialAddsVoice".Translate(((line.VoiceTrial - line.Voice) * 24f).ToString("0.#").Named("HOURS")).Resolve() + " " : "")
                + (line.WantsData && line.DataTrial >= 0f ? "PhobosSatPlan_TrialAddsData".Translate(((line.DataTrial - line.Data) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "");
            // Nothing to say where it gives the place nothing: the lines under it then say why.
            if (gives.Length > 0)
            {
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
                    Widgets.Label(new Rect(rect.x, y, rect.width, 20f), (placeLabel + ": " + gives).Truncate(rect.width));
                y += 22f;
            }
        }
        y = DrawBestTime(new Rect(rect.x, y, rect.width, 60f), trial);
        DrawFlatMap(new Rect(rect.x, y, rect.width, rect.yMax - y), trial);
    }

    /// <summary>One best time, and the others behind a button (the owner's card lc-windows); the best heading searched on the kit's budget (LC43).</summary>
    float DrawBestTime(Rect rect, TrialSatellite trial)
    {
        float y = rect.y;
        SpaceNeed need = trial.Payload.relaysCalls ? LaunchWindows.Talk : LaunchWindows.Data;
        int stepMinutes = RadioRulesDef.Current.satelliteWindowStepMinutes;
        if (ChosenPlace.Valid && (search == null || search.Stale || searchedFor != ChosenPlace) && headingSearch is not { Working: true })
        {
            search = SpaceWindowSearch.ForWindows(trial, ChosenPlace, need, stepMinutes, OtherTimes + 1);
            searchedFor = ChosenPlace;
        }
        if (Event.current.type == EventType.Repaint)
        {
            if (headingSearch is { Working: true } && headingSearch.Run())
            {
                trial.SetHeading(headingSearch.Heading);
                if (Seen.Wants("radio.satellite-windows", null, "heading")) Seen.Note("radio.satellite-windows", null, "best heading " + trial.HeadingDegrees.ToString("0"), "heading");
            }
            else if (search is { Working: true } && search.Run())
            {
                if (search.Found.Count == 0)
                {
                    slotInView = trial.SlotInViewOf(ChosenPlace, SlotStep);
                    if (Seen.Wants("radio.satellite-windows", null, "never-in-view"))
                        Seen.Note("radio.satellite-windows", null, placeLabel + " never in view, slot offered " + (slotInView?.ToString("0") ?? "none"), "never-in-view");
                }
                else if (Seen.Wants("radio.satellite-windows")) Seen.Note("radio.satellite-windows", null, search.Found.Count + " windows for " + placeLabel);
            }
        }
        IReadOnlyList<LaunchWindow> found = search?.Found ?? new List<LaunchWindow>();
        long now = Find.TickManager.TicksAbs;
        Vector2 longLat = Find.WorldGrid.LongLatOf(ChosenPlace.Valid ? ChosenPlace : trial.FromTile);
        if (found.Count > 0)
        {
            LaunchWindow best = found[0];
            string when = "PhobosSatPlan_WindowLine".Translate(((best.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"),
                GenDate.HourOfDay(best.Tick, longLat.x).Named("HOUR"), best.CoveredHours.ToString("0.#").Named("COVERED"), best.GapHours.ToString("0.#").Named("GAP"),
                best.OwnHours.ToString("0.#").Named("OWN")).Resolve();
            // The whole width and as many lines as it needs, never cut (LC58); the buttons stand under it.
            string whole = "PhobosLaunchCtl_BestTime".Translate().Resolve() + " " + when;
            float high = Text.CalcHeight(whole, rect.width);
            Widgets.Label(new Rect(rect.x, y + 3f, rect.width, high), whole);
            y += high + 6f;
            if (Widgets.ButtonText(new Rect(rect.x, y, 110f, 22f), "PhobosSatPlan_UseWindow".Translate())) trial.SetLaunch(best.Tick);
            if (found.Count > 1 && Widgets.ButtonText(new Rect(rect.x + 114f, y, 130f, 22f), "PhobosLaunchCtl_OtherTimes".Translate()))
                Find.WindowStack.Add(new FloatMenu(found.Skip(1).Select(window => new FloatMenuOption("PhobosSatPlan_WindowLine".Translate(
                    ((window.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"), GenDate.HourOfDay(window.Tick, longLat.x).Named("HOUR"),
                    window.CoveredHours.ToString("0.#").Named("COVERED"), window.GapHours.ToString("0.#").Named("GAP"), window.OwnHours.ToString("0.#").Named("OWN")).Resolve(),
                    () => trial.SetLaunch(window.Tick))).ToList()));
        }
        // A search that has ended with nothing: the trial is never in view of the place, whenever it is launched.
        else if (ChosenPlace.Valid && search is { Working: false } && headingSearch is not { Working: true }) y = DrawNeverInView(rect, y, trial);
        else
        {
            using (new TextBlock(KitColours.Quiet))
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width, 22f), (ChosenPlace.Valid ? "PhobosLaunchCtl_Searching" : "PhobosSatPlan_WindowsPick").Translate());
            y += 26f;
        }
        if (!trial.Geostationary && ChosenPlace.Valid && Widgets.ButtonText(new Rect(rect.xMax - 180f, y, 180f, 22f), "PhobosSatPlan_BestHeading".Translate()))
            headingSearch = SpaceWindowSearch.ForHeading(trial, ChosenPlace, need, stepMinutes);
        return y + 30f;
    }

    /// <summary>Says why no launch time serves the place, and what would: the nearest slot that sees it, with a button that moves it there, or another heading.</summary>
    float DrawNeverInView(Rect rect, float y, TrialSatellite trial)
    {
        NamedArgument place = placeLabel.Named("PLACE");
        string why = !trial.Geostationary ? "PhobosLaunchCtl_NeverOnHeading".Translate(place).Resolve()
            : slotInView is { } slot ? "PhobosLaunchCtl_NeverFromSlot".Translate(place, Slot(slot).UncapitalizeFirst().Named("SLOT")).Resolve()
            : "PhobosLaunchCtl_NeverFromAnySlot".Translate(place, trial.SlotReachDegrees.ToString("0").Named("DEGREES")).Resolve();
        float high = Text.CalcHeight(why, rect.width);
        Widgets.Label(new Rect(rect.x, y + 3f, rect.width, high), why);
        y += high + 6f;
        if (trial.Geostationary && slotInView is { } to && Widgets.ButtonText(new Rect(rect.x, y, 150f, 22f), "PhobosLaunchCtl_UseSlot".Translate()))
            trial.Slide(to - trial.SlotDegrees);
        return y;
    }

    /// <summary>The flat map, a strip of the whole planet, made as it is first shown; the satellite's and the strike's third step share it.</summary>
    KitMap FlatMap => flat ??= new KitMap(2f, 640, FlatMapLayout.Strip) { FitTip = "PhobosLaunchCtl_MapFitTip".Translate() };

    void DrawFlatMap(Rect rect, TrialSatellite trial)
    {
        if (rect.height < 80f) return;
        float width = rect.width, height = Mathf.Min(rect.height, width / 2f + KitMap.FootHigh);
        KitMap flat = FlatMap;
        var whole = new Rect(rect.x, rect.y, width, height);
        if (trial.FromTile.Valid) flat.Show(new[] { trial.FromTile });
        if (LaunchControlFilter.Current is not { } filter) return;
        (IReadOnlyList<KitGlobeLine> lines, IReadOnlyList<KitGlobeMark> marks) = LaunchControlMarks.ForFlatMap(trial, ChosenPlace, filter);
        flat.Draw(whole, (inside, click) =>
        {
            flat.Lines(lines, inside);
            if (flat.Marks(marks, inside, click) is not { } mark) return false;
            KitGlobe.Select(mark);
            if (mark.Tile.Valid && needs.FirstOrDefault(line => line.Tile == mark.Tile) is { } line)
            {
                (ChosenPlace, placeLabel) = (line.Tile, line.Label);
                timeline.Stale();
            }
            return true;
        });
        if (Seen.Wants("radio.launch-control-flat-map")) Seen.Note("radio.launch-control-flat-map", null, lines.Count + " lines, " + marks.Count + " marks");
    }

    // ---- 4. When ----

    void DrawWhen(Rect rect)
    {
        if (NoTrial(rect)) return;
        TrialSatellite trial = Trial!;
        float y = rect.y;
        Widgets.Label(new Rect(rect.x, y + 3f, 200f, 24f), trial.HoursAway < 0.05f ? "PhobosSatPlan_TrialLaunchNow".Translate()
            : "PhobosSatPlan_TrialLaunchIn".Translate(trial.HoursAway.ToString("0").Named("HOURS")));
        if (Widgets.ButtonText(new Rect(rect.x + 204f, y, 32f, 24f), "-")) trial.Shift(-1);
        if (Widgets.ButtonText(new Rect(rect.x + 240f, y, 32f, 24f), "+")) trial.Shift(1);
        y += 32f;
        Widgets.Label(new Rect(rect.x, y + 3f, 200f, 24f), "PhobosLaunchCtl_HoldLabel".Translate());
        var limit = new Rect(rect.x + 204f, y, 120f, 24f);
        TooltipHandler.TipRegion(limit, "PhobosSatPlan_HoldTip".Translate());
        if (Widgets.ButtonText(limit, HoldWords(holdHours))) OfferLimits(hours => holdHours = hours);
        y += 32f;
        if (KitRows.Switch(new Rect(rect.x, y, 200f, 24f), OrderWords(false), order, OrderTip(false))) order = !order;
        y += 36f;
        var plan = new Rect(rect.x, y, 200f, 30f);
        TooltipHandler.TipRegion(plan, "PhobosLaunchCtl_PlanItTip".Translate());
        if (Widgets.ButtonText(plan, "PhobosLaunchCtl_PlanIt".Translate())) PlanIt(trial);
    }

    /// <summary>Plans the trial as it stands, at its time, with the hold limit and order chosen in this step.</summary>
    void PlanIt(TrialSatellite trial)
    {
        if (WorldComponent_PhobosSatellitePlans.Current?.Plan(trial, trial.LaunchTick) is not { } mission) return;
        mission.holdLimitHours = holdHours;
        mission.order = order;
        Messages.Message("PhobosSatPlan_Planned".Translate(trial.Kind.LabelCap.Named("KIND")), MessageTypeDefOf.TaskCompletion, false);
        chosen = mission;
        timeline.Stale();
        board.Stale();
    }
}

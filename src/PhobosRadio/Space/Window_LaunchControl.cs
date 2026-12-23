using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Plants;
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
/// <para>Since Radio 0.550.0 the steps' answers are a <see cref="LaunchDraft"/> the game keeps while it runs, so closing the panel loses none (LC78), and a
/// kind of mission may bring steps of its own (LC84; Window_LaunchControl.Other.cs).</para>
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
    const float WorldWidth = 820f, ColonyWidth = 520f, StepsWidth = 180f, LineHeight = 22f, Gap = 6f;
    /// <summary>How many lanes the timeline shows before it scrolls (authored).</summary>
    const int LanesShown = 6;
    /// <summary>How far one press moves a geostationary slot, in degrees [authored], as the planner's did.</summary>
    const float SlotStep = 5f;
    /// <summary>How many other launch times are offered behind the button.</summary>
    const int OtherTimes = 3;
    const float OrderWidth = 170f;

    static readonly string[] StepKeys = { "PhobosLaunchCtl_StepWhatFor", "PhobosLaunchCtl_StepWhat", "PhobosLaunchCtl_StepWhere", "PhobosLaunchCtl_StepWhen" };

    readonly LaunchBoard board = new();
    readonly LaunchTimeline timeline = new();
    readonly KitScroll boardScroll = new(), laneScroll = new(), stepsScroll = new(), listScroll = new();
    KitView[]? views, boatViews;
    string[]? stepLabels;
    int days = 1, needsTick = -99999, needsVersion = -1;
    KitBoardPlace? selected;
    PhobosMission? chosen;
    List<SatelliteNeed> needs = new();
    readonly List<SpaceNeed> otherNeeds = new();
    readonly Dictionary<SatelliteNeed, List<(float Covered, float Gap)>> otherCover = new();
    List<Thing> boats = new();
    KitMap? flat;
    /// <summary>The new launch being planned and every answer given in the steps: kept while the game runs, so closing the panel loses none (LC78).</summary>
    readonly LaunchDraft draft = WorldComponent_PhobosSatellitePlans.Current?.Draft ?? new LaunchDraft();

    /// <summary>The satellite being tried; null until one is started.</summary>
    public TrialSatellite? Trial { get => draft.Trial; private set => draft.Trial = value; }

    /// <summary>The place chosen in the first step, for the timeline's cover and the third step; the first home until one is picked.</summary>
    public PlanetTile ChosenPlace { get => draft.Place; private set => draft.Place = value; }

    /// <summary>Whether it stands on the world map now, the whole panel; on a colony's map it is narrow.</summary>
    public bool OnWorld => WorldRendererUtility.WorldSelected;

    Window_LaunchControl() { }

    protected override float WantedWidth => OnWorld ? WorldWidth : ColonyWidth;

    /// <summary>It stands left of the clock and runs down to the bar: the maps and the board need the height.</summary>
    protected override bool Tall => true;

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

    /// <summary>The button that opens it: on a launch point, a satellite and the passes window. Players read "Launch control". With
    /// <paramref name="guide"/>, the building whose main button it is, its corner opens that building's page of the guide.</summary>
    public static Command_Action Button(Def? guide = null) => new Phobos.Framework.Guide.Command_PhobosGuided(guide)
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
        var window = new Window_LaunchControl();
        Find.WindowStack.Add(window);
        if (window.draft.Begun && Seen.Wants("radio.launch-control-draft")) Seen.Note("radio.launch-control-draft", null, "opened again with a launch begun, at step " + (window.draft.Step + 1));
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
        ReadWords();
        bool shortPanel = body.height < ShortPanel;
        float y = body.y;
        // The answer first (LC81), then three bands, each with its heading (LC59).
        y += DrawSentence(new Rect(body.x, y, body.width, LineHeight)) + 2f;
        // ---- One timeline, always at the top ----
        y += Heading(new Rect(body.x, y, body.width, HeadingHeight), bandOrbit) + 2f;
        y = DrawHead(new Rect(body.x, y, body.width, KitViews.Height));
        y = DrawLanes(new Rect(body.x, y, body.width, 0f), days * GenDate.TicksPerDay, shortPanel) + 4f;
        // ---- The mission chosen ----
        y += Heading(new Rect(body.x, y, body.width, HeadingHeight), bandChosen) + 2f;
        y = DrawChosen(new Rect(body.x, y, body.width, 0f)) + Gap;
        var rest = new Rect(body.x, y, body.width, body.yMax - y);
        if (!OnWorld)
        {
            // The narrow board on a colony's map (LC17): its pads only, and Plan a launch goes to the world map.
            if (Widgets.ButtonText(new Rect(rest.x, rest.y, 200f, 26f), "PhobosLaunchCtl_PlanOnWorld".Translate()))
            {
                KitViews.Choose(ViewStrip, "plan");
                CameraJumper.TryShowWorld();
            }
            KeysLine(new Rect(rest.x, rest.yMax - KeysHeight, rest.width, KeysHeight), "PhobosLaunchCtl_KeysPads".Translate().Resolve());
            DrawBoard(new Rect(rest.x, rest.y + 32f, rest.width, rest.height - 32f - KeysHeight - 2f));
            return;
        }
        string view = KitViews.Strip(new Rect(rest.x, rest.y, rest.width, KitViews.Height), ViewStrip, Views);
        rest = new Rect(rest.x, rest.y + KitViews.Height + 4f, rest.width, rest.height - KitViews.Height - 4f);
        if (view == "plan")
        {
            rest.yMin += Heading(new Rect(rest.x, rest.y, rest.width, HeadingHeight), "PhobosLaunchCtl_BandNew".Translate()) + 2f;
            DrawPlan(rest);
        }
        else if (view == "boat") DrawBoat(rest);
        else
        {
            KeysLine(new Rect(rest.x, rest.yMax - KeysHeight, rest.width, KeysHeight), "PhobosLaunchCtl_KeysPads".Translate().Resolve());
            DrawBoard(new Rect(rest.x, rest.y, rest.width, rest.height - KeysHeight - 2f));
        }
    }

    void Read()
    {
        Map? only = OnWorld ? null : Find.CurrentMap;
        board.Read(only);
        Trial?.Follow();
        draft.DropGone();
        if (!ChosenPlace.Valid)
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && map.Parent != null)
                {
                    (ChosenPlace, draft.PlaceLabel) = (map.Tile, map.Parent.LabelCap);
                    break;
                }
        if (LaunchControlFilter.Current is { } filter) timeline.Read(days, ChosenPlace, draft.PlaceLabel, Trial, filter, NewLaunchTick);
        if (chosen != null && WorldComponent_PhobosMissions.Current?.Missions.Contains(chosen) != true) chosen = null;
        chosen ??= timeline.Missions.FirstOrDefault();
        if (!OnWorld && Seen.Wants("radio.launch-control-narrow"))
            Seen.Note("radio.launch-control-narrow", null, board.All.Count() + " pads on " + (only?.Parent?.LabelCap ?? "?"));
    }

    /// <summary>When the launch in the steps would go, for its mark on the timeline: only while the steps are shown; -1 with none.</summary>
    long NewLaunchTick => !OnWorld || KitViews.Chosen(ViewStrip, Views) != "plan" ? -1
        : ForStrike ? Strike is { Aimed: true } strike ? strike.LaunchTick : -1
        : Other is { } other ? other.WhyNot == null ? other.LaunchTick : -1
        : Trial?.LaunchTick ?? -1;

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
        if (chosen is not { } mission) return rect.y + KitText.Empty(new Rect(rect.x, rect.y, rect.width, 2f * LineHeight), "PhobosLaunchCtl_NoMissions".Translate());
        long now = Find.TickManager.TicksAbs;
        MissionStanding standing = mission.kind!.Worker.Look(mission);
        string? mismatch = SiloLines.Mismatch(mission);
        bool amber = mismatch != null || mission.heldSince >= 0 || standing.State is MissionPads.Missing or MissionPads.None;
        // How it stands now, with the reason in words (LC5).
        List<Building> others = mismatch == null ? new List<Building>() : SiloLines.Matching(mission, SatelliteChoices.SilosInOrder());
        string says = mismatch ?? standing.Says;
        if (mismatch != null && others.Count == 0) says += " " + "PhobosSatSilo_NoOther".Translate().Resolve();
        if (mission.unpinnedHeld is { } held) says += " " + "PhobosSatPlan_Unpinned".Translate((mission.unpinnedPad ?? "?").Named("SILO"), held.label.Named("KIND")).Resolve();
        // Both lines take as many lines as they need, so no figure in them is ever cut (LC70).
        string line = PlanLine(mission, now);
        var words = new Rect(rect.x + 8f, rect.y + 2f, rect.width - (timeline.Missions.Count > 1 ? 76f : 12f), 0f);
        words.height = Mathf.Max(KitViews.Height, Text.CalcHeight(line, words.width));
        float saysHigh = Text.CalcHeight(says, rect.width - 12f);
        // Its buttons, as tall as the kit's (LC77), on to a further line where one is full.
        var strike = mission as PhobosStrikeMission;
        Faction? war = strike is { warAccepted: false } ? MissileOrders.WouldStartWar(PhobosLaunchLoadExtension.Of(strike.item), strike.target) : null;
        wides.Clear();
        wides.Add(OrderWidth);
        wides.Add(120f);
        if (mission.hull == null) wides.Add(140f);
        if (others.Count > 0) wides.Add(110f);
        if (war != null) wides.Add(110f);
        wides.Add(72f);
        float buttonsHigh = Flow(rect.x + 8f, words.yMax + 2f, rect.width - 12f);
        rect.height = words.height + 2f + buttonsHigh + 4f + saysHigh + 6f;
        Widgets.DrawBoxSolid(rect, new Color(1f, 1f, 1f, 0.03f));
        KitRows.Edge(rect, amber ? KitColours.Caution : mission.order ? KitColours.Good : KitColours.Quiet);
        Widgets.Label(words, line);
        // The missions one by one, by the keyboard's mouse too.
        int at = timeline.Missions.IndexOf(mission);
        if (timeline.Missions.Count > 1)
        {
            if (Widgets.ButtonText(new Rect(rect.xMax - 64f, rect.y + 2f, 28f, KitViews.Height), "<")) StepTo(at - 1);
            if (Widgets.ButtonText(new Rect(rect.xMax - 32f, rect.y + 2f, 28f, KitViews.Height), ">")) StepTo(at + 1);
        }
        int next = 0;
        if (OrderSwitch(flowed[next++], mission.order, strike != null))
        {
            mission.order = !mission.order;
            board.Stale();
        }
        Rect limit = flowed[next++];
        LaunchTerms.TipOn(limit, LaunchTerms.HoldWord);
        int least = mission.kind.Worker.LeastHoldHours;
        if (Widgets.ButtonText(limit, HoldWords(mission.kind.Worker.HoldHours(mission)))) OfferLimits(hours => mission.holdLimitHours = hours, least);
        if (mission.hull == null && mission is not PhobosOrbitMission) DrawChosenSilo(mission, flowed[next++]);
        else if (mission.hull == null)
        {
            Rect silo = flowed[next++];
            string which = mission.pinned is Building only ? "PhobosSatPlan_OnlySilo".Translate(SiloLines.Name(only).Named("SILO")).Resolve() : "PhobosSatPlan_AnySilo".Translate().Resolve();
            TooltipHandler.TipRegion(silo, which + "\n\n" + "PhobosSatPlan_SiloTip".Translate());
            if (Widgets.ButtonText(silo, which.Truncate(130f))) OfferSilos(mission);
        }
        Rect move = others.Count > 0 ? flowed[next++] : default;
        // One silo that holds the right satellite is named on its button ("Move to silo 4"); several are offered in a menu.
        if (others.Count == 1)
        {
            string label = "PhobosSatSilo_MoveTo".Translate(SiloLines.Name(others[0]).Named("SILO")).Resolve();
            TooltipHandler.TipRegion(move, label + "\n\n" + SiloLines.Contents(others[0]).CapitalizeFirst());
            if (Widgets.ButtonText(move, label.Truncate(100f))) KeepTo(mission, others[0]);
        }
        else if (others.Count > 1 && Widgets.ButtonText(move, "PhobosSatSilo_MoveToOne".Translate(others.Count.Named("COUNT")).Truncate(100f)))
            Find.WindowStack.Add(new FloatMenu(others.Select(silo => new FloatMenuOption(SiloLines.MenuRow(silo, false), () => KeepTo(mission, silo))).ToList()));
        if (strike != null && war != null) DrawAgree(strike, war, flowed[next++]);
        if (Widgets.ButtonText(flowed[next], "PhobosSatPlan_RemovePlace".Translate()))
        {
            WorldComponent_PhobosMissions.Current?.Remove(mission);
            chosen = null;
            timeline.Stale();
            board.Stale();
            return rect.yMax;
        }
        Words(new Rect(rect.x + 8f, words.yMax + 2f + buttonsHigh + 4f, rect.width - 12f, saysHigh), says, amber ? KitColours.Caution : KitColours.Quiet);
        if (mismatch != null && Seen.Wants("radio.silo-mismatch", mission.pinned)) Seen.Note("radio.silo-mismatch", mission.pinned, mismatch);
        return rect.yMax;
    }

    /// <summary>Goes to another planned launch, round from the last to the first.</summary>
    void StepTo(int at)
    {
        chosen = timeline.Missions[(at + timeline.Missions.Count) % timeline.Missions.Count];
        if (Seen.Wants("radio.launch-control-step")) Seen.Note("radio.launch-control-step", null, "stepped to planned launch " + (timeline.Missions.IndexOf(chosen) + 1));
    }

    /// <summary>A planned launch's line, as the planner's Plans view had it: its package, from where, its heading or slot, and when.</summary>
    static string PlanLine(PhobosMission mission, long now)
    {
        if (mission is PhobosStrikeMission strike) return StrikeLine(strike, now);
        // Another kind of mission says its own (LC84).
        if (mission is not PhobosOrbitMission orbit) return mission.kind!.Worker.Line(mission);
        string where = mission.item is { } kind && PhobosSatellitePayload.Of(kind) is { } payload
            ? payload.Kind.geostationary ? Slot(orbit.slotDegrees) : "PhobosSatPlan_TrialHeading".Translate(orbit.headingDegrees.ToString("0").Named("DEGREES")).Resolve()
            : "";
        NamedArgument package = SiloLines.Package(mission.item, mission.fitted).CapitalizeFirst().Named("KIND"),
            from = (mission.pinned is Building kept ? SiloLines.NameAndPlace(kept) : mission.Place).Named("PLACE");
        float hours = (mission.tick - now) / (float)GenDate.TicksPerHour;
        NamedArgument at = where.UncapitalizeFirst().Named("WHERE");
        return mission.heldSince >= 0
            ? LaunchTerms.PlanLineHeld(package, from, at, Mathf.Max(0f, mission.holdLimitHours + hours).ToString("0.#").Named("HOURS"))
            : LaunchTerms.PlanLine(package, from, at, hours.ToString("0.#").Named("HOURS"));
    }

    static string Slot(float degrees) => degrees == 0f ? "PhobosSatPlan_SlotOver".Translate().Resolve()
        : (degrees > 0f ? "PhobosSatPlan_SlotEast" : "PhobosSatPlan_SlotWest").Translate(Mathf.Abs(degrees).ToString("0").Named("DEGREES")).Resolve();

    static string HoldWords(int hours) => LaunchTerms.Hold(hours);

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
        DrawUnload(new Rect(rect.x, rect.yMax - UnloadHeight, rect.width, UnloadHeight));
        rect.yMax -= UnloadHeight + Gap;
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

    const float UnloadHeight = 26f, UnloadButton = 170f;

    /// <summary>Under the board, for the pad chosen on it: its name, and a button each to take out what it holds and to unload its fuel. A pad whose launches take no
    /// fuel has no second button (gear it lacks).</summary>
    void DrawUnload(Rect rect)
    {
        if (board.At(selected) is not { } pad)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(rect, "PhobosLaunchCtl_UnloadChoose".Translate());
            return;
        }
        IPhobosLaunchPoint point = pad.Point;
        float x = rect.xMax;
        if (point.Owner.TryGetComp<CompPhobosLaunchPropellant>() is { } fuel)
        {
            x -= UnloadButton;
            var at = new Rect(x, rect.y, UnloadButton, rect.height);
            string label = "PhobosLaunchCtl_UnloadFuel".Translate();
            if (fuel.UnloadRefusal is { } why) KitRows.Unusable(at, label, why);
            else if (KitRows.Switch(at, label, fuel.Unloading, CompPhobosLaunchPropellant.UnloadTip))
            {
                fuel.SwitchUnloading();
                board.Stale();
            }
            x -= Gap;
        }
        x -= UnloadButton;
        var load = new Rect(x, rect.y, UnloadButton, rect.height);
        string take = (point is CompSatelliteSilo ? "PhobosLaunchCtl_UnloadSatellite" : "PhobosLaunchCtl_UnloadLoad").Translate();
        if (LaunchPoints.TakeOutRefusal(point) is { } refused) KitRows.Unusable(load, take, refused);
        else
        {
            TooltipHandler.TipRegion(load, "PhobosLaunchCtl_UnloadTip".Translate(SiloLines.Package(point.Held, point.HeldParts).Named("LOAD"), point.PadName.Named("PAD")));
            if (Widgets.ButtonText(load, take))
            {
                LaunchPoints.TakeOut(point);
                board.Stale();
            }
        }
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.white))
        {
            var name = new Rect(rect.x, rect.y, x - Gap - rect.x, rect.height);
            string whole = point.PadName.CapitalizeFirst(), shown = whole.Truncate(name.width);
            Widgets.Label(name, shown);
            if (shown != whole) TooltipHandler.TipRegion(name, whole);
        }
    }

    // ===== Plan a launch: four steps (LC22) =====

    void DrawPlan(Rect rect)
    {
        int now = Find.TickManager.TicksGame;
        if (ForStrike) Strike?.Follow();
        // Again where the launch being planned changed too, so its figures are for the time set, even while the game is paused (LC66).
        else if (now - needsTick >= LaunchTimeline.ReadEvery || now < needsTick || needsVersion != (Trial?.Version ?? -1))
        {
            (needsTick, needsVersion) = (now, Trial?.Version ?? -1);
            rowHeights.Clear();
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
        Other?.Follow();
        // In every step, so a new launch takes its best time before the player comes to When (LC67).
        if (draft.Kind == null && Trial is { } trying) RunSearch(trying);
        int clicked = KitSteps.List(new Rect(rect.x, rect.y, StepsWidth, rect.height), steps, draft.Step, stepsScroll);
        if (clicked >= 0) draft.Step = clicked;
        Keys();
        Rect content = DrawFoot(new Rect(rect.x + StepsWidth + 8f, rect.y, rect.width - StepsWidth - 8f, rect.height));
        content.yMin += DrawPlanned(content);
        if (draft.Step == 0) content.yMin += DrawKindChoice(content);
        if (ForStrike)
        {
            DrawStrikeStep(content);
            return;
        }
        if (Other is { } other)
        {
            DrawOtherStep(content, other);
            return;
        }
        switch (draft.Step)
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
            draft.Step = (draft.Step + (now.shift ? StepKeys.Length - 1 : 1)) % StepKeys.Length;
            now.Use();
            return;
        }
        if (ForStrike)
        {
            StrikeKeys(now);
            return;
        }
        if (Other is { } other)
        {
            OtherKeys(now, other);
            return;
        }
        if (Trial is not { } trial) return;
        if (draft.Step == 2)
        {
            if (now.keyCode == KeyCode.LeftArrow) { Aim(trial, -1); now.Use(); }
            else if (now.keyCode == KeyCode.RightArrow) { Aim(trial, 1); now.Use(); }
            else if (now.keyCode == KeyCode.UpArrow) { MoveTime(trial, 1); now.Use(); }
            else if (now.keyCode == KeyCode.DownArrow) { MoveTime(trial, -1); now.Use(); }
        }
        else if (draft.Step == 3 && now.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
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

    const float NeedLine = 18f, NameLine = 22f, NeedLabelWidth = 96f;
    /// <summary>How tall each place's row is, kept until the needs are read again.</summary>
    readonly Dictionary<SatelliteNeed, float> rowHeights = new();

    /// <summary>A row's height: its name, its note, a line for each need (LC70: none shares one), its fast downlink, and a planned place's buttons.</summary>
    float RowHeight(SatelliteNeed line, float width)
    {
        if (rowHeights.TryGetValue(line, out float known)) return known;
        float high = NameLine + 6f + ((line.WantsVoice ? 1 : 0) + (line.WantsData ? 1 : 0)) * NeedLine;
        if (otherCover.TryGetValue(line, out List<(float Covered, float Gap)>? others)) high += others.Count * NeedLine;
        using (new TextBlock(GameFont.Tiny))
        {
            if (line.Note.Length > 0) high += Text.CalcHeight(line.Note, width - 16f);
            if (line.FastDown.Length > 0) high += Text.CalcHeight(line.FastDown, width - 16f);
        }
        if (line.Planned != null) high += KitViews.Height + 4f;
        return rowHeights[line] = high;
    }

    void DrawWhatFor(Rect rect)
    {
        float y = rect.y;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 60f), "PhobosLaunchCtl_WhatForNote".Translate(), GameFont.Tiny) + 4f;
        if (Widgets.ButtonText(new Rect(rect.x, y, 200f, 24f), "PhobosSatPlan_AddPlace".Translate())) PickPlace();
        y += 28f;
        if (needs.Count == 0)
        {
            KitText.Empty(new Rect(rect.x, y, rect.width, 60f), "PhobosLaunchCtl_NoPlaces".Translate());
            return;
        }
        // The two columns' heads (LC71): what each place has now, and what it would have with the launch being planned.
        float list = rect.width - GenUI.ScrollBarWidth, nowAt = 8f + NeedLabelWidth, withAt = nowAt + (list - nowAt) * 0.62f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, KitColours.Quiet))
        {
            Widgets.Label(new Rect(rect.x + nowAt, y, withAt - nowAt, NeedLine), "PhobosLaunchCtl_ColumnNow".Translate());
            if (Trial != null)
            {
                var head = new Rect(rect.x + withAt, y, list - withAt, NeedLine);
                Widgets.Label(head, LaunchTerms.WithLaunch);
                LaunchTerms.TipOn(head, LaunchTerms.ThisLaunchWord);
            }
        }
        y += NeedLine + 2f;
        Rect view = listScroll.Begin(new Rect(rect.x, y, rect.width, rect.yMax - y));
        float at = 0f;
        int index = 0;
        foreach (SatelliteNeed line in needs)
        {
            float high = RowHeight(line, list);
            var row = new Rect(0f, at, view.width, high);
            at += high + 4f;
            index++;
            if (!listScroll.InView(row.y, high)) continue;
            KitRows.Row(row, index, selected: line.Tile == ChosenPlace);
            KitRows.Edge(row, line.Short ? KitColours.Caution : KitColours.Good);
            // The edge's colour in words too (LC76): amber and green are the pair most often mistaken for each other.
            string enough = (line.Short ? "PhobosLaunchCtl_NeedShort" : "PhobosLaunchCtl_NeedMet").Translate();
            float said;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, line.Short ? KitColours.Caution : KitColours.Good))
            {
                said = Text.CalcSize(enough).x + 8f;
                Widgets.Label(new Rect(row.xMax - said - 8f, row.y + 2f, said, NameLine), enough);
            }
            Widgets.Label(new Rect(row.x + 8f, row.y + 2f, row.width - 20f - said, NameLine), KindLabel(line).Truncate(row.width - 20f - said));
            float down = row.y + NameLine;
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
            {
                if (line.Note.Length > 0) down += Words(new Rect(row.x + 8f, down, list - 16f, 0f), line.Note, KitColours.Quiet);
                if (line.WantsVoice) Figures("PhobosSatPlan_NeedVoiceShort".Translate(), line.Voice, line.VoiceGap, line.VoiceTrial, "PhobosLaunchCtl_TalkTip".Translate());
                if (line.WantsData) Figures("PhobosSatPlan_NeedDataShort".Translate(), line.Data, line.DataGap, line.DataTrial, "PhobosLaunchCtl_DataTip".Translate());
                if (otherCover.TryGetValue(line, out List<(float Covered, float Gap)>? others))
                    for (int k = 0; k < others.Count; k++)
                        Figures(otherNeeds[k].Label!(), others[k].Covered, others[k].Gap, -1f, otherNeeds[k] == LaunchWindows.Pictures ? "PhobosLaunchCtl_PicturesTip".Translate().Resolve() : null);
                if (line.FastDown.Length > 0) down += Words(new Rect(row.x + 8f, down, list - 16f, 0f), line.FastDown, line.FastMissing ? KitColours.Caution : KitColours.Quiet);
            }
            if (line.Planned is { } planned)
            {
                if (KitRows.Switch(new Rect(row.x + 8f, down + 2f, 72f, KitViews.Height), "PhobosSatPlan_NeedVoiceShort".Translate(), planned.voice)) planned.voice = !planned.voice;
                if (KitRows.Switch(new Rect(row.x + 84f, down + 2f, 72f, KitViews.Height), "PhobosSatPlan_NeedDataShort".Translate(), planned.data)) planned.data = !planned.data;
                if (Widgets.ButtonText(new Rect(row.x + 160f, down + 2f, 80f, KitViews.Height), "PhobosSatPlan_RemovePlace".Translate()))
                {
                    WorldComponent_PhobosSatellitePlans.Current?.Remove(planned);
                    needsTick = -99999;
                    continue;
                }
            }
            if (line.Tile.Valid && Widgets.ButtonInvisible(row))
            {
                (ChosenPlace, draft.PlaceLabel) = (line.Tile, line.Label);
                timeline.Stale();
            }

            // One need on a line of its own: its name, what it has now, and with the launch (LC70, LC71); its tip says what the hours are for (LC79).
            void Figures(string label, float covered, float gap, float with, string? tip)
            {
                Widgets.Label(new Rect(row.x + 8f, down, NeedLabelWidth - 4f, NeedLine), label.Truncate(NeedLabelWidth - 4f));
                Widgets.Label(new Rect(row.x + nowAt, down, withAt - nowAt, NeedLine), "PhobosLaunchCtl_NeedNow".Translate((covered * 24f).ToString("0.#").Named("HOURS"), (gap * 24f).ToString("0.#").Named("GAP")));
                if (with >= 0f) Widgets.Label(new Rect(row.x + withAt, down, list - withAt, NeedLine), "PhobosLaunchCtl_NeedWith".Translate((with * 24f).ToString("0.#").Named("HOURS")));
                LaunchTerms.TipOn(new Rect(row.x + 8f, down, list - 16f, NeedLine), LaunchTerms.LongestGapWord, tip);
                down += NeedLine;
            }
        }
        listScroll.End(at);
        if (Seen.Wants("radio.launch-control-reading", null, "columns")) Seen.Note("radio.launch-control-reading", null, needs.Count + " places in columns", "columns");
    }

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
        float listBottom = rect.yMax - 70f;
        DrawLoads(new Rect(rect.x, y, rect.width, listBottom - y), SatelliteChoices.Kinds(), Loaded(static _ => true), Trial?.Kind, kind => Choose(kind, silos));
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
            // A new launch takes the best time by itself until the player moves it (LC67).
            draft.TimeMoved = false;
            draft.TakenFrom = draft.Search = null;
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
        var aim = new Rect(rect.x, y + 3f, 170f, 24f);
        Widgets.Label(aim, AimWords(trial));
        LaunchTerms.TipOn(aim, trial.Geostationary ? LaunchTerms.SlotWord : LaunchTerms.HeadingWord, trial.Geostationary ? Reach(trial) : null);
        if (Widgets.ButtonText(new Rect(rect.x + 172f, y, 32f, 24f), "-")) Aim(trial, -1);
        if (Widgets.ButtonText(new Rect(rect.x + 208f, y, 32f, 24f), "+")) Aim(trial, 1);
        // One short line that fits beside the buttons; what it means in its tip. Plain words leave the inclination out (LC83): the heading is the choice.
        var note = new Rect(rect.x + 248f, y + 3f, rect.width - 248f, 24f);
        if (trial.Geostationary)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(note, "PhobosLaunchCtl_SlotReachShort".Translate(trial.SlotReachDegrees.ToString("0").Named("DEGREES")));
            LaunchTerms.TipOn(note, LaunchTerms.SlotWord, Reach(trial));
        }
        else if (!LaunchTerms.Plainly)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(note, "PhobosLaunchCtl_InclinationShort".Translate(trial.InclinationDegrees.ToString("0").Named("DEGREES")));
            LaunchTerms.TipOn(note, LaunchTerms.InclinationWord);
        }
        y += 30f;
        // What it gives the chosen place at the time set, and why where it gives nothing (LC66, LC79).
        y += DrawGives(new Rect(rect.x, y, rect.width, 0f), trial);
        y = DrawBestTime(new Rect(rect.x, y, rect.width, 60f), trial);
        DrawFlatMap(new Rect(rect.x, y, rect.width, rect.yMax - y), trial);
    }

    static string Reach(TrialSatellite trial) => "PhobosSatPlan_SlotReach".Translate(trial.SlotReachDegrees.ToString("0").Named("DEGREES")).Resolve();

    /// <summary>The searches for the best times and the best heading, on the kit's budget (LC43), worked in every step so that a new launch takes the best
    /// time by itself (LC67). Asked for again where the place or the aim changed, or the best time has gone by; never for a change of the time alone.</summary>
    void RunSearch(TrialSatellite trial)
    {
        SpaceNeed need = NeedOf(trial);
        int stepMinutes = RadioRulesDef.Current.satelliteWindowStepMinutes;
        bool gone = draft.Search is { Working: false, Found.Count: > 0 } done && done.Found[0].Tick < Find.TickManager.TicksAbs;
        if (ChosenPlace.Valid && (draft.Search == null || gone || draft.Search.Stale && trial.Version != draft.TimeOnlyVersion || draft.SearchedFor != ChosenPlace) && draft.HeadingSearch is not { Working: true })
        {
            draft.Search = SpaceWindowSearch.ForWindows(trial, ChosenPlace, need, stepMinutes, OtherTimes + 1);
            (draft.SearchedFor, draft.SlotInView) = (ChosenPlace, null);
        }
        if (Event.current.type != EventType.Repaint) return;
        if (draft.HeadingSearch is { Working: true })
        {
            if (!draft.HeadingSearch.Run()) return;
            trial.SetHeading(draft.HeadingSearch.Heading);
            if (Seen.Wants("radio.satellite-windows", null, "heading")) Seen.Note("radio.satellite-windows", null, "best heading " + trial.HeadingDegrees.ToString("0"), "heading");
        }
        else if (draft.Search is { Working: true } && draft.Search.Run())
        {
            if (draft.Search.Found.Count == 0)
            {
                draft.SlotInView = trial.SlotInViewOf(ChosenPlace, SlotStep);
                if (Seen.Wants("radio.satellite-windows", null, "never-in-view"))
                    Seen.Note("radio.satellite-windows", null, draft.PlaceLabel + " never in view, slot offered " + (draft.SlotInView?.ToString("0") ?? "none"), "never-in-view");
            }
            else if (Seen.Wants("radio.satellite-windows")) Seen.Note("radio.satellite-windows", null, draft.Search.Found.Count + " windows for " + draft.PlaceLabel);
        }
        if (!draft.TimeMoved && BestFound is { } best && draft.TakenFrom != draft.Search)
        {
            draft.TakenFrom = draft.Search;
            TakeTime(trial, best.Tick, best: true);
            if (Seen.Wants("radio.launch-control-reading", null, "best-taken")) Seen.Note("radio.launch-control-reading", null, "best time taken for " + draft.PlaceLabel, "best-taken");
        }
    }

    static SpaceNeed NeedOf(TrialSatellite trial) => trial.Payload.relaysCalls ? LaunchWindows.Talk : LaunchWindows.Data;

    /// <summary>One best time, and the others behind a button (the owner's card lc-windows).</summary>
    float DrawBestTime(Rect rect, TrialSatellite trial)
    {
        float y = rect.y;
        IReadOnlyList<LaunchWindow> found = draft.Search?.Found ?? new List<LaunchWindow>();
        long now = Find.TickManager.TicksAbs;
        Vector2 longLat = Find.WorldGrid.LongLatOf(ChosenPlace.Valid ? ChosenPlace : trial.FromTile);
        if (found.Count > 0)
        {
            LaunchWindow best = found[0];
            string when = "PhobosSatPlan_WindowLine".Translate(((best.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"),
                GenDate.HourOfDay(best.Tick, longLat.x).Named("HOUR"), best.CoveredHours.ToString("0.#").Named("COVERED"), best.GapHours.ToString("0.#").Named("GAP"),
                best.OwnHours.ToString("0.#").Named("OWN")).Resolve();
            // The whole width and as many lines as it needs, never cut (LC58); the buttons stand under it.
            string whole = LaunchTerms.BestTime + " " + when;
            float high = Text.CalcHeight(whole, rect.width);
            var line = new Rect(rect.x, y + 3f, rect.width, high);
            Widgets.Label(line, whole);
            LaunchTerms.TipOn(line, LaunchTerms.BestTimeWord);
            y += high + 6f;
            if (Widgets.ButtonText(new Rect(rect.x, y, 110f, KitViews.Height), "PhobosSatPlan_UseWindow".Translate())) TakeTime(trial, best.Tick, best: true);
            if (found.Count > 1 && Widgets.ButtonText(new Rect(rect.x + 114f, y, 130f, KitViews.Height), "PhobosLaunchCtl_OtherTimes".Translate()))
                Find.WindowStack.Add(new FloatMenu(found.Skip(1).Select(window => new FloatMenuOption("PhobosSatPlan_WindowLine".Translate(
                    ((window.Tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS"), GenDate.HourOfDay(window.Tick, longLat.x).Named("HOUR"),
                    window.CoveredHours.ToString("0.#").Named("COVERED"), window.GapHours.ToString("0.#").Named("GAP"), window.OwnHours.ToString("0.#").Named("OWN")).Resolve(),
                    () => TakeTime(trial, window.Tick, best: false))).ToList()));
        }
        // A search that has ended with nothing: the trial is never in view of the place, whenever it is launched.
        else if (ChosenPlace.Valid && draft.Search is { Working: false } && draft.HeadingSearch is not { Working: true }) y = DrawNeverInView(rect, y, trial);
        else
        {
            using (new TextBlock(KitColours.Quiet))
                Widgets.Label(new Rect(rect.x, y + 3f, rect.width, 22f), (ChosenPlace.Valid ? "PhobosLaunchCtl_Searching" : "PhobosSatPlan_WindowsPick").Translate());
            y += 26f;
        }
        if (!trial.Geostationary && ChosenPlace.Valid && Widgets.ButtonText(new Rect(rect.xMax - 180f, y, 180f, KitViews.Height), "PhobosSatPlan_BestHeading".Translate()))
            draft.HeadingSearch = SpaceWindowSearch.ForHeading(trial, ChosenPlace, NeedOf(trial), RadioRulesDef.Current.satelliteWindowStepMinutes);
        return y + 30f;
    }

    /// <summary>Says why no launch time serves the place, and what would: the nearest slot that sees it, with a button that moves it there, or another heading.</summary>
    float DrawNeverInView(Rect rect, float y, TrialSatellite trial)
    {
        NamedArgument place = draft.PlaceLabel.Named("PLACE");
        string why = !trial.Geostationary ? "PhobosLaunchCtl_NeverOnHeading".Translate(place).Resolve()
            : draft.SlotInView is { } slot ? "PhobosLaunchCtl_NeverFromSlot".Translate(place, Slot(slot).UncapitalizeFirst().Named("SLOT"), LaunchTerms.Slot.Named("POSITION")).Resolve()
            : "PhobosLaunchCtl_NeverFromAnySlot".Translate(place, trial.SlotReachDegrees.ToString("0").Named("DEGREES"), LaunchTerms.Slot.Named("POSITION")).Resolve();
        float high = Text.CalcHeight(why, rect.width);
        Widgets.Label(new Rect(rect.x, y + 3f, rect.width, high), why);
        y += high + 6f;
        if (trial.Geostationary && draft.SlotInView is { } to && Widgets.ButtonText(new Rect(rect.x, y, 150f, KitViews.Height), "PhobosLaunchCtl_UseSlot".Translate()))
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
                (ChosenPlace, draft.PlaceLabel) = (line.Tile, line.Label);
                timeline.Stale();
            }
            return true;
        }, legend: foot => MapKey(foot, flatKey));
        if (Seen.Wants("radio.launch-control-marks", null, "flat map") && marks.Any(static mark => mark.Face != null)) Seen.Note("radio.launch-control-marks", null, "kinds marked on the flat map", "flat map");
        if (Seen.Wants("radio.launch-control-flat-map")) Seen.Note("radio.launch-control-flat-map", null, lines.Count + " lines, " + marks.Count + " marks");
    }

    // ---- 4. When ----

    void DrawWhen(Rect rect)
    {
        if (NoTrial(rect)) return;
        TrialSatellite trial = Trial!;
        float y = rect.y;
        // The whole plan in words first (LC63).
        y += Words(new Rect(rect.x, y, rect.width, 0f), TrialSentence(trial), Color.white) + 8f;
        y += DrawTimeRow(new Rect(rect.x, y, rect.width, KitViews.Height), trial.HoursAway, by => MoveTime(trial, by)) + 4f;
        y += DrawTimeOrigin(new Rect(rect.x, y, rect.width, 22f), trial) + 4f;
        y += DrawHoldRow(new Rect(rect.x, y, rect.width, KitViews.Height), null) + 8f;
        if (OrderSwitch(new Rect(rect.x, y, 200f, KitViews.Height), draft.Order, false)) draft.Order = !draft.Order;
        y += 36f;
        var plan = new Rect(rect.x, y, 200f, 30f);
        TooltipHandler.TipRegion(plan, "PhobosLaunchCtl_PlanItTip".Translate());
        if (Widgets.ButtonText(plan, "PhobosLaunchCtl_PlanIt".Translate())) PlanIt(trial);
    }

    /// <summary>Plans the trial as it stands, at its time, with the hold limit and order chosen in this step.</summary>
    void PlanIt(TrialSatellite trial)
    {
        if (WorldComponent_PhobosSatellitePlans.Current?.Plan(trial, trial.LaunchTick) is not { } mission) return;
        mission.holdLimitHours = draft.HoldHours;
        mission.order = draft.Order;
        Messages.Message("PhobosSatPlan_Planned".Translate(trial.Kind.LabelCap.Named("KIND")), MessageTypeDefOf.TaskCompletion, false);
        chosen = mission;
        NotePlanned(trial, trial.Version);
        timeline.Stale();
        board.Stale();
    }
}

using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>
/// Draws a run laid out (AR4, AR5; docs/development/aircraft-attack-runs.md): the way onto the line, the lead-in with marks moving her way,
/// the bar where the weapon leaves, the cells the rounds land on, the walls and roofs that stop them, the run-out, and our own in it.
/// <b>It draws the layout the order and the firing are worked out from</b> (<see cref="RunLayout"/>), never figures of its own. Colour is
/// never the only sign: a refused run has every cell crossed, a wall carries a bar, a roof a stroke, and our own are outlined.
/// </summary>
[StaticConstructorOnStartup]
public static class AttackRunDrawing
{
    static readonly Color Pending = Color.white, Fired = new(0.55f, 0.55f, 0.55f), Stopped = new(1f, 0.6f, 0.2f), Refused = new(1f, 0.25f, 0.2f),
        Ours = new(1f, 0.92f, 0.2f);
    static readonly List<IntVec3> some = new(), others = new();

    static float Y => AltitudeLayer.MetaOverlays.AltitudeFor();

    static Vector3 At(FlightPose pose) => new((float)pose.X, Y, (float)pose.Z);

    static void Line(FlightPose a, FlightPose b, SimpleColor colour, float width = 0.15f) => GenDraw.DrawLineBetween(At(a), At(b), colour, width);

    /// <summary>A pose turned to point across the line it lies on.</summary>
    static FlightPose Across(FlightPose pose) => new(pose.X, pose.Z, pose.Heading + 90);

    /// <summary>Draws the layout. <paramref name="alongNow"/> is how far along the way she is (0 before it is ordered); rounds below
    /// <paramref name="firedOrHeld"/> are drawn as gone.</summary>
    public static void Draw(RunLayout layout, Map map, double alongNow = 0, int firedOrHeld = 0)
    {
        PhobosAttackRunKindDef kind = layout.Kind;
        bool refused = layout.Refusal != null;
        SimpleColor way = refused ? SimpleColor.Red : SimpleColor.White;
        RunPath path = layout.Path;

        // The way onto the line, from where she is on it now.
        FlightPose before = path.At(Math.Max(0, alongNow));
        for (double s = Math.Max(0, alongNow) + 1.5; s < path.Length; s += 1.5)
        {
            FlightPose next = path.At(s);
            Line(before, next, way, 0.1f);
            before = next;
        }
        FlightPose joined = path.At(path.Length);
        Line(before, joined, way, 0.1f);
        // Where she joins: a short bar across her path.
        Line(Across(joined).Ahead(-1), Across(joined).Ahead(1), way);

        // The lead-in, with marks that move the way she flies.
        FlightPose opens = layout.Line.Ahead(-kind.aimAheadCells);
        Line(joined, opens, way, 0.1f);
        double lead = Math.Max(1, kind.leadInCells);
        double shift = Time.realtimeSinceStartup * 4 % 4;
        for (double s = shift; s < lead; s += 4)
        {
            FlightPose mark = joined.Ahead(s);
            Line(mark.Ahead(-0.6), mark.Ahead(0.6), way, 0.35f);
        }
        // Where the weapon leaves: a bar across her path (its word is drawn by the caller's label pass).
        Line(Across(opens).Ahead(-2), Across(opens).Ahead(2), way, 0.25f);

        // Where the rounds land.
        some.Clear();
        others.Clear();
        for (int i = 0; i < layout.Ground.Count; i++) (layout.GroundRound[i] < firedOrHeld ? others : some).Add(layout.Ground[i]);
        if (some.Count > 0) GenDraw.DrawFieldEdges(some, refused ? Refused : Pending);
        if (others.Count > 0) GenDraw.DrawFieldEdges(others, Fired);
        if (refused)
        {
            for (int i = 0; i < layout.Ground.Count; i++) Cross(layout.Ground[i], both: true, SimpleColor.Red);
        }
        else if (some.Count > 0)
        {
            // The order of firing: a light running through the cells, first to last.
            IntVec3 lit = some[(int)(Time.realtimeSinceStartup * 14) % some.Count];
            Vector3 c = lit.ToVector3Shifted();
            GenDraw.DrawLineBetween(new Vector3(c.x - 0.35f, Y, c.z), new Vector3(c.x + 0.35f, Y, c.z), SimpleColor.Yellow, 0.7f);
        }
        if (layout.Walls.Count > 0)
        {
            GenDraw.DrawFieldEdges(layout.Walls, Stopped);
            for (int i = 0; i < layout.Walls.Count; i++)
            {
                Vector3 c = layout.Walls[i].ToVector3Shifted();
                var bar = new FlightPose(c.x, c.z, layout.Line.Heading + 90);
                Line(bar.Ahead(-0.45), bar.Ahead(0.45), SimpleColor.Orange, 0.3f);
            }
        }
        if (layout.Roofs.Count > 0)
        {
            GenDraw.DrawFieldEdges(layout.Roofs, Stopped);
            for (int i = 0; i < layout.Roofs.Count; i++) Cross(layout.Roofs[i], both: false, SimpleColor.Orange);
        }

        // The run-out, with an arrowhead where she turns away.
        FlightPose end = layout.Line.Ahead(layout.Plan.Length);
        FlightPose away = end.Ahead(kind.runOutCells);
        Line(end, away, way, 0.1f);
        Line(away, new FlightPose(away.X, away.Z, away.Heading + 150).Ahead(1.5), way);
        Line(away, new FlightPose(away.X, away.Z, away.Heading - 150).Ahead(1.5), way);

        // Our own in it, outlined.
        for (int i = 0; i < layout.Friends.Count; i++)
        {
            Thing friend = layout.Friends[i];
            if (!friend.Spawned) continue;
            some.Clear();
            foreach (IntVec3 cell in friend.OccupiedRect())
            {
                if (cell.InBounds(map)) some.Add(cell);
            }
            GenDraw.DrawFieldEdges(some, Ours);
        }
    }

    static void Cross(IntVec3 cell, bool both, SimpleColor colour)
    {
        float y = Y;
        GenDraw.DrawLineBetween(new Vector3(cell.x + 0.1f, y, cell.z + 0.1f), new Vector3(cell.x + 0.9f, y, cell.z + 0.9f), colour, 0.1f);
        if (both) GenDraw.DrawLineBetween(new Vector3(cell.x + 0.1f, y, cell.z + 0.9f), new Vector3(cell.x + 0.9f, y, cell.z + 0.1f), colour, 0.1f);
    }

    /// <summary>The word for where the weapon leaves, written on the map beside its bar (called while the interface is drawn).</summary>
    public static void Word(RunLayout layout)
    {
        FlightPose opens = Across(layout.Line.Ahead(-layout.Kind.aimAheadCells)).Ahead(3.5);
        GenMapUI.DrawText(new Vector2((float)opens.X, (float)opens.Z), layout.Kind.leavesLabel, layout.Refusal != null ? Refused : Pending);
    }
}

/// <summary>
/// What of attack runs is drawn on a map (AR3, AR5): every run under way, selected or not, unless the player switches it off in the map's
/// view settings; and the example ahead of an aircraft's nose while a run button is hovered. Not saved: a view switch, on again at each start.
/// </summary>
public static class AttackRunView
{
    public const string IconPath = "Phobos/VehicleSystems/Flight/RunLines";

    /// <summary>Whether runs under way are drawn.</summary>
    public static bool Shown = true;

    static Texture2D? icon;
    public static Texture2D Icon => icon ??= SystemIcons.For(IconPath);

    // The example asked for by a hovered button: whose, with what, when asked, and its layout while it holds.
    static CompPhobosFlight? exampleFlight;
    static string? exampleWeapon;
    static int exampleFrame = -10, exampleBuilt = -1000;
    static RunLayout? example;

    /// <summary>A run button is under the mouse: its example is drawn for this frame and the next.</summary>
    public static void Example(CompPhobosFlight flight, string weaponKey)
    {
        if (exampleFlight != flight || exampleWeapon != weaponKey) example = null;
        (exampleFlight, exampleWeapon, exampleFrame) = (flight, weaponKey, Time.frameCount);
    }

    static RunLayout? ExampleNow(Map map)
    {
        if (Time.frameCount - exampleFrame > 2 || exampleFlight is not { } flight || flight.Vehicle is not { Spawned: true } v || v.Map != map) return null;
        if (example != null && Time.frameCount - exampleBuilt < 30) return example;
        if (AttackRunWeapons.Find(flight, exampleWeapon) is not { } weapon) return null;
        FlightPose from = flight.Airborne ? flight.Pose : new FlightPose(v.DrawPos.x, v.DrawPos.z, v.FullRotation.AsAngle);
        exampleBuilt = Time.frameCount;
        return example = RunLayout.Build(flight, weapon, from.Ahead(AttackRunFigures.ExampleAheadCells), flight.RunDense, from, judge: false);
    }

    public static void Update(Map map)
    {
        if (ExampleNow(map) is { } shown) AttackRunDrawing.Draw(shown, map);
        if (!Shown || !FlightRegistry.Any) return;
        List<CompPhobosFlight> flights = FlightRegistry.Over(map);
        for (int i = 0; i < flights.Count; i++)
        {
            CompPhobosFlight flight = flights[i];
            if (flight.Run is not { } run || flight.RunLayoutNow() is not { } layout) continue;
            AttackRunDrawing.Draw(layout, map, run.waiting ? 0 : run.along, run.fired + run.held);
        }
    }

    public static void OnGUI(Map map)
    {
        if (ExampleNow(map) is { } shown) AttackRunDrawing.Word(shown);
        if (!Shown || !FlightRegistry.Any) return;
        List<CompPhobosFlight> flights = FlightRegistry.Over(map);
        for (int i = 0; i < flights.Count; i++)
        {
            if (flights[i].Run != null && flights[i].RunLayoutNow() is { } layout) AttackRunDrawing.Word(layout);
        }
    }
}

/// <summary>Draws attack runs on the map being looked at. Holds nothing; with no aircraft in the air and no button hovered it costs two
/// checks a frame.</summary>
public sealed class MapComponent_PhobosAttackRuns : MapComponent
{
    public MapComponent_PhobosAttackRuns(Map map) : base(map)
    {
    }

    public override void MapComponentUpdate()
    {
        if (map == Find.CurrentMap && !WorldRendererUtility.WorldRendered) AttackRunView.Update(map);
    }

    public override void MapComponentOnGUI()
    {
        if (map == Find.CurrentMap && !WorldRendererUtility.WorldRendered) AttackRunView.OnGUI(map);
    }
}

/// <summary>
/// Adds the attack runs' switch to the game's map view toggles (bottom right), only while an aircraft of ours is in the air (AR5). A postfix:
/// the game has no way to add a toggle there.
/// </summary>
[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls), new[] { typeof(WidgetRow), typeof(bool) })]
public static class Patch_PlaySettings_DoPlaySettingsGlobalControls_AttackRuns
{
    public static void Postfix(WidgetRow row, bool worldView)
    {
        if (worldView || row == null || !FlightRegistry.Any) return;
        row.ToggleableIcon(ref AttackRunView.Shown, AttackRunView.Icon, "PhobosAttackRun_ViewTip".Translate(), SoundDefOf.Mouseover_ButtonToggle);
    }
}

/// <summary>
/// Nobody on a map picks as a target an aircraft of ours that is beyond the map's edge on an attack run (AR9): its body stands on the edge
/// cell while it is really far outside. Vehicle Framework's own postfix counts any crewed vehicle as a threat and its comp hook can only add
/// to that, so this has to be a patch. A postfix.
/// </summary>
[HarmonyPatch(typeof(Pawn), nameof(Pawn.ThreatDisabled))]
public static class Patch_ThreatDisabled_BeyondEdge
{
    public static void Postfix(Pawn __instance, ref bool __result)
    {
        if (!__result && FlightRegistry.Any && __instance is VehiclePawn vehicle && FlightRegistry.Get(vehicle) is { BeyondEdge: true }) __result = true;
    }
}

/// <summary>
/// Laying an attack run on the map (AR2, AR4, AR7, AR8), by mouse or by keys: press where the line starts, or press and drag to point it;
/// arrows move it a cell, the rotate keys turn it 15 degrees, Enter orders it, Escape leaves; Shift and a press on a target lays it on the
/// target. With several aircraft it is one run for all of them, flown in turn. Presentation only: it reads <see cref="RunLayout"/> and hands
/// the line to one order. Vehicle Framework makes one of each of its targeters at start-up, this one among them.
/// </summary>
public class AttackRunTargeter : BaseTargeter
{
    static AttackRunTargeter? instance;

    readonly List<(CompPhobosFlight Flight, string Weapon)> flights = new();
    int begunFrame = -1;
    Map? map;
    // Where the line starts, the way it points, and whether the player chose the way (else the soonest to join).
    IntVec3 cell = IntVec3.Invalid;
    double heading;
    bool headingChosen;
    // Moved by keys, until the mouse next moves to another cell.
    bool byKeys;
    IntVec3 mouseAtKeys;
    // A press held down: where it began.
    bool pressing;
    Vector3 pressedAt;
    Thing? target;
    // The layout worked out for the label and the drawing, and what it was worked out for.
    RunLayout? layout;
    (IntVec3 Cell, int Heading, Thing? Target, int Second, bool Dense) layoutFor;
    // The cell and second the soonest way in was last worked out for.
    (IntVec3 Cell, int Second) soonestFor;

    /// <summary>How far the mouse is dragged from its press before the drag points the run, cells.</summary>
    const float DragCells = 1.5f;

    public override bool IsTargeting => flights.Count > 0;

    public override void PostInit() => instance = this;

    /// <summary>Opens the placer for an aircraft's weapon. Called once for each selected aircraft whose button was pressed together, it lays
    /// one run for them all.</summary>
    public static void Begin(CompPhobosFlight flight, string weaponKey)
    {
        if (instance is not { } placer) return;
        if (placer.begunFrame != Time.frameCount) placer.Reset();
        placer.begunFrame = Time.frameCount;
        placer.map = flight.Vehicle.Map;
        placer.vehicle = flight.Vehicle;
        if (!placer.flights.Exists(f => f.Flight == flight)) placer.flights.Add((flight, weaponKey));
        placer.OnStart();
    }

    void Reset()
    {
        flights.Clear();
        cell = IntVec3.Invalid;
        headingChosen = byKeys = pressing = false;
        soonestFor = default;
        target = null;
        layout = null;
    }

    public override void StopTargeting() => Reset();

    (CompPhobosFlight Flight, RunWeapon Weapon)? Lead()
    {
        for (int i = 0; i < flights.Count; i++)
        {
            CompPhobosFlight flight = flights[i].Flight;
            if (flight.Vehicle is { Spawned: true } v && v.Map == map && AttackRunWeapons.Find(flight, flights[i].Weapon) is { } weapon) return (flight, weapon);
        }
        return null;
    }

    /// <summary>The line as it stands now, and its layout for the first aircraft; worked out again only when the cell, the way, the target or
    /// the choice of line changes, and once a second (she moves, and so do the people under it).</summary>
    RunLayout? Current()
    {
        if (Lead() is not var (flight, weapon) || map == null) return null;
        if (!byKeys && !pressing) cell = UI.MouseCell();
        if (byKeys && UI.MouseCell() != mouseAtKeys) byKeys = false;
        if (pressing)
        {
            Vector3 drag = UI.MouseMapPosition() - pressedAt;
            if (drag.MagnitudeHorizontal() >= DragCells)
            {
                heading = FlightPathRule.HeadingTo(drag.x, drag.z, heading);
                headingChosen = true;
            }
        }
        if (!cell.IsValid) return null;
        PhobosAttackRunKindDef kind = weapon.Kind;
        Vector3 start = cell.ToVector3Shifted();
        if (!headingChosen && (cell, Time.frameCount / 60) != soonestFor)
        {
            soonestFor = (cell, Time.frameCount / 60);
            heading = AttackRunRule.SoonestHeading(flight.Pose, start.x, start.z, kind.aimAheadCells + kind.leadInCells, flight.RunRadius(kind), flight.RunBounds());
        }
        var key = (cell, Mathf.RoundToInt((float)heading * 10f), target, Time.frameCount / 60, flight.RunDense);
        if (layout != null && key == layoutFor) return layout;
        layoutFor = key;
        var line = new FlightPose(start.x, start.z, heading);
        layout = RunLayout.Build(flight, weapon, line, flight.RunDense, flight.Pose);
        if (target is { Spawned: true })
        {
            // Laid on a target: the same line, moved back so that its middle lies on the target.
            Vector3 at = target.DrawPos;
            line = new FlightPose(at.x, at.z, heading).Ahead(-layout.Plan.Length / 2);
            layout = RunLayout.Build(flight, weapon, line, flight.RunDense, flight.Pose);
        }
        return layout;
    }

    public override void ProcessInputEvents()
    {
        Event e = Event.current;
        if (map == null || Find.CurrentMap != map || Lead() == null)
        {
            StopTargeting();
            return;
        }
        if (e.type == EventType.MouseDown && e.button == 0)
        {
            pressing = true;
            byKeys = false;
            pressedAt = UI.MouseMapPosition();
            cell = UI.MouseCell();
            target = e.shift ? TargetAt(cell) : null;
            e.Use();
        }
        else if (e.type == EventType.MouseUp && e.button == 0 && pressing)
        {
            RunLayout? pressed = Current();
            pressing = false;
            Order(pressed);
            e.Use();
        }
        else if ((e.type == EventType.MouseDown && e.button == 1) || KeyBindingDefOf.Cancel.KeyDownEvent)
        {
            SoundDefOf.CancelMode.PlayOneShotOnCamera();
            StopTargeting();
            e.Use();
        }
        else if (KeyBindingDefOf.Designator_RotateRight.KeyDownEvent) Turn(AttackRunRule.HeadingStep);
        else if (KeyBindingDefOf.Designator_RotateLeft.KeyDownEvent) Turn(-AttackRunRule.HeadingStep);
        else if (e.type == EventType.KeyDown)
        {
            switch (e.keyCode)
            {
                case KeyCode.UpArrow: Move(IntVec3.North); break;
                case KeyCode.DownArrow: Move(IntVec3.South); break;
                case KeyCode.LeftArrow: Move(IntVec3.West); break;
                case KeyCode.RightArrow: Move(IntVec3.East); break;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    Order(Current());
                    e.Use();
                    break;
            }
        }
    }

    void Turn(double degrees)
    {
        Current();
        heading = FlightPathRule.Normalise(Math.Round(heading / AttackRunRule.HeadingStep) * AttackRunRule.HeadingStep + degrees);
        headingChosen = true;
        SoundDefOf.DragSlider.PlayOneShotOnCamera();
        Event.current.Use();
    }

    void Move(IntVec3 by)
    {
        if (!cell.IsValid) cell = UI.MouseCell();
        IntVec3 moved = cell + by;
        if (map != null && moved.InBounds(map)) cell = moved;
        byKeys = true;
        mouseAtKeys = UI.MouseCell();
        target = null;
        Event.current.Use();
    }

    Thing? TargetAt(IntVec3 at)
    {
        if (map == null || !at.InBounds(map)) return null;
        List<Thing> things = at.GetThingList(map);
        Thing? building = null;
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i] is Pawn) return things[i];
            if (things[i] is Building) building = things[i];
        }
        return building;
    }

    /// <summary>Gives the order to every aircraft, the soonest onto the line first and each of the rest after the one before it.</summary>
    void Order(RunLayout? now)
    {
        if (now == null) return;
        if (now.Refusal != null)
        {
            SoundDefOf.ClickReject.PlayOneShotOnCamera();
            Messages.Message(now.Refusal, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        FlightPose line = now.Line;
        var order = new List<(CompPhobosFlight Flight, RunWeapon Weapon, double Length)>();
        for (int i = 0; i < flights.Count; i++)
        {
            CompPhobosFlight flight = flights[i].Flight;
            if (flight.Vehicle is not { Spawned: true } || AttackRunWeapons.Find(flight, flights[i].Weapon) is not { } weapon) continue;
            order.Add((flight, weapon, AttackRunRule.Join(flight.Pose, RunLayout.JoinPoint(line, weapon.Kind), flight.RunRadius(weapon.Kind), flight.RunBounds()).Length));
        }
        order.Sort((a, b) => a.Length.CompareTo(b.Length));
        VehiclePawn? ahead = null;
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i].Flight.OrderRun(order[i].Weapon, line, target, ahead)) ahead = order[i].Flight.Vehicle;
        }
        if (ahead != null) SoundDefOf.Tick_High.PlayOneShotOnCamera();
        StopTargeting();
    }

    public override void TargeterUpdate()
    {
        if (map == null || Find.CurrentMap != map) return;
        if (Current() is { } now) AttackRunDrawing.Draw(now, map);
    }

    public override void TargeterOnGUI()
    {
        if (map == null || Find.CurrentMap != map || layout is not { } now || Lead() is not var (flight, weapon)) return;
        AttackRunDrawing.Word(now);
        Widgets.MouseAttachedLabel(Label(now, flight, weapon));
    }

    /// <summary>The label by the mouse (the record's "the placer, held to the seven lines"): the kind and weapon, the run's parts by name,
    /// what stops rounds, the warning or the refusal in words, the whole in one last line, and the keys at its foot.</summary>
    string Label(RunLayout now, CompPhobosFlight flight, RunWeapon weapon)
    {
        PhobosAttackRunKindDef kind = now.Kind;
        var text = new StringBuilder();
        text.AppendLine("PhobosAttackRun_PlacerTitle".Translate(kind.LabelCap.Named("KIND"), weapon.Label.Named("WEAPON")).Resolve());
        text.AppendLine("PhobosAttackRun_PlacerParts".Translate(Mathf.RoundToInt(kind.leadInCells).Named("LEADIN"), kind.leavesLabel.Named("LEAVES"),
            Mathf.RoundToInt(kind.runOutCells).Named("RUNOUT")).Resolve());
        if (now.Walls.Count + now.Roofs.Count > 0)
            text.AppendLine("PhobosAttackRun_PlacerStopped".Translate(now.Walls.Count.Named("WALLS"), now.Roofs.Count.Named("ROOFS")).Resolve());
        if (!now.Path.Inside(flight.RunBounds())) text.AppendLine("PhobosAttackRun_PlacerEdge".Translate().Resolve());
        if (target is { Spawned: true }) text.AppendLine("PhobosAttackRun_PlacerTarget".Translate(target.LabelShort.Named("TARGET")).Resolve());
        if (flights.Count > 1) text.AppendLine("PhobosAttackRun_PlacerSeveral".Translate(flights.Count.Named("COUNT")).Resolve());
        if (now.Friends.Count > 0) text.AppendLine("PhobosAttackRun_PlacerFriends".Translate(now.Friends.Count.Named("COUNT")).Resolve());
        if (now.Refusal != null) text.AppendLine("PhobosAttackRun_PlacerRefused".Translate(now.Refusal.Named("WHY")).Resolve());
        else
        {
            text.AppendLine("PhobosAttackRun_PlacerWhole".Translate(now.Plan.Rounds.Named("ROUNDS"), Mathf.RoundToInt((float)now.Plan.Length).Named("CELLS"),
                now.Friends.Count.Named("FRIENDS"), kind.leavesLabel.Named("LEAVES"), Mathf.CeilToInt((float)now.SecondsToOpen).Named("SECONDS"),
                Mathf.CeilToInt((float)now.SecondsToEnd).Named("TOTAL")).Resolve());
        }
        text.Append("PhobosAttackRun_PlacerKeys".Translate(KeyBindingDefOf.Designator_RotateLeft.MainKeyLabel.Named("LEFT"),
            KeyBindingDefOf.Designator_RotateRight.MainKeyLabel.Named("RIGHT")).Resolve());
        return text.ToString();
    }
}

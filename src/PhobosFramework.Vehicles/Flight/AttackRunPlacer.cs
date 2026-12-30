using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>Draws the layout. <paramref name="alongNow"/> is how far along the way she is (0 before it is ordered); what comes before
    /// <paramref name="firedOrHeld"/> is drawn as gone.</summary>
    public static void Draw(RunLayout layout, Map map, double alongNow = 0, int firedOrHeld = 0)
    {
        PhobosAttackRunKindDef kind = layout.Kind;
        bool refused = layout.Refusal != null;
        SimpleColor way = refused ? SimpleColor.Red : SimpleColor.White;
        FlightPose flown = layout.Plan.Flown(layout.Line);
        WayIn(layout.Path, flown.Ahead(layout.Plan.FirstAt), kind.leadInCells, alongNow, way);
        if (layout.Plan.Stores) Stores(layout, firedOrHeld, refused);
        else Rounds(layout, firedOrHeld, refused);
        if (layout.Burst is { } burst) LargeBurstDrawing.Draw(layout, burst, refused, firedOrHeld > 0);
        // The run-out, with an arrowhead where she turns away.
        FlightPose end = flown.Ahead(layout.Plan.Stores ? layout.Plan.LastAt : layout.Plan.Length);
        if (layout.Plan.Stores) Line(flown.Ahead(layout.Plan.FirstAt), end, way, 0.1f);
        RunOut(end, layout.RunOut, way);
        Met(layout, map);
    }

    /// <summary>What she would let go from where she is (Framework 0.1013.0): how far it reaches in any direction, a line from her to each target, and what
    /// each does there.</summary>
    public static void FromHere(RunLayout layout, CompPhobosFlight flight, Map map)
    {
        bool refused = layout.Refusal != null;
        Ring(flight, layout.Kind.circleReachCells, refused ? SimpleColor.Red : SimpleColor.White);
        for (int i = 0; i < layout.Landings.Count; i++) Line(flight.Pose, layout.Landings[i].At, refused ? SimpleColor.Red : SimpleColor.White, 0.1f);
        Stores(layout, 0, refused);
        Met(layout, map);
    }

    /// <summary>A ring round an aircraft: how far something reaches from where she is.</summary>
    public static void Ring(CompPhobosFlight flight, float cells, SimpleColor colour) => GenDraw.DrawCircleOutline(At(flight.Pose), cells, colour);

    /// <summary>What still waits to be let go: a line from her to each target, and a ring round it.</summary>
    public static void Waiting(CompPhobosFlight flight)
    {
        IReadOnlyList<CircleAim> aims = flight.CircleAims;
        for (int i = 0; i < aims.Count; i++)
        {
            Vector3 at = ReleaseLanding.TargetPoint(aims[i].target);
            at.y = Y;
            GenDraw.DrawLineBetween(At(flight.Pose), at, SimpleColor.White, 0.1f);
            GenDraw.DrawCircleOutline(at, 0.9f, SimpleColor.White);
        }
    }

    /// <summary>The walls and roofs in the way, and our own in it.</summary>
    static void Met(RunLayout layout, Map map)
    {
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
        // The tall thing in the way: outlined, with a cross on every cell.
        if (layout.InTheWay is { Spawned: true } tall)
        {
            GenDraw.DrawFieldEdges(tall.OccupiedRect().ClipInsideMap(map).Cells.ToList(), Refused);
            foreach (IntVec3 cell in tall.OccupiedRect()) Cross(cell, both: true, SimpleColor.Red);
        }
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

    /// <summary>A gun line: the cells its rounds land on, with a light running through them in the order they are fired.</summary>
    static void Rounds(RunLayout layout, int firedOrHeld, bool refused)
    {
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
            Lit(some[(int)(Time.realtimeSinceStartup * 14) % some.Count].ToVector3Shifted());
        }
    }

    static void Lit(Vector3 at) => GenDraw.DrawLineBetween(new Vector3(at.x - 0.35f, Y, at.z), new Vector3(at.x + 0.35f, Y, at.z), SimpleColor.Yellow, 0.7f);

    /// <summary>
    /// Things she lets go of (Framework 0.919.0): what each release reaches, outlined together (a pair's as one oval), with a mark where each comes
    /// down and a light running through them in the order they leave; every bomblet where it falls, those that fail to go off crossed; and for a
    /// guided run a ring at each target, how far its weapon reaches, and where a missile looks for another transmitter.
    /// </summary>
    static void Stores(RunLayout layout, int gone, bool refused)
    {
        List<StoreLanding> landings = layout.Landings;
        for (int i = 0; i < landings.Count;)
        {
            int group = landings[i].Group, first = i;
            some.Clear();
            for (; i < landings.Count && landings[i].Group == group; i++) some.AddRange(landings[i].Cells);
            bool past = i <= gone;
            if (some.Count > 0) GenDraw.DrawFieldEdges(some, refused ? Refused : past ? Fired : Pending);
            for (int k = first; k < i; k++) Landing(layout, landings[k], refused, past);
        }
        if (refused || gone >= landings.Count) return;
        StoreLanding next = landings[gone + (int)(Time.realtimeSinceStartup * 3) % (landings.Count - gone)];
        Lit(next.Cell.ToVector3Shifted());
    }

    static void Landing(RunLayout layout, StoreLanding landing, bool refused, bool past)
    {
        if (landing.Meets == RoundMeets.OffMap) return;
        Vector3 at = landing.Cell.ToVector3Shifted();
        SimpleColor colour = refused ? SimpleColor.Red : SimpleColor.White;
        if (refused) Cross(landing.Cell, both: true, SimpleColor.Red);
        for (int i = 0; i < landing.Bomblets.Count; i++)
        {
            (IntVec3 cell, bool fails, bool stopped) = landing.Bomblets[i];
            if (fails) Cross(cell, both: true, SimpleColor.Orange);
            else if (stopped) Cross(cell, both: false, SimpleColor.Orange);
            else if (!past)
            {
                Vector3 c = cell.ToVector3Shifted();
                GenDraw.DrawLineBetween(new Vector3(c.x - 0.15f, Y, c.z), new Vector3(c.x + 0.15f, Y, c.z), colour, 0.3f);
            }
        }
        if (past) return;
        at.y = Y;
        // In the dark with no night sight: how far from its mark it may land (AR48).
        if (layout.Plan.Wide > 0f) GenDraw.DrawCircleOutline(at, layout.Plan.Wide + 0.5f, refused ? SimpleColor.Red : SimpleColor.Yellow);
        if (!layout.Plan.Targeted) return;
        GenDraw.DrawCircleOutline(at, 0.9f, colour);
        if (layout.ReachCells > 0f) GenDraw.DrawCircleOutline(at, layout.ReachCells, colour);
        if (layout.SeekCells > 0f) GenDraw.DrawCircleOutline(at, layout.SeekCells, SimpleColor.Yellow);
    }

    /// <summary>The way onto a line from where she is on it now, a bar where she joins, the lead-in with marks moving her way, and a bar across
    /// her path where something leaves (its word is drawn by the caller's label pass).</summary>
    static void WayIn(RunPath path, FlightPose opens, double leadCells, double alongNow, SimpleColor way)
    {
        FlightPose before = path.At(Math.Max(0, alongNow));
        for (double s = Math.Max(0, alongNow) + 1.5; s < path.Length; s += 1.5)
        {
            FlightPose next = path.At(s);
            Line(before, next, way, 0.1f);
            before = next;
        }
        FlightPose joined = path.At(path.Length);
        Line(before, joined, way, 0.1f);
        Line(Across(joined).Ahead(-1), Across(joined).Ahead(1), way);
        Line(joined, opens, way, 0.1f);
        double lead = Math.Max(1, leadCells);
        for (double s = Time.realtimeSinceStartup * 4 % 4; s < lead; s += 4)
        {
            FlightPose mark = joined.Ahead(s);
            Line(mark.Ahead(-0.6), mark.Ahead(0.6), way, 0.35f);
        }
        Line(Across(opens).Ahead(-2), Across(opens).Ahead(2), way, 0.25f);
    }

    /// <summary>The run-out, with an arrowhead at its end.</summary>
    static void RunOut(FlightPose end, double cells, SimpleColor way)
    {
        FlightPose away = end.Ahead(cells);
        Line(end, away, way, 0.1f);
        Line(away, new FlightPose(away.X, away.Z, away.Heading + 150).Ahead(1.5), way);
        Line(away, new FlightPose(away.X, away.Z, away.Heading - 150).Ahead(1.5), way);
    }

    /// <summary>
    /// Draws a drop pass laid out (Framework 0.879.0): the way in, the stretch of line the loads leave over, the wind's drift from there to the
    /// ground, where each kind comes down with a ring for how far it may stray, and the run-out. The rings of people are white, of bundles
    /// yellow, of vehicles orange, and each is named in words beside it.
    /// </summary>
    public static void Draw(DropLayout layout, double alongNow = 0)
    {
        bool refused = layout.Refusal != null;
        SimpleColor way = refused ? SimpleColor.Red : SimpleColor.White;
        // Drawn by where her ramp is over the ground, which is where the loads leave.
        FlightPose first = layout.Line.Ahead(layout.FirstLeaves), last = layout.Line.Ahead(layout.LastLeaves);
        WayIn(layout.Path, first, DropPassRule.LeadInCells, alongNow, way);
        Line(first, last, way, 0.35f);
        RunOut(last, layout.RunOn, way);
        for (int i = 0; i < layout.Landings.Count; i++)
        {
            DropLanding landing = layout.Landings[i];
            SimpleColor colour = refused ? SimpleColor.Red : LandingColour(landing.Kind);
            Vector3 a = landing.First, b = landing.Last;
            a.y = b.y = Y;
            if (i == 0) GenDraw.DrawLineBetween(At(layout.Line), (a + b) / 2f, SimpleColor.White, 0.1f);    // the drift
            GenDraw.DrawLineBetween(a, b, colour, 0.3f);
            GenDraw.DrawCircleOutline(a, landing.Scatter + 0.5f, colour);
            if ((b - a).sqrMagnitude > 1f) GenDraw.DrawCircleOutline(b, landing.Scatter + 0.5f, colour);
        }
        GenDraw.DrawTargetHighlight(layout.Cell);
        if (refused) Cross(layout.Cell, both: true, SimpleColor.Red);
    }

    static SimpleColor LandingColour(ParachuteLoad kind) => kind switch
    {
        ParachuteLoad.Person => SimpleColor.White,
        ParachuteLoad.Bundle => SimpleColor.Yellow,
        _ => SimpleColor.Orange,
    };

    /// <summary>The words of a drop pass on the map: where its ramp opens, and how many of what come down where.</summary>
    public static void Word(DropLayout layout)
    {
        Color colour = layout.Refusal != null ? Refused : Pending;
        FlightPose opens = Across(layout.Line.Ahead(layout.FirstLeaves)).Ahead(3.5);
        GenMapUI.DrawText(new Vector2((float)opens.X, (float)opens.Z), "PhobosAirdrop_PlacerRelease".Translate().Resolve(), colour);
        for (int i = 0; i < layout.Landings.Count; i++)
        {
            DropLanding landing = layout.Landings[i];
            Vector3 middle = (landing.First + landing.Last) / 2f;
            string text = landing.Kind switch
            {
                ParachuteLoad.Person => "PhobosAirdrop_PlacerPeople".Translate(landing.Count.Named("COUNT")).Resolve(),
                ParachuteLoad.Bundle => "PhobosAirdrop_PlacerBundles".Translate(landing.Count.Named("COUNT")).Resolve(),
                _ => "PhobosAirdrop_PlacerVehicles".Translate(landing.Count.Named("COUNT")).Resolve(),
            };
            GenMapUI.DrawText(new Vector2(middle.x, middle.z - landing.Scatter - 1.5f), text, colour);
        }
    }

    /// <summary>
    /// Draws a landing along a strip laid out (Framework 0.968.0; PF12): the way onto the final, a bar where the final begins, the final with
    /// marks moving her way, a bar across the strip's start where her wheels touch, and the strip's outline with a cross on the first cell that
    /// will not do. Green where she may land there, red where she may not.
    /// </summary>
    public static void Draw(LandingLayout layout, Map map)
    {
        bool refused = layout.Refusal != null;
        SimpleColor way = refused ? SimpleColor.Red : SimpleColor.Green;
        RunPath path = layout.Path;
        FlightPose before = path.At(0);
        for (double s = 1.5; s < path.Length; s += 1.5)
        {
            FlightPose next = path.At(s);
            Line(before, next, way, 0.1f);
            before = next;
        }
        FlightPose joined = path.At(path.Length);
        Line(before, joined, way, 0.1f);
        Line(Across(joined).Ahead(-1), Across(joined).Ahead(1), way);
        Line(joined, layout.Line, way, 0.1f);
        for (double s = Time.realtimeSinceStartup * 4 % 4; s < layout.FinalCells; s += 4)
        {
            FlightPose mark = joined.Ahead(s);
            Line(mark.Ahead(-0.6), mark.Ahead(0.6), way, 0.35f);
        }
        Line(Across(layout.Line).Ahead(-2), Across(layout.Line).Ahead(2), way, 0.25f);
        if (layout.Strip.Count > 0) GenDraw.DrawFieldEdges(layout.Strip, refused ? Color.red : Color.green);
        if (layout.BlockedAt.IsValid && layout.BlockedAt.InBounds(map)) Cross(layout.BlockedAt, both: true, SimpleColor.Red);
    }

    /// <summary>The word of a landing on the map: where her wheels touch, written beside the bar across the strip's start.</summary>
    public static void Word(LandingLayout layout)
    {
        FlightPose touch = Across(layout.Line).Ahead(3.5);
        GenMapUI.DrawText(new Vector2((float)touch.X, (float)touch.Z), "PhobosFlight_PlacerLandTouch".Translate().Resolve(), layout.Refusal != null ? Refused : Color.green);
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
        FlightPose opens = Across(layout.Plan.Flown(layout.Line).Ahead(layout.Plan.FirstAt)).Ahead(3.5);
        Color colour = layout.Refusal != null ? Refused : Pending;
        GenMapUI.DrawText(new Vector2((float)opens.X, (float)opens.Z), layout.Kind.leavesLabel, colour);
        if (layout.Burst is { } burst) LargeBurstDrawing.Word(burst, colour);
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

    // The reach asked for by a hovered button of a weapon let go from where she flies, and when.
    static CompPhobosFlight? ringFlight;
    static float ringCells;
    static int ringFrame = -10;

    /// <summary>Such a button is under the mouse: its reach is drawn round her for this frame and the next.</summary>
    public static void Ring(CompPhobosFlight flight, float cells) => (ringFlight, ringCells, ringFrame) = (flight, cells, Time.frameCount);

    static RunLayout? ExampleNow(Map map)
    {
        if (Time.frameCount - exampleFrame > 2 || exampleFlight is not { } flight || flight.Vehicle is not { Spawned: true } v || v.Map != map) return null;
        if (example != null && Time.frameCount - exampleBuilt < 30) return example;
        if (AttackRunWeapons.Find(flight, exampleWeapon) is not { } weapon) return null;
        FlightPose from = flight.Airborne ? flight.Pose : new FlightPose(v.DrawPos.x, v.DrawPos.z, v.FullRotation.AsAngle);
        exampleBuilt = Time.frameCount;
        // As if she were on her line this moment, with the lead-in still ahead.
        RunPlan plan = RunPlan.For(flight, weapon, flight.RunDense, null, weapon.Kind.longestCells, from.Heading);
        FlightPose line = ReleaseLanding.Point(from, weapon.Kind.leadInCells - plan.FirstAt, -plan.FliesAside(from.Heading));
        return example = RunLayout.Build(flight, weapon, line, flight.RunDense, from, judge: false);
    }

    public static void Update(Map map)
    {
        if (ExampleNow(map) is { } shown) AttackRunDrawing.Draw(shown, map);
        if (Time.frameCount - ringFrame <= 2 && ringFlight is { Airborne: true } hovered && hovered.Vehicle is { Spawned: true } over && over.Map == map)
            AttackRunDrawing.Ring(hovered, ringCells, SimpleColor.White);
        if (!Shown || !FlightRegistry.Any) return;
        List<CompPhobosFlight> flights = FlightRegistry.Over(map);
        for (int i = 0; i < flights.Count; i++)
        {
            CompPhobosFlight flight = flights[i];
            if (flight.OnLaidDrop && flight.DropLayoutNow() is { } laid) AttackRunDrawing.Draw(laid, flight.LaidDropAlong);
            if (flight.CircleAims.Count > 0 && flight.Vehicle.Faction == Faction.OfPlayer) AttackRunDrawing.Waiting(flight);
            if (flight.Vehicle.Faction == Faction.OfPlayer && flight.DownLayoutNow() is { } way) EmergencyDrawing.Draw(flight, way);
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
            if (flights[i].OnLaidDrop && flights[i].DropLayoutNow() is { } laid) AttackRunDrawing.Word(laid);
            if (flights[i].Run != null && flights[i].RunLayoutNow() is { } layout) AttackRunDrawing.Word(layout);
        }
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
/// Laying a pass on the map (AR2, AR4, AR7, AR8, AR42), by mouse or by keys: press where it starts, or press and drag to point it; arrows
/// move it a cell, the rotate keys turn it 15 degrees, Enter orders it, Escape leaves; Shift and a press on a target lays a run on the
/// target. What is laid, an attack run, a drop pass or a landing along a strip (which turns by quarters), is a <see cref="PlacedPass"/>. With several aircraft an attack run is one run for all
/// of them, flown in turn. Presentation only. Vehicle Framework makes one of each of its targeters at start-up, this one among them.
/// </summary>
public class PassTargeter : BaseTargeter
{
    static PassTargeter? instance;

    readonly List<PlacedPass> passes = new();
    int begunFrame = -1;
    Map? map;
    // Where the pass starts, the way it points, and whether the player chose the way (else the soonest to join).
    IntVec3 cell = IntVec3.Invalid;
    double heading;
    bool headingChosen;
    // Moved by keys, until the mouse next moves to another cell.
    bool byKeys;
    IntVec3 mouseAtKeys;
    // A press held down: where it began.
    bool pressing;
    Vector3 pressedAt;
    // What it is laid on, and how far a stick is stretched.
    readonly RunAims aims = new();
    // The layout worked out for the label and the drawing, and what it was worked out for.
    PassLayout? layout;
    (IntVec3 Cell, int Heading, Thing? Target, int Targets, int Stretch, int Second, int Choices) layoutFor;
    // The cell and second the soonest way in was last worked out for.
    (IntVec3 Cell, int Second) soonestFor;

    /// <summary>How far the mouse is dragged from its press before the drag points the pass, cells.</summary>
    const float DragCells = 1.5f;

    public override bool IsTargeting => passes.Count > 0;

    public override void PostInit() => instance = this;

    /// <summary>Opens the placer for an aircraft's pass, on a cell where one is given. Called once for each selected aircraft whose button was
    /// pressed together, it lays one run for them all; of a pass only one can fly, the first is taken.</summary>
    public static void Begin(PlacedPass pass, IntVec3? on = null)
    {
        if (instance is not { } placer) return;
        if (placer.begunFrame != Time.frameCount) placer.Reset();
        placer.begunFrame = Time.frameCount;
        if (placer.passes.Count > 0 && (!pass.Several || placer.passes.Exists(p => p.Flight == pass.Flight))) return;
        placer.map = pass.Flight.Vehicle.Map;
        placer.vehicle = pass.Flight.Vehicle;
        placer.passes.Add(pass);
        if (on is { IsValid: true } start)
        {
            placer.cell = start;
            placer.byKeys = true;
            placer.mouseAtKeys = IntVec3.Invalid;
        }
        placer.OnStart();
    }

    void Reset()
    {
        passes.Clear();
        cell = IntVec3.Invalid;
        headingChosen = byKeys = pressing = false;
        soonestFor = default;
        aims.Targets.Clear();
        aims.Stretch = 0;
        layout = null;
    }

    public override void StopTargeting() => Reset();

    static bool Usable(PlacedPass pass, Map? on) => pass.Flight.Vehicle is { Spawned: true } v && v.Map == on && pass.Ready;

    PlacedPass? Lead()
    {
        for (int i = 0; i < passes.Count; i++)
        {
            if (Usable(passes[i], map)) return passes[i];
        }
        return null;
    }

    /// <summary>The pass as it stands now, laid for the first aircraft; worked out again only when the cell, the way, the target or the
    /// player's choices change, and once a second (she moves, and so do the people under it).</summary>
    PassLayout? Current()
    {
        if (Lead() is not { } pass || map == null) return null;
        if (!byKeys && !pressing) cell = UI.MouseCell();
        // Opened on a cell: the mouse takes over once it moves from where it was then (its first place is read here, on the map).
        if (byKeys && !mouseAtKeys.IsValid) mouseAtKeys = UI.MouseCell();
        if (byKeys && UI.MouseCell() != mouseAtKeys) byKeys = false;
        if (pressing)
        {
            Vector3 drag = UI.MouseMapPosition() - pressedAt;
            if (drag.MagnitudeHorizontal() >= DragCells)
            {
                heading = FlightPathRule.HeadingTo(drag.x, drag.z, heading);
                headingChosen = true;
                if (pass.Stretches) aims.Stretch = drag.MagnitudeHorizontal();
            }
        }
        if (!cell.IsValid) return null;
        if (!headingChosen && (cell, Time.frameCount / 60) != soonestFor)
        {
            soonestFor = (cell, Time.frameCount / 60);
            heading = pass.SoonestHeading(cell, aims);
        }
        var key = (cell, Mathf.RoundToInt((float)heading * 10f), aims.Thing, aims.Targets.Count, Mathf.RoundToInt((float)aims.Stretch * 4f), Time.frameCount / 60, pass.Choices);
        if (layout != null && key == layoutFor) return layout;
        layoutFor = key;
        return layout = pass.Lay(cell, heading, aims);
    }

    public override void ProcessInputEvents()
    {
        Event e = Event.current;
        if (map == null || Find.CurrentMap != map || Lead() is not { } pass)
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
            if (pass.TargetsMost > 0) AddTarget(pass, cell);
            else
            {
                aims.Targets.Clear();
                if (e.shift && pass.TakesTarget && TargetAt(map, cell) is { } on) aims.Targets.Add(on);
            }
            // Shift on a run of several targets marks one and waits for the next.
            if (pass.TargetsMost > 0 && e.shift) pressing = false;
            e.Use();
        }
        else if (e.type == EventType.MouseUp && e.button == 0 && pressing)
        {
            PassLayout? pressed = Current();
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
        else if (KeyBindingDefOf.Designator_RotateRight.KeyDownEvent) Turn(pass.HeadingStep);
        else if (KeyBindingDefOf.Designator_RotateLeft.KeyDownEvent) Turn(-pass.HeadingStep);
        else if (e.type == EventType.KeyDown)
        {
            switch (e.keyCode)
            {
                case KeyCode.UpArrow: Move(IntVec3.North); break;
                case KeyCode.DownArrow: Move(IntVec3.South); break;
                case KeyCode.LeftArrow: Move(IntVec3.West); break;
                case KeyCode.RightArrow: Move(IntVec3.East); break;
                case KeyCode.LeftBracket: Stretch(pass, -1); break;
                case KeyCode.RightBracket: Stretch(pass, 1); break;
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
        double step = Math.Abs(degrees);
        heading = FlightPathRule.Normalise(Math.Round(heading / step) * step + degrees);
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
        if (Lead() is { TargetsMost: 0 }) aims.Targets.Clear();
        Event.current.Use();
    }

    /// <summary>A key stretches a stick by a cell each way, or draws it in (AR2).</summary>
    void Stretch(PlacedPass pass, double by)
    {
        if (!pass.Stretches || Current() is not { } now) return;
        aims.Stretch = Math.Max(0.25, now.ReachEachWay + by);
        SoundDefOf.DragSlider.PlayOneShotOnCamera();
        Event.current.Use();
    }

    /// <summary>Marks what lies here as the next target, up to as many as the run takes.</summary>
    void AddTarget(PlacedPass pass, IntVec3 at)
    {
        LocalTargetInfo marked = TargetAt(map, at) is { } thing ? new LocalTargetInfo(thing) : new LocalTargetInfo(at);
        if (aims.Targets.Contains(marked)) return;
        if (aims.Targets.Count >= pass.TargetsMost)
        {
            SoundDefOf.ClickReject.PlayOneShotOnCamera();
            Messages.Message("PhobosAttackRun_RefuseTargets".Translate(pass.TargetsMost.Named("MOST")), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        aims.Targets.Add(marked);
        SoundDefOf.Tick_High.PlayOneShotOnCamera();
    }

    /// <summary>Who or what stands on a cell that a run may be laid on: a person or an animal first, else a building.</summary>
    public static Thing? TargetAt(Map? map, IntVec3 at)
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
    void Order(PassLayout? now)
    {
        if (now == null) return;
        if (now.Refusal != null)
        {
            SoundDefOf.ClickReject.PlayOneShotOnCamera();
            Messages.Message(now.Refusal, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var order = new List<(PlacedPass Pass, double Way)>();
        for (int i = 0; i < passes.Count; i++)
        {
            if (Usable(passes[i], map)) order.Add((passes[i], passes.Count == 1 ? 0 : passes[i].WayTo(now)));
        }
        order.Sort((a, b) => a.Way.CompareTo(b.Way));
        VehiclePawn? ahead = null;
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i].Pass.Order(now, aims, ahead)) ahead = order[i].Pass.Flight.Vehicle;
        }
        if (ahead != null) SoundDefOf.Tick_High.PlayOneShotOnCamera();
        StopTargeting();
    }

    public override void TargeterUpdate()
    {
        if (map == null || Find.CurrentMap != map) return;
        if (Current() is { } now) Lead()?.Draw(now, map);
    }

    public override void TargeterOnGUI()
    {
        if (map == null || Find.CurrentMap != map || layout is not { } now || Lead() is not { } pass) return;
        pass.Word(now);
        Widgets.MouseAttachedLabel(pass.Label(now, aims, passes.Count));
    }
}

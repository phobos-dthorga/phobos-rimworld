using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The sign on a hurt aircraft's bar (Framework 0.923.0; AR40 of docs/development/aircraft-attack-runs.md): a shape in a colour, a letter and a word,
/// so that none of the three has to be told by itself, with what is wrong in its tip. Pressing it opens its health.
/// </summary>
public sealed class Command_PhobosFlightSign : Command
{
    static readonly Color Bad = new(1f, 0.38f, 0.3f), Hurt = new(1f, 0.78f, 0.25f);
    readonly KindMarkFace face;
    readonly Color colour;

    public Command_PhobosFlightSign(string letter, string word, string tip, bool bad)
    {
        face = new KindMarkFace(bad ? KindShape.Diamond : KindShape.Triangle, false, letter);
        colour = bad ? Bad : Hurt;
        defaultLabel = word;
        defaultDesc = tip;
        icon = BaseContent.ClearTex;
        Order = -100f;
    }

    public override void DrawIcon(Rect rect, Material? buttonMat, GizmoRenderParms parms)
    {
        float side = Mathf.Min(rect.width, rect.height) * 0.6f;
        var at = new Rect(rect.center.x - side / 2f, rect.center.y - side / 2f - 4f, side, side);
        KitFaces.Draw(at, face, colour);
    }

    public override void ProcessInput(Event ev)
    {
        base.ProcessInput(ev);
        InspectPaneUtility.OpenTab(typeof(ITab_PhobosVehicleHealth));
    }

    /// <summary>One button for each aircraft: two hurt in two ways are not one.</summary>
    public override bool GroupsWith(Gizmo other) => other is Command_PhobosFlightSign sign && sign.defaultLabel == defaultLabel && sign.defaultDesc == defaultDesc;
}

/// <summary>Pointing an aircraft that is coming down at other ground (AR37). Presentation: the order is the flight's.</summary>
static class EmergencyGizmos
{
    static readonly TargetingParameters Cells = new() { canTargetLocations = true, canTargetPawns = false, canTargetBuildings = false };

    public static Gizmo PointDown(CompPhobosFlight flight, NamedArgument who)
    {
        var point = new Command_Action
        {
            defaultLabel = "PhobosFlight_PointDown".Translate(),
            defaultDesc = "PhobosFlight_PointDownDesc".Translate(who),
            icon = SystemIcons.For("Phobos/VehicleSystems/Flight/PointDown"),
            Order = -99f,
            action = () => Begin(flight),
        };
        if (flight.PointDownRefusal() is { } refused) point.Disable(refused);
        return point;
    }

    static void Begin(CompPhobosFlight flight)
    {
        // The way to the cell under the mouse, worked out when the mouse moves to another, and again each half second as it comes down.
        IntVec3 last = IntVec3.Invalid;
        int at = -1000;
        DownLayout? way = null;
        string? why = null;
        List<Vector3> reach = new();
        void Look(IntVec3 cell)
        {
            int now = Find.TickManager.TicksGame;
            if (cell == last && now - at < 30) return;
            if (now != at) reach = flight.ReachOutline();
            (last, at) = (cell, now);
            way = flight.PointAt(cell, out why);
        }
        Find.Targeter.BeginTargeting(Cells, target => flight.PointDown(target.Cell),
            highlightAction: target =>
            {
                Look(target.Cell);
                EmergencyDrawing.Reach(reach);
                if (way != null) EmergencyDrawing.Way(way, flight, SimpleColor.White);
            },
            targetValidator: _ => flight.Down == DownHow.Glides,
            onGuiAction: target =>
            {
                Look(target.Cell);
                Widgets.MouseAttachedLabel(why ?? (way != null ? CompPhobosFlight.DownWords(way).CapitalizeFirst() : ""));
            });
    }
}

/// <summary>
/// What is drawn of an aircraft of the player's that is coming down (AR37, AR40), selected or not: the way to its touch-down, its slide, where it
/// comes to rest and who is in the way; and over any aircraft coming down, a word and the seconds left.
/// </summary>
static class EmergencyDrawing
{
    static readonly Color Open = new(0.45f, 1f, 0.45f), Hits = new(1f, 0.75f, 0.2f), Lost = new(1f, 0.3f, 0.25f), Ours = new(1f, 0.92f, 0.2f);
    static readonly List<IntVec3> one = new();

    static float Y => AltitudeLayer.MetaOverlays.AltitudeFor();
    static Vector3 At(FlightPose pose) => new((float)pose.X, Y, (float)pose.Z);

    public static void Draw(CompPhobosFlight flight, DownLayout way) => Way(way, flight, SimpleColor.White);

    public static void Way(DownLayout way, CompPhobosFlight flight, SimpleColor line)
    {
        RunPath glide = way.Glide;
        if (flight.Down == DownHow.Glides)
        {
            // Only what is left of the way it is on; all of one it is being pointed along.
            double from = ReferenceEquals(way, flight.DownLayoutNow()) ? flight.GlideAlong : 0;
            FlightPose before = glide.At(from);
            for (double s = from + 1.5; s < glide.Length; s += 1.5)
            {
                FlightPose next = glide.At(s);
                GenDraw.DrawLineBetween(At(before), At(next), line, 0.12f);
                before = next;
            }
            GenDraw.DrawLineBetween(At(before), At(way.Touch), line, 0.12f);
            if (way.TouchCells.Count > 0) GenDraw.DrawFieldEdges(way.TouchCells, Color.white);
        }
        bool lost = way.Wreck != null, hits = way.Slide.IntoWalls > 0.02;
        GenDraw.DrawLineBetween(At(way.Touch), At(way.Touch.Ahead(way.Slide.Cells)), lost ? SimpleColor.Red : hits ? SimpleColor.Orange : SimpleColor.Green, 0.35f);
        if (way.RestCells.Count > 0) GenDraw.DrawFieldEdges(way.RestCells, lost ? Lost : hits ? Hits : Open);
        for (int i = 0; i < way.InTheWay.Count; i++)
        {
            Pawn pawn = way.InTheWay[i];
            if (!pawn.Spawned) continue;
            one.Clear();
            one.Add(pawn.Position);
            GenDraw.DrawFieldEdges(one, Ours);
        }
    }

    /// <summary>The edge of the ground it can still reach.</summary>
    public static void Reach(List<Vector3> outline)
    {
        for (int i = 1; i < outline.Count; i++)
        {
            Vector3 a = outline[i - 1], b = outline[i];
            a.y = b.y = Y;
            GenDraw.DrawLineBetween(a, b, SimpleColor.Cyan, 0.15f);
        }
    }

    /// <summary>The word over each aircraft coming down, whoever's it is (called while the interface is drawn).</summary>
    public static void Words(Map map)
    {
        if (!FlightRegistry.Any) return;
        List<CompPhobosFlight> flights = FlightRegistry.Over(map);
        for (int i = 0; i < flights.Count; i++)
        {
            CompPhobosFlight flight = flights[i];
            if (flight.Down == DownHow.None || flight.Vehicle.Position.Fogged(map)) continue;
            Vector3 at = flight.TrueCenter;
            string text = flight.Down == DownHow.Slides ? "PhobosFlight_OverSliding".Translate().Resolve()
                : "PhobosFlight_OverComingDown".Translate(flight.SecondsToTouchDown.Named("SECONDS")).Resolve();
            GenMapUI.DrawText(new Vector2(at.x, at.z - 2.5f), text, Lost);
        }
    }
}

/// <summary>
/// The first time in a game that somebody aims at a crewed aircraft of the player's over a map (AR45), a letter says what may now happen and that it
/// can break off or go home: the change is on for aircraft they already own.
/// </summary>
public class GameComponent_PhobosFirstFire : GameComponent
{
    bool told;

    public GameComponent_PhobosFirstFire(Game game)
    {
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref told, "PhobosFlight_FirstFireTold", false);
    }

    internal static void Tell(VehiclePawn aircraft)
    {
        if (Current.Game?.GetComponent<GameComponent_PhobosFirstFire>() is not { told: false } first) return;
        first.told = true;
        NamedArgument who = aircraft.LabelShort.Named("VEHICLE");
        Find.LetterStack.ReceiveLetter("PhobosFlight_LetterFirstFireLabel".Translate(who), "PhobosFlight_LetterFirstFire".Translate(who), LetterDefOf.NegativeEvent, aircraft);
        Seen.Note("aircraft.first-fire-told", aircraft);
    }
}

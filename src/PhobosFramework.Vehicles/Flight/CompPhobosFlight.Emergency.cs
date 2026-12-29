using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>How an aircraft that cannot stay up comes down (AR37). Saved: never put a new one before another.</summary>
public enum DownHow
{
    /// <summary>It is not coming down; or it is, as it did before there was anything to steer (engines cut by order, or the setting off).</summary>
    None,
    /// <summary>Nobody can steer it: it falls where it is.</summary>
    Falls,
    /// <summary>It is steered down along its glide.</summary>
    Glides,
    /// <summary>It is on the ground and sliding.</summary>
    Slides,
}

/// <summary>What is left of an aircraft's ability to fly, looked at once a second (AR36, AR39). Worked out, never saved.</summary>
public readonly struct FlightFitness
{
    /// <summary>What its flight controls answer, 0 to 1.</summary>
    public readonly float Controls;
    public readonly int Working, Engines;
    /// <summary>How whole its airframe is, 0 to 1, and the share under which it fails.</summary>
    public readonly float Airframe, FailsBelow;

    public FlightFitness(VehiclePawn v)
    {
        Controls = v.GetStatValue(VehicleStatDefOf.FlightControl);
        (Working, Engines) = CompPhobosVehicleSystems.Of(v)?.Powertrain?.Engines() ?? (1, 1);
        Airframe = v.GetStatValue(VehicleStatDefOf.BodyIntegrity);
        FailsBelow = PhobosRulesDef.Current<PhobosAirCombatRulesDef>().airframeFailsBelow;
    }

    public bool AirframeFailed => Airframe < FailsBelow;
    public bool Steers => Controls >= AirCombatRule.LeastFlightControl;
    /// <summary>Whether it can stay up by its controls and airframe; what its engines leave it is the engine model's to say.</summary>
    public bool HoldsTogether => Steers && !AirframeFailed;
    public double EngineShare => HurtFlightRule.SpeedShare(Working, Engines);
    /// <summary>Whether a player should be told she is hurt.</summary>
    public bool Hurt => Working < Engines || Controls < HurtControls || Airframe < HurtAirframe;

    /// <summary>What counts as hurt (authored): controls enough worn to swing it half a cell, and half its airframe gone.</summary>
    public const float HurtControls = 0.85f, HurtAirframe = 0.5f;
}

public partial class CompPhobosFlight
{
    // ---- Coming down (AR37), saved ----

    DownHow down;
    // The glide: where it began, its turn (degrees, left where negative) and straight, how far along it is and how high it began.
    float glideX, glideZ, glideHeading, glideRadius, glideTurn, glideStraight, glideAlong, glideFrom;
    // The slide: where it touched down and which way it goes, its energy (at the touch-down, now, and gone into walls) and how far it has come.
    float slideX, slideZ, slideHeading, slideTouch, slideEnergy, slideWalls, slideGone;
    int slideCell;
    // Down where an emergency put it, until it next leaves the ground.
    bool downed;

    // Derived, never saved: the ground it slides over, what the row now under it does, and who it has struck.
    SlideGround? slideGround;
    double slideDrag;
    readonly HashSet<Pawn> slideStruck = new();
    // Derived, never saved: the way down laid out for drawing, and when its people were last counted.
    DownLayout? downLayout;
    int downCounted = -1000;
    // A cache, not saved: the last look at what is left of it, and when.
    FlightFitness fitness;
    int fitnessAt = -1000;
    float swing;
    // Derived, never saved: how far to the right of its course it is now, cells.
    float aside;

    void ExposeEmergency()
    {
        Scribe_Values.Look(ref down, "PhobosFlight_Down", DownHow.None);
        Scribe_Values.Look(ref downed, "PhobosFlight_Downed", false);
        if (down == DownHow.None && Scribe.mode == LoadSaveMode.Saving) return;
        Scribe_Values.Look(ref glideX, "PhobosFlight_GlideX");
        Scribe_Values.Look(ref glideZ, "PhobosFlight_GlideZ");
        Scribe_Values.Look(ref glideHeading, "PhobosFlight_GlideHeading");
        Scribe_Values.Look(ref glideRadius, "PhobosFlight_GlideRadius", 1f);
        Scribe_Values.Look(ref glideTurn, "PhobosFlight_GlideTurn");
        Scribe_Values.Look(ref glideStraight, "PhobosFlight_GlideStraight");
        Scribe_Values.Look(ref glideAlong, "PhobosFlight_GlideAlong");
        Scribe_Values.Look(ref glideFrom, "PhobosFlight_GlideFrom");
        Scribe_Values.Look(ref slideX, "PhobosFlight_SlideX");
        Scribe_Values.Look(ref slideZ, "PhobosFlight_SlideZ");
        Scribe_Values.Look(ref slideHeading, "PhobosFlight_SlideHeading");
        Scribe_Values.Look(ref slideTouch, "PhobosFlight_SlideTouch");
        Scribe_Values.Look(ref slideEnergy, "PhobosFlight_SlideEnergy");
        Scribe_Values.Look(ref slideWalls, "PhobosFlight_SlideWalls");
        Scribe_Values.Look(ref slideGone, "PhobosFlight_SlideGone");
        Scribe_Values.Look(ref slideCell, "PhobosFlight_SlideCell");
    }

    /// <summary>Whether damage can bring an aircraft down over a map (AR36 to AR40): the player's setting, on; never while the mods only show figures.</summary>
    public static bool Emergencies => VehicleSystemsMod.Settings.aircraftShotDown && !VehicleSystemsMod.Settings.showOnly;

    /// <summary>How it is coming down, if it is.</summary>
    public DownHow Down => state == FlightState.ComingDown ? down : DownHow.None;

    /// <summary>Whether it stands where an emergency put it down.</summary>
    public bool Downed => downed && !Airborne;

    // ---- What damage leaves it (AR36, AR39) ----

    /// <summary>What is left of its ability to fly, looked at again once a second.</summary>
    public FlightFitness Fitness
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now - fitnessAt >= TicksPerSecond || now < fitnessAt)
            {
                fitnessAt = now;
                fitness = new FlightFitness(Vehicle);
                swing = !Emergencies || !Airborne ? 0f
                    : (float)HurtFlightRule.Swing(fitness.Controls, AirCombatRule.LeastFlightControl, Phobos.Framework.Environment.PhobosWind.Knots(Vehicle.Map));
            }
            return fitness;
        }
    }

    /// <summary>The share of its speed, and of its turn, that its working engines leave it (AR39).</summary>
    float EngineShare => Emergencies ? (float)Fitness.EngineShare : 1f;

    /// <summary>How fast it turns now, degrees a second.</summary>
    float TurnRate => Props.turnDegreesPerSecond * EngineShare;

    /// <summary>How far it swings to each side of its course, cells (AR39): worn controls, gusts, and the two together.</summary>
    public float Swing
    {
        get
        {
            _ = Fitness;
            return swing;
        }
    }

    /// <summary>
    /// Each tick in the air: how far aside it is follows its swing in open flight and comes back to nothing for a landing, a roll or work on its lines,
    /// never at a jump. It moves a little faster than the widest swing does, so it keeps up with it.
    /// </summary>
    void SwingStep(float dt)
    {
        bool free = state is FlightState.Moving or FlightState.Orbit or FlightState.Hover || state == FlightState.ComingDown && down != DownHow.Slides;
        float wanted = free && Swing > 0f ? (float)HurtFlightRule.Aside(swing, (Find.TickManager.TicksGame + Vehicle.thingIDNumber) / (double)TicksPerSecond) : 0f;
        if (aside != wanted) aside = Mathf.MoveTowards(aside, wanted, SwingCellsPerSecond * dt);
    }

    const float SwingCellsPerSecond = 6f;

    /// <summary>Where it is drawn: its true centre, swung aside where it cannot hold its course.</summary>
    public Vector3 DrawnCenter
    {
        get
        {
            if (aside == 0f || !Airborne) return TrueCenter;
            double rad = heading * Math.PI / 180;
            return new Vector3(x + (float)Math.Cos(rad) * aside, 0f, z - (float)Math.Sin(rad) * aside);
        }
    }

    /// <summary>Its pose as it swings, which is what a weapon's firing limits are held to (AR39).</summary>
    FlightPose SwungPose
    {
        get
        {
            Vector3 at = DrawnCenter;
            return new FlightPose(at.x, at.z, heading);
        }
    }

    /// <summary>Whether it is outside this kind's limits now for its swing alone (AR39).</summary>
    bool OffTheLine(PhobosAttackRunKindDef kind) => Swing > kind.maxCellsAside && Mathf.Abs(aside) > kind.maxCellsAside;

    /// <summary>The share of a run's shots its swing lets it get off, for the run's label (AR39).</summary>
    public double ShareOnLine(PhobosAttackRunKindDef kind) => HurtFlightRule.ShareOnLine(Swing, kind.maxCellsAside);

    /// <summary>Why it cannot be flown as it is, as words finishing "she is coming down:", or null: its controls no longer answer, or its airframe has
    /// failed. Null with the setting off.</summary>
    string? UnfitWhy()
    {
        if (!Emergencies) return null;
        FlightFitness fit = Fitness;
        if (fit.HoldsTogether) return null;
        return (fit.Steers ? "PhobosFlight_WhyAirframe" : "PhobosFlight_WhyControls").Translate().Resolve();
    }

    /// <summary>Whether somebody aboard can still steer it down.</summary>
    bool CanSteerDown => Vehicle.HasEnoughOperators && Fitness.Steers;

    // ---- Down it comes ----

    /// <summary>The speed it glides at, over the map.</summary>
    float GlideSpeed => Props.OrbitSpeed * (Vehicle.GetComp<CompPhobosSling>()?.MapSpeedShare ?? 1f);

    /// <summary>The speed it touches down at: on wings, the speed it leaves a strip at; on rotors, slowed by the turn still in them (authored: two
    /// fifths of its circling speed).</summary>
    float TouchSpeed => Props.OnWings ? LiftOffSpeed : Props.OrbitSpeed * 0.4f;

    /// <summary>The glide it has left from where it is, and the least it can come down in, cells.</summary>
    (double Range, double Least) GlideReach()
    {
        FlightFitness fit = Fitness;
        double seconds = ForcedLandingRule.SecondsUp(HeightMetresNow, Props.GlideFigure, Props.GlideMetresPerSecond, fit.Airframe);
        double least = ForcedLandingRule.Least(speed, TouchSpeed, Props.accelerationCellsPerSecond, Props.fallSeconds * Climb);
        return (Math.Max(least, ForcedLandingRule.Range(seconds, GlideSpeed, speed, Props.accelerationCellsPerSecond)), least);
    }

    /// <summary>The circle its glide turns in; from a stand it has none to speak of, but it is held to the same.</summary>
    double GlideRadius => AttackRunRule.JoinRadius(GlideSpeed, Props.turnDegreesPerSecond);

    double TouchEnergy => ForcedLandingRule.Energy(TouchSpeed, LiftOffSpeed);

    /// <summary>It begins to come down (AR36, AR37): steered to the best ground its crew can reach, or falling where it is with nobody to steer it.</summary>
    void StartDown(string why)
    {
        VehiclePawn v = Vehicle;
        ClearTarget();
        fitnessAt = -1000;
        slideHeading = heading;
        down = CanSteerDown ? DownHow.Glides : DownHow.Falls;
        if (down == DownHow.Glides) SetGlide(BestGlide());
        VehicleSystemsMod.Logger.Debug(v.LabelShort + " (" + v.ThingID + ") is coming down: " + why + " (" + down + ", " + HeightMetresNow.ToString("0") + " m)");
        FlightFitness fit = Fitness;
        (double range, double least) = down == DownHow.Glides ? GlideReach() : (0, 0);
        if (Seen.Wants("aircraft.coming-down", v, down.ToString()))
        {
            Seen.Note("aircraft.coming-down", v, why, down.ToString(), new List<KeyValuePair<string, double>>
            {
                new("height", HeightMetresNow), new("range", range), new("least", least), new("uses", down == DownHow.Glides ? ForcedLandingRule.Cost(GlidePath) : 0),
                new("controls", fit.Controls), new("working", fit.Working),
            });
        }
        if (v.Faction != Faction.OfPlayer) return;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        string how = down == DownHow.Falls ? "PhobosFlight_DownFalls".Translate(who).Resolve()
            : "PhobosFlight_DownGlides".Translate(who, SecondsToTouchDown.Named("SECONDS"), DownWords(downLayout!).Named("WHERE")).Resolve();
        if (v.AllPawnsAboard.Count == 0)
        {
            Messages.Message("PhobosFlight_MsgComingDown".Translate(who, why.Named("WHY")).Resolve(), v, MessageTypeDefOf.ThreatSmall);
            return;
        }
        // A letter, since the game may stop for it: there are only seconds to point it somewhere else.
        Find.LetterStack.ReceiveLetter("PhobosFlight_LetterDownLabel".Translate(who), "PhobosFlight_LetterDown".Translate(who, why.Named("WHY"), how.Named("HOW")),
            LetterDefOf.ThreatBig, v);
    }

    RunPath GlidePath => ForcedLandingRule.Glide(new FlightPose(glideX, glideZ, glideHeading), glideRadius, glideTurn, glideStraight);

    void SetGlide(DownLayout to)
    {
        RunPath path = to.Glide;
        (glideX, glideZ, glideHeading) = ((float)path.Start.X, (float)path.Start.Z, (float)path.Start.Heading);
        glideRadius = (float)path.Radius;
        glideTurn = path.FirstTurn * (float)(path.First / path.Radius * 180 / Math.PI);
        glideStraight = (float)path.Straight;
        glideAlong = 0f;
        glideFrom = climb;
        downLayout = to;
        downCounted = -1000;
    }

    /// <summary>
    /// The best ground its crew can reach (AR37): turns of every size either way and distances from the shortest to the longest, each worked out to
    /// where it would come to rest, and the least bad taken. Once as it starts down, never each tick.
    /// </summary>
    DownLayout BestGlide()
    {
        VehiclePawn v = Vehicle;
        (double range, double least) = GlideReach();
        double radius = GlideRadius, energy = TouchEnergy, mass = MassKgNow();
        FlightBounds bounds = RunBounds();
        List<Pawn> people = OurPeople();
        DownLayout? best = null;
        double bestScore = double.MaxValue;
        for (int turn = 0; turn <= 180; turn += 20)
        {
            for (int way = turn == 0 ? 1 : -1; way <= 1; way += 2)
            {
                double turning = turn * Math.PI / 180 * radius, most = range - turning * ForcedLandingRule.TurnCosts;
                double from = Math.Max(0, least - turning);
                if (most < from) continue;
                for (int step = 0; step <= DistanceSteps; step++)
                {
                    RunPath path = ForcedLandingRule.Glide(Pose, radius, way * turn, from + (most - from) * step / DistanceSteps);
                    FlightPose end = path.At(path.Length);
                    if (!bounds.Contains(end.X, end.Z)) break;
                    DownLayout layout = DownLayout.Build(this, path, energy, mass);
                    double score = layout.Score(v, people);
                    if (score >= bestScore) continue;
                    (best, bestScore) = (layout, score);
                }
            }
        }
        // Nothing of the map in reach (out beyond its edge): straight on, and the edge holds it.
        best ??= DownLayout.Build(this, ForcedLandingRule.Glide(Pose, radius, 0, least), energy, mass);
        best.Fill(v, people);
        return best;
    }

    /// <summary>How many distances are tried along each turn.</summary>
    const int DistanceSteps = 6;

    /// <summary>The people and animals its crew would not slide into: those of its own faction and its friends.</summary>
    List<Pawn> OurPeople()
    {
        VehiclePawn v = Vehicle;
        var people = new List<Pawn>();
        foreach (Pawn pawn in v.Map.mapPawns.AllPawnsSpawned)
        {
            if (pawn is VehiclePawn || pawn.Faction == null || v.Faction == null || pawn.HostileTo(v.Faction)) continue;
            people.Add(pawn);
        }
        return people;
    }

    /// <summary>How far along its glide it is, cells.</summary>
    internal double GlideAlong => glideAlong;

    /// <summary>Seconds until it touches down, for the player.</summary>
    public int SecondsToTouchDown => down switch
    {
        DownHow.Glides => Mathf.CeilToInt((float)Math.Max(0, GlidePath.Length - glideAlong) / Mathf.Max(0.5f, (Mathf.Max(speed, TouchSpeed) + TouchSpeed) / 2f)),
        DownHow.Falls => Mathf.CeilToInt(climb * Props.fallSeconds),
        _ => 0,
    };

    // ---- Pointing it somewhere else ----

    /// <summary>Why it cannot be pointed at other ground now, or null.</summary>
    public string? PointDownRefusal()
    {
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (Down == DownHow.Slides || (Down == DownHow.Glides && climb < TooLowToTurn)) return "PhobosFlight_RefuseTooLow".Translate(who).Resolve();
        return Down == DownHow.Glides ? null : "PhobosFlight_RefuseCannotSteer".Translate(who).Resolve();
    }

    /// <summary>Under this share of its flight height it is committed (authored).</summary>
    const float TooLowToTurn = 0.08f;

    /// <summary>The way down to a cell laid out, or why it cannot be taken: too far for its glide, or nearer than it can come down in.</summary>
    internal DownLayout? PointAt(IntVec3 cell, out string? refusal)
    {
        refusal = PointDownRefusal();
        if (refusal != null) return null;
        (double range, double least) = GlideReach();
        float px = cell.x + 0.5f, pz = cell.z + 0.5f;
        if (!cell.InBounds(Vehicle.Map) || !InsideBounds(px, pz)) refusal = "PhobosFlight_PointEdge".Translate().Resolve();
        RunPath path = ForcedLandingRule.GlideTo(Pose, GlideRadius, px, pz);
        double cost = ForcedLandingRule.Cost(path);
        if (cost > range + 0.5) refusal ??= "PhobosFlight_PointFar".Translate().Resolve();
        else if (path.Length < least - 0.5) refusal ??= "PhobosFlight_PointNear".Translate().Resolve();
        if (refusal != null) return null;
        DownLayout layout = DownLayout.Build(this, path, TouchEnergy, MassKgNow());
        layout.Fill(Vehicle, OurPeople());
        return layout;
    }

    /// <summary>Points it at other ground to come down on (AR37). False, and why, where it cannot reach it.</summary>
    public bool PointDown(IntVec3 cell)
    {
        if (PointAt(cell, out string? refusal) is not { } layout)
        {
            Messages.Message("PhobosFlight_MsgPointRefused".Translate(Vehicle.LabelShort.Named("VEHICLE"), refusal!.Named("WHY")).Resolve(), Vehicle, MessageTypeDefOf.RejectInput,
                historical: false);
            return false;
        }
        SetGlide(layout);
        Seen.Note("aircraft.pointed-down", Vehicle);
        return true;
    }

    /// <summary>The outline of the ground it can still reach: the farthest touch-down for each turn, left to right.</summary>
    public List<Vector3> ReachOutline()
    {
        var points = new List<Vector3>();
        (double range, _) = GlideReach();
        double radius = GlideRadius;
        for (int turn = -180; turn <= 180; turn += 10)
        {
            double straight = range - Math.Abs(turn) * Math.PI / 180 * radius * ForcedLandingRule.TurnCosts;
            if (straight < 0) continue;
            RunPath path = ForcedLandingRule.Glide(Pose, radius, turn, straight);
            FlightPose end = path.At(path.Length);
            points.Add(new Vector3((float)end.X, 0f, (float)end.Z));
        }
        return points;
    }

    /// <summary>The way down laid out for drawing, its people counted again each second; null while it is not gliding or sliding.</summary>
    internal DownLayout? DownLayoutNow()
    {
        if (Down is not (DownHow.Glides or DownHow.Slides)) return null;
        if (downLayout == null)
        {
            // After a load.
            downLayout = DownLayout.Build(this, Down == DownHow.Glides ? GlidePath
                : ForcedLandingRule.Glide(new FlightPose(slideX, slideZ, slideHeading), 1, 0, 0), Down == DownHow.Glides ? TouchEnergy : slideTouch, MassKgNow());
            downCounted = -1000;
        }
        int now = Find.TickManager.TicksGame;
        if (now - downCounted >= TicksPerSecond || now < downCounted)
        {
            downCounted = now;
            downLayout.Fill(Vehicle, OurPeople());
        }
        return downLayout;
    }

    /// <summary>What a way down comes to, in words: that it can be mended there or would be wrecked and why, and who is in the way.</summary>
    internal static string DownWords(DownLayout layout)
    {
        string text = layout.Wreck is { } wreck ? "PhobosFlight_DownWrecked".Translate(wreck.Named("WHY")).Resolve()
            : (layout.Slide.IntoWalls > 0.02 ? "PhobosFlight_DownHits" : "PhobosFlight_DownOpen").Translate().Resolve();
        if (layout.InTheWay.Count > 0) text += "\n" + "PhobosFlight_DownInTheWay".Translate(layout.InTheWay.Count.Named("COUNT")).Resolve();
        return text;
    }

    // ---- Each tick of it ----

    void DownStep(float dt)
    {
        switch (down)
        {
            case DownHow.Falls:
                FallStep(dt);
                break;
            case DownHow.Glides:
                // Hit again on the way down, there may be nobody left to steer it, or nothing left to steer it by.
                if (!CanSteerDown)
                {
                    down = DownHow.Falls;
                    slideHeading = heading;
                    Seen.Note("aircraft.coming-down", Vehicle, "lost on the way down", "LostControl");
                    break;
                }
                GlideStep(dt);
                break;
            case DownHow.Slides:
                SlideStep(dt);
                break;
        }
    }

    /// <summary>Nobody steers it: it carries on a little way, turning as it goes.</summary>
    void FallStep(float dt)
    {
        speed = Mathf.Max(0f, speed - Props.accelerationCellsPerSecond * dt);
        double rad = slideHeading * Math.PI / 180;
        (x, z) = Clamped(x + (float)Math.Sin(rad) * speed * dt, z + (float)Math.Cos(rad) * speed * dt);
        heading = (float)FlightPathRule.Normalise(heading + SpinDegreesPerSecond * dt);
        SyncPosition();
        climb = Mathf.Max(0f, climb - dt / Props.fallSeconds);
        if (climb <= 0f) Fallen();
    }

    /// <summary>How fast it turns about itself with nobody steering it (authored, for the eye alone).</summary>
    const float SpinDegreesPerSecond = 70f;

    /// <summary>Along the way down to its end: at its gliding speed, slowed to its touch-down speed over the last of it, lower by as much as it has come.</summary>
    void GlideStep(float dt)
    {
        RunPath path = GlidePath;
        double left = Math.Max(0, path.Length - glideAlong);
        float touch = TouchSpeed;
        double wanted = Math.Min(Math.Max(GlideSpeed, touch), Math.Sqrt(touch * touch + 2 * Props.accelerationCellsPerSecond * left));
        speed = (float)FlightPathRule.NextSpeed(speed, 1e6, wanted, Props.accelerationCellsPerSecond, dt);
        glideAlong += Mathf.Max(speed, 0.5f) * dt;
        FlightPose pose = path.At(Math.Min(glideAlong, path.Length));
        (x, z, heading) = ((float)pose.X, (float)pose.Z, (float)pose.Heading);
        climb = path.Length <= 0 ? 0f : glideFrom * Mathf.Clamp01(1f - glideAlong / (float)path.Length);
        SyncPosition();
        if (climb <= 0f) BeginSlide();
    }

    /// <summary>Down, and sliding.</summary>
    void BeginSlide()
    {
        VehiclePawn v = Vehicle;
        // One that came down beyond the map's edge is held at it: there is no ground of ours out there.
        (x, z) = Clamped(x, z);
        climb = 0f;
        down = DownHow.Slides;
        (slideX, slideZ, slideHeading) = (x, z, heading);
        slideTouch = slideEnergy = (float)TouchEnergy;
        slideWalls = slideGone = 0f;
        slideCell = 0;
        slideStruck.Clear();
        slideGround = new SlideGround(v, new FlightPose(slideX, slideZ, slideHeading));
        SyncPosition();
        SoundDefOf.MetalHitImportant.PlayOneShot(new TargetInfo(v.Position, v.Map));
        FleckMaker.ThrowDustPuffThick(TrueCenter, v.Map, 3f, new Color(0.6f, 0.55f, 0.45f));
        Meet(0);
    }

    /// <summary>The ground it slides over, made again after a load with what it has already met behind it.</summary>
    SlideGround Ground()
    {
        if (slideGround != null) return slideGround;
        slideGround = new SlideGround(Vehicle, new FlightPose(slideX, slideZ, slideHeading));
        SlideCell last = default;
        for (int i = 0; i <= slideCell; i++) last = slideGround.Look(i);
        slideDrag = last.Drag;
        slideGround.Standing.Clear();
        return slideGround;
    }

    /// <summary>Its front reaches the next row of its slide: what stands there takes the blow or breaks, and whoever is there is struck.</summary>
    void Meet(int step)
    {
        VehiclePawn v = Vehicle;
        Map map = v.Map;
        SlideGround ground = Ground();
        SlideCell cell = ground.Look(step);
        slideDrag = cell.Drag;
        Strike(ground.Row, map);
        if (cell.Swallows)
        {
            slideEnergy = 0f;
            Slid(swallowed: true);
            return;
        }
        if (cell.Stands <= 0) return;
        double mass = MassKgNow(), before = slideEnergy, blow = ForcedLandingRule.BlowFor(mass, before);
        double left = ForcedLandingRule.AfterBlow(before, mass, cell.Stands);
        slideWalls += (float)(before - left);
        slideEnergy = (float)left;
        var by = new DamageInfo(DamageDefOf.Blunt, (float)Math.Min(blow, 5000), instigator: v);
        // It breaks what it goes on through; what stops it takes the blow.
        for (int i = ground.Standing.Count - 1; i >= 0; i--)
        {
            Thing thing = ground.Standing[i];
            if (thing.Destroyed) continue;
            if (left > 0) thing.Kill(by);
            else thing.TakeDamage(new DamageInfo(DamageDefOf.Blunt, (float)Math.Min(blow, 5000) / ground.Standing.Count, instigator: v));
        }
        if (ground.Other is { Destroyed: false, Spawned: true } other)
            other.statHandler.TakeDamage(new DamageInfo(DamageDefOf.Blunt, (float)Math.Min(blow, 2000), instigator: v), new IntVec2(0, 0));
        if (left > 0)
        {
            ground.GaveWay();
            for (int i = 0; i < ground.Row.Count; i++)
            {
                if (ground.Row[i].GetRoof(map) is { isThickRoof: false }) map.roofGrid.SetRoof(ground.Row[i], null);
            }
        }
        SoundDefOf.MetalHitImportant.PlayOneShot(new TargetInfo(v.Position, map));
        FleckMaker.ThrowDustPuffThick(TrueCenter, map, 2.5f, new Color(0.55f, 0.55f, 0.55f));
        if (left <= 0) Slid(swallowed: false);
    }

    void Strike(List<IntVec3> row, Map map)
    {
        for (int i = 0; i < row.Count; i++)
        {
            List<Thing> things = row[i].GetThingList(map);
            for (int k = things.Count - 1; k >= 0; k--)
            {
                if (things[k] is not Pawn { Spawned: true, Dead: false } pawn || pawn is VehiclePawn || !slideStruck.Add(pawn)) continue;
                pawn.TakeDamage(new DamageInfo(DamageDefOf.Blunt, (float)ForcedLandingRule.StruckHarm(slideEnergy), instigator: Vehicle));
                if (Seen.Wants("aircraft.slide-struck", Vehicle)) Seen.Note("aircraft.slide-struck", Vehicle, pawn.LabelShort);
            }
        }
    }

    /// <summary>One tick of the slide: slower by what the ground takes, its nose coming round to the nearest square heading.</summary>
    void SlideStep(float dt)
    {
        _ = Ground();
        float landing = LiftOffSpeed;
        speed = Mathf.Max(0.25f, landing * Mathf.Sqrt(slideEnergy));
        float move = speed * dt;
        double rad = slideHeading * Math.PI / 180;
        float wasX = x, wasZ = z;
        (x, z) = Clamped(x + (float)Math.Sin(rad) * move, z + (float)Math.Cos(rad) * move);
        slideGone += move;
        slideEnergy = Mathf.Max(0f, slideEnergy - (float)(slideDrag / Math.Max(1, Props.LandingRollCells)) * move);
        heading = (float)FlightPathRule.TurnToward(heading, FlightPathRule.NearestOfFour(slideHeading), SlewDegreesPerSecond * dt);
        SyncPosition();
        if (slideEnergy <= 0f || Mathf.Abs(x - wasX) + Mathf.Abs(z - wasZ) < 1e-5f)
        {
            Slid(swallowed: false);
            return;
        }
        if (slideGone < slideCell + 1) return;
        slideCell++;
        // Its broken belly leaves fuel behind it, and dust above.
        if (slideCell % 2 == 0) Trail();
        Meet(slideCell);
    }

    const float SlewDegreesPerSecond = 25f;

    void Trail()
    {
        VehiclePawn v = Vehicle;
        double rad = slideHeading * Math.PI / 180, back = Math.Max(v.VehicleDef.Size.x, v.VehicleDef.Size.z) / 2.0;
        var cell = new IntVec3((int)Math.Floor(x - Math.Sin(rad) * back), 0, (int)Math.Floor(z - Math.Cos(rad) * back));
        if (!cell.InBounds(v.Map)) return;
        FleckMaker.ThrowDustPuffThick(cell.ToVector3Shifted(), v.Map, 2f, new Color(0.6f, 0.55f, 0.45f));
        if (BurningFuel(v) is { Fuel: > 1f }) FilthMaker.TryMakeFilth(cell, v.Map, CrashDefOf.Filth_Fuel);
    }

    // ---- And what it cost ----

    /// <summary>The slide is over: hurt by its speed and by what it hit, spilling fuel by how much it was hurt, and wrecked only where it hit too hard or
    /// rests where nothing can stand.</summary>
    void Slid(bool swallowed)
    {
        VehiclePawn v = Vehicle;
        (IntVec3 cell, Rot4 rot, string? blocked) = Ground().Rest(new FlightPose(x, z, slideHeading));
        double share = ForcedLandingRule.PartShare(slideTouch, slideWalls);
        string? wreck = swallowed ? "PhobosFlight_SpotGround".Translate().Resolve()
            : slideWalls > ForcedLandingRule.WreckedAbove ? "PhobosFlight_DownTooHard".Translate().Resolve() : blocked;
        string left = wreck != null ? "wrecked" : IsRaider ? "raiders" : "mendable";
        if (Seen.Wants("aircraft.slid", v, left))
        {
            double drawn = DownLayoutNow()?.Slide.Cells ?? -1;
            Seen.Note("aircraft.slid", v, wreck, left, new List<KeyValuePair<string, double>>
            {
                new("cells", slideGone), new("drawn", drawn), new("apart", Math.Abs(slideGone - drawn)), new("touch", slideTouch), new("walls", slideWalls), new("parts", share),
            });
        }
        HurtAboard(v, (float)ForcedLandingRule.CrewHarm(slideTouch, slideWalls));
        End(cell, rot, wreck, share);
    }

    /// <summary>It fell with nobody to steer it.</summary>
    void Fallen()
    {
        VehiclePawn v = Vehicle;
        (x, z) = Clamped(x, z);
        Rot4 rot = FlightRules.Rot4For(heading);
        IntVec3 cell = FlightRules.CellFor(v, x, z, new Rot8(rot));
        string? wreck = FlightRules.SpotRefusal(v, cell, rot, forced: true);
        Seen.Note("aircraft.fell", v, wreck, wreck != null ? "wrecked" : IsRaider ? "raiders" : "mendable");
        SoundDefOf.MetalHitImportant.PlayOneShot(new TargetInfo(v.Position, v.Map));
        FleckMaker.ThrowDustPuffThick(TrueCenter, v.Map, 4f, new Color(0.6f, 0.55f, 0.45f));
        HurtAboard(v, (float)FlightPathRule.ForcedLandingHarm(0));
        End(cell, rot, wreck, ForcedLandingRule.FallPartShare);
    }

    /// <summary>The end of either: its parts hurt, its fuel spilt, and down for good or to be mended.</summary>
    void End(IntVec3 cell, Rot4 rot, string? wreck, double share)
    {
        VehiclePawn v = Vehicle;
        NamedArgument who = v.LabelShort.Named("VEHICLE");
        aside = 0f;
        if (wreck == null)
        {
            HurtParts(v, (float)share);
            if (IsRaider)
            {
                RaiderRests(cell, rot, share);
                return;
            }
            if (v.GetStatValue(VehicleStatDefOf.BodyIntegrity) < 0.01f) wreck = "PhobosFlight_WhyAirframe".Translate().Resolve();
        }
        if (wreck != null)
        {
            Spill(v, 1);
            Wreck(cell, wreck);
            return;
        }
        PutDown(cell, rot);
        downed = true;
        CrushPlants(v);
        LandingSurface.OnTouchDown(v, rolling: false);
        double burnt = Spill(v, share);
        if (v.Faction == Faction.OfPlayer)
        {
            Messages.Message((burnt > 0 ? "PhobosFlight_MsgDownBurning" : "PhobosFlight_MsgDownMendable").Translate(who).Resolve(), v, MessageTypeDefOf.NegativeEvent);
        }
        VehicleStory.HardLanding(v);
        EnginesOffAfterLanding(v);
    }

    /// <summary>Every part loses a share of its full health; a practised pilot saves some of it.</summary>
    internal static void HurtParts(VehiclePawn v, float share)
    {
        if (VehicleSystemsMod.Settings.showOnly) return;
        share *= VehiclePractice.LandingFactor(v);
        CompPhobosVehicleSystems? comp = CompPhobosVehicleSystems.Of(v);
        foreach (VehicleComponent part in v.statHandler.components.ToList())
        {
            if (part.Health <= 0f) continue;
            if (comp != null) comp.BreakPart(part, share);
            else part.SetHealth(part.Health - share * part.MaxHealth);
        }
        v.statHandler.MarkAllDirty();
    }

    /// <summary>Its fuel where it burns: none for one driven by electricity.</summary>
    static CompFueledTravel? BurningFuel(VehiclePawn v) => v.CompFueledTravel is { } fuel && !fuel.Props.ElectricPowered ? fuel : null;

    /// <summary>
    /// Fuel runs from its broken tanks over the ground (AR38), and may catch, by how much of it there is; then it burns by the game's own rules, and
    /// what it carries may go up with it by the mods' own. Returns the fuel that caught.
    /// </summary>
    static double Spill(VehiclePawn v, double share)
    {
        if (BurningFuel(v) is not { } fuel || fuel.Fuel <= 0f || VehicleSystemsMod.Settings.showOnly) return 0;
        Map map = v.Map;
        double spilt = ForcedLandingRule.Spilled(fuel.Fuel, share);
        fuel.ConsumeFuel((float)spilt);
        bool burning = CompPhobosVehicleSystems.Of(v)?.FireShare > 0f || v.HasAttachment(ThingDefOf.Fire);
        List<IntVec3> cells = v.OccupiedRect().ExpandedBy(1).Cells.Where(c => c.InBounds(map) && c.Walkable(map)).InRandomOrder().ToList();
        int pools = Mathf.Clamp(Mathf.CeilToInt((float)spilt / UnitsPerPool), 1, cells.Count);
        for (int i = 0; i < pools && i < cells.Count; i++) FilthMaker.TryMakeFilth(cells[i], map, CrashDefOf.Filth_Fuel);
        bool caught = Rand.Chance((float)ForcedLandingRule.FireChance(spilt, burning));
        if (caught)
        {
            for (int i = 0; i < pools && i < cells.Count; i += 3) FireUtility.TryStartFireIn(cells[i], map, 0.6f, v);
            v.TryAttachFire(0.6f, v);
        }
        if (Seen.Wants("aircraft.fuel-spilt", v, caught ? "burns" : "wets"))
        {
            Seen.Note("aircraft.fuel-spilt", v, variant: caught ? "burns" : "wets", values: new List<KeyValuePair<string, double>>
            {
                new("spilt", spilt), new("left", fuel.Fuel), new("chance", ForcedLandingRule.FireChance(spilt, burning)),
            });
        }
        return caught ? spilt : 0;
    }

    /// <summary>The fuel in one pool on the ground (authored).</summary>
    const float UnitsPerPool = 12f;

    // ---- Shot at (AR35, AR45, and the way out under fire) ----

    /// <summary>When something hostile last aimed at it, in ticks (derived, not saved).</summary>
    int aimedAt = -100000;

    /// <summary>Whether somebody has it in their sights, or had until a few seconds ago.</summary>
    public bool UnderFire => Find.TickManager.TicksGame - aimedAt <= UnderFireTicks && aimedAt <= Find.TickManager.TicksGame;

    const int UnderFireTicks = 300;

    /// <summary>Once a second over a map: whether anything hostile to it is aiming at it.</summary>
    void AimLook()
    {
        VehiclePawn v = Vehicle;
        if (v.Faction == null) return;
        foreach (IAttackTarget target in v.Map.attackTargetsCache.GetPotentialTargetsFor(v))
        {
            if (!AimsAt(target.Thing, v)) continue;
            aimedAt = Find.TickManager.TicksGame;
            if (Emergencies && v.Faction == Faction.OfPlayer && v.AllPawnsAboard.Count > 0) GameComponent_PhobosFirstFire.Tell(v);
            return;
        }
    }

    static bool AimsAt(Thing thing, VehiclePawn v)
    {
        switch (thing)
        {
            case VehiclePawn other:
                if (other.CompVehicleTurrets is not { } turrets) return false;
                foreach (VehicleTurret turret in turrets.Turrets)
                {
                    if (turret.targetInfo.Thing == v) return true;
                }
                return false;
            case Pawn pawn:
                return pawn.stances?.curStance is Stance_Busy { focusTarg.Thing: { } aim } && aim == v;
            case Building_Turret turret:
                return turret.CurrentTarget.Thing == v;
            default:
                return false;
        }
    }

    // ---- What it says ----

    /// <summary>What is coming of it, for its inspect text: how it comes down and when, or null. How it is hurt is its sign's to say.</summary>
    string? EmergencyInspect()
    {
        if (Down is DownHow.Falls or DownHow.Glides)
            return ("PhobosFlight_InspectDown" + Down).Translate(SecondsToTouchDown.Named("SECONDS")).Resolve();
        return null;
    }

    /// <summary>
    /// The sign on its bar (AR40): D down, C coming down, H hurt, or null when it is whole. Each has its word, and what is wrong in its tip.
    /// </summary>
    public (string Letter, string Word, string Tip, bool Bad)? Sign()
    {
        if (!Emergencies) return null;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (Down != DownHow.None)
            return ("C", "PhobosFlight_SignComing".Translate().Resolve(), ("PhobosFlight_SignComingTip" + (Down == DownHow.Falls ? "Falls" : "")).Translate(who).Resolve(), true);
        FlightFitness fit = Fitness;
        if (!downed && !fit.Hurt && fit.HoldsTogether) return null;
        var lines = new List<string>();
        if (fit.Working < fit.Engines)
            lines.Add("PhobosFlight_SignEngines".Translate(fit.Working.Named("WORKING"), fit.Engines.Named("ENGINES"), ((float)fit.EngineShare).ToStringPercent().Named("SPEED")).Resolve());
        if (fit.Controls < FlightFitness.HurtControls)
            lines.Add("PhobosFlight_SignControls".Translate(fit.Controls.ToStringPercent().Named("SHARE"), ((float)AirCombatRule.LeastFlightControl).ToStringPercent().Named("LEAST")).Resolve());
        if (fit.Airframe < FlightFitness.HurtAirframe)
            lines.Add("PhobosFlight_SignAirframe".Translate(fit.Airframe.ToStringPercent().Named("SHARE"), fit.FailsBelow.ToStringPercent().Named("LEAST")).Resolve());
        string wrong = lines.ToLineList("  - ");
        // Mended where it stands, there is nothing left to say.
        if (downed && !Airborne && !fit.Hurt && fit.HoldsTogether) return null;
        if (downed && !Airborne) return ("D", "PhobosFlight_SignDown".Translate().Resolve(), ("PhobosFlight_SignDownTip".Translate(who).Resolve() + "\n\n" + wrong).TrimEnd(), true);
        return ("H", "PhobosFlight_SignHurt".Translate().Resolve(), ("PhobosFlight_SignHurtTip".Translate(who).Resolve() + "\n\n" + wrong).TrimEnd(), !fit.HoldsTogether);
    }
}

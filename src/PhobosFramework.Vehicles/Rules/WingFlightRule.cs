using System;

namespace Phobos.Framework.Rules;

/// <summary>An aircraft flying on its wings: where it is, the way it points, how fast it is turning (degrees a second, clockwise above 0) and its speed.</summary>
public readonly record struct WingFlight(double X, double Z, double Heading, double TurnRate, double Speed)
{
    public FlightPose Pose => new(X, Z, Heading);
}

/// <summary>
/// What an aircraft's Def says of its flight on wings (docs/development/aeroplane-flight.md, PF2 and PF3): cells a second, degrees a second, seconds.
/// </summary>
/// <param name="Speed">Its speed on a straight.</param>
/// <param name="TurnSpeed">Its speed turning and circling.</param>
/// <param name="LeastSpeed">The least it flies at: the speed it leaves a strip at.</param>
/// <param name="Acceleration">How fast its speed changes, each second.</param>
/// <param name="TurnRate">The fastest it turns.</param>
/// <param name="EaseSeconds">How long its turn takes to build from none to its fastest, and to ease off again.</param>
public readonly record struct WingFigures(double Speed, double TurnSpeed, double LeastSpeed, double Acceleration, double TurnRate, double EaseSeconds)
{
    /// <summary>The radius its ways are laid at: a little wider than its tightest turn at its turning speed, so that an error can still be steered out.</summary>
    public double TurnRadius => OrbitRule.TightestRadius(TurnSpeed, TurnRate) * WingFlightRule.RadiusMargin;

    /// <summary>The smallest circle it can hold: the radius its ways are laid at.</summary>
    public double LeastCircle => TurnRadius;
}

/// <summary>
/// Flight on wings over a map (D'thorga Framework 0.967.0; docs/development/aeroplane-flight.md, PF1 to PF6 and PF10): an aircraft that must keep
/// moving goes only where its nose points, and its nose turns at a rate that eases in and out. Its ways are the attack runs' turn-straight-turn
/// paths (<see cref="AttackRunRule.Ways"/>), followed by the turn the way makes just ahead and a gentle pull back onto its line. The ideas are
/// those of potemkinvillager's transport aircraft, told in our own words in the record; the rules and figures are ours. Game-free and tested.
/// </summary>
public static class WingFlightRule
{
    /// <summary>How much wider than its tightest turn a way is laid (authored).</summary>
    public const double RadiusMargin = 1.15;

    /// <summary>Asked to face a heading, the turn it wishes for is what would close the gap in this many seconds (authored).</summary>
    public const double FaceSeconds = 0.7;

    /// <summary>How strongly it turns back toward a way's or a circle's line, degrees a second for each degree off (authored).</summary>
    public const double PullBack = 0.9;

    /// <summary>How far it turns toward a way it is beside, degrees for each cell aside, and the most (authored).</summary>
    public const double AsideDegreesPerCell = 7, MostAsideDegrees = 35;

    /// <summary>How far ahead along a way it reads the turn coming, as seconds at its speed: from the first to the second (authored).</summary>
    public const double BendFromSeconds = 0.4, BendToSeconds = 0.8;

    /// <summary>How far on from where it was it looks for the nearest point of its way, cells, and the step it looks in (authored).</summary>
    public const double LookAheadCells = 3, LookStep = 0.05;

    /// <summary>How near a circle's line, cells, and how near its direction, degrees, counts as on it already (authored).</summary>
    public const double OnCircleCells = 2, OnCircleDegrees = 10;

    /// <summary>The step, degrees, in which the points of a circle are tried for the way onto it (authored).</summary>
    public const double CircleStep = 15;

    /// <summary>What a way that leaves the map is counted longer by, cells, so one over the map comes first (authored; PF10).</summary>
    public const double OutsidePenalty = 400;

    /// <summary>The turns of a way are flown at its turning speed from this many cells before one, and it slows this many seconds ahead of the last (authored).</summary>
    public const double SlowBeforeCells = 2, SlowAheadSeconds = 3;

    /// <summary>After take-off it climbs straight until this share of its flight height (PF6, authored; an aircraft's Def may say otherwise).</summary>
    public const double StraightClimbShare = 0.35;

    /// <summary>Where the map's edge is this close ahead, cells, it may turn from this share of its height (PF6, authored).</summary>
    public const double EdgeAheadCells = 40, EdgeClimbShare = 0.12;

    /// <summary>Just off the ground it climbs at this share of its rate, reaching the whole of it by a ninth of its height (authored).</summary>
    public const double ClimbFromShare = 0.35, ClimbGain = 6;

    // ---- Turning and moving (PF1, PF2) ----

    /// <summary>The turn rate it wishes for to come round to a heading, degrees a second, before its limits.</summary>
    public static double WishToFace(double heading, double wanted) => FlightPathRule.Turn(heading, wanted) / FaceSeconds;

    /// <summary>
    /// One step of turning (PF2): its turn rate moves toward the one wished for, never past its fastest, and never changing quicker than takes it
    /// from none to its fastest in <see cref="WingFigures.EaseSeconds"/>; its nose then turns at that rate. With no easing the rate is the wish.
    /// </summary>
    public static (double Heading, double TurnRate) Turned(double heading, double turnRate, double wish, double fastest, double easeSeconds, double seconds)
    {
        double wanted = Math.Clamp(wish, -fastest, fastest);
        double change = easeSeconds > 0 ? fastest / easeSeconds * seconds : double.PositiveInfinity;
        double rate = turnRate + Math.Clamp(wanted - turnRate, -change, change);
        return (FlightPathRule.Normalise(heading + rate * seconds), rate);
    }

    /// <summary>
    /// One step of flight (PF1, PF3): it turns by <see cref="Turned"/>, its speed moves toward the one wanted (never wanted under its least), and it
    /// moves where its nose now points and nowhere else.
    /// </summary>
    public static WingFlight Step(WingFlight now, double wish, double wantedSpeed, WingFigures figures, double seconds)
    {
        (double heading, double rate) = Turned(now.Heading, now.TurnRate, wish, figures.TurnRate, figures.EaseSeconds, seconds);
        double speed = FlightPathRule.NextSpeed(now.Speed, 1e6, Math.Max(figures.LeastSpeed, wantedSpeed), figures.Acceleration, seconds);
        double rad = heading * Math.PI / 180;
        return new WingFlight(now.X + Math.Sin(rad) * speed * seconds, now.Z + Math.Cos(rad) * speed * seconds, heading, rate, speed);
    }

    // ---- Following a way ----

    /// <summary>
    /// Where it is on a way and the turn rate it wishes for to follow it: the turn the way makes just ahead, and a pull back onto its line. Gives how
    /// far along it now is (looked for a little way on from where it was) and how far to the right of the line it is, cells (left where negative).
    /// </summary>
    public static (double Along, double Aside, double Wish) Follow(RunPath way, double along, WingFlight now)
    {
        double nearest = along, least = double.PositiveInfinity;
        for (double s = along; s <= along + LookAheadCells; s += LookStep)
        {
            FlightPose p = way.At(s);
            double off = (p.X - now.X) * (p.X - now.X) + (p.Z - now.Z) * (p.Z - now.Z);
            if (off >= least) continue;
            (nearest, least) = (s, off);
        }
        FlightPose here = way.At(nearest);
        double aside = AttackRunRule.OnLine(here, now.X, now.Z).Aside;
        double bend = FlightPathRule.Turn(way.At(nearest + now.Speed * BendFromSeconds).Heading, way.At(nearest + now.Speed * BendToSeconds).Heading)
            / (BendToSeconds - BendFromSeconds);
        double toward = here.Heading - Math.Clamp(aside * AsideDegreesPerCell, -MostAsideDegrees, MostAsideDegrees);
        return (nearest, aside, bend + PullBack * FlightPathRule.Turn(now.Heading, toward));
    }

    /// <summary>The speed it wants on a way (PF3): its turning speed in and near the way's turns, its speed on the straight between.</summary>
    public static double Pace(RunPath way, double along, double speed, WingFigures figures) =>
        along < way.First + SlowBeforeCells || along + speed * SlowAheadSeconds > way.First + way.Straight ? figures.TurnSpeed : figures.Speed;

    /// <summary>
    /// The way to a point, arriving from whichever side is soonest: one turn and then straight at it. Where a way over the map is no longer than
    /// the shortest by a full circle, it comes first (PF10). The point may lie inside one of its two turning circles, never both.
    /// </summary>
    public static RunPath ToPoint(FlightPose from, double x, double z, double radius, FlightBounds bounds)
    {
        RunPath? best = null, inside = null;
        for (int turn = -1; turn <= 1; turn += 2)
        {
            if (TurnThenStraight(from, x, z, radius, turn) is not { } way) continue;
            if (best == null || way.Length < best.Value.Length) best = way;
            if ((inside == null || way.Length < inside.Value.Length) && way.Inside(bounds)) inside = way;
        }
        // On top of the point already: straight on.
        if (best == null) return new RunPath(from, radius, 0, 0, 0, 0, 0);
        return inside != null && inside.Value.Length <= best.Value.Length + 2 * Math.PI * radius ? inside.Value : best.Value;
    }

    /// <summary>One turn this way round and then straight at a point; null where the point lies inside that turn's circle.</summary>
    static RunPath? TurnThenStraight(FlightPose from, double x, double z, double radius, int turn)
    {
        double heading = from.Heading * Math.PI / 180;
        // The circle's centre lies a radius to the side it turns to, as RunPath's own turns have it.
        double cx = from.X + turn * Math.Cos(heading) * radius, cz = from.Z - turn * Math.Sin(heading) * radius;
        double dx = x - cx, dz = z - cz, d = Math.Sqrt(dx * dx + dz * dz);
        if (d < radius) return null;
        // It leaves the circle pointing at the point: the bearing to it from the centre, turned by the angle the radius is seen under from there.
        double leaves = Math.Atan2(dx, dz) + turn * Math.Asin(Math.Min(1, radius / d));
        double arc = (turn * (leaves - heading)) % (2 * Math.PI);
        if (arc < 0) arc += 2 * Math.PI;
        if (arc > 2 * Math.PI - 1e-9) arc = 0;
        return new RunPath(from, radius, turn, arc * radius, Math.Sqrt(Math.Max(0, d * d - radius * radius)), 0, 0);
    }

    // ---- Circling (PF4) ----

    /// <summary>
    /// The turn rate it wishes for to fly round a centre: the steady turn the circle needs at its speed, and a pull toward the circle's line
    /// (<see cref="OrbitRule.Heading"/>).
    /// </summary>
    public static double CircleWish(WingFlight now, double cx, double cz, double radius, bool clockwise)
    {
        double steady = radius <= 0 ? 0 : now.Speed / radius * 180 / Math.PI;
        double wanted = OrbitRule.Heading(now.X, now.Z, cx, cz, radius, clockwise, now.Heading);
        return (clockwise ? steady : -steady) + PullBack * FlightPathRule.Turn(now.Heading, wanted);
    }

    /// <summary>How far off a circle it is: cells from its line, and degrees from the way round it goes there.</summary>
    public static (double Cells, double Degrees) OffCircle(FlightPose now, double cx, double cz, double radius, bool clockwise)
    {
        double dx = now.X - cx, dz = now.Z - cz;
        double along = FlightPathRule.Normalise(Math.Atan2(dx, dz) * 180 / Math.PI + (clockwise ? 90 : -90));
        return (Math.Abs(Math.Sqrt(dx * dx + dz * dz) - radius), Math.Abs(FlightPathRule.Turn(now.Heading, along)));
    }

    /// <summary>Whether it is on a circle already, near enough to steer round it with no way laid.</summary>
    public static bool OnCircle(FlightPose now, double cx, double cz, double radius, bool clockwise)
    {
        (double cells, double degrees) = OffCircle(now, cx, cz, radius, clockwise);
        return cells < OnCircleCells && degrees < OnCircleDegrees;
    }

    /// <summary>
    /// The shortest way onto a circle (PF4), joining it along its edge from any side, the way round it goes; one that stays over the map comes
    /// first (PF10). It never crosses the centre first, and never stops. Its last turn is the way the circle goes, so she rolls from the one
    /// into the other without swinging the other way first.
    /// </summary>
    public static RunPath OntoCircle(FlightPose from, double cx, double cz, double radius, bool clockwise, double turnRadius, FlightBounds bounds)
    {
        RunPath? best = null;
        double cost = double.PositiveInfinity;
        for (double bearing = 0; bearing < 360; bearing += CircleStep)
        {
            FlightPose on = new FlightPose(cx, cz, bearing).Ahead(radius);
            var joins = new FlightPose(on.X, on.Z, FlightPathRule.Normalise(bearing + (clockwise ? 90 : -90)));
            foreach (RunPath way in AttackRunRule.Ways(from, joins, turnRadius))
            {
                if (way.LastTurn != (clockwise ? 1 : -1) && way.Last > 1e-6) continue;
                double length = way.Length;
                if (length >= cost) continue;
                double counted = length + (way.Inside(bounds) ? 0 : OutsidePenalty);
                if (counted >= cost) continue;
                (best, cost) = (way, counted);
            }
        }
        // Turning the same way twice always has an answer, so there is always a best.
        return best!.Value;
    }

    /// <summary>The smallest circle it holds, cells: the radius its ways are laid at, so a way's last turn fits inside any circle it joins.</summary>
    public static double CircleRadius(double wanted, WingFigures figures) => Math.Max(wanted, figures.TurnRadius);

    // ---- After take-off (PF6) ----

    /// <summary>One step's climb as a share of its flight height: slow just off the ground, its whole rate from a ninth of the way up.</summary>
    public static double ClimbShare(double climb, double climbSeconds, double seconds) =>
        climbSeconds <= 0 ? 1 : seconds / climbSeconds * Math.Clamp(ClimbFromShare + Math.Max(0, climb) * ClimbGain, ClimbFromShare, 1);

    /// <summary>
    /// Whether it may make its first turn after take-off (PF6): high enough, or, where the map's edge is close ahead, sooner.
    /// </summary>
    public static bool MayTurnAfterTakeOff(FlightPose now, double climb, double straightShare, FlightBounds bounds)
    {
        if (climb >= straightShare) return true;
        FlightPose ahead = now.Ahead(EdgeAheadCells);
        return climb >= Math.Min(straightShare, EdgeClimbShare) && !bounds.Contains(ahead.X, ahead.Z);
    }

    // ---- Landing (PF7 to PF9) ----

    /// <summary>On final and this close to the strip, cells, it goes round if it is this far aside, cells, or this far off the strip's line, degrees (authored).</summary>
    public const double GoRoundInsideCells = 14, GoRoundAsideCells = 0.8, GoRoundDegrees = 4;

    /// <summary>On final and close in, it goes round if it is this share of its flight height above the height it should have there (authored).</summary>
    public const double GoRoundHighShare = 0.15;

    /// <summary>How many times it goes round for a strip that stays blocked before it gives the landing up and circles (authored).</summary>
    public const int GoRoundsForABlockedStrip = 3;

    /// <summary>How many times it goes round for one landing, whatever the cause, before it gives the landing up and circles (authored).</summary>
    public const int MostGoRounds = 6;

    /// <summary>Over the last cells before the strip it flattens out: its height there is this share of the straight line down, rising to all of it (authored).</summary>
    public const double FlareCells = 12, FlareShare = 0.55;

    /// <summary>Over the last cells it flies this much slower than its approach speed, cells a second, and never under its least (authored).</summary>
    public const double ShortFinalCells = 15, ShortFinalSlower = 0.6;

    /// <summary>The quickest it comes down on an approach: its whole height in this many seconds (authored).</summary>
    public const double SinkSeconds = 6;

    /// <summary>On the strip its nose comes onto the strip's line at this rate, degrees a second (authored).</summary>
    public const double RolloutDegreesPerSecond = 10;

    /// <summary>On the strip and aside of its line, its nose points back toward the line by this much for each cell aside, degrees, up to the most (authored).</summary>
    public const double RolloutAsideDegreesPerCell = 6, RolloutMostAsideDegrees = 5;

    /// <summary>Over the first half of its roll it brakes at this share of what would stop it at the strip's end; over the second, all of it (PF9, authored).</summary>
    public const double LightBrakingShare = 0.6;

    /// <summary>The slowest it rolls before it is stopped, cells a second (authored).</summary>
    public const double LeastRollSpeed = 0.25;

    /// <summary>
    /// The length of the straight approach to a strip (PF7): the one wanted, shortened a cell at a time while its far end lies outside the part
    /// of the map it is held in, and never shorter than the least.
    /// </summary>
    public static double FinalCells(FlightPose strip, double wanted, double least, FlightBounds bounds)
    {
        double cells = Math.Max(wanted, least);
        while (cells > least)
        {
            FlightPose far = strip.Ahead(-cells);
            if (bounds.Contains(far.X, far.Z)) break;
            cells = Math.Max(least, cells - 1);
        }
        return cells;
    }

    /// <summary>The way in to a strip (PF7): onto its line so many cells before it begins. Past its end the way runs straight on down the line, which is the final.</summary>
    public static RunPath Approach(FlightPose from, FlightPose strip, double finalCells, double radius, FlightBounds bounds) =>
        AttackRunRule.Join(from, strip.Ahead(-finalCells), radius, bounds);

    /// <summary>Whether it goes round (PF8): on final, close in, and too far aside or off the strip's line to put down.</summary>
    public static bool GoesRound(double left, double aside, double degreesOff) =>
        left < GoRoundInsideCells && (Math.Abs(aside) > GoRoundAsideCells || Math.Abs(degreesOff) > GoRoundDegrees);

    /// <summary>Whether it goes round for its height (PF8): on final, close in, and still well above where it should be, as after a way in too
    /// short to come down over.</summary>
    public static bool TooHigh(double left, double climb, double descentCells) =>
        left < GoRoundInsideCells && climb > ApproachHeight(left, descentCells) + GoRoundHighShare;

    /// <summary>The speed it wants on final (PF3): its approach speed, a little slower over the last cells, never under its least.</summary>
    public static double FinalSpeed(double left, double approachSpeed, double leastSpeed) =>
        Math.Max(leastSpeed, approachSpeed - (left < ShortFinalCells ? ShortFinalSlower : 0));

    /// <summary>
    /// The height it wants with so many cells left to the strip, as a share of its flight height (PF7): falling in a straight line over the
    /// descent's length, and flattening out just above the strip.
    /// </summary>
    public static double ApproachHeight(double left, double descentCells)
    {
        if (left <= 0 || descentCells <= 0) return 0;
        double line = Math.Clamp(left / descentCells, 0, 1);
        return left < FlareCells ? line * (FlareShare + (1 - FlareShare) * left / FlareCells) : line;
    }

    /// <summary>Its height a step on, toward the one wanted: down no quicker than <see cref="SinkSeconds"/> allows, up at its climb rate.</summary>
    public static double HeightToward(double climb, double wanted, double climbSeconds, double seconds) =>
        wanted < climb ? Math.Max(wanted, climb - seconds / SinkSeconds) : Math.Min(1, Math.Min(wanted, climb + seconds / Math.Max(0.01, climbSeconds)));

    /// <summary>Whether it gives a landing up (PF8): gone round this often in all, or this often for a strip that stayed blocked.</summary>
    public static bool GivesUp(int goRounds, int blockedRounds) => goRounds >= MostGoRounds || blockedRounds >= GoRoundsForABlockedStrip;

    /// <summary>The way its nose should point on the strip (PF9): along it, and a little toward its line where it is aside (right where positive).</summary>
    public static double RolloutHeading(double stripHeading, double aside) =>
        stripHeading - Math.Clamp(aside * RolloutAsideDegreesPerCell, -RolloutMostAsideDegrees, RolloutMostAsideDegrees);

    /// <summary>
    /// One step of the roll after touching down (PF9): light braking over the first half of the strip, then all it takes to stop at its end; its
    /// nose brought onto the strip's line. <paramref name="left"/> is what is left of the strip, cells.
    /// </summary>
    public static WingFlight Rollout(WingFlight now, double stripHeading, double left, double rollCells, double seconds)
    {
        double heading = FlightPathRule.TurnToward(now.Heading, stripHeading, RolloutDegreesPerSecond * seconds);
        double stops = now.Speed * now.Speed / (2 * Math.Max(0.3, left));
        double speed = Math.Max(LeastRollSpeed, now.Speed - stops * (left > rollCells / 2 ? LightBrakingShare : 1) * seconds);
        double rad = heading * Math.PI / 180, move = Math.Min(Math.Max(0, left), speed * seconds);
        return new WingFlight(now.X + Math.Sin(rad) * move, now.Z + Math.Cos(rad) * move, heading, 0, speed);
    }

    // ---- How it looks from above (PF11) ----

    /// <summary>How quickly its lean follows its turn: the share of the gap closed in a second (authored, as the comparison page drew it).</summary>
    public const double BankEasePerSecond = 3;

    /// <summary>The most its picture is ever narrowed, whatever a Def says: a lean of this many degrees (authored).</summary>
    public const double MostLeanDegrees = 80;

    /// <summary>
    /// Its lean a step on (PF11), -1 for all the way left to 1 for all the way right: toward its turn rate as a share of its fastest, a share of
    /// the gap at a time, so that it never jumps. Off its wings the turn rate given is 0, and it comes level the same way.
    /// </summary>
    public static double BankToward(double bank, double turnRate, double fastestTurn, double seconds)
    {
        double wanted = fastestTurn > 0 ? Math.Clamp(turnRate / fastestTurn, -1, 1) : 0;
        return bank + (wanted - bank) * Math.Clamp(seconds * BankEasePerSecond, 0, 1);
    }

    /// <summary>How wide its picture is drawn across its nose's line while it leans, as a share of its own width: a wing seen from above at that
    /// lean, <paramref name="leanDegrees"/> at its fastest turn.</summary>
    public static double LeanWidth(double bank, double leanDegrees) =>
        Math.Cos(Math.Min(1, Math.Abs(bank)) * Math.Clamp(leanDegrees, 0, MostLeanDegrees) * Math.PI / 180);

    /// <summary>How much larger its picture is drawn at this height (PF11): by <paramref name="growShare"/> at its flying height, by nothing on the ground.</summary>
    public static double Grow(double climb, double growShare) => 1 + Math.Max(0, growShare) * Math.Clamp(climb, 0, 1);

    /// <summary>The look of an aircraft pointing <paramref name="heading"/>: <paramref name="width"/> across its nose's line, and
    /// <paramref name="grow"/> both ways.</summary>
    public static WingLook Look(double heading, double width, double grow)
    {
        double rad = heading * Math.PI / 180, sin = Math.Sin(rad), cos = Math.Cos(rad), across = width * grow;
        return new WingLook(across * cos * cos + grow * sin * sin, (grow - across) * sin * cos, across * sin * sin + grow * cos * cos);
    }
}

/// <summary>
/// How an aircraft's picture is drawn about its centre (PF11): each point's place east and north of the centre becomes
/// (<see cref="XX"/> east + <see cref="XZ"/> north, <see cref="XZ"/> east + <see cref="ZZ"/> north). Made by <see cref="WingFlightRule.Look"/>;
/// everything drawn of it goes through the one look, so its wings, propellers and guns stay together.
/// </summary>
public readonly record struct WingLook(double XX, double XZ, double ZZ)
{
    /// <summary>Where a point is drawn, about this centre.</summary>
    public (double X, double Z) Point(double x, double z, double centreX, double centreZ)
    {
        double east = x - centreX, north = z - centreZ;
        return (centreX + XX * east + XZ * north, centreZ + XZ * east + ZZ * north);
    }
}

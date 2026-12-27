using System;

namespace Phobos.Framework.Rules;

/// <summary>What a slide meets, cell by cell.</summary>
/// <param name="Drag">What the ground there does to it, against its own brakes on a strip: 1 as they do, 2 twice as hard.</param>
/// <param name="Stands">How much harm what stands in the way takes before it gives, hit points; 0 for nothing.</param>
/// <param name="Swallows">Whether the ground there swallows it: deep water, a chasm.</param>
public readonly record struct SlideCell(double Drag, double Stands, bool Swallows);

/// <summary>How a slide ended.</summary>
public enum SlideEnd
{
    /// <summary>The ground stopped it.</summary>
    Stopped,
    /// <summary>Something that stood there did.</summary>
    Hit,
    /// <summary>It ran onto ground that swallowed it.</summary>
    Swallowed,
}

/// <summary>A slide worked out to its end: how far, what ended it, and the share of a landing's energy that went into what it met.</summary>
/// <param name="Cells">How far it slides.</param>
/// <param name="End">What ended it.</param>
/// <param name="IntoWalls">The share of a full landing's energy taken by what it broke through and stopped against.</param>
/// <param name="Broke">How many things it broke through.</param>
public readonly record struct Slide(double Cells, SlideEnd End, double IntoWalls, int Broke);

/// <summary>
/// An aircraft over a map that cannot stay up but can still be steered (D'thorga Framework 0.923.0; docs/development/aircraft-attack-runs.md, AR37
/// and AR38, with AM1 of airmanship.md): where it can glide to, how far it slides, and what that costs it. Game-free.
///
/// <para>A map's distances and speeds are drawn small, its time is not. So the glide keeps the time a real one would stay up, height over its rate
/// of sinking, and covers in it what it covers at its own speed over the map.</para>
///
/// <para>A landing's energy goes with the square of its speed, and everything after the touch-down is shares of the energy of one at the speed it
/// leaves the ground at.</para>
/// </summary>
public static class ForcedLandingRule
{
    /// <summary>What an airframe with nothing left of it would lose of its glide: holes and torn skin drag (authored).</summary>
    public const double HolesTake = 0.5;

    /// <summary>What a turn costs in glide, for each cell it is flown over: its own length, and half as much again, since a banked wing sinks faster
    /// (authored).</summary>
    public const double TurnCosts = 1.5;

    /// <summary>The seconds it stays up from so many metres: its glide figure is metres forward for each metre down.</summary>
    public static double SecondsUp(double heightMetres, double glideFigure, double glideMetresPerSecond, double airframe) =>
        glideMetresPerSecond <= 0 ? 0 : Math.Max(0, heightMetres) * Math.Max(0, glideFigure) * (1 - HolesTake * (1 - Clamp01(airframe))) / glideMetresPerSecond;

    /// <summary>The glide it has left, cells of straight flight: so many seconds at its gliding speed, less what it takes to gather that speed.</summary>
    public static double Range(double seconds, double glideSpeed, double speedNow, double acceleration)
    {
        double wants = Math.Max(0, glideSpeed - Math.Max(0, speedNow));
        double gathering = acceleration <= 0 ? 0 : wants * wants / (2 * acceleration);
        return Math.Max(0, seconds * glideSpeed - gathering);
    }

    /// <summary>The shortest it can come down in, cells: what it takes to slow to its touch-down speed, and no less than it flies while it falls.</summary>
    public static double Least(double speedNow, double touchSpeed, double acceleration, double fallSeconds) => Math.Max(
        Math.Max(0, speedNow * speedNow - touchSpeed * touchSpeed) / (2 * Math.Max(0.01, acceleration)), touchSpeed * Math.Max(0, fallSeconds));

    /// <summary>A way down: a turn of so many degrees (left where negative), then straight on. Its end is the touch-down.</summary>
    public static RunPath Glide(FlightPose from, double radius, double turnDegrees, double straight) =>
        new(from, Math.Max(0.1, radius), Math.Sign(turnDegrees), Math.Abs(turnDegrees) * Math.PI / 180 * Math.Max(0.1, radius), Math.Max(0, straight), 0, 0);

    /// <summary>
    /// The way down to a point: turning toward it at that radius, whichever way costs less, then straight there. One that lies inside its turning
    /// circle on one side is reached by turning the long way, on the other.
    /// </summary>
    public static RunPath GlideTo(FlightPose from, double radius, double x, double z)
    {
        RunPath? best = null;
        (double ahead, double aside) = AttackRunRule.OnLine(from, x, z);
        for (int way = -1; way <= 1; way += 2)
        {
            // From the turning circle's middle, with the turn as if it were to the right: the point where the straight leaves the circle.
            double dx = aside * way - radius, dz = ahead;
            double far = Math.Sqrt(dx * dx + dz * dz);
            if (far < radius) continue;    // never so on both sides: the two circles only touch, where it is
            double straight = Math.Sqrt(far * far - radius * radius);
            double turn = Math.Atan2(dx, dz) + Math.Atan2(radius, straight);
            if (turn < -1e-9) turn += 2 * Math.PI;
            RunPath path = Glide(from, radius, way * turn * 180 / Math.PI, straight);
            if (best is not { } known || Cost(path) < Cost(known)) best = path;
        }
        return best ?? Glide(from, radius, 0, 0);
    }

    /// <summary>What a way down takes of its glide, cells.</summary>
    public static double Cost(RunPath glide) => glide.First * TurnCosts + glide.Straight;

    /// <summary>How fast its brakes slow it, cells a second each second: from its speed at touch-down to a stand in its own landing roll.</summary>
    public static double Brakes(double landingSpeed, double landingRollCells) => landingSpeed * landingSpeed / (2 * Math.Max(1, landingRollCells));

    /// <summary>The share of a full landing's energy it has at a speed.</summary>
    public static double Energy(double speed, double landingSpeed) => landingSpeed <= 0 ? 0 : Math.Max(0, speed) * Math.Max(0, speed) / (landingSpeed * landingSpeed);

    /// <summary>The energy left after one more cell of a slide.</summary>
    public static double AfterCell(double energy, double drag, double landingRollCells) => Math.Max(0, energy - Math.Max(0, drag) / Math.Max(1, landingRollCells));

    /// <summary>What it does to a thing it slides into, hit points: by its mass and the energy it has left. 15 tonnes at a full landing's speed do 375,
    /// more than a steel wall stands (authored).</summary>
    public static double BlowFor(double massKg, double energy) => Math.Max(0, massKg) / KilogramsPerPoint * Math.Max(0, energy);

    public const double KilogramsPerPoint = 40;

    /// <summary>
    /// The energy left after it meets a thing that stands so many hit points: what the thing took to break is gone from it, and one that does not
    /// break takes it all.
    /// </summary>
    public static double AfterBlow(double energy, double massKg, double stands)
    {
        double blow = BlowFor(massKg, energy);
        return stands <= 0 ? energy : blow <= stands ? 0 : energy * (1 - stands / blow);
    }

    /// <summary>
    /// The whole slide from where it touches down (AR37), by the same steps it is flown by: over each cell ahead the ground takes its share, and what
    /// stands there stops it or breaks. So the picture drawn before it lands is the slide it makes.
    /// </summary>
    /// <param name="energy">What it touches down with (<see cref="Energy"/>).</param>
    /// <param name="ahead">What lies so many cells on, the first at 0, where it touches down.</param>
    public static Slide Run(double energy, double landingRollCells, double massKg, Func<int, SlideCell> ahead)
    {
        double walls = 0;
        int broke = 0;
        for (int i = 0; i < MostCells; i++)
        {
            SlideCell cell = ahead(i);
            if (cell.Swallows) return new Slide(i, SlideEnd.Swallowed, walls, broke);
            if (cell.Stands > 0)
            {
                double left = AfterBlow(energy, massKg, cell.Stands);
                walls += energy - left;
                energy = left;
                if (energy <= 0) return new Slide(i, SlideEnd.Hit, walls, broke);
                broke++;
            }
            double after = AfterCell(energy, cell.Drag, landingRollCells);
            // It comes to a stand within this cell, as far into it as its energy goes.
            if (after <= 0) return new Slide(i + (cell.Drag <= 0 ? 1 : energy * Math.Max(1, landingRollCells) / cell.Drag), SlideEnd.Stopped, walls, broke);
            energy = after;
        }
        return new Slide(MostCells, SlideEnd.Stopped, walls, broke);
    }

    /// <summary>No slide is longer, whatever the ice (a map is seldom more than twice this wide).</summary>
    public const int MostCells = 150;

    // ---- What it costs ----

    /// <summary>
    /// The share of its full health every part loses in an emergency landing (authored): a twentieth however gently, three twentieths more at a full
    /// landing's speed, and most of it for the energy that went into walls.
    /// </summary>
    public static double PartShare(double touchEnergy, double intoWalls) =>
        Math.Min(1, 0.05 + 0.15 * Clamp01(touchEnergy) + 0.7 * Math.Max(0, intoWalls));

    /// <summary>The same for one that fell with nobody able to steer it (authored).</summary>
    public const double FallPartShare = 0.5;

    /// <summary>The energy into walls that leaves nothing worth mending (authored).</summary>
    public const double WreckedAbove = 0.6;

    /// <summary>The blunt harm to each person aboard, in the game's damage points (authored: bruises for a clean slide, broken bones against a wall).</summary>
    public static double CrewHarm(double touchEnergy, double intoWalls) => 2 + 4 * Clamp01(touchEnergy) + 20 * Math.Max(0, intoWalls);

    /// <summary>The blunt harm to somebody it slides into (authored).</summary>
    public static double StruckHarm(double energy) => 8 + 30 * Clamp01(energy);

    // ---- Fuel ----

    /// <summary>The fuel its broken tanks let go: the share of its health its parts lost, never all of it.</summary>
    public static double Spilled(double aboard, double partShare) => Math.Max(0, aboard) * Math.Min(0.8, Clamp01(partShare));

    /// <summary>
    /// How likely the spilt fuel is to catch on hot engines, by how much of it there is: 15 units one time in ten, 100 one in two, 300 nearly always
    /// (authored). Certain where it burns already.
    /// </summary>
    public static double FireChance(double spilled, bool burning) => spilled <= 0 ? 0 : burning ? 1 : 1 - Math.Exp(-spilled / 145);

    static double Clamp01(double value) => double.IsNaN(value) ? 0 : Math.Min(1, Math.Max(0, value));
}

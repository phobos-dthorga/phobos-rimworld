using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>One bearing on a sender: from where on the planet, which way (degrees clockwise from north), and how far it may be off either way. <paramref name="Ear"/> numbers the place it was
/// taken from, so several from one place count as one better one.</summary>
public readonly record struct BearingFrom(int Ear, Globe3 At, double Degrees, double Error);

/// <summary>A rough place for a sender, as a satellite passing over gives one: where, and within how many radians of the planet.</summary>
public readonly record struct RoughPlace(Globe3 At, double Within);

/// <summary>Where a sender was placed: the direction from the planet's middle, how far off it may be in radians, and from how many places on the ground it was heard.</summary>
public readonly record struct Placing(Globe3 At, double Within, int Ears);

/// <summary>
/// Where a sender is, from bearings taken in several places and the rough places satellites give (Radio 0.611.0; docs/development/signals-intelligence-places.md, SI9 and SI10): every bearing is a
/// great circle across the planet, and the place is the one that fits all of them best, each counted by how far out it may be at that range (weighted least squares). Two bearings that cross at a
/// shallow angle say little along their length, and the sum shows that by itself: the distance it may be off is that of the worst direction.
/// <para><b>Simplifications, labelled:</b> a bearing's error is one figure either way [authored], and several from one place narrow it by the square root of their number, to a third at most, since
/// a set's own faults do not average out [authored]. Shortwave comes down off the sky, whose tilt bends real bearings by hour and season; that is inside the figure.</para>
/// Game-free.
/// </summary>
public static class PlacingRule
{
    /// <summary>The most bearings from one place that make it better: nine, for a third of the error.</summary>
    public const int MostCounted = 9;

    /// <summary>The cosine of a third of the way round the planet: lines that only meet beyond it, on the far side, have parted and meet nowhere [authored].</summary>
    const double FarthestCosine = -0.5;

    /// <summary>The bearing from one place on the planet to another, clockwise from north, north being towards the pole up its Y.</summary>
    public static double Bearing(Globe3 from, Globe3 to)
    {
        (Globe3 east, Globe3 north) = Axes(from.Unit);
        return BearingRule.Normalise(Math.Atan2(to.Dot(east), to.Dot(north)) * 180.0 / Math.PI);
    }

    /// <summary>The angle between two places at the planet's middle, in radians.</summary>
    public static double Apart(Globe3 a, Globe3 b) => Math.Acos(Math.Clamp(a.Unit.Dot(b.Unit), -1.0, 1.0));

    /// <summary>The place so many radians from another along a bearing.</summary>
    public static Globe3 Along(Globe3 from, double degrees, double radians)
    {
        Globe3 at = from.Unit;
        return (at * Math.Cos(radians) + Towards(at, degrees) * Math.Sin(radians)).Unit;
    }

    /// <summary>East and north at a place, as the planet's flat map has them (<see cref="FlatMapRule"/>).</summary>
    static (Globe3 East, Globe3 North) Axes(Globe3 at)
    {
        Globe3 across = at.Cross(new Globe3(0, 1, 0));
        Globe3 east = across.Length < 1e-6 ? new Globe3(1, 0, 0) : across.Unit;
        Globe3 north = east.Cross(at).Unit;
        return (east, north.Y < 0 ? north * -1.0 : north);
    }

    static Globe3 Towards(Globe3 at, double degrees)
    {
        (Globe3 east, Globe3 north) = Axes(at);
        double angle = degrees * Math.PI / 180.0;
        return east * Math.Sin(angle) + north * Math.Cos(angle);
    }

    /// <summary>All the bearings taken from one place, as one: their mean, and what error is left of it.</summary>
    public static List<BearingFrom> Gathered(IEnumerable<BearingFrom> bearings)
    {
        var gathered = new List<BearingFrom>();
        foreach (IGrouping<int, BearingFrom> place in bearings.Where(static one => one.Error > 0.0).GroupBy(static one => one.Ear))
        {
            double x = 0, y = 0, weight = 0, error = 0;
            int count = 0;
            foreach (BearingFrom one in place)
            {
                double counts = 1.0 / (one.Error * one.Error), angle = one.Degrees * Math.PI / 180.0;
                (x, y, weight, error, count) = (x + Math.Cos(angle) * counts, y + Math.Sin(angle) * counts, weight + counts, error + one.Error * counts, count + 1);
            }
            // Its sets' error, narrowed by how often they listened.
            gathered.Add(new BearingFrom(place.Key, place.First().At.Unit, BearingRule.Normalise(Math.Atan2(y, x) * 180.0 / Math.PI), error / weight / Math.Sqrt(Math.Min(count, MostCounted))));
        }
        return gathered;
    }

    /// <summary>
    /// Where a sender is, or null while nobody can say: with one bearing only and no satellite, with bearings that cross too shallowly (<paramref name="minCross"/> degrees) or behind an ear, and
    /// where it could be off by more than <paramref name="widest"/> radians.
    /// </summary>
    public static Placing? Place(IEnumerable<BearingFrom> bearings, IReadOnlyList<RoughPlace> passes, double minCross, double widest)
    {
        List<BearingFrom> from = Gathered(bearings);
        Globe3? start = passes.Count > 0 ? Middle(passes) : Crossing(from, minCross);
        if (start is not { } at) return null;
        double worst = double.PositiveInfinity;
        // Each turn measures the ranges anew from the better place.
        for (int turn = 0; turn < 4; turn++)
        {
            (Globe3 east, Globe3 north) = Axes(at);
            double ee = 0, en = 0, nn = 0, be = 0, bn = 0;
            foreach (BearingFrom one in from)
            {
                Globe3 side = one.At.Cross(Towards(one.At, one.Degrees)).Unit;
                double sigma = Math.Max(1e-5, Math.Sin(Apart(one.At, at)) * Math.Sin(one.Error * Math.PI / 180.0)), counts = 1.0 / (sigma * sigma);
                double e = side.Dot(east), n = side.Dot(north), off = -side.Dot(at);
                (ee, en, nn, be, bn) = (ee + counts * e * e, en + counts * e * n, nn + counts * n * n, be + counts * e * off, bn + counts * n * off);
            }
            foreach (RoughPlace pass in passes)
            {
                double counts = 1.0 / Math.Max(1e-10, pass.Within * pass.Within);
                (ee, nn, be, bn) = (ee + counts, nn + counts, be + counts * pass.At.Unit.Dot(east), bn + counts * pass.At.Unit.Dot(north));
            }
            double det = ee * nn - en * en, least = (ee + nn) / 2.0 - Math.Sqrt((ee - nn) * (ee - nn) / 4.0 + en * en);
            if (least <= 1e-9 || det <= 0.0) return null;
            double x = (nn * be - en * bn) / det, y = (ee * bn - en * be) / det;
            worst = 1.0 / Math.Sqrt(least);
            // A step past a quarter of the planet is no better place.
            if (Math.Abs(x) + Math.Abs(y) > Math.PI / 2.0) return null;
            at = (at + east * x + north * y).Unit;
        }
        // An ear hears ahead of its bearing, never behind it: such a set of lines fits nowhere.
        foreach (BearingFrom one in from)
            if (Apart(one.At, at) > 3.0 * worst && at.Dot(Towards(one.At, one.Degrees)) < 0.0) return null;
        return worst > widest ? null : new Placing(at, worst, from.Count);
    }

    static Globe3 Middle(IReadOnlyList<RoughPlace> passes)
    {
        var sum = new Globe3(0, 0, 0);
        foreach (RoughPlace pass in passes) sum += pass.At.Unit * (1.0 / Math.Max(1e-10, pass.Within * pass.Within));
        return sum.Unit;
    }

    /// <summary>Where the two bearings that cross most squarely do so, ahead of both; or null.</summary>
    static Globe3? Crossing(List<BearingFrom> from, double minCross)
    {
        Globe3? best = null;
        double squarest = 0.0;
        for (int i = 0; i < from.Count; i++)
            for (int j = i + 1; j < from.Count; j++)
            {
                Globe3 a = Towards(from[i].At, from[i].Degrees), b = Towards(from[j].At, from[j].Degrees);
                Globe3 line = from[i].At.Cross(a).Cross(from[j].At.Cross(b));
                if (line.Length < 1e-9) continue;
                foreach (Globe3 at in new[] { line.Unit, line.Unit * -1.0 })
                {
                    if (at.Dot(a) <= 0.0 || at.Dot(b) <= 0.0 || at.Dot(from[i].At) < FarthestCosine || at.Dot(from[j].At) < FarthestCosine) continue;
                    // The angle where they meet, not where they set out: on a globe the two differ.
                    double cross = BearingRule.CrossingAngle(Bearing(at, from[i].At), Bearing(at, from[j].At));
                    if (cross < minCross || cross <= squarest) continue;
                    (squarest, best) = (cross, at);
                }
            }
        return best;
    }
}

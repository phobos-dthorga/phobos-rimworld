using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>A direction from the middle of the world, which is a place on it.</summary>
public readonly record struct GlobePoint(double X, double Y, double Z)
{
    public double Dot(GlobePoint other) => X * other.X + Y * other.Y + Z * other.Z;

    public GlobePoint Cross(GlobePoint other) => new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);

    public double Length => Math.Sqrt(Dot(this));

    public GlobePoint Times(double by) => new(X * by, Y * by, Z * by);

    public GlobePoint Plus(GlobePoint other) => new(X + other.X, Y + other.Y, Z + other.Z);

    /// <summary>The same direction, one long.</summary>
    public GlobePoint Unit => Length is var length && length > 0.0 ? Times(1.0 / length) : this;
}

/// <summary>
/// Dangers to what flies across the world map, game-free (Framework 0.458.0; docs/development/faction-dispatches.md, FD20 and FD24). Every sum is closed: a way is one or two stretches of a
/// great circle, and how near it passes to a site is one sum, so nothing is walked tile by tile and hundreds of sites cost nothing to speak of. Angles are in radians; whoever calls knows how many
/// tiles go to one. This is the simple sum for everybody's flights; near the player's own a fuller one may stand in for it (<c>SkySight</c>).
/// </summary>
public static class SkyRule
{
    /// <summary>The radar cross-section the sites' reaches are written for, square metres: a helicopter or a small transport (authored).</summary>
    public const double WrittenFor = 10.0;

    /// <summary>How high a site's own antenna stands, metres (authored).</summary>
    public const double AntennaMetres = 12.0;

    /// <summary>What a site with no warning from a radar station of its own side still reaches, and how well it still hits, as shares (authored).</summary>
    public const double UnwarnedReach = 0.75, UnwarnedHit = 0.5;

    /// <summary>The share of its chance a site keeps at the very edge of its reach (authored).</summary>
    public const double AtTheEdge = 0.5;

    /// <summary>No way is ever worse than this, so that one who is asked may still get through (authored).</summary>
    public const double MostChance = 0.8;

    /// <summary>The angle between two places.</summary>
    public static double Angle(GlobePoint a, GlobePoint b) => Math.Atan2(a.Cross(b).Length, a.Dot(b));

    /// <summary>The place this share of the way from one to another, along the great circle.</summary>
    public static GlobePoint Along(GlobePoint a, GlobePoint b, double share)
    {
        double angle = Angle(a, b), sine = Math.Sin(angle);
        return sine < 1e-9 ? a : a.Times(Math.Sin((1.0 - share) * angle) / sine).Plus(b.Times(Math.Sin(share * angle) / sine)).Unit;
    }

    /// <summary>How near a stretch passes to a place, and at what share of it.</summary>
    public static double FromStretch(GlobePoint place, GlobePoint a, GlobePoint b, out double share)
    {
        GlobePoint normal = a.Cross(b);
        if (normal.Length > 1e-9)
        {
            normal = normal.Unit;
            double off = normal.Dot(place);
            GlobePoint on = place.Plus(normal.Times(-off));
            if (on.Length > 1e-9 && a.Cross(on).Dot(normal) >= 0.0 && on.Cross(b).Dot(normal) >= 0.0)
            {
                share = Math.Clamp(Angle(a, on) / Angle(a, b), 0.0, 1.0);
                return Math.Asin(Math.Clamp(Math.Abs(off), 0.0, 1.0));
            }
        }
        double fromA = Angle(place, a), fromB = Angle(place, b);
        share = fromA <= fromB ? 0.0 : 1.0;
        return Math.Min(fromA, fromB);
    }

    /// <summary>A place beside the middle of a stretch, this far to one side of it (the other side for a negative angle), to fly round by.</summary>
    public static GlobePoint Beside(GlobePoint a, GlobePoint b, double angle)
    {
        GlobePoint middle = Along(a, b, 0.5), normal = a.Cross(b);
        return normal.Length < 1e-9 ? middle : middle.Times(Math.Cos(angle)).Plus(normal.Unit.Times(Math.Sin(angle))).Unit;
    }

    /// <summary>How far a site can see something this high over level ground, in kilometres: the usual radar horizon, 4.12 times the two heights' square roots.</summary>
    public static double HorizonKilometres(double metres) => 4.12 * (Math.Sqrt(Math.Max(0.0, metres)) + Math.Sqrt(AntennaMetres));

    /// <summary>
    /// How far a radar that reaches <paramref name="radarTiles"/> against <see cref="WrittenFor"/> sees something of this size and height, in tiles: by the fourth root of its size, as the radar
    /// equation has it, and never past the horizon.
    /// </summary>
    public static double SeesTiles(double radarTiles, double metres, double squareMetres) =>
        Math.Min(radarTiles * Math.Pow(Math.Max(0.001, squareMetres) / WrittenFor, 0.25), HorizonKilometres(metres) / WorldScaleRule.KilometresPerTile);

    /// <summary>
    /// How much further than it looks out a site's radar is heard by a warning receiver (slice 23 of the 6 Dec 2026 round; FDP3). A site's
    /// figures carry no power, so the factor stands in for the one-way sum [authored]: any search radar's pulse, worked through that sum
    /// (<c>RadarRule.HeardRangeMetres</c>), carries past the horizon, so in play the horizon and the high ground decide.
    /// </summary>
    public const double HeardFactor = 3.0;

    /// <summary>
    /// How far a warning receiver this high hears a site that looks out <paramref name="listensTiles"/> (its radar's reach, or how far it
    /// warns), in tiles: <see cref="HeardFactor"/> times that, never past the horizon. Never less than how far that radar sees a thing of
    /// <see cref="WrittenFor"/> square metres or smaller: a receiver hears such a radar before it is seen.
    /// </summary>
    public static double HeardTiles(double listensTiles, double metres) =>
        listensTiles <= 0.0 ? 0.0 : Math.Min(listensTiles * HeardFactor, HorizonKilometres(metres) / WorldScaleRule.KilometresPerTile);

    /// <summary>
    /// How large a radar takes something to be, in square metres (slice 34 of the 6 Dec 2026 round, FDP14; the owner's card "Two settings:
    /// friends only, or answering everyone"). An aircraft whose transponder answers every radar that asks, as airliners' do, is found by the
    /// radar's interrogator as far as the radar reaches, however small it is [authored: the reply is a strong one-way signal, so the radar's
    /// written reach for <see cref="WrittenFor"/> square metres stands in for the interrogator's]: never smaller than that, never past the
    /// horizon. Friends only, it is its own size.
    /// </summary>
    public static double AnsweredSquareMetres(double squareMetres, bool answersEveryone) =>
        answersEveryone ? Math.Max(squareMetres, WrittenFor) : squareMetres;

    /// <summary>How far a site reaches something, in tiles: what its missile flies and what its radar sees, whichever is less, and less again with nobody to warn it.</summary>
    public static double ReachTiles(double missileTiles, double radarTiles, double metres, double squareMetres, bool warned) =>
        Math.Min(missileTiles, SeesTiles(radarTiles, metres, squareMetres)) * (warned ? 1.0 : UnwarnedReach);

    /// <summary>The chance that a site brings down what passes this near it: none outside its reach, whole overhead, and falling evenly to <see cref="AtTheEdge"/> at the edge.</summary>
    public static double Chance(double hit, double tiles, double reachTiles, bool warned)
    {
        if (reachTiles <= 0.0 || tiles > reachTiles) return 0.0;
        return Math.Clamp(hit, 0.0, 1.0) * (warned ? 1.0 : UnwarnedHit) * (1.0 - (1.0 - AtTheEdge) * tiles / reachTiles);
    }

    /// <summary>The chance that any of these happens, never more than <see cref="MostChance"/>.</summary>
    public static double Together(IEnumerable<double> chances)
    {
        double through = 1.0;
        foreach (double chance in chances) through *= 1.0 - Math.Clamp(chance, 0.0, 1.0);
        return Math.Min(MostChance, 1.0 - through);
    }

    /// <summary>Whether flying round is worth offering: clearly safer than straight across (authored: at least a third less, and three in a hundred).</summary>
    public static bool WorthGoingRound(double straight, double round) => round <= straight * (2.0 / 3.0) && straight - round >= 0.03;

    /// <summary>A share of a chance in whole percent, as a player reads it: one at the least where there is any.</summary>
    public static int Percent(double chance) => chance <= 0.0 ? 0 : Math.Max(1, (int)Math.Round(chance * 100.0, MidpointRounding.AwayFromZero));
}

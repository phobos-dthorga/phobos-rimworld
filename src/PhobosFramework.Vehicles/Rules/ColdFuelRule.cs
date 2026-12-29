using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>One tile of a way through the air: the air at its ground, °C, and how high that ground stands, metres over the sea.</summary>
public readonly record struct ColdTile(double GroundCelsius, double GroundMetres);

/// <summary>The way an aircraft flies between places, as far as its fuel's warmth goes: what holds it up, the height it is built to cruise at, the Mach number it
/// cruises at there, the share above that it can be pushed to (1 for none), and how fast its fuel follows the air it meets, a share an hour.</summary>
public readonly record struct ColdFlyer(CruiseLift Lift, double DesignMetres, double CruiseMach, double FastShare, double FollowPerHour);

/// <summary>How a stretch is flown to keep the fuel from freezing: how high, whether pushed faster, and the coldest air the fuel then meets on it.</summary>
public readonly record struct ColdChoice(double Metres, bool Faster, double ColdestCelsius)
{
    /// <summary>Whether no air it meets there would bring the fuel near freezing.</summary>
    public bool Warm => ColdestCelsius >= ColdFuelRule.NearFreezingCelsius;
}

/// <summary>What a way does to the fuel: the coldest it gets, and the tile (counted from the first given, -1 for none) and hour at which it comes near freezing, and
/// at which it no longer flows.</summary>
public readonly record struct ColdForecast(double ColdestCelsius, int NearAt, int StopsAt, double HoursToStop)
{
    public bool Stops => StopsAt >= 0;
}

/// <summary>
/// An aircraft whose fuel is near freezing (D'thorga Framework 0.988.0; docs/development/airmanship.md, AM5 and AM6): how low, and how fast, it flies to
/// meet warmer air, and what a way ahead will do to the fuel. The owner's choice is "descend first, then fly faster" (<c>am-cold-fuel</c>, 14 Dec
/// 2026); the steps and shares are authored. Game-free. The air itself is <see cref="EngineFeedRule"/>'s, so what a crew foresees is what the fuel then does.
/// </summary>
public static class ColdFuelRule
{
    /// <summary>Jet fuel's freezing point at most, °C, and where it is taken as solid: the fuel system's own figures (Systems_EngineFeed.xml, its sources there).</summary>
    public const double FreezesCelsius = -47, SolidCelsius = -57;

    /// <summary>Where it no longer flows and every engine stops, °C.</summary>
    public const double StopsCelsius = FreezesCelsius + (SolidCelsius - FreezesCelsius) * EngineFeedRule.FrozenStops;

    /// <summary>Where the fuel counts as near freezing and a crew acts, °C: the fuel system's "near freezing" stage. Seven degrees over its freezing point, where
    /// airline manuals keep 3 (Veillette, Aviation Week; a search summary).</summary>
    public const double NearFreezingCelsius = -40;

    /// <summary>How much height a crew gives up at a time, metres (authored).</summary>
    public const double StepMetres = 1000;

    /// <summary>How much warmer than near freezing the air higher up must be before it climbs back, °C (authored), so it does not go up and down with the time of day.</summary>
    public const double ClimbMarginCelsius = 2;

    /// <summary>The least of a way still to fly for which a crew changes height, hours (authored: a quarter of an hour).</summary>
    public const double LeastHoursLeft = 0.25;

    /// <summary>How far ahead of itself a crew looks beyond the stretch it is on, hours (authored).</summary>
    public const double LookAheadHours = 1;

    /// <summary>What the fuel for a way must hold over its need before a crew flies it lower (authored: a twentieth).</summary>
    public const double FuelMargin = 1.05;

    /// <summary>
    /// How far above its cruising speed an aircraft can be pushed, as a share, where its loadout gives none (authored): a jet a twelfth, as a transport that
    /// cruises near Mach 0.75 may be flown to about 0.82; a propeller a twenty-fifth; rotors nothing, whose blade tips set their limit.
    /// </summary>
    public static double FastShare(CruiseLift lift) => lift switch
    {
        CruiseLift.Jet => 1.08,
        CruiseLift.Propeller => 1.04,
        _ => 1,
    };

    /// <summary>What pushing it faster multiplies its fuel by for the same time: the cube of the speed, so the square over the same ground (authored, after the
    /// drag of air on a thing that moves through it, which grows with the square; the owner may price it otherwise, card am-fast-price).</summary>
    public static double FastFuel(double share) => share <= 1 ? 1 : share * share * share;

    /// <summary>The Mach number it flies at a height, as its speed follows the height (<see cref="CruiseRule.Factors"/>).</summary>
    public static double Mach(ColdFlyer flyer, double metres, bool faster) =>
        flyer.CruiseMach * CruiseRule.Factors(flyer.Lift, flyer.DesignMetres, metres).Speed * (faster ? Math.Max(1, flyer.FastShare) : 1);

    /// <summary>The air the fuel meets over a tile at a height and speed, °C.</summary>
    public static double AirMet(ColdTile tile, double metres, double mach)
    {
        double air = EngineFeedRule.AirAtHeight(tile.GroundCelsius, tile.GroundMetres, metres);
        return air + EngineFeedRule.RamRise(air, mach);
    }

    /// <summary>The coldest air the fuel meets on a way flown at one height, °C; not a number for a way of no tiles.</summary>
    public static double Coldest(IReadOnlyList<ColdTile> way, ColdFlyer flyer, double metres, bool faster)
    {
        double mach = Mach(flyer, metres, faster), coldest = double.NaN;
        for (int i = 0; i < way.Count; i++)
        {
            double met = AirMet(way[i], metres, mach);
            if (double.IsNaN(coldest) || met < coldest) coldest = met;
        }
        return coldest;
    }

    /// <summary>
    /// How high to fly a way so that its fuel meets no air colder than <paramref name="warmCelsius"/>: the usual height where that will do, else the first
    /// step down that will, else the lowest it may fly, and there faster. The last is given even where it is not warm enough.
    /// </summary>
    public static ColdChoice Choose(IReadOnlyList<ColdTile> way, ColdFlyer flyer, double usualMetres, double lowestMetres, double warmCelsius = NearFreezingCelsius)
    {
        for (double metres = usualMetres; metres > lowestMetres; metres -= StepMetres)
        {
            double met = Coldest(way, flyer, metres, false);
            if (!(met < warmCelsius)) return new ColdChoice(metres, false, met);
        }
        double low = Math.Min(usualMetres, lowestMetres);
        double coldest = Coldest(way, flyer, low, false);
        if (!(coldest < warmCelsius) || flyer.FastShare <= 1) return new ColdChoice(low, false, coldest);
        return new ColdChoice(low, true, Coldest(way, flyer, low, true));
    }

    /// <summary>What to fly next, from what it flies now: lower or faster as soon as that is needed, higher or slower only once the air there is
    /// <see cref="ClimbMarginCelsius"/> warmer than it must be.</summary>
    public static ColdChoice Next(IReadOnlyList<ColdTile> way, ColdFlyer flyer, double usualMetres, double lowestMetres, ColdChoice now)
    {
        ColdChoice needed = Choose(way, flyer, usualMetres, lowestMetres);
        if (needed.Metres < now.Metres - 1 || (needed.Faster && !now.Faster)) return needed;
        ColdChoice sure = Choose(way, flyer, usualMetres, lowestMetres, NearFreezingCelsius + ClimbMarginCelsius);
        if (sure.Metres > now.Metres + 1 || (now.Faster && !sure.Faster)) return sure;
        return now with { ColdestCelsius = Coldest(way, flyer, now.Metres, now.Faster) };
    }

    /// <summary>The fuel after so many hours in air of one temperature, °C: it follows the air as the fuel system's flow has it.</summary>
    public static double After(double fuelCelsius, double airCelsius, double hours, double followPerHour) =>
        fuelCelsius + (airCelsius - fuelCelsius) * (1 - Math.Exp(-Math.Max(0, followPerHour) * Math.Max(0, hours)));

    /// <summary>
    /// What a way does to the fuel, tile by tile: <paramref name="airMet"/> the air it meets over each, <paramref name="hoursEach"/> the time each takes. It is told
    /// of the first tile where the fuel comes near freezing (0 where it is already), and the first where it stops flowing.
    /// </summary>
    public static ColdForecast Forecast(double fuelCelsius, IReadOnlyList<double> airMet, IReadOnlyList<double> hoursEach, double followPerHour)
    {
        double fuel = fuelCelsius, coldest = fuelCelsius, hours = 0, hoursToStop = double.PositiveInfinity;
        int near = fuel <= NearFreezingCelsius ? 0 : -1, stops = fuel <= StopsCelsius ? 0 : -1;
        if (stops == 0) hoursToStop = 0;
        for (int i = 0; i < airMet.Count; i++)
        {
            double took = i < hoursEach.Count ? hoursEach[i] : 0, before = fuel;
            fuel = After(fuel, airMet[i], took, followPerHour);
            coldest = Math.Min(coldest, fuel);
            if (near < 0 && fuel <= NearFreezingCelsius) near = i;
            if (stops < 0 && fuel <= StopsCelsius)
            {
                stops = i;
                hoursToStop = hours + took * Crossed(before, fuel, StopsCelsius);
            }
            hours += took;
        }
        return new ColdForecast(coldest, near, stops, hoursToStop);
    }

    /// <summary>How far along a step from one figure to another a line between them is crossed, 0 to 1.</summary>
    static double Crossed(double from, double to, double line) => from == to ? 1 : Math.Min(1, Math.Max(0, (line - from) / (to - from)));

    /// <summary>
    /// Which of two places it would sooner turn for, the better one first: one it reaches before its fuel stops flowing, then what the place is to it, then the nearer.
    /// </summary>
    public static int Compare((bool InTime, GlidePlace Kind, double Tiles) a, (bool InTime, GlidePlace Kind, double Tiles) b)
    {
        if (a.InTime != b.InTime) return a.InTime ? -1 : 1;
        int kind = a.InTime ? a.Kind.CompareTo(b.Kind) : 0;
        return kind != 0 ? kind : a.Tiles.CompareTo(b.Tiles);
    }
}

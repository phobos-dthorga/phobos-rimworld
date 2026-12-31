using System;
using System.Collections.Generic;

namespace Phobos.Industry.Rules;

/// <summary>What a pit's sums go by (docs/development/world/open-cut.md, HM370 to HM375): a part of its Def, so every figure is XML's. All authored [A] unless the Def's own comment names a source.</summary>
public class PitFigures
{
    // ---- Where the seam lies (HM370) ----
    /// <summary>The name the world's seed salts this good's field with. Never change one a world was made with.</summary>
    public string field = "";
    /// <summary>The field's value from which there is a seam at all, 0 to 1.</summary>
    public float leastField = 0.6f;
    /// <summary>Yearly rain in millimetres: none below the first, the whole from the second.</summary>
    public float rainNone = 500f, rainFull = 1100f;
    /// <summary>Height over the sea in metres: the whole up to the first, none from the second.</summary>
    public float lowFull = 400f, lowNone = 1200f;
    /// <summary>What ground with none of <see cref="rocks"/> is worth beside ground with one.</summary>
    public float otherRocks = 0.4f;
    /// <summary>The ground a tile must come to, 0 to 1, for a seam to be worth a pit.</summary>
    public float leastGround = 0.35f;
    /// <summary>From this value of the second field the good can be pressed; 0 for one that always can, above 1 for one that never can.</summary>
    public float leastPress = 0.45f;

    // ---- How much there is (HM374) ----
    public float leastYears = 8f, mostYears = 20f;
    /// <summary>What a well-manned pit digs in a day, in kilograms: the years are counted by this.</summary>
    public float yearsAtPerDay = 1500f;
    /// <summary>The end is said this many days ahead, at the pace it is dug.</summary>
    public float warnDays = 60f;

    // ---- Digging (HM372) ----
    /// <summary>What one person of middling skill digs in a day by hand, in kilograms.</summary>
    public float eachPerDay = 100f;
    /// <summary>A hired hand's pace beside that person's.</summary>
    public float hiredPace = 0.85f;
    /// <summary>How many people's digging one crew of machines can speed up: past that, more people stand and watch it.</summary>
    public float machineHands = 8f;
    /// <summary>The part of a day the people of an outpost next door give: they have work of their own.</summary>
    public float neighbourShare = 0.5f;

    public IEnumerable<string> Errors()
    {
        if (field.Length == 0) yield return "a pit needs the name of its field";
        if (rainFull <= rainNone || lowNone <= lowFull) yield return "rainFull must be above rainNone, and lowNone above lowFull";
        if (leastYears <= 0f || mostYears < leastYears || yearsAtPerDay <= 0f) yield return "leastYears, mostYears and yearsAtPerDay must be above 0, and mostYears not below leastYears";
        if (eachPerDay <= 0f || hiredPace < 0f || machineHands < 0f || neighbourShare is < 0f or > 1f) yield return "eachPerDay must be above 0, hiredPace and machineHands not below 0, neighbourShare from 0 to 1";
    }
}

/// <summary>What a tile is like, for a pit: read from the ground sheet and the seed's fields.</summary>
public readonly record struct PitTile(double RainMm, double HeightM, int Hills, bool Rocks, double Field, double PressField);

/// <summary>What lies under a tile: nothing, or a seam with its kilograms and whether it can be pressed.</summary>
public readonly record struct PitSeam(double Kilograms, bool Presses)
{
    public bool Any => Kilograms > 0.0;
}

/// <summary>One lot of people with their machines on a pit's floor: their pace together, how many times as fast their machines make digging, and whether anybody there runs them.</summary>
public readonly record struct PitCrew(double Hands, double SpeedUp);

/// <summary>A day's food or pay handed out: how many got it, and what is left.</summary>
public readonly record struct PitShares(int Served, double Left);

/// <summary>
/// A pit's sums (D'thorga Industry 0.12.0; docs/development/world/open-cut.md, HM370 to HM375). Game-free, with tests. Where a seam lies and how much is in it follow from the world's seed and the
/// ground alone, so they need no saving; what is dug is people's work, day by day. No chance anywhere.
/// </summary>
public static class PitRule
{
    static double Ramp(double value, double none, double full) => Math.Clamp((value - none) / (full - none), 0.0, 1.0);

    /// <summary>How well a tile's country suits a seam, 0 to 1: low, wet and of the right rock. Hills by the game's own steps, 1 flat to 4 mountains; no seam under mountains.</summary>
    public static double Country(in PitTile tile, PitFigures f)
    {
        double hills = tile.Hills switch { <= 2 => 1.0, 3 => 0.6, _ => 0.0 };
        return Ramp(tile.RainMm, f.rainNone, f.rainFull) * (1.0 - Ramp(tile.HeightM, f.lowFull, f.lowNone)) * hills * (tile.Rocks ? 1.0 : f.otherRocks);
    }

    /// <summary>What lies under a tile.</summary>
    public static PitSeam Seam(in PitTile tile, PitFigures f)
    {
        if (tile.Field < f.leastField || Country(tile, f) < f.leastGround) return default;
        // The richer the seed's word, the thicker the seam. The fields run from about 0.1 to 0.9, so 0.85 already counts as the best there is.
        double thick = Ramp(tile.Field, f.leastField, 0.85);
        double years = f.leastYears + (f.mostYears - f.leastYears) * thick;
        return new PitSeam(years * 60.0 * f.yearsAtPerDay, tile.PressField >= f.leastPress);
    }

    /// <summary>
    /// How many people's digging a day comes to. A crew's machines speed up the digging of everybody there, up to so many people each, and the crews' machines share those people: twelve diggers do not
    /// each get the use of one excavator.
    /// </summary>
    /// <param name="others">Hands with no machines of their own: those who live there, and the hired.</param>
    public static double Hands(IEnumerable<PitCrew> crews, double others, PitFigures f) => Hands(crews, others, f, default).All;

    /// <summary>The same with a dredger, which has its people before any other machine does: nobody digs with two.</summary>
    public static PitHands Hands(IEnumerable<PitCrew> crews, double others, PitFigures f, PitDredge dredge)
    {
        double byHand = Math.Max(0.0, others), gained = 0.0;
        var machines = new List<double>();
        foreach (PitCrew crew in crews)
        {
            byHand += Math.Max(0.0, crew.Hands);
            if (crew.Hands > 0.0 && crew.SpeedUp > 1.0) machines.Add(crew.SpeedUp - 1.0);
        }
        machines.Sort(static (a, b) => b.CompareTo(a));
        double free = byHand;
        double aboard = dredge.Share > 0.0 && dredge.Times > 1.0 ? Math.Min(free, Math.Max(0.0, dredge.Crew)) : 0.0;
        double dredged = aboard * (dredge.Times - 1.0) * Math.Min(1.0, dredge.Share);
        free -= aboard;
        foreach (double machine in machines)
        {
            double helped = Math.Min(free, f.machineHands);
            gained += helped * machine;
            free -= helped;
        }
        return new PitHands(byHand + gained + dredged, dredged);
    }

    /// <summary>A day's digging in kilograms: no more than there is room for in the store, or than is left in the seam.</summary>
    public static double Dig(double hands, double stage, double room, double left, PitFigures f) =>
        Math.Max(0.0, Math.Min(Math.Min(hands * f.eachPerDay * stage, room), left));

    /// <summary>How long the rest lasts at so much a day, in days; null when nothing is being dug.</summary>
    public static double? DaysLeft(double left, double perDay) => perDay < 1.0 ? null : Math.Max(0.0, left) / perDay;

    /// <summary>Whether the end is near enough to be told.</summary>
    public static bool Ending(double left, double perDay, PitFigures f) => left > 0.0 && DaysLeft(left, perDay) is { } days && days <= f.warnDays;

    /// <summary>What people get of a store that is handed out a share each: whole shares only, first come, first served.</summary>
    public static PitShares HandOut(double store, int people, double each)
    {
        if (people <= 0) return new PitShares(0, Math.Max(0.0, store));
        if (each <= 0.0) return new PitShares(people, Math.Max(0.0, store));
        int served = Math.Clamp((int)Math.Floor(Math.Max(0.0, store) / each + 1e-6), 0, people);
        return new PitShares(served, Math.Max(0.0, store - served * each));
    }

    /// <summary>How many hands the towns near enough can send: so many each, and never more than a pit has work for.</summary>
    public static int Hireable(int towns, int eachTown, int most) => Math.Clamp(towns * eachTown, 0, Math.Max(0, most));

    // ---- What is made beside it (HM380, HM381) ----

    /// <summary>What a day's pressing uses and makes, in kilograms: raw coal over what is kept back for the station, no more than the works can take in a day, nor than there is room for.</summary>
    public static (double Used, double Made) Press(double store, double keep, double rawPerDay, double rawPerKilogram, double room)
    {
        if (rawPerKilogram <= 0.0) return default;
        double used = Math.Max(0.0, Math.Min(Math.Min(store - Math.Max(0.0, keep), rawPerDay), room * rawPerKilogram));
        return (used, used / rawPerKilogram);
    }

    /// <summary>What a station can promise until tomorrow, in watts: no more than the coal in the store lasts a day for, so that it never goes out in the night.</summary>
    public static double Promise(double store, double mostWatts, double rawPerKilowattDay) =>
        rawPerKilowattDay <= 0.0 ? mostWatts : Math.Clamp(store / rawPerKilowattDay * 1000.0, 0.0, mostWatts);

    /// <summary>What so many watts burn in so many hours, in kilograms.</summary>
    public static double Burn(double watts, double hours, double rawPerKilowattDay) => Math.Max(0.0, watts) / 1000.0 * hours / 24.0 * rawPerKilowattDay;

    /// <summary>A mean over the last days, for a page that says what is dug lately: each day counts a fifteenth, so a quadrum's work is what it shows.</summary>
    public static double Lately(double before, double today, int days) => days <= 0 ? today : before + (today - before) / Math.Min(15, days + 1);
}

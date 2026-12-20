using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The settling lines for people held in a closed room (Framework 0.814.0; PE21 to PE24 of docs/development/strategic-submarine-people.md;
/// the owner's card pe-closed-moods, "Outdoors, rest and recreation"), game-free. Each is worked once, when the room opens, from where the
/// need stood at closing, the hours closed and what the watch bill and the room gave; mental breaks are never settled, they come after
/// opening by the game's own rules. The rates marked [C] are the game's own (RimWorld 1.7's <c>Need_Outdoors</c>, <c>Need_Rest</c> and
/// <c>Need_Joy</c>, read with scripts/query-code.py); the rest are the agent's [A], for the owner to revise.
/// </summary>
/// <remarks>
/// For the next game: a need's level at closing, hours, and the hours a day each person sleeps and spends in a daylight room. Another game
/// passes its own rates in place of RimWorld's.
/// </remarks>
public static class SettlingLineRule
{
    // ---- Outdoors (PE21) ----

    /// <summary>The outdoors need's change a day under a thin roof indoors [C]: −0.32, and a fifth of that asleep in bed.</summary>
    public const double OutdoorsUnderRoofPerDay = -0.32;
    /// <summary>What a bed leaves of a falling outdoors need [C].</summary>
    public const double OutdoorsInBedShare = 0.2;
    /// <summary>The floor a thin roof holds the need to [C]: it never falls below 0.2 there ("cabin fever").</summary>
    public const double OutdoorsThinRoofFloor = 0.2;
    /// <summary>A daylight room's rise a day (the owner's card pe-daylight: "As outdoors under a thin roof"): the game's +1.0 [C].</summary>
    public const double OutdoorsDaylightPerDay = 1.0;

    /// <summary>
    /// The hours a day each person may spend in a daylight room (PE21 [A]): its places shared by the crew in turn, over the whole day,
    /// never more than the person's own hours awake off watch.
    /// </summary>
    public static double DaylightHoursEach(int places, int people, double awakeOffWatchHours)
    {
        if (places <= 0 || people <= 0) return 0;
        return Math.Clamp(places * 24.0 / people, 0, Math.Max(0, awakeOffWatchHours));
    }

    /// <summary>
    /// The outdoors need after <paramref name="hours"/> closed: the day's mix of sleep in bed, daylight-room hours and the rest awake under
    /// her roof, as the game moves it: falling, it never goes below the thin roof's floor (nor rises); rising, it stops at 1.
    /// </summary>
    public static double Outdoors(double start, double hours, double sleepHoursADay, double daylightHoursADay)
    {
        if (hours <= 0) return start;
        double sleep = Math.Clamp(sleepHoursADay, 0, 24);
        double light = Math.Clamp(daylightHoursADay, 0, 24 - sleep);
        double awake = 24 - sleep - light;
        double perDay = (sleep * OutdoorsUnderRoofPerDay * OutdoorsInBedShare + light * OutdoorsDaylightPerDay + awake * OutdoorsUnderRoofPerDay) / 24;
        double change = perDay * hours / 24;
        if (change >= 0) return Math.Min(1, start + change);
        return Math.Min(start, Math.Max(start + change, OutdoorsThinRoofFloor));
    }

    /// <summary>The share of a day's rate the game's need moves at each of its steps, every 150 ticks [C: Need_Outdoors, 0.0025].</summary>
    public const double OutdoorsStepShare = 0.0025;

    /// <summary>
    /// One step of the need for the outdoors at a rate a day (Framework 0.822.0; PE18, PE19), as the game's own step moves it [C]: a fall is a
    /// fifth in bed and never goes below <paramref name="floor"/> (nor lifts a level already under it); a rise stops at 1.
    /// </summary>
    public static double OutdoorsStep(double level, double perDay, bool inBed, double floor)
    {
        double change = (perDay < 0 && inBed ? perDay * OutdoorsInBedShare : perDay) * OutdoorsStepShare;
        if (change < 0) return Math.Min(level, Math.Max(level + change, floor));
        return Math.Min(level + change, 1);
    }

    // ---- Rest (PE22) ----

    /// <summary>Rest gained an hour asleep in a bed of full effectiveness [C: 0.005714286 each 150 ticks, 2,500 ticks an hour].</summary>
    public const double RestGainPerHour = 0.005714286 * 2500 / 150;
    /// <summary>Rest lost an hour awake while rested [C: 1.5833333E-05 a tick].</summary>
    public const double RestFallPerHour = 1.5833333E-05 * 2500;

    /// <summary>The game's slower fall once tired [C]: 0.7 below 0.28, 0.3 below 0.14, 0.6 below 0.01.</summary>
    public static double RestFallShare(double level) => level < 0.01 ? 0.6 : level < 0.14 ? 0.3 : level < 0.28 ? 0.7 : 1.0;

    /// <summary>
    /// Hours of sleep a day the watch bill leaves (PE22 [A]): three sections sleep 8 in 24, two sleep 4 (12 on watch, and the rest to eat,
    /// wash and keep the boat), one or none, none.
    /// </summary>
    public static double SleepHoursADay(int sections) => sections >= 3 ? 8 : sections == 2 ? 4 : 0;

    /// <summary>
    /// The rest need after <paramref name="hours"/> closed, hour by hour at the game's rates: each day its hours of sleep first, the rest
    /// awake. A bed's effectiveness (the game's, 1 for an ordinary bed) scales the gain. Held to 0 to 1. A person's rest rises and falls
    /// over each day of a watch bill, so what is settled is the mean of the spell's last day [A]: how rested someone on that bill is,
    /// rather than wherever in their day the room happened to open. A spell shorter than a day gives its own mean.
    /// </summary>
    public static double Rest(double start, double hours, double sleepHoursADay, double bedEffectiveness = 1.0)
    {
        double level = Math.Clamp(start, 0, 1);
        if (hours <= 0) return level;
        double sleep = Math.Clamp(sleepHoursADay, 0, 24);
        double gain = RestGainPerHour * Math.Max(0, bedEffectiveness);
        double lastDayFrom = Math.Max(0, hours - 24);
        double sum = 0, weight = 0;
        double done = 0;
        while (done < hours)
        {
            double step = Math.Min(1, hours - done);
            bool asleep = (done % 24) < sleep;
            level = asleep ? Math.Min(1, level + gain * step) : Math.Max(0, level - RestFallPerHour * RestFallShare(level) * step);
            done += step;
            if (done > lastDayFrom)
            {
                sum += level * step;
                weight += step;
            }
        }
        return weight > 0 ? sum / weight : level;
    }

    // ---- Recreation (PE23) ----

    /// <summary>What her comforts can give with none aboard (PE23 [A]).</summary>
    public const double RecreationBase = 0.3;
    /// <summary>What each kind of recreation aboard adds (PE23 [A]).</summary>
    public const double RecreationPerKind = 0.15;
    /// <summary>Recreation lost an hour while satisfied [C: 0.0015 each 150 ticks]; the line rises toward its level at the same pace [A].</summary>
    public const double RecreationPerHour = 0.0015 * 2500 / 150;

    /// <summary>The level her comforts hold recreation to: 0.3, and 0.15 more a kind, up to 1.</summary>
    public static double RecreationLevel(int kinds) => Math.Min(1, RecreationBase + RecreationPerKind * Math.Max(0, kinds));

    /// <summary>The recreation need after <paramref name="hours"/> closed: it moves toward what her comforts give, at the game's pace, and stops there.</summary>
    public static double Recreation(double start, double hours, int kinds)
    {
        double target = RecreationLevel(kinds);
        double move = RecreationPerHour * Math.Max(0, hours);
        return start > target ? Math.Max(target, start - move) : Math.Min(target, start + move);
    }

    // ---- Memories with dates (PE24) ----

    /// <summary>
    /// How old a memory is when its room opens, in hours, or −1 when its days are already past and it is not given (PE24): one half-spent
    /// at opening has half its days left. A memory with no end (0 days or less) is always given.
    /// </summary>
    public static double MemoryAgeHours(double happenedAtHour, double openedAtHour, double durationDays)
    {
        double age = Math.Max(0, openedAtHour - happenedAtHour);
        if (durationDays <= 0) return age;
        return age >= durationDays * 24 ? -1 : age;
    }
}

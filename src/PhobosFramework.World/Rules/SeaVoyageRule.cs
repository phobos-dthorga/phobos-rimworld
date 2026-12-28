using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a coaster does about the sea ahead (Framework 0.614.0; docs/development/living-region.md, LR42).</summary>
public enum SeaChoice
{
    /// <summary>Sail, or keep sailing: the sea ahead is within what she was made for.</summary>
    Sail,
    /// <summary>Stay in port until it calms (ST3's "stormbound").</summary>
    Wait,
    /// <summary>Caught out nearer her home port: turn back for it (ST3's "stormbound").</summary>
    TurnBack,
    /// <summary>Caught out nearer the far port: run on for it, the nearer shelter.</summary>
    PressOn,
}

/// <summary>
/// The sea decides (Framework 0.614.0; docs/development/living-region.md, LR42, feeding the living economy's ST3): before sailing and once a day at
/// sea, a coaster reads the worst waves ahead on her lane against what her design was made for. Above it, in port she waits; at sea she makes for
/// the nearer port, back home or on. A sheltered harbour (a bay, a fjord: ST1) calms its own waters, so a reading there is held against a higher
/// limit. A storm is only ever the weather already there (the sea's own reading); nothing here makes one.
/// <para>Every figure is authored [A], for the owner to revise.</para>
/// </summary>
public static class SeaVoyageRule
{
    /// <summary>The highest waves a coaster is made for where the boats' own reading cannot be had, in metres [A]: a coaster's length class
    /// (the vehicles' SeakeepingRule, category B), written here because the Framework's core cannot see the vehicles' rules.</summary>
    public const double FallbackLimitMetres = 4.0;

    /// <summary>What a sheltered harbour adds to the limit in its own waters, in metres [A].</summary>
    public const double ShelteredMetres = 1.0;

    /// <summary>How many places along the lane ahead are read, at most [A]: enough to catch a gale between, few enough to cost little.</summary>
    public const int MostReadings = 6;

    /// <summary>How far ahead in time she looks, at most, in hours, and how often within it [A]. The most is what a forecast can give her;
    /// by herself she sees only <see cref="OwnLookHours"/>.</summary>
    public const int MostHoursAhead = 48, HoursStep = 6;

    /// <summary>How far ahead a skipper sees the sea by herself, with no forecast heard, in hours (LR52; the owner's card 1 of 13 Dec 2026, "Own
    /// 12-hour look"): the sky, the glass and her own wits. A forecast heard in port lets her read further (<see cref="LookHours"/>).</summary>
    public const int OwnLookHours = 12;

    /// <summary>How often a ship waiting in port looks again, and one at sea, in hours [A].</summary>
    public const int WaitingLookHours = 6, AtSeaLookHours = 24;

    /// <summary>What she does: <paramref name="inPort"/> before she has sailed, <paramref name="tooRough"/> when any reading ahead is above
    /// its limit, <paramref name="shareDone"/> the share of her lane behind her.</summary>
    public static SeaChoice Decide(bool inPort, bool tooRough, double shareDone)
    {
        if (!tooRough) return SeaChoice.Sail;
        if (inPort) return SeaChoice.Wait;
        return shareDone < 0.5 ? SeaChoice.TurnBack : SeaChoice.PressOn;
    }

    /// <summary>The limit at a place: hers, raised in a sheltered harbour's own waters.</summary>
    public static double LimitAt(double limit, bool shelteredHere) => limit + (shelteredHere ? ShelteredMetres : 0.0);

    /// <summary>The places along a lane to read, by index: from <paramref name="from"/> to its last, evenly, at most <see cref="MostReadings"/>,
    /// the first and last always among them.</summary>
    public static List<int> Readings(int laneCount, int from)
    {
        var picked = new List<int>();
        if (laneCount <= 0) return picked;
        from = Math.Clamp(from, 0, laneCount - 1);
        int span = laneCount - 1 - from;
        int count = Math.Min(MostReadings, span + 1);
        for (int i = 0; i < count; i++)
        {
            int index = count == 1 ? from : from + (int)Math.Round((double)span * i / (count - 1));
            if (picked.Count == 0 || picked[picked.Count - 1] != index) picked.Add(index);
        }
        return picked;
    }

    /// <summary>The hours ahead to read: the hours left of her trip, at least one step and at most <see cref="MostHoursAhead"/>.</summary>
    public static int HoursAhead(double hoursLeft) => HoursAhead(hoursLeft, MostHoursAhead);

    /// <summary>The hours ahead to read: the hours left of her trip, at least one step and at most <paramref name="mostHours"/> (what she can see).</summary>
    public static int HoursAhead(double hoursLeft, int mostHours) =>
        (int)Math.Clamp(Math.Ceiling(hoursLeft), HoursStep, Math.Clamp(mostHours, HoursStep, MostHoursAhead));

    /// <summary>How far she can see (LR52): her own look, or a forecast's hours where she heard one in port that reads further, never past
    /// <see cref="MostHoursAhead"/>.</summary>
    public static int LookHours(int forecastHours) => Math.Clamp(Math.Max(OwnLookHours, forecastHours), OwnLookHours, MostHoursAhead);

    /// <summary>How far a coast station's weather radar sees, in world tiles (LR66; the owner's card D of 14 Dec 2026, "half NAVTEX"): half of
    /// NAVTEX's designed reach of about 400 nautical miles (IMO NAVTEX Manual §5.2.3), so about 370 km at 30 km a tile. A real radar reads rain to
    /// 460 km and the wind in it to 230 km (NEXRAD); the owner's reach sits between.</summary>
    public const double RadarTiles = 12;

    /// <summary>How often the radar's warnings are judged, in game hours (LR66). A real radar sweeps every 5 to 10 minutes (NEXRAD, the Bureau of
    /// Meteorology); hourly is the most our performance rules allow, and the sea changes slowly next to a sweep.</summary>
    public const int RadarLookHours = 1;

    /// <summary>How far ahead in time a warning reads the sea on her lane within the radar's reach, in hours (LR66; the owner's card E of 14 Dec
    /// 2026, "Radar now, forecast 12h"): the radar shows where the weather is now, and the warning carries the station's own forecast for her lane,
    /// as real coast stations send gale warnings from forecasts. A radar's nowcast alone holds its skill for about two hours, and the sea replay
    /// found two hours saved no voyage: by then the gale is on her. Twelve is her own look, so a warned look agrees with the warning.</summary>
    public const int WarningAheadHours = OwnLookHours;

    /// <summary>Whether the station warns her (LR66): she is at sea and still outward (a ship already making for home needs no warning), and the
    /// radar sees the sea above her limit somewhere on her lane ahead within its reach. Warned, she looks now (card B: "look first") and makes for
    /// the nearer port by <see cref="Decide"/>.</summary>
    public static bool RadarWarns(bool inPort, bool homeward, bool roughSeen) => !inPort && !homeward && roughSeen;

    /// <summary>Whether a forecast held her (LR52): in port, her own look would have sailed her, and the forecast's longer look found the sea ahead
    /// above her limit, so she waits. Only such a wait is the forecast's saving; one her own eyes would have called is not.</summary>
    public static bool ForecastHeld(bool inPort, bool roughByOwnLook, bool roughByForecast) => inPort && !roughByOwnLook && roughByForecast;
}

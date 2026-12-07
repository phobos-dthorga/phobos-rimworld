using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Random = System.Random;

namespace Phobos.Framework.Forecasts;

/// <summary>One day of a forecast.</summary>
public sealed class DayAhead
{
    /// <summary>The day's name, such as "today" or "12th of Aprimay".</summary>
    public string Name = "";
    /// <summary>The sky it is most likely to show, and the chance of rain or snow at some time in it.</summary>
    public SkyKind Kind;
    public double Wet;
    public float Low, High;
}

/// <summary>
/// What a station tells, worked out once an hour and then only read (Framework 0.451.0; docs/development/weather-station.md, WX9 and WX10). Every chance in it is the
/// true one, given what the instruments see (<see cref="ForecastRule"/>).
/// </summary>
public sealed class Forecast
{
    public readonly int Made;
    public readonly bool HasBarometer, HasScreen;
    /// <summary>A screen that stands well enough, and has been read: temperatures are told.</summary>
    public readonly bool HasTemperature;
    /// <summary>The hours ahead that are told: three days by a screen, a day and a quarter by a barometer alone.</summary>
    public readonly int Hours;
    public readonly ForecastRule.Glass Glass;
    /// <summary>The kind it takes the next change for, and the hours from now between which that comes.</summary>
    public readonly SkyKind NextKind;
    public readonly (int Soonest, int Latest) Change;
    public readonly SkyKind NowKind;
    /// <summary>For each hour ahead, the chance of each kind of sky.</summary>
    public readonly double[][] Kinds;
    /// <summary>For each hour ahead, the temperature, °C.</summary>
    public readonly float[] Temperatures;
    /// <summary>The coldest before ten in the morning to come.</summary>
    public readonly float TonightLow;
    public readonly List<DayAhead> Days = new();
    /// <summary>The station's skill at the next change and a day ahead, for its page.</summary>
    public readonly double SkillNow, SkillDay;

    /// <summary>What the instruments that stand on a map can do together.</summary>
    public static double[] SkillsOf(MapComponent_PhobosForecast station)
    {
        double[] skills = ForecastRule.Skills(station.HasBarometer, station.Screen is { } screen ? screen.Quality * station.Readings / ForecastRule.FullRecord : 0);
        foreach (ForecastHelp help in station.Helps) skills = ForecastRule.Best(skills, help.Skills);
        return skills;
    }

    public Forecast(MapComponent_PhobosForecast station, SkyPlace place, double[] skills, int now)
    {
        Map map = station.map;
        Made = now;
        CompPhobosWeatherInstrument? screen = station.Screen;
        HasBarometer = station.HasBarometer;
        HasScreen = screen is { Quality: > 0f };
        HasTemperature = HasScreen && station.Readings > 0;
        SkillNow = skills[0];
        SkillDay = skills[1];
        Hours = HasTemperature ? 72 : 30;

        NowKind = WeatherPlace.Kind(map.weatherManager.curWeather);
        List<HeldSky> ahead = station.SeenAhead;
        int left = Math.Max(0, station.NowEnds - now);
        NextKind = ahead.Count > 0 ? place.Sorts[ahead[0].id].kind : NowKind;
        Change = ForecastRule.ChangeBetween(left, ForecastRule.SkillAt(skills, station.NowEnds, now), station.Lean);
        Glass = ForecastRule.Reads(NowKind, NextKind, left);

        // A hot thing beside the screen makes every figure it gives too warm.
        float wrong = HasTemperature && screen!.HotNear ? (float)ForecastRule.HotNearError : 0f;
        Temperatures = new float[Hours];
        if (HasTemperature)
            for (int hour = 0; hour < Hours; hour++) Temperatures[hour] = (float)place.TemperatureAt(now + hour * ForecastRule.TicksPerHour) + wrong;

        int toMidnight = (int)((1f - GenLocalDate.DayPercent(map)) * ForecastRule.TicksPerDay);
        var spans = new List<(int From, int To)>();
        for (int day = 0; day < (HasTemperature ? 3 : 2); day++)
            spans.Add((day == 0 ? now : now + toMidnight + (day - 1) * ForecastRule.TicksPerDay, now + toMidnight + day * ForecastRule.TicksPerDay));
        // The same dice for as long as this weather lasts, so the odds do not tremble from hour to hour.
        var dice = new Random(now - map.weatherManager.curWeatherAge);
        SkyChances chances = ForecastRule.Play(now, map.weatherManager.curWeather.defName, station.NowEnds, ahead, skills, place, Hours, spans, dice.NextDouble);
        Kinds = ForecastRule.Smoothed(chances.Hours, skills[1]);
        for (int day = 0; day < spans.Count; day++)
        {
            (int from, int to) = spans[day];
            var one = new DayAhead { Name = Name(day), Wet = chances.Wet[day], Kind = Likeliest(now, from, to, chances.Wet[day]) };
            (one.Low, one.High) = Span(now, from, to);
            Days.Add(one);
        }
        // Until ten in the morning: today's, if it is earlier than that now.
        int toTen = (int)(((GenLocalDate.DayPercent(map) < 10f / 24f ? 0f : 1f) + 10f / 24f - GenLocalDate.DayPercent(map)) * ForecastRule.TicksPerDay);
        TonightLow = Span(now, now, now + toTen).Low;
    }

    static string Name(int day) => day switch
    {
        0 => "PhobosForecast_Today".Translate(),
        1 => "PhobosForecast_Tomorrow".Translate(),
        _ => "PhobosForecast_DayAfter".Translate(),
    };

    /// <summary>The sky to show for a day: a wet one when rain or snow is likelier than not, and otherwise the likeliest of the dry ones.</summary>
    SkyKind Likeliest(int now, int from, int to, double wet)
    {
        var sums = new double[ForecastRule.KindCount];
        for (int hour = 0; hour < Hours; hour++)
        {
            int at = now + hour * ForecastRule.TicksPerHour;
            if (at < from || at >= to) continue;
            for (int kind = 0; kind < sums.Length; kind++) sums[kind] += Kinds[hour][kind];
        }
        SkyKind best = SkyKind.Fair;
        double most = -1;
        foreach (SkyKind kind in (SkyKind[])Enum.GetValues(typeof(SkyKind)))
            if (ForecastRule.Wet(kind) == wet >= 0.5 && sums[(int)kind] > most) (best, most) = (kind, sums[(int)kind]);
        return best;
    }

    (float Low, float High) Span(int now, int from, int to)
    {
        float low = float.MaxValue, high = float.MinValue;
        for (int hour = 0; hour < Hours; hour++)
        {
            int at = now + hour * ForecastRule.TicksPerHour;
            if (at < from || at > to) continue;
            low = Mathf.Min(low, Temperatures[hour]);
            high = Mathf.Max(high, Temperatures[hour]);
        }
        return low > high ? (Temperatures[0], Temperatures[0]) : (low, high);
    }

    /// <summary>When the next change comes, in words.</summary>
    public string ChangeWords() => Change.Soonest <= 0
        ? "PhobosForecast_ChangeWithin".Translate(Change.Latest.Named("HOURS")).Resolve()
        : "PhobosForecast_ChangeBetween".Translate(Change.Soonest.Named("SOONEST"), Change.Latest.Named("LATEST")).Resolve();

    public string GlassWords() => ("PhobosForecast_Glass" + Glass).Translate().Resolve();
}

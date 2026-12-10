using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>
/// The weather station's page (Framework 0.451.0; docs/development/weather-station.md, WX10): the days ahead, each hour's chances as bands of colour, the temperature to come,
/// and how the last month's forecasts turned out. It shows what <see cref="Forecast"/> holds and works nothing out.
/// </summary>
public sealed class Window_PhobosForecast : KitPanel
{
    const float Gap = 10f, TopHeight = 124f, DayWidth = 132f, LegendHeight = 22f, AxisWidth = 40f, HourHeight = 18f, RecordHeight = 118f, CalendarHeight = 30f;

    readonly Map map;

    protected override Vector2 WantedSize => new(980f, 720f);

    Window_PhobosForecast(Map map)
    {
        this.map = map;
        resizeable = true;
    }

    /// <summary>Opens the page of a map's station, or closes it when it is open.</summary>
    public static void Toggle(Map map)
    {
        if (Find.WindowStack.WindowOfType<Window_PhobosForecast>() is { } open)
        {
            open.Close();
            if (open.map == map) return;
        }
        if (MapComponent_PhobosForecast.For(map)?.Current == null) return;
        Find.WindowStack.Add(new Window_PhobosForecast(map));
        if (Seen.Wants("framework.forecast-page")) Seen.Note("framework.forecast-page");
    }

    protected override string? Title => Find.Maps.Contains(map) ? "PhobosForecast_Title".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve() : null;

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        if (!Find.Maps.Contains(map) || MapComponent_PhobosForecast.For(map) is not { Current: { } forecast } station)
        {
            Close();
            return;
        }
        float y = inRect.y;
        float x = inRect.x;
        foreach (DayAhead day in forecast.Days)
        {
            DrawDay(new Rect(x, y, DayWidth, TopHeight), day, forecast);
            x += DayWidth + Gap;
        }
        DrawStation(new Rect(x, y, inRect.xMax - x, TopHeight), station, forecast);
        y += TopHeight + Gap;

        // The planting calendar (PC2), between the hours and the record, where the home is measured.
        string? calendar = FrostCalendars.Line(map);
        float calendarSpace = calendar != null ? CalendarHeight + Gap : 0f;
        float bottom = inRect.yMax - RecordHeight - Gap - calendarSpace, graphs = bottom - y - LegendHeight - HourHeight - Gap;
        DrawLegend(new Rect(inRect.x + AxisWidth, y, inRect.width - AxisWidth, LegendHeight), forecast);
        y += LegendHeight;
        float bandsHeight = forecast.HasTemperature ? graphs * 0.52f : graphs;
        var bands = new Rect(inRect.x + AxisWidth, y, inRect.width - AxisWidth, bandsHeight);
        DrawBands(bands, forecast);
        DrawHours(new Rect(bands.x, bands.yMax, bands.width, HourHeight), bands.y, forecast);
        if (forecast.HasTemperature) DrawTemperature(new Rect(bands.x, bands.yMax + HourHeight + Gap, bands.width, graphs - bandsHeight - 2f), forecast);
        if (calendar != null) DrawCalendar(new Rect(inRect.x, inRect.yMax - RecordHeight - Gap - CalendarHeight, inRect.width, CalendarHeight), calendar);
        DrawRecord(new Rect(inRect.x, inRect.yMax - RecordHeight, inRect.width, RecordHeight), station);
    }

    // ---- The planting calendar ----

    /// <summary>The home's frost calendar in a line, and the way through to the almanac where a mod keeps one (PC2).</summary>
    void DrawCalendar(Rect rect, string line)
    {
        Widgets.DrawBoxSolid(rect, ForecastPictures.Panel);
        Rect inner = rect.ContractedBy(8f, 3f);
        GUI.DrawTexture(new Rect(inner.x, inner.center.y - 9f, 18f, 18f), ForecastPictures.Frost);
        inner.xMin += 24f;
        if (FrostCalendars.Almanac is { } almanac && almanac.Kept())
        {
            const float ButtonWidth = 116f;
            var button = new Rect(inner.xMax - ButtonWidth, inner.y, ButtonWidth, inner.height);
            inner.xMax = button.x - 8f;
            bool pressed = Widgets.ButtonText(button, "      " + "PhobosCalendar_ToAlmanac".Translate());
            GUI.DrawTexture(new Rect(button.x + 5f, button.center.y - 9f, 18f, 18f), almanac.Icon);
            if (pressed) almanac.Open(map);
            TooltipHandler.TipRegion(button, "PhobosCalendar_ToAlmanacTip".Translate());
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft)) Widgets.Label(inner, line);
        TooltipHandler.TipRegion(inner, "PhobosCalendar_Head".Translate());
    }

    // ---- The days ----

    static void DrawDay(Rect rect, DayAhead day, Forecast forecast)
    {
        Widgets.DrawBoxSolid(rect, ForecastPictures.Panel);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperCenter)) Widgets.Label(new Rect(rect.x, rect.y + 4f, rect.width, 24f), day.Name.CapitalizeFirst());
        GUI.DrawTexture(new Rect(rect.x + 12f, rect.y + 32f, 48f, 48f), ForecastPictures.Of(day.Kind));
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter)) Widgets.Label(new Rect(rect.x + 62f, rect.y + 34f, rect.width - 66f, 44f), ((float)day.Wet).ToStringPercent("0"));
        string under = ForecastPictures.NameOf(day.Kind).CapitalizeFirst();
        if (forecast.HasTemperature) under += "\n" + "PhobosForecast_Span".Translate(day.Low.ToStringTemperature("F0").Named("LOW"), day.High.ToStringTemperature("F0").Named("HIGH")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, ForecastPictures.Faint)) Widgets.Label(new Rect(rect.x, rect.y + 84f, rect.width, 38f), under);
        if (forecast.HasTemperature && day.Low <= 0f) GUI.DrawTexture(new Rect(rect.xMax - 22f, rect.y + 5f, 17f, 17f), ForecastPictures.Frost);
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, "PhobosForecast_DayTip".Translate(((float)day.Wet).ToStringPercent("0").Named("CHANCE")));
    }

    static void DrawStation(Rect rect, MapComponent_PhobosForecast station, Forecast forecast)
    {
        Widgets.DrawBoxSolid(rect, ForecastPictures.Panel);
        Rect inner = rect.ContractedBy(8f, 5f);
        float dial = Mathf.Min(inner.height, 108f);
        DrawDial(new Rect(inner.xMax - dial, inner.y, dial, inner.height), forecast);
        inner.width -= dial + 8f;
        var lines = new List<string>
        {
            "PhobosForecast_NowLine".Translate(station.map.weatherManager.curWeather.LabelCap.Named("WEATHER")).Resolve(),
            forecast.ChangeWords().CapitalizeFirst(),
        };
        if (station.Screen is not { } screen) lines.Add("PhobosForecast_CardNeedsScreen".Translate().Resolve());
        else
        {
            lines.Add("PhobosForecast_ScreenPlace".Translate(screen.Quality.ToStringPercent().Named("SHARE")).Resolve() + (screen.HotNear ? " " + "PhobosForecast_PlaceHot".Translate().Resolve() : ""));
            lines.Add("PhobosForecast_Record".Translate(station.Readings.Named("READINGS"), ForecastRule.FullRecord.Named("FULL")).Resolve());
        }
        if (!forecast.HasBarometer) lines.Add("PhobosForecast_NoBarometer".Translate().Resolve());
        foreach (ForecastHelp help in station.Helps) lines.Add("PhobosForecast_HelpLine".Translate(help.Label.Named("HELP")).Resolve());
        if (station.SurprisedAt >= 0 && Find.TickManager.TicksGame - station.SurprisedAt < GenDate.TicksPerDay) lines.Add("PhobosForecast_Surprised".Translate().Resolve());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft)) Widgets.Label(inner, string.Join("\n", lines));
        if (Mouse.IsOver(inner))
            TooltipHandler.TipRegion(inner, "PhobosForecast_SkillTip".Translate(((float)forecast.SkillNow).ToStringPercent("0").Named("NEXT"), ((float)forecast.SkillDay).ToStringPercent("0").Named("DAY")));
    }

    /// <summary>The glass: a half dial, stormy to the left and fair to the right.</summary>
    static void DrawDial(Rect rect, Forecast forecast)
    {
        var middle = new Vector2(rect.center.x, rect.y + rect.height * 0.62f);
        float radius = Mathf.Min(rect.width * 0.48f, rect.height * 0.56f);
        const int Steps = 18;
        for (int i = 0; i < Steps; i++)
        {
            float share = (i + 0.5f) / Steps;
            Color colour = share < 1 / 3f ? ForecastPictures.ColourOf(SkyKind.Storm) : share < 2 / 3f ? ForecastPictures.ColourOf(SkyKind.Cloud) : ForecastPictures.ColourOf(SkyKind.Fair);
            Widgets.DrawLine(At(middle, radius, i / (float)Steps), At(middle, radius, (i + 1) / (float)Steps), colour, 4f);
        }
        float reads = forecast.Glass switch { ForecastRule.Glass.Stormy => 1 / 6f, ForecastRule.Glass.Changing => 0.5f, _ => 5 / 6f };
        Widgets.DrawLine(middle, At(middle, radius - 7f, reads), Color.white, 2.5f);
        Widgets.DrawBoxSolid(new Rect(middle.x - 3f, middle.y - 3f, 6f, 6f), Color.white);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperCenter)) Widgets.Label(new Rect(rect.x - 10f, middle.y + 8f, rect.width + 20f, 26f), forecast.GlassWords().CapitalizeFirst());
    }

    static Vector2 At(Vector2 middle, float radius, float share)
    {
        float angle = Mathf.PI * (1f - share);
        return new Vector2(middle.x + Mathf.Cos(angle) * radius, middle.y - Mathf.Sin(angle) * radius);
    }

    // ---- The hours ----

    static void DrawLegend(Rect rect, Forecast forecast)
    {
        float x = rect.x;
        using var text = new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ForecastPictures.Faint);
        for (int kind = 0; kind < ForecastRule.KindCount; kind++)
        {
            if (!forecast.Kinds.Any(hour => hour[kind] > 0.005)) continue;
            string name = ForecastPictures.NameOf((SkyKind)kind);
            Widgets.DrawBoxSolid(new Rect(x, rect.y + 6f, 10f, 10f), ForecastPictures.ColourOf((SkyKind)kind));
            float width = Text.CalcSize(name).x + 6f;
            Widgets.Label(new Rect(x + 14f, rect.y, width, rect.height), name);
            x += width + 26f;
        }
    }

    static void DrawBands(Rect rect, Forecast forecast)
    {
        Widgets.DrawBoxSolid(rect, ForecastPictures.Ground);
        float wide = rect.width / forecast.Hours;
        if (Event.current.type == EventType.Repaint)
            for (int hour = 0; hour < forecast.Hours; hour++)
            {
                float y = rect.yMax;
                // Wettest at the foot, so that rain rises from the ground of the graph as it grows likelier.
                for (int kind = ForecastRule.KindCount - 1; kind >= 0; kind--)
                {
                    float height = (float)forecast.Kinds[hour][kind] * rect.height;
                    if (height < 0.5f) continue;
                    y -= height;
                    Widgets.DrawBoxSolid(new Rect(rect.x + hour * wide, y, wide + 0.5f, height), ForecastPictures.ColourOf((SkyKind)kind));
                }
            }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, ForecastPictures.Faint))
            foreach (int percent in new[] { 0, 50, 100 })
            {
                float y = rect.yMax - rect.height * percent / 100f;
                Widgets.DrawBoxSolid(new Rect(rect.x, y, rect.width, 1f), ForecastPictures.Line);
                Widgets.Label(new Rect(rect.x - AxisWidth, Mathf.Min(y - 8f, rect.yMax - 14f), AxisWidth - 5f, 20f), (percent / 100f).ToStringPercent("0"));
            }
        if (!Mouse.IsOver(rect)) return;
        int at = Mathf.Clamp((int)((Event.current.mousePosition.x - rect.x) / wide), 0, forecast.Hours - 1);
        Widgets.DrawBoxSolid(new Rect(rect.x + at * wide, rect.y, 1f, rect.height), Color.white);
        TooltipHandler.TipRegion(rect, () => HourTip(forecast, at), 918_273_402);
    }

    static string HourTip(Forecast forecast, int hour)
    {
        string text = "PhobosForecast_HourTip".Translate(hour.Named("HOURS")).Resolve();
        foreach (int kind in Enumerable.Range(0, ForecastRule.KindCount).Where(kind => forecast.Kinds[hour][kind] >= 0.005).OrderByDescending(kind => forecast.Kinds[hour][kind]))
            text += "\n" + ForecastPictures.NameOf((SkyKind)kind).CapitalizeFirst() + ": " + ((float)forecast.Kinds[hour][kind]).ToStringPercent("0");
        if (forecast.HasTemperature) text += "\n" + forecast.Temperatures[hour].ToStringTemperature("F0");
        return text;
    }

    void DrawHours(Rect rect, float top, Forecast forecast)
    {
        float wide = rect.width / forecast.Hours;
        int hourNow = GenLocalDate.HourOfDay(map) - (Find.TickManager.TicksGame - forecast.Made) / ForecastRule.TicksPerHour;
        using var text = new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, ForecastPictures.Faint);
        for (int hour = 0; hour < forecast.Hours; hour++)
        {
            int clock = ((hourNow + hour) % 24 + 24) % 24;
            if (clock % 6 != 0) continue;
            float x = rect.x + hour * wide;
            Widgets.DrawBoxSolid(new Rect(x, top, clock == 0 ? 2f : 1f, rect.yMax - top - (clock == 0 ? 4f : 12f)), clock == 0 ? new Color(0f, 0f, 0f, 0.55f) : new Color(0f, 0f, 0f, 0.25f));
            if (x + 34f < rect.xMax) Widgets.Label(new Rect(x + 3f, rect.y, 60f, rect.height + 4f), "PhobosForecast_Clock".Translate(clock.Named("HOUR")));
        }
    }

    static void DrawTemperature(Rect rect, Forecast forecast)
    {
        Widgets.DrawBoxSolid(rect, ForecastPictures.Ground);
        float low = Mathf.Min(forecast.Temperatures) - 2f, high = Mathf.Max(forecast.Temperatures) + 2f;
        if (high - low < 12f) (low, high) = ((low + high) / 2f - 6f, (low + high) / 2f + 6f);
        float wide = rect.width / forecast.Hours;
        float Y(float degrees) => rect.yMax - (degrees - low) / (high - low) * rect.height;
        if (low < 0f && high > 0f) Widgets.DrawBoxSolid(new Rect(rect.x, Y(0f), rect.width, rect.yMax - Y(0f)), new Color(0.3f, 0.55f, 0.9f, 0.12f));
        else if (high <= 0f) Widgets.DrawBoxSolid(rect, new Color(0.3f, 0.55f, 0.9f, 0.12f));
        if (Event.current.type == EventType.Repaint)
            for (int hour = 1; hour < forecast.Hours; hour++)
            {
                float before = forecast.Temperatures[hour - 1], after = forecast.Temperatures[hour];
                Widgets.DrawLine(new Vector2(rect.x + (hour - 0.5f) * wide, Y(before)), new Vector2(rect.x + (hour + 0.5f) * wide, Y(after)), after <= 0f ? ForecastPictures.Cold : ForecastPictures.Warm, 2f);
            }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, ForecastPictures.Faint))
        {
            foreach (float degrees in new[] { low + 2f, high - 2f }) Widgets.Label(new Rect(rect.x - AxisWidth, Y(degrees) - 10f, AxisWidth - 5f, 20f), degrees.ToStringTemperature("F0"));
        }
        if (low < 0f && high > 0f) Widgets.DrawBoxSolid(new Rect(rect.x, Y(0f), rect.width, 1f), new Color(0.55f, 0.8f, 1f, 0.5f));
        if (!Mouse.IsOver(rect)) return;
        int at = Mathf.Clamp((int)((Event.current.mousePosition.x - rect.x) / wide), 0, forecast.Hours - 1);
        Widgets.DrawBoxSolid(new Rect(rect.x + at * wide, rect.y, 1f, rect.height), Color.white);
        TooltipHandler.TipRegion(rect, () => HourTip(forecast, at), 918_273_403);
    }

    // ---- How it turned out ----

    static void DrawRecord(Rect rect, MapComponent_PhobosForecast station)
    {
        IReadOnlyList<ForecastDay> days = station.Days;
        Widgets.DrawBoxSolid(rect, ForecastPictures.Panel);
        Rect inner = rect.ContractedBy(8f, 5f);
        int right = days.Count(day => ForecastRule.Right(day.chance, day.came));
        string head = days.Count == 0 ? "PhobosForecast_RecordNone".Translate().Resolve()
            : "PhobosForecast_RecordHead".Translate(right.Named("RIGHT"), days.Count.Named("DAYS")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(inner.x, inner.y, inner.width, 24f), head);
        if (days.Count == 0) return;
        float wide = Mathf.Min(30f, inner.width / MapComponent_PhobosForecast.DaysKept), top = inner.y + 28f, tall = inner.height - 52f;
        for (int i = 0; i < days.Count; i++)
        {
            ForecastDay day = days[i];
            var column = new Rect(inner.x + i * wide, top, wide - 4f, tall);
            Widgets.DrawBoxSolid(column, ForecastPictures.Ground);
            float height = tall * day.chance;
            Widgets.DrawBoxSolid(new Rect(column.x, column.yMax - height, column.width, height), ForecastPictures.ColourOf(SkyKind.Rain));
            // What came, under its column: a picture, so that it is never told by colour alone.
            GUI.color = ForecastRule.Right(day.chance, day.came) ? Color.white : ForecastPictures.ColourOf(SkyKind.Storm);
            GUI.DrawTexture(new Rect(column.center.x - 9f, column.yMax + 2f, 18f, 18f), ForecastPictures.Of(day.came ? SkyKind.Rain : SkyKind.Fair));
            GUI.color = Color.white;
            if (!Mouse.IsOver(column)) continue;
            string tip = (day.came ? "PhobosForecast_RecordCame" : "PhobosForecast_RecordDry").Translate(day.chance.ToStringPercent("0").Named("CHANCE")).Resolve();
            if (day.low > ForecastDay.NoLow && day.coldest > ForecastDay.NoLow)
                tip += "\n" + "PhobosForecast_RecordLow".Translate(day.low.ToStringTemperature("F0").Named("LOW"), day.coldest.ToStringTemperature("F0").Named("CAME")).Resolve();
            TooltipHandler.TipRegion(column, tip);
        }
    }
}

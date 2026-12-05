using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>Where the weather card stands on the screen.</summary>
public enum WeatherCardPlace
{
    TopRight,
    TopLeft,
    RightEdge,
    Off,
}

/// <summary>
/// The small card with the days ahead (Framework 0.451.0; docs/development/weather-station.md, WX9): a picture and the chance of rain or snow for each day, what the glass
/// says, and tonight's low with a frost mark. A click opens the station's page. It shows what is worked out once an hour.
/// </summary>
public static class ForecastCard
{
    const string GuardKey = "The weather card";
    const float DayWidth = 62f, Height = 86f, FootHeight = 20f, Edge = 6f;
    static readonly Color Back = new(0.07f, 0.08f, 0.09f, 0.82f), Border = new(1f, 1f, 1f, 0.16f);

    public static void OnGUI(Map map, Forecast forecast)
    {
        WeatherCardPlace place = FrameworkMod.Settings.weatherCard;
        if (place == WeatherCardPlace.Off || WorldRendererUtility.WorldSelected || Find.ScreenshotModeHandler.Active || KitGuard.Resting(GuardKey)) return;
        try { Draw(map, forecast, place); }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); }
    }

    static void Draw(Map map, Forecast forecast, WeatherCardPlace place)
    {
        float width = DayWidth * Mathf.Max(forecast.Days.Count, 3) + 2 * Edge, height = Height + 2 * Edge;
        var rect = new Rect(place == WeatherCardPlace.TopLeft ? 150f : UI.screenWidth - width - 8f, place == WeatherCardPlace.RightEdge ? UI.screenHeight * 0.3f : 8f, width, height);
        Event now = Event.current;
        if (now.type == EventType.Repaint)
        {
            Widgets.DrawBoxSolid(rect, Back);
            GUI.color = Mouse.IsOver(rect) ? Color.white : Border;
            Widgets.DrawBox(rect);
            GUI.color = Color.white;
            Rect inner = rect.ContractedBy(Edge);
            float x = inner.x + (inner.width - DayWidth * forecast.Days.Count) / 2f;
            foreach (DayAhead day in forecast.Days)
            {
                DrawDay(new Rect(x, inner.y, DayWidth, inner.height - FootHeight), day);
                x += DayWidth;
            }
            DrawFoot(new Rect(inner.x, inner.yMax - FootHeight, inner.width, FootHeight), forecast);
        }
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, () => Tip(forecast), 918_273_401);
        if (Widgets.ButtonInvisible(rect)) Window_PhobosForecast.Toggle(map);
    }

    static void DrawDay(Rect rect, DayAhead day)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, ForecastPictures.Faint)) Widgets.Label(new Rect(rect.x - 4f, rect.y - 3f, rect.width + 8f, 18f), day.Name);
        GUI.DrawTexture(new Rect(rect.center.x - 14f, rect.y + 14f, 28f, 28f), ForecastPictures.Of(day.Kind));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, day.Wet >= 0.5 ? ForecastPictures.ColourOf(SkyKind.Snow) : Color.white))
            Widgets.Label(new Rect(rect.x, rect.y + 43f, rect.width, 20f), ((float)day.Wet).ToStringPercent("0"));
    }

    static void DrawFoot(Rect rect, Forecast forecast)
    {
        if (!forecast.HasTemperature)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, Color.white)) Widgets.Label(rect, forecast.GlassWords());
            return;
        }
        bool frost = forecast.TonightLow <= 0f;
        string text = "PhobosForecast_CardLow".Translate(forecast.TonightLow.ToStringTemperature("F0").Named("LOW")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, frost ? ForecastPictures.Cold : Color.white)) Widgets.Label(rect, text);
        if (frost) GUI.DrawTexture(new Rect(rect.x, rect.y + 2f, 16f, 16f), ForecastPictures.Frost);
    }

    static string Tip(Forecast forecast)
    {
        string text = "PhobosForecast_CardTip".Translate().Resolve() + "\n\n"
            + "PhobosForecast_GlassLine".Translate(forecast.GlassWords().Named("READING"), forecast.ChangeWords().Named("CHANGE")).Resolve();
        if (!forecast.HasTemperature) text += "\n" + (forecast.HasScreen ? "PhobosForecast_CardNeedsReading" : "PhobosForecast_CardNeedsScreen").Translate().Resolve();
        return text;
    }
}

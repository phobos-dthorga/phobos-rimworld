using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Forecasts;

public enum WeatherInstrument
{
    /// <summary>Tells of the next change and little more, from anywhere, with nobody's help.</summary>
    Barometer,
    /// <summary>A louvred box in the open, read each morning.</summary>
    Screen,
}

/// <summary>Makes a building one of the weather station's instruments: a barometer, or a screen somebody reads each morning. Any
/// mod's building may carry it; the forecast card and page appear once one exists in the game.</summary>
public class CompProperties_PhobosWeatherInstrument : CompProperties
{
    public WeatherInstrument instrument;
    /// <summary>How far round it a screen wants open ground, and how far off a hot thing spoils it, cells.</summary>
    public float openRadius = 3.9f, hotRadius = 5.9f;

    public CompProperties_PhobosWeatherInstrument() => compClass = typeof(CompPhobosWeatherInstrument);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (openRadius < 0f || openRadius > GenRadial.MaxRadialPatternRadius || hotRadius > GenRadial.MaxRadialPatternRadius) yield return "its openRadius or hotRadius is out of range";
    }
}

/// <summary>An instrument of a weather station (Framework 0.451.0; docs/development/weather-station.md, WX2 and WX3). The map's own station is all of them together
/// (<see cref="MapComponent_PhobosForecast"/>); this holds only where one stands.</summary>
public sealed class CompPhobosWeatherInstrument : ThingComp
{
    public CompProperties_PhobosWeatherInstrument Props => (CompProperties_PhobosWeatherInstrument)props;

    int sitedAt = -1;
    float quality;
    bool hotNear, roofed;

    /// <summary>How truly it reads where it stands, 0 to 1: always 1 for a barometer.</summary>
    public float Quality
    {
        get
        {
            Site();
            return quality;
        }
    }

    public bool HotNear
    {
        get
        {
            Site();
            return hotNear;
        }
    }

    /// <summary>Looked at again after an hour: what is built round it changes seldom.</summary>
    void Site()
    {
        int now = Find.TickManager.TicksGame;
        if (sitedAt >= 0 && now - sitedAt < ForecastRule.TicksPerHour) return;
        sitedAt = now;
        if (Props.instrument == WeatherInstrument.Barometer) quality = 1f;
        else (quality, hotNear, roofed) = SiteAt(parent.Position, parent.Map, Props, parent);
    }

    /// <summary>Fires, torches, stoves and machines push heat out by one part of the game, and heaters and coolers by another. A cooler's hot side warms the air too.</summary>
    static bool Warms(Building building) =>
        building.TryGetComp<CompHeatPusher>() is { Props.heatPerSecond: > 0f } || building.TryGetComp<CompTempControl>() is { Props.energyPerSecond: not 0f };

    /// <summary>How a screen would read at a place, for the one standing there and for one about to be placed.</summary>
    public static (float Quality, bool HotNear, bool Roofed) SiteAt(IntVec3 cell, Map? map, CompProperties_PhobosWeatherInstrument props, Thing? self)
    {
        if (map == null) return (0f, false, false);
        if (cell.Roofed(map)) return (0f, false, true);
        int all = GenRadial.NumCellsInRadius(props.openRadius), open = 0, seen = 0;
        for (int i = 1; i < all; i++)
        {
            IntVec3 near = cell + GenRadial.RadialPattern[i];
            if (!near.InBounds(map)) continue;
            seen++;
            if (!near.Roofed(map) && near.GetEdifice(map) is not { def.fillPercent: > 0.5f }) open++;
        }
        bool hot = false;
        int hotCells = GenRadial.NumCellsInRadius(props.hotRadius);
        for (int i = 1; i < hotCells && !hot; i++)
        {
            IntVec3 near = cell + GenRadial.RadialPattern[i];
            if (near.InBounds(map) && near.GetEdifice(map) is { } building && building != self && Warms(building)) hot = true;
        }
        return ((float)ForecastRule.Siting(seen == 0 ? 0 : open / (double)seen, hot), hot, false);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        sitedAt = -1;
        MapRegistry<CompPhobosWeatherInstrument>.Add(parent.Map, this);
        // On a loaded map the station looks once everything stands (MapComponent_PhobosForecast.FinalizeInit).
        if (!respawningAfterLoad) MapComponent_PhobosForecast.For(parent.Map)?.Look();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosWeatherInstrument>.Remove(map, this);
        if (Current.ProgramState == ProgramState.Playing) MapComponent_PhobosForecast.For(map)?.Look();
    }

    public override string? CompInspectStringExtra()
    {
        if (!parent.Spawned || parent.Faction != Faction.OfPlayer || MapComponent_PhobosForecast.For(parent.Map) is not { } station) return null;
        if (!WeatherPlace.HasWeather(parent.Map)) return "PhobosForecast_NoWeatherHere".Translate().Resolve();
        if (station.Forced) return "PhobosForecast_Forced".Translate().Resolve();
        if (station.Current is not { } forecast) return null;
        var lines = new StringBuilder();
        if (Props.instrument == WeatherInstrument.Barometer)
        {
            lines.Append("PhobosForecast_GlassLine".Translate(forecast.GlassWords().Named("READING"), forecast.ChangeWords().Named("CHANGE")).Resolve());
            return lines.ToString();
        }
        if (roofed) return "PhobosForecast_ScreenRoofed".Translate().Resolve();
        if (Quality <= 0f) return "PhobosForecast_ScreenShutIn".Translate().Resolve();
        lines.Append("PhobosForecast_ScreenPlace".Translate(Quality.ToStringPercent().Named("SHARE")).Resolve());
        if (hotNear) lines.AppendLine().Append("PhobosForecast_ScreenHot".Translate(((float)ForecastRule.HotNearError).ToStringTemperatureOffset("0").Named("DEGREES")).Resolve());
        lines.AppendLine().Append("PhobosForecast_Record".Translate(station.Readings.Named("READINGS"), ForecastRule.FullRecord.Named("FULL")).Resolve());
        if (station.ReadingDue) lines.AppendLine().Append("PhobosForecast_ReadingDue".Translate().Resolve());
        if (forecast.HasTemperature) lines.AppendLine().Append("PhobosForecast_TonightLine".Translate(forecast.TonightLow.ToStringTemperature("F0").Named("LOW")).Resolve());
        return lines.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || MapComponent_PhobosForecast.For(parent.Map) is not { } station) yield break;
        var open = new Command_Action
        {
            defaultLabel = "PhobosForecast_Open".Translate(),
            defaultDesc = "PhobosForecast_OpenDesc".Translate(),
            icon = ForecastPictures.Page,
            hotKey = KeyBindingDefOf.Misc1,
            action = () => Window_PhobosForecast.Toggle(parent.Map),
        };
        if (station.Current == null) open.Disable((station.Forced ? "PhobosForecast_Forced" : "PhobosForecast_NoWeatherHere").Translate());
        yield return open;
        if (!DebugSettings.ShowDevGizmos) yield break;
        // Dev mode, for testing: each changes the station or only tells, never the player's goods.
        yield return new Command_Action { defaultLabel = "DEV: What is coming", action = () => Log.Message("[D'thorga Framework] The weather held on " + parent.Map + ": " + station.Truth()) };
        yield return new Command_Action { defaultLabel = "DEV: Full record", action = station.FullRecord };
        yield return new Command_Action { defaultLabel = "DEV: Frost letter", action = station.EveningAgain };
        yield return new Command_Action { defaultLabel = "DEV: Next weather", action = parent.Map.weatherDecider.StartNextWeather };
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        if (Props.instrument == WeatherInstrument.Screen) GenDraw.DrawRadiusRing(parent.Position, Props.openRadius);
    }
}

/// <summary>Whether any loaded mod brings a weather instrument, for the settings window.</summary>
public static class WeatherInstruments
{
    static bool? exist;

    public static bool Exist => exist ??= DefDatabase<ThingDef>.AllDefsListForReading.Exists(def => def.HasComp(typeof(CompPhobosWeatherInstrument)));
}

/// <summary>Shows the ground a screen wants open while it is placed, and says how it would read there.</summary>
public class PlaceWorker_PhobosWeatherScreen : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        if (def.GetCompProperties<CompProperties_PhobosWeatherInstrument>() is { } props) GenDraw.DrawRadiusRing(center, props.openRadius);
    }

    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        if (loc.Roofed(map)) return "PhobosForecast_PlaceRoofed".Translate();
        return true;
    }

    public override void DrawMouseAttachments(BuildableDef def)
    {
        if (Find.CurrentMap is not { } map || def is not ThingDef thing || thing.GetCompProperties<CompProperties_PhobosWeatherInstrument>() is not { } props) return;
        IntVec3 cell = UI.MouseCell();
        if (!cell.InBounds(map)) return;
        (float quality, bool hot, _) = CompPhobosWeatherInstrument.SiteAt(cell, map, props, null);
        string text = "PhobosForecast_ScreenPlace".Translate(quality.ToStringPercent().Named("SHARE")).Resolve();
        if (hot) text += "\n" + "PhobosForecast_PlaceHot".Translate().Resolve();
        Widgets.MouseAttachedLabel(text);
    }
}

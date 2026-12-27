using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Forecasts;

/// <summary>A day's forecast, made the evening before, and what came of it.</summary>
public sealed class ForecastDay : IExposable
{
    /// <summary>The day, counted from the game's year 0.</summary>
    public int day;
    /// <summary>The chance of rain or snow it was given, 0 to 1, and the low it was given; a low of <see cref="NoLow"/> where no screen read it.</summary>
    public float chance, low = NoLow;
    public bool came;
    public float coldest = NoLow;
    public const float NoLow = -999f;

    public void ExposeData()
    {
        Scribe_Values.Look(ref day, "PhobosForecastDay");
        Scribe_Values.Look(ref chance, "PhobosForecastChance");
        Scribe_Values.Look(ref low, "PhobosForecastLow", NoLow);
        Scribe_Values.Look(ref came, "PhobosForecastCame");
        Scribe_Values.Look(ref coldest, "PhobosForecastColdest", NoLow);
    }
}

/// <summary>
/// A map's weather chosen a few days early, and what its station makes of it (Framework 0.451.0; docs/development/weather-station.md, WX1 to WX4 and WX9 to WX12).
/// The weather stays the game's: the same weathers by the same odds, chosen sooner. Where a fire, a forced weather or a new condition changes the odds, what was held is
/// dropped and the game chooses afresh, and the station says that nobody saw it coming.
/// <para>Cost: one remainder a tick for each map. With a barometer or a screen standing, once an hour: choosing on where a held weather was used up, and the forecast.
/// Without one nothing more is held, and once what was held has run out the game's own method runs as ever.</para>
/// </summary>
public sealed class MapComponent_PhobosForecast : MapComponent
{
    /// <summary>How far ahead weather is held, ticks: past the furthest any station sees.</summary>
    const int Ahead = 4 * ForecastRule.TicksPerDay;
    /// <summary>The days kept on the station's page (authored).</summary>
    public const int DaysKept = 30;
    /// <summary>The local hour at which the day to come is written down, the frost is warned of, and the day before is judged.</summary>
    const int EveningHour = 18;

    List<HeldSky> held = new();
    /// <summary>What the station sees of them, and the odds they were chosen by.</summary>
    readonly SkyView view = new();
    Dictionary<string, double> oddsThen = new();
    string nowId = "";
    int nowEnds, rainFromThen, readings, lastReadDay = -1, lastEvening = -1, surprisedAt = -1;
    List<ForecastDay> days = new();
    /// <summary>The day being judged, and the one written down for tomorrow.</summary>
    ForecastDay? due, coming;
    bool faulted;
    Forecast? forecast;

    public MapComponent_PhobosForecast(Map map) : base(map) { }

    static (Map? Map, MapComponent_PhobosForecast? Component) last;

    public static MapComponent_PhobosForecast? For(Map? map)
    {
        if (map == null) return null;
        if (last.Map != map) last = (map, map.GetComponent<MapComponent_PhobosForecast>());
        return last.Component;
    }

    public override void MapRemoved()
    {
        if (last.Map == map) last = default;
    }

    /// <summary>
    /// When the first weather held here with lightning in it begins, in game ticks, or null with none held (Framework 0.914.0). It is the game's own
    /// coming weather, whatever the station made of it, so an HF radio hears a storm that the forecast missed.
    /// </summary>
    public int? LightningBegins
    {
        get
        {
            for (int i = 0; i < held.Count; i++)
                if (Space.LaunchWeather.HasLightning(DefDatabase<WeatherDef>.GetNamedSilentFail(held[i].id))) return held[i].begins;
            return null;
        }
    }

    /// <summary>All the station sees of the weathers to come, right and wrong.</summary>
    public List<HeldSky> SeenAhead => view.All(held);
    /// <summary>Which way the hours given for the next change lean: anything that tells nothing.</summary>
    public double Lean => view.blind * 7 % 1;
    public IReadOnlyList<ForecastDay> Days => days;
    public int NowEnds => nowEnds;
    /// <summary>When the weather last did what nobody could have seen, or -1.</summary>
    public int SurprisedAt => surprisedAt;
    /// <summary>How many mornings' readings stand, up to <see cref="ForecastRule.FullRecord"/>.</summary>
    public int Readings => readings;

    public CompPhobosWeatherInstrument? Barometer => Best(WeatherInstrument.Barometer);
    public CompPhobosWeatherInstrument? Screen => Best(WeatherInstrument.Screen);

    static readonly List<Func<Map, bool>> carriedBarometers = new();

    /// <summary>
    /// Another kind of barometer a map may hold, asked as the station looks (Framework 0.495.0; FDP8 of docs/development/vehicle-fittings-depth.md,
    /// slice 28 of the 6 Dec 2026 round): a vehicle's weather mast, from D'thorga Framework's Vehicle Framework part. It answers whether one of
    /// the player's stands working on the map. Registered once at start-up; a source that throws is the station's fault like any other.
    /// </summary>
    public static void AddBarometerSource(Func<Map, bool> source) => carriedBarometers.Add(source);

    static readonly List<Func<Map, ForecastHelp?>> helpSources = new();
    readonly List<ForecastHelp> helps = new();

    /// <summary>
    /// Help from afar a map may have, asked as the station looks, once an hour (Framework 0.528.0; docs/development/radio-mail-answers.md, MA33): the weather chart by HF,
    /// a neighbour's readings, from D'thorga Radio Framework. Each answers with what it gives, or null; a map with help and no instruments has a forecast from the help
    /// alone. Registered once at start-up; a source should keep its answer for the day, as it is asked every hour. A source that throws is the station's fault like any other.
    /// </summary>
    public static void AddHelpSource(Func<Map, ForecastHelp?> source) => helpSources.Add(source);

    /// <summary>The help this map's forecast had at its last look.</summary>
    public IReadOnlyList<ForecastHelp> Helps => helps;

    /// <summary>Whether the colony has a barometer on this map: a built one, or one carried (<see cref="AddBarometerSource"/>).</summary>
    public bool HasBarometer
    {
        get
        {
            if (Barometer != null) return true;
            for (int i = 0; i < carriedBarometers.Count; i++)
                if (carriedBarometers[i](map)) return true;
            return false;
        }
    }

    CompPhobosWeatherInstrument? Best(WeatherInstrument what)
    {
        CompPhobosWeatherInstrument? best = null;
        foreach (CompPhobosWeatherInstrument one in MapRegistry<CompPhobosWeatherInstrument>.On(map))
            if (one.Props.instrument == what && one.parent.Faction == Faction.OfPlayer && (best == null || one.Quality > best.Quality)) best = one;
        return best;
    }

    /// <summary>The colony's own forecast here, or null with no instrument, where the sky has no weather, and while something unnatural holds it.</summary>
    public Forecast? Current => forecast;
    /// <summary>Whether something unnatural holds the weather as it is, so that nobody can say what comes.</summary>
    public bool Forced { get; private set; }

    // ---- The clock ----

    public override void MapComponentTick()
    {
        if (faulted || (Find.TickManager.TicksGame + map.uniqueID * 37) % ForecastRule.TicksPerHour != 0) return;
        Look();
    }

    public override void MapComponentOnGUI()
    {
        if (forecast != null && Find.CurrentMap == map) ForecastCard.OnGUI(map, forecast);
    }

    /// <summary>Looks at the weather again: every hour, and as an instrument is built, taken away or read.</summary>
    public void Look()
    {
        if (faulted) return;
        try { LookInner(); }
        catch (Exception error)
        {
            faulted = true;
            Drop();
            forecast = null;
            FrameworkMod.Logger.Error("could not work out the weather ahead on " + map + ", so nothing is foretold there until the game restarts, and the game chooses its weather by itself: " + error);
        }
    }

    void LookInner()
    {
        helps.Clear();
        if (WeatherPlace.HasWeather(map))
            for (int i = 0; i < helpSources.Count; i++)
                if (helpSources[i](map) is { } help) helps.Add(help);
        bool weather = WeatherPlace.HasWeather(map), station = weather && (HasBarometer || Screen != null || helps.Count > 0);
        Forced = weather && map.weatherDecider.ForcedWeather != null;
        if (Forced || !weather) Drop();
        if (!station) due = coming = null;
        if (!station || Forced)
        {
            forecast = null;
            // With the instruments gone, what was held still comes: taking them down and setting them up again changes no weather.
            if (held.Count > 0) Follow(Find.TickManager.TicksGame, WeatherPlace.Of(map));
            else nowId = "";
            MissedMornings();
            Judge();
            return;
        }
        int now = Find.TickManager.TicksGame;
        SkyPlace place = WeatherPlace.Of(map);
        MissedMornings();
        Follow(now, place);
        place.Extend(held, nowEnds, nowId, now + Ahead, () => Rand.Value);
        double[] skills = Forecast.SkillsOf(this);
        view.Look(held, now, nowId, nowEnds, now + Ahead, skills, place, () => Rand.Value);
        Judge();
        forecast = new Forecast(this, place, skills, now);
        Evening();
    }

    void Drop()
    {
        held.Clear();
        nowId = "";
        view.Lose(1);
        view.guessed.Clear();
    }

    /// <summary>What was held is worth nothing now: it is chosen afresh, and what the station saw with it.</summary>
    void ChooseAfresh(SkyPlace place)
    {
        held.Clear();
        view.Lose(Rand.Value);
        oddsThen = place.Odds();
        rainFromThen = WeatherPlace.RainFrom(map.weatherDecider);
    }

    // ---- Holding ----

    /// <summary>Keeps what is held true to what the game is doing: if the weather there is now is not the one it should be, somebody else changed it.</summary>
    void Follow(int now, SkyPlace place)
    {
        WeatherDef weather = map.weatherManager.curWeather;
        bool same = nowId == weather.defName, knew = nowId != "";
        nowId = weather.defName;
        int age = map.weatherManager.curWeatherAge;
        nowEnds = Math.Max(now, place.Ends(place.Sorts[nowId], now - age, CurrentLength(map.weatherDecider), age));
        if (!same)
        {
            ChooseAfresh(place);
            if (knew) Surprise(now);
            return;
        }
        // It may end at another hour than was thought, as a cold snap begins or ends: what is held moves with it. Once the place's odds have changed, by a drought begun or
        // a volcanic winter over, it is chosen afresh; and where other weathers can be in the temperature, from the first one that this touches.
        place.FollowOn(held, nowEnds);
        if (held.Count == 0) return;
        if (!SameOdds(place)) ChooseAfresh(place);
        else if (place.LetGo(held) is >= 0 and var first) view.Changed(first);
    }

    bool SameOdds(SkyPlace place) =>
        ForecastRule.Apart(oddsThen, place.Odds()) <= ForecastRule.GivesWay && (WeatherPlace.RainFrom(map.weatherDecider) is var rain && (rain == rainFromThen || rain <= Find.TickManager.TicksGame));

    void Surprise(int now)
    {
        if (forecast == null) return;
        surprisedAt = now;
        if (Seen.Wants("framework.forecast-gave-way")) Seen.Note("framework.forecast-gave-way", null, map.weatherManager.curWeather?.defName);
    }

    static readonly AccessTools.FieldRef<WeatherDecider, int> CurrentLength = AccessTools.FieldRefAccess<WeatherDecider, int>("curWeatherDuration");

    HeldSky? taken;

    /// <summary>The game is choosing its next weather: gives it the one held, unless something has made that wrong. What the game chose itself then stands.</summary>
    public WeatherDef? Next(WeatherDecider decider)
    {
        taken = null;
        if (held.Count == 0) return null;
        HeldSky next = held[0];
        // In order: a weather some event forces, a large fire (the game then makes rain fifteen times likelier), and a choice that would no longer be made from the same ones.
        if (decider.ForcedWeather != null || map.fireWatcher.LargeFireDangerPresent || map.weatherManager.curWeather?.defName != nowId
            || DefDatabase<WeatherDef>.GetNamedSilentFail(next.id) is not { } weather || !Stands(next))
        {
            held.Clear();
            return null;
        }
        taken = next;
        return weather;
    }

    bool Stands(HeldSky next)
    {
        SkyPlace place = WeatherPlace.Of(map);
        next.begins = Find.TickManager.TicksGame;
        return SameOdds(place) && place.SameChoice(next, map.mapTemperature.OutdoorTemp);
    }

    /// <summary>The next weather has begun, with a length of the game's own rolling: a held one gets the length it was held with.</summary>
    public void Begun(WeatherDecider decider)
    {
        if (nowId == "") return;
        WeatherDef weather = map.weatherManager.curWeather;
        if (taken != null && weather.defName == taken.id)
        {
            CurrentLength(decider) = taken.lasts;
            held.Remove(taken);
            nowId = taken.id;
            // A new sky, and the station looks at it anew: it may lose the thread sooner than before, or later.
            view.Lose(Rand.Value);
            if (Seen.Wants("framework.forecast-held")) Seen.Note("framework.forecast-held", null, weather.defName);
        }
        else
        {
            held.Clear();
            nowId = weather.defName;
            view.Lose(Rand.Value);
            Surprise(Find.TickManager.TicksGame);
        }
        taken = null;
        Look();
    }

    // ---- The nine o'clock reading ----

    int Today => GenLocalDate.DayOfYear(map) + GenLocalDate.Year(map) * GenDate.DaysPerYear;

    /// <summary>Whether this morning's reading is still to be made: from eight until noon, once a day.</summary>
    public bool ReadingDue
    {
        get
        {
            int hour = GenLocalDate.HourOfDay(map);
            return hour is >= ReadFrom and < ReadUntil && lastReadDay != Today && Screen is { Quality: > 0f } && WeatherPlace.HasWeather(map);
        }
    }

    public const int ReadFrom = 8, ReadUntil = 12;
    public bool ReadToday => lastReadDay == Today;

    public void Read(Pawn pawn)
    {
        MissedMornings();
        lastReadDay = Today;
        readings = Math.Min(ForecastRule.FullRecord, readings + 1);
        Look();
        if (Seen.Wants("framework.weather-read", pawn)) Seen.Note("framework.weather-read", pawn, "readings " + readings);
    }

    /// <summary>One reading of the record is lost for each whole day gone by without one.</summary>
    void MissedMornings()
    {
        if (lastReadDay < 0) return;
        int yesterday = Today - 1;
        while (lastReadDay < yesterday && readings > 0)
        {
            lastReadDay++;
            readings--;
        }
        if (readings == 0 && lastReadDay < yesterday) lastReadDay = yesterday;
    }

    // ---- Evenings: the day to come written down, and frost ----

    void Judge()
    {
        int today = Today;
        if (due != null && today > due.day) Close(due);
        if (due == null && coming != null && today >= coming.day) (due, coming) = (coming, null);
        // A day nobody watched is not judged.
        if (due != null && today > due.day) due = null;
        if (due != null && today == due.day)
        {
            due.came |= ForecastRule.Wet(WeatherPlace.Kind(map.weatherManager.curWeather));
            float temperature = map.mapTemperature.OutdoorTemp;
            due.coldest = due.coldest <= ForecastDay.NoLow ? temperature : Math.Min(due.coldest, temperature);
        }
    }

    void Close(ForecastDay day)
    {
        days.Add(day);
        if (days.Count > DaysKept) days.RemoveRange(0, days.Count - DaysKept);
        if (Seen.Wants("framework.forecast-judged")) Seen.Note("framework.forecast-judged", null, day.chance.ToStringPercent() + (day.came ? ", it came" : ", it did not"));
        due = null;
    }

    void Evening()
    {
        int today = Today;
        if (GenLocalDate.HourOfDay(map) < EveningHour || lastEvening == today || forecast == null) return;
        lastEvening = today;
        if (forecast.Days.Count > 1) coming = new ForecastDay { day = today + 1, chance = (float)forecast.Days[1].Wet, low = forecast.HasTemperature ? forecast.Days[1].Low : ForecastDay.NoLow };
        if (FrameworkMod.Settings.frostWarnings && forecast.HasTemperature) FrostWarning.Give(map, forecast);
        if (forecast.HasTemperature) FrostWarning.Foresee(map, forecast.TonightLow);
        MapComponent_PhobosFrostCalendar.For(map)?.Evening(forecast);
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref nowId, "PhobosForecastNow", "");
        Scribe_Values.Look(ref nowEnds, "PhobosForecastNowEnds");
        Scribe_Values.Look(ref readings, "PhobosForecastReadings");
        Scribe_Values.Look(ref lastReadDay, "PhobosForecastReadDay", -1);
        Scribe_Values.Look(ref lastEvening, "PhobosForecastEvening", -1);
        Scribe_Values.Look(ref surprisedAt, "PhobosForecastSurprised", -1);
        Scribe_Values.Look(ref rainFromThen, "PhobosForecastRainFrom");
        Scribe_Deep.Look(ref due, "PhobosForecastDue");
        Scribe_Deep.Look(ref coming, "PhobosForecastComing");
        Scribe_Collections.Look(ref days, "PhobosForecastDays", LookMode.Deep);
        Scribe_Values.Look(ref view.blind, "PhobosForecastBlind", 1);
        Scribe_Values.Look(ref view.shared, "PhobosForecastShared", -1);
        Scribe_Collections.Look(ref oddsThen, "PhobosForecastOdds", LookMode.Value, LookMode.Value);
        HeldSkyRecord.Look(ref held, "PhobosForecastHeld");
        HeldSkyRecord.Look(ref view.guessed, "PhobosForecastGuessed");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        days ??= new List<ForecastDay>();
        days.RemoveAll(day => day == null);
        nowId ??= "";
        oddsThen ??= new Dictionary<string, double>();
        // A mod that brought one of these weathers may be gone: then the game chooses afresh.
        if (held.Concat(view.guessed).Any(sky => DefDatabase<WeatherDef>.GetNamedSilentFail(sky.id) == null))
        {
            held.Clear();
            view.Lose(view.blind);
        }
    }

    public override void FinalizeInit() => LongEventHandler.ExecuteWhenFinished(Look);

    // ---- Dev mode ----

    public string Truth() => map.weatherManager.curWeather?.defName + " until " + Ago(nowEnds) + "\nHeld:\n" + Lines(held) + "\nSeen (" + view.shared + " of them right, blind at skill "
        + view.blind.ToString("0.00") + "):\n" + Lines(view.All(held));

    static string Lines(List<HeldSky> skies) => skies.Select(sky => sky.id + " at " + Ago(sky.begins)).ToLineList("- ");

    static string Ago(int tick) => ((tick - Find.TickManager.TicksGame) / (float)ForecastRule.TicksPerHour).ToString("0.0") + " h";

    public void FullRecord()
    {
        readings = ForecastRule.FullRecord;
        lastReadDay = Today;
        Look();
    }

    public void EveningAgain()
    {
        if (forecast != null) FrostWarning.Give(map, forecast, always: true);
    }
}

/// <summary>A held weather in a save.</summary>
public sealed class HeldSkyRecord : IExposable
{
    public HeldSky Sky = new();

    public HeldSkyRecord() { }
    public HeldSkyRecord(HeldSky sky) => Sky = sky;

    public static void Look(ref List<HeldSky> skies, string key)
    {
        List<HeldSkyRecord>? records = Scribe.mode == LoadSaveMode.Saving ? skies.ConvertAll(sky => new HeldSkyRecord(sky)) : null;
        Scribe_Collections.Look(ref records, key, LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.LoadingVars) skies = records?.Where(record => record is { Sky.id: not (null or "") }).Select(record => record.Sky).ToList() ?? new List<HeldSky>();
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref Sky.id, "weather", "");
        Scribe_Values.Look(ref Sky.begins, "begins");
        Scribe_Values.Look(ref Sky.lasts, "lasts");
        Scribe_Values.Look(ref Sky.ends, "ends");
        Scribe_Values.Look(ref Sky.degrees, "degrees");
        Scribe_Values.Look(ref Sky.chosenFor, "chosenFor");
    }
}

/// <summary>The game chooses its next weather as ever; the one held for this map then takes its place. A postfix, so that other mods' changes to the choice still run.</summary>
[HarmonyPatch(typeof(WeatherDecider), "ChooseNextWeather")]
static class WeatherDecider_ChooseNextWeather_Forecast
{
    static void Postfix(WeatherDecider __instance, Map ___map, ref WeatherDef __result)
    {
        if (MapComponent_PhobosForecast.For(___map) is { } forecast && forecast.Next(__instance) is { } weather) __result = weather;
    }
}

/// <summary>After the next weather has begun: the held one's length, and the forecast made again.</summary>
[HarmonyPatch(typeof(WeatherDecider), nameof(WeatherDecider.StartNextWeather))]
static class WeatherDecider_StartNextWeather_Forecast
{
    static void Postfix(WeatherDecider __instance, Map ___map) => MapComponent_PhobosForecast.For(___map)?.Begun(__instance);
}

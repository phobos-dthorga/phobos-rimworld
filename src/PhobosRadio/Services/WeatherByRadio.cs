using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Forecasts;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The weather chart, and neighbours' readings (Radio 0.306.0, Framework 0.528.0; docs/development/radio-mail-answers.md, MA33). Help for D'thorga Framework's forecast,
/// with or without the colony's own instruments:
/// <list type="bullet">
/// <item>**The weather chart by HF**: an industrial or more advanced town with HF sends one, which any home with an HF station can take down if it hears the town (the
/// link's way to us is readable). It needs nothing of the town but its signal.</item>
/// <item>**A neighbour's readings**: a friendly town with a radio, which knows the colony a little, sends its readings; the one most upwind, by the prevailing wind
/// (<see cref="PrevailingWindRule"/>), counts, and the further across the wind it lies the less it helps.</item>
/// <item>**A frost sent on**: when a home's forecast foretells a frost that would harm the usual crop, the colony's operator passes it to the towns downwind it knows. Once a
/// season each, a town it reaches may save its crop: a good year it remembers.</item>
/// </list>
/// <para>Cost: once a game day for each home, when its forecast first looks: a pass over the world's towns, and the HF link (<see cref="HfReach.LinkTo"/>) to the nearest
/// <see cref="ChartTowns"/> that send a chart, until one is heard; the forecast asks every hour and is given what was kept. Once an evening a frost is foretold: a pass over the
/// towns.</para>
/// </summary>
public static class WeatherByRadio
{
    /// <summary>How many of the nearest towns that send a chart are listened for, and how far a neighbour's readings or our frost warning go, in world tiles [A].</summary>
    public const int ChartTowns = 3, NeighbourTiles = 25;
    /// <summary>The least closeness by letters at which a town sends its readings or takes ours.</summary>
    public const int NeighbourFrom = 1;
    /// <summary>The crop a frost is judged by: the game's usual lowest growing temperature, °C.</summary>
    public const float UsualLowestGrowth = 0f;
    /// <summary>A frost warning's chance of saving a town's crop, straight downwind [A]; the goodwill it brings; how often a town is warned, in days [A].</summary>
    public const float FrostSaveOdds = 0.5f;
    public const int FrostGoodwill = 2, FrostAgainDays = 15;
    /// <summary>How far downwind a town must lie to be warned, 0 to 1: within 60° of straight downwind [A].</summary>
    public const double DownwindLeast = 0.5;

    const string FactFrostAt = "frostAt";

    sealed class Kept
    {
        public int Day;
        public ForecastHelp? Chart, Readings;
    }

    static readonly Dictionary<int, Kept> kept = new();
    static Game? keptGame;

    internal static ForecastHelp? Chart(Map map) => Of(map).Chart;

    internal static ForecastHelp? Readings(Map map) => Of(map).Readings;

    static Kept Of(Map map)
    {
        if (keptGame != Current.Game)
        {
            kept.Clear();
            keptGame = Current.Game;
        }
        int day = GenDate.DaysPassed;
        if (kept.TryGetValue(map.uniqueID, out Kept? held) && held.Day == day) return held;
        held = new Kept { Day = day };
        kept[map.uniqueID] = held;
        if (map.Parent == null || !map.IsPlayerHome) return held;
        List<RelayNode> ends = FactionDoctors.CallEnds(map);
        if (ends.Count == 0) return held;
        held.Chart = ChartFor(map, HfReach.HfEnds(ends));
        held.Readings = ReadingsFor(map);
        return held;
    }

    static IEnumerable<Settlement> Towns(Map map) => Find.WorldObjects.Settlements.Where(town => town is { Destroyed: false, Faction: { IsPlayer: false } } && WorldPlaces.SameLayer(map.Tile, town.Tile));

    static ForecastHelp? ChartFor(Map map, List<RelayNode> ours)
    {
        if (ours.Count == 0) return null;
        RadioRulesDef rules = RadioRulesDef.Current;
        int listened = 0;
        foreach (Settlement town in Towns(map).Where(static town => town.Faction.def.techLevel >= TechLevel.Industrial)
                     .OrderBy(town => Find.WorldGrid.ApproxDistanceInTiles(map.Tile, town.Tile)))
        {
            if (SettlementRadios.EndOf(town) is not { } end || !end.End.Bands.Any(static band => band.path == BandPath.Hf)) continue;
            LinkEvaluation? link = HfReach.LinkTo(ours, end, rules, null);
            if (link != null && link.Budget.Reverse.MarginDb >= 0)
            {
                if (Seen.Wants("radio.weather-chart", null, "chart")) Seen.Note("radio.weather-chart", null, map.Parent.LabelCap + " from " + town.LabelCap, "chart");
                return new ForecastHelp("PhobosRadioWeather_Chart".Translate(town.LabelCap.Named("TOWN"), link.Band.LabelCap.Named("BAND")).Resolve(), ForecastRule.Chart);
            }
            if (++listened == ChartTowns) break;
        }
        return null;
    }

    /// <summary>The friendly towns that know the colony a little and have a radio, near a home, with how far each lies along a direction from the prevailing wind.</summary>
    static IEnumerable<(Settlement Town, double Share)> Neighbours(Map map, bool downwind)
    {
        double windFrom = PrevailingWindRule.PrevailingFrom(Find.WorldGrid.LongLatOf(map.Tile).y);
        foreach (Settlement town in Towns(map))
        {
            if (town.Faction.HostileTo(Faction.OfPlayer) || !FactionDoctors.Talks(town.Faction) || TownPost.Stage(town) < NeighbourFrom) continue;
            if (Find.WorldGrid.ApproxDistanceInTiles(map.Tile, town.Tile) > NeighbourTiles || SettlementRadios.EndOf(town) == null) continue;
            double bearing = Find.WorldGrid.GetHeadingFromTo(map.Tile, town.Tile);
            double share = downwind ? PrevailingWindRule.Downwind(bearing, windFrom) : PrevailingWindRule.Upwind(bearing, windFrom);
            if (share > 0) yield return (town, share);
        }
    }

    static ForecastHelp? ReadingsFor(Map map)
    {
        if (Neighbours(map, downwind: false).OrderByDescending(static each => each.Share).FirstOrDefault() is not { Town: { } town } best) return null;
        if (Seen.Wants("radio.weather-chart", null, "readings")) Seen.Note("radio.weather-chart", null, map.Parent.LabelCap + " from " + town.LabelCap, "readings",
            new[] { new KeyValuePair<string, double>("share", best.Share) });
        return new ForecastHelp("PhobosRadioWeather_Readings".Translate(town.LabelCap.Named("TOWN")).Resolve(), ForecastRule.Scaled(ForecastRule.Neighbour, best.Share));
    }

    /// <summary>A home's forecast foretells tonight's low: a frost that would harm the usual crop goes on to the towns downwind it knows.</summary>
    internal static void FrostForeseen(Map map, float low)
    {
        if (ForecastRule.FrostShare(low, UsualLowestGrowth) <= 0 || !map.IsPlayerHome || FactionDoctors.CallEnds(map).Count == 0) return;
        long now = Find.TickManager.TicksAbs, again = (long)FrostAgainDays * GenDate.TicksPerDay;
        foreach ((Settlement town, double share) in Neighbours(map, downwind: true).ToList())
        {
            if (share < DownwindLeast || MailTies.Of(town) is not { } tie) continue;
            long at = MailFactsRule.Long(tie.data, FactFrostAt);
            if (at != 0 && now - at < again) continue;
            tie.data = MailFactsRule.SetLong(tie.data, FactFrostAt, now);
            bool saved = Rand.Chance(FrostSaveOdds * (float)share);
            if (Seen.Wants("radio.frost-sent-on", null, saved ? "saved" : "sent"))
                Seen.Note("radio.frost-sent-on", null, town.LabelCap + " at " + low.ToString("0") + " C", saved ? "saved" : "sent");
            if (!saved) continue;
            TownHappenings.Happen(town, WeatherDefOf.PhobosRadio_PastPlayFrostSaved);
            town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, FrostGoodwill, canSendMessage: false, canSendHostilityLetter: false);
            MailTies.Closer(town, null, PhobosMailTieStagesDef.Only.promisePoints);
            string text = "PhobosRadioWeather_FrostSaved".Translate(town.LabelCap.Named("TOWN"), map.Parent.LabelCap.Named("HOME"), FrostGoodwill.Named("GOODWILL")).Resolve();
            Messages.Message(text, town, MessageTypeDefOf.PositiveEvent);
            RadioLog.Add(RadioLogKind.Diplomacy, text);
        }
    }
}

/// <summary>Gives D'thorga Framework's forecast its help from the radio, and hears its frosts, at start-up (Radio 0.306.0, MA33).</summary>
[StaticConstructorOnStartup]
static class WeatherByRadioStartup
{
    static WeatherByRadioStartup()
    {
        MapComponent_PhobosForecast.AddHelpSource(WeatherByRadio.Chart);
        MapComponent_PhobosForecast.AddHelpSource(WeatherByRadio.Readings);
        FrostWarning.Foreseen += WeatherByRadio.FrostForeseen;
    }
}

[DefOf]
public static class WeatherDefOf
{
    public static PhobosTownEventDef PhobosRadio_PastPlayFrostSaved = null!;

    static WeatherDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WeatherDefOf));
}

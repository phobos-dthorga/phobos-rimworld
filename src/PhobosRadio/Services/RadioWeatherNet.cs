using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Weather on the net (Radio 0.129.0; docs/development/radio-everyday-and-radar.md, RR8): when a flashstorm, toxic fallout, volcanic winter or
/// another condition in the rules' list begins on a home map, whoever is listening puts it on the net, and colonists in touch who are outdoors
/// and free go in. Rides on the setting for calls ahead. RD28's weather radar itself is not built.
/// <para>Cost: once a game hour a home map, a look at the map's active conditions (a short list). What was there at the first look is taken as
/// known, so a load does not call an old condition again.</para>
/// </summary>
public static class RadioWeatherNet
{
    private static readonly Dictionary<Map, HashSet<GameCondition>> known = new();

    public static void Clear() => known.Clear();

    public static void Hourly()
    {
        var rules = RadioRulesDef.Current;
        if (!RadioMod.Settings.forewarnings || rules.weatherNetConditions == null) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map)) continue;
            List<GameCondition> active = map.gameConditionManager.ActiveConditions;
            bool first = !known.TryGetValue(map, out var seen);
            if (first) known[map] = seen = new HashSet<GameCondition>();
            seen!.RemoveWhere(condition => !active.Contains(condition));
            foreach (GameCondition condition in active)
            {
                if (!seen.Add(condition) || first || !rules.weatherNetConditions.Contains(condition.def)) continue;
                Call(map, condition, rules);
            }
        }
        if (known.Count > Find.Maps.Count + 2) known.RemoveAll(pair => !Find.Maps.Contains(pair.Key));
    }

    private static void Call(Map map, GameCondition condition, RadioRulesDef rules)
    {
        if (RadioNet.For(map).Stations.Count == 0 || RadioWatch.Reaches(map) is not { } caller) return;
        string text = "PhobosRadioWeather_Call".Translate(RadioOperators.Name(caller).Named("CALLER"), condition.LabelCap.Named("CONDITION")).Resolve();
        int went = RadioUrgent.GoIndoors(map, RadioNet.For(map), rules);
        if (went > 0) text += " " + "PhobosRadioWeather_WentIn".Translate(went.Named("COUNT")).Resolve();
        RadioLog.Add(RadioLogKind.Urgent, text);
        Messages.Message(text, new LookTargets(caller), MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.weather-net", caller)) Seen.Note("radio.weather-net", caller, condition.def.defName, null,
            new[] { new KeyValuePair<string, double>("went", went) });
    }
}

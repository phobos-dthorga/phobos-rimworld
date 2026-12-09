using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The morning band report (Radio 0.127.0; docs/development/radio-everyday-and-radar.md, RE8): at the rules' hour, whoever listens on a home
/// map with an HF station logs the day's HF outlook in plain words, each band open (how far, which way) or closed.
/// <para>Cost: once a game day a map, the HF forecast's band rose, which the forecast keeps an hour.</para>
/// </summary>
public static class RadioBandReport
{
    /// <summary>Once a game hour: at each home map's hour, the report.</summary>
    public static void Hourly()
    {
        int hour = RadioRulesDef.Current.bandReportHour;
        if (hour < 0) return;
        foreach (Map map in Find.Maps)
            if (WorldPlaces.PlayersPlace(map) && GenLocalDate.HourOfDay(map) == hour) Report(map);
    }

    /// <summary>The report on this map now: why not, or null when it was logged.</summary>
    public static string? Report(Map map)
    {
        IReadOnlyList<HfForecast.Rose> roses = HfForecast.Roses(map);
        if (roses.Count == 0) return "no HF station on this map, or no HF table";
        if (RadioWatch.Of(map, fresh: true).FirstListener is not { } listener) return "nobody is listening";
        var lines = new List<string>();
        int open = 0;
        foreach (HfForecast.Rose rose in roses)
        {
            int far = 0, at = 0;
            for (int i = 0; i < rose.FarthestKm.Count; i++)
            {
                if (rose.FarthestKm[i] <= far) continue;
                far = rose.FarthestKm[i];
                at = i;
            }
            if (far <= 0)
            {
                lines.Add("PhobosRadioReport_Closed".Translate(rose.Band.label.Named("BAND")).Resolve());
                continue;
            }
            open++;
            string way = RadarWarning.CompassOf(at * 360f / System.Math.Max(1, rose.FarthestKm.Count));
            lines.Add("PhobosRadioReport_Open".Translate(rose.Band.label.Named("BAND"), far.Named("KM"), way.Named("WAY")).Resolve());
        }
        string text = "PhobosRadioReport_Text".Translate(listener.LabelShort.Named("LISTENER"), string.Join("; ", lines).Named("BANDS")).Resolve();
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, new LookTargets(listener), MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.band-report", listener))
            Seen.Note("radio.band-report", listener, lines.Count + " bands", null, new[] { new KeyValuePair<string, double>("open", open) });
        return null;
    }
}

/// <summary>
/// Campfire radio (Radio 0.127.0; RE15): a caravan of the player's resting at night with a radio and two or more colonists gathers round it,
/// and each keeps a good memory for the night.
/// <para>Cost: once a game hour, a look at the player's caravans.</para>
/// </summary>
public static class RadioCampfire
{
    private static readonly Dictionary<Caravan, int> lastNight = new();

    public static void Clear() => lastNight.Clear();

    public static void Hourly()
    {
        int day = GenDate.DaysPassed;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || caravan.pather?.MovingNow == true || !WatchRoster.NightAt(caravan.Tile)) continue;
            if (lastNight.TryGetValue(caravan, out int last) && last == day) continue;
            if (CaravanRadios.BestHandheld(caravan) is null) continue;
            var people = caravan.PawnsListForReading.Where(p => p.IsFreeColonist && !p.Downed && p.Awake()).ToList();
            if (people.Count < 2) continue;
            lastNight[caravan] = day;
            foreach (Pawn pawn in people) pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(EverydayDefOf.PhobosRadio_CampfireRadio);
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioCampfire_Log".Translate(caravan.LabelCap.Named("CARAVAN"), people.Count.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.campfire", null)) Seen.Note("radio.campfire", null, caravan.LabelCap, null,
                new[] { new KeyValuePair<string, double>("people", people.Count) });
        }
        if (lastNight.Count > 32) lastNight.RemoveAll(pair => pair.Key.Destroyed);
    }
}

/// <summary>
/// Radio hogs (Radio 0.127.0; RE17): a colonist in touch who finds every channel taken while an abrasive colonist chats on the map thinks less
/// of the hog. An abrasive colonist's chats run longer.
/// <para>Cost: read when the talk pass meets a colonist with no channel and its chat roll passes; one walk over the few overs live.</para>
/// </summary>
public static class RadioHogs
{
    public static void NoChannel(Pawn pawn, Map map)
    {
        if (pawn.needs?.mood?.thoughts?.memories is not { } memories || TraitDefOf.Abrasive is not { } abrasive) return;
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
        {
            if (other == pawn || other.story?.traits?.HasTrait(abrasive) != true) continue;
            if (RadioAir.Of(other) is not { Kind: OverKind.Chat }) continue;
            memories.TryGainMemory(EverydayDefOf.PhobosRadio_HoggedChannel, other);
            RadioLog.Add(RadioLogKind.Talk, "PhobosRadioHog_Log".Translate(pawn.LabelShort.Named("WAITING"), other.LabelShort.Named("HOG")).Resolve());
            if (Seen.Wants("radio.radio-hog", pawn)) Seen.Note("radio.radio-hog", pawn, other.LabelShort);
            return;
        }
    }
}

[DefOf]
public static class EverydayDefOf
{
    public static ThoughtDef PhobosRadio_CampfireRadio = null!;
    public static ThoughtDef PhobosRadio_HoggedChannel = null!;
    public static ThoughtDef PhobosRadio_Elmered = null!;
    public static JobDef PhobosRadio_BringRadio = null!;

    static EverydayDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(EverydayDefOf));
}

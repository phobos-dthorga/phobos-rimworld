using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a strange signal is, which decides what it needs and what it names.</summary>
public enum RadioStrangeSignalKind
{
    /// <summary>A flat voice reading groups of figures on a channel nobody uses.</summary>
    Numbers,
    /// <summary>A voice on an HF band the night has closed (the forecast says it reaches nowhere); needs an HF station.</summary>
    DeadBand,
    /// <summary>One who died, a silent key, calls the listener by name; needs a silent key.</summary>
    TheDead,
    /// <summary>Radio 0.128.0 (RR11): a contact closing on the colony on the radar's scope that never arrives; needs a radar watching.</summary>
    GhostTrack,
}

/// <summary>
/// One kind of signal that should not be there (Radio 0.124.0; docs/development/radio-life-on-the-air.md, RN43): what it is, how often among
/// the others, the monolith level it needs, its words (with {LISTENER}, {NUMBERS}, {BAND}, {DEAD} and {CALLSIGN}) and the memory the
/// listener keeps. Creative content, in XML, for writers to add to.
/// </summary>
public class RadioStrangeSignalDef : Def
{
    public RadioStrangeSignalKind kind;
    public float weight = 1f;
    public int minLevel;
    [MustTranslate] public string text = "";
    public ThoughtDef? thought;
    /// <summary>Whether it comes as a letter rather than a message (the dead do).</summary>
    public bool letter;
}

/// <summary>
/// The signal that should not be there (Radio 0.124.0; RN43). With Anomaly active and its content on, once a night at the rules' hour on
/// each home map where someone is listening (at a desk or on a hand-held; nobody is woken), a chance for each step of the monolith's level,
/// plus one: a numbers station, a voice on a dead band, or a call from a silent key. The listener keeps a memory; the Log keeps the rest.
/// A setting, off by default (the record's choice).
/// <para>Cost (the record's, stated before building): one roll a night a home map, reading the listening look already kept; on a hit, the
/// forecast's band rose (kept an hour) and a walk over the silent keys.</para>
/// </summary>
public static class RadioStrangeSignals
{
    /// <summary>Whether the night can carry such a signal at all: the setting, and Anomaly with its content on.</summary>
    public static bool Possible => RadioMod.Settings.strangeSignals && AnomalyOn;

    private static bool AnomalyOn => ModsConfig.AnomalyActive && Find.Storyteller?.difficulty?.AnomalyPlaystyleDef is { enableAnomalyContent: true };

    private static int Level => Find.Anomaly?.Level ?? 0;

    /// <summary>Once a game hour: at each home map's hour from the rules, the roll.</summary>
    public static void Hourly()
    {
        if (!Possible) return;
        var rules = RadioRulesDef.Current;
        float chance = rules.strangeChancePerLevel * (Level + 1);
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || GenLocalDate.HourOfDay(map) != rules.strangeHour || RadioNet.For(map).Stations.Count == 0) continue;
            if (Rand.Chance(chance)) Hear(map);
        }
    }

    /// <summary>A strange signal on this map now, heard by whoever listens: why not, or null when it was heard.</summary>
    public static string? Hear(Map map)
    {
        if (!AnomalyOn) return "Anomaly is not active, or its content is off";
        if (RadioWatch.Of(map, fresh: true).FirstListener is not { } listener) return "nobody is listening";
        BandDef? dead = DeadBand(map);
        Pawn? key = SilentKeyFor(listener);
        bool radar = map.GetComponent<MapComponent_PhobosRadar>() is { } picture && picture.Watching().Count > 0;
        var kinds = DefDatabase<RadioStrangeSignalDef>.AllDefsListForReading.Where(def => def.minLevel <= Level
            && (def.kind != RadioStrangeSignalKind.DeadBand || dead != null) && (def.kind != RadioStrangeSignalKind.TheDead || key != null)
            && (def.kind != RadioStrangeSignalKind.GhostTrack || radar)).ToList();
        if (!kinds.TryRandomElementByWeight(def => def.weight, out RadioStrangeSignalDef signal)) return "no kind of signal fits";
        string side = RadarWarning.CompassOf(Rand.RangeInclusive(0, 15) * 22.5f);
        string text = signal.text.Formatted(listener.LabelShort.Named("LISTENER"), side.Named("SIDE"), Numbers().Named("NUMBERS"), (dead?.label ?? "").Named("BAND"),
            (key?.LabelShort ?? "").Named("DEAD"), (key == null ? "" : RadioOperators.CallsignOf(key) ?? key.LabelShort).Named("CALLSIGN")).Resolve();
        if (signal.thought != null) listener.needs?.mood?.thoughts?.memories?.TryGainMemory(signal.thought);
        RadioLog.Add(RadioLogKind.World, text);
        if (signal.letter) Find.LetterStack.ReceiveLetter(signal.LabelCap, text, LetterDefOf.NegativeEvent, new LookTargets(listener));
        else Messages.Message(text, new LookTargets(listener), MessageTypeDefOf.NeutralEvent, historical: false);
        string variant = signal.kind.ToString().ToLowerInvariant();
        if (Seen.Wants("radio.strange-signal", listener, variant)) Seen.Note("radio.strange-signal", listener, signal.defName, variant);
        return null;
    }

    /// <summary>An HF band of the map's stations that the night's forecast opens to no distance on any bearing, or null.</summary>
    private static BandDef? DeadBand(Map map)
    {
        var closed = HfForecast.Roses(map).Where(rose => rose.FarthestKm.All(km => km <= 0)).Select(rose => rose.Band).ToList();
        return closed.Count > 0 ? closed.RandomElement() : null;
    }

    /// <summary>The silent key the listener thought most of (any, for one who knew none), or null with no silent keys.</summary>
    private static Pawn? SilentKeyFor(Pawn listener)
    {
        Pawn? best = null;
        int bestOpinion = int.MinValue;
        foreach (Pawn key in RadioSilentKey.Keys)
        {
            if (key == listener || key.Dead is false) continue;
            int opinion = listener.relations?.OpinionOf(key) ?? 0;
            if (best != null && opinion <= bestOpinion) continue;
            best = key;
            bestOpinion = opinion;
        }
        return best;
    }

    /// <summary>Four groups of five figures, as a numbers station reads them.</summary>
    private static string Numbers()
    {
        var text = new StringBuilder();
        for (int group = 0; group < 4; group++)
        {
            if (group > 0) text.Append(' ');
            for (int i = 0; i < 5; i++) text.Append(Rand.RangeInclusive(0, 9));
        }
        return text.ToString();
    }
}

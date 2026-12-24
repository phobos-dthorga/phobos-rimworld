using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// How well everybody was heard, over fifteen days (Radio 0.215.0; docs/development/history-views.md, HV4; the owner, 5 Dec 2026: "rich in information as it stands *currently* but not with how it has
/// changed over time"): each faction a home talks with, each HF band its beacon monitor listens on, each of the colony's own on the road, and each microwave link. <b>Nothing is worked out for it</b>: it
/// writes down what the game's own looks find, whenever they do.
/// <para>Cost: a list append for each link an hour. A letter an hour in the save, 360 at most for each.</para>
/// </summary>
public static class SignalBook
{
    static Dictionary<string, SignalLine> lines = new();

    /// <summary>The hour now, since the year nought.</summary>
    public static int Hour => Find.TickManager.TicksAbs / GenDate.TicksPerHour;

    // ---- Whose ----

    public static string Town(Map home, Faction faction) => "T" + home.uniqueID + ":" + faction.loadID;
    public static string Band(Map home, BandDef band) => "B" + home.uniqueID + ":" + band.defName;
    public static string Road(HeardTrack track) => "R" + track.key;
    public static string Link(BackboneLink link) => "M" + End(link.a) + ":" + End(link.b);
    static string End(BackboneEnd end) => end.building is { } dish ? "d" + dish.thingIDNumber : "p" + (end.place?.ID ?? -1);

    public static SignalLine? Of(string key) => lines.TryGetValue(key, out SignalLine? line) ? line : null;

    // ---- What was heard ----

    internal static void Note(string key, double? marginDb)
    {
        // A line begins when something is heard: who was never heard has none.
        if (!lines.TryGetValue(key, out SignalLine? line))
        {
            if (marginDb == null) return;
            lines[key] = line = new SignalLine();
        }
        line.Add(Hour, marginDb);
    }

    internal static void Forget(string key) => lines.Remove(key);

    /// <summary>Once a game hour: how the microwave links stand, and once a day what is all over is let go of.</summary>
    internal static void Hourly()
    {
        if (Seen.On) NoteOff();
        foreach (BackboneLink link in Backbone.All)
            if (link.State != BackboneState.Aiming) Note(Link(link), link.Up ? link.Evaluation?.MarginDb : null);
        if (Hour % GenDate.HoursPerDay != 0) return;
        foreach (string over in lines.Where(static each => Hour - each.Value.Last >= SignalLine.Keep).Select(static each => each.Key).ToList()) lines.Remove(over);
    }

    // ---- For test row 1816 ----

    /// <summary>The hours in which no station of a home worked as the hour was looked at, by the home's number. Filled only while notes are taken, and not saved.</summary>
    static readonly Dictionary<int, HashSet<int>> off = new();

    static void NoteOff()
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || RadioNet.For(map).Stations.Count > 0) continue;
            if (!off.TryGetValue(map.uniqueID, out HashSet<int>? hours)) off[map.uniqueID] = hours = new HashSet<int>();
            hours.Add(Hour);
        }
    }

    /// <summary>What a home's line shows for the hours its stations were all without power, those left out for which what was heard last still stands: how many there are, how many of
    /// them are empty and how many say that nothing got through. Nothing for a line that is no home's.</summary>
    internal static (int Off, int Empty, int Failed) WithoutPower(string key, SignalLine line)
    {
        int end = key.IndexOf(':'), without = 0, empty = 0, failed = 0;
        if (key[0] is not ('T' or 'B') || end < 2 || !int.TryParse(key.Substring(1, end - 1), out int home) || !off.TryGetValue(home, out HashSet<int>? hours)) return (0, 0, 0);
        foreach (int hour in hours)
        {
            bool whole = hour > Hour - SignalLine.Keep && hours.Contains(hour + 1);
            for (int before = 1; whole && before <= SignalLine.Stands + 1; before++) whole = hours.Contains(hour - before);
            if (!whole) continue;
            without++;
            SignalHour at = line.At(hour);
            if (!at.Looked) empty++;
            else if (!at.Heard) failed++;
        }
        return (without, empty, failed);
    }

    // ---- Saved ----

    public static void Clear()
    {
        lines = new Dictionary<string, SignalLine>();
        off.Clear();
    }

    public static void ExposeData()
    {
        Dictionary<string, string>? texts = Scribe.mode == LoadSaveMode.Saving ? lines.ToDictionary(static each => each.Key, static each => each.Value.Write()) : null;
        Scribe_Collections.Look(ref texts, "PhobosRadioSignalBook", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        lines = new Dictionary<string, SignalLine>();
        if (texts == null) return;
        foreach ((string key, string text) in texts)
            if (SignalLine.Read(text) is { } line) lines[key] = line;
    }

    // ---- Testing ----

    /// <summary>For testing: fifteen days for every line there is, or for one of each kind at a home where there is none, with a band that opens by day and a town that came in better halfway.</summary>
    internal static int MakeUp(Map home)
    {
        int now = Hour;
        var keys = new HashSet<string>(lines.Keys);
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(home)) keys.Add(Town(home, link.Faction));
        foreach (BandDef band in RadioBeacons.Bands) keys.Add(Band(home, band));
        foreach (string key in keys)
        {
            var line = new SignalLine();
            bool band = key[0] == 'B';
            float middle = Rand.Range(9f, 15f);
            for (int hour = now - SignalLine.Keep + 1; hour <= now; hour++)
            {
                float off = UnityEngine.Mathf.Abs(GenDate.HourOfDay((long)hour * GenDate.TicksPerHour, Find.WorldGrid.LongLatOf(home.Tile).x) - middle);
                double db = band ? 14f - off * 3f + Rand.Range(-6f, 6f) : (hour < now - SignalLine.Keep / 2 ? 5f : 17f) + Rand.Range(-4f, 4f);
                line.Add(hour, db < 0.0 ? null : db);
            }
            lines[key] = line;
        }
        return keys.Count;
    }
}

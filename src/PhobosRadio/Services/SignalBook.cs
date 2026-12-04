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
        foreach (BackboneLink link in Backbone.All)
            if (link.State != BackboneState.Aiming) Note(Link(link), link.Up ? link.Evaluation?.MarginDb : null);
        if (Hour % GenDate.HoursPerDay != 0) return;
        foreach (string over in lines.Where(static each => Hour - each.Value.Last >= SignalLine.Keep).Select(static each => each.Key).ToList()) lines.Remove(over);
    }

    // ---- Saved ----

    public static void Clear() => lines = new Dictionary<string, SignalLine>();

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

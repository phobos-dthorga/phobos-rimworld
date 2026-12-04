using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Mail;

/// <summary>
/// One thing a place of the colony's has to say (Framework 0.442.0; docs/development/radio-mail.md, ML17 and ML19): "The soil test is done: the long field is sour." One line, in
/// the words of whoever lives there. Saved while it waits for that place's next report.
/// </summary>
public sealed class PhobosNews : IExposable
{
    /// <summary>The same for the same piece of news: said again before it has gone, it only counts up.</summary>
    public string key = "";
    public string words = "";
    /// <summary>Something is wrong, and somebody ought to know today; otherwise it goes with the next report there is.</summary>
    public bool trouble;
    /// <summary>How many times it has happened since the last report.</summary>
    public int count = 1;
    /// <summary>When it was first so, in ticks since the year nought.</summary>
    public long at;

    public PhobosNews() { }

    public PhobosNews(string key, string words, bool trouble = false)
    {
        this.key = key;
        this.words = words;
        this.trouble = trouble;
        at = Find.TickManager.TicksAbs;
    }

    /// <summary>It as it stands in a report: "The cold killed corn in our fields (212 in all)."</summary>
    public string Line => count <= 1 ? words : "PhobosReports_Times".Translate(words.Named("WORDS"), count.Named("COUNT")).Resolve();

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref words, "PhobosWords", "");
        Scribe_Values.Look(ref trouble, "PhobosTrouble");
        Scribe_Values.Look(ref count, "PhobosCount", 1);
        Scribe_Values.Look(ref at, "PhobosAt");
    }
}

/// <summary>Whoever takes the news of the colony's places to where it is read.</summary>
public interface INewsCarrier
{
    /// <summary>Whether a place writes reports at all: not one whose news is under the player's eyes anyway.</summary>
    bool Wants(WorldObject from);

    void Take(WorldObject from, PhobosNews news);
}

/// <summary>
/// The one door any mod hands its news through (Framework 0.442.0; docs/development/radio-mail.md, "Where it would go"). What has just happened is <see cref="Post">posted</see>;
/// what stays wrong until somebody sees to it is asked for when a report is written (<see cref="AddStanding"/>). Nothing here knows how a report travels. With no
/// <see cref="Carrier"/>, as without D'thorga Radio Framework, nothing is made and nothing is kept.
/// <para>Cost: a comparison a piece of news. The standing sources are asked once a day for each home that reports.</para>
/// </summary>
public static class PhobosReports
{
    static readonly List<(string Name, Func<Map, IEnumerable<PhobosNews>> Of)> standing = new();
    static readonly HashSet<string> failed = new();
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Mail");

    public static INewsCarrier? Carrier { get; set; }

    /// <summary>Whether news of a place would go anywhere: ask before building its words, where that costs anything.</summary>
    public static bool Wants(WorldObject? from) => from != null && Carrier != null && Carrier.Wants(from);

    /// <summary>Something has happened at a place. Words ready to read, in one line; <paramref name="key"/> is the same for the same news.</summary>
    public static void Post(WorldObject? from, string key, string words, bool trouble = false)
    {
        if (from == null || !Wants(from)) return;
        Carrier!.Take(from, new PhobosNews(key, words, trouble));
        if (Seen.Wants("framework.news-posted", null)) Seen.Note("framework.news-posted", null, from.LabelCap + ": " + words);
    }

    /// <summary>Adds a source of what is wrong at a home now and stays so: a works with its feed run out, a field that lacks lime. <paramref name="name"/> is for the log.</summary>
    public static void AddStanding(string name, Func<Map, IEnumerable<PhobosNews>> of) => standing.Add((name, of));

    /// <summary>What is wrong at a home now, from every source. One that fails is left out, and says so once.</summary>
    public static List<PhobosNews> Standing(Map home)
    {
        var found = new List<PhobosNews>();
        foreach ((string name, Func<Map, IEnumerable<PhobosNews>> of) in standing)
        {
            try
            {
                found.AddRange(of(home));
            }
            catch (Exception e)
            {
                if (failed.Add(name)) Logger.Error("The news of " + name + " could not be read: " + e);
            }
        }
        return found;
    }

}

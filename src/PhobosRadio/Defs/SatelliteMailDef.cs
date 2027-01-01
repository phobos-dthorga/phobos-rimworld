using System;
using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Radio;

/// <summary>
/// One kind of thing sent to a town by satellite and answered (Radio 0.144.0; docs/development/radio-data-links.md, DL13), or sent to another of the colony's
/// homes by satellite or microwave (Radio 0.153.0, <see cref="betweenHomes"/>): how big it is each way, how
/// long the town takes over its answer, what it does to goodwill, and how often a faction will bother. What happens when it is sent and when the answer
/// comes is its <see cref="workerClass"/>. A modder adds a kind in XML, with a worker of their own where the shipped ones do not fit.
/// </summary>
public class SatelliteMailDef : Def
{
    /// <summary>What sending and answering do.</summary>
    public Type workerClass = typeof(SatelliteMailWorker);
    /// <summary>It goes to the colony's other homes (Radio 0.153.0), and not to towns.</summary>
    public bool betweenHomes;
    /// <summary>It is done once it is there: no answer comes back.</summary>
    public bool oneWay;
    /// <summary>The thing sent leaves its home, and comes back if it is not sent after all. Otherwise a copy goes.</summary>
    public bool sendingTakesIt;
    /// <summary>What printing it at the other home takes: any one of these. With none, it needs no printing.</summary>
    public List<ThingDefCountClass> printCosts = new();
    /// <summary>What goes there, in kilobytes (1,000 bytes).</summary>
    public float requestKilobytes = 2f;
    /// <summary>What comes back, in kilobytes.</summary>
    public float replyKilobytes = 2f;
    /// <summary>How long the town takes over its answer, in game hours.</summary>
    public FloatRange answerHours = new(4f, 16f);
    /// <summary>Goodwill gained when the answer is home.</summary>
    public int goodwillGain;
    /// <summary>Goodwill asked for when it is sent; refused where that would take the faction below the rules' floor for favours by radio.</summary>
    public int goodwillCost;
    /// <summary>The fewest days between two of this kind to one faction.</summary>
    public float everyDays = 1f;
    /// <summary>It is asked for (Radio 0.191.0; docs/development/radio-mail.md, ML22): what goes is only the asking, and it stands in the list of what can be asked for instead of among what can be written.</summary>
    public bool asked;
    /// <summary>How often it may be ordered, in days, for one that can be ordered for good; none for one asked for each time.</summary>
    public List<int> repeatDays = new();
    /// <summary>How soon it may be sent again counts for each town by itself, and not for its whole faction.</summary>
    public bool perTown;
    /// <summary>It is not among the few pieces a home may have under way (Radio 0.222.0), and takes no place from them: for a kind whose worker keeps a limit of its own.</summary>
    public bool uncounted;
    /// <summary>Whether its answer brings the town and the colony a little closer (MA14). Off for a kind sent after every change, so it cannot be farmed (Radio 0.347.0: bank statements and transfers).</summary>
    public bool bringsCloser = true;
    /// <summary>It is sent from a window of its own (Radio 0.160.0: a round of joint research), so it is not among the kinds to choose from.</summary>
    public bool fromItsOwnWindow;
    /// <summary>Where it stands in the window's list, the lowest first.</summary>
    public int order;
    /// <summary>Its picture: a texture's path, or the picture of a thing.</summary>
    public string? iconPath;
    public ThingDef? iconThing;
    /// <summary>What a town may write back, in its own words ({TOWN}, {HOME} and {FACTION} may be used).</summary>
    [MustTranslate] public List<string> replies = new();
    /// <summary>The same, only where the answer came by satellite (Radio 0.175.0): lines that speak of one.</summary>
    [MustTranslate] public List<string> repliesBySatellite = new();
    /// <summary>What a home of the colony's writes itself to another, with what it sends (Radio 0.184.0): read there. {TOWN} is whoever writes, {HOME} whoever reads.</summary>
    [MustTranslate] public List<string> writes = new();
    /// <summary>The books it may print, for a kind that brings one.</summary>
    public List<ThingDef> books = new();
    /// <summary>The quests one of which a lead is, where the game has none of its own that traders pass on (Radio 0.191.0).</summary>
    public List<QuestScriptDef> leads = new();

    /// <summary>
    /// The smaller and the larger copy it may be sent as, beside the normal one (Radio 0.635.0; docs/development/mail-and-data/files-and-sizes.md, DF6). Only what changes something is
    /// listed: a kind with none is always sent as it is.
    /// </summary>
    public List<MailQualityLevel> qualities = new();

    /// <summary>What a quality means for this kind; null for normal, and for one it does not have.</summary>
    public MailQualityLevel? LevelOf(MailQuality quality)
    {
        foreach (MailQualityLevel level in qualities)
            if (level.quality == quality) return level;
        return null;
    }

    [Unsaved] SatelliteMailWorker? worker;
    [Unsaved] Texture2D? icon;

    public SatelliteMailWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(SatelliteMailWorker), this, static (w, d) => w.Def = d);

    /// <summary>Its picture; the satellite passes' picture when its own is missing.</summary>
    public Texture2D Icon => icon ??= (iconPath.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(iconPath, reportFailure: false))
        ?? iconThing?.uiIcon ?? UI.SatelliteTextures.Passes;

    public double RequestBits => requestKilobytes * 8000.0;
    public double ReplyBits => replyKilobytes * 8000.0;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (requestKilobytes <= 0f || !oneWay && replyKilobytes <= 0f) yield return "satellite mail needs a size each way";
        foreach (MailQualityLevel level in qualities)
            if (level.quality == MailQuality.Normal || level.size <= 0f || level.does.NullOrEmpty() || qualities.Exists(other => other != level && other.quality == level.quality))
                yield return "a quality is Small or Full, once each, with a size above 0 and what it does; normal is the kind itself";
        if (betweenHomes && (goodwillCost != 0 || goodwillGain != 0)) yield return "mail between homes has no goodwill";
        if (asked && (betweenHomes || oneWay)) yield return "only a town is asked, and it answers";
        if (repeatDays.Count > 0 && (!asked || goodwillCost > 0 || repeatDays.Exists(days => days < everyDays))) yield return "only what is asked for, costs no goodwill and may be sent that often can be ordered for good";
        if (DefWorkers.Problem<SatelliteMailWorker>(workerClass) is { } workerProblem) yield return workerProblem;
    }
}

/// <summary>How good a copy is sent (Radio 0.635.0, DF6). Saved by name: never rename one.</summary>
public enum MailQuality { Normal, Small, Full }

/// <summary>What sending a kind of mail small, or full, comes to beside sending it as usual.</summary>
public sealed class MailQualityLevel
{
    public MailQuality quality;
    /// <summary>How many times the usual size it is, and how many times as good: what "good" is, is the kind's worker's to say.</summary>
    public float size = 1f, worth = 1f;
    /// <summary>What is different about it, as the player reads it.</summary>
    [MustTranslate] public string does = "";
}

[DefOf]
public static class SatelliteMailDefOf
{
    /// <summary>Why a faction's goodwill changed: mail by satellite.</summary>
    public static HistoryEventDef PhobosRadio_MailBySatellite = null!;

    static SatelliteMailDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SatelliteMailDefOf));
}

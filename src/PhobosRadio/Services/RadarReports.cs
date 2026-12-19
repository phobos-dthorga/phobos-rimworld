using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A radar report by mail (Radio 0.308.0; docs/development/radio-mail-answers.md, MA23): the last <see cref="ReportDays"/> of a home's radar tracks (<see cref="RadarTracks"/>), sent to a
/// town or to another home of the colony. It is read **as it stood when it was sent**, from the tracks the home keeps (15 days), so it is as old as the post was slow. A town near
/// the home learns of raiders and flights over it, and is glad of word of the hostile ones; another home has the picture as a letter.
/// <para>Cost: nothing until one is sent; then, when it arrives, one pass over the home's kept tracks (a few hundred at most).</para>
/// </summary>
public static class RadarReports
{
    /// <summary>How far back a report goes, the most tracks it lists by name, how near a town must be to care, in world tiles, and the most goodwill one brings [A].</summary>
    public const int ReportDays = 3, MostListed = 6, NearTiles = 10, MostGoodwill = 4;

    /// <summary>The home's tracks in the days before a moment, as the game counts ticks, newest last.</summary>
    static List<RadarTrack> Within(Map home, int at) =>
        RadarTracks.Of(home)?.Tracks.Where(track => track.first <= at && track.last >= at - ReportDays * GenDate.TicksPerDay).ToList() ?? new List<RadarTrack>();

    static int GameTick(long ticksAbs) => (int)(ticksAbs - Find.TickManager.gameStartAbsTick);

    /// <summary>Why a home has nothing to report, or null.</summary>
    public static string? Refusal(Map home) =>
        Within(home, Find.TickManager.TicksGame).Count == 0 ? "PhobosRadioRadarReport_Nothing".Translate(home.Parent.LabelCap.Named("HOME"), ReportDays.Named("DAYS")).Resolve() : null;

    /// <summary>The report as it stood at a moment: what was seen by kind, how many were hostile, and the newest hostile or unknown ones by name.</summary>
    public static string Words(Map home, long sentAt, out int hostile)
    {
        int at = GameTick(sentAt);
        List<RadarTrack> tracks = Within(home, at);
        hostile = tracks.Count(static track => track.identity == RadarIdentity.Hostile);
        var lines = new List<string> { "PhobosRadioRadarReport_Opening".Translate(home.Parent.LabelCap.Named("HOME"), ReportDays.Named("DAYS"), tracks.Count.Named("COUNT")).Resolve() };
        foreach (IGrouping<RadarContactKind, RadarTrack> kind in tracks.GroupBy(static track => track.kind).OrderByDescending(static kind => kind.Count()))
            lines.Add("PhobosRadioRadarReport_Kind".Translate(("PhobosRadarMark_Kind" + kind.Key).Translate().Named("KIND"), kind.Count().Named("COUNT"),
                kind.Count(static track => track.identity == RadarIdentity.Hostile).Named("HOSTILE")).Resolve());
        List<RadarTrack> named = tracks.Where(static track => track.identity is RadarIdentity.Hostile or RadarIdentity.Unknown).OrderByDescending(static track => track.last).Take(MostListed).ToList();
        if (named.Count > 0) lines.Add("");
        foreach (RadarTrack track in named)
            lines.Add("PhobosRadioRadarReport_Track".Translate((track.label.Length > 0 ? track.label : ("PhobosRadarMark_Kind" + track.kind).Translate().Resolve()).Named("WHAT"),
                ("PhobosRadar_Identity" + track.identity).Translate().Named("IDENTITY"), (at - System.Math.Min(track.last, at)).ToStringTicksToPeriod().Named("AGO"),
                ((int)System.Math.Min(track.nearestKm, 99999f)).Named("KM")).Resolve());
        return string.Join("\n", lines);
    }

    /// <summary>The town has read it: a town near the home is glad of word of hostile tracks, and every town knows the colony a little better.</summary>
    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string reply)
    {
        Words(home, item.sentAt, out int hostile);
        bool near = WorldPlaces.TilesApart(home.Tile, town.Tile) <= NearTiles;
        int goodwill = near ? System.Math.Min(hostile, MostGoodwill) : 0;
        string words = reply + "\n\n" + (goodwill > 0
            ? "PhobosRadioRadarReport_TownGlad".Translate(hostile.Named("HOSTILE")).Resolve()
            : "PhobosRadioRadarReport_TownThanks".Translate().Resolve());
        PhobosMessage letter = RadioMail.Brought(item, RadioMailDefOf.PhobosRadio_Letter, town, home.Parent, item.ReplyBits,
            "PhobosRadioRadarReport_TownSubject".Translate(town.LabelCap.Named("TOWN")).Resolve(), words);
        PhobosMail.Deliver(letter);
        if (goodwill > 0 && town.Faction is { } faction && !faction.HostileTo(Faction.OfPlayer))
        {
            faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false);
            PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, goodwill, faction.Name, town));
        }
        TownPost.Exchanged(town, letter);
        if (Seen.Wants("radio.radar-report", null, "town")) Seen.Note("radio.radar-report", null, town.LabelCap + ": " + hostile + " hostile", "town");
    }

    /// <summary>It has reached another home: the picture comes as a letter, as it stood when it was sent.</summary>
    internal static void Reached(SatelliteMailItem item, Map there)
    {
        if (item.HomeMap is not { } home) return;
        string words = Words(home, item.sentAt, out _);
        var letter = new PhobosMessage(RadarReportDefOf.PhobosRadio_RadarReport, MailGrade.Routine,
            "PhobosRadioRadarReport_Subject".Translate(home.Parent.LabelCap.Named("HOME")).Resolve(), words) { signed = home.Parent.LabelCap }.From(home.Parent).To(there.Parent);
        letter.marks = item.marks.ToList();
        PhobosMail.Deliver(letter);
        if (Seen.Wants("radio.radar-report", null, "home")) Seen.Note("radio.radar-report", null, home.Parent.LabelCap + " to " + there.Parent.LabelCap, "home");
    }
}

/// <summary>A radar report to a town.</summary>
public class SatelliteMailRadarReport : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => RadarReports.Refusal(home);
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => RadarReports.Answered(item, home, town, Reply(home, town));
}

/// <summary>A radar report to another home.</summary>
public class SatelliteMailRadarReportHome : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => RadarReports.Refusal(home);
    public override void Reached(SatelliteMailItem item, Map there) => RadarReports.Reached(item, there);
}

[DefOf]
public static class RadarReportDefOf
{
    public static PhobosMailKindDef PhobosRadio_RadarReport = null!;

    static RadarReportDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadarReportDefOf));
}

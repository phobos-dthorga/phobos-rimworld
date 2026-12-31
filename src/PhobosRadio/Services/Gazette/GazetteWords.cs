using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What an issue of the colony's paper says (GZ5): its masthead, the date line and a line for each story, written from the issue's facts in the language of
/// the day, never saved as words. The window, the Ledger and a printed copy all read from here.
/// </summary>
public static class GazetteWords
{
    /// <summary>A day of the game as the paper dates it: the game's own date at the colony's first home.</summary>
    public static string Date(int day)
    {
        long ticks = Find.TickManager.gameStartAbsTick + (long)day * GenDate.TicksPerDay;
        Map? home = Find.Maps.FirstOrDefault(static m => m.IsPlayerHome);
        Vector2 at = home != null ? Find.WorldGrid.LongLatOf(home.Tile) : Vector2.zero;
        return GenDate.DateFullStringAt(ticks, at);
    }

    /// <summary>"Issue 12, the 3rd to the 7th of Aprimay, 5502. Edited by Ana."</summary>
    public static string DateLine(GazetteIssue issue) => "PhobosGazette_DateLine".Translate(issue.number.Named("NUMBER"), Date(issue.fromDay).Named("FROM"),
        Date(System.Math.Max(issue.fromDay, issue.toDay - 1)).Named("TO"), issue.editor.Named("EDITOR")).Resolve();

    /// <summary>A copy's title: the paper's name and the issue's number.</summary>
    public static string Title(string paper, int number) => "PhobosGazette_CopyTitle".Translate(paper.Named("PAPER"), number.Named("NUMBER")).Resolve();

    public static string Section(GazetteSection section) => section switch
    {
        GazetteSection.Region => "PhobosGazette_SectionRegion".Translate().Resolve(),
        GazetteSection.Sky => "PhobosGazette_SectionSky".Translate().Resolve(),
        _ => "PhobosGazette_SectionColony".Translate().Resolve(),
    };

    /// <summary>A place as the paper may name it: by name if the colony heard from it, else "a town to the north" (AL5).</summary>
    static string Place(GazetteStory story)
    {
        if (story.Heard && story.Subject.Length > 0) return story.Subject;
        string way = int.TryParse(story.Detail, out int dir) && dir >= 0 && dir < 8 ? ((Direction8Way)dir).LabelShort() : "";
        return way.Length > 0 ? "PhobosGazette_TownToThe".Translate(way.Named("WAY")).Resolve() : "PhobosGazette_TownFar".Translate().Resolve();
    }

    /// <summary>A notice off a town's board as the page prints it: the town, how old it was when the issue came out, and its words.</summary>
    public static string Notice(GazetteIssue issue, GazetteNotice notice) => "PhobosGazette_Notice".Translate(notice.Town.Named("TOWN"),
        TownBoards.AgeText(issue.toDay - notice.Day, notice.UpTo).Named("AGE"), notice.Words.Named("WORDS")).Resolve();

    static string Silver(double silver) => ((float)Mathf.RoundToInt((float)System.Math.Abs(silver))).ToStringMoney();

    /// <summary>One story as a line of the page.</summary>
    public static string Line(GazetteStory s)
    {
        NamedArgument who = s.Subject.Named("WHO"), what = s.Detail.Named("WHAT"), place = Place(s).Named("PLACE");
        return (s.Kind switch
        {
            GazetteKind.Death => "PhobosGazette_Death".Translate(who),
            GazetteKind.Birth => "PhobosGazette_Birth".Translate(who, what),
            GazetteKind.Arrival => "PhobosGazette_Arrival".Translate(who),
            GazetteKind.Wedding => "PhobosGazette_Wedding".Translate(who, what),
            GazetteKind.Departure => "PhobosGazette_Departure".Translate(who),
            GazetteKind.Raid => "PhobosGazette_Raid".Translate(who),
            GazetteKind.ThreatKilled => "PhobosGazette_ThreatKilled".Translate(who, what),
            GazetteKind.TownFallen => "PhobosGazette_TownFallen".Translate(place),
            GazetteKind.PeopleLost => "PhobosGazette_PeopleLost".Translate(place, s.Lives.Named("COUNT")),
            GazetteKind.TownHit => "PhobosGazette_TownHit".Translate(place),
            GazetteKind.Nuclear => "PhobosGazette_Nuclear".Translate(place),
            GazetteKind.NewOwner => "PhobosGazette_NewOwner".Translate(place),
            GazetteKind.Robbed => "PhobosGazette_Robbed".Translate(place, Silver(s.Silver).Named("SILVER")),
            GazetteKind.PoorHarvest => "PhobosGazette_PoorHarvest".Translate(place, ((float)System.Math.Abs(s.Figure)).ToStringPercent().Named("SHARE")),
            GazetteKind.GoodHarvest => "PhobosGazette_GoodHarvest".Translate(place, ((float)s.Figure).ToStringPercent().Named("SHARE")),
            GazetteKind.Frost => "PhobosGazette_Frost".Translate(place, ((float)s.Figure).ToStringPercent().Named("SHARE")),
            GazetteKind.Stormbound => "PhobosGazette_Stormbound".Translate(place),
            GazetteKind.PartyArrived => "PhobosGazette_PartyArrived".Translate(place),
            GazetteKind.Trade => "PhobosGazette_Trade".Translate(place, Silver(s.Silver).Named("SILVER")),
            GazetteKind.Sky => "PhobosGazette_Sky".Translate(who),
            GazetteKind.HallOpened or GazetteKind.HallGrew or GazetteKind.HallClosed or GazetteKind.HallShort or GazetteKind.WorkTalk or GazetteKind.BoatHeld or GazetteKind.PortCall
                or GazetteKind.Mayday or GazetteKind.BoatSold or GazetteKind.PitFire or GazetteKind.DeadUsed => new TaggedString(s.Detail),
            GazetteKind.HallsMore => "PhobosGazette_HallsMore".Translate(((int)s.Figure).Named("COUNT")),
            GazetteKind.War => s.Key switch
            {
                WarStage.Prelude => "PhobosGazette_WarPrelude".Translate(who, what),
                WarStage.Began => "PhobosGazette_WarBegan".Translate(who, what),
                WarStage.Peace => "PhobosGazette_WarPeace".Translate(who, what),
                WarStage.Ceasefire => "PhobosGazette_WarCeasefire".Translate(who, what),
                WarStage.Tension => "PhobosGazette_WarTension".Translate(who, what),
                WarStage.Declared => "PhobosGazette_WarDeclared".Translate(who, what),
                WarStage.Besieged => "PhobosGazette_WarBesieged".Translate(who, what),
                WarStage.Settled => "PhobosGazette_WarSettled".Translate(who, what),
                WarStage.Treaty => "PhobosGazette_Treaty".Translate(who, what),
                WarStage.TreatyBroken => "PhobosGazette_TreatyBroken".Translate(who, what),
                WarStage.LandGrew => (s.Detail.NullOrEmpty() ? "PhobosGazette_LandGrewPlain" : "PhobosGazette_LandGrew").Translate(who, what),
                WarStage.LandShrank => (s.Detail.NullOrEmpty() ? "PhobosGazette_LandShrankPlain" : "PhobosGazette_LandShrank").Translate(who, what),
                _ => "PhobosGazette_WarCooled".Translate(who, what),
            },
            _ => "PhobosGazette_Deed".Translate(who, what),
        }).Resolve();
    }

    static void AddBoard(GazetteIssue issue, List<string> lines)
    {
        if (issue.board.Count == 0) return;
        lines.Add("");
        lines.Add("PhobosGazette_BoardSection".Translate().Resolve());
        lines.AddRange(issue.board.Select(each => "  " + Notice(issue, each)));
    }

    /// <summary>The whole issue as lines of text, for a printed copy's words: the front page first, then each section's stories.</summary>
    public static List<string> Lines(GazetteIssue issue)
    {
        var lines = new List<string>();
        if (issue.Front is not { } front)
        {
            lines.Add("PhobosGazette_QuietWeek".Translate().Resolve());
            AddBoard(issue, lines);
            return lines;
        }
        lines.Add("PhobosGazette_FrontPage".Translate(Line(front).Named("STORY")).Resolve());
        foreach (GazetteSection section in new[] { GazetteSection.Colony, GazetteSection.Region, GazetteSection.Sky })
        {
            List<GazetteStory> stories = issue.stories.Skip(1).Where(s => s.Section == section).ToList();
            if (stories.Count == 0) continue;
            lines.Add("");
            lines.Add(Section(section));
            lines.AddRange(stories.Select(static s => "  " + Line(s)));
        }
        AddBoard(issue, lines);
        return lines;
    }
}

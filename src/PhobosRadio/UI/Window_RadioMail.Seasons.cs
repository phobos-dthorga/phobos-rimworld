using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Playing the seasons back (Radio 0.278.0; docs/development/radio-mail-answers.md, MA62): a slider under the Ties tab's head, a season a step from the first letter kept to now.
/// Dragged back, the map and the ring show the ties as they stood then: a tie appears with its first letter, widens as its letters pass and goes faint once none has passed for
/// as long as a tie takes to fade. Play steps through the seasons by itself. At its right end, Now, everything is as the tab shows it today. How close a tie was is an
/// approximation (<see cref="TieReplayRule"/>): the share of its letters passed by then, not its points then, which nothing keeps.
/// <para>Cost: the letters' times are gathered in one pass over the kept letters when the ties are read and the slider is not at Now; a step works each tie out with a binary
/// search. Nothing runs at Now.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    const float SeasonsHigh = 24f;
    /// <summary>How long Play shows each season, in seconds.</summary>
    const float SeasonEvery = 0.7f;

    List<long> seasonSteps = new();
    int seasonsVersion = -1;
    int seasonStep = -1;
    bool seasonsPlaying;
    float seasonNext;
    List<List<long>>? seasonTimes;
    List<TieLine>? seasonTimesOf;
    readonly List<TieReplay> seasonThen = new();

    /// <summary>Whether the slider is back from Now.</summary>
    bool SeasonPast => seasonStep >= 0 && seasonStep < seasonSteps.Count - 1;

    /// <summary>How a tie stood at the season chosen; null at Now.</summary>
    TieReplay? ThenOf(TieLine line)
    {
        if (!SeasonPast) return null;
        ReadSeasonThen();
        int at = ties.IndexOf(line);
        return at >= 0 && at < seasonThen.Count ? seasonThen[at] : null;
    }

    /// <summary>The seasons to stop at: from the first letter kept to now. Read with the ties.</summary>
    void ReadSeasons()
    {
        long now = Find.TickManager.TicksAbs;
        long first = now;
        foreach (PhobosMessage message in PhobosMail.Messages) first = System.Math.Min(first, message.arrivedAt);
        foreach (MailSent record in PhobosMail.Sent) first = System.Math.Min(first, record.sentAt);
        seasonsVersion = PhobosMail.Version;
        bool wasNow = !SeasonPast;
        seasonSteps = TieReplayRule.Steps(first, now, GenDate.TicksPerQuadrum);
        seasonStep = wasNow ? seasonSteps.Count - 1 : Mathf.Clamp(seasonStep, 0, seasonSteps.Count - 1);
    }

    /// <summary>Each tie at the season chosen, worked out again when the ties are read or the season changes.</summary>
    void ReadSeasonThen()
    {
        if (seasonTimesOf != ties || seasonTimes == null)
        {
            seasonTimesOf = ties;
            seasonTimes = MailTieList.Times(ties);
            seasonThen.Clear();
        }
        if (seasonThen.Count == ties.Count) return;
        long at = seasonSteps[seasonStep], fade = (long)(MailTieRule.DaysToFade * GenDate.TicksPerDay);
        seasonThen.Clear();
        foreach (List<long> times in seasonTimes) seasonThen.Add(TieReplayRule.At(times, at, fade));
    }

    void SeasonTo(int step)
    {
        if (step == seasonStep) return;
        seasonStep = step;
        seasonThen.Clear();
        ringOf = null;
        readTick = -99999;
        if (SeasonPast && Seen.Wants("radio.mail-ties", null, "seasons"))
            Seen.Note("radio.mail-ties", null, SeasonLabel(seasonSteps[step]) + ": " + ties.Count(line => ThenOf(line) is { Shown: true }) + " of " + ties.Count + " ties", "seasons");
    }

    string SeasonLabel(long at)
    {
        float longitude = MailPaper.LongitudeOf(home.Tile);
        return "PhobosRadioTies_Season".Translate(GenDate.Quadrum(at, longitude).Label().Named("SEASON"), GenDate.Year(at, longitude).Named("YEAR")).Resolve();
    }

    /// <summary>The slider, with Play and the season shown, in <paramref name="row"/>.</summary>
    void Seasons(Rect row)
    {
        if (seasonSteps.Count == 0 || seasonsVersion != PhobosMail.Version) ReadSeasons();
        int last = seasonSteps.Count - 1;
        if (last < 1)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(row, "PhobosRadioTies_SeasonsNone".Translate());
            return;
        }
        var play = new Rect(row.x, row.y, 70f, row.height);
        if (Widgets.ButtonText(play, (seasonsPlaying ? "PhobosRadioTies_SeasonsPause" : "PhobosRadioTies_SeasonsPlay").Translate()))
        {
            if (!seasonsPlaying && seasonStep >= last) SeasonTo(0);
            seasonsPlaying = !seasonsPlaying;
            seasonNext = Time.realtimeSinceStartup + SeasonEvery;
        }
        TooltipHandler.TipRegion(play, "PhobosRadioTies_SeasonsTip".Translate(((int)MailTieRule.DaysToFade).Named("DAYS")));
        if (seasonsPlaying && Event.current.type == EventType.Repaint && Time.realtimeSinceStartup >= seasonNext)
        {
            seasonNext = Time.realtimeSinceStartup + SeasonEvery;
            if (seasonStep < last) SeasonTo(seasonStep + 1);
            else seasonsPlaying = false;
        }
        var slide = new Rect(play.xMax + 10f, row.y + 4f, row.width - play.width - 150f, row.height - 6f);
        int picked = Mathf.RoundToInt(Widgets.HorizontalSlider(slide, seasonStep, 0f, last, middleAlignment: true, roundTo: 1f));
        if (picked != seasonStep)
        {
            seasonsPlaying = false;
            SeasonTo(picked);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, SeasonPast ? Color.white : Soft))
            Widgets.Label(new Rect(slide.xMax + 10f, row.y, 130f, row.height), SeasonPast ? SeasonLabel(seasonSteps[seasonStep]) : "PhobosRadioTies_SeasonNow".Translate().Resolve());
    }
}

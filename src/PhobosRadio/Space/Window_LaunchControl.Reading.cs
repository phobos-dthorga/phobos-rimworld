using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Reading launch control (slice lc-s10 of docs/development/launch-control.md, Part H, Radio 0.547.0): what makes the screen say what it shows. One
/// sentence at its top (LC81); a small heading on each of its three bands (LC59); the timeline's fixed lanes over the scrolling ones, with its key
/// (LC68); each step's answer under its name (LC62), Back and Next at each step's foot (LC64) and the keys that work there (LC75); the plan in one
/// sentence before Plan it (LC63) and "Planned. It is above." after (LC61); where the launch's time came from (LC67); a key in each flat map's foot
/// (LC69); and the "?" on the title that opens the guide's page (LC72). Presentation only: nothing here changes the game.
/// <para>Cost: the words here are built again every 250 ticks and where what they describe changes (<see cref="Stamp"/>), never each frame.</para>
/// </summary>
public sealed partial class Window_LaunchControl
{
    const float HeadingHeight = 18f, KeysHeight = 16f;
    /// <summary>How many satellites' lanes show before they scroll, on a tall panel and on a short one (authored; LC74: the flat map keeps its room).</summary>
    const int PassesShown = 4, PassesShownShort = 2;
    /// <summary>Under this height the panel counts as short (authored).</summary>
    const float ShortPanel = 800f;

    readonly KitScroll fixedScroll = new();
    readonly KitStep[] steps = new KitStep[StepCount];
    readonly List<KitKeyEntry> flatKey = new(), strikeKey = new(), boatKey = new();
    int wordsStamp = -1;
    string sentence = "", bandOrbit = "", bandChosen = "", passesHead = "", keysWords = "";

    const int StepCount = 4;

    /// <summary>The guide's page for this screen is named by its covers line "window LaunchControl" (LC72; IG16 in docs/development/in-game-guide.md).</summary>
    protected override string? GuideName => "LaunchControl";

    /// <summary>What the cached words depend on: the time in looks of 250 ticks, the trial, the strike, the place, the span, the mode and what is chosen.</summary>
    int Stamp()
    {
        var hash = new System.HashCode();
        hash.Add(Find.TickManager.TicksGame / LaunchTimeline.ReadEvery);
        hash.Add(Trial?.Version ?? -1);
        hash.Add(Strike?.Version ?? -1);
        hash.Add(ChosenPlace);
        hash.Add(days);
        hash.Add(draft.HoldHours);
        hash.Add(draft.Kind);
        hash.Add(draft.Other?.Version ?? -1);
        hash.Add(draft.Step);
        hash.Add((int)RadioMod.Settings.displayMode);
        hash.Add(timeline.Missions.Count);
        hash.Add(chosen);
        hash.Add(timeline.Passes.Count);
        hash.Add(needs.Count);
        hash.Add(LaunchControlFilter.Current?.Version ?? -1);
        hash.Add(KitViews.Chosen(ViewStrip, Views));
        return hash.ToHashCode();
    }

    /// <summary>Builds the screen's words again where what they say has changed.</summary>
    void ReadWords()
    {
        int stamp = Stamp();
        if (stamp == wordsStamp) return;
        wordsStamp = stamp;
        long now = Find.TickManager.TicksAbs;

        // LC81: the answer first. How many launches and when the next goes; then the chosen place's cover.
        if (timeline.Missions.Count == 0) sentence = "PhobosLaunchCtl_SentenceNone".Translate().Resolve();
        else
        {
            PhobosMission next = timeline.Missions[0];
            NamedArgument count = timeline.Missions.Count.Named("COUNT");
            sentence = next.heldSince >= 0 ? "PhobosLaunchCtl_SentenceWaiting".Translate(count).Resolve()
                : "PhobosLaunchCtl_SentenceNext".Translate(count, Mathf.Max(0f, (next.tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")).Resolve();
        }
        if (ChosenPlace.Valid && timeline.Covered >= 0f)
            sentence += " " + (timeline.Covered <= 0.0005f ? "PhobosLaunchCtl_SentenceNoCover".Translate(draft.PlaceLabel.Named("PLACE"))
                : "PhobosLaunchCtl_SentenceCover".Translate(draft.PlaceLabel.Named("PLACE"), (timeline.Covered * 24f).ToString("0.#").Named("HOURS"))).Resolve();

        // LC59: each band's heading.
        bandOrbit = "PhobosLaunchCtl_BandOrbit".Translate((days * GenDate.TicksPerDay).ToStringTicksToPeriod(allowYears: false).Named("SPAN")).Resolve();
        bandChosen = chosen == null ? "PhobosLaunchCtl_BandChosenNone".Translate().Resolve()
            : "PhobosLaunchCtl_BandChosen".Translate((timeline.Missions.IndexOf(chosen) + 1).Named("NUMBER"), timeline.Missions.Count.Named("COUNT")).Resolve();
        // LC68 and LC80: what heads the satellites' lanes, or the one next thing to do where there are none.
        passesHead = !ChosenPlace.Valid ? "PhobosLaunchCtl_PassesNoPlace".Translate().Resolve()
            : timeline.Passes.Count == 0 ? "PhobosLaunchCtl_PassesNone".Translate().Resolve()
            : "PhobosLaunchCtl_PassesOver".Translate(draft.PlaceLabel.Named("PLACE")).Resolve();

        ReadSteps();
        keysWords = KeysWords();
        ReadKeys();
    }

    // ===== The steps' answers (LC62) =====

    void ReadSteps()
    {
        string[] labels = StepLabels;
        string? what = null, where = null, when = null, whatFor;
        if (ForStrike)
        {
            whatFor = "PhobosLaunchCtl_ForStrike".Translate().Resolve();
            if (Strike is { } strike)
            {
                what = "PhobosLaunchCtl_AnswerWhat".Translate(strike.Load.LabelCap.Named("KIND"), strike.FromName.Named("PLACE")).Resolve();
                if (strike.Target.Valid) where = strike.TargetName;
                if (strike.Aimed) when = WhenAnswer(strike.HoursAway, Mathf.Max(draft.HoldHours, PhobosMissionKindDefOf.PhobosMission_Strike.Worker.LeastHoldHours));
            }
        }
        else if (Other is { } other)
        {
            // Another kind of mission says its own answers (LC84).
            (whatFor, what, where) = (other.WhatForAnswer, other.WhatAnswer, other.WhereAnswer);
            if (other.WhyNot == null) when = WhenAnswer(other.HoursAway, Mathf.Max(draft.HoldHours, other.Kind.Worker.LeastHoldHours));
        }
        else
        {
            whatFor = !ChosenPlace.Valid ? null : needs.FirstOrDefault(line => line.Tile == ChosenPlace) is { } line ? KindLabel(line) : draft.PlaceLabel;
            if (Trial is { } trial)
            {
                what = "PhobosLaunchCtl_AnswerWhat".Translate(trial.Kind.LabelCap.Named("KIND"), SiloLines.From(trial).Named("PLACE")).Resolve();
                where = AimWords(trial);
                when = WhenAnswer(trial.HoursAway, draft.HoldHours);
            }
        }
        steps[0] = new KitStep(labels[0], whatFor);
        steps[1] = new KitStep(labels[1], what);
        steps[2] = new KitStep(labels[2], where);
        steps[3] = new KitStep(labels[3], when);
    }

    static string WhenAnswer(float hoursAway, int hold)
    {
        NamedArgument wait = LaunchTerms.Hold(hold).UncapitalizeFirst().Named("HOLD");
        return (hoursAway < 0.05f ? "PhobosLaunchCtl_AnswerWhenNow".Translate(wait)
            : "PhobosLaunchCtl_AnswerWhen".Translate(hoursAway.ToString("0.#").Named("HOURS"), wait)).Resolve();
    }

    /// <summary>Where a satellite is aimed, in words: its heading, or its slot.</summary>
    static string AimWords(TrialSatellite trial) => trial.Geostationary ? Slot(trial.SlotDegrees)
        : "PhobosSatPlan_TrialHeading".Translate(trial.HeadingDegrees.ToString("0").Named("DEGREES")).Resolve();

    /// <summary>The satellite being planned in one sentence, as a planned launch's line is built (LC63).</summary>
    static string TrialSentence(TrialSatellite trial) => LaunchTerms.PlanLine(trial.Kind.LabelCap.Named("KIND"), SiloLines.From(trial).Named("PLACE"),
        AimWords(trial).UncapitalizeFirst().Named("WHERE"), trial.HoursAway.ToString("0.#").Named("HOURS"));

    /// <summary>The strike being planned in one sentence, as a planned strike's line is built.</summary>
    static string StrikeSentence(StrikeTrial strike) => "PhobosLaunchCtl_StrikeLine".Translate(
        "PhobosLaunchCtl_StrikeGoes".Translate(strike.Load.LabelCap.Named("KIND"), strike.TargetName.Named("TARGET")).Resolve().Named("STRIKE"),
        strike.FromName.Named("PLACE"), strike.HoursAway.ToString("0.#").Named("HOURS")).Resolve();

    // ===== Bands and the top sentence =====

    /// <summary>The one sentence at the top, on as many lines as it needs. Returns its height.</summary>
    float DrawSentence(Rect rect)
    {
        float high = Text.CalcHeight(sentence, rect.width);
        Widgets.Label(new Rect(rect.x, rect.y, rect.width, high), sentence);
        if (Seen.Wants("radio.launch-control-reading", null, "sentence")) Seen.Note("radio.launch-control-reading", null, sentence, "sentence");
        return high;
    }

    /// <summary>A band's small heading, with a faint line over it. Returns its height.</summary>
    static float Heading(Rect rect, string text)
    {
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 1f), new Color(1f, 1f, 1f, 0.12f));
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(new Rect(rect.x, rect.y + 1f, rect.width, rect.height - 1f), text);
        return rect.height;
    }

    /// <summary>The timeline (LC68): the launches' lane and the place's cover stay in view, with the line of times and "now"; under a heading, a lane for
    /// each satellite, which scroll; then the key of the colours drawn. Returns the y below.</summary>
    float DrawLanes(Rect rect, int span, bool shortPanel)
    {
        // The scrolled lanes lose the scroll bar's width, so the fixed ones give it up too and the strips line up.
        float bar = laneScroll.Scrolls ? GenUI.ScrollBarWidth : 0f;
        var top = new Rect(rect.x, rect.y, rect.width - bar, KitTimeLanes.HeightOf(timeline.Fixed.Count));
        KitTimeLanes.Draw(top, timeline.Fixed, timeline.FromTick, span, fixedScroll);
        ClickOnMissions(new Rect(top.x + KitTimeLanes.LabelWidth, top.y + KitTimeLanes.HeadHeight, top.width - KitTimeLanes.LabelWidth, KitTimeLanes.LaneHeight), span);
        float y = top.yMax;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet)) Widgets.Label(new Rect(rect.x, y, rect.width, HeadingHeight), passesHead);
        y += HeadingHeight;
        if (timeline.Passes.Count > 0)
        {
            int shown = Mathf.Min(timeline.Passes.Count, shortPanel || filterOpen ? PassesShownShort : PassesShown);
            var lanes = new Rect(rect.x, y, rect.width, shown * KitTimeLanes.LaneHeight);
            KitTimeLanes.Draw(lanes, timeline.Passes, timeline.FromTick, span, laneScroll, times: false);
            ClickOnLanes(lanes);
            y = lanes.yMax + 2f;
        }
        return y + KitKey.Draw(new Rect(rect.x, y, rect.width, KitKey.LineHeight), timeline.Key);
    }

    // ===== The foot of a step: Back and Next (LC64), and the keys that work there (LC75) =====

    /// <summary>Draws Back, Next and the keys' line at the foot of <paramref name="content"/>; returns what is left above them for the step.</summary>
    Rect DrawFoot(Rect content)
    {
        var keys = new Rect(content.x, content.yMax - KeysHeight, content.width, KeysHeight);
        var foot = new Rect(content.x, keys.y - KitSteps.FootHeight - 2f, content.width, KitSteps.FootHeight);
        int to = KitSteps.BackNext(foot, draft.Step, StepCount, WhyNotNext());
        if (to >= 0) draft.Step = to;
        KeysLine(keys, keysWords);
        return new Rect(content.x, content.y, content.width, foot.y - 4f - content.y);
    }

    /// <summary>The quiet line that says which keys work here; the whole of it in its tip where it is cut.</summary>
    static void KeysLine(Rect rect, string words)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
        {
            string shown = words.Truncate(rect.width);
            Widgets.Label(rect, shown);
            if (shown != words) TooltipHandler.TipRegion(rect, words);
        }
    }

    /// <summary>Why the next step cannot be worked yet, or null.</summary>
    string? WhyNotNext()
    {
        if (ForStrike) return draft.Step == 2 && Strike is { Aimed: false } strike ? strike.Refusal ?? "PhobosLaunchCtl_StrikePickFirst".Translate().Resolve() : null;
        if (Other is { } other) return draft.Step == 0 || draft.Step == 1 && other.WhatAnswer != null ? null : other.WhyNot;
        if (draft.Step == 0 && !ChosenPlace.Valid) return "PhobosLaunchCtl_ChoosePlaceFirst".Translate().Resolve();
        return draft.Step >= 1 && Trial == null ? "PhobosLaunchCtl_ChooseWhatFirst".Translate().Resolve() : null;
    }

    string KeysWords()
    {
        if (ForStrike) return (draft.Step == 2 ? "PhobosLaunchCtl_KeysStrikeWhere".Translate() : draft.Step == 3 ? "PhobosLaunchCtl_KeysStrikeWhen".Translate() : "PhobosLaunchCtl_KeysSteps".Translate()).Resolve();
        if (Other != null) return (draft.Step == 2 ? "PhobosLaunchCtl_KeysStrikeWhere".Translate() : draft.Step == 3 ? "PhobosLaunchCtl_KeysStrikeWhen".Translate() : "PhobosLaunchCtl_KeysSteps".Translate()).Resolve();
        if (draft.Step == 2) return (Trial is { Geostationary: true } ? "PhobosLaunchCtl_KeysWhereSlot".Translate(LaunchTerms.Slot.Named("POSITION")) : "PhobosLaunchCtl_KeysWhere".Translate()).Resolve();
        return (draft.Step == 3 ? "PhobosLaunchCtl_KeysWhen".Translate() : "PhobosLaunchCtl_KeysSteps".Translate()).Resolve();
    }

    /// <summary>"Planned. It is above." at the head of the steps, until what was planned is changed again (LC61). Returns its height.</summary>
    float DrawPlanned(Rect rect)
    {
        object? now = ForStrike ? Strike : Other ?? (object?)Trial;
        int version = ForStrike ? Strike?.Version ?? -1 : Other?.Version ?? Trial?.Version ?? -1;
        if (now == null || now != draft.PlannedOf || version != draft.PlannedVersion) return 0f;
        using (new TextBlock(KitColours.Good)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, LineHeight), "PhobosLaunchCtl_Planned".Translate());
        return LineHeight + 2f;
    }

    void NotePlanned(object of, int version)
    {
        (draft.PlannedOf, draft.PlannedVersion) = (of, version);
        if (Seen.Wants("radio.launch-control-reading", null, "planned")) Seen.Note("radio.launch-control-reading", null, "planned, shown above", "planned");
    }

    // ===== The launch's time, and where it came from (LC67) =====

    /// <summary>Moves the launch's time by the player's hand: from then on it is theirs, and the best time is only offered.</summary>
    void MoveTime(TrialSatellite trial, int hours)
    {
        SetTime(trial, () => trial.Shift(hours));
        draft.TimeMoved = true;
    }

    /// <summary>Sets the launch to a time found: the best one (it is then the launch's own again), or another, which is the player's choice.</summary>
    void TakeTime(TrialSatellite trial, long tick, bool best)
    {
        SetTime(trial, () => trial.SetLaunch(tick));
        draft.TimeMoved = !best;
    }

    /// <summary>Changes the time alone: a search that was good before is still good after.</summary>
    void SetTime(TrialSatellite trial, System.Action set)
    {
        bool good = draft.Search is { Stale: false } || trial.Version == draft.TimeOnlyVersion;
        set();
        if (good) draft.TimeOnlyVersion = trial.Version;
    }

    /// <summary>The best time found for the chosen place, or null while none is known.</summary>
    LaunchWindow? BestFound => draft.Search is { Working: false, Found.Count: > 0 } done && draft.SearchedFor == ChosenPlace ? done.Found[0] : null;

    /// <summary>Under the launch's time: that it is the best time for the place, or what the best time is, with a button that takes it back. Returns its height.</summary>
    float DrawTimeOrigin(Rect rect, TrialSatellite trial)
    {
        if (BestFound is not { } best) return 0f;
        float hours = Mathf.Max(0f, (best.Tick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);
        string words = draft.TimeMoved ? LaunchTerms.BestIs(hours.ToString("0.#").Named("HOURS")) : LaunchTerms.IsBest(draft.PlaceLabel.Named("PLACE"));
        float wide = draft.TimeMoved ? rect.width - 134f : rect.width, high;
        using (new TextBlock(KitColours.Quiet))
        {
            high = Text.CalcHeight(words, wide);
            Widgets.Label(new Rect(rect.x, rect.y + 2f, wide, high), words);
        }
        if (draft.TimeMoved)
        {
            if (Widgets.ButtonText(new Rect(rect.xMax - 130f, rect.y, 130f, KitViews.Height), "PhobosSatPlan_UseWindow".Translate())) TakeTime(trial, best.Tick, best: true);
            if (Seen.Wants("radio.launch-control-reading", null, "moved")) Seen.Note("radio.launch-control-reading", null, words, "moved");
        }
        return Mathf.Max(high, draft.TimeMoved ? KitViews.Height : 0f) + 4f;
    }

    // ===== What a launch gives the chosen place at the time set, and why where it gives nothing (LC66, LC79) =====

    float DrawGives(Rect rect, TrialSatellite trial)
    {
        if (needs.FirstOrDefault(line => line.Tile == ChosenPlace) is not { } line) return 0f;
        bool voice = line.WantsVoice && line.VoiceTrial >= 0f, data = line.WantsData && line.DataTrial >= 0f;
        float y = rect.y;
        string says;
        if (line.TrialNever) says = "";
        else
        {
            string gives = (voice ? "PhobosSatPlan_TrialAddsVoice".Translate(((line.VoiceTrial - line.Voice) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "")
                + (voice && data ? ", " : "") + (data ? "PhobosSatPlan_TrialAddsData".Translate(((line.DataTrial - line.Data) * 24f).ToString("0.#").Named("HOURS")).Resolve() : "");
            if (gives.Length == 0) return 0f;
            NamedArgument what = gives.Named("GIVES"), place = draft.PlaceLabel.Named("PLACE");
            says = (trial.HoursAway < 0.05f ? "PhobosLaunchCtl_AtTimeSetNow".Translate(what, place)
                : "PhobosLaunchCtl_AtTimeSet".Translate(trial.HoursAway.ToString("0.#").Named("HOURS"), what, place)).Resolve();
        }
        // It gives the place nothing: say which of the two reasons it is.
        bool nothing = line.TrialNever || (!voice || line.VoiceTrial - line.Voice < 0.002f) && (!data || line.DataTrial - line.Data < 0.002f);
        string? why = !nothing ? null
            : line.TrialNever ? line.SharedHome.Length > 0 ? "PhobosLaunchCtl_WhyNeverShared".Translate(draft.PlaceLabel.Named("PLACE"), line.SharedHome.Named("HOME")).Resolve()
                : "PhobosLaunchCtl_WhyNever".Translate(draft.PlaceLabel.Named("PLACE")).Resolve()
            : "PhobosLaunchCtl_WhyCovered".Translate(draft.PlaceLabel.Named("PLACE")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Color.white))
        {
            if (says.Length > 0)
            {
                float high = Text.CalcHeight(says, rect.width);
                Widgets.Label(new Rect(rect.x, y, rect.width, high), says);
                y += high + 2f;
            }
            if (why != null)
            {
                GUI.color = KitColours.Caution;
                float high = Text.CalcHeight(why, rect.width);
                Widgets.Label(new Rect(rect.x, y, rect.width, high), why);
                y += high + 2f;
                if (Seen.Wants("radio.launch-control-reading", null, "why-nothing")) Seen.Note("radio.launch-control-reading", null, why, "why-nothing");
            }
        }
        return y - rect.y + 2f;
    }

    // ===== The flat maps' keys (LC69) =====

    void ReadKeys()
    {
        flatKey.Clear();
        if (Trial != null) flatKey.Add(new KitKeyEntry(SpaceGlobe.TrialColour, LaunchTerms.ThisLaunch, KitKeyShape.Line));
        if (LaunchControlFilter.Current is { } filter && filter.Is(OrbitSwitch.Ours))
            foreach ((PhobosSpaceKindDef kind, int _) in filter.Kinds)
                if (filter.ShowsKind(kind)) flatKey.Add(new KitKeyEntry(kind.plannerColour, kind.label) { Face = kind.Mark });
        flatKey.Add(new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyChosen".Translate().Resolve(), KitKeyShape.Mark));
        flatKey.Add(new KitKeyEntry(Color.white, "PhobosLaunchCtl_KeyPlaces".Translate().Resolve(), KitKeyShape.Mark));
        flatKey.Add(new KitKeyEntry(KitColours.Caution, "PhobosLaunchCtl_KeyAdded".Translate().Resolve(), KitKeyShape.Mark));

        strikeKey.Clear();
        strikeKey.Add(new KitKeyEntry(KitColours.Bad, "PhobosLaunchCtl_KeyFlight".Translate().Resolve(), KitKeyShape.Line));
        strikeKey.Add(new KitKeyEntry(KitColours.Caution, "PhobosLaunchCtl_KeyReach".Translate().Resolve(), KitKeyShape.Line));
        strikeKey.Add(new KitKeyEntry(Color.white, "PhobosLaunchCtl_KeyTarget".Translate().Resolve(), KitKeyShape.Mark));
        strikeKey.Add(new KitKeyEntry(KitColours.Bad, "PhobosLaunchCtl_KeyEnemy".Translate().Resolve()) { Face = LaunchControlMarks.EnemyFace });
        strikeKey.Add(new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyAlly".Translate().Resolve()) { Face = LaunchControlMarks.AllyFace });
        strikeKey.Add(new KitKeyEntry(KitColours.Quiet, "PhobosLaunchCtl_KeyOthers".Translate().Resolve()) { Face = LaunchControlMarks.OtherFace });

        boatKey.Clear();
        boatKey.Add(new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyBoat".Translate().Resolve(), KitKeyShape.Mark));
        boatKey.Add(new KitKeyEntry(KitColours.Good, "PhobosLaunchCtl_KeyBox".Translate().Resolve(), KitKeyShape.Line));
        boatKey.Add(new KitKeyEntry(KitColours.Caution, "PhobosLaunchCtl_KeyReach".Translate().Resolve(), KitKeyShape.Line));
        boatKey.Add(new KitKeyEntry(Color.white, "PhobosLaunchCtl_KeyHomes".Translate().Resolve(), KitKeyShape.Mark));
    }

    /// <summary>A key on the one line of a flat map's foot, left of its buttons.</summary>
    static void MapKey(Rect foot, IReadOnlyList<KitKeyEntry> entries) => KitKey.Line(new Rect(foot.x + 6f, foot.y, foot.width - MapButtonsRoom, foot.height), entries);

    /// <summary>The room the flat map's own buttons take at the right of its foot (as KitMap lays them out; authored).</summary>
    const float MapButtonsRoom = 170f;
}

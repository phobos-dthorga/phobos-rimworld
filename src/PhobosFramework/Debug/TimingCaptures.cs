using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using LudeonTK;
using Phobos.Framework.Rules;
using Phobos.Scope.Recording;
using RimWorld;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// Timing captures kept as files (Framework 0.901.0, slice ms-s9; docs/development/timing-and-phobos-scope.md, the owner's card of 22 Dec 2026: "Phobos Scope's
/// recorder behind PhobosTiming's present calls"). A dev action listens for the sections at work, then records every <see cref="PhobosTiming"/> section with
/// Phobos Scope's recorder, compiled into this assembly, and writes its capture beside the saves. No call site changes, and nothing here runs until the
/// action is clicked. The recorder belongs to the main thread; a section timed on another is refused by it and counted.
/// </summary>
public static class TimingCaptures
{
    enum Phase
    {
        Idle,
        Listening,
        Recording,
    }

    const string Folder = "DthorgaTiming";
    const int CountEvery = 60;

    static Phase phase;
    static bool timeline;
    static Recorder? recorder;
    static readonly Dictionary<string, Metric> sections = new();
    static readonly Dictionary<string, Metric> counts = new();
    static Metric others, ticks, speed;
    static long began, opened;
    static double costOfOne;
    static int lastTick, lastSpeed, sinceCount;
    static DateTime startedAt;

    /// <summary>Whether sections are to be timed for a capture: being listened for, or recorded.</summary>
    internal static bool On => phase != Phase.Idle;

    /// <summary>A section opened while a capture records; an empty scope at any other time.</summary>
    internal static TimingScope Open(string label)
    {
        if (phase != Phase.Recording || recorder == null) return default;
        opened++;
        return recorder.Measure(sections.TryGetValue(label, out Metric section) ? section : others);
    }

    [DebugAction(DebugCategory.Name, "Machines: start a timing capture (totals, 5 minutes)", allowedGameStates = AllowedGameStates.Playing)]
    static void StartTotals() => Begin(false);

    [DebugAction(DebugCategory.Name, "Machines: start a timing capture (timeline, 15 seconds)", allowedGameStates = AllowedGameStates.Playing)]
    static void StartTimeline() => Begin(true);

    [DebugAction(DebugCategory.Name, "Machines: stop the timing capture and keep it", allowedGameStates = AllowedGameStates.Playing)]
    static void StopNow()
    {
        if (phase == Phase.Recording) Finish(StopReason.Manual);
        else if (phase == Phase.Listening)
        {
            phase = Phase.Idle;
            Say("Timing capture cancelled before it began.");
        }
        else Say("No timing capture is running.");
    }

    static void Begin(bool withTimeline)
    {
        if (phase != Phase.Idle)
        {
            Say("A timing capture is already running.");
            return;
        }
        timeline = withTimeline;
        began = Stopwatch.GetTimestamp();
        phase = Phase.Listening;
        Say("Timing capture: listening for " + CapturePlanRule.ListenSeconds.ToString("0") + " s, then recording. Keep the game running.");
    }

    /// <summary>Once a frame while a game is loaded, from <see cref="GameMeter.OnFrame"/>: one comparison while no capture runs.</summary>
    internal static void OnFrame()
    {
        if (phase == Phase.Idle) return;
        try
        {
            if (phase == Phase.Listening)
            {
                if (Stopwatch.GetElapsedTime(began).TotalSeconds >= CapturePlanRule.ListenSeconds) StartRecorder();
                return;
            }
            recorder!.Poll();
            if (!recorder.IsRecording)
            {
                Finish(StopReason.Manual);   // it reached its time, or stopped itself: its own reason is in the capture
                return;
            }
            Sample();
        }
        catch (Exception error)
        {
            phase = Phase.Idle;
            Log.Warning(FrameworkMod.LogPrefix + " The timing capture failed and was dropped: " + error);
        }
    }

    /// <summary>A game ended or another was loaded: a capture ends there, since its figures would mix two games.</summary>
    internal static void WorldChanged()
    {
        if (phase == Phase.Recording) Finish(StopReason.WorldChange);
        phase = Phase.Idle;
    }

    static void StartRecorder()
    {
        recorder = new Recorder();
        sections.Clear();
        counts.Clear();
        foreach (string label in CapturePlanRule.Chosen(PhobosTiming.Labels(), CapturePlanRule.MostSections))
            sections[label] = recorder.RegisterOperation(label, CategoryOf(label));
        others = recorder.RegisterOperation(CapturePlanRule.Others, "other");
        Dictionary<string, int> counted = PhobosTiming.Counted(null);
        foreach (string label in CapturePlanRule.Chosen(counted.Keys, CapturePlanRule.MostCounts))
            counts[label] = recorder.RegisterCounter("count: " + label, "how many", "things", CounterKind.Gauge);
        ticks = recorder.RegisterCounter("game ticks", "game", "ticks", CounterKind.Increment);
        speed = recorder.RegisterContext("game speed", "game");
        costOfOne = CostOfOne();
        opened = 0;
        lastTick = GameNow.Ticks();
        lastSpeed = -1;
        sinceCount = CountEvery;
        startedAt = DateTime.Now;
        recorder.Start(new CaptureOptions
        {
            Mode = timeline ? CaptureMode.Detailed : CaptureMode.Summary,
            MaxDuration = TimeSpan.FromSeconds(timeline ? CapturePlanRule.TimelineSeconds : CapturePlanRule.TotalsSeconds),
            Metadata = Facts(),
        });
        phase = Phase.Recording;
        Sample();
    }

    /// <summary>The words before a label's first " / ", which group a report: "machine look", "vehicle rare tick".</summary>
    static string CategoryOf(string label)
    {
        int cut = label.IndexOf(" / ", StringComparison.Ordinal);
        return cut > 0 ? label.Substring(0, cut) : label;
    }

    /// <summary>What two captures must share to be compared fairly. No save, colony or folder name.</summary>
    static Dictionary<string, string> Facts()
    {
        var facts = new Dictionary<string, string>
        {
            ["game"] = "RimWorld " + VersionControl.CurrentVersionStringWithRev,
            ["mods"] = LoadedModManager.RunningModsListForReading.Count.ToString(),
            ["maps"] = Find.Maps.Count.ToString(),
            ["dev mode"] = Prefs.DevMode ? "on" : "off",
            ["recording cost of one section"] = (costOfOne * 1e9 / Stopwatch.Frequency).ToString("0") + " ns",
        };
        foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
        {
            if (facts.Count >= 30) break;
            if (mod.PackageId.StartsWith("phobosdthorga.", StringComparison.OrdinalIgnoreCase) && !mod.ModMetaData.ModVersion.NullOrEmpty())
                facts[mod.PackageId.ToLowerInvariant()] = mod.ModMetaData.ModVersion;
        }
        return facts;
    }

    static void Sample()
    {
        int now = GameNow.Ticks();
        if (now > lastTick) recorder!.Sample(ticks, now - lastTick);
        lastTick = now;
        TickManager manager = Find.TickManager;
        int pace = manager.Paused ? 0 : (int)manager.CurTimeSpeed;
        if (pace != lastSpeed) recorder!.Context(speed, pace == 0 ? "paused" : manager.CurTimeSpeed.ToString());
        lastSpeed = pace;
        if (++sinceCount < CountEvery) return;
        sinceCount = 0;
        Dictionary<string, int> counted = PhobosTiming.Counted(null);
        foreach (KeyValuePair<string, Metric> pair in counts) recorder!.Sample(pair.Value, counted.TryGetValue(pair.Key, out int many) ? many : 0);
    }

    static void Finish(StopReason reason)
    {
        phase = Phase.Idle;
        if (recorder?.Stop(reason) is not { } capture) return;
        double ran = capture.Status.ElapsedSeconds;
        string path = Path.Combine(GenFilePaths.SaveDataFolderPath, Folder, CapturePlanRule.FileName(startedAt, timeline));
        try
        {
            capture.Export(path);
        }
        catch (Exception error)
        {
            Log.Warning(FrameworkMod.LogPrefix + " The timing capture could not be written: " + error.Message);
            return;
        }
        double own = CapturePlanRule.OwnShare(opened, costOfOne / Stopwatch.Frequency, ran);
        Say("Timing capture kept: " + Path.GetFileName(path) + ". Recording it cost about " + own.ToString("P2") + " of the time it ran.");
        Log.Message(FrameworkMod.LogPrefix + " Timing capture written: " + path + " (" + opened + " sections timed, " + capture.DroppedRecords + " calls left off the timeline, "
            + capture.RejectedMeasurements + " refused; it ended by " + capture.StopReason + "). Read it with scripts/timing-captures.py.");
        if (Seen.Wants("framework.timing-capture", null, timeline ? "timeline" : "totals"))
            Seen.Note("framework.timing-capture", null, capture.StopReason, timeline ? "timeline" : "totals", new List<KeyValuePair<string, double>> { new("sections", opened), new("ownShare", own) });
        recorder = null;
    }

    /// <summary>What one section costs while a capture records, in clock ticks: empty ones through a recorder nobody keeps.</summary>
    static double CostOfOne()
    {
        var spare = new Recorder();
        Metric one = spare.RegisterOperation("calibration", "calibration");
        spare.Start(new CaptureOptions { Mode = timeline ? CaptureMode.Detailed : CaptureMode.Summary });
        long from = 0;
        for (int run = -SectionMeterRule.WarmUpRuns; run < SectionMeterRule.CalibrationRuns; run++)
        {
            if (run == 0) from = Stopwatch.GetTimestamp();
            spare.Measure(one).Dispose();
        }
        double cost = SectionMeterRule.CostOfOne(Stopwatch.GetTimestamp() - from, SectionMeterRule.CalibrationRuns);
        spare.Stop();
        return cost + PhobosTiming.CostOfOne();
    }

    static void Say(string words) => Messages.Message(words, MessageTypeDefOf.SilentInput, false);
}

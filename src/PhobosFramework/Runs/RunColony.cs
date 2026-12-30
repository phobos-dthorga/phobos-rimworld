using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// The colony run (gate review item 4, 13 Dec 2026, <c>docs/development/game-runs.md</c>): from the main menu it starts a new colony as
/// the game's own dev quick test does (Crashlanded, a new small world, a 250-cell map), lets it run for half a day, saves it, loads it
/// again and runs an hour more. The start-up run stops at the main menu, so it never meets what only a new game, a ticking map or a
/// save and load does: satellite mail's GameComponent failed in every new colony for weeks (Radio Framework 0.450.1) and no run saw it.
/// </summary>
/// <remarks>
/// Every step it could not take is logged as an error of ours, which the tools read as a finding; what each step took goes into
/// run.json. It runs in the run's own data folder, so its save is never one of the player's. Values are the agent's defaults, to revise.
/// </remarks>
public static class RunColony
{
    /// <summary>Real seconds the new colony may take to reach a map (world generation is the slow part).</summary>
    const float StartLimitSeconds = 900f;

    /// <summary>Ticks the new colony runs before it is saved: half an in-game day (the smoke run design's default).</summary>
    const int TicksBeforeSave = 30000;

    /// <summary>Ticks the loaded colony runs: an in-game hour, enough for our components' first rounds after a load.</summary>
    const int TicksAfterLoad = 2500;

    /// <summary>Real seconds either stretch of ticking may take before the run gives up on it.</summary>
    const float TickLimitSeconds = 600f;

    /// <summary>The run's save, in its own data folder.</summary>
    const string SaveName = "dthorga-colony-run";

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Runs");

    /// <summary>
    /// Starts a new colony from the main menu and waits until its map is there; <paramref name="started"/> gets whether it was. Also how
    /// the pictures run (<see cref="RunPictures"/>) gets a map to stand its test building on.
    /// </summary>
    public static IEnumerator Start(Dictionary<string, string> found, Action<bool> started)
    {
        float began = Time.realtimeSinceStartup;
        LongEventHandler.QueueLongEvent(() =>
        {
            Root_Play.SetupForQuickTestPlay();
            PageUtility.InitGameStart();
        }, "GeneratingMap", doAsynchronously: true, GameAndMapInitExceptionHandlers.ErrorWhileGeneratingMap);
        yield return null;
        while (!OnMap())
        {
            if (Time.realtimeSinceStartup - began > StartLimitSeconds)
            {
                Logger.Error("The run's new colony had no map after " + StartLimitSeconds + " s, so it stops there.");
                found["colonyStarted"] = "false";
                started(false);
                yield break;
            }
            yield return null;
        }
        found["colonyStarted"] = "true";
        found["startSeconds"] = Seconds(Time.realtimeSinceStartup - began);
        started(true);
    }

    /// <summary>Starts the colony, ticks, saves, loads and ticks again, putting what each step did into <paramref name="found"/>.</summary>
    public static IEnumerator Run(Dictionary<string, string> found)
    {
        bool begun = false;
        yield return Start(found, ok => begun = ok);
        if (!begun) yield break;

        float ticking = Time.realtimeSinceStartup;
        bool ticked = false;
        yield return Tick(TicksBeforeSave, ok => ticked = ok);
        found["ticked"] = ticked ? TicksBeforeSave.ToString(CultureInfo.InvariantCulture) : "false";
        found["tickSeconds"] = Seconds(Time.realtimeSinceStartup - ticking);
        if (!ticked) yield break;

        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        GameDataSaveLoader.SaveGame(SaveName);
        bool saved = System.IO.File.Exists(GenFilePaths.FilePathForSavedGame(SaveName));
        found["saved"] = saved ? "true" : "false";
        if (!saved)
        {
            Logger.Error("The colony run could not save its colony as " + SaveName + ", so it does not load it again.");
            yield break;
        }

        bool loaded = false;
        yield return RunScreens.LoadSave(SaveName, ok => loaded = ok);
        found["reloaded"] = loaded ? "true" : "false";
        if (!loaded)
        {
            Logger.Error("The colony run's save " + SaveName + " did not load again.");
            yield break;
        }
        bool after = false;
        yield return Tick(TicksAfterLoad, ok => after = ok);
        found["tickedAfterLoad"] = after ? TicksAfterLoad.ToString(CultureInfo.InvariantCulture) : "false";
    }

    static bool OnMap() =>
        Current.ProgramState == ProgramState.Playing && !LongEventHandler.AnyEventNowOrWaiting && Current.Game?.CurrentMap != null;

    /// <summary>
    /// Runs the game at its fastest for <paramref name="ticks"/> ticks, setting the speed again each frame since letters pause it, and
    /// closing any window that holds the game paused, as nobody is there to read it.
    /// </summary>
    static IEnumerator Tick(int ticks, Action<bool> done)
    {
        int from = GameNow.Ticks();
        float began = Time.realtimeSinceStartup;
        while (GameNow.Ticks() - from < ticks)
        {
            if (Time.realtimeSinceStartup - began > TickLimitSeconds || !OnMap())
            {
                Logger.Error("The colony run ran " + (GameNow.Ticks() - from) + " of its " + ticks + " ticks in " + TickLimitSeconds
                             + " s" + (OnMap() ? "" : ", and the map went away") + ", so it stops there.");
                done(false);
                yield break;
            }
            foreach (Window pausing in Find.WindowStack.Windows.Where(w => w.forcePause).ToList())
                Find.WindowStack.TryRemove(pausing, doCloseSound: false);
            Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
            yield return null;
        }
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        done(true);
    }

    static string Seconds(float seconds) => seconds.ToString("0", CultureInfo.InvariantCulture);
}

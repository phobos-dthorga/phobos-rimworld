using System;
using System.Collections;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.MainMenu;

/// <summary>
/// Opens the main menu's windows by themselves at start-up (Framework 0.692.0; <see cref="PhobosMainMenuWindowDef"/>), one at a time
/// and in order: the setup wizard, then the news, then any other mod's. It waits for the main menu to settle first, since the game makes
/// the menu's window list only after the Defs have loaded (the fault 0.691.1 fixed). A game started for one of the tools' runs opens
/// none, and a game started straight into a save drops the queue with the main menu's scene. A worker that throws is logged and passed
/// over, so one mod's window never stops the others.
/// </summary>
public static class MainMenuQueue
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Main menu");

    /// <summary>Starts the queue: call once, when the Defs have loaded.</summary>
    public static void Start() => Find.Root.StartCoroutine(Run());

    static IEnumerator Run()
    {
        yield return Kit.KitPictures.SettleAtMainMenu();
        if (Runs.GameRuns.StartedForARun()) yield break;
        var byName = DefDatabase<PhobosMainMenuWindowDef>.AllDefsListForReading.ToDictionary(d => d.defName);
        foreach (string name in MainMenuQueueRule.InOrder(byName.Values.Select(d => (d.defName, d.order))))
        {
            if (Current.ProgramState != ProgramState.Entry || Find.WindowStack == null) yield break;
            Window? window = Make(byName[name]);
            if (window == null) continue;
            Find.WindowStack.Add(window);
            if (Logger.DebugEnabled) Logger.Debug("Opened " + name + " on the main menu.");
            while (Find.WindowStack != null && Find.WindowStack.IsOpen(window)) yield return null;
        }
    }

    static Window? Make(PhobosMainMenuWindowDef def)
    {
        try
        {
            return def.Worker?.MakeIfDue();
        }
        catch (Exception e)
        {
            Logger.Error("The main menu window " + def.defName + " (" + def.modContentPack?.Name + ") could not be made, so it is passed over: " + e);
            return null;
        }
    }
}

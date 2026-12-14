using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.MainMenu;

/// <summary>
/// One window that may open by itself on the main menu once the game has started (Framework 0.692.0; the owner's go-ahead of 15 Dec
/// 2026, after the news and the setup wizard both opened too early and never showed). Any mod adds one in XML: its <c>order</c> says
/// where it stands in the queue, and its <c>workerClass</c> says whether it is due and makes it. The queue (<see cref="MainMenuQueue"/>)
/// waits for the main menu to settle, then opens the due windows one at a time, in order, each once the one before has closed.
/// </summary>
public class PhobosMainMenuWindowDef : Def
{
    /// <summary>Where it stands in the queue: lower opens first. The setup wizard is 100 and the news 200; leave room between.</summary>
    public int order = 500;

    /// <summary>A subclass of <see cref="MainMenuWindowWorker"/>: whether the window is due, and the window itself.</summary>
    public Type? workerClass;

    [Unsaved] MainMenuWindowWorker? worker;

    /// <summary>The worker, made once; null when <see cref="workerClass"/> is missing or wrong, which the load check has said.</summary>
    public MainMenuWindowWorker? Worker
    {
        get
        {
            if (worker != null || !DefWorkers.CanMake<MainMenuWindowWorker>(workerClass)) return worker;
            var made = DefWorkers.Make<MainMenuWindowWorker>(workerClass);
            made.def = this;
            return worker = made;
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<MainMenuWindowWorker>(workerClass) is { } problem) yield return problem;
    }
}

/// <summary>
/// Says whether a main menu window is due, and makes it (<see cref="PhobosMainMenuWindowDef"/>). Asked once per start, when its turn
/// in the queue comes: the window it returns is opened, and the queue waits for it to close before asking the next. Only make the
/// window here; the queue opens it.
/// </summary>
public abstract class MainMenuWindowWorker
{
    /// <summary>The Def this worker belongs to.</summary>
    public PhobosMainMenuWindowDef def = null!;

    /// <summary>The window to open now, or null when it is not due this start.</summary>
    public abstract Window? MakeIfDue();
}

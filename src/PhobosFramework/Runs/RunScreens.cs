using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// The screens run (GR3, the owner's go of 6 Dec 2026, <c>docs/development/game-runs.md</c>): loads the save the request names, from the
/// run's own data folder, and opens each screen on the request's list as a player would, saving each as KEY.png. A screen that cannot be
/// opened on this save (nothing matches what it selects, the thing has no such tab, nothing opened) is passed over with the reason, never
/// a fault of its own: the tools list it apart. The game is paused throughout, so nothing in the colony moves on.
/// </summary>
public static class RunScreens
{
    /// <summary>The frames the run waits once the save has loaded, so the map has drawn and its letters have come.</summary>
    const int SettleFrames = 300;

    /// <summary>The frames a screen is drawn before its picture is taken, so a window has grown to its size and filled its lists.</summary>
    const int DrawFrames = 6;

    /// <summary>The immediate window's ID the game draws an inspect tab in (<c>InspectTabBase.DoTabGUI</c>); the stack keeps it negated.</summary>
    const int TabWindowId = 235086;

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Runs");

    /// <summary>Loads the save <paramref name="name"/> and waits until the colony is on screen; <paramref name="loaded"/> gets false when no such save is there.</summary>
    public static IEnumerator LoadSave(string name, Action<bool> loaded)
    {
        if (!File.Exists(GenFilePaths.FilePathForSavedGame(name)))
        {
            Logger.Error("The run's save \"" + name + "\" is not in " + GenFilePaths.FilePathForSavedGame(name) + ", so no screens are opened.");
            loaded(false);
            yield break;
        }
        GameDataSaveLoader.LoadGame(name);
        yield return null;
        while (Current.ProgramState != ProgramState.Playing || LongEventHandler.AnyEventNowOrWaiting || Current.Game?.CurrentMap == null)
            yield return null;
        for (int i = 0; i < SettleFrames; i++)
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            yield return null;
        }
        loaded(true);
    }

    /// <summary>Opens each screen and saves its picture into <paramref name="folder"/>; <paramref name="taken"/> and <paramref name="passed"/> (key, why) say how each went.</summary>
    public static IEnumerator Take(IEnumerable<RunScreen> screens, string folder, List<string> taken, List<(string key, string why)> passed)
    {
        foreach (RunScreen screen in screens)
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            CloseAll();
            yield return null;
            string? why = null;
            Func<Rect?>? area = null;
            try
            {
                area = Open(screen, out why);
            }
            catch (Exception e)
            {
                why = "opening it failed: " + (e is TargetInvocationException { InnerException: { } inner } ? inner : e).Message;
            }
            if (area == null)
            {
                passed.Add((screen.Key, why ?? "nothing opened"));
                Logger.Info("The screen " + screen.Key + " was passed over: " + (why ?? "nothing opened") + ".");
                continue;
            }
            for (int i = 0; i < DrawFrames; i++)
            {
                // The game's messages ("Critical alert: ..." as a save loads) sit at the screen's top left, over a tall tab.
                Messages.Clear();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame(); // two: see KitPictures.Save
            try
            {
                Rect? rect = area();
                if (rect == null) passed.Add((screen.Key, "it was not on the screen when its picture was taken"));
                else
                {
                    KitPictures.Save(rect.Value, Path.Combine(folder, screen.Key + ".png"));
                    taken.Add(screen.Key);
                }
            }
            catch (Exception e)
            {
                passed.Add((screen.Key, "its picture could not be saved: " + e.Message));
            }
        }
        CloseAll();
    }

    /// <summary>Closes every window, the main tabs and the selection, and takes away what a picture put down, so each screen is seen alone.</summary>
    internal static void CloseAll()
    {
        foreach (Window window in Find.WindowStack.Windows.ToList())
            if (window is not ImmediateWindow) window.Close(doCloseSound: false);
        Find.Selector.ClearSelection();
        RunPutDown.TakeAway();
    }

    /// <summary>Opens one screen; returns how to find its area on the screen, or null with the reason.</summary>
    static Func<Rect?>? Open(RunScreen screen, out string? why)
    {
        why = null;
        if (screen.Thing.Length > 0) return RunPutDown.Put(screen.Thing, screen.Stage, out why);
        Thing? selected = null;
        Type? tabType = null;
        if (screen.Tab.Length > 0)
        {
            tabType = GenTypes.GetTypeInAnyAssembly(screen.Tab);
            if (tabType == null)
            {
                why = "no tab class is named " + screen.Tab;
                return null;
            }
        }
        if (screen.Select.Length > 0 || tabType != null)
        {
            // A tab with nothing named to select is opened on the first thing that has it, the player's own first.
            selected = screen.Select.Length > 0 ? Pick(screen.Select) : PickWithTab(tabType!);
            if (selected == null)
            {
                why = screen.Select.Length > 0 ? "nothing on the save matches select=" + screen.Select : "nothing on the save has a " + tabType!.Name;
                return null;
            }
            if (selected.Map != null && selected.Map != Find.CurrentMap) Current.Game.CurrentMap = selected.Map;
            Find.Selector.Select(selected, playSound: false);
            CameraJumper.TryJump(selected, CameraJumper.MovementMode.Cut);
        }
        if (tabType != null)
        {
            Type type = tabType;
            InspectTabBase? tab = InspectPaneUtility.OpenTab(type);
            if (tab == null)
            {
                why = "what is selected has no " + type.Name;
                return null;
            }
            // The window the tab was drawn in, not its TabRect: another mod may move the tab (UI Rethemed's inspector tabs do), and a
            // tab the game did not draw has no window, so its picture is passed over rather than taken of the map behind it.
            return () => Find.WindowStack.Windows.FirstOrDefault(w => w is ImmediateWindow && w.ID == -TabWindowId)?.windowRect;
        }
        if (screen.MainTab.Length > 0)
        {
            MainButtonDef? button = DefDatabase<MainButtonDef>.GetNamedSilentFail(screen.MainTab);
            if (button == null)
            {
                why = "no main button is named " + screen.MainTab;
                return null;
            }
            Find.MainTabsRoot.SetCurrentTab(button, playSound: false);
            Window opened = button.TabWindow;
            return () => opened.IsOpen ? opened.windowRect : null;
        }
        if (screen.Open.Length > 0)
        {
            var before = new HashSet<Window>(Find.WindowStack.Windows);
            if (!Invoke(screen.Open, selected, out why)) return null;
            Window? newest = Find.WindowStack.Windows.LastOrDefault(w => !before.Contains(w) && w is not ImmediateWindow);
            if (newest == null)
            {
                why = screen.Open + " opened no window";
                return null;
            }
            return () => newest.IsOpen ? newest.windowRect : null;
        }
        why = "the screen names no tab, main button, window or thing to show";
        return null;
    }

    /// <summary>The thing a screen selects: the player's own first, on the map in view first.</summary>
    static Thing? Pick(string select)
    {
        IEnumerable<Map> maps = Find.Maps.OrderByDescending(m => m == Find.CurrentMap).ThenByDescending(m => m.IsPlayerHome);
        if (select == "colonist")
            return maps.SelectMany(m => m.mapPawns.FreeColonistsSpawned).FirstOrDefault();
        Type? type = select.Contains('.') ? GenTypes.GetTypeInAnyAssembly(select) : null;
        return First(thing => type != null
            ? type.IsInstanceOfType(thing) || (thing is ThingWithComps withComps && withComps.AllComps.Any(type.IsInstanceOfType))
            : GameRunRule.Matches(thing.def.defName, select));
    }

    /// <summary>The first thing whose inspect pane has a tab of <paramref name="tab"/>'s class.</summary>
    static Thing? PickWithTab(Type tab) => First(thing => thing.GetInspectTabs()?.Any(tab.IsInstanceOfType) == true);

    /// <summary>The first thing that fits: the player's own first, on the map in view first, then the player's homes.</summary>
    static Thing? First(Func<Thing, bool> fits)
    {
        Thing? other = null;
        foreach (Map map in Find.Maps.OrderByDescending(m => m == Find.CurrentMap).ThenByDescending(m => m.IsPlayerHome))
            foreach (Thing thing in map.listerThings.AllThings)
            {
                if (!fits(thing)) continue;
                if (thing.Faction == Faction.OfPlayer) return thing;
                other ??= thing;
            }
        return other;
    }

    /// <summary>Makes the window, or calls the static method, filling each parameter from what is selected and where.</summary>
    static bool Invoke(string open, Thing? selected, out string? why)
    {
        why = null;
        (string typeName, string methodName) = GameRunRule.SplitOpen(open);
        Type? type = GenTypes.GetTypeInAnyAssembly(typeName);
        if (type == null)
        {
            why = "no class is named " + typeName;
            return false;
        }
        IEnumerable<MethodBase> candidates = methodName.Length == 0
            ? type.GetConstructors()
            : type.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.Name == methodName);
        // The candidate this save fills best: fewest parameters given as nothing, then fewest parameters (Window_RadioMail.Open(Map)
        // before its Open(PhobosMessage), which this save could give only nothing).
        var filledOnes = new List<(MethodBase method, object?[] values, int nothing)>();
        foreach (MethodBase method in candidates)
        {
            ParameterInfo[] parameters = method.GetParameters();
            var values = new object?[parameters.Length];
            bool filled = true;
            for (int i = 0; i < parameters.Length && filled; i++)
                filled = TryFill(parameters[i], selected, out values[i]);
            if (filled) filledOnes.Add((method, values, values.Count(v => v == null)));
        }
        foreach ((MethodBase candidate, object?[] values, _) in filledOnes.OrderBy(f => f.nothing).ThenBy(f => f.values.Length).Take(1))
        {
            if (candidate is ConstructorInfo constructor)
            {
                if (constructor.Invoke(values) is not Window window)
                {
                    why = typeName + " is not a window";
                    return false;
                }
                Find.WindowStack.Add(window);
            }
            else candidate.Invoke(null, values);
            return true;
        }
        why = "no " + (methodName.Length == 0 ? "constructor" : methodName) + " of " + type.Name + " takes what this save can give it";
        return false;
    }

    static bool TryFill(ParameterInfo parameter, Thing? selected, out object? value)
    {
        Type wanted = parameter.ParameterType;
        Map? map = selected?.MapHeld ?? Find.CurrentMap;
        value = null;
        if (selected != null && wanted.IsInstanceOfType(selected)) value = selected;
        else if (typeof(ThingComp).IsAssignableFrom(wanted)) value = (selected as ThingWithComps)?.AllComps.FirstOrDefault(wanted.IsInstanceOfType);
        else if (wanted == typeof(Map)) value = map;
        else if (typeof(Pawn).IsAssignableFrom(wanted)) value = map?.mapPawns.FreeColonistsSpawned.FirstOrDefault(wanted.IsInstanceOfType);
        else if (wanted.IsAssignableFrom(typeof(MapParent)) || typeof(MapParent).IsAssignableFrom(wanted))
            value = map?.Parent != null && wanted.IsInstanceOfType(map.Parent) ? map.Parent : null;
        else if (wanted == typeof(Faction)) value = Faction.OfPlayer;
        if (value != null) return true;
        if (parameter.HasDefaultValue)
        {
            value = parameter.DefaultValue;
            return true;
        }
        // A class the save cannot give is passed as nothing, as the window's own "none yet" case; a number or a flag cannot be.
        return !wanted.IsValueType;
    }
}

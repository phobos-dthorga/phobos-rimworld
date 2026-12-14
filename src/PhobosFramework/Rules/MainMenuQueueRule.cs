using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// The main menu queue's game-free rule (Framework 0.692.0): the order its windows are asked in. Lower <c>order</c> first; windows with
/// the same order go by name, so the queue is the same at every start whatever order the mods load in.
/// </summary>
public static class MainMenuQueueRule
{
    /// <summary>The windows' names, in the order they are asked.</summary>
    public static List<string> InOrder(IEnumerable<(string Name, int Order)> windows) =>
        windows.OrderBy(w => w.Order).ThenBy(w => w.Name, StringComparer.Ordinal).Select(w => w.Name).ToList();
}

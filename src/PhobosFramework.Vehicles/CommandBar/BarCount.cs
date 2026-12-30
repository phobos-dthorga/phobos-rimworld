using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using LudeonTK;
using Phobos.Framework.Debug;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Counts the buttons of what is selected, in the running game (gizmo-crowding.md, GB10): every mod's and the game's, as they are drawn and as they would be
/// with none of ours in a tile. Written to the log for <c>python scripts/gizmo-count.py game</c>. A dev action, so it costs nothing until it is pressed.
/// </summary>
public static class BarCount
{
    /// <summary>The first words of the log entry, which the script looks for. The columns after them are its too: change both together.</summary>
    const string Opening = "Command bar count:";

    [DebugAction(DebugCategory.Name, "Command bar: count buttons", allowedGameStates = AllowedGameStates.Playing)]
    static void Count()
    {
        List<object> selected = WorldRendererUtility.WorldSelected ? Find.WorldSelector.SelectedObjects.Cast<object>().ToList() : Find.Selector.SelectedObjectsListForReading.ToList();
        if (selected.Count == 0)
        {
            Messages.Message("Select something first.", MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        List<Gizmo> made = selected.SelectMany(ButtonsOf).Where(static g => g.Visible).ToList();
        List<List<Gizmo>> drawn = Merged(made), before = Merged(made.ConvertAll(static g => g.Bare()));
        var text = new StringBuilder();
        text.Append(Opening).Append(' ').Append(Name(selected[0])).Append(selected.Count > 1 ? " and " + (selected.Count - 1) + " more" : "")
            .Append(": ").Append(drawn.Count).Append(" drawn, ").Append(before.Count).Append(" with no tiles\n");
        text.Append("mod | tile | id | kind | greyed | label");
        foreach (List<Gizmo> group in drawn)
        {
            foreach (Gizmo gizmo in Merged(group.ConvertAll(static g => g.Bare())).Select(static g => g[0]))
            {
                var folded = group.OfType<Command_PhobosFolded>().FirstOrDefault(f => f.Inner == gizmo);
                bool tile = folded?.IsTile == true || group.Count > 1 && folded is { Place: Phobos.Framework.Vehicles.Rules.BarPlace.Folded } && group.OfType<Command_PhobosFolded>().Any(f => f.Id != folded.Id);
                text.Append('\n').Append(Clean(ModOf(gizmo))).Append(" | ").Append(tile ? folded!.Family.defName : "-").Append(" | ").Append(folded?.Id ?? "-").Append(" | ")
                    .Append(gizmo.GetType().Name).Append(" | ").Append(gizmo.Disabled ? "yes" : "no").Append(" | ").Append(Clean((gizmo as Command)?.LabelCap ?? "(no label)"));
            }
        }
        Log.Message(VehicleSystemsMod.LogPrefix + " " + text);
        Messages.Message(drawn.Count + " buttons drawn, " + before.Count + " with no tiles. The list is in the log.", MessageTypeDefOf.SilentInput, historical: false);
    }

    static IEnumerable<Gizmo> ButtonsOf(object selected) => selected switch
    {
        ISelectable thing => thing.GetGizmos(),
        _ => Enumerable.Empty<Gizmo>(),
    };

    static string Name(object selected) => Clean(selected switch
    {
        Thing thing => thing.LabelShort,
        WorldObject place => place.LabelShort,
        _ => selected.ToString() ?? "?",
    });

    static string Clean(string text) => text.StripTags().Replace('|', '/').Replace('\n', ' ');

    /// <summary>The buttons as the game puts them together: each with every other that says it is the same.</summary>
    static List<List<Gizmo>> Merged(List<Gizmo> gizmos)
    {
        var groups = new List<List<Gizmo>>();
        foreach (Gizmo gizmo in gizmos)
        {
            if (groups.Find(g => g[0].GroupsWith(gizmo)) is { } group) group.Add(gizmo);
            else groups.Add(new List<Gizmo> { gizmo });
        }
        return groups;
    }

    /// <summary>The mod that made a button: whose code its press runs, or, with none, whose class it is.</summary>
    static string ModOf(Gizmo gizmo)
    {
        Delegate? press = gizmo switch
        {
            Command_Toggle toggle => toggle.toggleAction,
            Command_Target target => target.action,
            Command_Action action => action.action,
            _ => null,
        };
        Assembly own = gizmo.GetType().Assembly, game = typeof(Gizmo).Assembly;
        Assembly by = own != game ? own : press?.Method.DeclaringType?.Assembly ?? own;
        if (by == game) return "RimWorld";
        return LoadedModManager.RunningModsListForReading.FirstOrDefault(m => m.assemblies.loadedAssemblies.Contains(by))?.Name ?? by.GetName().Name ?? "?";
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// What the gravship's launch confirmation should also say (Framework 0.454.0): one postfix that adds a paragraph to the game's own window for each note that has something to list, and changes
/// nothing about the launch. The core's own note names somebody who came to help and is still aboard; the vehicle part adds vehicles that hang over the edge.
/// </summary>
[HarmonyPatch(typeof(GravshipUtility), nameof(GravshipUtility.PreLaunchConfirmation))]
public static class GravshipLaunchNotes
{
    static readonly List<(Func<string> Heading, Func<Building_GravEngine, List<string>> Names)> notes = new()
    {
        (() => "PhobosDispatch_GravshipVisitor".Translate(), engine => Visitors(engine).Select(p => p.LabelShortCap.ToString()).ToList()),
    };

    /// <summary>Adds a note: its heading, and the names it lists for a ship, or none.</summary>
    public static void Register(Func<string> heading, Func<Building_GravEngine, List<string>> names) => notes.Add((heading, names));

    static IEnumerable<Pawn> Visitors(Building_GravEngine engine) => DispatchVisits.On(engine.Map).Where(p => engine.ValidSubstructureAt(p.Position));

    public static void Postfix(Building_GravEngine engine)
    {
        if (!ModsConfig.OdysseyActive || engine?.Map == null) return;
        Dialog_MessageBox? box = null;
        foreach ((Func<string> heading, Func<Building_GravEngine, List<string>> names) in notes)
        {
            List<string> listed = names(engine);
            if (listed.Count == 0) continue;
            box ??= Find.WindowStack.Windows.OfType<Dialog_MessageBox>().LastOrDefault();
            if (box == null) return;
            box.text += "\n\n" + heading().Colorize(ColorLibrary.RedReadable) + "\n" + listed.ToLineList("  - ");
        }
        if (Visitors(engine).FirstOrDefault() is { } visitor) Seen.Note("dispatch.visitor-aboard", visitor);
    }
}

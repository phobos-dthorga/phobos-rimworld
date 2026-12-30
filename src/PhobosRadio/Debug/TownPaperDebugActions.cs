using System.Linq;
using LudeonTK;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for the towns' own papers (Radio 0.617.0; docs/development/colony-gazette.md, GZ27 to GZ31).</summary>
public static class TownPaperDebugActions
{
    /// <summary>What every town that prints would have out now, all of it, with its slant and the time it took. Keeps nothing.</summary>
    [DebugAction("Phobos Radio", "Papers: what every printing town would print now (to the log)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void WhatEachPrints()
    {
        var text = new System.Text.StringBuilder("[D'thorga Radio] ");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var papers = TownPapers.Printing.Select(town => (Town: town, Paper: TownPaperWriter.Write(town, 0))).ToList();
        watch.Stop();
        text.Append(papers.Count).Append(" towns print. Written in ").Append(watch.Elapsed.TotalMilliseconds.ToString("0")).AppendLine(" ms.");
        foreach ((Settlement town, PhobosTownPaper paper) in papers)
        {
            text.Append("== ").Append(paper.paper).Append(", ").Append(town.LabelCap).Append(" (").Append(town.Faction.Name).Append("; ")
                .Append(PhobosPaperSlantDef.Of(town.Faction)?.label ?? "plain").AppendLine(")");
            foreach (string line in TownPaperWords.Lines(paper)) text.Append("  ").AppendLine(line);
            if (paper.note.Length > 0) text.Append("  [our reader: ").Append(paper.note).AppendLine("]");
        }
        Log.Message(text.ToString());
        Messages.Message("Written to the log.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>The newest issues of the six nearest towns that print come to this home whole, as if bought, and the window opens on them.</summary>
    [DebugAction("Phobos Radio", "Papers: the six nearest towns' papers come", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void SixCome()
    {
        if (Find.CurrentMap is not { } map) return;
        foreach (Settlement town in TownPapers.Printing.OrderBy(town => WorldPlaces.TilesApart(map.Tile, town.Tile)).Take(6).ToList())
            if (TownPapers.NewestOf(town) is { } paper) TownPapers.Came(paper, whole: true, PaperWay.Bought);
        KitWindow.Open(new Phobos.Radio.UI.Window_TownPapers());
    }

    /// <summary>A copy of the nearest printing town's newest paper, laid down here.</summary>
    [DebugAction("Phobos Radio", "Papers: a copy of the nearest town's paper here", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void CopyHere()
    {
        Map map = Find.CurrentMap;
        if (TownPapers.Printing.OrderBy(town => WorldPlaces.TilesApart(map.Tile, town.Tile)).FirstOrDefault() is { } town && TownPapers.NewestOf(town) is { } paper)
            GenPlace.TryPlaceThing(TownPaperCopy.Make(paper), Verse.UI.MouseCell(), map, ThingPlaceMode.Near);
        else Messages.Message("No town prints a paper.", MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

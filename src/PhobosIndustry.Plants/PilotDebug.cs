using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.Industry.ScaleUp;
using RimWorld;
using Verse;

namespace Phobos.Industry.Pilots;

/// <summary>For trying it: a plant's book is given a working year, made up from its own goods, since a real one takes sixty days.</summary>
static class PilotDebug
{
    public static void Year(CompPhobosPlant plant)
    {
        if (plant.Run is not { } run || plant.Props.plant is not { } blueprint) return;
        PlantBook book = run.Book;
        int now = book.Pages.Count > 0 ? book.Pages[^1].Quadrum : Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum;
        // The pages already there are kept; the years before them are written as the save writes them.
        List<string> lines = book.Write();
        var made = new List<string>();
        for (int back = PlantBook.Year; back >= 1; back--)
        {
            string page = "page " + (now - back) + " hours.Working 300 hours.NoFeed 60 power 90 handhours 30 mendhours 8 worn 0.1";
            foreach (PlantHatch hatch in blueprint.hatches) page += (hatch.gives ? " out." : " in.") + hatch.substance + " " + (hatch.gives ? 300 : 450);
            made.Add(page);
        }
        book.Read(lines.Where(static line => line.StartsWith("since", System.StringComparison.Ordinal)).Concat(made).Concat(lines.Where(line => line.StartsWith("page " + now + " ", System.StringComparison.Ordinal))).ToList());
    }
}

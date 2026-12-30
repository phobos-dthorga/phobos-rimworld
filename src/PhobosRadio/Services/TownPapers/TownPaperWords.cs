using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Radio.UI;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What stands round the stories of a town's paper (Radio 0.617.0): its title, its date line, each story with its age, and how it came. The window and a copy both read from here.</summary>
public static class TownPaperWords
{
    public static string Title(PhobosTownPaper paper) => "PhobosPaper_Title".Translate(paper.paper.Named("PAPER"), paper.number.Named("NUMBER")).Resolve();

    public static string DateLine(PhobosTownPaper paper) =>
        "PhobosPaper_DateLine".Translate(paper.number.Named("NUMBER"), GazetteWords.Date(paper.day).Named("DATE"), paper.townName.Named("TOWN"), paper.factionName.Named("FACTION")).Resolve();

    /// <summary>A story with how old it was as the paper came out. A small notice, and a week with nothing in it, need no date.</summary>
    public static string Line(PhobosTownPaper paper, PaperStory story) => story.Topic is "small" or "quiet" ? story.Words
        : "PhobosPaper_Story".Translate(story.Words.Named("WORDS"), TownBoards.AgeText(paper.day - story.Day, story.UpTo).Named("AGE")).Resolve();

    public static List<string> Lines(PhobosTownPaper paper) => paper.stories.ConvertAll(story => Line(paper, story));

    /// <summary>"Its front page was read on the air, 3 days ago."</summary>
    public static string HowItCame(PhobosTownPaper paper) => ("PhobosPaper_Came" + paper.way).Translate(TownBoards.AgeText(Gazette.Today - paper.cameDay, false).Named("AGE"), paper.townName.Named("TOWN")).Resolve();

    /// <summary>All a list and a page show of the papers that have come, with the page of the one chosen.</summary>
    internal static TownPapersPicture Picture(IReadOnlyList<PhobosTownPaper> come, PhobosTownPaper? chosen)
    {
        int today = Gazette.Today;
        var made = new TownPapersPicture();
        for (int i = 0; i < come.Count; i++)
        {
            PhobosTownPaper each = come[i];
            if (each == chosen) made.Chosen = i;
            made.Rows.Add(new TownPaperRow
            {
                Name = each.paper, Enemy = each.Hostile, New = !each.looked,
                Detail = "PhobosPaper_RowDetail".Translate(each.townName.Named("TOWN"), TownBoards.AgeText(today - each.day, false).Named("AGE")).Resolve(),
                Mark = (each.Whole ? each.looked ? "" : "PhobosPaper_MarkNew".Translate().Resolve() : "PhobosPaper_MarkFront".Translate().Resolve()),
            });
        }
        if (chosen == null) return made;
        List<PaperStory> shown = chosen.Whole ? chosen.stories : chosen.stories.Take(1).ToList();
        made.Sheet = new TownPaperSheet
        {
            Paper = chosen.paper, DateLine = DateLine(chosen), Stories = shown.ConvertAll(story => Line(chosen, story)), Small = shown.FindIndex(static story => story.Topic == "small"),
            Only = chosen.Whole ? "" : "PhobosPaper_OnlyFront".Translate(chosen.townName.Named("TOWN")).Resolve(),
            Note = chosen.Whole && chosen.note.Length > 0 ? "PhobosPaper_Note".Translate(chosen.note.Named("NOTE")).Resolve() : "",
            Thinks = chosen.thinks.Length > 0 ? "PhobosPaper_Thinks".Translate(chosen.thinks.Named("THINKS")).Resolve() : "", Came = HowItCame(chosen),
        };
        return made;
    }
}

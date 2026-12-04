using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The papers of joint research at a home (Radio 0.161.0; docs/development/radio-data-links.md, DL81): those on shelves and lying about, to be ticked and put together, and
/// the folders with what is in each, to be opened and taken out again. The game lets only one book be selected at a time, so papers are picked here.
/// Presentation only: <see cref="JointPapers"/> does it.
/// <para>Cost: nothing while shut. Open, the home's papers are looked up every 60 ticks, and after each button.</para>
/// </summary>
public class Window_PapersAndFolders : Window
{
    const string Key = "The papers and folders window";
    const int ReadTicks = 60;
    const float RowHeight = 42f, PlaceHeight = 24f, FolderHeight = 32f, Gap = 12f, ButtonHeight = 32f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f), Manila = new(0.85f, 0.72f, 0.45f);

    /// <summary>The name of the list of papers, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="PaperRow"/>.</summary>
    public const string PapersList = "PhobosRadio.Papers.Loose";

    readonly Map home;
    /// <summary>The papers in no folder, as read; and those shown, with a row for each place while they are in their usual order.</summary>
    readonly List<PaperRow> papers = new();
    readonly List<(string? Place, PaperRow? Row)> rows = new();
    PhobosListBar<PaperRow>? bar;
    int papersVersion;
    List<PaperFolder> folders = new();
    readonly HashSet<JointPaper> ticked = new();
    PaperFolder? folder;
    int readTick = -99999, papersCount;
    Vector2 papersScroll, foldersScroll, insideScroll;

    Window_PapersAndFolders(Map home, Book? from)
    {
        this.home = home;
        folder = from as PaperFolder ?? from?.ParentHolder as PaperFolder;
        if (from is JointPaper paper && folder == null) ticked.Add(paper);
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(980f, 700f);

    /// <summary>Opens it, with the book it was asked for from: a folder chosen, or a paper ticked.</summary>
    public static void Open(Map home, Book? from = null)
    {
        Find.WindowStack.TryRemove(typeof(Window_PapersAndFolders), doCloseSound: false);
        Find.WindowStack.Add(new Window_PapersAndFolders(home, from));
    }

    void Read()
    {
        readTick = Find.TickManager.TicksGame;
        List<JointPaper> papers = JointPapers.Papers(home);
        papersCount = papers.Count;
        ticked.RemoveWhere(paper => !papers.Contains(paper));
        // As it always was: shelf by shelf, what lies about last, each by project and stage. That is how the list starts, until another order is chosen.
        this.papers.Clear();
        foreach (IGrouping<Building_Bookcase?, JointPaper> place in papers.GroupBy(JointPapers.ShelfOf).OrderBy(place => place.Key == null).ThenBy(place => place.Key?.thingIDNumber))
        {
            string where = place.Key == null ? "PhobosRadioPapers_LyingAbout".Translate().Resolve() : place.Key.LabelCap.ToString();
            foreach (JointPaper paper in place.OrderBy(paper => paper.ProjectLabel).ThenBy(paper => paper.Stage)) this.papers.Add(new PaperRow(paper, where, JointPapers.WaitedForBy(paper)));
        }
        papersVersion++;
        Bar.SetFilters(Filters(), "field");
        folders = JointPapers.Folders(home).OrderBy(each => each.RenamableLabel).ToList();
        // One in somebody's hands is not where it can be seen, and is still chosen when it is put back.
        if (folder == null || folder.Destroyed) folder = folders.FirstOrDefault();
    }

    PhobosListBar<PaperRow> Bar => bar ??= new PhobosListBar<PaperRow>(PapersList, new[]
    {
        ListOrder<PaperRow>.Given("where", "PhobosRadioList_ByWhere".Translate()),
        new("project", "PhobosRadioList_ByProject".Translate(), static (a, b) => string.Compare(a.Project, b.Project, StringComparison.CurrentCultureIgnoreCase)),
        new("stage", "PhobosRadioList_ByStage".Translate(), static (a, b) => a.Paper.Stage.CompareTo(b.Paper.Stage)),
        new("field", "PhobosRadioList_ByField".Translate(), static (a, b) => string.Compare(a.Field, b.Field, StringComparison.CurrentCultureIgnoreCase)),
    }, static (row, looked) => ListViewRule.Matches(looked, row.Paper.Title, row.Field, row.Paper.TownAuthor, row.Place), changed: () => papersScroll = Vector2.zero);

    /// <summary>What can be ticked: whether a paper's start is still to be used, whether it waits to go into a folder, and the fields the papers hold now.</summary>
    List<ListFilter<PaperRow>> Filters()
    {
        var filters = new List<ListFilter<PaperRow>>();
        ListViewRule.AddPair(filters, "start", "PhobosRadioList_GroupStart".Translate(), "PhobosRadioList_StartKept".Translate(), "PhobosRadioList_StartSpent".Translate(), static row => !row.Paper.StartSpent);
        ListViewRule.AddPair(filters, "filing", "PhobosRadioList_GroupFiling".Translate(), "PhobosRadioList_ToBeFiled".Translate(), "PhobosRadioList_NotToBeFiled".Translate(), static row => row.GoesTo != null);
        string group = "PhobosRadioList_GroupField".Translate();
        foreach (string field in papers.Select(static row => row.Field).Distinct().OrderBy(static field => field, StringComparer.CurrentCultureIgnoreCase))
            filters.Add(new ListFilter<PaperRow>("field", group, field, field.CapitalizeFirst(), row => row.Field == field));
        return filters;
    }

    /// <summary>The papers shown, with a heading wherever the place changes while they are in their usual order. A tick on a paper no longer shown is removed, so nothing unseen is ever put in a folder.</summary>
    void LayOut()
    {
        PhobosListBar<PaperRow> list = Bar;
        if (!list.Refresh(papers, papersVersion)) return;
        rows.Clear();
        bool places = list.OrderKey == "where";
        string? place = null;
        foreach (PaperRow row in list.Shown)
        {
            if (places && row.Place != place) rows.Add((place = row.Place, null));
            rows.Add((null, row));
        }
        if (ticked.Count > 0) ticked.RemoveWhere(paper => !list.Shown.Any(row => row.Paper == paper));
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        int now = Find.TickManager.TicksGame;
        if (now - readTick >= ReadTicks || now < readTick) Read();
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioPapers_Title".Translate());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(inRect.x, inRect.y + 34f, inRect.width, 36f), "PhobosRadioPapers_Intro".Translate());
        var body = new Rect(inRect.x, inRect.y + 74f, inRect.width, inRect.height - 74f - CloseButSize.y - 8f);
        float left = Mathf.Floor(body.width * 0.54f);
        bool changed = Papers(new Rect(body.x, body.y, left, body.height));
        changed |= Folders(new Rect(body.x + left + Gap, body.y, body.width - left - Gap, body.height));
        if (changed) Read();
    }

    bool Papers(Rect rect)
    {
        bool changed = false;
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioPapers_SectionPapers".Translate(), papersCount.ToString());
        var outer = new Rect(0f, y, rect.width, rect.height - y - ButtonHeight - 8f);
        if (papers.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), (folders.Count > 0 ? "PhobosRadioPapers_AllFiled" : "PhobosRadioPapers_None").Translate());
        }
        else
        {
            LayOut();
            outer.yMin += Bar.Draw(new Rect(0f, y, rect.width, 0f));
            if (rows.Count == 0)
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
            float high = 0f;
            foreach ((string? place, PaperRow? _) in rows) high += place != null ? PlaceHeight : RowHeight;
            var view = new Rect(0f, 0f, rect.width - 16f, high);
            Widgets.BeginScrollView(outer, ref papersScroll, view);
            float at = 0f;
            foreach ((string? place, PaperRow? paper) in rows)
            {
                float tall = paper == null ? PlaceHeight : RowHeight;
                var row = new Rect(0f, at, view.width, tall - 2f);
                at += tall;
                if (row.yMax < papersScroll.y || row.y > papersScroll.y + outer.height) continue;
                if (paper == null)
                {
                    using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Soft)) Widgets.Label(row, place);
                    continue;
                }
                changed |= Paper(row, paper.Paper, paper.GoesTo);
            }
            Widgets.EndScrollView();
        }
        // Into a folder: a new one, or the one chosen beside.
        float half = (rect.width - 8f) / 2f;
        var foot = new Rect(0f, rect.height - ButtonHeight, half, ButtonHeight);
        bool two = ticked.Count >= 2, any = ticked.Count >= 1 && folder != null && JointPapers.InPlace(folder);
        if (Widgets.ButtonText(foot, "PhobosRadioPapers_NewFolder".Translate(ticked.Count.Named("COUNT")), active: two) && two)
        {
            folder = JointPapers.PutTogether(ticked.ToList(), null) ?? folder;
            ticked.Clear();
            changed = true;
        }
        if (!two) TooltipHandler.TipRegion(foot, "PhobosRadioPapers_TickTwo".Translate());
        foot.x += half + 8f;
        if (Widgets.ButtonText(foot, "PhobosRadioPapers_IntoChosen".Translate(ticked.Count.Named("COUNT")), active: any) && any)
        {
            JointPapers.PutTogether(ticked.ToList(), folder);
            ticked.Clear();
            changed = true;
        }
        if (!any) TooltipHandler.TipRegion(foot, "PhobosRadioPapers_TickAndChoose".Translate());
        Widgets.EndGroup();
        return changed;
    }

    bool Paper(Rect row, JointPaper paper, PaperFolder? goesTo)
    {
        Widgets.DrawHighlightIfMouseover(row);
        bool tick = ticked.Contains(paper), was = tick;
        // The game's own painting (Radio 0.219.0): press on one box and go over the others to tick or untick them too.
        Widgets.Checkbox(new Vector2(6f, row.y + 8f), ref tick, 24f, paintable: true);
        if (tick != was && !ticked.Remove(paper)) ticked.Add(paper);
        var words = new Rect(38f, row.y, row.width - 38f, row.height);
        Line(words, paper, goesTo == null ? null : "PhobosRadioPapers_GoesTo".Translate(goesTo.RenamableLabel.Named("FOLDER")).Resolve());
        bool dropped = false;
        if (goesTo != null)
        {
            var cancel = new Rect(row.xMax - 24f, row.y + 10f, 20f, 20f);
            TooltipHandler.TipRegion(cancel, "PhobosRadioPapers_NoNeed".Translate());
            if (Widgets.ButtonImage(cancel, TexButton.CloseXSmall))
            {
                JointPapers.NotWanted(paper);
                dropped = true;
            }
        }
        if (Widgets.ButtonInvisible(words)) Dialog_JointPaper.Open(paper);
        return dropped;
    }

    /// <summary>A paper's title, and under it what it is, with a mark for one whose start is unused.</summary>
    static void Line(Rect rect, JointPaper paper, string? instead)
    {
        bool start = !paper.StartSpent;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, rect.y + 1f, rect.width - 28f, 22f), paper.Title.Truncate(rect.width - 30f));
        string what = instead ?? "PhobosRadioPapers_Line".Translate(JointPapers.StageText(paper.Stage).Named("STAGE"), (paper.Field?.label ?? "PhobosRadioPapers_General".Translate().Resolve()).Named("FIELD"),
            paper.TownAuthor.Named("TOWNAUTHOR")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, instead != null ? PhobosWidgets.Caution : Soft)) Widgets.Label(new Rect(rect.x, rect.y + 21f, rect.width - 28f, 18f), what.Truncate(rect.width - 30f));
        if (start) PhobosRows.Edge(new Rect(rect.x - 4f, rect.y + 4f, 4f, rect.height - 8f), PhobosWidgets.Good);
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, paper.FlavorUI + "\n\n" + JointPapers.StartText(paper) + "\n\n" + "PhobosRadioPapers_ClickToOpen".Translate().Resolve());
    }

    bool Folders(Rect rect)
    {
        bool changed = false;
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, JointResearchDefOf.PhobosRadio_PaperFolder.uiIcon, "PhobosRadioPapers_SectionFolders".Translate(), folders.Count.ToString());
        if (folders.Count == 0 && folder == null)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(6f, y + 4f, rect.width - 12f, 60f), "PhobosRadioPapers_NoFolders".Translate());
            Widgets.EndGroup();
            return false;
        }
        float listHigh = Mathf.Min(folders.Count * FolderHeight + 2f, rect.height * 0.35f);
        var outer = new Rect(0f, y, rect.width, listHigh);
        var view = new Rect(0f, 0f, rect.width - 16f, folders.Count * FolderHeight);
        Widgets.BeginScrollView(outer, ref foldersScroll, view);
        for (int i = 0; i < folders.Count; i++)
        {
            PaperFolder each = folders[i];
            var row = new Rect(0f, i * FolderHeight, view.width, FolderHeight - 2f);
            if (each == folder) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            PhobosRows.Edge(row, Manila);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(12f, row.y, row.width - 80f, row.height), each.RenamableLabel.Truncate(row.width - 84f));
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, Soft)) Widgets.Label(new Rect(row.xMax - 66f, row.y, 60f, row.height), each.Papers.Count + " / " + each.Holds);
            if (!Widgets.ButtonInvisible(row)) continue;
            folder = each;
            insideScroll = Vector2.zero;
        }
        Widgets.EndScrollView();
        y = outer.yMax + 8f;
        if (folder is { Destroyed: false } chosen) changed = Inside(new Rect(0f, y, rect.width, rect.height - y), chosen);
        Widgets.EndGroup();
        return changed;
    }

    /// <summary>What is in the folder chosen.</summary>
    bool Inside(Rect rect, PaperFolder chosen)
    {
        bool changed = false, here = JointPapers.InPlace(chosen);
        Widgets.BeginGroup(rect);
        float y = PhobosRows.SectionBar(0f, rect.width, null, chosen.RenamableLabel.CapitalizeFirst().Truncate(rect.width - 70f), chosen.Papers.Count.ToString());
        if (!here) y += PhobosWidgets.WrappedLine(6f, y, rect.width - 12f, "PhobosRadioPapers_InHand".Translate()) + 4f;
        else if (chosen.Wanted.Count > 0) y += PhobosWidgets.WrappedLine(6f, y, rect.width - 12f, "PhobosRadioPapers_ToBring".Translate(chosen.Wanted.Count.Named("COUNT"))) + 4f;
        var outer = new Rect(0f, y, rect.width, rect.height - y - ButtonHeight - 8f);
        var view = new Rect(0f, 0f, rect.width - 16f, chosen.Papers.Count * RowHeight);
        JointPaper? takeOut = null;
        Widgets.BeginScrollView(outer, ref insideScroll, view);
        for (int i = 0; i < chosen.Papers.Count; i++)
        {
            JointPaper paper = chosen.Papers[i];
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight - 2f);
            if (row.yMax < insideScroll.y || row.y > insideScroll.y + outer.height) continue;
            Widgets.DrawHighlightIfMouseover(row);
            var words = new Rect(8f, row.y, row.width - 98f, row.height);
            Line(words, paper, null);
            if (Widgets.ButtonInvisible(words)) Dialog_JointPaper.Open(paper);
            if (Widgets.ButtonText(new Rect(row.xMax - 86f, row.y + 7f, 84f, 26f), "PhobosRadioPapers_TakeOut".Translate(), active: here) && here) takeOut = paper;
        }
        Widgets.EndScrollView();
        float third = (rect.width - 16f) / 3f;
        var button = new Rect(0f, rect.height - ButtonHeight, third, ButtonHeight);
        if (Widgets.ButtonText(button, "PhobosRadioPapers_Rename".Translate())) Find.WindowStack.Add(new Dialog_RenameFolder(chosen));
        button.x += third + 8f;
        List<PaperFolder> others = folders.Where(each => each != chosen && JointPapers.InPlace(each)).ToList();
        bool pour = here && others.Count > 0;
        if (Widgets.ButtonText(button, "PhobosRadioPapers_Pour".Translate(), active: pour) && pour)
            Find.WindowStack.Add(new FloatMenu(others.Select(other => new FloatMenuOption(other.LabelCap, () =>
            {
                folder = JointPapers.PutTogether(chosen.Papers.ToList(), other) ?? folder;
                Read();
            })).ToList()));
        TooltipHandler.TipRegion(button, "PhobosRadioPapers_PourTip".Translate());
        button.x += third + 8f;
        if (Widgets.ButtonText(button, "PhobosRadioPapers_TakeAll".Translate(), active: here) && here)
        {
            JointPapers.TakeOut(chosen, chosen.Papers.ToList());
            changed = true;
        }
        Widgets.EndGroup();
        if (takeOut == null) return changed;
        JointPapers.TakeOut(chosen, new List<JointPaper> { takeOut });
        return true;
    }
}

public class Dialog_RenameFolder : Dialog_Rename<PaperFolder>
{
    public Dialog_RenameFolder(PaperFolder folder) : base(folder) { }

    protected override int MaxNameLength => 60;
    /// <summary>An empty name gives it back its own.</summary>
    protected override AcceptanceReport NameIsValid(string name) => true;
}

/// <summary>The button that opens the papers of a home: on a paper, on a folder and on a bookcase with either.</summary>
public static class PapersGizmo
{
    public static Gizmo? For(Map? map, Book? from) => map is not { IsPlayerHome: true } ? null : new Command_Action
    {
        defaultLabel = "PhobosRadioPapers_Gizmo".Translate(),
        defaultDesc = "PhobosRadioPapers_GizmoDesc".Translate(),
        icon = JointResearchDefOf.PhobosRadio_PaperFolder.uiIcon,
        defaultIconColor = JointResearchDefOf.PhobosRadio_PaperFolder.uiIconColor,
        action = () => Window_PapersAndFolders.Open(map, from),
    };
}

/// <summary>Puts that button on a bookcase that holds a paper or a folder. Saves nothing and never ticks.</summary>
public class CompPhobosPaperShelf : ThingComp
{
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent is not Building_Bookcase { Faction.IsPlayer: true } shelf) yield break;
        foreach (Book book in shelf.HeldBooks)
        {
            if (book is not (JointPaper or PaperFolder)) continue;
            if (PapersGizmo.For(shelf.Map, book as PaperFolder) is { } gizmo) yield return gizmo;
            yield break;
        }
    }
}

/// <summary>Gives every kind of bookcase the button, the game's and other mods' alike, by its class.</summary>
[StaticConstructorOnStartup]
public static class PaperShelfStartup
{
    static PaperShelfStartup()
    {
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.thingClass == null || !typeof(Building_Bookcase).IsAssignableFrom(def.thingClass) || def.comps.Exists(comp => comp.compClass == typeof(CompPhobosPaperShelf))) continue;
            var button = new CompProperties { compClass = typeof(CompPhobosPaperShelf) };
            def.comps.Add(button);
            button.ResolveReferences(def);
        }
    }
}

/// <summary>
/// One paper not in a folder, in the papers and folders window's list (<see cref="Window_PapersAndFolders.PapersList"/>). Public so that another mod can add an order
/// or a filter to that list (<see cref="PhobosLists"/>).
/// </summary>
public sealed class PaperRow
{
    public PaperRow(JointPaper paper, string place, PaperFolder? goesTo)
    {
        (Paper, Place, GoesTo) = (paper, place, goesTo);
        Project = paper.ProjectLabel ?? "";
        Field = paper.Field?.label ?? "PhobosRadioPapers_General".Translate().Resolve();
    }

    /// <summary>The paper.</summary>
    public JointPaper Paper { get; }

    /// <summary>Where it is: the shelf's name, or that it lies about.</summary>
    public string Place { get; }

    /// <summary>The folder somebody is to put it in, or null.</summary>
    public PaperFolder? GoesTo { get; }

    /// <summary>The project it is about, by name.</summary>
    public string Project { get; }

    /// <summary>Its field, by name; "general" where it has none.</summary>
    public string Field { get; }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>
/// A joint paper's title and summary (Radio 0.161.0; docs/development/radio-data-links.md, DL68): put together by the game's grammar from a rule pack in XML, and fed
/// what the paper is about and what its figure shows. Written once and kept as written.
/// <para>Cost: two runs of the grammar a paper.</para>
/// </summary>
public static class JointPaperWords
{
    public static (string Title, string Summary) Write(JointPaper paper)
    {
        Rand.PushState(paper.Seed);
        try
        {
            GrammarRequest request = default;
            request.Includes.Add(JointResearchDefOf.PhobosRadio_JointPaperWords);
            void Fact(string name, string? text)
            {
                if (!text.NullOrEmpty()) request.Rules.Add(new Rule_String(name, text));
            }
            void Says(string name, bool is_) => request.Constants[name] = is_ ? "true" : "false";
            string? thing = JointLetters.ThingOf(DefDatabase<ResearchProjectDef>.GetNamedSilentFail(paper.ProjectName));
            Fact("project", paper.ProjectLabel);
            Fact("field", paper.Field?.label);
            Fact("thing", thing);
            Fact("home", paper.Home);
            Fact("town", paper.Town);
            Fact("colonist", paper.HomeAuthor);
            Fact("researcher", paper.TownAuthor);
            Fact("measure", paper.Measure);
            Fact("against", paper.Against);
            request.Constants["stage"] = ((int)paper.Stage).ToString();
            request.Constants["shape"] = JointFigureRule.Shape(paper.Seed).ToString();
            Says("hasThing", thing != null);
            Says("hasField", paper.Field != null);
            return (GenText.CapitalizeAsTitle(GrammarResolver.Resolve("r_title", request, "PhobosRadio joint paper")).StripTags(),
                GrammarResolver.Resolve("r_summary", request, "PhobosRadio joint paper").Trim());
        }
        finally
        {
            Rand.PopState();
        }
    }
}

/// <summary>
/// The papers of joint research and the folders they are kept in (Radio 0.161.0; docs/development/radio-data-links.md, DL68 and DL81). Three are written through a
/// project's run, each printed at the station; a colony may then keep them on a shelf, or several together in a folder, whole.
/// <para>Cost: nothing on its own. A home's papers are looked up while their window is open; a colonist looking for hauling reads one count, and the folders that wait
/// for papers.</para>
/// </summary>
public static class JointPapers
{
    /// <summary>Which papers each project has had, by its name in code: each is written once a game, however often the project is shared or let go.</summary>
    static Dictionary<string, int> written = new();
    static bool storageTaught;
    /// <summary>Folders that papers are to be brought to. Not saved: each says so itself when it is loaded.</summary>
    static readonly List<PaperFolder> waiting = new();

    public static void Clear()
    {
        written = new Dictionary<string, int>();
        storageTaught = false;
        waiting.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref written, "PhobosJointPapersWritten", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref storageTaught, "PhobosJointPapersTaught");
        written ??= new Dictionary<string, int>();
    }

    /// <summary>
    /// Reading policies and storage set up before these existed leave them out, so nobody would shelve a paper or pick one up: once a game, whatever allows all three
    /// of the game's plain books allows papers and folders too. The player's own changes after that stand.
    /// </summary>
    public static void TeachStorage()
    {
        if (storageTaught) return;
        storageTaught = true;
        static void Teach(ThingFilter? allows)
        {
            if (allows == null || !allows.Allows(ThingDefOf.TextBook) || !allows.Allows(ThingDefOf.Schematic) || !allows.Allows(ThingDefOf.Novel)) return;
            allows.SetAllow(JointResearchDefOf.PhobosRadio_JointPaper, true);
            allows.SetAllow(JointResearchDefOf.PhobosRadio_PaperFolder, true);
        }
        foreach (ReadingPolicy policy in Current.Game?.readingPolicyDatabase?.AllReadingPolicies ?? new List<ReadingPolicy>()) Teach(policy.defFilter);
        foreach (Map map in Find.Maps)
            foreach (IHaulDestination place in map.haulDestinationManager.AllHaulDestinationsListForReading) Teach(place.GetStoreSettings()?.filter);
    }

    // ---- Writing them ----

    /// <summary>A project has gained a town's notes: whichever of its first two papers it has come far enough for is written.</summary>
    internal static void AfterNotes(JointPartner partner, ResearchProjectDef project, Pawn reader, Map home)
    {
        float part = Find.ResearchManager.GetProgress(project) / Math.Max(1f, project.Cost);
        if (part >= RadioRulesDef.Current.jointPaperFindingsAt) Write(partner, project, JointPaperStage.Findings, reader, home);
        if (part >= RadioRulesDef.Current.jointPaperMethodAt) Write(partner, project, JointPaperStage.Method, reader, home);
    }

    /// <summary>The last paper, with the town's last word on a finished project. Whether one came.</summary>
    internal static bool Results(JointPartner partner, ResearchProjectDef project, Map home) => Write(partner, project, JointPaperStage.Results, null, home);

    static bool Write(JointPartner partner, ResearchProjectDef project, JointPaperStage stage, Pawn? reader, Map home)
    {
        int mark = 1 << (int)stage, had = written.GetValueOrDefault(project.defName);
        if ((had & mark) != 0 || AuthorOf(partner.lastColonist, reader, home) is not { } author) return false;
        written[project.defName] = had | mark;
        JointPaper paper = Make(project, stage, author, home, partner.town, partner.faction, partner.townName, partner.researcher, Gen.HashCombineInt(partner.id * 8 + (int)stage, project.shortHash));
        HomePrinting.Wait(JointResearchDefOf.PhobosRadio_MailResearch, paper, home, partner.townName,
            "PhobosRadioPapers_Written".Translate(author.LabelShort.Named("PAWN"), partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), paper.Title.Named("TITLE")).Resolve());
        if (Seen.Wants("radio.joint-paper-written", null, stage.ToString())) Seen.Note("radio.joint-paper-written", null, paper.Title + ", " + partner.townName, stage.ToString());
        return true;
    }

    /// <summary>Who signs for the colony: whoever did most of the work last sent, else whoever read the notes in, else the home's best researcher.</summary>
    static Pawn? AuthorOf(string name, Pawn? reader, Map home) =>
        (name.Length == 0 ? null : PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.FirstOrDefault(pawn => pawn.LabelShort == name)) ?? reader
        ?? home.mapPawns.FreeColonists.Where(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)).OrderByDescending(pawn => pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0).FirstOrDefault();

    static JointPaper Make(ResearchProjectDef project, JointPaperStage stage, Pawn author, Map home, Settlement? town, Faction? faction, string townName, string researcher, int seed) =>
        JointPaper.Make(new JointPaperFacts(stage, project.defName, project.label ?? project.defName, JointFields.Of(project), home.Parent.Label, author.Name?.ToStringFull ?? author.LabelShort, author.ThingID,
            townName, researcher, faction?.Name ?? "", faction?.def.techLevel ?? TechLevel.Industrial, faction?.Color ?? Color.gray, faction?.def.HasRoyalTitles ?? false, Find.TickManager.TicksAbs,
            Gen.HashCombineInt(seed, Find.World.info.Seed)));

    /// <summary>It has been printed: a good moment for the colonist whose name is on it.</summary>
    internal static void Printed(JointPaper paper)
    {
        if (PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.FirstOrDefault(pawn => pawn.ThingID == paper.HomeAuthorId) is { needs.mood.thoughts.memories: { } memories } author)
        {
            memories.TryGainMemory(JointResearchDefOf.PhobosRadio_NameOnPaper);
            if (Seen.Wants("radio.joint-paper-printed", author)) Seen.Note("radio.joint-paper-printed", author, paper.Title);
        }
    }

    // ---- What there is at a home ----

    /// <summary>The shelf a book stands on; null when it lies about or is carried.</summary>
    public static Building_Bookcase? ShelfOf(Thing book) => book.ParentHolder as Building_Bookcase;

    /// <summary>Whether a book is where it can be taken from: lying on the map or on a shelf, and not in anybody's hands.</summary>
    public static bool InPlace(Thing? book) => book is { Destroyed: false } && (book.Spawned || ShelfOf(book) is { Spawned: true });

    /// <summary>The same for a paper, which may also be in a folder that is.</summary>
    static bool Reachable(JointPaper? paper) => InPlace(paper) || paper is { Destroyed: false, ParentHolder: PaperFolder folder } && InPlace(folder);

    static IEnumerable<T> At<T>(Map map, ThingDef def) where T : Book =>
        map.listerThings.ThingsOfDef(def).OfType<T>().Concat(map.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(shelf => shelf.HeldBooks).OfType<T>()).Where(book => !book.Fogged());

    /// <summary>The papers at a home that are in no folder: on its shelves, or lying about.</summary>
    public static List<JointPaper> Papers(Map map) => At<JointPaper>(map, JointResearchDefOf.PhobosRadio_JointPaper).ToList();

    /// <summary>The folders at a home. One found empty, as when a save was made just as its last paper was carried off, is cleared away.</summary>
    public static List<PaperFolder> Folders(Map map)
    {
        List<PaperFolder> folders = At<PaperFolder>(map, JointResearchDefOf.PhobosRadio_PaperFolder).ToList();
        foreach (PaperFolder folder in folders) Tidy(folder);
        folders.RemoveAll(folder => folder.Destroyed);
        return folders;
    }

    /// <summary>The folder a paper is to be brought to; null with none.</summary>
    public static PaperFolder? WaitedForBy(JointPaper paper)
    {
        foreach (PaperFolder folder in waiting)
            if (folder.Wanted.Contains(paper)) return folder;
        return null;
    }

    // ---- Putting together, and taking out ----

    static bool Together(Thing one, Thing other) =>
        ShelfOf(one) is { } shelf && ShelfOf(other) == shelf || one.MapHeld == other.MapHeld && one.PositionHeld.InHorDistOf(other.PositionHeld, RadioRulesDef.Current.paperReachCells);

    /// <summary>Puts a book on a shelf if it has room and takes such things, else on the ground there.</summary>
    static void Place(Book book, Building_Bookcase? shelf, IntVec3 cell, Map map)
    {
        if (shelf is { Spawned: true } && shelf.Accepts(book) && shelf.GetDirectlyHeldThings().TryAdd(book)) return;
        GenPlace.TryPlaceThing(book, cell, map, ThingPlaceMode.Near);
    }

    static void LiftOut(Thing book)
    {
        if (book.Spawned) book.DeSpawn();
        else book.holdingOwner?.Remove(book);
    }

    /// <summary>
    /// Puts papers in a folder, a new one when none is given: those that are together with it at once, and the others when somebody has brought them. A new folder is
    /// where most of them are.
    /// </summary>
    public static PaperFolder? PutTogether(List<JointPaper> papers, PaperFolder? into)
    {
        List<JointPaper> left = papers.Where(Reachable).ToList();
        if (into != null && !InPlace(into) || into == null && left.Count < 2 || left.Count == 0)
        {
            Messages.Message("PhobosRadioPapers_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        PaperFolder folder = into ?? Begin(left);
        int before = folder.Papers.Count, later = 0, noRoom = 0;
        foreach (JointPaper paper in left)
        {
            if (paper.ParentHolder == folder) continue;
            if (folder.RoomLeft <= 0 && !folder.Wanted.Contains(paper)) noRoom++;
            else if (Together(paper, folder)) Move(paper, folder);
            else if (!folder.Wanted.Contains(paper))
            {
                foreach (PaperFolder other in waiting) other.Wanted.Remove(paper);
                folder.Wanted.Add(paper);
                Waits(folder);
                later++;
            }
        }
        int now = into == null ? folder.Papers.Count : folder.Papers.Count - before;
        NamedArgument name = folder.RenamableLabel.Named("FOLDER");
        string text = "PhobosRadioPapers_Put".Translate(now.Named("COUNT"), name).Resolve();
        if (later > 0) text += " " + "PhobosRadioPapers_ToBring".Translate(later.Named("COUNT")).Resolve();
        if (noRoom > 0) text += " " + "PhobosRadioPapers_NoRoom".Translate(noRoom.Named("COUNT"), folder.Holds.Named("ROOM")).Resolve();
        Messages.Message(text, folder, noRoom > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, historical: false);
        if (now > 0 && Seen.Wants("radio.joint-folder", folder)) Seen.Note("radio.joint-folder", folder, folder.Title, null, new[] { new KeyValuePair<string, double>("papers", folder.Papers.Count) });
        return folder;
    }

    /// <summary>A new folder with the first paper in it, in that paper's own place.</summary>
    static PaperFolder Begin(List<JointPaper> papers)
    {
        JointPaper first = papers.MaxBy(paper => papers.Count(other => Together(paper, other)))!;
        (Map map, IntVec3 cell, Building_Bookcase? shelf) = (first.MapHeld, first.PositionHeld, ShelfOf(first));
        var folder = (PaperFolder)ThingMaker.MakeThing(JointResearchDefOf.PhobosRadio_PaperFolder);
        LiftOut(first);
        folder.GetDirectlyHeldThings().TryAdd(first, canMergeWithExistingStacks: false);
        Place(folder, shelf, cell, map);
        return folder;
    }

    static void Move(JointPaper paper, PaperFolder folder)
    {
        var from = paper.ParentHolder as PaperFolder;
        LiftOut(paper);
        folder.GetDirectlyHeldThings().TryAdd(paper, canMergeWithExistingStacks: false);
        Tidy(from);
    }

    /// <summary>A folder with nothing left in it is gone, with whatever was still to be brought to it.</summary>
    internal static void Tidy(PaperFolder? folder)
    {
        if (folder is not { Destroyed: false, Papers.Count: 0 }) return;
        waiting.Remove(folder);
        folder.Destroy();
    }

    /// <summary>Takes papers out of a folder, back to its shelf while there is room and else beside it.</summary>
    public static void TakeOut(PaperFolder folder, List<JointPaper> papers)
    {
        if (!InPlace(folder) || folder.MapHeld is not { } map)
        {
            Messages.Message("PhobosRadioPapers_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        (IntVec3 cell, Building_Bookcase? shelf) = (folder.PositionHeld, ShelfOf(folder));
        List<JointPaper> out_ = papers.Where(paper => paper.ParentHolder == folder).ToList();
        foreach (JointPaper paper in out_) LiftOut(paper);
        // The folder goes first, if it is empty, so that its place on the shelf is free for a paper.
        Tidy(folder);
        foreach (JointPaper paper in out_) Place(paper, shelf, cell, map);
        if (out_.Count > 0 && Seen.Wants("radio.joint-paper-out")) Seen.Note("radio.joint-paper-out", null, folder.Title, null, new[] { new KeyValuePair<string, double>("papers", out_.Count) });
    }

    // ---- Papers to be brought ----

    /// <summary>A folder has papers on their way to it.</summary>
    internal static void Waits(PaperFolder folder)
    {
        if (!waiting.Contains(folder)) waiting.Add(folder);
    }

    /// <summary>A paper need not be brought after all.</summary>
    public static void NotWanted(JointPaper paper)
    {
        foreach (PaperFolder folder in waiting) folder.Wanted.Remove(paper);
    }

    public static bool AnyWaiting => waiting.Count > 0;

    /// <summary>Every paper on a map that is to be brought to a folder there, with the folder. What can no longer be brought is let go.</summary>
    public static IEnumerable<(JointPaper Paper, PaperFolder Folder)> ToBring(Map map)
    {
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            PaperFolder folder = waiting[i];
            folder.Wanted.RemoveAll(paper => paper is not { Destroyed: false } || paper.MapHeld != folder.MapHeld && paper.MapHeld != null);
            if (folder.Destroyed || folder.Wanted.Count == 0)
            {
                waiting.RemoveAt(i);
                continue;
            }
            if (folder.MapHeld != map || !InPlace(folder)) continue;
            foreach (JointPaper paper in folder.Wanted)
                if (Reachable(paper)) yield return (paper, folder);
        }
    }

    /// <summary>A colonist has brought a paper to its folder.</summary>
    internal static bool Brought(Pawn pawn, JointPaper paper, PaperFolder folder)
    {
        if (!InPlace(folder) || pawn.carryTracker.CarriedThing != paper || folder.Papers.Count >= folder.Holds) return false;
        if (!pawn.carryTracker.innerContainer.TryTransferToContainer(paper, folder.GetDirectlyHeldThings(), canMergeWithExistingStacks: false)) return false;
        if (Seen.Wants("radio.joint-paper-brought", pawn)) Seen.Note("radio.joint-paper-brought", pawn, paper.Title);
        return true;
    }

    // ---- Words ----

    public static string StageText(JointPaperStage stage) => ("PhobosRadioPapers_Stage" + stage).Translate().Resolve();

    /// <summary>What the start a paper gives is worth, and whether it has been used.</summary>
    public static string StartText(JointPaper paper, float part) =>
        paper.StartSpent ? "PhobosRadioPapers_StartSpent".Translate().Resolve()
        : (paper.Field == null ? "PhobosRadioPapers_StartGeneral" : "PhobosRadioPapers_Start").Translate(part.ToString("P0").Named("PART"), (paper.Field?.label ?? "").Named("FIELD"),
            paper.ProjectLabel.Named("PROJECT")).Resolve();

    public static string StartText(JointPaper paper) => paper.BookComp.TryGetDoer(out JointPaperDoer doer) ? StartText(paper, doer.Props.startPart) : "";

    // ---- Testing ----

    /// <summary>For testing: a paper of each stage on a few projects, as if written with the first friendly town, beside a cell.</summary>
    internal static string Samples(Map map, IntVec3 cell)
    {
        Settlement? town = Find.WorldObjects.Settlements.Where(each => each.Faction is { IsPlayer: false }).RandomElementWithFallback();
        Pawn? author = map.mapPawns.FreeColonistsSpawned.RandomElementWithFallback();
        List<ResearchProjectDef> projects = DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(project => project.baseCost > 0f && project.knowledgeCategory == null).InRandomOrder().Take(3).ToList();
        if (town == null || author == null || projects.Count == 0) return "No town, colonist or project to make a paper of.";
        var text = new StringBuilder();
        foreach (ResearchProjectDef project in projects)
            foreach (JointPaperStage stage in Enum.GetValues(typeof(JointPaperStage)))
            {
                JointPaper paper = Make(project, stage, author, map, town, town.Faction, town.Label, JointResearchers.Of(town).Name, Rand.Int);
                GenPlace.TryPlaceThing(paper, cell, map, ThingPlaceMode.Near);
                text.AppendLine("--- " + paper.Title).AppendLine(paper.FlavorUI).AppendLine();
            }
        return text.ToString();
    }
}

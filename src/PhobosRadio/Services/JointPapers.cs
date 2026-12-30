using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Identity;
using Phobos.Framework;
using Phobos.Framework.Items;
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
            request.Includes.Add(paper.Kind?.words ?? JointResearchDefOf.PhobosRadio_JointPaperWords);
            var facts = new HashSet<string>();
            void Fact(string name, string? text)
            {
                if (!text.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, text));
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
            Fact("counted", paper.Real?.counted);
            LeftOpen? left = PaperPromises.Question(paper.QuestionId);
            Fact("where", left == null ? null : PaperPromises.Words(left.question, left.limit));
            string helped = JointThanks.Words(paper.Thanked, paper.Town);
            Fact("helped", helped);
            request.Constants["stage"] = (paper.Kind?.stage ?? 0).ToString();
            request.Constants["kind"] = paper.Kind?.defName ?? "";
            request.Constants["shape"] = paper.Shape.ToString();
            Says("real", paper.Real != null);
            Says("hasQuestion", left != null);
            Says("hasHelp", helped.Length > 0);
            Says("met", paper.AuthorsMet);
            Says("hasThing", thing != null);
            Says("hasField", paper.Field != null);
            if (paper.Kind is { } kind) OthersCode.Run(kind, () => kind.Worker.Tell(paper, new LetterTold(Fact, (name, value) => request.Constants.TryAdd(name, value))));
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
/// project's run (<see cref="JointPaperKindDef"/>; a mod may add kinds), each printed at the station; a colony may then keep them on a shelf, or several together in a folder, whole.
/// <para>Cost: nothing on its own. A home's papers are looked up while their window is open; a colonist looking for hauling reads one count, and the folders that wait
/// for papers.</para>
/// </summary>
public static class JointPapers
{
    /// <summary>Which papers each project has had (<see cref="OldKindsRule.Mark"/>): each is written once a game, however often the project is shared or let go.</summary>
    static HashSet<string> written = new();
    static bool storageTaught;

    public static void Clear()
    {
        written = new HashSet<string>();
        storageTaught = false;
        PaperPromises.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref written, "PhobosJointPapersHad", LookMode.Value);
        Scribe_Values.Look(ref storageTaught, "PhobosJointPapersTaught");
        written ??= new HashSet<string>();
        PaperPromises.ExposeData();
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        // Before Radio 0.583.0: a number for each project, a bit for each of the three papers there were.
        Dictionary<string, int>? marks = null;
        Scribe_Collections.Look(ref marks, "PhobosJointPapersWritten", LookMode.Value, LookMode.Value);
        foreach ((string project, int had) in marks ?? new Dictionary<string, int>())
            foreach (string kind in OldKindsRule.Had(had)) written.Add(OldKindsRule.Mark(project, kind));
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

    /// <summary>A project has gained a town's notes: whichever papers it has come far enough for are written.</summary>
    internal static void AfterNotes(JointPartner partner, ResearchProjectDef project, Pawn reader, Map home)
    {
        float part = Find.ResearchManager.GetProgress(project) / Math.Max(1f, project.Cost);
        WriteDue(partner, project, part, last: false, reader, home);
    }

    /// <summary>The papers that come with the town's last word on a finished project. Whether any did.</summary>
    internal static bool LastWord(JointPartner partner, ResearchProjectDef project, Map home) => WriteDue(partner, project, 1f, last: true, null, home);

    static bool WriteDue(JointPartner partner, ResearchProjectDef project, float part, bool last, Pawn? reader, Map home)
    {
        bool any = false;
        foreach (JointPaperKindDef each in JointPaperKindDef.InOrder)
        {
            JointPaperKindDef kind = each;
            if (!Had(project, kind) && OthersCode.Ask(kind, () => kind.Worker.Due(partner, project, part, last), false)) any |= Write(partner, project, kind, reader, home);
        }
        return any;
    }

    /// <summary>Whether a project has had its paper of a kind already.</summary>
    public static bool Had(ResearchProjectDef project, JointPaperKindDef kind) => written.Contains(OldKindsRule.Mark(project.defName, kind.defName));

    /// <summary>Has a paper of a kind written with a town, once a game for each project, and printed at a home (open to other mods since Radio 0.583.0). False when there has been one, or nobody can sign it.</summary>
    public static bool Write(JointPartner partner, ResearchProjectDef project, JointPaperKindDef kind, Pawn? reader, Map home)
    {
        if (Had(project, kind) || AuthorOf(partner.lastColonist, reader, home) is not { } author) return false;
        written.Add(OldKindsRule.Mark(project.defName, kind.defName));
        JointPaper paper = Make(project, kind, author, home, partner.town, partner.faction, partner.townName, partner.researcher,
            Gen.HashCombineInt(Gen.HashCombineInt(partner.id, GenText.StableStringHash(kind.defName)), project.shortHash), paper => Fill(paper, partner, project, kind, home));
        if (PaperPromises.Question(paper.QuestionId) is { } left) left.paper = paper.Title;
        HomePrinting.Wait(JointResearchDefOf.PhobosRadio_MailResearch, paper, home, partner.townName,
            "PhobosRadioPapers_Written".Translate(author.LabelShort.Named("PAWN"), partner.researcher.Named("RESEARCHER"), partner.townName.Named("TOWN"), paper.Title.Named("TITLE")).Resolve());
        OthersCode.Run(kind, () => kind.Worker.Written(paper, partner, home));
        if (Seen.Wants("radio.joint-paper-written", null, kind.defName)) Seen.Note("radio.joint-paper-written", null, paper.Title + ", " + partner.townName, kind.defName);
        return true;
    }

    /// <summary>What a paper speaks of that is so (Radio 0.586.0): the town it can be asked for again from, its real figure where the game has one, its open question and whom it thanks.</summary>
    static void Fill(JointPaper paper, JointPartner partner, ResearchProjectDef project, JointPaperKindDef kind, Map home)
    {
        paper.PartnerId = partner.id;
        paper.Real = PaperFigures.For(paper.Field, home, paper.Seed);
        if (kind.leavesQuestion) paper.QuestionId = PaperPromises.Leave(paper.Field, partner, home, paper.Seed)?.id ?? 0;
        paper.AuthorsMet = JointThanks.WasThere(partner, paper.HomeAuthorId);
        if (kind.thanksHelpers) paper.Thanked = JointThanks.Take(partner, paper.HomeAuthorId);
        OthersCode.Run(kind, () => kind.Worker.Prepare(paper, partner, project, home));
    }

    /// <summary>Who signs for the colony: whoever did most of the work last sent, else whoever read the notes in, else the home's best researcher.</summary>
    static Pawn? AuthorOf(string name, Pawn? reader, Map home) =>
        (name.Length == 0 ? null : Persons.Once(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists).FirstOrDefault(pawn => pawn.LabelShort == name)) ?? reader
        ?? home.mapPawns.FreeColonists.Where(pawn => !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Research)).OrderByDescending(pawn => pawn.skills?.GetSkill(SkillDefOf.Intellectual).Level ?? 0).FirstOrDefault();

    static JointPaper Make(ResearchProjectDef project, JointPaperKindDef kind, Pawn author, Map home, Settlement? town, Faction? faction, string townName, string researcher, int seed,
        Action<JointPaper>? fill = null) =>
        JointPaper.Make(new JointPaperFacts(kind, project.defName, project.label ?? project.defName, JointFields.Of(project), home.Parent.Label, author.Name?.ToStringFull ?? author.LabelShort, PeopleById.Of(author),
            townName, researcher, faction?.Name ?? "", faction?.def.techLevel ?? TechLevel.Industrial, faction?.Color ?? Color.gray, faction?.def.HasRoyalTitles ?? false, Find.TickManager.TicksAbs,
            Gen.HashCombineInt(seed, Find.World.info.Seed)), fill);

    /// <summary>It has been printed: a good moment for the colonist whose name is on it, and for those it thanks. A copy of one that was lost is no news to them.</summary>
    internal static void Printed(JointPaper paper)
    {
        if (paper.Reprint) return;
        JointThanks.Printed(paper);
        if (PeopleById.Find(paper.HomeAuthorId) is { needs.mood.thoughts.memories: { } memories } author)
        {
            memories.TryGainMemory(JointResearchDefOf.PhobosRadio_NameOnPaper);
            if (Seen.Wants("radio.joint-paper-printed", author)) Seen.Note("radio.joint-paper-printed", author, paper.Title);
        }
    }

    // ---- What there is at a home ----

    /// <summary>The shelf a book stands on; null when it lies about or is carried.</summary>
    public static Building_Bookcase? ShelfOf(Thing book) => BookHolders.ShelfOf(book);

    /// <summary>Whether a book is where it can be taken from: lying on the map or on a shelf, and not in anybody's hands.</summary>
    public static bool InPlace(Thing? book) => BookHolders.InPlace(book);

    /// <summary>The papers at a home that are in no folder: on its shelves, or lying about.</summary>
    public static List<JointPaper> Papers(Map map) => BookHolders.At<JointPaper>(map, JointResearchDefOf.PhobosRadio_JointPaper).ToList();

    /// <summary>The folders at a home. One found empty, as when a save was made just as its last paper was carried off, is cleared away.</summary>
    public static List<PaperFolder> Folders(Map map)
    {
        List<PaperFolder> folders = BookHolders.At<PaperFolder>(map, JointResearchDefOf.PhobosRadio_PaperFolder).ToList();
        foreach (PaperFolder folder in folders) BookHolders.Tidy(folder);
        folders.RemoveAll(folder => folder.Destroyed);
        return folders;
    }

    /// <summary>The folder a paper is to be brought to; null with none.</summary>
    public static PaperFolder? WaitedForBy(JointPaper paper) => BookHolders.WaitedForBy(paper) as PaperFolder;

    // ---- Putting together, and taking out ----

    /// <summary>
    /// Puts papers in a folder, a new one when none is given: those that are together with it at once, and the others when somebody has brought them. A new folder is
    /// where most of them are. The doing is the Framework's, shared with every other book that holds books (Radio 0.221.0); the words are ours.
    /// </summary>
    public static PaperFolder? PutTogether(List<JointPaper> papers, PaperFolder? into)
    {
        BooksPut put = BookHolders.PutTogether(papers, into, static () => (PaperFolder)ThingMaker.MakeThing(JointResearchDefOf.PhobosRadio_PaperFolder), RadioRulesDef.Current.paperReachCells);
        if (put.Holder is not PaperFolder folder)
        {
            Messages.Message("PhobosRadioPapers_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        NamedArgument name = folder.RenamableLabel.Named("FOLDER");
        string text = "PhobosRadioPapers_Put".Translate(put.Now.Named("COUNT"), name).Resolve();
        if (put.Later > 0) text += " " + "PhobosRadioPapers_ToBring".Translate(put.Later.Named("COUNT")).Resolve();
        if (put.NoRoom > 0) text += " " + "PhobosRadioPapers_NoRoom".Translate(put.NoRoom.Named("COUNT"), folder.Holds.Named("ROOM")).Resolve();
        Messages.Message(text, folder, put.NoRoom > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, historical: false);
        if (put.Now > 0 && Seen.Wants("radio.joint-folder", folder)) Seen.Note("radio.joint-folder", folder, folder.Title, null, new[] { new KeyValuePair<string, double>("papers", folder.Papers.Count) });
        return folder;
    }

    /// <summary>Takes papers out of a folder, back to its shelf while there is room and else beside it.</summary>
    public static void TakeOut(PaperFolder folder, List<JointPaper> papers)
    {
        string title = folder.Title;
        int out_ = BookHolders.TakeOut(folder, papers);
        if (out_ < 0) Messages.Message("PhobosRadioPapers_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
        else if (out_ > 0 && Seen.Wants("radio.joint-paper-out")) Seen.Note("radio.joint-paper-out", null, title, null, new[] { new KeyValuePair<string, double>("papers", out_) });
    }

    /// <summary>A paper need not be brought after all.</summary>
    public static void NotWanted(JointPaper paper) => BookHolders.NotWanted(paper);

    // ---- Words ----

    /// <summary>What the start a paper gives is worth, and whether it has been used.</summary>
    public static string StartText(JointPaper paper, float part) =>
        paper.StartSpent ? "PhobosRadioPapers_StartSpent".Translate().Resolve()
        : (paper.Field == null ? "PhobosRadioPapers_StartGeneral" : "PhobosRadioPapers_Start").Translate(part.ToString("P0").Named("PART"), (paper.Field?.label ?? "").Named("FIELD"),
            paper.ProjectLabel.Named("PROJECT")).Resolve();

    public static string StartText(JointPaper paper) => paper.BookComp.TryGetDoer(out JointPaperDoer doer) ? StartText(paper, doer.Props.startPart) : "";

    // ---- Testing ----

    /// <summary>For testing: a paper of each kind on a few projects, as if written with the first friendly town, beside a cell.</summary>
    internal static string Samples(Map map, IntVec3 cell)
    {
        Settlement? town = Find.WorldObjects.Settlements.Where(each => each.Faction is { IsPlayer: false }).RandomElementWithFallback();
        Pawn? author = map.mapPawns.FreeColonistsSpawned.RandomElementWithFallback();
        List<ResearchProjectDef> projects = DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(project => project.baseCost > 0f && project.knowledgeCategory == null).InRandomOrder().Take(3).ToList();
        if (town == null || author == null || projects.Count == 0) return "No town, colonist or project to make a paper of.";
        var text = new StringBuilder();
        foreach (ResearchProjectDef project in projects)
            foreach (JointPaperKindDef kind in JointPaperKindDef.InOrder)
            {
                JointPaper paper = Make(project, kind, author, map, town, town.Faction, town.Label, JointResearchers.Of(town).Name, Rand.Int, paper =>
                {
                    paper.Real = PaperFigures.For(paper.Field, map, paper.Seed);
                    if (kind.thanksHelpers) paper.Thanked.Add(new JointHelp { id = PeopleById.Of(author), name = author.LabelShort, deed = (JointDeed)Rand.Range(0, 5), times = 1 });
                });
                GenPlace.TryPlaceThing(paper, cell, map, ThingPlaceMode.Near);
                text.AppendLine("--- " + paper.Title).AppendLine(paper.FlavorUI).AppendLine();
            }
        return text.ToString();
    }
}

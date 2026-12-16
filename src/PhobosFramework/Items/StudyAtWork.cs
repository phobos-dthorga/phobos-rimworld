using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Items;

/// <summary>
/// A book whose reading does work (Framework 0.684.0; the owner's report of 14 Dec 2026, that the joint research papers were never read as research): the game reads
/// every book only for recreation, so a book that gives something to the work in hand waits until somebody happens to choose it for fun. One that carries this is
/// also read as work, by whoever does that work type, while what it gives is of use now (its outcome parts say so). Reading for fun goes on as before.
/// <para>A book of a kind that can be read as different work, one by one (Framework 0.685.0: a recorded lesson goes by its skill), sets <see cref="byBook"/> and says
/// itself through <see cref="IPhobosStudyWork"/>.</para>
/// </summary>
public class PhobosStudiedAtWorkExtension : DefModExtension
{
    /// <summary>The work it is read as; Research when none is given. Not read with <see cref="byBook"/>.</summary>
    public WorkTypeDef? workType;
    /// <summary>Each book says which work it is read as, through <see cref="IPhobosStudyWork"/>; one that does not is read as none.</summary>
    public bool byBook;

    public WorkTypeDef WorkType => workType ?? WorkTypeDefOf.Research;
}

/// <summary>On a work giver of <see cref="WorkGiver_PhobosStudyBooks"/>: where the reading is done.</summary>
public class PhobosStudyPlaceExtension : DefModExtension
{
    /// <summary>The kind of thing to read at: research benches unless another is given.</summary>
    public ThingRequestGroup seats = ThingRequestGroup.ResearchBench;
    /// <summary>Whether the reader sits on the thing itself, as on a chair or a sofa, rather than at its place to work (Framework 0.685.0).</summary>
    public bool sitOn;
}

/// <summary>A book that can say how far through its useful reading a reader is, for the bar over the seat. Optional: without it the bar shows the sitting.</summary>
public interface IPhobosStudyProgress
{
    /// <summary>From 0 to 1.</summary>
    float StudyProgress(Pawn reader);
}

/// <summary>A book whose Def reads it as work <see cref="PhobosStudiedAtWorkExtension.byBook"/>: which work this one is read as, now (Framework 0.685.0).</summary>
public interface IPhobosStudyWork
{
    /// <summary>Asked when a colonist looks for that work, and through a sitting, which ends when the answer becomes no.</summary>
    bool StudiedAs(WorkTypeDef work);
}

/// <summary>
/// Which books are read as work, and which of them at a home are worth reading now.
/// <para>Cost: nothing with no Def carrying the extension. With some, a home's books of those Defs (lying about and on every shelf) are listed at most once every
/// 250 ticks, and sorted by work type as often; a colonist looking for that work then checks those few against themself.</para>
/// </summary>
public static class StudyAtWork
{
    /// <summary>How long a list of a home's books is used before it is made again.</summary>
    const int ListTicks = 250;
    /// <summary>
    /// How long a reader waits after a sitting that ran its full length before sitting down to study again, so that a long lesson is read a sitting a day and the
    /// work it stands among still gets done (the owner's card of 14 Dec 2026, "First, one sitting a day").
    /// </summary>
    public const int RestTicks = GenDate.TicksPerDay;

    static List<ThingDef>? studied;
    static readonly Dictionary<WorkTypeDef, List<ThingDef>> defs = new();
    static readonly Dictionary<int, (int At, List<Book> Books)> listed = new();
    static readonly Dictionary<(int Map, WorkTypeDef Work), (int At, List<Book> Books)> sorted = new();
    /// <summary>Who has sat through a full sitting, until when. Not saved, as a cache: after a load a reader may sit down once more sooner.</summary>
    static readonly Dictionary<int, int> resting = new();
    static readonly PerGame game = new(static () =>
    {
        listed.Clear();
        sorted.Clear();
        resting.Clear();
    });

    // What is kept by Def is let go when the Defs load again, as after a change of language (G11); who is resting stays, by colonist.
    static StudyAtWork() => Defs.DefReloads.Cleared += static () =>
    {
        studied = null;
        studiedSet = null;
        shelves = null;
        defs.Clear();
        listed.Clear();
        sorted.Clear();
    };

    static PhobosStudiedAtWorkExtension? Of(ThingDef def) => def.GetModExtension<PhobosStudiedAtWorkExtension>();

    /// <summary>Every Def read as some work. Built once, after the Defs have loaded.</summary>
    static List<ThingDef> Studied => studied ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(def => Of(def) != null).ToList();

    static HashSet<ThingDef>? studiedSet;
    static List<ThingDef>? shelves;

    /// <summary>The same Defs, to test a shelved book against.</summary>
    static HashSet<ThingDef> StudiedSet => studiedSet ??= new HashSet<ThingDef>(Studied);

    /// <summary>Every kind of bookcase, the game's or a mod's. Built once, after the Defs have loaded, so a home's shelves are found by kind, not by a scan of the map.</summary>
    static List<ThingDef> Shelves => shelves ??= DefDatabase<ThingDef>.AllDefsListForReading
        .Where(static def => def.thingClass != null && typeof(Building_Bookcase).IsAssignableFrom(def.thingClass)).ToList();

    // The books found by one listing, so a book counted twice is kept once. Emptied at each listing; never saved.
    static readonly HashSet<Book> found = new();

    /// <summary>The Defs that may be read as this work: those read as it, and those whose books each say.</summary>
    public static IReadOnlyList<ThingDef> DefsFor(WorkTypeDef work)
    {
        if (!defs.TryGetValue(work, out List<ThingDef>? found))
            defs[work] = found = Studied.Where(def => Of(def) is { } of && (of.byBook || of.WorkType == work)).ToList();
        return found;
    }

    /// <summary>Whether this book is read as this work: by its Def, or by what it says itself.</summary>
    public static bool StudiedAs(Book book, WorkTypeDef work) =>
        Of(book.def) is { } of && (of.byBook ? book is IPhobosStudyWork says && says.StudiedAs(work) : of.WorkType == work);

    /// <summary>A home's books read as this work, wherever they lie or stand; those in another book's holder answer through it. Fogged ones are left out.</summary>
    public static List<Book> At(Map map, WorkTypeDef work)
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (sorted.TryGetValue((map.uniqueID, work), out var had) && now - had.At < ListTicks) return had.Books;
        if (!listed.TryGetValue(map.uniqueID, out var all) || now - all.At >= ListTicks)
        {
            // One look for the books lying about, by kind, and one over the shelves, keeping only the books read as work (fault-read of
            // 16 Dec 2026, G1): before, each kind of book scanned the whole map for bookcases and took every book on them, so a shelf's books
            // were listed once for each kind.
            var books = new List<Book>();
            found.Clear();
            foreach (ThingDef def in Studied)
                foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                    if (thing is Book book && !book.Fogged() && found.Add(book)) books.Add(book);
            HashSet<ThingDef> studiedDefs = StudiedSet;
            foreach (ThingDef def in Shelves)
                foreach (Thing thing in map.listerThings.ThingsOfDef(def))
                    if (thing is Building_Bookcase shelf)
                        foreach (Book book in shelf.HeldBooks)
                            if (studiedDefs.Contains(book.def) && !book.Fogged() && found.Add(book)) books.Add(book);
            found.Clear();
            listed[map.uniqueID] = all = (now, books);
        }
        List<Book> these = all.Books.Where(book => StudiedAs(book, work)).ToList();
        sorted[(map.uniqueID, work)] = (now, these);
        return these;
    }

    /// <summary>Whether reading it now would give something: one of its outcome parts says so, for this reader. A plain loop, as a sitting asks it often.</summary>
    public static bool GivesNow(Book book, Pawn reader)
    {
        if (book.BookComp?.Doers is not { } doers) return false;
        foreach (BookOutcomeDoer doer in doers)
            if (doer.DoesProvidesOutcome(reader)) return true;
        return false;
    }

    /// <summary>Whether this colonist may take it to read as this work: as the game's own reading asks, with the colonist's reading policy, and with something in it now.</summary>
    public static bool CanStudy(Book book, Pawn reader, WorkTypeDef work, bool forced) =>
        StudiedAs(book, work) && BookHolders.InPlace(book) && book.MapHeld == reader.Map && !book.IsForbiddenHeld(reader) && BookUtility.CanReadBook(book, reader, out _)
        && reader.reading?.CurrentPolicy?.defFilter.Allows(book) != false && GivesNow(book, reader) && reader.CanReserve(book, 1, -1, null, forced)
        && book.SpawnedParentOrMe is { } place && reader.CanReach(place, PathEndMode.ClosestTouch, Danger.Some);

    /// <summary>Whether this colonist sat through a full sitting less than a day ago.</summary>
    public static bool Resting(Pawn reader)
    {
        game.Check();
        return resting.TryGetValue(reader.thingIDNumber, out int until) && Find.TickManager.TicksGame < until;
    }

    /// <summary>A full sitting is over: no more study for this colonist for a while.</summary>
    public static void Rest(Pawn reader)
    {
        game.Check();
        resting[reader.thingIDNumber] = Find.TickManager.TicksGame + RestTicks;
    }

    /// <summary>
    /// The nearest place to read it at, and the cell the reader takes there: at a bench, its place to work, with the bench free; on a seat (<see
    /// cref="PhobosStudyPlaceExtension.sitOn"/>), a free cell of it, as the game's own reading picks a chair. Null with none.
    /// </summary>
    public static (Thing Seat, IntVec3 Cell)? SeatFor(Pawn reader, Thing near, PhobosStudyPlaceExtension? place, bool forced)
    {
        ThingRequestGroup seats = place?.seats ?? ThingRequestGroup.ResearchBench;
        if (place is not { sitOn: true })
            return GenClosest.ClosestThingReachable(near.PositionHeld, near.MapHeld, ThingRequest.ForGroup(seats), PathEndMode.InteractionCell, TraverseParms.For(reader), 9999f,
                seat => seat.def.hasInteractionCell && !seat.IsForbidden(reader) && reader.CanReserve(seat, 1, -1, null, forced) && reader.CanReserveSittableOrSpot(seat.InteractionCell, forced))
                is { } bench ? (bench, bench.InteractionCell) : null;
        Thing? found = GenClosest.ClosestThingReachable(near.PositionHeld, near.MapHeld, ThingRequest.ForGroup(seats), PathEndMode.OnCell, TraverseParms.For(reader), 9999f,
            seat => seat.def.building is { isSittable: true } && !seat.IsForbidden(reader) && seat.IsSociallyProper(reader) && !seat.IsBurning() && !seat.HostileTo(reader)
                && FreeCell(seat, reader, forced).IsValid);
        return found == null ? null : (found, FreeCell(found, reader, forced));
    }

    static IntVec3 FreeCell(Thing seat, Pawn reader, bool forced)
    {
        foreach (IntVec3 cell in seat.OccupiedRect())
            if (!cell.Fogged(seat.Map) && reader.CanReserveSittableOrSpot(cell, forced)) return cell;
        return IntVec3.Invalid;
    }
}

/// <summary>
/// Reading, as work, the books that are read as that work (<see cref="PhobosStudiedAtWorkExtension"/>): the nearest one worth reading now is taken to a bench or a
/// seat, read there and put away. Research work, above the game's own research, for D'thorga's research papers; the givers for every other work with skills are made
/// at start-up (<see cref="StudyGivers"/>).
/// <para>Cost: with no such book at a home, a list of none made at most every 250 ticks, as in <see cref="StudyAtWork"/>.</para>
/// </summary>
public class WorkGiver_PhobosStudyBooks : WorkGiver
{
    PhobosStudyPlaceExtension? Place => def.GetModExtension<PhobosStudyPlaceExtension>();

    public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
        pawn.Map is not { } map || StudyAtWork.DefsFor(def.workType).Count == 0 || !BookUtility.CanReadEver(pawn) || StudyAtWork.Resting(pawn) || StudyAtWork.At(map, def.workType).Count == 0;

    public override Job? NonScanJob(Pawn pawn)
    {
        if (ShouldSkip(pawn)) return null;
        // Nearest first; a reach check only for those taken in turn.
        foreach (Book book in StudyAtWork.At(pawn.Map, def.workType).OrderBy(each => each.PositionHeld.DistanceToSquared(pawn.Position)))
        {
            if (!StudyAtWork.CanStudy(book, pawn, def.workType, forced: false) || StudyAtWork.SeatFor(pawn, book, Place, forced: false) is not { } seat) continue;
            if (def.workType == WorkTypeDefOf.Research && !new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job()) return null;
            Job job = JobMaker.MakeJob(StudyAtWorkDefOf.Phobos_StudyBook, book, seat.Seat, seat.Cell);
            job.count = 1;
            // The game names the giver only on a job it scanned for; the sitting reads it to know which work it is.
            job.workGiverDef = def;
            return job;
        }
        return null;
    }
}

/// <summary>
/// Fetches the book, sits at the bench or on the seat with it and reads until what it gives is given, then puts it away as the game's own reading does. One reader to
/// a book, as a book is one pair of hands; what a book keeps of a reading (a research paper keeps how far it has been read, a lesson each reader's hours) lets the
/// next sitting go on from there.
/// </summary>
public class JobDriver_PhobosStudyBook : JobDriver
{
    /// <summary>The longest one sitting lasts, as the game's own research at a bench; a reader who sits through it rests from study for <see cref="StudyAtWork.RestTicks"/>.</summary>
    const int MostTicks = 4000;

    /// <summary>How often a sitting asks whether the book still gives something and is still read as this work (G13): once a game second.</summary>
    const int CheckTicks = 60;

    int ticks;
    // The room's reading bonus, kept for the sitting, as the reader does not move (G13): worked out again after a load, never saved. Below 0 until then.
    float bonus = -1f;
    // The ticks since the last check, worked out again from nought after a load: not saved.
    int sinceCheck;

    Book? Studied => job.GetTarget(TargetIndex.A).Thing as Book;
    Thing? Seat => job.GetTarget(TargetIndex.B).Thing;
    IntVec3 Cell => job.GetTarget(TargetIndex.C).Cell;
    /// <summary>At a bench's place to work, which the bench is reserved for; else on a seat, where only the cell is.</summary>
    bool AtBench => Seat is { def.hasInteractionCell: true } seat && seat.InteractionCell == Cell;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Studied is { } book && Seat is { } seat && pawn.Reserve(book, job, 1, 1, null, errorOnFailed) && (!AtBench || pawn.Reserve(seat, job, 1, -1, null, errorOnFailed))
        && pawn.ReserveSittableOrSpot(Cell, job, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        // Put away as the game's own reading does: to storage when done, dropped where it is when not.
        SetFinalizerJob(condition =>
        {
            if (Studied is not { } book || !pawn.IsCarryingThing(book)) return null;
            if (condition == JobCondition.Succeeded && HaulAIUtility.HaulToStorageJob(pawn, book, forced: false) is { } putAway) return putAway;
            pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
            return null;
        });
        this.FailOnDestroyedOrNull(TargetIndex.A);
        this.FailOnDespawnedNullOrForbidden(TargetIndex.B);
        this.FailOn(() => Studied is not { } book || !BookUtility.CanReadBook(book, pawn, out _));
        yield return JobDriver_PhobosFileBook.Walk("Phobos_GoToStudiedBook", () => Studied);
        // As the game's own reading job takes a book from a shelf.
        yield return Toils_Haul.StartCarryThing(TargetIndex.A, canTakeFromInventory: true);
        yield return Toils_Goto.GotoCell(TargetIndex.C, PathEndMode.OnCell);
        yield return Read();
    }

    /// <summary>Whether the book is still read as the work it was taken up for: one that says so itself may stop (a copy whose research is no longer in hand).</summary>
    bool StillThisWork(Book book) => job.workGiverDef?.workType is not { } work || StudyAtWork.StudiedAs(book, work);

    /// <summary>
    /// The skill the sitting trains of itself: Intellectual for research, as the game's own research at a bench does; none for any other work
    /// (fault-read of 16 Dec 2026, G5), as the game's own reading trains only through the book, and a lesson trains its own skill already.
    /// </summary>
    SkillDef? Trains => job.workGiverDef?.workType is not { } work || work == WorkTypeDefOf.Research ? SkillDefOf.Intellectual : null;

    /// <summary>The skill the sitting is shown as using: the one it trains, else the work's own (a Cooking lesson is Cooking).</summary>
    SkillDef ShownSkill => Trains ?? job.workGiverDef?.workType?.relevantSkills?.FirstOrDefault() ?? SkillDefOf.Intellectual;

    Toil Read()
    {
        Toil toil = ToilMaker.MakeToil("Phobos_StudyBook");
        toil.initAction = () =>
        {
            if (Studied is { } book) book.IsOpen = true;
            if (Seen.Wants("framework.study-at-work", pawn, Studied?.def.defName))
                Seen.Note("framework.study-at-work", pawn, Studied?.LabelShort + " at " + Seat?.LabelShort + ", " + job.workGiverDef?.workType?.defName, Studied?.def.defName);
        };
        toil.tickIntervalAction = delta =>
        {
            if (Studied is not { } book) return;
            if (Seat is { } seat) pawn.rotationTracker.FaceCell(AtBench ? seat.Position : Cell + seat.Rotation.FacingCell);
            if (bonus < 0f) bonus = BookUtility.GetReadingBonus(pawn);
            book.OnBookReadTick(pawn, delta, bonus);
            if (Trains is { } skill) pawn.skills?.Learn(skill, 0.1f * delta);
            pawn.GainComfortFromCellIfPossible(delta, chairsOnly: true);
            ticks += delta;
            sinceCheck += delta;
            // Done once it gives nothing more now, or is no longer read as this work, asked once a game second; a full sitting, and the reader rests
            // from study a while.
            bool check = sinceCheck >= CheckTicks;
            if (check) sinceCheck = 0;
            if (check && (!StudyAtWork.GivesNow(book, pawn) || !StillThisWork(book))) ReadyForNextToil();
            else if (ticks >= MostTicks)
            {
                StudyAtWork.Rest(pawn);
                ReadyForNextToil();
            }
        };
        toil.handlingFacing = true;
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.activeSkill = () => ShownSkill;
        toil.WithEffect(() => AtBench && Seat is Building_ResearchBench ? EffecterDefOf.Research : null, TargetIndex.B);
        toil.WithProgressBar(TargetIndex.B, () => Studied is IPhobosStudyProgress progress ? progress.StudyProgress(pawn) : (float)ticks / MostTicks);
        toil.AddFinishAction(() =>
        {
            if (Studied is { } book) book.IsOpen = false;
        });
        return toil;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ticks, "PhobosStudyTicks");
    }
}

/// <summary>
/// The work givers for reading books as work in every work type that uses a skill (Framework 0.685.0; the owner's card of 14 Dec 2026, "Recorded lessons too"): made
/// while the game makes its implied Defs, so every work type, the game's, a DLC's or another mod's, gets one, sorted with the type's own work before references are
/// resolved. Made only when some Def's books say which work they are read as (<see cref="PhobosStudiedAtWorkExtension.byBook"/>), and never where a giver of
/// <see cref="WorkGiver_PhobosStudyBooks"/> is already written in XML (Research's, at the bench). Each is read on a seat, a sitting a day (the owner's card of 14 Dec 2026,
/// "First, one sitting a day"; <see cref="StudyAtWork.RestTicks"/>), and sits at the bottom of its type, below all the type's own work (the owner's card of 16 Dec 2026,
/// study-giver-place: "At the bottom of each type"; fault-read G5), so a doctor tends a patient and a warden feeds a prisoner before reading up. The game sorts a type's
/// givers by <c>priorityInType</c>, highest first, so the bottom is one below the lowest given to that type when the Defs are made; a giver another mod makes later still,
/// lower than that, would sit below ours. Research's own XML giver keeps its place.
/// </summary>
public static class StudyGivers
{
    internal static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Study");

    internal static void Generate(bool hotReload)
    {
        if (!DefDatabase<ThingDef>.AllDefsListForReading.Any(def => def.GetModExtension<PhobosStudiedAtWorkExtension>() is { byBook: true })) return;
        var written = new HashSet<WorkTypeDef>(DefDatabase<WorkGiverDef>.AllDefsListForReading.Where(giver => giver.giverClass == typeof(WorkGiver_PhobosStudyBooks)).Select(giver => giver.workType));
        ModContentPack? ours = LoadedModManager.GetMod<FrameworkMod>()?.Content;
        List<PawnCapacityDef> needs = new[] { "Sight", "Manipulation" }.Select(name => DefDatabase<PawnCapacityDef>.GetNamedSilentFail(name)).Where(need => need != null).ToList();
        int made = 0;
        foreach (WorkTypeDef work in DefDatabase<WorkTypeDef>.AllDefsListForReading.ToList())
        {
            if (work.relevantSkills.NullOrEmpty() || written.Contains(work)) continue;
            int bottom = BottomOf(work);
            var giver = new WorkGiverDef
            {
                defName = "Phobos_StudyBooks" + work.defName + "Work",
                label = "PhobosStudy_GiverLabel".Translate((work.gerundLabel ?? work.label ?? work.defName).Named("WORK")).Resolve(),
                verb = "PhobosStudy_GiverVerb".Translate().Resolve(),
                gerund = "PhobosStudy_GiverGerund".Translate().Resolve(),
                giverClass = typeof(WorkGiver_PhobosStudyBooks),
                workType = work,
                priorityInType = bottom,
                requiredCapacities = new List<PawnCapacityDef>(needs),
                canBeDoneByMechs = false,
                modContentPack = ours,
                modExtensions = new List<DefModExtension> { new PhobosStudyPlaceExtension { seats = ThingRequestGroup.BuildingArtificial, sitOn = true } },
            };
            DefGenerator.AddImpliedDef(giver, hotReload);
            made++;
        }
        if (Logger.DebugEnabled) Logger.Debug("Made " + made + " work givers for reading books as work.");
    }

    /// <summary>The bottom of the work type's order now (<see cref="Rules.WorkGiverOrderRule.Bottom"/>), so a giver given it is tried last in the type.</summary>
    static int BottomOf(WorkTypeDef work) =>
        Rules.WorkGiverOrderRule.Bottom(DefDatabase<WorkGiverDef>.AllDefsListForReading.Where(giver => giver.workType == work).Select(giver => giver.priorityInType));
}

/// <summary>
/// Makes <see cref="StudyGivers"/>' work givers while the game makes its implied Defs (Framework 0.685.0), so they are in the Def database before the work types
/// gather and sort their work givers. The game has no extension point for this step; a postfix, after the game's own. A failure never stops the game loading: books
/// are then read as work only where a giver is written in XML.
/// </summary>
[HarmonyPatch(typeof(DefGenerator), nameof(DefGenerator.GenerateImpliedDefs_PreResolve))]
public static class StudyGiversPatch
{
    public static void Postfix(bool hotReload)
    {
        try
        {
            StudyGivers.Generate(hotReload);
        }
        catch (Exception error)
        {
            StudyGivers.Logger.Error("Could not make the work for reading lessons and other books; they are read for recreation as before.", error);
        }
    }
}

[DefOf]
public static class StudyAtWorkDefOf
{
    public static JobDef Phobos_StudyBook = null!;

    static StudyAtWorkDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(StudyAtWorkDefOf));
}

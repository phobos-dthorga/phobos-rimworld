using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Items;

/// <summary>
/// A book whose reading does work (Framework 0.684.0; the owner's report of 14 Dec 2026, that the joint research papers were never read as research): the game reads
/// every book only for recreation, so a book that gives something to the work in hand waits until somebody happens to choose it for fun. One that carries this is
/// also read as work, by whoever does that work type, at a bench of the work giver's, while what it gives is of use now (its outcome parts say so). Reading for
/// fun goes on as before.
/// </summary>
public class PhobosStudiedAtWorkExtension : DefModExtension
{
    /// <summary>The work it is read as; Research when none is given.</summary>
    public WorkTypeDef? workType;

    public WorkTypeDef WorkType => workType ?? WorkTypeDefOf.Research;
}

/// <summary>On a work giver of <see cref="WorkGiver_PhobosStudyBooks"/>: where the reading is done.</summary>
public class PhobosStudyPlaceExtension : DefModExtension
{
    /// <summary>The kind of thing sat at to read: research benches unless another is given. It needs a place to sit or stand at it.</summary>
    public ThingRequestGroup seats = ThingRequestGroup.ResearchBench;
}

/// <summary>A book that can say how far through its useful reading a reader is, for the bar over the bench. Optional: without it no bar is shown.</summary>
public interface IPhobosStudyProgress
{
    /// <summary>From 0 to 1.</summary>
    float StudyProgress(Pawn reader);
}

/// <summary>
/// Which books are read as work, and which of them at a home are worth reading now.
/// <para>Cost: nothing with no Def carrying the extension. With some, a home's books of those Defs (lying about and on every shelf) are listed at most once every
/// 250 ticks; a colonist looking for that work then checks those few against themself.</para>
/// </summary>
public static class StudyAtWork
{
    /// <summary>How long a list of a home's books is used before it is made again.</summary>
    const int ListTicks = 250;

    static Dictionary<WorkTypeDef, List<ThingDef>>? defs;
    static readonly Dictionary<(int Map, WorkTypeDef Work), (int At, List<Book> Books)> listed = new();
    static readonly PerGame game = new(static () => listed.Clear());

    /// <summary>The Defs read as this work. Built once, after the Defs have loaded.</summary>
    public static IReadOnlyList<ThingDef> DefsFor(WorkTypeDef work)
    {
        defs ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.HasModExtension<PhobosStudiedAtWorkExtension>())
            .GroupBy(def => def.GetModExtension<PhobosStudiedAtWorkExtension>().WorkType).ToDictionary(group => group.Key, group => group.ToList());
        return defs.TryGetValue(work, out List<ThingDef>? found) ? found : System.Array.Empty<ThingDef>();
    }

    /// <summary>A home's books read as this work, wherever they lie or stand; those in another book's holder answer through it. Fogged ones are left out.</summary>
    public static List<Book> At(Map map, WorkTypeDef work)
    {
        game.Check();
        int now = Find.TickManager.TicksGame;
        if (listed.TryGetValue((map.uniqueID, work), out var had) && now - had.At < ListTicks) return had.Books;
        var books = new List<Book>();
        foreach (ThingDef def in DefsFor(work)) books.AddRange(BookHolders.At<Book>(map, def));
        listed[(map.uniqueID, work)] = (now, books);
        return books;
    }

    /// <summary>Whether reading it now would give something: one of its outcome parts says so, for this reader.</summary>
    public static bool GivesNow(Book book, Pawn reader) => book.BookComp?.Doers.Any(doer => doer.DoesProvidesOutcome(reader)) == true;

    /// <summary>Whether this colonist may take it to read as work: as the game's own reading asks, with the colonist's reading policy, and with something in it now.</summary>
    public static bool CanStudy(Book book, Pawn reader, bool forced) =>
        BookHolders.InPlace(book) && book.MapHeld == reader.Map && !book.IsForbiddenHeld(reader) && BookUtility.CanReadBook(book, reader, out _) && reader.reading?.CurrentPolicy?.defFilter.Allows(book) != false
        && GivesNow(book, reader) && reader.CanReserve(book, 1, -1, null, forced) && book.SpawnedParentOrMe is { } place && reader.CanReach(place, PathEndMode.ClosestTouch, Danger.Some);

    /// <summary>The nearest place to sit and read it of that kind: not forbidden, free, and with its seat or spot free.</summary>
    public static Thing? SeatFor(Pawn reader, Thing near, ThingRequestGroup seats, bool forced) =>
        GenClosest.ClosestThingReachable(near.PositionHeld, near.MapHeld, ThingRequest.ForGroup(seats), PathEndMode.InteractionCell, TraverseParms.For(reader), 9999f,
            seat => seat.def.hasInteractionCell && !seat.IsForbidden(reader) && reader.CanReserve(seat, 1, -1, null, forced) && reader.CanReserveSittableOrSpot(seat.InteractionCell, forced));
}

/// <summary>
/// Reading, as work, the books that are read as that work (<see cref="PhobosStudiedAtWorkExtension"/>): the nearest one worth reading now is taken to a bench, read
/// there and put away. Research work above the game's own research for D'thorga's research papers.
/// <para>Cost: with no such book at a home, a list of none made at most every 250 ticks, as in <see cref="StudyAtWork"/>.</para>
/// </summary>
public class WorkGiver_PhobosStudyBooks : WorkGiver
{
    ThingRequestGroup Seats => def.GetModExtension<PhobosStudyPlaceExtension>()?.seats ?? ThingRequestGroup.ResearchBench;

    public override bool ShouldSkip(Pawn pawn, bool forced = false) =>
        pawn.Map is not { } map || StudyAtWork.DefsFor(def.workType).Count == 0 || !BookUtility.CanReadEver(pawn) || StudyAtWork.At(map, def.workType).Count == 0;

    public override Job? NonScanJob(Pawn pawn)
    {
        if (ShouldSkip(pawn)) return null;
        // Nearest first; a reach check only for those taken in turn.
        foreach (Book book in StudyAtWork.At(pawn.Map, def.workType).OrderBy(each => each.PositionHeld.DistanceToSquared(pawn.Position)))
        {
            if (!StudyAtWork.CanStudy(book, pawn, forced: false) || StudyAtWork.SeatFor(pawn, book, Seats, forced: false) is not { } seat) continue;
            if (def.workType == WorkTypeDefOf.Research && !new HistoryEvent(HistoryEventDefOf.Researching, pawn.Named(HistoryEventArgsNames.Doer)).Notify_PawnAboutToDo_Job()) return null;
            Job job = JobMaker.MakeJob(StudyAtWorkDefOf.Phobos_StudyBook, book, seat);
            job.count = 1;
            return job;
        }
        return null;
    }
}

/// <summary>
/// Fetches the book, sits at the bench with it and reads until what it gives is given, then puts it away as the game's own reading does. One reader to a book, as a
/// book is one pair of hands; what a book keeps of a reading (a research paper keeps how far it has been read) lets the next reader go on from there.
/// </summary>
public class JobDriver_PhobosStudyBook : JobDriver
{
    /// <summary>The longest one sitting lasts, as the game's own research at a bench; the reading is taken up again at the next.</summary>
    const int MostTicks = 4000;

    int ticks;

    Book? Studied => job.GetTarget(TargetIndex.A).Thing as Book;
    Thing? Seat => job.GetTarget(TargetIndex.B).Thing;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Studied is { } book && Seat is { } seat && pawn.Reserve(book, job, 1, 1, null, errorOnFailed) && pawn.Reserve(seat, job, 1, -1, null, errorOnFailed)
        && pawn.ReserveSittableOrSpot(seat.InteractionCell, job, errorOnFailed);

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
        yield return Toils_Goto.GotoThing(TargetIndex.B, PathEndMode.InteractionCell);
        yield return Read();
    }

    Toil Read()
    {
        Toil toil = ToilMaker.MakeToil("Phobos_StudyBook");
        toil.initAction = () =>
        {
            if (Studied is { } book) book.IsOpen = true;
            if (Seen.Wants("framework.study-at-work", pawn)) Seen.Note("framework.study-at-work", pawn, Studied?.LabelShort + " at " + Seat?.LabelShort, Studied?.def.defName);
        };
        toil.tickIntervalAction = delta =>
        {
            if (Studied is not { } book) return;
            if (Seat is { } seat) pawn.rotationTracker.FaceTarget(seat);
            book.OnBookReadTick(pawn, delta, BookUtility.GetReadingBonus(pawn));
            pawn.skills?.Learn(SkillDefOf.Intellectual, 0.1f * delta);
            pawn.GainComfortFromCellIfPossible(delta, chairsOnly: true);
            ticks += delta;
            // Done once it gives nothing more now, or for this sitting.
            if (!StudyAtWork.GivesNow(book, pawn) || ticks >= MostTicks) ReadyForNextToil();
        };
        toil.handlingFacing = true;
        toil.defaultCompleteMode = ToilCompleteMode.Never;
        toil.activeSkill = () => SkillDefOf.Intellectual;
        toil.WithEffect(EffecterDefOf.Research, TargetIndex.B);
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

[DefOf]
public static class StudyAtWorkDefOf
{
    public static JobDef Phobos_StudyBook = null!;

    static StudyAtWorkDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(StudyAtWorkDefOf));
}

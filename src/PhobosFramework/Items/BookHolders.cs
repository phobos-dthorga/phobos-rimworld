using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Items;

/// <summary>A book that holds other books whole, as the filing work and the windows see it, whatever it holds.</summary>
public interface IPhobosBookHolder
{
    /// <summary>The holder itself, as the thing on the shelf.</summary>
    Book Holder { get; }
    ThingOwner GetDirectlyHeldThings();
    /// <summary>How many it holds when full, how many it holds now, and the room left with a place kept for everything on its way.</summary>
    int Holds { get; }
    int Count { get; }
    int RoomLeft { get; }
    /// <summary>Whether this is a book of the kind it holds.</summary>
    bool Takes(Book book);
    /// <summary>What is to be brought to it.</summary>
    IReadOnlyList<Book> WantedBooks { get; }
    bool IsWanted(Book book);
    void Want(Book book);
    void Unwant(Book book);
    void DropWanted(Predicate<Book> gone);
    /// <summary>A hauler has just put a book in it.</summary>
    void Notify_Brought(Pawn by, Book book);
    string RenamableLabel { get; }
}

/// <summary>
/// A book that holds other books whole (Framework 0.466.0; docs/development/radio-care-mail.md, CL12): one place on a shelf however many are in it, a name of its own, and gone when the last
/// is taken out. It is what the research papers' manila folder did from Radio 0.161.0 (the owner's own idea), gathered here when the tape wallet needed the same; the folder is one of
/// these now, with its own saved names, so folders in a save stay as they are. What goes in and comes out is <see cref="BookHolders"/>'.
/// <para>Cost: nothing while it stands. One empty is cleared away at the game's own slow tick where its Def asks for one.</para>
/// </summary>
public abstract class PhobosBookHolder<T> : Book, IPhobosBookHolder, IThingHolder, IThingHolderEvents<T>, IRenameable, ISearchableContents where T : Book
{
    ThingOwner<T> held;
    /// <summary>Books that are to be brought to it.</summary>
    List<T> wanted = new();
    string name = "";

    protected PhobosBookHolder() => held = new ThingOwner<T>(this, oneStackOnly: false);

    /// <summary>What is in it.</summary>
    public List<T> Held => held.InnerListForReading;
    public List<T> Wanted => wanted;
    public abstract int Holds { get; }
    public int Count => held.Count;
    /// <summary>The room left, with a place kept for every book on its way.</summary>
    public int RoomLeft => Holds - held.Count - wanted.Count;

    /// <summary>The names its contents, what is to be brought and its own name are saved under. Each kind has its own, and never changes them.</summary>
    protected abstract string SavedHeld { get; }
    protected abstract string SavedWanted { get; }
    protected abstract string SavedName { get; }

    /// <summary>What it is called until it is given a name.</summary>
    public abstract string BaseLabel { get; }

    /// <summary>Writes its title and words again, from what is in it now.</summary>
    protected abstract void Retitle();

    // ---- As the filing work sees it ----

    public Book Holder => this;
    public bool Takes(Book book) => book is T;
    public IReadOnlyList<Book> WantedBooks => wanted;
    public bool IsWanted(Book book) => book is T own && wanted.Contains(own);
    public void Want(Book book)
    {
        if (book is T own && !wanted.Contains(own)) wanted.Add(own);
    }
    public void Unwant(Book book)
    {
        if (book is T own) wanted.Remove(own);
    }
    public void DropWanted(Predicate<Book> gone) => wanted.RemoveAll(book => gone(book));
    public virtual void Notify_Brought(Pawn by, Book book) { }

    // ---- As something that holds things ----

    public ThingOwner GetDirectlyHeldThings() => held;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);
    public ThingOwner SearchableContents => held;

    public virtual void Notify_ItemAdded(T item)
    {
        wanted.Remove(item);
        Retitle();
    }

    public virtual void Notify_ItemRemoved(T item) => Retitle();

    /// <summary>What becomes of the holder becomes of what is in it. To keep them, take them out.</summary>
    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        base.Destroy(mode);
        held.ClearAndDestroyContents(mode);
    }

    /// <summary>One emptied by something other than our own windows goes as well.</summary>
    public override void TickRare()
    {
        base.TickRare();
        if (held.Count == 0) Destroy();
    }

    // ---- Its name ----

    public string RenamableLabel { get => name.Length > 0 ? name : BaseLabel; set { name = value == BaseLabel ? "" : value; Retitle(); } }
    public string InspectLabel => RenamableLabel;

    /// <summary>Its words are those of what is in it, never the game's book namer's.</summary>
    public override void GenerateBook(Pawn? author = null, long? fixedDate = null) => Retitle();

    public override void ExposeData()
    {
        base.ExposeData();
        // One that is gone cannot be found again when the save is loaded.
        if (Scribe.mode == LoadSaveMode.Saving) wanted.RemoveAll(book => book is not { Destroyed: false });
        Scribe_Deep.Look(ref held, SavedHeld, this);
        Scribe_Collections.Look(ref wanted, SavedWanted, LookMode.Reference);
        Scribe_Values.Look(ref name, SavedName, "");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new ThingOwner<T>(this, oneStackOnly: false);
        wanted ??= new List<T>();
        wanted.RemoveAll(book => book == null);
        if (wanted.Count > 0) BookHolders.Waits(this);
    }
}

/// <summary>What putting books together came to: the holder they are in or on their way to, how many went in now, how many somebody will bring, and how many it had no room for.</summary>
public readonly record struct BooksPut(IPhobosBookHolder? Holder, int Now, int Later, int NoRoom);

/// <summary>
/// Putting books into the holders that keep them, and taking them out (Framework 0.466.0; from the research papers' folders of Radio 0.161.0). Those beside a holder go in at once; the
/// others when a hauler has brought them.
/// <para>Cost: nothing on its own. A colonist looking for hauling reads one count, and the holders that wait for books.</para>
/// </summary>
public static class BookHolders
{
    /// <summary>Holders that books are to be brought to. Not saved: each says so itself when it is loaded.</summary>
    static readonly List<IPhobosBookHolder> waiting = new();
    static readonly PerGame game = new(static () => waiting.Clear());

    // ---- Where a book is ----

    /// <summary>The shelf a book stands on; null when it lies about, is carried or is in a holder.</summary>
    public static Building_Bookcase? ShelfOf(Thing book) => book.ParentHolder as Building_Bookcase;

    /// <summary>Whether a book is where it can be taken from: lying on the map or on a shelf, and not in anybody's hands.</summary>
    public static bool InPlace(Thing? book) => book is { Destroyed: false } && (book.Spawned || ShelfOf(book) is { Spawned: true });

    /// <summary>The same for a book that may also be in a holder that is.</summary>
    public static bool Reachable(Book? book) => InPlace(book) || book is { Destroyed: false, ParentHolder: IPhobosBookHolder holder } && InPlace(holder.Holder);

    /// <summary>Whether two are close enough for one to go into the other with nobody carrying it: on one shelf, or within reach.</summary>
    public static bool Together(Thing one, Thing other, float reachCells) =>
        ShelfOf(one) is { } shelf && ShelfOf(other) == shelf || one.MapHeld == other.MapHeld && one.PositionHeld.InHorDistOf(other.PositionHeld, reachCells);

    /// <summary>Puts a book on a shelf if it has room and takes such things, else on the ground there.</summary>
    public static void Place(Book book, Building_Bookcase? shelf, IntVec3 cell, Map map)
    {
        if (shelf is { Spawned: true } && shelf.Accepts(book) && shelf.GetDirectlyHeldThings().TryAdd(book)) return;
        GenPlace.TryPlaceThing(book, cell, map, ThingPlaceMode.Near);
    }

    public static void LiftOut(Thing book)
    {
        if (book.Spawned) book.DeSpawn();
        else book.holdingOwner?.Remove(book);
    }

    /// <summary>Takes a book off its shelf and puts it down beside it, forbidden as the game's own tab for a bookcase does: else a hauler would bring it straight back (Framework 0.468.0).</summary>
    public static bool TakeDown(Book book, Building_Bookcase shelf)
    {
        if (!shelf.Spawned || book.ParentHolder != shelf) return false;
        if (!GenAdj.CellsAdjacent8Way(shelf).Where(cell => cell.InBounds(shelf.Map) && cell.Walkable(shelf.Map)).TryRandomElement(out IntVec3 at)) at = shelf.Position;
        if (!shelf.GetDirectlyHeldThings().TryDrop(book, at, shelf.Map, ThingPlaceMode.Near, 1, out Thing? down)) return false;
        down?.SetForbidden(true, warnOnFail: false);
        return true;
    }

    /// <summary>Every book of a kind at a home that is in no holder: lying about, or on any shelf (only that kind from the shelves, since the fault-read of
    /// 16 Dec 2026, G1). Fogged ones are left out.</summary>
    public static IEnumerable<T> At<T>(Map map, ThingDef def) where T : Book =>
        map.listerThings.ThingsOfDef(def).OfType<T>().Concat(map.listerThings.GetThingsOfType<Building_Bookcase>().SelectMany(shelf => shelf.HeldBooks).Where(book => book.def == def).OfType<T>()).Where(book => !book.Fogged());

    // ---- Putting together, and taking out ----

    /// <summary>
    /// Puts books in a holder, a new one when none is given: those that are together with it at once, and the others when somebody has brought them. A new holder is where most of
    /// them are. Nothing is said to the player here: the caller words what came of it.
    /// </summary>
    /// <param name="make">Makes an empty holder of the right kind, for when none is given.</param>
    /// <returns>A result with no holder when it cannot be done now: the holder given is in somebody's hands, or there are too few books to begin one.</returns>
    public static BooksPut PutTogether<T>(IReadOnlyList<T> books, IPhobosBookHolder? into, Func<IPhobosBookHolder> make, float reachCells) where T : Book
    {
        game.Check();
        List<T> left = books.Where(book => Reachable(book)).ToList();
        if (into != null && !InPlace(into.Holder) || into == null && left.Count < 2 || left.Count == 0) return default;
        IPhobosBookHolder holder = into ?? Begin(left, make, reachCells);
        int before = holder.Count, later = 0, noRoom = 0;
        foreach (T book in left)
        {
            if (book.ParentHolder == holder) continue;
            if (holder.RoomLeft <= 0 && !holder.IsWanted(book)) noRoom++;
            else if (Together(book, holder.Holder, reachCells)) Move(book, holder);
            else if (!holder.IsWanted(book))
            {
                foreach (IPhobosBookHolder other in waiting) other.Unwant(book);
                holder.Want(book);
                Waits(holder);
                later++;
            }
        }
        return new BooksPut(holder, into == null ? holder.Count : holder.Count - before, later, noRoom);
    }

    /// <summary>A new holder with the first book in it, in that book's own place.</summary>
    static IPhobosBookHolder Begin<T>(List<T> books, Func<IPhobosBookHolder> make, float reachCells) where T : Book
    {
        T first = books.MaxBy(book => books.Count(other => Together(book, other, reachCells)))!;
        (Map map, IntVec3 cell, Building_Bookcase? shelf) = (first.MapHeld, first.PositionHeld, ShelfOf(first));
        IPhobosBookHolder holder = make();
        LiftOut(first);
        holder.GetDirectlyHeldThings().TryAdd(first, canMergeWithExistingStacks: false);
        Place(holder.Holder, shelf, cell, map);
        return holder;
    }

    static void Move(Book book, IPhobosBookHolder holder)
    {
        var from = book.ParentHolder as IPhobosBookHolder;
        LiftOut(book);
        holder.GetDirectlyHeldThings().TryAdd(book, canMergeWithExistingStacks: false);
        Tidy(from);
    }

    /// <summary>A holder with nothing left in it is gone, with whatever was still to be brought to it.</summary>
    public static void Tidy(IPhobosBookHolder? holder)
    {
        if (holder is not { Count: 0, Holder.Destroyed: false }) return;
        waiting.Remove(holder);
        holder.Holder.Destroy();
    }

    /// <summary>Takes books out of a holder, back to its shelf while there is room and else beside it. How many came out; -1 when it is in somebody's hands.</summary>
    public static int TakeOut<T>(IPhobosBookHolder holder, IReadOnlyList<T> books) where T : Book
    {
        if (!InPlace(holder.Holder) || holder.Holder.MapHeld is not { } map) return -1;
        (IntVec3 cell, Building_Bookcase? shelf) = (holder.Holder.PositionHeld, ShelfOf(holder.Holder));
        List<T> out_ = books.Where(book => book.ParentHolder == holder).ToList();
        foreach (T book in out_) LiftOut(book);
        // The holder goes first, if it is empty, so that its place on the shelf is free for a book.
        Tidy(holder);
        foreach (T book in out_) Place(book, shelf, cell, map);
        return out_.Count;
    }

    // ---- Books to be brought ----

    /// <summary>A holder has books on their way to it.</summary>
    public static void Waits(IPhobosBookHolder holder)
    {
        game.Check();
        if (!waiting.Contains(holder)) waiting.Add(holder);
    }

    /// <summary>A book need not be brought after all.</summary>
    public static void NotWanted(Book book)
    {
        foreach (IPhobosBookHolder holder in waiting) holder.Unwant(book);
    }

    /// <summary>The holder a book is to be brought to; null with none.</summary>
    public static IPhobosBookHolder? WaitedForBy(Book book)
    {
        game.Check();
        foreach (IPhobosBookHolder holder in waiting)
            if (holder.IsWanted(book)) return holder;
        return null;
    }

    public static bool AnyWaiting
    {
        get
        {
            game.Check();
            return waiting.Count > 0;
        }
    }

    /// <summary>Every book on a map that is to be brought to a holder there, with the holder. What can no longer be brought is let go.</summary>
    public static IEnumerable<(Book Book, IPhobosBookHolder Holder)> ToBring(Map map)
    {
        game.Check();
        for (int i = waiting.Count - 1; i >= 0; i--)
        {
            IPhobosBookHolder holder = waiting[i];
            Map? at = holder.Holder.MapHeld;
            holder.DropWanted(book => book is not { Destroyed: false } || book.MapHeld != at && book.MapHeld != null);
            if (holder.Holder.Destroyed || holder.WantedBooks.Count == 0)
            {
                waiting.RemoveAt(i);
                continue;
            }
            if (at != map || !InPlace(holder.Holder)) continue;
            foreach (Book book in holder.WantedBooks)
                if (Reachable(book)) yield return (book, holder);
        }
    }

    /// <summary>A colonist has brought a book to its holder. Whether it went in.</summary>
    public static bool Brought(Pawn pawn, Book book, IPhobosBookHolder holder)
    {
        if (!InPlace(holder.Holder) || pawn.carryTracker.CarriedThing != book || holder.Count >= holder.Holds) return false;
        if (!pawn.carryTracker.innerContainer.TryTransferToContainer(book, holder.GetDirectlyHeldThings(), canMergeWithExistingStacks: false)) return false;
        holder.Notify_Brought(pawn, book);
        return true;
    }
}

[DefOf]
public static class BookHolderDefOf
{
    public static JobDef Phobos_FileBook = null!;

    static BookHolderDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(BookHolderDefOf));
}

/// <summary>
/// Bringing books to the holder they were put in (Framework 0.466.0; from Radio 0.161.0's paper filing): those too far from it to go in at once. Hauling work.
/// <para>Cost: with no book waiting, one count read when a hauler looks for work.</para>
/// </summary>
public class WorkGiver_PhobosFileBooks : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.ClosestTouch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => !BookHolders.AnyWaiting;

    /// <summary>What the books are to be fetched from: the book itself where it lies, else its shelf or its holder.</summary>
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        var from = new HashSet<Thing>();
        foreach ((Book book, IPhobosBookHolder _) in BookHolders.ToBring(pawn.Map))
            if (book.SpawnedParentOrMe is { } place) from.Add(place);
        return from;
    }

    static (Book Book, IPhobosBookHolder Holder)? Next(Pawn pawn, Thing place, bool forced)
    {
        foreach ((Book book, IPhobosBookHolder holder) in BookHolders.ToBring(pawn.Map))
            if (book.SpawnedParentOrMe == place && !book.IsForbiddenHeld(pawn) && !holder.Holder.IsForbiddenHeld(pawn) && pawn.CanReserve(book, 1, -1, null, forced)
                && holder.Holder.SpawnedParentOrMe is { } there && pawn.CanReach(there, PathEndMode.ClosestTouch, Danger.Some)) return (book, holder);
        return null;
    }

    public override bool HasJobOnThing(Pawn pawn, Thing t, bool forced = false) =>
        BookHolders.AnyWaiting && pawn.CanReach(t, PathEndMode.ClosestTouch, Danger.Some) && Next(pawn, t, forced) != null;

    public override Job? JobOnThing(Pawn pawn, Thing t, bool forced = false)
    {
        if (Next(pawn, t, forced) is not { } next) return null;
        Job job = JobMaker.MakeJob(BookHolderDefOf.Phobos_FileBook, next.Book, next.Holder.Holder);
        job.count = 1;
        return job;
    }
}

/// <summary>
/// Something that is no book and keeps books somebody was sent to it with: a shelf or a recorder (Framework 0.953.0). The filing job asks it through this, so the Framework's core
/// never names the mod such a thing is from; D'thorga Signals and Society's tape shelf is one.
/// </summary>
public interface IPhobosBookKeeper
{
    /// <summary>Whether it stands and has room for one more.</summary>
    bool TakesOneMore { get; }
    /// <summary>Somebody sent with a book puts it in, whatever its storage settings say: the player asked for this one. Whether it went in.</summary>
    bool Brought(Pawn pawn, Book book);
}

/// <summary>
/// Fetches one book, from the ground, a shelf or another holder, and puts it in its own; or, where the player asked for it, in something that keeps books
/// (<see cref="IPhobosBookKeeper"/>: a tape shelf or a recorder, from Framework 0.468.0).
/// </summary>
public class JobDriver_PhobosFileBook : JobDriver
{
    Book? Filed => job.GetTarget(TargetIndex.A).Thing as Book;
    IPhobosBookHolder? Into => job.GetTarget(TargetIndex.B).Thing as IPhobosBookHolder;
    IPhobosBookKeeper? Keeper => job.GetTarget(TargetIndex.B).Thing as IPhobosBookKeeper;

    bool StillWanted(Book book) => Into is { } holder ? BookHolders.InPlace(holder.Holder) && holder.IsWanted(book) : Keeper is { TakesOneMore: true };

    /// <summary>The holder it was taken from, if it was in one.</summary>
    IPhobosBookHolder? from;

    public override bool TryMakePreToilReservations(bool errorOnFailed) => Filed != null && pawn.Reserve(Filed, job, 1, -1, null, errorOnFailed);

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOn(() => Filed is not { } book || !StillWanted(book));
        yield return Walk("Phobos_GoToBook", () => Filed);
        yield return Toils_General.Do(() => from = Filed?.ParentHolder as IPhobosBookHolder);
        // As the game's own reading job takes a book from a shelf.
        yield return Toils_Haul.StartCarryThing(TargetIndex.A, canTakeFromInventory: true);
        yield return Toils_General.Do(() => BookHolders.Tidy(from));
        yield return Walk("Phobos_GoToBookHolder", () => Into?.Holder ?? Keeper as Thing);
        yield return Toils_General.Do(() =>
        {
            if (Filed is not { } book || !(Into is { } holder ? BookHolders.Brought(pawn, book, holder) : Keeper?.Brought(pawn, book) == true)) EndJobWith(JobCondition.Incompletable);
        });
    }

    /// <summary>To wherever a thing is now, on the ground or inside something. Also the start of reading a book as work (<see cref="JobDriver_PhobosStudyBook"/>).</summary>
    internal static Toil Walk(string name, Func<Thing?> to)
    {
        Toil toil = ToilMaker.MakeToil(name);
        toil.initAction = () =>
        {
            if (to()?.SpawnedParentOrMe is { } place) toil.actor.pather.StartPath(place, PathEndMode.ClosestTouch);
            else toil.actor.jobs.EndCurrentJob(JobCondition.Incompletable);
        };
        toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
        return toil;
    }
}

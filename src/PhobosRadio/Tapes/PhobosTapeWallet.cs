using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Work;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Tapes;

/// <summary>How many tapes a wallet holds.</summary>
public class PhobosTapeWalletExtension : DefModExtension
{
    public int room = 24;
    /// <summary>How near a tape has to be to go into a wallet with nobody carrying it, in cells.</summary>
    public float reachCells = 3f;
}

/// <summary>
/// A tape wallet (Framework 0.466.0; docs/development/radio-care-mail.md, CL12; the owner: "a wallet like the CD folders of years past, after our manila folder"): a zip-up case with
/// sleeves, that holds two dozen tapes in one place on any shelf. It costs nothing, is made by putting tapes together, names itself after whoever its tapes are for, and is gone when the
/// last tape is taken out. A tape in it can be played like any other. The tapes in it are not on the map, so a full wallet costs the game what one thing does.
/// </summary>
public class PhobosTapeWallet : PhobosBookHolder<PhobosTape>, IPhobosNotRead
{
    PhobosTapeWalletExtension Ext => def.GetModExtension<PhobosTapeWalletExtension>() ?? Fallback;
    static readonly PhobosTapeWalletExtension Fallback = new();

    public List<PhobosTape> Tapes => Held;
    public override int Holds => Ext.room;
    public float ReachCells => Ext.reachCells;
    public override bool IsReadable => false;

    protected override string SavedHeld => "PhobosWallet_Tapes";
    protected override string SavedWanted => "PhobosWallet_Wanted";
    protected override string SavedName => "PhobosWallet_Name";

    /// <summary>What it is called until it is given a name: after whoever all its tapes are for.</summary>
    public override string BaseLabel => Tapes.Count > 0 && Tapes.All(tape => tape.ListenerId == Tapes[0].ListenerId && tape.ListenerId.Length > 0)
        ? "PhobosTapes_WalletFor".Translate(Tapes[0].ListenerName.Named("NAME")).Resolve() : "PhobosTapes_Wallet".Translate().Resolve();

    protected override void Retitle() => BookWords.Set(this, "PhobosTapes_WalletTitle".Translate(RenamableLabel.Named("NAME"), Tapes.Count.Named("COUNT"), Holds.Named("ROOM")).Resolve(),
        Tapes.Select(tape => tape.Title).ToLineList("  "));

    public override void Notify_Brought(Pawn by, Book book)
    {
        if (Phobos.Radio.Seen.Wants("framework.tape-brought", by)) Phobos.Radio.Seen.Note("framework.tape-brought", by, book.Title);
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
    {
        foreach (ThingComp comp in AllComps)
            foreach (FloatMenuOption option in comp.CompFloatMenuOptions(selPawn)) yield return option;
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (PhobosTapes.Gizmo(MapHeld, this) is { } tapes) yield return tapes;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) TapeReading.Need();
    }
}

/// <summary>Where a tape is at a home.</summary>
/// <param name="Shelf">The shelf it stands on, or its wallet does; null when it lies about.</param>
/// <param name="Wallet">The wallet it is in; null when it is in none.</param>
public sealed record TapePlace(PhobosTape Tape, Building_Bookcase? Shelf, PhobosTapeWallet? Wallet)
{
    /// <summary>The thing on the map to go to for it: the tape where it lies, else its wallet where that lies, else the shelf.</summary>
    public Thing? At => Tape.Spawned ? Tape : Wallet is { Spawned: true } ? Wallet : Shelf;

    /// <summary>Where it is, in a few words.</summary>
    public string Where => Wallet != null
        ? (Shelf != null ? "PhobosTapes_WhereWalletOnShelf".Translate(Wallet.RenamableLabel.Named("WALLET"), Shelf.LabelCap.Named("SHELF")) : "PhobosTapes_WhereWallet".Translate(Wallet.RenamableLabel.Named("WALLET"))).Resolve()
        : Shelf != null ? Shelf.LabelCap.ToString() : "PhobosTapes_WhereLyingAbout".Translate().Resolve();
}

/// <summary>
/// The one answer to "which tapes are at this home, and where" (Framework 0.466.0; docs/development/radio-care-mail.md, CL12): on shelves, in wallets, and lying about. Asked only when a
/// window opens, a button is worked out or somebody breaks down, never on a tick.
/// <para>Cost when asked: the map's loose books and its bookcases are gone through once.</para>
/// </summary>
public static class TapeArchive
{
    /// <summary>Where one tape is, asked of the tape itself: nothing is searched (Framework 0.467.0). Null where it cannot be got at.</summary>
    public static TapePlace? PlaceOf(PhobosTape? tape)
    {
        if (tape is not { Destroyed: false } || !BookHolders.Reachable(tape)) return null;
        var wallet = tape.ParentHolder as PhobosTapeWallet;
        return new TapePlace(tape, BookHolders.ShelfOf((Thing?)wallet ?? tape), wallet);
    }

    /// <summary>Every tape at a home that can be got at, with where it is. Those in somebody's hands, fogged or in a caravan are left out.</summary>
    public static List<TapePlace> At(Map map)
    {
        var found = new List<TapePlace>();
        if (TapeRegistry.Count == 0) return found;
        void Take(Thing thing, Building_Bookcase? shelf)
        {
            if (thing is PhobosTape tape) found.Add(new TapePlace(tape, shelf, null));
            else if (thing is PhobosTapeWallet wallet)
                foreach (PhobosTape inside in wallet.Tapes) found.Add(new TapePlace(inside, shelf, wallet));
        }
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Book))
            if (thing is IPhobosNotRead && !thing.Fogged()) Take(thing, null);
        foreach (Building_Bookcase shelf in map.listerThings.GetThingsOfType<Building_Bookcase>())
        {
            if (shelf.Fogged()) continue;
            foreach (Book book in shelf.HeldBooks) Take(book, shelf);
        }
        return found;
    }

    /// <summary>The wallets at a home. One found empty is cleared away.</summary>
    public static List<PhobosTapeWallet> Wallets(Map map)
    {
        List<PhobosTapeWallet> wallets = BookHolders.At<PhobosTapeWallet>(map, TapeDefOf.Phobos_TapeWallet).ToList();
        foreach (PhobosTapeWallet wallet in wallets) BookHolders.Tidy(wallet);
        wallets.RemoveAll(wallet => wallet.Destroyed);
        return wallets;
    }

    /// <summary>The tapes at a home made for one person.</summary>
    public static List<TapePlace> For(Pawn listener, Map map) => At(map).Where(place => place.Tape.IsFor(listener)).ToList();

    // ---- Wallets ----

    /// <summary>Puts tapes in a wallet, a new one when none is given, and tells the player what came of it. The wallet, or null when it cannot be done now.</summary>
    public static PhobosTapeWallet? PutTogether(IReadOnlyList<PhobosTape> tapes, PhobosTapeWallet? into)
    {
        float reach = into?.ReachCells ?? TapeDefOf.Phobos_TapeWallet.GetModExtension<PhobosTapeWalletExtension>()?.reachCells ?? 3f;
        BooksPut put = BookHolders.PutTogether(tapes, into, static () => (PhobosTapeWallet)ThingMaker.MakeThing(TapeDefOf.Phobos_TapeWallet), reach);
        if (put.Holder is not PhobosTapeWallet wallet)
        {
            Messages.Message("PhobosTapes_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        string text = "PhobosTapes_Put".Translate(put.Now.Named("COUNT"), wallet.RenamableLabel.Named("WALLET")).Resolve();
        if (put.Later > 0) text += " " + "PhobosTapes_ToBring".Translate(put.Later.Named("COUNT")).Resolve();
        if (put.NoRoom > 0) text += " " + "PhobosTapes_NoRoom".Translate(put.NoRoom.Named("COUNT"), wallet.Holds.Named("ROOM")).Resolve();
        Messages.Message(text, wallet, put.NoRoom > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, historical: false);
        if (put.Now > 0 && Phobos.Radio.Seen.Wants("framework.tape-wallet", wallet)) Phobos.Radio.Seen.Note("framework.tape-wallet", wallet, wallet.Title, null, new[] { new KeyValuePair<string, double>("tapes", wallet.Tapes.Count) });
        return wallet;
    }

    /// <summary>Everything at a home that keeps tapes as ours do and has room for one more: tape shelves and recorders (Framework 0.468.0).</summary>
    public static List<Building_PhobosTapeShelf> Keepers(Map map) => map.listerThings.GetThingsOfType<Building_PhobosTapeShelf>().Where(static keeper => keeper is { RoomLeft: > 0, Faction.IsPlayer: true } && !keeper.Fogged()).ToList();

    /// <summary>
    /// Sends somebody to put tapes in one shelf or recorder, one after another, and tells the player who goes (Framework 0.468.0). They stay there until somebody is sent for them
    /// again, so a recorder in somebody's room keeps the tapes that are meant for them.
    /// </summary>
    public static void PutIn(IReadOnlyList<PhobosTape> tapes, Building_PhobosTapeShelf into)
    {
        List<PhobosTape> left = tapes.Where(tape => tape.ParentHolder != into && BookHolders.Reachable(tape)).ToList();
        int noRoom = Math.Max(0, left.Count - into.RoomLeft);
        if (noRoom > 0) left.RemoveRange(left.Count - noRoom, noRoom);
        Pawn? goes = left.Count == 0 ? null : SendNearest.Find(into, pawn => pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && !pawn.WorkTagIsDisabled(WorkTags.Hauling)
            && left.All(tape => tape.SpawnedParentOrMe is { } at && pawn.CanReach(at, PathEndMode.Touch, Danger.Some)));
        if (goes == null)
        {
            Messages.Message((left.Count == 0 ? "PhobosTapes_NotNow" : "PhobosTapes_NobodyToPutIn").Translate(), into, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        for (int i = 0; i < left.Count; i++)
        {
            Job job = JobMaker.MakeJob(BookHolderDefOf.Phobos_FileBook, left[i], into);
            job.count = 1;
            goes.jobs.TryTakeOrderedJob(job, JobTag.Misc, requestQueueing: i > 0);
        }
        string text = "PhobosTapes_PuttingIn".Translate(goes.LabelShortCap.Named("CARRIER"), left.Count.Named("COUNT"), into.LabelShort.Named("SHELF")).Resolve();
        if (noRoom > 0) text += " " + "PhobosTapes_NoRoom".Translate(noRoom.Named("COUNT"), into.MaximumBooks.Named("ROOM")).Resolve();
        Messages.Message(text, into, noRoom > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Takes tapes out of a wallet, back to its shelf while there is room and else beside it.</summary>
    public static void TakeOut(PhobosTapeWallet wallet, IReadOnlyList<PhobosTape> tapes)
    {
        if (BookHolders.TakeOut(wallet, tapes) < 0) Messages.Message("PhobosTapes_NotNow".Translate(), MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>
    /// Gathers every tape at a home that is for one person into one wallet: theirs if they have one already, else a new one. Tapes in other wallets come out of those.
    /// </summary>
    public static PhobosTapeWallet? GatherFor(string listenerId, Map map)
    {
        List<TapePlace> theirs = At(map).Where(place => place.Tape.ListenerId == listenerId).ToList();
        PhobosTapeWallet? own = theirs.Select(place => place.Wallet).FirstOrDefault(wallet => wallet != null && wallet.Tapes.All(tape => tape.ListenerId == listenerId) && BookHolders.InPlace(wallet));
        List<PhobosTape> toMove = theirs.Where(place => place.Wallet != own || own == null).Select(place => place.Tape).ToList();
        if (own == null && toMove.Count < 2 || toMove.Count == 0)
        {
            Messages.Message((toMove.Count == 0 && own != null ? "PhobosTapes_GatheredAlready" : "PhobosTapes_TooFewToGather").Translate(), MessageTypeDefOf.RejectInput, historical: false);
            return own;
        }
        return PutTogether(toMove, own);
    }
}

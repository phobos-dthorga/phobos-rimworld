using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Tapes;

/// <summary>How a tape shelf shows how full it is, and how many loose tapes it may drop.</summary>
public class PhobosTapeShelfExtension : DefModExtension
{
    /// <summary>The pictures' path without its step: "Shelf" for Shelf0_south, Shelf1_south and so on. None where the Def's own picture serves however full it is.</summary>
    [NoTranslate] public string texPath = "";
    /// <summary>How many steps of fullness there are beside the empty one.</summary>
    public int steps = 6;
    /// <summary>Taken down with more loose tapes than this, they are put into wallets first.</summary>
    public int looseDropped = 8;
}

/// <summary>
/// A shelf that holds far more than a bookcase and costs the game no more (Framework 0.468.0; docs/development/radio-care-mail.md, CL13 and CL14). It is the game's own bookcase, so whatever
/// finds books finds its tapes, with four things changed:
/// <list type="bullet">
/// <item>Haulers bring things to it and never take them away. The game asks of each thing in a bookcase, over and over, whether it should be hauled elsewhere; with hundreds on one shelf
/// that would never stop. So this one leaves the map's list of places things are hauled from, and its tapes leave it by the tapes window, its own tab or a job of ours.</item>
/// <item>It is drawn into the map's mesh, as it was when its contents last changed by a step, where a bookcase draws each book each frame.</item>
/// <item>Taken down, its loose tapes are put into wallets first, so that hundreds of things never lie about. Burnt down, it takes everything in it along, as its description says.</item>
/// <item>Its right-click menu leaves out the tapes once there are many: the tapes window is for them.</item>
/// </list>
/// <para>Cost: nothing while it stands. One look at a count when something is put in or taken out.</para>
/// </summary>
public class Building_PhobosTapeShelf : Building_Bookcase, IHaulSource, IThingHolderEvents<Book>, IPhobosBookKeeper
{
    /// <summary>With more than this on it, its right-click menu names only what can be read.</summary>
    const int MenuNames = 12;

    static readonly PhobosTapeShelfExtension Fallback = new();

    Graphic?[]? pictures;
    int step;
    bool burnt;

    PhobosTapeShelfExtension Ext => def.GetModExtension<PhobosTapeShelfExtension>() ?? Fallback;

    bool IHaulSource.HaulSourceEnabled => false;

    /// <summary>How many tapes are on it, with those in wallets.</summary>
    public int TapesHeld
    {
        get
        {
            int count = 0;
            foreach (Book book in HeldBooks) count += book is PhobosTapeWallet wallet ? wallet.Count : book is PhobosTape ? 1 : 0;
            return count;
        }
    }

    // ---- How it looks ----

    public override Graphic Graphic
    {
        get
        {
            Graphic own = base.Graphic;
            if (Ext.texPath.Length == 0 || step == 0 || Rotation == Rot4.North) return own;
            pictures ??= new Graphic?[Ext.steps + 1];
            return pictures[step] ??= GraphicDatabase.Get<Graphic_Multi>(Ext.texPath + step, own.Shader, own.drawSize, own.color, own.colorTwo, own.data);
        }
    }

    void Look()
    {
        int now = TapeShelfRule.Step(HeldBooks.Count, MaximumBooks, Ext.steps);
        if (now == step) return;
        step = now;
        if (Spawned && Ext.texPath.Length > 0) DirtyMapMesh(Map);
    }

    // ---- What comes and goes ----

    public new void Notify_ItemAdded(Book item)
    {
        if (Spawned) base.Notify_ItemAdded(item);
        Look();
        if (Phobos.Radio.Seen.Wants("framework.tape-shelf", this, "step " + step)) Phobos.Radio.Seen.Note("framework.tape-shelf", this, item.LabelCap, "step " + step, new[] { new KeyValuePair<string, double>("held", HeldBooks.Count) });
    }

    public new void Notify_ItemRemoved(Book item)
    {
        if (Spawned) base.Notify_ItemRemoved(item);
        Look();
    }

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        step = TapeShelfRule.Step(HeldBooks.Count, MaximumBooks, Ext.steps);
        base.SpawnSetup(map, respawningAfterLoad);
        if (map.haulDestinationManager.AllHaulSourcesListForReading.Contains(this)) map.haulDestinationManager.RemoveHaulSource(this);
    }

    public override void Kill(DamageInfo? dinfo = null, Hediff? exactCulprit = null)
    {
        burnt = dinfo?.Def == DamageDefOf.Flame || this.IsBurning();
        List<(Book Book, int Tapes)>? held = burnt && Phobos.Radio.Seen.On ? HeldBooks.Select(static book => (book, book is PhobosTapeWallet wallet ? wallet.Count : book is PhobosTape ? 1 : 0)).ToList() : null;
        base.Kill(dinfo, exactCulprit);
        if (held != null) NoteBurnt(held);
    }

    /// <summary>Test row 1870: what is left, once it has burnt down, of the tapes it held.</summary>
    void NoteBurnt(List<(Book Book, int Tapes)> held)
    {
        int tapes = held.Sum(static each => each.Tapes), left = held.Where(static each => !each.Book.Destroyed).Sum(static each => each.Tapes);
        bool gone = Destroyed && left == 0;
        if (tapes > 0 && Phobos.Radio.Seen.WantsResult("framework.tape-shelf-burnt", gone, this))
            Phobos.Radio.Seen.Result("framework.tape-shelf-burnt", gone, this, null, null, new[] { new KeyValuePair<string, double>("held", tapes), new KeyValuePair<string, double>("left", left) });
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        if (burnt) Burn();
        else if (mode != DestroyMode.WillReplace) PackLoose();
        // The game takes it off that list itself, and complains of one it does not find there.
        if (!Map.haulDestinationManager.AllHaulSourcesListForReading.Contains(this)) Map.haulDestinationManager.AddHaulSource(this);
        base.DeSpawn(mode);
    }

    void Burn()
    {
        int lost = TapesHeld;
        GetDirectlyHeldThings().ClearAndDestroyContents();
        if (lost > 0 && Faction is { IsPlayer: true })
            Messages.Message("PhobosTapes_ShelfBurnt".Translate(LabelShort.Named("SHELF"), lost.Named("COUNT")).Resolve(), new TargetInfo(Position, Map), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>Puts its loose tapes into wallets, each person's together.</summary>
    void PackLoose()
    {
        List<PhobosTape> loose = HeldBooks.OfType<PhobosTape>().ToList();
        if (loose.Count <= Ext.looseDropped) return;
        ThingOwner held = GetDirectlyHeldThings();
        foreach (PhobosTape tape in loose) held.Remove(tape);
        foreach (List<int> each in TapeShelfRule.Pack(loose.ConvertAll(static tape => tape.ListenerId), TapeDefOf.Phobos_TapeWallet.GetModExtension<PhobosTapeWalletExtension>()?.room ?? 24))
        {
            var wallet = (PhobosTapeWallet)ThingMaker.MakeThing(TapeDefOf.Phobos_TapeWallet);
            foreach (int at in each) wallet.GetDirectlyHeldThings().TryAdd(loose[at], canMergeWithExistingStacks: false);
            held.TryAdd(wallet, canMergeWithExistingStacks: false);
        }
        if (Phobos.Radio.Seen.Wants("framework.tape-shelf-packed", this)) Phobos.Radio.Seen.Note("framework.tape-shelf-packed", this, loose.Count + " tapes", null, new[] { new KeyValuePair<string, double>("tapes", loose.Count) });
    }

    /// <summary>How many more things it has room for.</summary>
    public int RoomLeft => MaximumBooks - HeldBooks.Count;

    /// <summary>Whether it stands and has room for one more: what the Framework's filing job asks before it carries a book here (<see cref="IPhobosBookKeeper"/>).</summary>
    bool IPhobosBookKeeper.TakesOneMore => Spawned && RoomLeft > 0;

    /// <summary>Somebody sent with a book puts it in, whatever its storage settings say: the player asked for this one. Whether it went in.</summary>
    bool IPhobosBookKeeper.Brought(Pawn pawn, Book book)
    {
        if (!Spawned || RoomLeft <= 0 || pawn.carryTracker.CarriedThing != book) return false;
        if (!pawn.carryTracker.innerContainer.TryTransferToContainer(book, GetDirectlyHeldThings(), canMergeWithExistingStacks: false)) return false;
        if (Phobos.Radio.Seen.Wants("framework.tape-put-in", this)) Phobos.Radio.Seen.Note("framework.tape-put-in", this, book.LabelCap);
        return true;
    }

    /// <summary>Takes one thing off it and puts it down beside it, forbidden, as a bookcase's own tab does: else a hauler would bring it straight back.</summary>
    public void TakeDown(Book book) => BookHolders.TakeDown(book, this);

    // ---- What is said of it ----

    public override string GetInspectString()
    {
        string own = base.GetInspectString();
        int tapes = TapesHeld;
        if (!Spawned || tapes == 0) return own;
        return own + "\n" + "PhobosTapes_ShelfHolds".Translate(tapes.Named("COUNT")).Resolve();
    }

    public override IEnumerable<FloatMenuOption> GetFloatMenuOptions(Pawn selPawn)
    {
        bool all = HeldBooks.Count <= MenuNames;
        foreach (ThingComp comp in AllComps)
            foreach (FloatMenuOption option in comp.CompFloatMenuOptions(selPawn)) yield return option;
        foreach (Book book in HeldBooks)
        {
            if (!all && book is IPhobosNotRead) continue;
            foreach (FloatMenuOption option in book.GetFloatMenuOptions(selPawn)) yield return option;
        }
    }
}

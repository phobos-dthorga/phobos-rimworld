using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Dispatches;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What an ally drops when asked.</summary>
public enum SupplyKind
{
    Food,
    Medicine,
    Materials,
}

/// <summary>
/// Allied supply drops as other code has asked for them since D'thorga Framework 0.306.0 (docs/development/airdrop.md, "Allied supply drops"; the owner's cards of 26 Nov 2026).
/// Since 0.448.0 they are a dispatch (<c>PhobosDispatch_SupplyDrop</c>, docs/development/faction-dispatches.md, FD7), with its figures in that Def and its orders in
/// <see cref="GameComponent_PhobosDispatches"/>. This keeps the old way of asking, and hands over, once, what an older save still has on its way.
/// </summary>
public sealed class GameComponent_PhobosSupplyDrops : GameComponent
{
    public const string DispatchName = "PhobosDispatch_SupplyDrop";

    List<Pending>? pending;
    Dictionary<Faction, int>? lastAsked;
    List<Faction>? keys;
    List<int>? values;

    public GameComponent_PhobosSupplyDrops(Game game) { }

    public static GameComponent_PhobosSupplyDrops? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosSupplyDrops>();

    static PhobosDispatchDef Def => DefDatabase<PhobosDispatchDef>.GetNamed(DispatchName);

    /// <summary>The goodwill a request costs over the console.</summary>
    public static int GoodwillCost => Def.goodwill;

    /// <summary>The value of one drop, silver.</summary>
    public static float ValueSilver => Def.choices.Max(c => c.valueSilver);

    static string KeyOf(SupplyKind kind) => kind.ToString();

    public static string KindLabel(SupplyKind kind) => Def.Choice(KeyOf(kind))?.label.CapitalizeFirst() ?? kind.ToString();

    static DispatchPage? Page(Faction faction, Map map) => Def.Worker.Page(new DispatchAsk(faction, null, map, Faction.OfPlayer));

    /// <summary>Why this faction will not drop supplies on this map now, or null.</summary>
    public string? Refusal(Faction faction, Map map) => Page(faction, map)?.Refusal;

    /// <summary>Asks for a drop of this kind: the goodwill is spent now, and the drop comes in a few hours. <paramref name="goodwill"/> (Framework 0.361.0) is the price, the console's
    /// unless a caller sets its own (the Radio Framework's call, cheaper on a clean line).</summary>
    public void Request(Faction faction, Map map, SupplyKind kind, int? goodwill = null)
    {
        if (Page(faction, map)?.Offers.Find(o => o.Key == KeyOf(kind)) is { } offer) GameComponent_PhobosDispatches.Current?.Ask(offer, goodwill);
    }

    // ---- What an older save has on its way ----

    sealed class Pending : IExposable
    {
        public Faction? faction;
        public int mapId;
        public SupplyKind kind;
        public int due;

        public void ExposeData()
        {
            Scribe_References.Look(ref faction, "faction");
            Scribe_Values.Look(ref mapId, "mapId");
            Scribe_Values.Look(ref kind, "kind");
            Scribe_Values.Look(ref due, "due");
        }
    }

    /// <summary>Only an older save has these; they are read, handed over once the game is whole, and never written again.</summary>
    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) return;
        Scribe_Collections.Look(ref pending, "PhobosSupply_Pending", LookMode.Deep);
        // The game fills such a list as it resolves references, and expects one to fill.
        if (Scribe.mode == LoadSaveMode.LoadingVars || lastAsked != null)
            Scribe_Collections.Look(ref lastAsked, "PhobosSupply_LastAsked", LookMode.Reference, LookMode.Value, ref keys, ref values);
    }

    public override void FinalizeInit()
    {
        if (pending == null && lastAsked == null || GameComponent_PhobosDispatches.Current is not { } dispatches) return;
        foreach ((Faction faction, int tick) in lastAsked ?? new Dictionary<Faction, int>())
            if (faction != null) dispatches.NoteAsked(Def, faction, tick);
        foreach (Pending drop in pending ?? new List<Pending>())
        {
            if (drop?.faction == null || Def.Choice(KeyOf(drop.kind)) is not { } choice) continue;
            dispatches.Add(new DispatchOrder
            {
                def = Def, sender = drop.faction, receiver = Faction.OfPlayer, target = DispatchTarget_Colony.ForSavedMap(drop.mapId), key = choice.key,
                goods = DispatchWorker_Choices.Goods(choice), goodwill = Def.goodwill, asked = Find.TickManager.TicksGame, due = drop.due,
            });
            Seen.Note("dispatch.carried-over", null, choice.key);
        }
        pending = null;
        lastAsked = null;
    }
}

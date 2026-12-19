using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// Which factions a merchant or a town's shop belongs with (Framework 0.736.0; docs/development/trade-stock.md, "Introductions", the owner's card
/// of 16 Dec 2026: "Industrial outlanders"): factions by name, and any faction like the ones that send the caravan kinds named, at a tech level
/// or above. "Like" reads what a faction is from the caravans it sends, so another mod's outlanders, which inherit the game's outlander
/// caravans, are found without being named, and medieval, classical, tribal or pirate factions, which send others, are not.
/// </summary>
public sealed class FactionChoice
{
    /// <summary>Factions by name; each needs <c>MayRequire</c> where it comes from a DLC or another mod.</summary>
    public List<FactionDef> factions = new();
    /// <summary>Any faction whose caravans include one of these kinds is taken, at <see cref="minTechLevel"/> or above.</summary>
    public List<TraderKindDef> like = new();
    /// <summary>The least tech level a faction found by <see cref="like"/> has [A]; a faction named in <see cref="factions"/> is taken whatever its own.</summary>
    public TechLevel minTechLevel = TechLevel.Industrial;

    /// <summary>Whether this faction is one of the choice's: never the player's, nor a hidden one.</summary>
    public bool Takes(FactionDef? def)
    {
        if (def == null || def.isPlayer || def.hidden) return false;
        if (factions.Contains(def)) return true;
        return like.Count > 0 && def.techLevel >= minTechLevel && def.caravanTraderKinds != null && def.caravanTraderKinds.Any(like.Contains);
    }
}

/// <summary>
/// What a merchant kind of ours says about itself (Framework 0.736.0), on its TraderKindDef: who sends it as a caravan, whether it is introduced
/// to a colony with a letter and a first visit, and whether a faction not your ally may be asked for one. Other modders put it on a merchant of
/// their own and the Framework does the rest.
/// </summary>
public sealed class PhobosMerchantExtension : DefModExtension
{
    /// <summary>The factions that send this kind as a caravan; it joins each one's caravan kinds at start-up. Null for a ship or a shop.</summary>
    public FactionChoice? sentBy;
    /// <summary>Named in the letter that introduces our merchants, and the first of its kind to come is this one, once in a game.</summary>
    public bool introduce = true;
    /// <summary>A faction that is not at war with the colony may be asked for one (by radio, where a mod gives it), not only an ally.</summary>
    public bool neutralMayAsk;

    public static PhobosMerchantExtension? Of(TraderKindDef? kind) => kind?.GetModExtension<PhobosMerchantExtension>();
}

/// <summary>
/// Our merchants as a whole (Framework 0.736.0): the list of them, who sends each, and joining each to its factions' caravan kinds once, at
/// start-up, so every path that draws a caravan kind (the game's arrivals, its comms console, our radio calls and road parties) meets them.
/// <para><b>Cost:</b> one pass over factions and trader kinds at start-up; nothing after.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class Merchants
{
    /// <summary>Every trader kind that carries our extension, in load order.</summary>
    public static readonly List<TraderKindDef> All;

    static Merchants()
    {
        All = DefDatabase<TraderKindDef>.AllDefsListForReading.Where(static kind => PhobosMerchantExtension.Of(kind) != null).ToList();
        int joined = 0;
        foreach (TraderKindDef kind in All)
        {
            if (PhobosMerchantExtension.Of(kind)!.sentBy is not { } choice) continue;
            if (kind.orbital)
            {
                FrameworkMod.Logger.Warn(kind.defName + " is a ship: a ship comes from orbit, so its sentBy is not read.");
                continue;
            }
            foreach (FactionDef faction in DefDatabase<FactionDef>.AllDefsListForReading)
            {
                if (!choice.Takes(faction)) continue;
                faction.caravanTraderKinds ??= new List<TraderKindDef>();
                if (faction.caravanTraderKinds.Contains(kind)) continue;
                faction.caravanTraderKinds.Add(kind);
                joined++;
            }
        }
        if (FrameworkMod.Logger.DebugEnabled) FrameworkMod.Logger.Debug("Merchants: " + All.Count + " kinds; " + joined + " joined to factions' caravans.");
    }

    /// <summary>The factions of this game that send this kind as a caravan.</summary>
    public static IEnumerable<Faction> Senders(TraderKindDef kind) =>
        Find.FactionManager.AllFactionsListForReading.Where(faction => !faction.IsPlayer && !faction.defeated && faction.def.caravanTraderKinds?.Contains(kind) == true);

    /// <summary>Whether any colonist at home could trade with this kind from this faction (an empire's permit, a title).</summary>
    public static bool Tradable(Map map, Faction? faction, TraderKindDef kind) =>
        kind.permitRequiredForTrading == null && kind.TitleRequiredToTrade == null
        || faction != null && map.mapPawns.FreeColonists.Any(pawn => pawn.CanTradeWith(faction, kind).Accepted);
}

/// <summary>
/// The introductions (Framework 0.736.0; docs/development/trade-stock.md, "Introductions", the owner's cards of 16 Dec 2026): once in a game, a
/// letter names our merchants, who sends them and where a town keeps a shop of ours; and the first of each kind to come, as a caravan or a ship,
/// is that merchant, once. Behind <see cref="FrameworkSettings.merchantIntroductions"/>. The game's storyteller still decides when a caravan or
/// a ship comes and which faction sends it; only the kind of the first one is ours.
/// <para>Saved: which merchants were introduced and which have come. A kind that came by itself before the letter is never forced again.</para>
/// </summary>
public sealed class GameComponent_PhobosMerchants : GameComponent
{
    /// <summary>How long a new colony waits for the letter: a day [A], after the game's own opening letters and the first steps.</summary>
    const int NewColonyDelayTicks = GenDate.TicksPerDay;
    /// <summary>How long after a load the letter waits: an hour [A], so it does not land on the loading screen's letters.</summary>
    const int AfterLoadTicks = GenDate.TicksPerHour;
    const int LookEvery = GenTicks.TickLongInterval;

    internal HashSet<string> introduced = new();
    internal HashSet<string> came = new();
    /// <summary>When this game was loaded or started: not saved, set again at every load.</summary>
    int loadedAt = -1;

    public GameComponent_PhobosMerchants(Game game)
    {
    }

    public static GameComponent_PhobosMerchants? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosMerchants>();

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref introduced, "PhobosMerchants_Introduced", LookMode.Value);
        Scribe_Collections.Look(ref came, "PhobosMerchants_Came", LookMode.Value);
        introduced ??= new HashSet<string>();
        came ??= new HashSet<string>();
    }

    public override void FinalizeInit() => loadedAt = Find.TickManager.TicksGame;

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % LookEvery != 0 || !FrameworkMod.Settings.merchantIntroductions) return;
        if (now < NewColonyDelayTicks || loadedAt >= 0 && now - loadedAt < AfterLoadTicks) return;
        MerchantIntroductions.SendIfDue(this);
    }

    /// <summary>Whether this kind waits for its first visit: introduced by us, and none of it has come yet.</summary>
    internal bool Waits(TraderKindDef kind) => PhobosMerchantExtension.Of(kind) is { introduce: true } && !came.Contains(kind.defName);

    internal void Came(TraderKindDef kind)
    {
        if (PhobosMerchantExtension.Of(kind) != null) came.Add(kind.defName);
    }
}

/// <summary>The introductions' service: the letter, and the first visit's choice of kind.</summary>
public static class MerchantIntroductions
{
    /// <summary>How many towns with a shop the letter names [A], nearest first.</summary>
    const int TownsNamed = 4;

    /// <summary>
    /// Lines another mod adds to the letter, for a way of meeting our merchants it gives (Signals and Society: asking for one by radio). Each is
    /// asked with the merchants being introduced and returns a line, or null for none.
    /// </summary>
    public static readonly List<System.Func<IReadOnlyList<TraderKindDef>, string?>> ExtraLines = new();

    static readonly MethodInfo? canSpawn = AccessTools.Method(typeof(IncidentWorker_OrbitalTraderArrival), "CanSpawn");

    /// <summary>Sends the letter for merchants not yet introduced, if there is any home to send it to.</summary>
    internal static void SendIfDue(GameComponent_PhobosMerchants store)
    {
        List<TraderKindDef> fresh = Merchants.All.Where(kind => PhobosMerchantExtension.Of(kind)!.introduce && !store.introduced.Contains(kind.defName)).ToList();
        if (fresh.Count == 0 || Find.AnyPlayerHomeMap is not { } home) return;
        foreach (TraderKindDef kind in fresh) store.introduced.Add(kind.defName);
        string text = Letter(fresh, home);
        Find.LetterStack.ReceiveLetter("PhobosMerchants_LetterLabel".Translate(), text, LetterDefOf.PositiveEvent);
        if (Seen.Wants("framework.merchant-letter"))
            Seen.Note("framework.merchant-letter", what: fresh.Count + " merchants", values: new[] { new KeyValuePair<string, double>("merchants", fresh.Count) });
    }

    /// <summary>The letter's text: each merchant by name, then how it comes; then the nearest towns with a shop; then other mods' lines.</summary>
    public static string Letter(IReadOnlyList<TraderKindDef> kinds, Map home)
    {
        var lines = new List<string>();
        foreach (IGrouping<string, TraderKindDef> merchant in kinds.GroupBy(static kind => kind.label))
        {
            var ways = new List<string>();
            foreach (TraderKindDef kind in merchant)
            {
                if (kind.orbital) ways.Add("PhobosMerchants_ByShip".Translate().Resolve());
                else if (PhobosMerchantExtension.Of(kind)?.sentBy != null) ways.Add(CaravanWay(kind));
            }
            if (ways.Count == 0) continue;
            lines.Add("- " + "PhobosMerchants_Line".Translate(merchant.Key.CapitalizeFirst().Named("MERCHANT"), string.Join("; ", ways).Named("WAYS")).Resolve());
        }
        string text = "PhobosMerchants_LetterIntro".Translate().Resolve() + "\n\n" + string.Join("\n", lines);
        string? towns = ShopTowns(home);
        if (towns != null) text += "\n\n" + towns;
        foreach (System.Func<IReadOnlyList<TraderKindDef>, string?> extra in ExtraLines)
            if (extra(kinds) is { Length: > 0 } line) text += "\n\n" + line;
        if (FrameworkMod.Settings.merchantIntroductions) text += "\n\n" + "PhobosMerchants_FirstVisit".Translate().Resolve();
        return text;
    }

    /// <summary>"caravans from" the factions at peace with the colony, or why none comes.</summary>
    static string CaravanWay(TraderKindDef kind)
    {
        List<Faction> senders = Merchants.Senders(kind).ToList();
        List<Faction> peace = senders.Where(static faction => !faction.HostileTo(Faction.OfPlayer)).ToList();
        if (peace.Count > 0)
            return "PhobosMerchants_ByCaravan".Translate(string.Join(", ", peace.Select(static faction => faction.Name)).Named("FACTIONS")).Resolve();
        if (senders.Count > 0)
            return "PhobosMerchants_ByCaravanAtWar".Translate(string.Join(", ", senders.Select(static faction => faction.Name)).Named("FACTIONS")).Resolve();
        return "PhobosMerchants_ByCaravanNone".Translate().Resolve();
    }

    /// <summary>The nearest towns at peace with the colony that keep a shop of ours, with the shop and the distance; null with none.</summary>
    static string? ShopTowns(Map home)
    {
        var found = new List<(Settlement town, string shop, float tiles)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false } faction || faction.HostileTo(Faction.OfPlayer) || !WorldPlaces.SameLayer(home.Tile, town.Tile)) continue;
            foreach (PhobosTownShopDef shop in TownShops.ShopDefs)
                if (shop.KeptAt(town)) found.Add((town, shop.label, WorldPlaces.TilesApart(home.Tile, town.Tile)));
        }
        if (found.Count == 0) return null;
        IEnumerable<string> named = found.OrderBy(static each => each.tiles).Take(TownsNamed)
            .Select(each => "- " + "PhobosMerchants_ShopTown".Translate(each.town.LabelCap.Named("TOWN"), each.town.Faction.Name.Named("FACTION"),
                each.shop.Named("SHOP"), ((int)System.Math.Round(each.tiles)).Named("TILES")).Resolve());
        return "PhobosMerchants_ShopTowns".Translate(found.Count.Named("COUNT")).Resolve() + "\n" + string.Join("\n", named);
    }

    /// <summary>
    /// The kind a caravan from this faction to this home is, when it is the first of a merchant of ours waiting for its visit; null otherwise,
    /// and the game draws as it always does. Noted as come once chosen, so two caravans on their way are never both the first.
    /// </summary>
    public static TraderKindDef? FirstCaravan(Map map, Faction faction)
    {
        if (!FrameworkMod.Settings.merchantIntroductions || GameComponent_PhobosMerchants.Current is not { } store || !map.IsPlayerHome) return null;
        List<TraderKindDef>? kinds = faction.def.caravanTraderKinds;
        if (kinds == null) return null;
        foreach (TraderKindDef kind in kinds)
        {
            if (!store.Waits(kind) || !Merchants.Tradable(map, faction, kind)) continue;
            store.Came(kind);
            if (Seen.Wants("framework.merchant-first-visit", variant: "caravan")) Seen.Note("framework.merchant-first-visit", what: kind.defName + " to " + map.Parent.LabelCap, variant: "caravan");
            return kind;
        }
        return null;
    }

    /// <summary>The kind a trade ship over this home is, when it is the first of a merchant ship of ours waiting for its visit; null otherwise.</summary>
    public static TraderKindDef? FirstShip(Map map, IncidentWorker worker)
    {
        if (!FrameworkMod.Settings.merchantIntroductions || GameComponent_PhobosMerchants.Current is not { } store || !map.IsPlayerHome) return null;
        foreach (TraderKindDef kind in Merchants.All)
        {
            if (!kind.orbital || !store.Waits(kind) || canSpawn?.Invoke(worker, new object[] { map, kind }) is not true) continue;
            store.Came(kind);
            if (Seen.Wants("framework.merchant-first-visit", variant: "ship")) Seen.Note("framework.merchant-first-visit", what: kind.defName + " over " + map.Parent.LabelCap, variant: "ship");
            return kind;
        }
        return null;
    }
}

/// <summary>
/// The first caravan of a merchant of ours (Framework 0.736.0): once the game has chosen the faction of a trader caravan to a home, and before
/// it draws the kind, the kind is ours when one of that faction's waits for its first visit. A caravan asked for (its kind already given) is
/// left alone. <b>Cost:</b> a list look per trader caravan.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_NeutralGroup), "TryResolveParmsGeneral")]
public static class Patch_NeutralGroup_TryResolveParmsGeneral_FirstMerchant
{
    public static void Postfix(IncidentWorker_NeutralGroup __instance, IncidentParms parms, bool __result)
    {
        if (!__result || __instance is not IncidentWorker_TraderCaravanArrival || parms.traderKind != null || parms.quest != null) return;
        if (parms.target is not Map map || parms.faction is not { } faction || faction.HostileTo(Faction.OfPlayer)) return;
        if (MerchantIntroductions.FirstCaravan(map, faction) is { } kind) parms.traderKind = kind;
    }
}

/// <summary>A caravan of any of our kinds that comes counts as its first visit (Framework 0.736.0), however it was sent.</summary>
[HarmonyPatch(typeof(IncidentWorker_TraderCaravanArrival), "TryExecuteWorker")]
public static class Patch_TraderCaravanArrival_TryExecuteWorker_MerchantCame
{
    public static void Postfix(IncidentParms parms, bool __result)
    {
        if (__result && parms.traderKind != null) GameComponent_PhobosMerchants.Current?.Came(parms.traderKind);
    }
}

/// <summary>
/// The first trade ship of a merchant of ours (Framework 0.736.0): a ship whose kind is not yet given is ours when one waits for its first
/// visit and could come to this home; otherwise the game draws. <b>Cost:</b> a look over our ship kinds per trade ship.
/// </summary>
[HarmonyPatch(typeof(IncidentWorker_OrbitalTraderArrival), "TryExecuteWorker")]
public static class Patch_OrbitalTraderArrival_TryExecuteWorker_FirstMerchant
{
    public static void Prefix(IncidentWorker_OrbitalTraderArrival __instance, IncidentParms parms)
    {
        if (parms.traderKind == null && parms.quest == null && parms.target is Map map && MerchantIntroductions.FirstShip(map, __instance) is { } kind)
            parms.traderKind = kind;
    }
}

/// <summary>A trade ship of any of our kinds that comes counts as its first visit (Framework 0.736.0), however it was sent.</summary>
[HarmonyPatch(typeof(PassingShipManager), nameof(PassingShipManager.AddShip))]
public static class Patch_PassingShipManager_AddShip_MerchantCame
{
    public static void Postfix(PassingShip vis)
    {
        if (vis is TradeShip { def: { } kind }) GameComponent_PhobosMerchants.Current?.Came(kind);
    }
}

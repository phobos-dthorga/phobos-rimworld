using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Meeting a party on the road (Framework 0.558.0; docs/development/living-region.md, LR37; the owner's card of 9 Dec 2026: "real world object ...
/// because I want the ability to ambush/attack, if the player so chooses", and attacking on by default). A caravan of the player's stopped on a
/// found party's tile can <b>trade</b> with it, in the game's own trade window, or <b>attack</b> it: the party's faction turns hostile as the game
/// does when one of its towns is attacked, and the caravan fights the party's own people, made as the game makes a trader caravan, with their goods.
/// The core asks the sender whether attacking is allowed and tells it of each trade and attack; who else hears is the sender's.
/// <para>It never adds a threat to the colony (src/AGENTS.md, the storyteller's choices): the fight happens only where the player sends people.</para>
/// <para>Cost: nothing per tick. A party waiting for a caravan looks at the player's caravans every 250 ticks (the step it already takes); stock is
/// made once, when the trade window first opens; the fight's map is the game's own, made when the caravan goes in.</para>
/// </summary>
public static class RoadParties
{
    /// <summary>Whether the player may attack a party (a sender's setting). Null offers no attack.</summary>
    public static Func<bool>? MayAttack { get; set; }

    /// <summary>Told after a party is attacked, its faction already hostile: the party (about to leave the world map) and the caravan.</summary>
    public static Action<WorldObject_PhobosRoadTraveller, Caravan>? Attacked { get; set; }

    /// <summary>A town's vehicles for its parties (Framework 0.561.0, LR38), filled by the vehicles' assembly while VehicleRaid Framework is on; null takes none.</summary>
    public static IRoadPartyVehicles? Vehicles { get; set; }

    /// <summary>Told when a trade window with a party opens.</summary>
    public static Action<WorldObject_PhobosRoadTraveller, Caravan>? Traded { get; set; }

    /// <summary>The longest a party waits on its way for a caravan of the player's stopped with it, in ticks (authored [A]: half a day).</summary>
    public const int MostWaitTicks = GenDate.TicksPerDay / 2;

    /// <summary>The party's strength in a fight, in raid points (authored [A]: a modest caravan with its guards).</summary>
    public const float FightPoints = 400f;

    static readonly Texture2D TradeIcon = KitIcons.Get("UI/Commands/Trade");
    static readonly Texture2D AttackIcon = KitIcons.Get("UI/Commands/AttackSettlement");

    /// <summary>Whether a caravan of the player's is stopped on this tile.</summary>
    internal static bool Met(PlanetTile tile) => Find.WorldObjects.Caravans.Any(c => c.IsPlayerControlled && c.Tile == tile && !c.pather.Moving);

    /// <summary>Why this caravan cannot trade with the party now, or null.</summary>
    public static string? WhyNoTrade(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        if (party.Faction == null || party.Faction.HostileTo(Faction.OfPlayer)) return "PhobosRoad_PartyNoTradeHostile".Translate().Resolve();
        if (caravan.pather.Moving) return "PhobosRoad_PartyMoving".Translate().Resolve();
        if (party.Trader.TraderKind == null) return "PhobosRoad_PartyNoGoods".Translate().Resolve();
        if (Negotiator(party, caravan) == null) return "PhobosRoad_PartyNoNegotiator".Translate().Resolve();
        return null;
    }

    static Pawn? Negotiator(WorldObject_PhobosRoadTraveller party, Caravan caravan) => BestCaravanPawnUtility.FindBestNegotiator(caravan, party.Faction, party.Trader.TraderKind);

    /// <summary>Why this caravan cannot attack the party now, or null.</summary>
    public static string? WhyNoAttack(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        if (caravan.pather.Moving) return "PhobosRoad_PartyMoving".Translate().Resolve();
        if (!caravan.PawnsListForReading.Any(static p => p.IsColonist && !p.Downed && !p.WorkTagIsDisabled(WorkTags.Violent)))
            return "PhobosRoad_PartyNoFighters".Translate().Resolve();
        return null;
    }

    internal static IEnumerable<Gizmo> Gizmos(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        if (!party.Shown || !caravan.IsPlayerControlled) yield break;
        yield return TradeGizmo(party, caravan);
        if (MayAttack?.Invoke() != true || party.Faction == null) yield break;
        var attack = new Command_Action
        {
            defaultLabel = "PhobosRoad_PartyAttack".Translate(),
            defaultDesc = (party.Faction.HostileTo(Faction.OfPlayer) ? "PhobosRoad_PartyAttackHostileDesc" : "PhobosRoad_PartyAttackDesc").Translate(party.Faction.Name.Named("FACTION")),
            icon = AttackIcon,
            action = () => Attack(party, caravan),
        };
        if (WhyNoAttack(party, caravan) is { } noAttack) attack.Disable(noAttack);
        yield return attack;
    }

    /// <summary>The Trade button, greyed with its reason where the caravan cannot trade (Framework 0.615.0: shared with ships met at sea, LR44).</summary>
    internal static Command_Action TradeGizmo(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        var trade = new Command_Action
        {
            defaultLabel = "PhobosRoad_PartyTrade".Translate(),
            defaultDesc = "PhobosRoad_PartyTradeDesc".Translate(party.Faction.Name.Named("FACTION")),
            icon = TradeIcon,
            action = () => Trade(party, caravan),
        };
        if (WhyNoTrade(party, caravan) is { } noTrade) trade.Disable(noTrade);
        return trade;
    }

    /// <summary>The icon of the Attack button, shared with boarding a ship at sea.</summary>
    internal static Texture2D AttackButton => AttackIcon;

    /// <summary>Opens the game's trade window with the party; its goods are made the first time.</summary>
    public static void Trade(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        if (WhyNoTrade(party, caravan) != null || Negotiator(party, caravan) is not { } negotiator) return;
        Find.WindowStack.Add(new Dialog_Trade(negotiator, party.Trader));
        Traded?.Invoke(party, caravan);
        if (Seen.Wants("road.party-trade", negotiator)) Seen.Note("road.party-trade", negotiator, party.Faction.Name);
    }

    /// <summary>
    /// The caravan falls on the party: its faction turns hostile as when one of its towns is attacked [C: the game's settlement attack loses
    /// the goodwill that makes a faction hostile], the party becomes a fight on its tile, and the caravan goes in.
    /// </summary>
    public static void Attack(WorldObject_PhobosRoadTraveller party, Caravan caravan)
    {
        if (WhyNoAttack(party, caravan) != null || party.Faction is not { } faction) return;
        if (!faction.HostileTo(Faction.OfPlayer))
            faction.TryAffectGoodwillWith(Faction.OfPlayer, Faction.OfPlayer.GoodwillToMakeHostile(faction), canSendMessage: true, canSendHostilityLetter: true,
                RoadPartyDefOf.PhobosRoad_AttackedTraders);
        var site = (WorldObject_PhobosRoadFight)SiteMaker.MakeSite(RoadPartyDefOf.PhobosRoad_FightPart, party.Tile, faction, ifHostileThenMustRemainHostile: false,
            worldObjectDef: RoadPartyDefOf.PhobosRoad_Fight);
        site.Set(party);
        Find.WorldObjects.Add(site);
        GameComponent_PhobosWars.Current?.NoteColonyWrong(faction, PhobosColonyWrongKind.PartyAttacked, party.Tile, Find.TickManager.TicksGame);
        Attacked?.Invoke(party, caravan);
        if (Seen.Wants("road.party-attack", null)) Seen.Note("road.party-attack", null, faction.Name + " from " + party.fromName);
        party.Destroy();
        new CaravanArrivalAction_VisitSite(site).Arrived(caravan);
    }
}

/// <summary>
/// A party's goods for trading (LR37): a trader of one of its faction's caravan kinds, chosen when the party sets out, stocked as the game stocks a
/// trader the first time the window opens. Bought and sold as at a town, from and into the caravan (the game's <c>Settlement_TraderTracker</c> is the pattern).
/// </summary>
public sealed class RoadPartyTrader : ITrader, IThingHolder, IExposable
{
    readonly WorldObject_PhobosRoadTraveller party;
    TraderKindDef? kind;
    ThingOwner<Thing>? stock;

    public RoadPartyTrader(WorldObject_PhobosRoadTraveller party) => this.party = party;

    internal void Choose(Faction faction) =>
        kind = Trade.CaravanKinds.Pick(faction);

    public TraderKindDef TraderKind => kind!;

    public IEnumerable<Thing> Goods => Stock.InnerListForReading;

    /// <summary>Whether its goods have been made yet (Framework 0.652.0): asking for <see cref="Goods"/> makes them, so a reader that only wants to
    /// know asks this first.</summary>
    public bool GoodsMade => stock != null;

    /// <summary>Puts its made goods back, so the next meeting makes them again (a ship whose figures changed, LR45).</summary>
    internal void Unmake()
    {
        if (stock == null) return;
        stock.ClearAndDestroyContents();
        stock = null;
    }

    ThingOwner<Thing> Stock
    {
        get
        {
            if (stock != null) return stock;
            stock = new ThingOwner<Thing>(this) { dontTickContents = true };
            if (kind != null && party.Faction != null)
                stock.TryAddRangeOrTransfer(party.MakeGoods(kind));
            foreach (Thing thing in stock)
                if (thing is Pawn pawn) Find.WorldPawns.PassToWorld(pawn);
            return stock;
        }
    }

    public int RandomPriceFactorSeed => Gen.HashCombineInt(party.ID, 1933327354);

    public string TraderName => "PhobosRoad_PartyTraderName".Translate((party.Faction?.Name ?? "?").Named("FACTION"), party.fromName.Named("FROM")).Resolve();

    public bool CanTradeNow => kind != null && party.Faction != null && !party.Faction.HostileTo(Faction.OfPlayer);

    /// <summary>As at a town (the game's 0.02).</summary>
    public float TradePriceImprovementOffsetForPlayer => 0.02f;

    public Faction Faction => party.Faction;

    public TradeCurrency TradeCurrency => kind?.tradeCurrency ?? TradeCurrency.Silver;

    public IEnumerable<Thing> ColonyThingsWillingToBuy(Pawn playerNegotiator)
    {
        Caravan caravan = playerNegotiator.GetCaravan();
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan)) yield return item;
        foreach (Pawn pawn in caravan.PawnsListForReading)
            if (!caravan.IsOwner(pawn)) yield return pawn;
    }

    public void GiveSoldThingToTrader(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        Caravan caravan = playerNegotiator.GetCaravan();
        Thing thing = toGive.SplitOff(countToGive);
        thing.PreTraded(TradeAction.PlayerSells, playerNegotiator, this);
        if (toGive is Pawn pawn)
        {
            CaravanInventoryUtility.MoveAllInventoryToSomeoneElse(pawn, caravan.PawnsListForReading);
            if (!pawn.RaceProps.Humanlike && !Stock.TryAdd(pawn, canMergeWithExistingStacks: false)) pawn.Destroy();
        }
        else if (!Stock.TryAdd(thing, canMergeWithExistingStacks: false)) thing.Destroy();
    }

    public void GiveSoldThingToPlayer(Thing toGive, int countToGive, Pawn playerNegotiator)
    {
        Caravan caravan = playerNegotiator.GetCaravan();
        Thing thing = toGive.SplitOff(countToGive);
        thing.PreTraded(TradeAction.PlayerBuys, playerNegotiator, this);
        if (thing is Pawn bought)
        {
            caravan.AddPawn(bought, addCarriedPawnToWorldPawnsIfAny: true);
            return;
        }
        if (CaravanInventoryUtility.FindPawnToMoveInventoryTo(thing, caravan.PawnsListForReading, null) is not { } carrier || !carrier.inventory.innerContainer.TryAdd(thing))
        {
            // Nobody can carry it: it stays with the party, never lost.
            Stock.TryAdd(thing, canMergeWithExistingStacks: true);
        }
    }

    public IThingHolder ParentHolder => party;

    public ThingOwner GetDirectlyHeldThings() => Stock;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, GetDirectlyHeldThings());

    public void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "PhobosRoad_TraderKind");
        // Animals and people in the stock are the world's own (Stock passes them to it), so they are saved here by who they are, never a
        // second time in full (Framework 0.802.1: one bison was in the owner's save twice).
        Phobos.Framework.Persistence.WorldPawnHolds.Look(stock, ref stockPawns, "PhobosRoad_StockPawns", after: false);
        Scribe_Deep.Look(ref stock, "PhobosRoad_Stock", this);
        Phobos.Framework.Persistence.WorldPawnHolds.Look(stock, ref stockPawns, "PhobosRoad_StockPawns", after: true);
    }

    /// <summary>The stock's world pawns, only for the moment of saving and loading (<see cref="Phobos.Framework.Persistence.WorldPawnHolds"/>).</summary>
    List<Pawn>? stockPawns;

    /// <summary>What is left when the party is gone from the map; pawns in the stock are world pawns and stay as the game keeps them.</summary>
    internal void Clear()
    {
        if (stock == null) return;
        for (int i = stock.Count - 1; i >= 0; i--)
        {
            Thing thing = stock[i];
            stock.Remove(thing);
            if (thing is not Pawn && !thing.Destroyed) thing.Destroy();
        }
        stock = null;
    }
}

[DefOf]
public static class RoadPartyDefOf
{
    public static WorldObjectDef PhobosRoad_Fight = null!;
    public static SitePartDef PhobosRoad_FightPart = null!;
    public static HistoryEventDef PhobosRoad_AttackedTraders = null!;

    static RoadPartyDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RoadPartyDefOf));
}

/// <summary>
/// The fight with a party the player attacked (LR37): the party's own people, made as the game makes a trader caravan of their kind (traders, carriers
/// with the goods, and guards), standing by their goods near the middle of the map. What the player wins is what they carried. The place goes an hour
/// after the caravan leaves.
/// </summary>
public sealed class WorldObject_PhobosRoadFight : Site
{
    TraderKindDef? kind;
    ThingDef? vehicle;
    string fromName = "", toName = "";
    bool made;

    internal void Set(WorldObject_PhobosRoadTraveller party) => (kind, vehicle, fromName, toName) = (party.Trader.TraderKind, party.vehicle, party.fromName, party.toName);

    /// <summary>The map is being made: the party's people, and what they carry.</summary>
    internal void Arrive(Map map, IntVec3 at)
    {
        if (made || Faction is not { defeated: false } faction) return;
        made = true;
        PawnGroupKindDef kindOfGroup = kind != null && faction.def.pawnGroupMakers?.Any(static g => g.kindDef == PawnGroupKindDefOf.Trader) == true
            ? PawnGroupKindDefOf.Trader : PawnGroupKindDefOf.Combat;
        var parms = new PawnGroupMakerParms
        {
            groupKind = kindOfGroup, faction = faction, tile = map.Tile, traderKind = kind, dontUseSingleUseRocketLaunchers = true,
            points = Mathf.Max(RoadParties.FightPoints, faction.def.MinPointsToGeneratePawnGroup(kindOfGroup)),
        };
        List<Pawn> group = PawnGroupMakerUtility.GeneratePawns(parms).ToList();
        foreach (Pawn pawn in group)
        {
            if (!CellFinder.TryFindRandomCellNear(at, map, 6, c => c.Standable(map) && c.GetFirstPawn(map) == null, out IntVec3 cell)) cell = at;
            GenSpawn.Spawn(pawn, cell, map);
        }
        if (group.Count > 0) LordMaker.MakeNewLord(faction, new LordJob_DefendPoint(at, 8f, 12f, addFleeToil: true), map, group);
        // LR38: the town's vehicle that rode with them stands parked by their goods, nobody in it; theirs until somebody takes it.
        if (vehicle != null && RoadParties.Vehicles?.Park(vehicle, faction, map, at) is { } parked && Seen.Wants("road.party-vehicle", parked))
            Seen.Note("road.party-vehicle", parked, vehicle.LabelCap + " of " + faction.Name);
        if (Seen.Wants("road.party-fight", null)) Seen.Note("road.party-fight", group.FirstOrDefault(), group.Count + " of " + faction.Name);
    }

    internal string ArrivedText => "PhobosRoad_FightArrived".Translate((Faction?.Name ?? "?").Named("FACTION"), fromName.Named("FROM"), toName.Named("TO")).Resolve();

    public override void Notify_MyMapAboutToBeRemoved()
    {
        GetComponent<TimeoutComp>()?.StartTimeout(GenDate.TicksPerHour);
        base.Notify_MyMapAboutToBeRemoved();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref kind, "PhobosRoad_TraderKind");
        Scribe_Values.Look(ref fromName, "PhobosRoad_FromName", "");
        Scribe_Values.Look(ref toName, "PhobosRoad_ToName", "");
        Scribe_Values.Look(ref made, "PhobosRoad_Made");
        Scribe_Defs.Look(ref vehicle, "PhobosRoad_Vehicle");
    }
}

/// <summary>
/// A town's vehicles for its parties on the road (Framework 0.561.0; docs/development/living-region.md, LR38, with VehicleRaid Framework's town vehicles,
/// docs/development/vehicleraid-tie-in.md VR11): which one rides along, and parking it in a fight. The vehicles' assembly fills it.
/// </summary>
public interface IRoadPartyVehicles
{
    /// <summary>One of the vehicles this town keeps, to ride with a party it sends, or null for none this time.</summary>
    ThingDef? RideAlong(Settlement town);

    /// <summary>How many of the vehicles this town has at home go by land (Framework 0.861.0, FA39): those a raid's column may bring.</summary>
    int LandAtHome(Settlement town) => 0;

    /// <summary>Whether this vehicle goes by land (Framework 0.861.0, FA39): only those come with a raid met on the road.</summary>
    bool ByLand(ThingDef vehicle) => true;

    /// <summary>Whether this is a vehicle (Framework 0.861.0).</summary>
    bool IsVehicle(Thing thing) => false;

    /// <summary>Puts the vehicle on the fight's map near this cell, empty and the faction's; null where it cannot.</summary>
    Thing? Park(ThingDef vehicle, Faction faction, Map map, IntVec3 near);
}

public sealed class SitePartWorker_PhobosRoadFight : SitePartWorker
{
    public override string GetArrivedLetterPart(Map map, out LetterDef preferredLetterDef, out LookTargets lookTargets)
    {
        base.GetArrivedLetterPart(map, out preferredLetterDef, out lookTargets);
        return (map.Parent as WorldObject_PhobosRoadFight)?.ArrivedText ?? def.arrivedLetter;
    }
}

/// <summary>The party and its goods near the middle of the map.</summary>
public class GenStep_PhobosRoadFight : GenStep_Scatterer
{
    public override int SeedPart => 418920671;

    protected override bool CanScatterAt(IntVec3 c, Map map) => base.CanScatterAt(c, map) && c.Standable(map) && !c.Fogged(map) && !c.Roofed(map);

    protected override void ScatterAt(IntVec3 loc, Map map, GenStepParams parms, int count = 1)
    {
        (map.Parent as WorldObject_PhobosRoadFight)?.Arrive(map, loc);
        MapGenerator.SetVar("RectOfInterest", CellRect.CenteredOn(loc, 8, 8));
    }
}

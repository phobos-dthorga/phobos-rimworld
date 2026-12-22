using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Her standing order for a silent home (Framework 0.755.0; docs/development/strategic-submarine-tubes.md, TB17): written by the player before she sails,
/// opened once her crew has heard nothing from home by radio for 3 days (<see cref="StandingOrders.Silent"/>), and carried out by <see cref="StandingOrderRule"/>.
/// It only does what the player wrote: a strike goes at the place named then, through the same tubes, refusals and two keys as an order given by hand.
/// When home is heard again the order closes, and she answers to the player as before. A boat of another faction carries no order.
/// <para>Saved: the order, the named place, whether it is open, what she does, and whether she has sailed. Cost: one look an hour at each of the
/// player's boats with an order (<see cref="GameComponent_PhobosStandingOrders"/>).</para>
/// </summary>
public partial class CompPhobosLaunchTubes
{
    StandingOrderKind order;
    PlanetTile orderPlace = PlanetTile.Invalid;
    bool orderOpen;
    StandingAct orderAct;
    bool sailed;
    /// <summary>When it was written, in the game's ticks (Framework 0.852.0, LC26); -1 for one written before that was kept.</summary>
    int orderWritten = -1;
    /// <summary>Why the opened order waits, for her button's text; not saved, worked out again at the next hour.</summary>
    string? orderWaits;

    /// <summary>Her order, as written.</summary>
    public StandingOrderKind Order => order;

    /// <summary>Whether a silent home has opened her order.</summary>
    public bool OrderOpen => orderOpen;

    /// <summary>The player writes her order; "retaliate" names its place. Writing a new order closes an open one.</summary>
    public void WriteOrder(StandingOrderKind kind, PlanetTile place)
    {
        order = kind;
        orderWritten = kind == StandingOrderKind.None ? -1 : Find.TickManager.TicksGame;
        orderPlace = kind == StandingOrderKind.Retaliate ? place : PlanetTile.Invalid;
        orderOpen = false;
        sailed = false;
        orderWaits = null;
        string named = orderPlace.Valid ? WorldPlaces.Describe(orderPlace) : "";
        Messages.Message("PhobosStanding_Written".Translate(Vehicle.LabelShort.Named("BOAT"), OrderLabel(kind).Named("ORDER"), named.Named("PLACE")),
            Vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>The hour's look: opens the order once home is silent, carries it out, and closes it once home is heard again.</summary>
    public void OrderHour()
    {
        if (order == StandingOrderKind.None || Vehicle.Faction != Faction.OfPlayer || Vehicle.Destroyed) return;
        if (!StandingOrders.Silent(Vehicle))
        {
            if (!orderOpen) return;
            orderOpen = false;
            orderWaits = null;
            Find.LetterStack.ReceiveLetter("PhobosStanding_HeardLabel".Translate(Vehicle.LabelShort.Named("BOAT")),
                "PhobosStanding_HeardText".Translate(Vehicle.LabelShort.Named("BOAT")), LetterDefOf.PositiveEvent, new LookTargets(LookAt));
            return;
        }
        if (!orderOpen) Open();
        Carry();
    }

    void Open()
    {
        orderOpen = true;
        sailed = false;
        Pawn? captain = Captain;
        CaptainLeaning leaning = captain == null ? CaptainLeaning.Steady : StandingOrderRule.Leaning(
            captain.story?.traits?.HasTrait(TraitDefOf.Kind) == true,
            captain.needs?.mood is { } mood && captain.mindState?.mentalBreaker is { } breaker && mood.CurLevel < breaker.BreakThresholdMinor,
            captain.story?.traits is { } traits && (traits.HasTrait(TraitDefOf.Bloodlust) || traits.HasTrait(TraitDefOf.Psychopath)));
        orderAct = StandingOrderRule.Decide(order, orderPlace.Valid, leaning, AllyTowns().Any());
        string why = order == StandingOrderKind.Judgement && captain != null
            ? "PhobosStanding_Captain".Translate(captain.LabelShort.Named("CAPTAIN"), ("PhobosStanding_Leaning" + leaning).Translate().Named("LEANING")).Resolve()
            : "";
        Find.LetterStack.ReceiveLetter("PhobosStanding_OpenLabel".Translate(Vehicle.LabelShort.Named("BOAT")),
            "PhobosStanding_OpenText".Translate(Vehicle.LabelShort.Named("BOAT"), StandingOrderRule.SilentHours.Named("HOURS"), OrderLabel(order).Named("ORDER"),
                ActText().Named("ACT"), why.Named("WHY")),
            orderAct == StandingAct.Strike ? LetterDefOf.ThreatBig : LetterDefOf.NeutralEvent, new LookTargets(LookAt));
        if (Seen.Wants("framework.standing-order", Vehicle, orderAct.ToString()))
            Seen.Note("framework.standing-order", Vehicle, Vehicle.LabelShort + ": " + order, orderAct.ToString());
    }

    /// <summary>What the opened order does this hour: fire what she can at the named place, or sail for an ally once she is at sea.</summary>
    void Carry()
    {
        orderWaits = null;
        switch (orderAct)
        {
            case StandingAct.Strike:
                // Strike loads only, decoys first, so they draw a defence's fire ahead of the warheads (Framework 0.766.0, TB19); a satellite or a
                // chamber stays in its tube.
                int fired = 0;
                List<ThingDef> strikes = StrikeKinds.ToList();
                foreach (ThingDef kind in strikes)
                    while (Tubes.Contains(kind) && Refusal(kind) == null && MissileOrders.Refusal(From, PhobosLaunchLoadExtension.Of(kind), orderPlace) == null)
                    {
                        Strike(kind, orderPlace);
                        fired++;
                    }
                if (fired == 0 && strikes.Count > 0)
                    orderWaits = Refusal(strikes[0]) ?? strikes.Select(kind => MissileOrders.Refusal(From, PhobosLaunchLoadExtension.Of(kind), orderPlace)).FirstOrDefault(static why => why != null);
                break;
            case StandingAct.Ally when !sailed:
                if (Vehicle.GetVehicleCaravan() is not { } caravan)
                {
                    orderWaits = "PhobosStanding_WaitsAtSea".Translate().Resolve();
                    break;
                }
                foreach ((Settlement town, PlanetTile sea) in AllyTowns())
                    if (CaravanTravel.SendTo(caravan, sea))
                    {
                        sailed = true;
                        Messages.Message("PhobosStanding_Sails".Translate(Vehicle.LabelShort.Named("BOAT"), town.LabelCap.Named("TOWN")), caravan, MessageTypeDefOf.NeutralEvent);
                        break;
                    }
                if (!sailed) orderWaits = "PhobosStanding_NoAllyReach".Translate().Resolve();
                break;
        }
    }

    /// <summary>Her captain: the one on her roster where she keeps a watch bill (Framework 0.817.0, PE7: the owner's card pe-captain, "A captain
    /// named on her roster"), since her helm changes every eight hours; else whoever has her helm, or else the first of the player's people aboard.</summary>
    Pawn? Captain => Vehicle.GetComp<CompPhobosWatchBill>()?.Captain ?? HelmCaptain;

    Pawn? HelmCaptain => Vehicle.PawnsByHandlingType.TryGetValue(HandlingType.Movement, out List<Pawn>? helm) && helm is { Count: > 0 }
        ? helm[0]
        : Vehicle.AllPawnsAboard.FirstOrDefault(static pawn => pawn.IsColonist);

    /// <summary>Allied towns with sea beside them, nearest first, each with the sea tile she would wait on [agent's choice: the ten nearest are tried].</summary>
    IEnumerable<(Settlement Town, PlanetTile Sea)> AllyTowns()
    {
        PlanetTile from = From;
        if (!from.Valid) yield break;
        var beside = new List<PlanetTile>();
        foreach (Settlement town in Find.WorldObjects.Settlements
                     .Where(static town => town.Faction is { IsPlayer: false } faction && faction.PlayerRelationKind == FactionRelationKind.Ally)
                     .OrderBy(town => WorldPlaces.TilesApart(from, town.Tile)).Take(10))
        {
            beside.Clear();
            Find.WorldGrid.GetTileNeighbors(town.Tile, beside);
            PlanetTile sea = beside.FirstOrDefault(static tile => Find.WorldGrid[tile] is { WaterCovered: true });
            if (sea.Valid) yield return (town, sea);
        }
    }

    GlobalTargetInfo LookAt => Vehicle.Spawned ? new GlobalTargetInfo(Vehicle) : Vehicle.GetVehicleCaravan() is { } caravan ? new GlobalTargetInfo(caravan) : GlobalTargetInfo.Invalid;

    static string OrderLabel(StandingOrderKind kind) => ("PhobosStanding_Order" + kind).Translate().Resolve();

    string ActText() => orderAct switch
    {
        StandingAct.Strike => "PhobosStanding_ActStrike".Translate(WorldPlaces.Describe(orderPlace).Named("PLACE")).Resolve(),
        StandingAct.Ally => "PhobosStanding_ActAlly".Translate().Resolve(),
        _ => "PhobosStanding_ActHold".Translate().Resolve(),
    };

    Gizmo OrderButton()
    {
        string state = !orderOpen ? "PhobosStanding_Sealed".Translate().Resolve()
            : "PhobosStanding_Opened".Translate(ActText().Named("ACT")).Resolve() + (orderWaits == null ? "" : "\n" + "PhobosStanding_Waits".Translate(orderWaits.Named("WHY")).Resolve());
        return new Command_Action
        {
            defaultLabel = "PhobosStanding_Label".Translate(OrderLabel(order).Named("ORDER")),
            defaultDesc = "PhobosStanding_Desc".Translate(StandingOrderRule.SilentHours.Named("HOURS")) + (order == StandingOrderKind.None ? "" : "\n\n" + state),
            icon = OrderIcon,
            action = ChooseOrder,
        };
    }

    static Texture2D OrderIcon => LaunchIcons.StandingOrder;

    /// <summary>The four orders and none; "retaliate" goes on to the map to name its place, with the reach of a missile she carries.</summary>
    void ChooseOrder()
    {
        var options = new List<FloatMenuOption>();
        foreach (StandingOrderKind kind in new[] { StandingOrderKind.None, StandingOrderKind.Retaliate, StandingOrderKind.HoldFire, StandingOrderKind.Judgement, StandingOrderKind.Ally })
        {
            if (kind == StandingOrderKind.Retaliate)
            {
                // The reach shown is a warhead's, not a decoy's, where she carries one (Framework 0.766.0).
                ThingDef? first = StrikeKinds.LastOrDefault();
                options.Add(first == null
                    ? new FloatMenuOption("PhobosStanding_RetaliateNeedsLoad".Translate(OrderLabel(kind).Named("ORDER")), null)
                    : new FloatMenuOption(OrderLabel(kind), () => MissileOrders.Pick(() => From, () => PhobosLaunchLoadExtension.Of(first), tile => WriteOrder(StandingOrderKind.Retaliate, tile))));
                continue;
            }
            StandingOrderKind chosen = kind;
            options.Add(new FloatMenuOption(OrderLabel(kind), () => WriteOrder(chosen, PlanetTile.Invalid)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void ExposeOrder()
    {
        Scribe_Values.Look(ref order, "PhobosStandingOrder", StandingOrderKind.None);
        Scribe_Values.Look(ref orderPlace, "PhobosStandingOrderPlace", PlanetTile.Invalid);
        Scribe_Values.Look(ref orderOpen, "PhobosStandingOrderOpen");
        Scribe_Values.Look(ref orderAct, "PhobosStandingOrderAct", StandingAct.Hold);
        Scribe_Values.Look(ref sailed, "PhobosStandingOrderSailed");
        Scribe_Values.Look(ref orderWritten, "PhobosStandingOrderWritten", -1);
    }
}

/// <summary>Looks at the player's boats with a standing order once a game hour (Framework 0.755.0, TB17): on maps and at sea. Saves nothing.</summary>
public sealed class GameComponent_PhobosStandingOrders : GameComponent
{
    /// <summary>The next hour to look; not saved, worked out again after a load.</summary>
    int nextHour;

    public GameComponent_PhobosStandingOrders(Game game) { }

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextHour) return;
        nextHour = now + GenDate.TicksPerHour;
        if (StandingOrders.HomeSilent == null) return;
        foreach (CompPhobosLaunchTubes tubes in Boats().ToList()) tubes.OrderHour();
    }

    static IEnumerable<CompPhobosLaunchTubes> Boats()
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
                if (pawn is VehiclePawn vehicle && vehicle.GetComp<CompPhobosLaunchTubes>() is { Order: not StandingOrderKind.None } tubes) yield return tubes;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.Faction == Faction.OfPlayer)
                foreach (Pawn pawn in caravan.PawnsListForReading)
                    if (pawn is VehiclePawn vehicle && vehicle.GetComp<CompPhobosLaunchTubes>() is { Order: not StandingOrderKind.None } tubes) yield return tubes;
    }
}

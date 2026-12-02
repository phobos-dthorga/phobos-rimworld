using System;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// An order of the player's that a convoy with nobody aboard waits to hear (Framework 0.407.0): the convoy, the vehicle messages name, and what
/// happens once someone on a radio gives it. Posted to the radio's duty list as a trade at a town is; never saved, and asked again after a load.
/// </summary>
public sealed class RoadOrder
{
    readonly Action<Pawn, string, string> given;

    public RoadOrder(VehicleCaravan convoy, VehiclePawn shown, Action<Pawn, string, string> given)
    {
        Convoy = convoy;
        Shown = shown;
        this.given = given;
    }

    public Caravan Convoy { get; }

    /// <summary>What messages name and point at.</summary>
    public Thing Shown { get; }

    /// <summary>The colonist called to give it, on their way to a radio now; null with nobody.</summary>
    public Pawn? Called { get; set; }

    /// <summary>Why nobody can give it now, in the player's words, as the radio last found; null while someone is on the way.</summary>
    public string? Why { get; set; }

    /// <summary>Given, or no longer wanted: the radio drops it.</summary>
    public bool Withdrawn { get; set; }

    public bool Open => !Withdrawn && Convoy is { Spawned: true };

    /// <summary>Someone on a radio gives it: the convoy sets off. <paramref name="from"/> names their radio; <paramref name="kind"/> is the case noted.</summary>
    public void Give(Pawn by, string from, string kind)
    {
        if (!Open) return;
        Withdrawn = true;
        given(by, from, kind);
    }
}

/// <summary>
/// The player's own order on the world map to a convoy with nobody aboard (Framework 0.407.0; docs/development/autonomous-vehicles.md, step 12;
/// the owner's word of 3 Dec 2026: "as simple as selecting them on the global world view, right-clicking where you want them to go", with a
/// colonist ordered to a radio by itself where one is needed). Vehicle Framework takes the order and marks the convoy as travelling, then never
/// moves it while a driver's seat is empty. So a crewless convoy whose vehicles carry a working route kit or remote control kit waits for its
/// order by radio, is sent on its way by whoever the radio's duty list finds, and then drives there by itself, answering to radio reach as a
/// crewless supply run does. A supply run takes an order to one of its own stops itself, and an order to anywhere else ends it.
/// <para>Cost: for each vehicle convoy of the player's, a field or two every 250 ticks and at each order; a crewless one under way asks its kept
/// reach home.</para>
/// </summary>
public static class RoadOrders
{
    static WorldObjectComp_PhobosVehicleCaravan? Holder(VehicleCaravan convoy) => convoy.GetComponent<WorldObjectComp_PhobosVehicleCaravan>();

    /// <summary>Whether an order given by radio drives this vehicle on the world map now: what Vehicle Framework's crew check reads. Fields only.</summary>
    public static bool Drives(VehiclePawn vehicle) =>
        !vehicle.Spawned && vehicle.GetVehicleCaravan() is { } convoy && Holder(convoy) is { SentByRadio: true, HeldForLink: false };

    /// <summary>Whether this vehicle can be driven with nobody aboard once told where to go: its route kit or its remote control kit works.</summary>
    public static bool KitWorks(VehiclePawn vehicle) =>
        (RouteControl.On && RouteControl.KitWorks(vehicle)) || (RemoteControl.On && RemoteControl.StationSource(vehicle) != null);

    /// <summary>Its battery is too low to start its engine: what keeps a crewless truck silent as well, its radio dead with it.</summary>
    public static bool FlatBattery(VehiclePawn vehicle) =>
        vehicle.GetComp<CompPhobosVehicleSystems>() is { StartRefusal: not null } systems && systems.JumpStartNeed() != null;

    /// <summary>Why a crewless vehicle is out of reach, in the player's words: its flat battery, or the distance.</summary>
    public static string SilentWhy(VehiclePawn vehicle) =>
        (FlatBattery(vehicle) ? "PhobosSupplyRun_WaitFlat" : "PhobosSupplyRun_WaitNoReach").Translate().Resolve();

    static bool NobodyAboard(VehicleCaravan convoy) =>
        convoy.PawnsListForReading.All(p => p is VehiclePawn) && convoy.VehiclesListForReading.All(v => v.AllPawnsAboard.Count == 0);

    /// <summary>Whether it was ordered somewhere and nobody drives it: nobody aboard at all, and a vehicle of it wants a driver.</summary>
    static bool Waits(VehicleCaravan convoy) => NobodyAboard(convoy) && convoy.VehiclesListForReading.Any(v => !v.HasEnoughOperators);

    /// <summary>Where it was ordered, for the player.</summary>
    static string PlaceOf(VehicleCaravan convoy)
    {
        PlanetTile to = convoy.vehiclePather.Destination;
        return new SupplyStop { tile = to, place = to.Valid ? Find.WorldObjects.ObjectsAt(to).OfType<MapParent>().FirstOrDefault() : null }.Label;
    }

    static bool turningBack;

    /// <summary>
    /// An order was given to this convoy (<see cref="RoadOrderGivenPatch"/>), by the player or by a run of ours: looked at from its next tick. One
    /// standing still, or out of reach, has not heard it yet.
    /// </summary>
    internal static void Ordered(VehicleCaravan convoy, bool wasMoving)
    {
        if (turningBack || convoy.Faction != Faction.OfPlayer || Holder(convoy) is not { } holder) return;
        if (holder.SentByRadio)
        {
            holder.HeldForLink = false;
            holder.GoesAlone = false;
            holder.SentFrom = convoy.Tile;
            holder.SentByRadio = RoadOrderRule.HeardOnTheMove(holder.SentByRadio, wasMoving, !ConvoyRadio.Available || ConvoyRadio.InTouch(convoy));
        }
        holder.LookSoon = true;
    }

    /// <summary>A crewless run ended by an order elsewhere while it drove: the order drives it on, without a stop.</summary>
    internal static void TakeOver(VehicleCaravan convoy)
    {
        if (Holder(convoy) is not { } holder) return;
        holder.SentByRadio = true;
        holder.HeldForLink = false;
        holder.GoesAlone = false;
        holder.SentFrom = convoy.Tile;
    }

    /// <summary>Every 250 ticks and at an order: waits for someone on a radio, or drives on as its reach allows.</summary>
    internal static void Look(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (convoy.vehiclePather is not { Moving: true } pather)
        {
            Forget(holder);
            return;
        }
        // The player's own pause: nothing is asked or ended by it.
        if (pather.Paused) return;
        if (convoy.VehiclesListForReading.Count == 1 && convoy.VehiclesListForReading[0].GetComp<CompPhobosSupplyRun>() is { Running: true } run)
        {
            run.TakeHandOrder(convoy);
            if (run.Running)
            {
                Forget(holder);
                return;
            }
        }
        if (holder.SentByRadio)
        {
            OnTheRoad(convoy, holder);
            return;
        }
        if (!Waits(convoy))
        {
            Forget(holder);
            return;
        }
        string? why = Refusal(convoy);
        if (why != null) Withdraw(holder);
        else if (!ConvoyRadio.Available)
        {
            // With no radio framework a kit drives by itself, as a supply run does.
            SetOff(convoy, holder);
            return;
        }
        else if (holder.Order is { Open: true } waiting) why = waiting.Why;
        else
        {
            VehiclePawn shown = convoy.VehiclesListForReading.First(v => !v.HasEnoughOperators);
            var order = new RoadOrder(convoy, shown, (by, from, kind) => SetOff(convoy, holder, by, from, kind));
            holder.Order = order;
            if (ConvoyRadio.AskOrder(order) != null)
            {
                // Calling colonists is switched off: it sets off by itself where a supply run would.
                holder.Order = null;
                if (ConvoyRadio.InTouch(convoy))
                {
                    SetOff(convoy, holder);
                    return;
                }
                why = SilentWhy(shown);
            }
            else if (holder.SentByRadio) return;
            else why = order.Why;
        }
        if (why != null && why != holder.OrderWhy)
            Messages.Message("PhobosRoadOrder_Waits".Translate(convoy.LabelCap.Named("CARAVAN"), PlaceOf(convoy).Named("PLACE"), why.Named("REASON")), convoy,
                MessageTypeDefOf.CautionInput, false);
        holder.OrderWhy = why;
    }

    /// <summary>Why it could not go even with someone on the radio, or null: the townsfolk at work on it, a vehicle with no working kit, no fuel.</summary>
    static string? Refusal(VehicleCaravan convoy)
    {
        if (TownHelp.WaitFor(convoy) is { } help) return help;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            if (!vehicle.HasEnoughOperators && !KitWorks(vehicle))
                return FlatBattery(vehicle) ? "PhobosSupplyRun_WaitFlat".Translate().Resolve()
                    : "PhobosRoadOrder_NoKit".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
            if (vehicle.CompFueledTravel is { EmptyTank: true }) return "PhobosRoadOrder_NoFuel".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        }
        return null;
    }

    static void SetOff(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder, Pawn? by = null, string from = "", string kind = "alone")
    {
        if (!convoy.Spawned || !convoy.vehiclePather.Moving) return;
        Forget(holder);
        holder.SentByRadio = true;
        holder.SentFrom = convoy.Tile;
        // Its order came from a radio elsewhere, out of reach of home: there is no link to home to lose, so it carries the order out.
        holder.GoesAlone = ConvoyRadio.Available && !ConvoyRadio.InTouch(convoy);
        string place = PlaceOf(convoy);
        Messages.Message(by != null
                ? "PhobosRoadOrder_Sent".Translate(by.LabelShort.Named("PAWN"), convoy.LabelCap.Named("CARAVAN"), place.Named("PLACE"), from.Named("STATION"))
                : "PhobosRoadOrder_SetsOff".Translate(convoy.LabelCap.Named("CARAVAN"), place.Named("PLACE")),
            convoy, MessageTypeDefOf.PositiveEvent, false);
        VehiclePawn vehicle = convoy.VehiclesListForReading[0];
        if (Seen.Wants("vehicles.road-order", vehicle, kind)) Seen.Note("vehicles.road-order", vehicle, place, kind);
    }

    static void OnTheRoad(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (!ConvoyRadio.Available) return;
        SupplyRunLostLink lost = VehicleSystemsMod.Settings.supplyRunLostLink;
        RoadOrderStep step = RoadOrderRule.Next(holder.HeldForLink, holder.GoesAlone, ConvoyRadio.InTouch(convoy),
            VehicleSystemsMod.Settings.supplyRunRadio == SupplyRunRadio.AllTheWay, lost == SupplyRunLostLink.TurnBack, lost == SupplyRunLostLink.CarryOn);
        string told;
        switch (step)
        {
            case RoadOrderStep.DriveAgain:
                holder.HeldForLink = false;
                Messages.Message("PhobosRoadOrder_LinkBack".Translate(convoy.LabelCap.Named("CARAVAN")), convoy, MessageTypeDefOf.PositiveEvent, false);
                return;
            case RoadOrderStep.Hold:
                // Its route is kept; it only stops rolling, so reach coming back is all it needs.
                holder.HeldForLink = true;
                told = "PhobosRoadOrder_LostHold".Translate(convoy.LabelCap.Named("CARAVAN")).Resolve();
                break;
            case RoadOrderStep.CarryOn:
                holder.GoesAlone = true;
                told = "PhobosRoadOrder_LostCarryOn".Translate(convoy.LabelCap.Named("CARAVAN")).Resolve();
                break;
            case RoadOrderStep.TurnBack:
                holder.GoesAlone = true;
                told = "PhobosRoadOrder_LostTurnBack".Translate(convoy.LabelCap.Named("CARAVAN")).Resolve();
                if (!holder.SentFrom.Valid) break;
                turningBack = true;
                try { convoy.vehiclePather.StartPath(holder.SentFrom, null, repathImmediately: true); }
                finally { turningBack = false; }
                break;
            default:
                return;
        }
        Messages.Message(told, convoy, MessageTypeDefOf.CautionInput, false);
        if (Seen.Wants("vehicles.road-order-lost", convoy.VehiclesListForReading[0], step.ToString()))
            Seen.Note("vehicles.road-order-lost", convoy.VehiclesListForReading[0], convoy.LabelCap, step.ToString());
    }

    static void Withdraw(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.Order != null) holder.Order.Withdrawn = true;
        holder.Order = null;
    }

    static void Forget(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        Withdraw(holder);
        holder.OrderWhy = null;
        holder.SentByRadio = false;
        holder.HeldForLink = false;
        holder.GoesAlone = false;
        holder.SentFrom = PlanetTile.Invalid;
    }

    /// <summary>The convoy's line while it waits for its order or drives by one, or null.</summary>
    internal static string? InspectLine(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.HeldForLink) return "PhobosRoadOrder_InspectHeld".Translate().Resolve();
        if (holder.SentByRadio) return "PhobosRoadOrder_InspectDriving".Translate().Resolve();
        if (holder.OrderWhy != null) return "PhobosRoadOrder_InspectWaits".Translate(holder.OrderWhy.Named("REASON")).Resolve();
        return holder.Order is { Called: { } pawn } ? "PhobosRoadOrder_InspectCalled".Translate(pawn.LabelShort.Named("PAWN")).Resolve() : null;
    }
}

/// <summary>
/// Vehicle Framework tells nobody that a convoy was ordered somewhere: its pather's StartPath is where every order arrives, from a right-click, a
/// menu or a run of ours. The prefix only notes whether it was under way; the postfix passes the order on, so a colonist is called at once
/// rather than at the next look. Neither changes anything. Not while a save loads, when the kept route is only taken up again.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan_PathFollower), nameof(VehicleCaravan_PathFollower.StartPath))]
public static class RoadOrderGivenPatch
{
    public static void Prefix(VehicleCaravan_PathFollower __instance, out bool __state) => __state = __instance.Moving;

    public static void Postfix(VehicleCaravan ___caravan, bool __result, bool __state)
    {
        if (__result && Scribe.mode == LoadSaveMode.Inactive && ___caravan != null) RoadOrders.Ordered(___caravan, __state);
    }
}

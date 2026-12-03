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
/// An order of the player's that a convoy with nobody aboard waits to hear (Framework 0.407.0): the convoy, the vehicle messages name, whether it
/// needs somebody at its controls the whole way, and what happens as someone comes on the radio for it. Posted to the radio's duty list as a
/// trade at a town is; never saved, and asked again after a load.
/// </summary>
public sealed class RoadOrder
{
    readonly Action<Pawn, string, string> given;
    readonly Action changed;

    public RoadOrder(VehicleCaravan convoy, VehiclePawn shown, bool needsOperator, Action<Pawn, string, string> given, Action changed)
    {
        Convoy = convoy;
        Shown = shown;
        NeedsOperator = needsOperator;
        this.given = given;
        this.changed = changed;
    }

    public Caravan Convoy { get; }

    /// <summary>What messages name and point at.</summary>
    public VehiclePawn Shown { get; }

    /// <summary>Whether it needs an operator until it arrives (a vehicle in it has no working route kit), rather than one call.</summary>
    public bool NeedsOperator { get; }

    /// <summary>The operator at its controls now, for an order that needs one, or null.</summary>
    public Pawn? Operator { get; private set; }

    /// <summary>The colonist called to the radio for it, on their way now; null with nobody.</summary>
    public Pawn? Called { get; set; }

    /// <summary>Why nobody can do it now, in the player's words, as the radio last found; null while someone is on the way.</summary>
    public string? Why { get; set; }

    /// <summary>Given, or no longer wanted: the radio drops it.</summary>
    public bool Withdrawn { get; set; }

    public bool Open => !Withdrawn && Convoy is { Spawned: true };

    /// <summary>Someone on a radio gives it, or takes the controls: the convoy sets off. <paramref name="from"/> names their radio;
    /// <paramref name="kind"/> is the case noted.</summary>
    public void Give(Pawn by, string from, string kind)
    {
        if (!Open) return;
        if (NeedsOperator) Operator = by;
        else Withdrawn = true;
        given(by, from, kind);
    }

    /// <summary>The operator left its controls.</summary>
    public void Leave()
    {
        if (Operator == null) return;
        Operator = null;
        changed();
    }
}

/// <summary>
/// The player's own order on the world map to a convoy with nobody aboard (Framework 0.407.0; docs/development/autonomous-vehicles.md, step 12;
/// the owner's word of 3 Dec 2026: "as simple as selecting them on the global world view, right-clicking where you want them to go", with a
/// colonist ordered to a radio by itself where one is needed). Vehicle Framework takes the order and marks the convoy as travelling, then never
/// moves it while a driver's seat is empty. So a crewless convoy waits for its order by radio, from whoever the radio's duty list finds.
/// <list type="bullet">
/// <item><b>With a working route kit in every vehicle</b> that has no driver, one call is enough: the kits drive it there (the owner's answer of the same
/// day).</item>
/// <item><b>With only the remote control kit in one of them</b>, an operator stays at the radio until it arrives. Without one it stands still, and after a
/// game hour does what that vehicle's standing order for a lost link says: hold, come back to where it set off, or carry on.</item>
/// </list>
/// A supply run takes an order itself: to one of its own stops it goes there now, and to anywhere else it goes there first
/// (<see cref="CompPhobosSupplyRun"/>).
/// <para>Cost: for each vehicle convoy of the player's, a field or two every 250 ticks and at each order; for a crewless one under way, its kits'
/// checks.</para>
/// </summary>
public static class RoadOrders
{
    static WorldObjectComp_PhobosVehicleCaravan? Holder(VehicleCaravan convoy) => convoy.GetComponent<WorldObjectComp_PhobosVehicleCaravan>();

    /// <summary>Whether an order given by radio drives this vehicle on the world map now: what Vehicle Framework's crew check reads. Fields only.</summary>
    public static bool Drives(VehiclePawn vehicle) =>
        !vehicle.Spawned && vehicle.GetVehicleCaravan() is { } convoy && Holder(convoy) is { SentByRadio: true, Standing: false };

    static bool RouteKitWorks(VehiclePawn vehicle) => RouteControl.On && RouteControl.KitWorks(vehicle);

    /// <summary>Whether this vehicle can be driven with nobody aboard: by its route kit, or by an operator through its remote control kit.</summary>
    public static bool KitWorks(VehiclePawn vehicle) =>
        RouteKitWorks(vehicle) || (RemoteControl.On && RemoteControl.StationSource(vehicle) != null);

    /// <summary>Its battery is too low to start its engine: what keeps a crewless truck silent as well, its radio dead with it.</summary>
    public static bool FlatBattery(VehiclePawn vehicle) =>
        vehicle.GetComp<CompPhobosVehicleSystems>() is { StartRefusal: not null } systems && systems.JumpStartNeed() != null;

    /// <summary>Why a crewless vehicle is out of reach, in the player's words: its flat battery, or the distance.</summary>
    public static string SilentWhy(VehiclePawn vehicle) =>
        (FlatBattery(vehicle) ? "PhobosSupplyRun_WaitFlat" : "PhobosSupplyRun_WaitNoReach").Translate().Resolve();

    public static bool NobodyAboard(VehicleCaravan convoy) =>
        convoy.PawnsListForReading.All(p => p is VehiclePawn) && convoy.VehiclesListForReading.All(v => v.AllPawnsAboard.Count == 0);

    /// <summary>The first vehicle in it that only an operator can drive, or null: one call is then enough.</summary>
    static VehiclePawn? Operated(VehicleCaravan convoy) =>
        convoy.VehiclesListForReading.FirstOrDefault(v => !RemoteControl.CrewDrives(v) && !RouteKitWorks(v));

    /// <summary>Where it was ordered, for the player.</summary>
    static string PlaceOf(VehicleCaravan convoy) => SupplyStop.LabelOf(convoy.vehiclePather.Destination);

    static bool turningBack;

    /// <summary>
    /// An order was given to this convoy (<see cref="RoadOrderGivenPatch"/>), by the player or by a run of ours: looked at from its next tick. One
    /// standing still, or with nobody to hear it, has not heard it yet.
    /// </summary>
    internal static void Ordered(VehicleCaravan convoy, bool wasMoving)
    {
        if (turningBack || convoy.Faction != Faction.OfPlayer || Holder(convoy) is not { } holder) return;
        if (holder.SentByRadio)
        {
            holder.SentByRadio = RoadOrderRule.HeardOnTheMove(true, wasMoving, Operated(convoy) != null, holder.Order is { Operator: not null },
                !ConvoyRadio.Available || ConvoyRadio.CarriesOrders(convoy));
            ClearTrip(holder);
            holder.SentFrom = convoy.Tile;
            // Somebody on the way to the old order's radio gives the new one.
        }
        holder.LookSoon = true;
    }

    /// <summary>Every 250 ticks and at an order: waits for someone on a radio, or drives on.</summary>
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
            Forget(holder);
            return;
        }
        // Somebody came aboard, or it drives itself anyway.
        if (!NobodyAboard(convoy) || convoy.VehiclesListForReading.All(RemoteControl.CrewDrives))
        {
            Forget(holder);
            return;
        }
        if (Refusal(convoy) is { } refused)
        {
            Withdraw(holder);
            Stands(convoy, holder, refused);
            return;
        }
        VehiclePawn? operated = Operated(convoy);
        if (holder.SentByRadio && (operated == null || holder.GoesAlone))
        {
            // Its route kit has it, or it carries out its standing order.
            Withdraw(holder);
            holder.Standing = false;
            holder.HeldForLink = false;
            holder.LostSince = -1;
            holder.OrderWhy = null;
            return;
        }
        if (operated == null && !ConvoyRadio.Available)
        {
            // With no radio framework a route kit sets off by itself, as a supply run does.
            SetOff(convoy, holder, null, "", "alone");
            return;
        }
        if (holder.Order is not { Open: true } order || order.NeedsOperator != (operated != null))
        {
            Withdraw(holder);
            order = new RoadOrder(convoy, operated ?? convoy.VehiclesListForReading.First(v => !RemoteControl.CrewDrives(v)), operated != null,
                (by, from, kind) => SetOff(convoy, holder, by, from, kind), () => holder.LookSoon = true);
            holder.Order = order;
            if (ConvoyRadio.AskOrder(order) is { } off)
            {
                // Calling colonists is switched off: with a route kit it sets off by itself where a supply run would.
                holder.Order = null;
                if (operated == null && ConvoyRadio.CarriesOrders(convoy)) SetOff(convoy, holder, null, "", "alone");
                else Stands(convoy, holder, operated != null ? off : SilentWhy(order.Shown));
                return;
            }
        }
        if (holder.SentByRadio && operated != null) OnTheRoad(convoy, holder, order, operated);
        else if (!holder.SentByRadio) Stands(convoy, holder, order.Why);
    }

    /// <summary>Why it could not go even with someone on the radio, or null: the townsfolk at work on it, a vehicle with no working kit, no fuel.</summary>
    static string? Refusal(VehicleCaravan convoy)
    {
        if (TownHelp.WaitFor(convoy) is { } help) return help;
        foreach (VehiclePawn vehicle in convoy.VehiclesListForReading)
        {
            if (!RemoteControl.CrewDrives(vehicle) && !KitWorks(vehicle))
                return FlatBattery(vehicle) ? "PhobosSupplyRun_WaitFlat".Translate().Resolve()
                    : "PhobosRoadOrder_NoKit".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
            if (vehicle.CompFueledTravel is { EmptyTank: true }) return "PhobosRoadOrder_NoFuel".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        }
        return null;
    }

    /// <summary>It stands still for this reason, told once; null for nothing to tell (somebody is on the way).</summary>
    static void Stands(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder, string? why)
    {
        holder.Standing = true;
        if (why != null && why != holder.OrderWhy)
            Messages.Message((holder.SentByRadio ? "PhobosRoadOrder_Stops" : "PhobosRoadOrder_Waits").Translate(convoy.LabelCap.Named("CARAVAN"),
                PlaceOf(convoy).Named("PLACE"), why.Named("REASON")), convoy, MessageTypeDefOf.CautionInput, false);
        holder.OrderWhy = why;
    }

    /// <summary>Someone told it where to go, or took its controls; or it goes by itself (<paramref name="by"/> null).</summary>
    static void SetOff(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder, Pawn? by, string from, string kind)
    {
        if (!convoy.Spawned || !convoy.vehiclePather.Moving) return;
        holder.OrderWhy = null;
        holder.LookSoon = true;
        // One operator relieving another: the next look drives it on.
        if (holder.SentByRadio) return;
        ClearTrip(holder);
        holder.SentByRadio = true;
        holder.SentFrom = convoy.Tile;
        string place = PlaceOf(convoy);
        bool operated = holder.Order is { NeedsOperator: true };
        Messages.Message(by == null ? "PhobosRoadOrder_SetsOff".Translate(convoy.LabelCap.Named("CARAVAN"), place.Named("PLACE"))
                : (operated ? "PhobosRoadOrder_Driven" : "PhobosRoadOrder_Sent").Translate(by.LabelShort.Named("PAWN"), convoy.LabelCap.Named("CARAVAN"),
                    place.Named("PLACE"), from.Named("STATION")),
            convoy, MessageTypeDefOf.PositiveEvent, false);
        VehiclePawn vehicle = convoy.VehiclesListForReading[0];
        string variant = !operated ? kind : kind == "caravan" ? "operated-caravan" : "operated";
        if (Seen.Wants("vehicles.road-order", vehicle, variant)) Seen.Note("vehicles.road-order", vehicle, place + " from " + kind, variant);
    }

    /// <summary>Driven by an operator: on while there is one, else as its standing order says.</summary>
    static void OnTheRoad(VehicleCaravan convoy, WorldObjectComp_PhobosVehicleCaravan holder, RoadOrder order, VehiclePawn operated)
    {
        int now = Find.TickManager.TicksGame;
        // What stopped it on the way, if anything did, is over.
        holder.OrderWhy = null;
        if (order.Operator != null) holder.LostSince = -1;
        else if (holder.LostSince < 0) holder.LostSince = now;
        LostLinkChoice choice = operated.GetComp<CompPhobosRemoteControl>()?.Choice ?? LostLinkChoice.Hold;
        RoadOrderStep step = RoadOrderRule.Next(holder.HeldForLink, order.Operator != null, holder.LostSince < 0 ? 0 : now - holder.LostSince, choice);
        holder.Standing = RoadOrderRule.Stands(step);
        // Read before a turn back, whose order withdraws nothing but changes where it is going.
        string why = order.Why ?? "PhobosRoadOrder_NoOperator".Translate().Resolve();
        string told;
        switch (step)
        {
            case RoadOrderStep.DriveAgain:
                holder.HeldForLink = false;
                Messages.Message("PhobosRoadOrder_LinkBack".Translate(order.Operator!.LabelShort.Named("PAWN"), convoy.LabelCap.Named("CARAVAN")), convoy,
                    MessageTypeDefOf.PositiveEvent, false);
                return;
            case RoadOrderStep.Hold:
                // Its route is kept; it only stops rolling, so an operator is all it needs.
                holder.HeldForLink = true;
                told = "PhobosRoadOrder_LostHold".Translate(convoy.LabelCap.Named("CARAVAN"), why.Named("REASON")).Resolve();
                break;
            case RoadOrderStep.CarryOn:
                holder.GoesAlone = true;
                told = "PhobosRoadOrder_LostCarryOn".Translate(convoy.LabelCap.Named("CARAVAN"), why.Named("REASON")).Resolve();
                break;
            case RoadOrderStep.TurnBack:
                holder.GoesAlone = true;
                told = "PhobosRoadOrder_LostTurnBack".Translate(convoy.LabelCap.Named("CARAVAN"), why.Named("REASON")).Resolve();
                if (!holder.SentFrom.Valid) break;
                turningBack = true;
                try { convoy.vehiclePather.StartPath(holder.SentFrom, null, repathImmediately: true); }
                finally { turningBack = false; }
                break;
            default:
                return;
        }
        Messages.Message(told, convoy, MessageTypeDefOf.CautionInput, false);
        if (Seen.Wants("vehicles.road-order-lost", operated, step.ToString())) Seen.Note("vehicles.road-order-lost", operated, convoy.LabelCap, step.ToString());
    }

    static void Withdraw(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.Order != null) holder.Order.Withdrawn = true;
        holder.Order = null;
    }

    /// <summary>What it kept about the trip it was on.</summary>
    static void ClearTrip(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        holder.Standing = false;
        holder.HeldForLink = false;
        holder.GoesAlone = false;
        holder.LostSince = -1;
        holder.SentFrom = PlanetTile.Invalid;
    }

    static void Forget(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        Withdraw(holder);
        ClearTrip(holder);
        holder.OrderWhy = null;
        holder.SentByRadio = false;
    }

    /// <summary>The convoy's line while it waits for its order or drives by one, or null.</summary>
    internal static string? InspectLine(WorldObjectComp_PhobosVehicleCaravan holder)
    {
        if (holder.OrderWhy != null)
            return (holder.SentByRadio ? "PhobosRoadOrder_InspectStopped" : "PhobosRoadOrder_InspectWaits").Translate(holder.OrderWhy.Named("REASON")).Resolve();
        if (holder.SentByRadio && !holder.Standing)
            return holder.Order is { Operator: { } pawn } ? "PhobosRoadOrder_InspectOperated".Translate(pawn.LabelShort.Named("PAWN")).Resolve()
                : "PhobosRoadOrder_InspectDriving".Translate().Resolve();
        if (holder.Order is not { } order) return null;
        if (order.Called is { } called) return "PhobosRoadOrder_InspectCalled".Translate(called.LabelShort.Named("PAWN")).Resolve();
        return holder.SentByRadio ? "PhobosRoadOrder_InspectStopped".Translate((order.Why ?? "PhobosRoadOrder_NoOperator".Translate().Resolve()).Named("REASON")).Resolve() : null;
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

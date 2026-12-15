using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A walk-in cabin as a room that closes (Framework 0.713.0, rooms that close step 3, the owner's go of 15 Dec 2026;
/// docs/development/rooms-that-close.md). Closing lifts everyone and everything in the cabin into its ledger, in the core's game component,
/// and removes the map, so a closed cabin costs nothing; opening makes the map again and sets it all down as it was, under the same plan, or
/// lays out the new plan and sets down the people and free things when a fitting changed it (RL6). Food that rots is settled by the hours
/// closed at opening (step 4's rule, <see cref="RoomSpoilRule"/>). Only cabins whose Def says <c>closes</c>; never a deck tent.
/// <para>Cost: nothing while closed. Closing and opening each walk the cabin's things once.</para>
/// </summary>
public static class CabinRooms
{
    /// <summary>The cabin's one room, by its saved key. Saved: never rename it.</summary>
    public const string RoomKey = "cabin";

    const string Icons = "Phobos/VehicleSystems/Cabins/";

    /// <summary>Whether this cabin is a room that closes now: its Def says so and the walk-in cabins setting is on.</summary>
    public static bool Closes(CompPhobosVehicleCabin? comp) => comp != null && comp.Props.closes && !comp.Props.deckTent && VehicleCabins.Enabled;

    /// <summary>The cabin's ledger, made on first ask; null with no game.</summary>
    public static PhobosRoomLedger? Ledger(CompPhobosVehicleCabin comp) => GameComponent_PhobosRooms.Current?.Room(comp, RoomKey);

    /// <summary>The cabin's ledger if it is closed now, without making one.</summary>
    public static PhobosRoomLedger? ClosedLedger(CompPhobosVehicleCabin? comp)
    {
        if (comp == null || !comp.Props.closes || GameComponent_PhobosRooms.Current is not { } rooms) return null;
        string hostId = comp.parent.GetUniqueLoadID();
        foreach (PhobosRoomLedger ledger in rooms.LedgersOf(hostId))
            if (ledger.roomKey == RoomKey && ledger.closed) return ledger;
        return null;
    }

    /// <summary>The people held in a closed cabin, for those who count who is aboard (weight, oxygen, the seats' shared limit).</summary>
    public static List<Pawn> HeldPeople(CompPhobosVehicleCabin? comp) =>
        ClosedLedger(comp) is { } ledger ? ledger.Held.OfType<Pawn>().ToList() : new List<Pawn>();

    /// <summary>The plan the cabin is laid out from now, as a key (RL6).</summary>
    static string PlanNow(CompPhobosVehicleCabin comp) => RoomLedgerRule.PlanKey(comp.Layout.rows);

    static readonly HashSet<ThingDef> fixtures = new();

    /// <summary>The plan's own pieces (seats, litters, beds, tanks, the way out, the wall): not set down again when the plan has changed (RL6).</summary>
    static bool IsFixture(Thing thing)
    {
        if (fixtures.Count == 0)
            foreach (ThingDef def in new[] { VehicleCabinDefOf.PhobosCabinSeat, VehicleCabinDefOf.PhobosCabinLitter, VehicleCabinDefOf.PhobosCabinBed,
                         VehicleCabinDefOf.PhobosCabinBedRoomy, VehicleCabinDefOf.PhobosCabinTank, VehicleCabinDefOf.PhobosCabinWayOut, VehicleCabinDefOf.PhobosCabinWall })
                if (def != null) fixtures.Add(def);
        return fixtures.Contains(thing.def);
    }

    /// <summary>Why the cabin may not close now, or null.</summary>
    public static string? CloseRefusal(CompPhobosVehicleCabin comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (comp.Cabin is not { } cabin) return "PhobosCabinRoom_NotOpen".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        return RoomLedgers.CloseRefusal(cabin);
    }

    /// <summary>Closes the cabin with whoever and whatever is in it. False, with why, when it may not close; nothing then changes.</summary>
    public static bool TryClose(CompPhobosVehicleCabin comp, out string? why, string variant = "order")
    {
        why = CloseRefusal(comp);
        if (why != null) return false;
        Map cabin = comp.Cabin!;
        if (Ledger(comp) is not { } ledger)
        {
            why = "PhobosCabinRoom_NoGame".Translate().Resolve();
            return false;
        }
        int people = cabin.mapPawns.AllPawnsSpawnedCount;
        if (!RoomLedgers.TryClose(ledger, cabin, PlanNow(comp), IsFixture, out why)) return false;
        comp.SetCabin(null);
        VehiclePawn vehicle = comp.Vehicle;
        if (Seen.Wants("vehicles.cabin-room-closed", vehicle, variant))
            Seen.Note("vehicles.cabin-room-closed", vehicle, $"{ledger.Held.Count} held, {people} people", variant,
                new[] { new KeyValuePair<string, double>("held", ledger.Held.Count), new KeyValuePair<string, double>("people", people) });
        return true;
    }

    /// <summary>
    /// Sets a closed cabin down on the map just made for it, and settles its food by the hours closed (step 4). Called by
    /// <see cref="VehicleCabins.Open"/> after the map is made; <paramref name="bare"/> as <see cref="OpensBare"/> said before it was made.
    /// </summary>
    internal static void SetDown(CompPhobosVehicleCabin comp, PhobosRoomLedger ledger, Map cabin, bool bare)
    {
        VehiclePawn vehicle = comp.Vehicle;
        float outside = vehicle.Spawned ? vehicle.Map.mapTemperature.OutdoorTemp : cabin.mapTemperature.OutdoorTemp;
        // The cabin's air at closing: the first room it held (a cabin is one room inside its wall), else the air outside now.
        float closedAt = ledger.temperatures.Count >= 2 ? ledger.temperatures[1] / 100f : outside;
        // A cabin has no cooler of its own, so its hours with power are none: it drifts from its closing air to the air outside (authored).
        var spell = new ClosedSpell(RoomSpoilRule.HoursClosed(ledger.closedAt, GameNow.Ticks()), 0.0, closedAt, outside, RoomSpoilRule.DefaultDriftHours);
        int rotTicks = RoomSpoilRule.RotTicks(spell);
        int kept = RoomLedgers.Open(ledger, cabin, bare);
        int spoiled = 0;
        if (rotTicks > 0)
            foreach (Thing thing in cabin.listerThings.AllThings.ToList())
            {
                if (thing.TryGetComp<CompRottable>() is not { } rot || thing is Pawn) continue;
                rot.RotProgress += rotTicks;
                spoiled++;
            }
        if (Seen.Wants("vehicles.cabin-room-opened", vehicle, bare ? "same-plan" : "new-plan"))
            Seen.Note("vehicles.cabin-room-opened", vehicle, $"{kept} still held, {spoiled} things aged {rotTicks} ticks", bare ? "same-plan" : "new-plan",
                new[] { new KeyValuePair<string, double>("kept", kept), new KeyValuePair<string, double>("rotTicks", rotTicks) });
    }

    /// <summary>Whether a closed cabin opens bare, set down from its ledger, rather than laid out afresh (RL6).</summary>
    internal static bool OpensBare(CompPhobosVehicleCabin comp, PhobosRoomLedger ledger) => RoomLedgerRule.OpensBare(ledger.planKey, PlanNow(comp));

    /// <summary>The vehicle is gone: everyone and everything held in its closed cabin is set down where it was, or at home (RL10's way).</summary>
    internal static void HostGone(CompPhobosVehicleCabin comp, Map? previousMap, IntVec3 at)
    {
        RoomHosts.Unregister(comp);
        if (ClosedLedger(comp) is not { } ledger || ledger.Held.Count == 0) return;
        Map? to = previousMap is { Disposed: false } ? previousMap : Find.AnyPlayerHomeMap;
        if (to == null) return;
        RoomLedgers.SetAshore(ledger, to, previousMap == to && at.IsValid ? at : to.Center,
            "PhobosCabinRoom_VehicleGone".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        GameComponent_PhobosRooms.Current?.Forget(ledger);
    }

    /// <summary>Once an in-game hour, with the cabins' sweep: a closed cabin whose vehicle no longer carries it is emptied at home.</summary>
    internal static void SweepOrphans(Func<VehiclePawn, bool> orphaned)
    {
        if (GameComponent_PhobosRooms.Current is not { } rooms) return;
        foreach (PhobosRoomLedger ledger in rooms.Ledgers.ToList())
        {
            if (ledger.roomKey != RoomKey || !ledger.closed || ledger.Held.Count == 0) continue;
            if (RoomHosts.Of(ledger.hostId) is not CompPhobosVehicleCabin comp || !orphaned(comp.Vehicle)) continue;
            HostGone(comp, null, IntVec3.Invalid);
        }
    }

    /// <summary>The order to open: the cabin's map made and everything set down, with a message saying so or why not. The map, or null.</summary>
    public static Map? OrderOpen(CompPhobosVehicleCabin comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (VehicleCabins.OpenRefusal(comp) is { } refused)
        {
            Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return null;
        }
        Map? map = VehicleCabins.Open(comp);
        if (map != null) Messages.Message("PhobosCabinRoom_Opened".Translate(name).Resolve(), vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
        else Messages.Message("PhobosCabinRoom_CannotOpen".Translate(name).Resolve(), vehicle, MessageTypeDefOf.RejectInput, historical: false);
        return map;
    }

    /// <summary>The order to close, with a message saying it closed or why it waits.</summary>
    public static void OrderClose(CompPhobosVehicleCabin comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (TryClose(comp, out string? why))
            Messages.Message("PhobosCabinRoom_Closed".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve(), vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
        else Messages.Message(why ?? "", vehicle, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>The vehicle's order to close or open its cabin, or null where none is offered. Each says what it did; a refusal says why.</summary>
    public static Gizmo? OrderGizmo(CompPhobosVehicleCabin comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (!Closes(comp) || !VehicleCabins.Offered(vehicle) || !vehicle.Spawned) return null;
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (ClosedLedger(comp) is { } ledger)
        {
            int people = ledger.Held.Count(static thing => thing is Pawn);
            var open = new Command_Action
            {
                defaultLabel = "PhobosCabinRoom_Open".Translate().Resolve(),
                defaultDesc = "PhobosCabinRoom_OpenDesc".Translate(name, people.Named("PEOPLE"), (ledger.Held.Count - people).Named("THINGS")).Resolve(),
                icon = SystemIcons.For(Icons + "OpenCabin"),
                action = () =>
                {
                    if (OrderOpen(comp) is { } map) CameraJumper.TryJump(map.Center, map);
                },
            };
            if (VehicleCabins.OpenRefusal(comp) is { } refused) open.Disable(refused);
            return open;
        }
        if (comp.Cabin == null) return null;
        var close = new Command_Action
        {
            defaultLabel = "PhobosCabinRoom_Close".Translate().Resolve(),
            defaultDesc = "PhobosCabinRoom_CloseDesc".Translate(name).Resolve(),
            icon = SystemIcons.For(Icons + "CloseCabin"),
            action = () => OrderClose(comp),
        };
        if (CloseRefusal(comp) is { } wait) close.Disable(wait);
        return close;
    }
}

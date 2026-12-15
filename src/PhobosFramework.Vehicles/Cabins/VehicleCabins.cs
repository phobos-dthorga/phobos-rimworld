using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

/// <summary>
/// Walk-in cabins (Framework, vehicle cabins, 22 Nov 2026; the owner's request after the UH-60M Black Hawk's; docs/development/vehicle-cabins.md).
/// A vehicle with a cabin comp has a small pocket map, the game's own, made when the first person goes in and removed once nobody is inside and
/// the vehicle stands on a map. Its way out always leads to wherever the vehicle now is; the game will not close the map the vehicle left while
/// people are in the cabin. Written from the game's own portal code. Behind the "Walk-in cabins" setting (on). The player's people only.
/// </summary>
public static class VehicleCabins
{
    /// <summary>How long going in or out takes, as through the game's own portals (90 ticks there; a vehicle's door is quicker).</summary>
    public const int PassTicks = 60;

    public static bool Enabled => VehicleSystemsMod.Settings.vehicleCabins;

    public static CompPhobosVehicleCabin? Of(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosVehicleCabin>();

    /// <summary>Whether to offer the cabin at all on this vehicle: it has one, the setting is on, and it is the player's.</summary>
    public static bool Offered(VehiclePawn vehicle) => Enabled && Of(vehicle) is { HasLayout: true } && vehicle.Faction == Faction.OfPlayer && !vehicle.Dead;

    /// <summary>Why nobody can go in now, or null. <paramref name="people"/>: how many would go in together (two when one carries another).</summary>
    public static string? EnterRefusal(VehiclePawn vehicle, int people = 1)
    {
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (!vehicle.Spawned) return "PhobosCabin_NotHere".Translate(name).Resolve();
        if (OnMapFlight.Airborne(vehicle)) return "PhobosCabin_InTheAir".Translate(name).Resolve();
        // Nobody goes in while it is towed (fault-read 25 Nov 2026, C2): a trailer riding in a hitch off the map has no ticks of its own, so
        // people in its deck tent would be left on its inside, unfed, when the vehicle towing it drove off or joined a caravan.
        if (Hitches.Towing(vehicle) is { } towedBy) return "PhobosCabin_Hitched".Translate(name, towedBy.Vehicle.LabelShort.Named("TRACTOR")).Resolve();
        if (Room(vehicle) < people) return "PhobosCabin_Full".Translate(name).Resolve();
        return null;
    }

    // ---- Who is in the cabin, and how many more it takes (Framework 0.211.1; owner, 22 Nov 2026: seats and cabin share one limit) ----

    static readonly List<Pawn> none = new();

    /// <summary>
    /// Everyone in the vehicle's cabin now: aboard as much as anyone seated, for its weight, its oxygen and the seats' shared limit. While a
    /// cabin that closes is closed, the people held in it (Framework 0.713.0; rooms that close, "who counts as aboard"): they still weigh,
    /// still need the oxygen line and still take their places.
    /// </summary>
    public static IReadOnlyList<Pawn> Occupants(VehiclePawn? vehicle)
    {
        CompPhobosVehicleCabin? comp = Of(vehicle);
        if (comp?.Cabin is { } cabin) return cabin.mapPawns.AllPawnsSpawned;
        return comp != null && comp.Props.closes ? CabinRooms.HeldPeople(comp) : none;
    }

    /// <summary>The vehicle's passenger seats (seats that neither drive nor man a weapon) and how many are taken.</summary>
    public static void PassengerSeats(VehiclePawn vehicle, out int seats, out int seated)
    {
        seats = seated = 0;
        if (vehicle.handlers == null) return;
        foreach (VehicleRoleHandler handler in vehicle.handlers)
        {
            if (handler.role == null || handler.role.handlingTypes != HandlingType.None) continue;
            seats += handler.role.Slots;
            seated += handler.thingOwner.Count;
        }
    }

    /// <summary>How many more people may go into the cabin: its own places, and the passenger seats it shares with those seated.</summary>
    public static int Room(VehiclePawn vehicle)
    {
        if (Of(vehicle) is not { } comp) return 0;
        PassengerSeats(vehicle, out int seats, out int seated);
        Phobos.Framework.Vehicles.Rules.CabinPlan plan = comp.Layout.Plan;
        int places = Phobos.Framework.Vehicles.Rules.CabinLayoutRule.Places(plan);
        // A tent on the deck is no part of the cab: it holds its own places, whatever the seats hold (Framework 0.217.0).
        if (comp.Props.deckTent) return System.Math.Max(0, places - Occupants(vehicle).Count);
        return Phobos.Framework.Vehicles.Rules.CabinRoomRule.CabinRoom(seats, seated, places, Occupants(vehicle).Count);
    }

    /// <summary>Why nobody can leave now, or null: the vehicle must stand on a map, on the ground.</summary>
    public static string? LeaveRefusal(VehiclePawn? vehicle)
    {
        if (vehicle == null || vehicle.Destroyed) return "PhobosCabin_NoVehicle".Translate().Resolve();
        NamedArgument name = vehicle.LabelShort.Named("VEHICLE");
        if (!vehicle.Spawned) return "PhobosCabin_LeaveInFlight".Translate(name).Resolve();
        if (OnMapFlight.Airborne(vehicle)) return "PhobosCabin_LeaveInTheAir".Translate(name).Resolve();
        return null;
    }

    /// <summary>Why a closed cabin cannot be opened now, or null: its vehicle must stand on a map (in the air is fine).</summary>
    public static string? OpenRefusal(CompPhobosVehicleCabin comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (!vehicle.Spawned) return "PhobosCabin_NotHere".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (!comp.Layout.Plan.Valid) return "PhobosCabinRoom_NoPlan".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();
        return null;
    }

    /// <summary>
    /// The cabin's map, made now if it is not open. A closed cabin (Framework 0.713.0) is set down from its ledger: bare, then everything as it
    /// was, when it opens under the plan it closed under; else laid out from the plan now, and its people and free things set down (RL6).
    /// </summary>
    public static Map? Open(CompPhobosVehicleCabin comp)
    {
        if (comp.Cabin is { } open) return open;
        VehiclePawn vehicle = comp.Vehicle;
        if (!vehicle.Spawned) return null;
        CabinLayoutSpec layout = comp.Layout;
        if (!layout.Plan.Valid) return null;
        Phobos.Framework.Rooms.PhobosRoomLedger? closed = CabinRooms.ClosedLedger(comp);
        bool bare = closed != null && CabinRooms.OpensBare(comp, closed);
        CabinGeneration.Generating = comp;
        CabinGeneration.Plan = layout.Plan;
        CabinGeneration.Bare = bare;
        try
        {
            // The plan with its wall round it (Framework 0.573.1): a closed room, and wide enough for the game's camera.
            var size = new IntVec3(Phobos.Framework.Vehicles.Rules.CabinLayoutRule.MapSide(layout.Plan.Width), 1,
                Phobos.Framework.Vehicles.Rules.CabinLayoutRule.MapSide(layout.Plan.Length));
            Map map = PocketMapUtility.GeneratePocketMap(size, VehicleCabinDefOf.PhobosVehicleCabinMap, null, vehicle.Map);
            comp.SetCabin(map);
            if (closed != null) CabinRooms.SetDown(comp, closed, map, bare);
            HoldAir(map);
            // A deck tent is noted apart, so its opening is never taken for a cabin's (Framework 0.217.0).
            if (comp.Props.deckTent)
            {
                if (Seen.Wants("vehicles.deck-tent-opened", vehicle)) Seen.Note("vehicles.deck-tent-opened", vehicle, $"{layout.Plan.Width} x {layout.Plan.Length}");
            }
            else if (Seen.Wants("vehicles.cabin-opened", vehicle)) Seen.Note("vehicles.cabin-opened", vehicle, $"{layout.Plan.Width} x {layout.Plan.Length}",
                layout.whenFitted.Count == 0 ? "as built" : string.Join(" + ", layout.whenFitted.Select(f => f.defName)));
            return map;
        }
        finally
        {
            CabinGeneration.Generating = null;
            CabinGeneration.Plan = null;
            CabinGeneration.Bare = false;
        }
    }

    /// <summary>The way out inside an open cabin, or null.</summary>
    public static Building_PhobosCabinWayOut? WayOut(Map? cabin) =>
        cabin?.listerThings.ThingsOfDef(VehicleCabinDefOf.PhobosCabinWayOut).OfType<Building_PhobosCabinWayOut>().FirstOrDefault();

    /// <summary>Where someone leaving stands: a free cell beside the vehicle.</summary>
    public static IntVec3 BesideVehicle(VehiclePawn vehicle)
    {
        Map map = vehicle.Map;
        foreach (IntVec3 cell in vehicle.OccupiedRect().ExpandedBy(1).EdgeCells)
        {
            if (cell.InBounds(map) && cell.Standable(map)) return cell;
        }
        return CellFinder.StandableCellNear(vehicle.Position, map, 8f);
    }

    /// <summary>Puts a person through the door, as the game's own portals do: drafted stays drafted, ordered work is cleared, a lord is told
    /// they left. Whatever they carry comes with them. False, with a message, where there is nowhere to stand.</summary>
    public static bool Move(Pawn pawn, Map to, IntVec3 cell, Thing near)
    {
        if (!cell.IsValid || !cell.InBounds(to) || !cell.Standable(to)) cell = CellFinder.StandableCellNear(cell.IsValid ? cell : to.Center, to, 6f);
        if (!cell.IsValid)
        {
            Messages.Message("PhobosCabin_NoRoom".Translate(pawn.LabelShort.Named("PAWN")), near, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        bool drafted = pawn.IsPlayerControlled && pawn.Drafted;
        bool fireAtWill = pawn.drafter?.FireAtWill ?? true;
        pawn.DeSpawnOrDeselect();
        GenSpawn.Spawn(pawn, cell, to, Rot4.Random);
        if (drafted && pawn.drafter != null)
        {
            pawn.drafter.Drafted = true;
            pawn.drafter.FireAtWill = fireAtWill;
        }
        pawn.mindState.priorityWork.ClearPrioritizedWorkAndJobQueue();
        pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.ExitedMap);
        return true;
    }

    /// <summary>How a carried person is taken to a bed, as the game's own orders take them.</summary>
    public enum CarriedAs
    {
        /// <summary>One of ours, or a guest: rescued to a bed for colonists.</summary>
        Rescued,
        /// <summary>Already our prisoner: taken to a bed for prisoners.</summary>
        Prisoner,
        /// <summary>A downed enemy: captured, as the game's Capture order does, on a bed for prisoners.</summary>
        Captured,
        /// <summary>Our slave: rescued to a bed for slaves.</summary>
        Slave,
    }

    /// <summary>How a downed person carried into or out of a cabin is to be laid down (Framework 0.573.1).</summary>
    public static CarriedAs As(Pawn patient)
    {
        if (patient.IsPrisonerOfColony) return CarriedAs.Prisoner;
        if (patient.IsSlaveOfColony) return CarriedAs.Slave;
        if (patient.Faction != Faction.OfPlayer && patient.HostileTo(Faction.OfPlayer) && patient.CanBeCaptured()) return CarriedAs.Captured;
        return CarriedAs.Rescued;
    }

    /// <summary>
    /// Someone carrying a downed person has come through: they lay them on a free bed there of the kind the game gives them (a litter in the
    /// cabin, a bed at home), or set them down where they stand and say why. Since Framework 0.573.1 a prisoner or a downed enemy goes to a
    /// litter for prisoners, captured on the way as by the game's own Capture order, and a slave to one for slaves; before, the game found
    /// them no bed and they were left by the door. A drafted carrier lays them down too, as the game's own orders do drafted.
    /// </summary>
    public static void SettleCarried(Pawn carrier)
    {
        if (carrier.carryTracker?.CarriedThing is not Pawn patient) return;
        CarriedAs kind = As(patient);
        GuestStatus? status = kind switch
        {
            CarriedAs.Prisoner or CarriedAs.Captured => GuestStatus.Prisoner,
            CarriedAs.Slave => GuestStatus.Slave,
            _ => null,
        };
        Building_Bed? bed = RestUtility.FindBedFor(patient, carrier, checkSocialProperness: false, guestStatus: status);
        string? why = null;
        if (bed == null && status != null && WayOut(carrier.Map) != null) bed = LittersFor(carrier.Map, patient, carrier, status.Value, out why);
        carrier.carryTracker.TryDropCarriedThing(carrier.Position, ThingPlaceMode.Near, out Thing _);
        if (bed == null)
        {
            if (WayOut(carrier.Map) != null)
                Messages.Message("PhobosCabin_SetDown".Translate(patient.LabelShort.Named("PAWN"), (why ?? "PhobosCabin_NoFreeLitter".Translate().Resolve()).Named("REASON")),
                    patient, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        JobDef job = kind switch
        {
            CarriedAs.Captured => JobDefOf.Capture,
            CarriedAs.Prisoner => JobDefOf.TakeWoundedPrisonerToBed,
            _ => JobDefOf.Rescue,
        };
        Job take = JobMaker.MakeJob(job, patient, bed);
        take.count = 1;
        carrier.jobs.TryTakeOrderedJob(take, JobTag.Misc);
        if (Seen.Wants("vehicles.cabin-laid", carrier)) Seen.Note("vehicles.cabin-laid", carrier, variant: kind.ToString().ToLowerInvariant());
    }

    /// <summary>
    /// Turns a cabin's litters to the kind a prisoner or a slave needs, as the player would with a litter's own button, and gives back the one
    /// to use; null, with why, where it cannot (Framework 0.573.1). For prisoners the game makes every bed in a prison cell a prisoner's, so all
    /// the cabin's litters turn together, and only while none holds or belongs to anyone else: our own patients are never turned out. For a
    /// slave one free litter turns.
    /// </summary>
    static Building_Bed? LittersFor(Map cabin, Pawn patient, Pawn carrier, GuestStatus status, out string? why)
    {
        why = null;
        List<Building_Bed> litters = cabin.listerThings.ThingsOfDef(VehicleCabinDefOf.PhobosCabinLitter).OfType<Building_Bed>().ToList();
        Building_Bed? free = litters.FirstOrDefault(static litter => litter.AnyUnoccupiedSleepingSlot && litter.OwnersForReading.Count == 0);
        if (free == null) return null;
        if (status == GuestStatus.Slave)
        {
            free.ForOwnerType = BedOwnerType.Slave;
        }
        else
        {
            if (litters.Any(litter => litter.CurOccupants.Concat(litter.OwnersForReading).Any(static pawn => !pawn.IsPrisonerOfColony)))
            {
                why = "PhobosCabin_LittersHeldByOurs".Translate().Resolve();
                return null;
            }
            Room? room = free.GetRoom();
            // A cabin opened before Framework 0.573.1 has no wall of its own until everyone has left it and it opens again.
            if (room == null || !Building_Bed.RoomCanBePrisonCell(room))
            {
                why = "PhobosCabin_OpenToOutside".Translate().Resolve();
                return null;
            }
            foreach (Building_Bed litter in litters) litter.ForOwnerType = BedOwnerType.Prisoner;
            // As the game's own bed button does after turning them, so the cabin becomes a prison cell at once.
            free.GetDistrict()?.Notify_RoomShapeOrContainedBedsChanged();
            room.Notify_RoomShapeChanged();
        }
        Building_Bed? bed = RestUtility.FindBedFor(patient, carrier, checkSocialProperness: false, guestStatus: status);
        // The game's own bed rules still say no (their medical care set to none, for one): say so rather than "no free litter".
        if (bed == null) why = "PhobosCabin_LitterRefused".Translate(patient.LabelShort.Named("PAWN")).Resolve();
        return bed;
    }

    /// <summary>
    /// Keeps a cabin's air at its map's outdoor figure, which is the vehicle's cab air (Framework 0.573.1). With the map's edge as its wall the
    /// game took the cabin for open ground and gave it that figure at once; inside its own wall it is a room, which would drift there slowly.
    /// </summary>
    static void HoldAir(Map cabin)
    {
        float air = cabin.mapTemperature.OutdoorTemp;
        foreach (Room room in cabin.regionGrid.AllRooms)
        {
            if (!room.UsesOutdoorTemperature) room.Temperature = air;
        }
    }

    /// <summary>
    /// The vehicle's rare look: an open cabin nobody is in is removed once the vehicle stands on the ground, what was left in it set down beside
    /// the vehicle; and on the ground, an undrafted colonist inside with nothing to do walks out by themselves, so nobody idles there forgotten.
    /// A patient in a litter, and anyone at work, stays.
    /// </summary>
    public static void RareLook(CompPhobosVehicleCabin comp)
    {
        if (comp.Cabin is not { } cabin) return;
        VehiclePawn vehicle = comp.Vehicle;
        Feed(vehicle, cabin);
        HoldAir(cabin);
        // A deck tent's people ride aboard once the vehicle is in a caravan (Framework 0.219.0).
        if (comp.Props.deckTent && !vehicle.Spawned && vehicle.GetVehicleCaravan() is { } caravan)
        {
            DeckTents.IntoCaravan(comp, cabin, caravan);
            return;
        }
        if (!vehicle.Spawned || OnMapFlight.Airborne(vehicle)) return;
        List<Pawn> inside = cabin.mapPawns.AllPawnsSpawned.ToList();
        if (inside.Count == 0)
        {
            // A cabin that closes keeps what was left in it (Framework 0.713.0), rather than setting it down beside the vehicle; one that
            // must wait (a fire) stays open until the next look.
            if (CabinRooms.Closes(comp)) CabinRooms.TryClose(comp, out string? _, "empty");
            else Close(comp, cabin);
            return;
        }
        Building_PhobosCabinWayOut? wayOut = WayOut(cabin);
        if (wayOut == null) return;
        // A deck tent: danger outside wakes everyone in it and sends them out (nobody on the map can see them).
        if (comp.Props.deckTent) DeckTents.RareLook(comp, cabin, wayOut, inside);
        foreach (Pawn pawn in inside)
        {
            if (pawn.Faction != Faction.OfPlayer || pawn.Drafted || pawn.Downed || pawn.InBed() || pawn.InMentalState) continue;
            JobDef? doing = pawn.CurJobDef;
            if (doing != null && doing != JobDefOf.Wait_Wander && doing != JobDefOf.GotoWander && doing != JobDefOf.Wait) continue;
            Job leave = JobMaker.MakeJob(VehicleCabinDefOf.PhobosVehicleSystems_LeaveCabin, wayOut);
            pawn.jobs.TryTakeOrderedJob(leave, JobTag.Misc);
            if (Seen.Wants("vehicles.cabin-left-idle", vehicle)) Seen.Note("vehicles.cabin-left-idle", vehicle, pawn.LabelShort);
        }
    }

    /// <summary>
    /// Food in a cabin (Framework 0.230.0; docs/development/vehicle-cabins.md): nobody can reach the vehicle's cargo from the cabin's pocket
    /// map, so a hungry person in it (a patient in a litter, someone in flight) went without. Anyone hungry inside now eats from the vehicle's
    /// cargo, as a caravan's people eat from its packs: the best food they can eat now by the game's own caravan rules, eaten whole as the
    /// game does there. Nothing to eat aboard, nothing happens, and the person stays hungry.
    /// </summary>
    static void Feed(VehiclePawn vehicle, Map cabin)
    {
        if (vehicle.inventory?.innerContainer is not { Count: > 0 } cargo) return;
        foreach (Pawn pawn in cabin.mapPawns.AllPawnsSpawned)
        {
            if (pawn.needs?.food is not { } food || (int)food.CurCategory < (int)HungerCategory.Hungry) continue;
            Thing? best = null;
            float bestScore = 0f;
            for (int index = 0; index < cargo.Count; index++)
            {
                Thing thing = cargo[index];
                if (!CaravanPawnsNeedsUtility.CanEatForNutritionNow(thing, pawn)) continue;
                float score = CaravanPawnsNeedsUtility.GetFoodScore(thing, pawn);
                if (best != null && score <= bestScore) continue;
                best = thing;
                bestScore = score;
            }
            if (best == null) continue;
            food.CurLevel += best.Ingested(pawn, food.NutritionWanted);
            if (best.Destroyed) cargo.Remove(best);
            if (Seen.Wants("vehicles.cabin-ate", vehicle)) Seen.Note("vehicles.cabin-ate", vehicle, pawn.LabelShort + ": " + best.LabelShort);
            if (cargo.Count == 0) return;
        }
    }

    static void Close(CompPhobosVehicleCabin comp, Map cabin)
    {
        VehiclePawn vehicle = comp.Vehicle;
        SetDownLeftovers(cabin, vehicle.Map, vehicle.Position);
        CloseMap(cabin);
        comp.SetCabin(null);
        if (Seen.Wants("vehicles.cabin-closed", vehicle)) Seen.Note("vehicles.cabin-closed", vehicle);
    }

    /// <summary>Everything movable left in the cabin is set down near a cell on another map.</summary>
    static void SetDownLeftovers(Map cabin, Map to, IntVec3 near)
    {
        foreach (Thing thing in cabin.listerThings.AllThings.Where(t => t.def.category == ThingCategory.Item).ToList())
        {
            thing.DeSpawn();
            GenPlace.TryPlaceThing(thing, near, to, ThingPlaceMode.Near);
        }
    }

    /// <summary>
    /// The vehicle is gone: everyone in its cabin, and what they left there, is set down beside the wreck, or, if it was lost off any map (in
    /// flight between places), on the map the cabin was last pointed at, else the player's home. Nobody is lost with a cabin.
    /// </summary>
    public static void Evacuate(CompPhobosVehicleCabin comp, Map? previousMap, IntVec3 at)
    {
        if (comp.Cabin is not { } cabin) return;
        EvacuateMap(cabin, comp.Vehicle.LabelShort, previousMap, at);
        comp.SetCabin(null);
    }

    /// <summary>
    /// Closes a cabin's map (the game's own way), keeping the view the player had (fault-read 25 Nov 2026, C8): the game's call sets the world
    /// view off, which pulled the player off the world map whenever a caravan's cabin closed.
    /// </summary>
    public static void CloseMap(Map cabin)
    {
        WorldRenderMode wanted = Find.World.renderer.wantedMode;
        PocketMapUtility.DestroyPocketMap(cabin);
        Find.World.renderer.wantedMode = wanted;
    }

    /// <summary>Sets everyone on a cabin's map, and what they left there, down on a map, then closes it. The vehicle's label names it.</summary>
    static void EvacuateMap(Map cabin, string vehicleLabel, Map? previousMap, IntVec3 at)
    {
        Map? to = previousMap is { Disposed: false } ? previousMap : (cabin.Parent as PocketMapParent)?.sourceMap;
        if (to == null || to.Disposed) to = Find.AnyPlayerHomeMap;
        if (to != null)
        {
            IntVec3 near = previousMap == to && at.IsValid ? at : to.Center;
            foreach (Pawn pawn in cabin.mapPawns.AllPawnsSpawned.ToList())
            {
                IntVec3 cell = CellFinder.StandableCellNear(near, to, 8f);
                if (!cell.IsValid) cell = CellFinder.RandomCell(to);
                pawn.DeSpawnOrDeselect();
                GenSpawn.Spawn(pawn, cell, to);
            }
            SetDownLeftovers(cabin, to, near);
            Messages.Message("PhobosCabin_Evacuated".Translate(vehicleLabel.Named("VEHICLE")), new TargetInfo(near, to), MessageTypeDefOf.NegativeEvent);
        }
        CloseMap(cabin);
    }

    /// <summary>
    /// Every in-game hour (fault-read 25 Nov 2026, C4): a cabin whose vehicle stopped being without being destroyed on a map (killed while
    /// off one, sold, abandoned from a caravan, left on a map that closed) would keep its people on its inside for ever, with its map running.
    /// Any cabin map whose vehicle is gone, or no longer the player's, is emptied onto its last map or the player's home, and closed.
    /// </summary>
    internal static void SweepOrphans()
    {
        CabinRooms.SweepOrphans(Orphaned);
        foreach (PocketMapParent pocket in Find.World.pocketMaps.ToList())
        {
            if (pocket.Map is not { } map || WayOut(map) == null) continue;
            CompPhobosVehicleCabin? comp = DeckTents.Of(map);
            VehiclePawn? vehicle = comp?.Vehicle;
            if (vehicle != null && !Orphaned(vehicle)) continue;
            if (comp != null)
            {
                Evacuate(comp, null, IntVec3.Invalid);
                continue;
            }
            EvacuateMap(map, "PhobosCabin_LostVehicle".Translate().Resolve(), null, IntVec3.Invalid);
        }
    }

    /// <summary>Whether a cabin's vehicle no longer carries it: gone, not the player's, or lying among the world's pawns rather than on a
    /// map, in a caravan, in a hitch or in flight.</summary>
    static bool Orphaned(VehiclePawn vehicle) =>
        vehicle.Destroyed || vehicle.Discarded || vehicle.Faction != Faction.OfPlayer
        || (!vehicle.Spawned && (vehicle.ParentHolder == null || vehicle.ParentHolder is RimWorld.Planet.WorldPawns));
}

/// <summary>Runs the cabins' orphan sweep once an in-game hour (fault-read 25 Nov 2026, C4). Saves nothing.</summary>
public sealed class WorldComponent_PhobosCabinSweep : RimWorld.Planet.WorldComponent
{
    public WorldComponent_PhobosCabinSweep(RimWorld.Planet.World world) : base(world) { }

    public override void WorldComponentTick()
    {
        base.WorldComponentTick();
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        if (Find.World.pocketMaps.Count == 0 && (Phobos.Framework.Rooms.GameComponent_PhobosRooms.Current?.Ledgers.Count ?? 0) == 0) return;
        VehicleCabins.SweepOrphans();
    }
}

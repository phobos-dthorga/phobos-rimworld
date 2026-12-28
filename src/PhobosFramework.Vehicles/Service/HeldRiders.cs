using System.Collections.Generic;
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
/// People inside a vehicle that another vehicle tows, slings or carries (Framework 0.898.1; docs/development/vehicle-low-loader.md, LL18).
/// Such a vehicle is held in a comp of its carrier's, off the map, and Vehicle Framework neither ticks it nor looks into it: whoever stayed
/// aboard had no needs, food or sleep and was missing from the convoy's people. This is the one place that finds them, keeps their seats
/// running, counts them in the convoy, and lets them down when the carrier has stood long enough. It works for any faction's vehicles, and
/// for any comp of ours that is an <see cref="IPhobosVehicleHolder"/>; another author's hold is that author's to run.
/// <para>In an aircraft in flight they wait as its own crew does: Vehicle Framework runs nobody's needs there.</para>
/// </summary>
public static class HeldRiders
{
    /// <summary>How deep a vehicle within a vehicle is followed: a chain of trailers with a machine on one of them (authored, a guard).</summary>
    const int MostDeep = 16;

    // The carriers whose held people were ticked this tick, by ID. Not saved: it lasts one tick.
    static int tickedAt = -1;
    static readonly HashSet<int> ticked = new();

    /// <summary>Whether nobody has ticked this carrier's held people yet this tick.</summary>
    static bool FirstThisTick(VehiclePawn carrier)
    {
        int now = Find.TickManager.TicksGame;
        if (now != tickedAt)
        {
            tickedAt = now;
            ticked.Clear();
        }
        return ticked.Add(carrier.thingIDNumber);
    }

    /// <summary>Whether another vehicle, a garage or a depot of ours holds this one now.</summary>
    public static bool IsHeld(VehiclePawn vehicle) => vehicle.ParentHolder is IPhobosVehicleHolder;

    /// <summary>The convoy a vehicle travels in as one of its own, driving itself: null for one that is towed, slung or carried along in it
    /// (<see cref="Ext_Vehicles.GetVehicleCaravan"/> names the convoy for both, since 0.898.1). For what its own wheels and engine do.</summary>
    public static VehicleCaravan? OwnCaravan(this VehiclePawn vehicle) => IsHeld(vehicle) ? null : vehicle.GetVehicleCaravan();

    /// <summary>Every vehicle this one tows, slings or carries off the map, and what those hold in turn.</summary>
    public static List<VehiclePawn> Vehicles(VehiclePawn carrier)
    {
        var found = new List<VehiclePawn>();
        Collect(carrier, found, 0);
        return found;
    }

    static void Collect(VehiclePawn carrier, List<VehiclePawn> found, int deep)
    {
        if (deep >= MostDeep) return;
        List<ThingComp> comps = carrier.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is not IPhobosVehicleHolder holder) continue;
            foreach (VehiclePawn held in holder.HeldVehicles)
            {
                if (held == null || found.Contains(held)) continue;
                found.Add(held);
                Collect(held, found, deep + 1);
            }
        }
    }

    /// <summary>The people in one vehicle: in its seats, and those laid in its cargo.</summary>
    public static IEnumerable<Pawn> Aboard(VehiclePawn vehicle)
    {
        foreach (VehicleRoleHandler seat in vehicle.handlers)
        {
            foreach (Pawn pawn in seat.thingOwner) yield return pawn;
        }
        if (vehicle.inventory == null) yield break;
        foreach (Thing thing in vehicle.inventory.innerContainer)
        {
            if (thing is Pawn pawn) yield return pawn;
        }
    }

    /// <summary>Everyone in a vehicle this one tows, slings or carries.</summary>
    public static IEnumerable<Pawn> In(VehiclePawn carrier) => Vehicles(carrier).SelectMany(Aboard);

    /// <summary>Whether anyone rides in a vehicle this one tows, slings or carries. Makes nothing while it holds none.</summary>
    public static bool Any(VehiclePawn carrier)
    {
        List<ThingComp> comps = carrier.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is not IPhobosVehicleHolder holder) continue;
            foreach (VehiclePawn _ in holder.HeldVehicles) return In(carrier).Any();
        }
        return false;
    }

    /// <summary>One tick for the people in these vehicles, as Vehicle Framework gives the seats of a vehicle that stands on a map.</summary>
    public static void TickSeats(List<VehiclePawn> vehicles)
    {
        for (int i = 0; i < vehicles.Count; i++)
        {
            VehiclePawn vehicle = vehicles[i];
            if (vehicle.Destroyed) continue;
            List<VehicleRoleHandler> seats = vehicle.handlers;
            for (int k = 0; k < seats.Count; k++)
            {
                if (seats[k].thingOwner.Count > 0) seats[k].DoTick();
            }
            ThingOwner<Thing>? cargo = vehicle.inventory?.innerContainer;
            if (cargo == null) continue;
            // Only the people laid in the cargo: its goods keep still, as they always have. From the end, for one who dies leaves it.
            for (int k = cargo.Count - 1; k >= 0; k--)
            {
                if (k < cargo.Count && cargo[k] is Pawn lying) lying.DoTick();
            }
        }
    }

    // ---- On a map ----

    /// <summary>Whether the carrier stands still on a map's ground.</summary>
    static bool Standing(VehiclePawn carrier) => carrier.Spawned && carrier.vehiclePather is not { Moving: true } && !FlightRegistry.InAir(carrier) && !OnMapFlight.Airborne(carrier);

    /// <summary>Lets everyone in the vehicles this one holds down beside it, and tells the player.</summary>
    static void GetDown(VehiclePawn carrier, int waited)
    {
        var down = new List<Pawn>();
        VehiclePawn? from = null;
        foreach (VehiclePawn vehicle in Vehicles(carrier))
        {
            foreach (Pawn pawn in Aboard(vehicle).ToList())
            {
                if (!vehicle.RemovePawn(pawn)) continue;
                carrier.SpawnPawnNearVehicle(pawn);
                down.Add(pawn);
                from ??= vehicle;
            }
        }
        if (from == null) return;
        if (carrier.Faction == Faction.OfPlayer)
        {
            VehicleNotices.Send("PhobosHeldRiders_GotDown".Translate(from.LabelShort.Named("LOAD"), carrier.LabelShort.Named("VEHICLE")).Resolve(),
                new LookTargets(down), MessageTypeDefOf.NeutralEvent);
        }
        bool standing = down.All(p => p.Spawned && p.Map == carrier.Map);
        if (Seen.WantsResult("vehicles.held-riders.got-down", standing, carrier))
            Seen.Result("vehicles.held-riders.got-down", standing, carrier, from.def.defName, null, new KeyValuePair<string, double>[] { new("people", down.Count), new("waited", waited) });
    }

    /// <summary>
    /// What a holder comp keeps for the people in what it holds while its vehicle is on a map: call <see cref="Tick"/> every tick that
    /// somebody rides there. In a convoy <see cref="LookAt"/>'s caravan runs them instead.
    /// </summary>
    public sealed class Watch
    {
        int idle;

        /// <summary>One tick for them; after Vehicle Framework's own wait on standing ground they get down.</summary>
        public void Tick(VehiclePawn carrier)
        {
            // Framework 0.958.3: a carrier with two holder comps (a hold and a sling) has two watches, and each ticks everyone the carrier
            // holds. Only the first to ask in a tick does; before, their needs and bleeding ran twice as fast.
            if (!carrier.Spawned || !FirstThisTick(carrier)) return;
            TickSeats(Vehicles(carrier));
            idle = HeldRiderRule.Idle(idle, 1, carrier.Spawned, Standing(carrier));
            if (!HeldRiderRule.GetDown(idle, VehiclePawn.TicksTillDismount)) return;
            int waited = idle;
            idle = 0;
            GetDown(carrier, waited);
        }

        /// <summary>Nobody rides there now: the next to do so waits from the start.</summary>
        public void Rest() => idle = 0;

        public void Expose(string key) => Scribe_Values.Look(ref idle, key);
    }

    // ---- In a convoy ----

    /// <summary>The vehicles held by a convoy's own that somebody rides in, or null when there are none.</summary>
    internal static List<VehiclePawn>? Ridden(VehicleCaravan caravan)
    {
        List<VehiclePawn>? ridden = null;
        List<VehiclePawn> own = caravan.VehiclesListForReading;
        for (int i = 0; i < own.Count; i++)
        {
            if (!Any(own[i])) continue;
            foreach (VehiclePawn held in Vehicles(own[i]))
            {
                if (Aboard(held).Any()) (ridden ??= new List<VehiclePawn>()).Add(held);
            }
        }
        return ridden;
    }

    /// <summary>Whether this person rides in a vehicle held by one of this convoy's.</summary>
    internal static bool RidesHeldIn(Pawn pawn, Caravan caravan) =>
        pawn.GetVehicle() is { } vehicle && IsHeld(vehicle) && caravan is VehicleCaravan && pawn.GetVehicleCaravan() == caravan;

    /// <summary>Whether somebody who owns the convoy, other than this one, sits in a vehicle of its own: Vehicle Framework's own test.</summary>
    static bool OwnerAhead(VehicleCaravan caravan, Pawn? but) =>
        caravan.VehiclesListForReading.Any(v => !v.Dead && v.AllPawnsAboard.Any(o => o != but && caravan.IsOwner(o)));

    static IEnumerable<Pawn> OwnersHeld(VehicleCaravan caravan, Pawn? but) =>
        caravan.VehiclesListForReading.Where(v => !v.Dead).SelectMany(In).Where(p => p != but && !p.Dead && CaravanUtility.IsOwner(p, caravan.Faction));

    /// <summary>Whether the convoy goes on without this one: somebody who owns it is left in its vehicles or in one they tow or carry.</summary>
    public static bool OwnerLeft(VehicleCaravan caravan, Pawn? but)
    {
        bool ahead = OwnerAhead(caravan, but);
        return HeldRiderRule.ConvoyGoesOn(ahead, !ahead && OwnersHeld(caravan, but).Any());
    }

    /// <summary>Whether the convoy goes on only because of the people in a vehicle it tows or carries.</summary>
    internal static bool MustComeForward(VehicleCaravan caravan, Pawn? but)
    {
        bool ahead = OwnerAhead(caravan, but);
        return HeldRiderRule.ComeForward(ahead, !ahead && OwnersHeld(caravan, but).Any());
    }

    /// <summary>Nobody is left in the convoy's own vehicles: those riding behind take seats there, or walk with it where there are none.</summary>
    internal static void ComeForward(VehicleCaravan caravan, Pawn? but)
    {
        List<Pawn> coming = OwnersHeld(caravan, but).OrderBy(p => p.Downed).ToList();
        foreach (Pawn pawn in coming)
        {
            VehiclePawn? from = pawn.GetVehicle();
            if (!caravan.VehiclesListForReading.ToList().Any(v => !v.Dead && v.TryAddPawn(pawn))) from?.DisembarkPawn(pawn);
        }
        caravan.RecacheVehicles();
        if (coming.Count == 0) return;
        if (caravan.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosHeldRiders_CameForward".Translate(coming[0].LabelShort.Named("PERSON"), caravan.LabelShort.Named("CONVOY")).Resolve(),
                caravan, MessageTypeDefOf.NegativeEvent);
        }
        bool goesOn = OwnerAhead(caravan, but);
        if (Seen.WantsResult("vehicles.held-riders.came-forward", goesOn, coming[0])) Seen.Result("vehicles.held-riders.came-forward", goesOn, coming[0]);
    }

    /// <summary>Everyone in a held vehicle gets down and walks with the convoy: before its vehicles are left somewhere.</summary>
    internal static void AllDown(VehicleCaravan caravan)
    {
        foreach (VehiclePawn vehicle in caravan.VehiclesListForReading.SelectMany(Vehicles).ToList())
        {
            foreach (Pawn pawn in Aboard(vehicle).ToList()) vehicle.DisembarkPawn(pawn);
        }
    }

    /// <summary>
    /// The convoy's rare look, for the test list only: that everyone riding behind is among its people, and that one of them grows hungry on
    /// the way, which is what a frozen rider never did. Costs nothing with the seen-in-play setting off.
    /// </summary>
    internal static void LookAt(VehicleCaravan caravan, WorldObjectComp_PhobosVehicleCaravan comp)
    {
        if (!Seen.On || comp.Ridden is not { Count: > 0 } ridden) return;
        List<Pawn> riders = ridden.SelectMany(Aboard).ToList();
        if (riders.Count == 0) return;
        bool listed = riders.All(p => caravan.PawnsListForReading.Contains(p) && p.GetCaravan() == caravan);
        if (Seen.WantsResult("vehicles.held-riders.in-convoy", listed, ridden[0]))
            Seen.Result("vehicles.held-riders.in-convoy", listed, ridden[0], ridden[0].def.defName, null, new KeyValuePair<string, double>[] { new("people", riders.Count) });
        Pawn? watched = riders.FirstOrDefault(p => p.needs?.food != null);
        float food = watched?.needs.food.CurLevel ?? 0f;
        if (watched != null && watched == comp.FoodOf && food < comp.FoodWas && Seen.Wants("vehicles.held-riders.hungry", watched))
            Seen.Note("vehicles.held-riders.hungry", watched, ridden[0].def.defName, values: new KeyValuePair<string, double>[] { new("eaten", comp.FoodWas - food) });
        comp.FoodOf = watched;
        comp.FoodWas = food;
    }
}

/// <summary>
/// Vehicle Framework lists a convoy's people as those aboard its own vehicles (VehicleCaravan.RecacheVehicles), so whoever rode in a vehicle
/// one of them tows, slings or carries was left out: never fed, never listed (LL18). A postfix adds them after its own, so the game and every
/// mod that reads the convoy's people sees them, and notes which held vehicles need their seats run
/// (<see cref="WorldObjectComp_PhobosVehicleCaravan.CompTick"/>). Nothing changes for a convoy with nobody riding behind.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.RecacheVehicles))]
public static class Patch_RecacheVehicles_HeldRiders
{
    public static void Postfix(VehicleCaravan __instance, List<Pawn> ___allPawns)
    {
        List<VehiclePawn>? ridden = HeldRiders.Ridden(__instance);
        if (__instance.GetComponent<WorldObjectComp_PhobosVehicleCaravan>() is { } comp) comp.Ridden = ridden;
        if (ridden == null) return;
        foreach (VehiclePawn vehicle in ridden)
        {
            foreach (Pawn pawn in HeldRiders.Aboard(vehicle))
            {
                if (!___allPawns.Contains(pawn)) ___allPawns.Add(pawn);
            }
        }
    }
}

/// <summary>
/// Which convoy a person or a vehicle is in (Ext_Vehicles.GetVehicleCaravan). Vehicle Framework walks out from a seat to its vehicle and on,
/// but stops at a holder it does not know, so whoever rode in a towed, slung or carried vehicle was in no convoy: the game then stops all
/// their needs, and Vehicle Framework cannot let them down there. A postfix carries the walk on through our holders. It leaves at once for
/// anyone it has an answer for, and for everyone who is in no vehicle.
/// </summary>
[HarmonyPatch(typeof(Ext_Vehicles), nameof(Ext_Vehicles.GetVehicleCaravan))]
public static class Patch_GetVehicleCaravan_HeldRiders
{
    const int MostSteps = 32;

    public static void Postfix(Pawn pawn, ref VehicleCaravan __result)
    {
        if (__result != null || pawn == null) return;
        IThingHolder? at = pawn.ParentHolder;
        for (int i = 0; i < MostSteps; i++)
        {
            VehiclePawn? vehicle = at switch
            {
                VehicleRoleHandler seat => seat.vehicle,
                Pawn_InventoryTracker cargo => cargo.pawn as VehiclePawn,
                VehicleComp comp and IPhobosVehicleHolder => comp.Vehicle,
                _ => null,
            };
            if (vehicle == null) break;
            at = vehicle.ParentHolder;
        }
        if (at is VehicleCaravan caravan) __result = caravan;
    }
}

/// <summary>Who owns a convoy (Caravan.IsOwner): Vehicle Framework adds those aboard its own vehicles, and this postfix those riding in a
/// vehicle one of them holds, by the game's own rule.</summary>
[HarmonyPatch(typeof(Caravan), nameof(Caravan.IsOwner))]
public static class Patch_IsOwner_HeldRiders
{
    public static void Postfix(Caravan __instance, Pawn p, ref bool __result)
    {
        if (!__result && p != null && HeldRiders.RidesHeldIn(p, __instance)) __result = CaravanUtility.IsOwner(p, __instance.Faction);
    }
}

/// <summary>Whether a person is in a convoy (Caravan.ContainsPawn): the same postfix, for the same people.</summary>
[HarmonyPatch(typeof(Caravan), nameof(Caravan.ContainsPawn))]
public static class Patch_ContainsPawn_HeldRiders
{
    public static void Postfix(Caravan __instance, Pawn p, ref bool __result)
    {
        if (!__result && p != null && HeldRiders.RidesHeldIn(p, __instance)) __result = true;
    }
}

/// <summary>
/// The death of the last colonist in a convoy's own vehicles (VehicleCaravan.Notify_MemberDied). Vehicle Framework then deletes the convoy,
/// its vehicles and whoever is in them, not knowing that somebody is alive in a vehicle it tows. <b>This prefix skips the original in that
/// one case</b>, because the original's only other ending is that deletion: it does what Vehicle Framework does for any other death, and
/// those riding behind come forward to the empty seats, so the next death is judged by Vehicle Framework's own test again.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.Notify_MemberDied))]
public static class Patch_MemberDied_HeldRiders
{
    public static bool Prefix(VehicleCaravan __instance, Pawn member)
    {
        if (!__instance.Spawned || !HeldRiders.MustComeForward(__instance, member)) return true;
        member.Strip();
        __instance.RemovePawn(member);
        HeldRiders.ComeForward(__instance, member);
        __instance.RecacheStatAverages();
        return false;
    }
}

/// <summary>
/// Leaving a convoy's vehicles parked on the world map (StashedVehicle.Create), or in a garage of ours: Vehicle Framework takes everyone out
/// of the convoy's own vehicles first, but whoever rode in a towed one would be shut in with it. A prefix, which never skips the original,
/// has them get down before it starts.
/// </summary>
[HarmonyPatch(typeof(StashedVehicle), nameof(StashedVehicle.Create))]
public static class Patch_StashedVehicleCreate_HeldRiders
{
    public static void Prefix(VehicleCaravan vehicleCaravan)
    {
        if (vehicleCaravan != null) HeldRiders.AllDown(vehicleCaravan);
    }
}

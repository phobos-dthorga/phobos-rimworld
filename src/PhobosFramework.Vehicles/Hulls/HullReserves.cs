using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Machines;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
using Phobos.Framework.Settling;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What her batteries and plant hold, as her census last counted them (Framework 0.837.0, SH22; docs/development/strategic-submarine-plant.md,
/// SP30 to SP36). Derived, never saved: the next census counts again.
/// </summary>
/// <param name="StoredWattDays">Charge in every battery of every room, open or closed.</param>
/// <param name="MaxWattDays">What they hold full.</param>
/// <param name="MadeWatts">What her generators in open rooms give at their rating, counting those stopped for want of air, not those stopped for quiet.</param>
/// <param name="BurnsAir">Whether any of those burns fuel, and so needs air (SB24).</param>
/// <param name="HotelWatts">What her machines draw, besides her motors.</param>
/// <param name="HeldShare">The share of her plant's output her cooling lets it give (SH22).</param>
/// <param name="Batteries">How many batteries she has aboard: with none, her hull keeps its endurance stat.</param>
/// <param name="SteadyWatts">What the generators that rig for quiet leaves alone give now: those that burn nothing and have no noise figure.</param>
public readonly record struct HullCharge(double StoredWattDays, double MaxWattDays, double MadeWatts, bool BurnsAir, double HotelWatts, double HeldShare, int Batteries,
    double SteadyWatts = 0);

/// <summary>
/// The host of her reserve (Framework 0.837.0; SP13's hook, first used here): reads her rooms' real batteries and plant for her time under, the
/// charge she sheds by, and the speed her plant keeps up by itself; and draws what her motors use from her batteries. What switches her generators
/// off and on, for want of air or for quiet, is <see cref="HullPlant"/>.
/// <para>The game runs each open room's own power: its machines draw from its batteries and its generators charge them, as on land. What it
/// cannot know is added here, once a census: her motors, and what her cooling holds her plant back by. A closed room rests as it is
/// (rooms that close): its generators give nothing and its batteries only lend their charge to her motors while it is shut, and when it opens
/// again its plant is summed for the hours it was shut, as a place that sleeps is (Framework 0.840.0, SP37; the owner's answer to card
/// sub-plant-room-closed, "Sum it when it wakes").
/// Cost: one pass over her rooms' buildings an hour; the reading itself is a few sums on figures kept from that pass.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class HullReserves
{
    static HullReserves()
    {
        DiveReserves.Register(Read);
        DiveReserves.RegisterQuiet(RigRooms);
    }

    /// <summary>Rigs her open rooms for quiet, or lifts the order (SF7, SP17): the machines there with a quiet rank see it at their next look, and
    /// her generators and other loud machines stop at once (<see cref="HullPlant"/>). A room that
    /// opens later takes the order as it stands (<see cref="HullRooms.Open"/>, and after a load).</summary>
    static void RigRooms(VehiclePawn vehicle, bool on)
    {
        if (HullRooms.Of(vehicle) is not { } comp) return;
        foreach ((string _, Map map) in comp.OpenRooms()) QuietOrders.Set(map, on);
        HullPlant.Look(comp);
    }

    /// <summary>
    /// What a generator resting in a closed room is running at, in watts, or 0: its rating while it has fuel and is switched on (or was stopped only
    /// for want of air or for quiet) and she can breathe, and nothing while she is rigged for quiet on a good charge.
    /// Its room is summed as having run for those hours when it opens (SP37), so it is heard for them too
    /// (Framework 0.899.0) [A].
    /// </summary>
    internal static double RunningShut(CompPhobosHullRooms comp, ThingWithComps machine)
    {
        if (machine.GetComp<CompPowerPlant>() is not { } plant || machine.GetComp<CompRefuelable>() is not { HasFuel: true } || machine.IsBrokenDown()) return 0;
        if (machine.GetComp<CompFlickable>() is { SwitchIsOn: false } flick && !(HullPlant.Holds(comp, machine.ThingID) && flick.WantsFlick())) return 0;
        return Submersibles.CompOf(comp.Vehicle) is { } sub && (!CanBreathe(sub) || HullPlant.RestsForQuiet(comp, sub)) ? 0 : Math.Max(0, -plant.Props.PowerConsumption);
    }

    /// <summary>Her reserve from her rooms, or null for a hull with no rooms or no battery aboard.</summary>
    public static DiveReserveReading? Read(VehiclePawn vehicle)
    {
        if (HullRooms.Of(vehicle) is not { Charge: { Batteries: > 0 } charge } comp || Submersibles.CompOf(vehicle) is not { } sub) return null;
        double plant = PlantGives(charge, sub);
        double best = Math.Max(0, comp.Props.propulsionWatts);
        double motors = sub.UnderWay ? BoatReserveRule.PropulsionWatts(best, sub.AskedSpeedShare) : 0;
        double hours = BoatReserveRule.HoursLeft(charge.StoredWattDays, charge.HotelWatts, motors, plant);
        double share = charge.MaxWattDays > 0 ? charge.StoredWattDays / charge.MaxWattDays : 0;
        return new DiveReserveReading(hours, share, plant > charge.HotelWatts + motors, charge.BurnsAir,
            BoatReserveRule.SustainedShare(plant, charge.HotelWatts, best));
    }

    /// <summary>What her plant gives now: nothing while it cannot breathe; else its rating, held to what her cooling takes away.</summary>
    static double PlantGives(HullCharge charge, CompPhobosSubmersible sub) =>
        BreathesNow(charge, sub) ? charge.MadeWatts * charge.HeldShare : 0;

    /// <summary>
    /// What her plant gives now, in watts, over open and closed rooms alike (Framework 0.933.0, for her sea trials): an open room's as her last census
    /// rated it, held to her cooling, and a closed room's generators at their rating where they would be running. 0 where nothing runs.
    /// </summary>
    internal static double PlantNow(CompPhobosHullRooms comp, CompPhobosSubmersible sub)
    {
        double watts = comp.Charge is { } charge ? PlantGives(charge, sub) : 0;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (comp.Open(spec.key) != null || HullRooms.LedgerIfAny(comp, spec.key) is not { closed: true } ledger) continue;
            foreach (PhobosHeldPlace place in ledger.places)
            {
                if (place.thing is not ThingWithComps machine || machine.GetComp<CompPowerPlant>() is not { } plant) continue;
                if (machine.GetComp<CompRefuelable>() != null) watts += RunningShut(comp, machine);
                // One that burns nothing (a radioisotope generator) needs no air, and is not stopped for quiet.
                else if (!machine.IsBrokenDown() && machine.GetComp<CompFlickable>() is not { SwitchIsOn: false }) watts += Math.Max(0, -plant.Props.PowerConsumption);
            }
        }
        return watts;
    }

    static bool BreathesNow(HullCharge charge, CompPhobosSubmersible sub) =>
        BoatReserveRule.PlantRuns(charge.BurnsAir, !sub.Down, sub.MastsUp, sub.MastsUp);

    /// <summary>Whether a plant that burns air could run aboard her now: surfaced, or with her snorkel up.</summary>
    internal static bool CanBreathe(CompPhobosSubmersible sub) => BoatReserveRule.PlantRuns(true, !sub.Down, sub.MastsUp, sub.MastsUp);

    /// <summary>Adds the hours since the last census to each closed room's breathing hours (SP37).</summary>
    static void CountBreath(CompPhobosHullRooms comp, double hours)
    {
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (!HullRooms.Closed(comp, spec.key)) continue;
            comp.breathedShut.TryGetValue(spec.key, out float had);
            comp.breathedShut[spec.key] = had + (float)hours;
        }
    }

    // ---- Her old tank (card sub-her-fuel) ----

    /// <summary>Sets down beside her the chemfuel of a tank her Def no longer has, once she stands on a map, and says so.</summary>
    public static void ReturnTank(CompPhobosHullRooms comp)
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (!vehicle.Spawned) return;
        int count = (int)Math.Floor(comp.tankToReturn);
        comp.tankToReturn = 0;
        if (count <= 0) return;
        int left = count;
        while (left > 0)
        {
            Thing fuel = ThingMaker.MakeThing(ThingDefOf.Chemfuel);
            fuel.stackCount = Math.Min(left, ThingDefOf.Chemfuel.stackLimit);
            left -= fuel.stackCount;
            if (!GenPlace.TryPlaceThing(fuel, vehicle.Position, vehicle.Map, ThingPlaceMode.Near))
            {
                comp.tankToReturn += fuel.stackCount;
                fuel.Destroy(DestroyMode.Vanish);
            }
        }
        int setDown = count - (int)comp.tankToReturn;
        if (setDown <= 0) return;
        Messages.Message("PhobosHullRooms_TankReturned".Translate(vehicle.LabelShort.Named("VEHICLE"), setDown.Named("COUNT")).Resolve(),
            vehicle, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("sub.tank-returned", vehicle))
            Seen.Note("sub.tank-returned", vehicle, $"{setDown} chemfuel set down", null, new[] { new KeyValuePair<string, double>("chemfuel", setDown) });
    }

    // ---- A plant room opened again (SP37) ----

    /// <summary>The ticks a reopened room's nets are given to stand before its plant is summed: the game builds them at its next tick.</summary>
    const int WakeAfterTicks = 30;

    /// <summary>
    /// A room has opened from its ledger: the machines she stopped in it, for want of air or for quiet, are switched on again for its sums, her next
    /// look after them (<see cref="HullPlant.Look"/>) stopping them again where the reason still holds, and its
    /// shut spell is kept to be summed once its power nets stand.
    /// </summary>
    public static void Opened(CompPhobosHullRooms comp, string key, Map map, int closedAt)
    {
        comp.breathedShut.TryGetValue(key, out float breathed);
        comp.breathedShut.Remove(key);
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
        {
            if (HullPlant.Holds(comp, building.ThingID)) HullPlant.LetGo(comp, building);
        }
        int now = Find.TickManager.TicksGame;
        if (closedAt < 0 || now <= closedAt) return;
        comp.waking.Add(new PhobosPlantWaking { key = key, fromTick = closedAt, toTick = now, breathedHours = breathed });
    }

    /// <summary>
    /// Sums each reopened room's plant for its shut spell through the places' own sums (<see cref="PlacePower.Settle"/>): its generators burn
    /// their fuel and its batteries charge and drain hour by hour, over the hours she could breathe where anything in it burns air.
    /// </summary>
    public static void Wake(CompPhobosHullRooms comp)
    {
        int now = Find.TickManager.TicksGame;
        for (int i = comp.waking.Count - 1; i >= 0; i--)
        {
            PhobosPlantWaking wake = comp.waking[i];
            if (now - wake.toTick < WakeAfterTicks) continue;
            comp.waking.RemoveAt(i);
            if (comp.Open(wake.key) is not { } map || comp.Vehicle.MapHeld is not { } outside) continue;
            bool burnsAir = false;
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
                if (building.GetComp<CompPowerPlant>() != null && building.GetComp<CompRefuelable>() != null)
                {
                    burnsAir = true;
                    break;
                }
            double shut = SettleUpRule.Hours(wake.fromTick, wake.toTick);
            double share = BoatReserveRule.WakeShare(burnsAir, wake.breathedHours, shut);
            if (share <= 0) continue;
            PowerReport report = PlacePower.Settle(map, BoatReserveRule.WakeHours(SettleUp.Hours(outside.Tile, wake.fromTick, wake.toTick), share));
            if (VehicleSystemsMod.Logger.DebugEnabled)
                VehicleSystemsMod.Logger.Debug($"{wake.key} of {comp.Vehicle.LabelShort} woke: {shut:0.#} h shut, summed at {share:P0}, {report.nets} nets, {report.fuelBurnt:0.#} fuel");
            if (report.nets > 0 && Seen.Wants("sub.plant-room-woke", comp.Vehicle))
                Seen.Note("sub.plant-room-woke", comp.Vehicle, $"{wake.key}: {shut:0.#} h shut, {report.fuelBurnt:0.#} fuel burnt", null, new[]
                {
                    new KeyValuePair<string, double>("hoursShut", shut), new KeyValuePair<string, double>("share", share),
                    new KeyValuePair<string, double>("fuelBurnt", report.fuelBurnt),
                });
        }
    }

    /// <summary>
    /// Her census's hourly look: counts her batteries and plant, and draws her motors' use and
    /// what her plant is held back by from her batteries, shared out by what each holds. Called with the hours since the last look.
    /// </summary>
    public static HullCharge Look(CompPhobosHullRooms comp, HullBudgets budgets, double hours)
    {
        var batteries = new List<CompPowerBattery>();
        double rated = 0, running = 0, steady = 0;
        bool burnsAir = false;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            if (comp.Open(spec.key) is { } map)
            {
                foreach (Building building in map.listerBuildings.allBuildingsColonist)
                {
                    if (building.GetComp<CompPowerBattery>() is { } battery) batteries.Add(battery);
                    if (building.GetComp<CompPowerPlant>() is not { } generator || generator.Props.PowerConsumption >= 0) continue;
                    CompRefuelable? fuel = building.GetComp<CompRefuelable>();
                    if (building.IsBrokenDown() || (fuel != null && !fuel.HasFuel)) continue;
                    if (building.GetComp<CompFlickable>() is { SwitchIsOn: false } && !comp.stoppedForAir.Contains(building.ThingID)) continue;
                    rated += -generator.Props.PowerConsumption;
                    if (generator.PowerOn) running += Math.Max(0, generator.PowerOutput);
                    if (!HullRooms.LoudGenerator(building)) steady += Math.Max(0, generator.PowerOutput);
                    if (fuel != null) burnsAir = true;
                }
                continue;
            }
            if (HullRooms.LedgerIfAny(comp, spec.key) is not { closed: true } ledger) continue;
            foreach (PhobosHeldPlace place in ledger.places)
                if ((place.thing as ThingWithComps)?.GetComp<CompPowerBattery>() is { } battery) batteries.Add(battery);
        }

        // Her batteries take shore power at a berth with services, or in a dock (Framework 0.935.0, YD20).
        HullShorePower.Look(comp, batteries, hours);
        double stored = 0, full = 0;
        foreach (CompPowerBattery battery in batteries)
        {
            stored += battery.StoredEnergy;
            full += battery.Props.storedEnergyMax;
        }
        var charge = new HullCharge(stored, full, rated, burnsAir, budgets.PowerDrawnWatts,
            // A worn switchboard passes on only part of what her plant makes (Framework 0.935.0, YD17).
            budgets.PlantHeldShare * HullFaults.Of(comp.Vehicle).Plant, batteries.Count, steady);
        CompPhobosSubmersible? diver = Submersibles.CompOf(comp.Vehicle);
        // A closed room's plant rests while she is rigged for quiet, as it does without air (SF7, slice sub-s14).
        if (hours > 0 && (diver == null || (CanBreathe(diver) && !HullPlant.RestsForQuiet(comp, diver)))) CountBreath(comp, hours);
        if (diver is not { } sub || batteries.Count == 0 || hours <= 0) return charge;
        double motors = sub.UnderWay ? BoatReserveRule.PropulsionWatts(Math.Max(0, comp.Props.propulsionWatts), sub.AskedSpeedShare) : 0;
        double heldBack = running * (1 - charge.HeldShare);
        double take = (motors + heldBack) * hours / GenDate.HoursPerDay;
        if (take > 0 && stored > 0) stored -= Draw(batteries, stored, take);
        if (heldBack > 0 && Seen.Wants("sub.plant-held-back", comp.Vehicle))
            Seen.Note("sub.plant-held-back", comp.Vehicle, $"plant held to {charge.HeldShare:P0}", null, new[]
            {
                new KeyValuePair<string, double>("heldShare", charge.HeldShare), new KeyValuePair<string, double>("madeWatts", running),
            });
        charge = charge with { StoredWattDays = Math.Max(0, stored) };
        if (Seen.Wants("sub.reserve-from-batteries", comp.Vehicle))
            Seen.Note("sub.reserve-from-batteries", comp.Vehicle, $"{charge.Batteries} batteries, {stored:0} of {full:0} Wd", null, new[]
            {
                new KeyValuePair<string, double>("batteries", charge.Batteries), new KeyValuePair<string, double>("chargeShare", full > 0 ? stored / full : 0),
                new KeyValuePair<string, double>("motorWatts", motors),
            });
        return charge;
    }

    /// <summary>Takes watt-days from her batteries, each giving by what it holds, never more than it holds; returns what was taken.</summary>
    static double Draw(List<CompPowerBattery> batteries, double stored, double take)
    {
        double share = Math.Min(1, take / stored), taken = 0;
        foreach (CompPowerBattery battery in batteries)
        {
            float from = Math.Min(battery.StoredEnergy, (float)(battery.StoredEnergy * share));
            if (from <= 0) continue;
            battery.DrawPower(from);
            taken += from;
        }
        return taken;
    }
}

/// <summary>A plant room opened again, waiting to be summed for the spell it was shut (SP37): saved, since a save may fall between.</summary>
public sealed class PhobosPlantWaking : IExposable
{
    public string key = "";
    public int fromTick, toTick;
    public float breathedHours;

    public void ExposeData()
    {
        Scribe_Values.Look(ref key, "PhobosWaking_Key", "");
        Scribe_Values.Look(ref fromTick, "PhobosWaking_From");
        Scribe_Values.Look(ref toTick, "PhobosWaking_To");
        Scribe_Values.Look(ref breathedHours, "PhobosWaking_Breathed");
    }
}

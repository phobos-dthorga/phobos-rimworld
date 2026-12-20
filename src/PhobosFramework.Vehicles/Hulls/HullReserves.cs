using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Rooms;
using Phobos.Framework.Rules;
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
/// <param name="MadeWatts">What her generators in open rooms give at their rating, counting those stopped for want of air.</param>
/// <param name="BurnsAir">Whether any of those burns fuel, and so needs air (SB24).</param>
/// <param name="HotelWatts">What her machines draw, besides her motors.</param>
/// <param name="HeldShare">The share of her plant's output her cooling lets it give (SH22).</param>
/// <param name="Batteries">How many batteries she has aboard: with none, her hull keeps its endurance stat.</param>
public readonly record struct HullCharge(double StoredWattDays, double MaxWattDays, double MadeWatts, bool BurnsAir, double HotelWatts, double HeldShare, int Batteries);

/// <summary>
/// The host of her reserve (Framework 0.837.0; SP13's hook, first used here): reads her rooms' real batteries and plant for her time under, the
/// charge she sheds by, and the speed her plant keeps up by itself; draws what her motors use from her batteries; and stops the generators that
/// burn fuel while she is under with her masts down, starting them again once she can breathe (SB24, fire needs air).
/// <para>The game runs each open room's own power: its machines draw from its batteries and its generators charge them, as on land. What it
/// cannot know is added here, once a census: her motors, and what her cooling holds her plant back by. A closed room rests as it is
/// (rooms that close), so its generators give nothing and its batteries only lend their charge to her motors [A, card sub-plant-room-closed].
/// Cost: one pass over her rooms' buildings an hour; the reading itself is a few sums on figures kept from that pass.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class HullReserves
{
    static HullReserves() => DiveReserves.Register(Read);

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

    static bool BreathesNow(HullCharge charge, CompPhobosSubmersible sub) =>
        BoatReserveRule.PlantRuns(charge.BurnsAir, !sub.Down, sub.MastsUp, sub.MastsUp);

    /// <summary>
    /// Her census's hourly look: counts her batteries and plant, stops or starts the generators that burn air, and draws her motors' use and
    /// what her plant is held back by from her batteries, shared out by what each holds. Called with the hours since the last look.
    /// </summary>
    public static HullCharge Look(CompPhobosHullRooms comp, HullBudgets budgets, double hours)
    {
        var batteries = new List<CompPowerBattery>();
        var burners = new List<ThingWithComps>();
        double rated = 0, running = 0;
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
                    bool stoppedByUs = comp.stoppedForAir.Contains(building.ThingID);
                    if (building.IsBrokenDown() || (fuel != null && !fuel.HasFuel)) continue;
                    if (building.GetComp<CompFlickable>() is { SwitchIsOn: false } && !stoppedByUs) continue;
                    rated += -generator.Props.PowerConsumption;
                    if (generator.PowerOn) running += Math.Max(0, generator.PowerOutput);
                    if (fuel == null) continue;
                    burnsAir = true;
                    burners.Add(building);
                }
                continue;
            }
            if (HullRooms.LedgerIfAny(comp, spec.key) is not { closed: true } ledger) continue;
            foreach (PhobosHeldPlace place in ledger.places)
                if ((place.thing as ThingWithComps)?.GetComp<CompPowerBattery>() is { } battery) batteries.Add(battery);
        }

        double stored = 0, full = 0;
        foreach (CompPowerBattery battery in batteries)
        {
            stored += battery.StoredEnergy;
            full += battery.Props.storedEnergyMax;
        }
        var charge = new HullCharge(stored, full, rated, burnsAir, budgets.PowerDrawnWatts, budgets.PlantHeldShare, batteries.Count);
        if (Submersibles.CompOf(comp.Vehicle) is not { } sub) return charge;

        Breathe(comp, sub, burners, BreathesNow(charge, sub));
        if (batteries.Count == 0 || hours <= 0) return charge;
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

    /// <summary>
    /// Stops her fuel-burning generators while she cannot breathe and starts them again when she can, saying so once each way; only those she
    /// stopped herself are started, so a generator her crew switched off stays off.
    /// </summary>
    static void Breathe(CompPhobosHullRooms comp, CompPhobosSubmersible sub, List<ThingWithComps> burners, bool breathes)
    {
        int changed = 0;
        foreach (ThingWithComps burner in burners)
        {
            if (burner.GetComp<CompFlickable>() is not { } flick) continue;
            bool ours = comp.stoppedForAir.Contains(burner.ThingID);
            if (!breathes && flick.SwitchIsOn)
            {
                flick.SwitchIsOn = false;
                comp.stoppedForAir.Add(burner.ThingID);
                changed++;
            }
            else if (breathes && ours)
            {
                flick.SwitchIsOn = true;
                comp.stoppedForAir.Remove(burner.ThingID);
                changed++;
            }
        }
        if (changed == 0) return;
        NamedArgument name = comp.Vehicle.LabelShort.Named("VEHICLE");
        string variant = breathes ? "started" : "stopped";
        Messages.Message((breathes ? "PhobosHullRooms_PlantStarted" : "PhobosHullRooms_PlantStoppedForAir").Translate(name).Resolve(), comp.Vehicle,
            breathes ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("sub.plant-stopped-for-air", comp.Vehicle, variant))
            Seen.Note("sub.plant-stopped-for-air", comp.Vehicle, $"{changed} generators {variant}", variant, new[]
            {
                new KeyValuePair<string, double>("generators", changed),
            });
    }
}

using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Insides;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What rig for quiet did in her open rooms at her last look: machines held off, generators that run on for her charge, and loud
/// generators with no switch to hold.</summary>
internal readonly record struct QuietCount(int HeldOff, int RunsOn, int NoSwitch);

/// <summary>
/// What switches her generators and other loud machines off and on by itself (Framework 0.906.0, slice sub-s14; before it, only for want of air, in
/// <see cref="HullReserves"/>): fire needs air (SB24), and <b>rig for quiet stops what listeners hear, unless her charge is low</b> (SF7; the
/// owner's answer to card sub-quiet-plant). What each machine does is <see cref="QuietPlantRule"/>'s to say; this reads her rooms and moves switches.
/// <para><b>How a machine is stopped and brought back.</b> By the game's own power switch, which keeps two things apart: where the switch is, and
/// where the crew wants it. She moves only the first, so nobody is sent to flick it back, and a machine comes back only if the crew still wants it
/// on. It holds for the game's and other mods' generators alike. The few with no switch run on, and her window counts them.</para>
/// <para><b>Whose switch it is.</b> A machine that was off when the order came, or that somebody switches on by hand during it, is the crew's own until
/// the order is lifted. One the builders hold off for a repair is left to them.</para>
/// <para><b>Charge.</b> Judged for each power net, as a generator alone on a net with no battery has nothing to take over from it, and for all her
/// batteries together, as her motors draw on every one.</para>
/// <para>Cost: one pass over her open rooms' buildings at each census (an hour), and every 250 ticks only while she is rigged for quiet.</para>
/// </summary>
public static class HullPlant
{
    /// <summary>Whether she holds this machine off, for want of air or for quiet.</summary>
    internal static bool Holds(CompPhobosHullRooms comp, string id) => comp.stoppedForAir.Contains(id) || comp.stoppedForQuiet.Contains(id);

    /// <summary>Whether a closed room's generators rest for the order: while she is rigged for quiet on a good charge.</summary>
    internal static bool RestsForQuiet(CompPhobosHullRooms comp, CompPhobosSubmersible sub) => sub.RiggedQuiet && !comp.quietLow;

    /// <summary>Lets a machine she held go: on again if its crew still wants it on, else left as it is.</summary>
    internal static void LetGo(CompPhobosHullRooms comp, ThingWithComps machine)
    {
        comp.stoppedForAir.Remove(machine.ThingID);
        comp.stoppedForQuiet.Remove(machine.ThingID);
        QuietOrders.SetHeldOff(machine, false);
        if (machine.GetComp<CompFlickable>() is { SwitchIsOn: false } flick && flick.WantsFlick()) flick.SwitchIsOn = true;
    }

    static void HoldOff(CompPhobosHullRooms comp, ThingWithComps machine, CompFlickable flick, bool forQuiet)
    {
        flick.SwitchIsOn = false;
        (forQuiet ? comp.stoppedForAir : comp.stoppedForQuiet).Remove(machine.ThingID);
        (forQuiet ? comp.stoppedForQuiet : comp.stoppedForAir).Add(machine.ThingID);
        QuietOrders.SetHeldOff(machine, forQuiet);
    }

    /// <summary>
    /// Looks over the loud machines in her open rooms and puts each where it belongs now: off for want of air, off for quiet, or running. Called by
    /// her census, by the order itself, and at each rare look while she is rigged for quiet.
    /// </summary>
    public static void Look(CompPhobosHullRooms comp)
    {
        if (Submersibles.CompOf(comp.Vehicle) is not { } sub) return;
        bool quiet = sub.RiggedQuiet, breathes = HullReserves.CanBreathe(sub);
        double motors = sub.UnderWay ? BoatReserveRule.PropulsionWatts(Math.Max(0, comp.Props.propulsionWatts), sub.AskedSpeedShare) : 0;
        double lowest = double.NaN; // the lowest charge share that keeps a generator running, for the note
        if (!quiet) comp.quietLow = false;
        else if (comp.Charge is { } known)
        {
            // Her batteries together, as her last census counted them: with none aboard, each net answers for itself.
            comp.quietLow = known.Batteries > 0 && QuietPlantRule.RunsOn(comp.quietLow,
                QuietPlantRule.Reserve(known.StoredWattDays, known.MaxWattDays, known.HotelWatts + motors - known.SteadyWatts));
            if (comp.quietLow) lowest = known.StoredWattDays / known.MaxWattDays;
        }

        var nets = new Dictionary<PowerNet, bool>();
        var runsOnNow = new HashSet<string>();
        int heldOff = 0, noSwitch = 0, airStopped = 0, airStarted = 0, quietStopped = 0, quietStarted = 0;
        bool asWanted = true;
        foreach (HullRoomSpec spec in comp.Props.rooms)
        {
            // A room just opened waits to be summed for the hours it was shut, its plant switched on for it (SP37).
            if (comp.Open(spec.key) is not { } map || comp.waking.Exists(wake => wake.key == spec.key)) continue;
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                CompPowerPlant? generator = building.GetComp<CompPowerPlant>();
                if (generator is { Props.PowerConsumption: >= 0 }) generator = null;
                if (generator != null ? !HullRooms.LoudGenerator(building) : building.GetComp<CompPhobosLoud>() == null) continue;
                string id = building.ThingID;
                bool forAir = comp.stoppedForAir.Contains(id), forQuiet = comp.stoppedForQuiet.Contains(id);
                CompRefuelable? fuel = building.GetComp<CompRefuelable>();
                bool idle = building.IsBrokenDown() || fuel is { HasFuel: false };
                if (building.GetComp<CompFlickable>() is not { } flick)
                {
                    if (quiet && generator is { PowerOutput: > 0 }) noSwitch++;
                    continue;
                }
                if (building.GetComp<CompPhobosWalkIn>() is { OffForRepair: true }) continue;
                double rated = generator == null ? 0 : -generator.Props.PowerConsumption;

                if (quiet && !comp.quietCrewsOwn.Contains(id))
                {
                    if (forQuiet && flick.SwitchIsOn)
                    {
                        // Somebody walked over and switched it on: their order stands, with the warning.
                        LetGo(comp, building);
                        forQuiet = false;
                        comp.quietCrewsOwn.Add(id);
                        Give(comp, rated, fuel != null);
                        Tell(comp, "PhobosHullRooms_QuietByHand".Translate(building.LabelShort.Named("MACHINE"), comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(),
                            MessageTypeDefOf.CautionInput);
                    }
                    else if (!forAir && !forQuiet && !flick.SwitchIsOn) comp.quietCrewsOwn.Add(id);
                }
                bool crewsOwn = comp.quietCrewsOwn.Contains(id);
                bool runsOn = quiet && !crewsOwn && generator != null && (comp.quietLow | NetIsLow(comp, generator.PowerNet, motors, nets, ref lowest));

                switch (QuietPlantRule.Hold(generator != null && fuel != null, breathes, quiet, crewsOwn, runsOn))
                {
                    case PlantHold.NoAir:
                        if (forQuiet)
                        {
                            HoldOff(comp, building, flick, forQuiet: false);
                            Give(comp, rated, true); // her reserve counts what waits only for air
                            if (!quiet && flick.WantsFlick()) airStopped++; // the order is lifted, and it still cannot start: say why
                        }
                        else if (flick.SwitchIsOn && !idle)
                        {
                            HoldOff(comp, building, flick, forQuiet: false);
                            airStopped++;
                        }
                        break;
                    case PlantHold.Quiet:
                        if (!forQuiet && (forAir || (flick.SwitchIsOn && !idle)))
                        {
                            HoldOff(comp, building, flick, forQuiet: true);
                            Give(comp, -rated, false);
                            quietStopped++;
                            forQuiet = true;
                        }
                        else if (forQuiet) QuietOrders.SetHeldOff(building, true); // its line is not saved
                        if (forQuiet) heldOff++;
                        break;
                    default:
                        if (forAir || forQuiet)
                        {
                            LetGo(comp, building);
                            asWanted &= !flick.WantsFlick();
                            if (forQuiet) Give(comp, rated, fuel != null);
                            if (flick.SwitchIsOn && forAir) airStarted++;
                            else if (flick.SwitchIsOn) quietStarted++;
                        }
                        if (runsOn && flick.SwitchIsOn && !idle) runsOnNow.Add(id);
                        break;
                }
            }
        }
        comp.quietRunsOn = runsOnNow;
        if (!quiet) comp.quietCrewsOwn.Clear();
        int running = runsOnNow.Count + (quiet && comp.quietLow && breathes ? comp.closedRunning : 0);
        comp.quietCount = quiet ? new QuietCount(heldOff, running, noSwitch) : default;
        Say(comp, quiet, airStopped, airStarted, quietStopped, quietStarted, asWanted, lowest);
    }

    /// <summary>Whether the batteries on this net are too low for its generators to stop: worked out once a look for each net.</summary>
    static bool NetIsLow(CompPhobosHullRooms comp, PowerNet? net, double motors, Dictionary<PowerNet, bool> nets, ref double lowest)
    {
        if (net == null) return false; // joined to nothing: nobody leans on it
        if (nets.TryGetValue(net, out bool known)) return known;
        double stored = 0, full = 0, draw = 0;
        bool was = false;
        foreach (CompPowerBattery battery in net.batteryComps)
        {
            stored += battery.StoredEnergy;
            full += battery.Props.storedEnergyMax;
        }
        foreach (CompPowerTrader user in net.powerComps)
        {
            if (user is CompPowerPlant)
            {
                if (HullRooms.LoudGenerator(user.parent)) was |= comp.quietRunsOn.Contains(user.parent.ThingID);
                else if (user.PowerOn) draw -= Math.Max(0, user.PowerOutput); // it gives through the order
            }
            else if (user.PowerOn) draw -= user.PowerOutput;
            // Something that wants power and has none leans on the net too.
            else if (FlickUtility.WantsToBeOn(user.parent) && !user.parent.IsBrokenDown()) draw += Math.Max(0, user.Props.PowerConsumption);
        }
        // Her motors draw on every battery by what it holds.
        if (comp.Charge is { StoredWattDays: > 0 } all) draw += motors * Math.Min(1, stored / all.StoredWattDays);
        bool low = QuietPlantRule.RunsOn(was, QuietPlantRule.Reserve(stored, full, draw));
        if (low && full > 0) lowest = double.IsNaN(lowest) ? stored / full : Math.Min(lowest, stored / full);
        return nets[net] = low;
    }

    /// <summary>Keeps what her plant gives, as her reserve reads it, true between censuses.</summary>
    static void Give(CompPhobosHullRooms comp, double watts, bool burnsAir)
    {
        if (watts == 0 || comp.charge is not { } charge) return;
        comp.charge = charge with { MadeWatts = Math.Max(0, charge.MadeWatts + watts), BurnsAir = charge.BurnsAir || burnsAir };
    }

    // ---- What the player is told ----

    static void Say(CompPhobosHullRooms comp, bool quiet, int airStopped, int airStarted, int quietStopped, int quietStarted, bool asWanted, double lowest)
    {
        NamedArgument name = comp.Vehicle.LabelShort.Named("VEHICLE");
        QuietCount count = comp.quietCount;
        bool newlyRunsOn = count.RunsOn > 0 && !comp.saidRunsOn;
        comp.saidRunsOn = count.RunsOn > 0;
        if (airStopped > 0) Tell(comp, "PhobosHullRooms_PlantStoppedForAir".Translate(name).Resolve(), MessageTypeDefOf.CautionInput);
        if (airStarted > 0 && !newlyRunsOn) Tell(comp, "PhobosHullRooms_PlantStarted".Translate(name).Resolve(), MessageTypeDefOf.PositiveEvent);
        if (quietStopped > 0) Tell(comp, "PhobosHullRooms_QuietStopped".Translate(name, count.HeldOff.Named("COUNT")).Resolve(), MessageTypeDefOf.SilentInput);
        if (quietStarted > 0 && !quiet) Tell(comp, "PhobosHullRooms_QuietStarted".Translate(name).Resolve(), MessageTypeDefOf.SilentInput);
        if (newlyRunsOn) Tell(comp, "PhobosHullRooms_QuietRunsOn".Translate(name, count.RunsOn.Named("COUNT")).Resolve(), MessageTypeDefOf.CautionInput);

        if (airStopped > 0) NoteAir(comp, "stopped", airStopped);
        if (airStarted > 0) NoteAir(comp, "started", airStarted);
        if (quietStopped > 0 && Seen.Wants("sub.quiet-plant", comp.Vehicle, "stopped"))
            Seen.Note("sub.quiet-plant", comp.Vehicle, $"{count.HeldOff} loud machines held off", "stopped", Machines(count.HeldOff));
        // Whether each came back where its crew wants it, read back from its switch.
        if (quietStarted > 0 && !quiet && Seen.WantsResult("sub.quiet-plant-back", asWanted, comp.Vehicle))
            Seen.Result("sub.quiet-plant-back", asWanted, comp.Vehicle, $"{quietStarted} loud machines on again");
        if (!newlyRunsOn) return;
        string variant = double.IsNaN(lowest) ? "no battery" : "low charge";
        if (Seen.Wants("sub.quiet-runs-on", comp.Vehicle, variant))
            Seen.Note("sub.quiet-runs-on", comp.Vehicle, $"{count.RunsOn} generators run on, {variant}", variant, new[]
            {
                new KeyValuePair<string, double>("generators", count.RunsOn), new KeyValuePair<string, double>("chargeShare", double.IsNaN(lowest) ? 0 : lowest),
            });
    }

    static void NoteAir(CompPhobosHullRooms comp, string variant, int generators)
    {
        if (!Seen.Wants("sub.plant-stopped-for-air", comp.Vehicle, variant)) return;
        Seen.Note("sub.plant-stopped-for-air", comp.Vehicle, $"{generators} generators {variant}", variant, new[]
        {
            new KeyValuePair<string, double>("generators", generators),
        });
    }

    static KeyValuePair<string, double>[] Machines(int count) => new[] { new KeyValuePair<string, double>("machines", count) };

    static void Tell(CompPhobosHullRooms comp, string text, MessageTypeDef kind)
    {
        if (comp.Vehicle.Faction == Faction.OfPlayer) Messages.Message(text, comp.Vehicle, kind, historical: false);
    }

    /// <summary>Her window's lines on the order, while she is rigged for quiet.</summary>
    internal static IEnumerable<string> Lines(CompPhobosHullRooms comp)
    {
        QuietCount count = comp.quietCount;
        if (count.HeldOff > 0) yield return "PhobosHullRooms_QuietLineStopped".Translate(count.HeldOff.Named("COUNT")).Resolve();
        if (count.RunsOn > 0) yield return "PhobosHullRooms_QuietLineRunsOn".Translate(count.RunsOn.Named("COUNT")).Resolve();
        if (count.NoSwitch > 0) yield return "PhobosHullRooms_QuietLineNoSwitch".Translate(count.NoSwitch.Named("COUNT")).Resolve();
    }
}

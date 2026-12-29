using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Vehicles;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Vehicles.Rules;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Gives each vehicle design its loadout's parts and comp. A prefix, not a postfix: Vehicle Framework's ResolveReferences then
/// resolves our parts with its own (hitboxes, efficiency curves) and the base ThingDef resolves our comp. Vehicle Framework has
/// no hook between Def loading and this method, so a patch it is. Cross-references are resolved by now, so loadouts read fully.
/// </summary>
/// <summary>
/// Counts a set-up survey truck as an active deep scanner, so placing a deep drill shows the ore it found. The game asks only about colony buildings, and has no other way in. A postfix; only ever turns false to true.
/// Since Framework 0.324.0 (EM32), a map on a tile a survey halt read counts too: the ground was read, so its deep ore shows. One set look-up.
/// </summary>
[HarmonyPatch(typeof(DeepResourceGrid), nameof(DeepResourceGrid.AnyActiveDeepScannersOnMap))]
public static class SurveyTruckCountsAsScanner
{
    public static void Postfix(ref bool __result, Map ___map)
    {
        if (!__result) __result = CompPhobosSurveyTruck.AnySetUp(___map) || WorldComponent_PhobosRoadWork.Current?.HasOreReading(___map.Tile) == true;
    }
}

[HarmonyPatch(typeof(VehicleDef), nameof(VehicleDef.ResolveReferences))]
public static class VehicleDefResolvePatch
{
    public static void Prefix(VehicleDef __instance) => VehicleSystems.Inject(__instance);
}

/// <summary>
/// Keeps saved vehicles in step with their designs. Vehicle Framework saves a vehicle's parts as healths by position and rebinds
/// them to the design's list on load (VehicleStatHandler.ExposeData, read 8 Nov 2026): a design with more parts than the save leaves
/// the new ones uncreated, and one with fewer indexes past its list. The prefix drops saved parts beyond the design (a part this
/// service appended and no longer does, after a settings change); the postfix creates the design's new parts at full health, the
/// way the framework makes them for a new vehicle (the same rule as D'thorga Patches' Harrier part).
/// </summary>
[HarmonyPatch(typeof(VehicleStatHandler), nameof(VehicleStatHandler.ExposeData))]
public static class PartsOnLoad
{
    static readonly FieldInfo? VehicleField = AccessTools.Field(typeof(VehicleStatHandler), "vehicle");
    static readonly FieldInfo? ByKeys = AccessTools.Field(typeof(VehicleStatHandler), "componentsByKeys");
    static readonly FieldInfo? StatComponents = AccessTools.Field(typeof(VehicleStatHandler), "statComponents");
    static readonly MethodInfo? Recache = AccessTools.Method(typeof(VehicleStatHandler), "RecacheStatCategories");
    static readonly MethodInfo? MarkDirty = AccessTools.Method(typeof(VehicleStatHandler), "MarkAllDirty");
    // Set without the part's SetHealth: that raises the vehicle's health-changed event, whose list Vehicle Framework fills only in the
    // vehicle's PostLoad, after this, so every brake added to an older save threw and the rest were never made (Framework 0.273.3).
    static readonly FieldInfo? HealthField = AccessTools.Field(typeof(VehicleComponent), "health");

    public static void Prefix(VehicleStatHandler __instance)
    {
        if (Scribe.mode != LoadSaveMode.PostLoadInit || __instance.components == null) return;
        if (VehicleField?.GetValue(__instance) is not VehiclePawn vehicle) return;
        MoveToCurrentLayout(vehicle, __instance.components);
        int defined = vehicle.VehicleDef?.components?.Count ?? 0;
        int extra = __instance.components.Count - defined;
        if (extra <= 0) return;
        __instance.components.RemoveRange(defined, extra);
        Log.Message(VehicleSystemsMod.LogPrefix + " " + vehicle.LabelShort + " was saved with " + extra + " part" + (extra == 1 ? "" : "s")
                    + " its design no longer has; dropped.");
    }

    public static void Postfix(VehicleStatHandler __instance)
    {
        if (Scribe.mode != LoadSaveMode.PostLoadInit || __instance.components == null) return;
        if (VehicleField?.GetValue(__instance) is not VehiclePawn vehicle) return;
        // The first moment both the parts and the saved grades exist; a part's grade changes its maximum health, which is not saved.
        vehicle.GetComp<CompPhobosVehicleSystems>()?.Fittings.ReapplyGrades();
        // Extra tanks' capacity, which Vehicle Framework's offsets do not save, before anything burns or trims the fuel.
        vehicle.GetComp<CompPhobosVehicleSystems>()?.Fittings.SyncFuelCapacity(FuelExcess.Keep);
        List<VehicleComponentProperties>? defined = vehicle.VehicleDef?.components;
        if (defined == null || __instance.components.Count >= defined.Count) return;
        var byKeys = ByKeys?.GetValue(__instance) as Dictionary<string, VehicleComponent>;
        int added = 0;
        for (int i = __instance.components.Count; i < defined.Count; i++)
        {
            VehicleComponentProperties props = defined[i];
            try
            {
                if (Activator.CreateInstance(props.compClass, vehicle) is not VehicleComponent component)
                    throw new InvalidOperationException(props.compClass + " is not a vehicle component");
                component.Initialize(props);
                component.PostCreate();
                // A part added one for each part of a role (Framework 0.250.0, brakes at each wheel) takes the health of the one part the
                // vehicle was saved with, as the same brakes were simply counted as one before.
                if (EachPart.HealthFrom(vehicle.VehicleDef!, props.key) is { } source
                    && __instance.components.FirstOrDefault(c => c.props.key == source) is { } original)
                {
                    HealthField?.SetValue(component, Math.Clamp(component.MaxHealth * original.HealthPercent, 0f, component.MaxHealth));
                    // Seen in play (Framework 0.301.0, row 509): a part added per wheel took the wear of the one part an older save held.
                    if (Seen.Wants("vehicles.older-save-brakes", vehicle))
                        Seen.Note("vehicles.older-save-brakes", vehicle, props.key, null, new[] { new KeyValuePair<string, double>("health", original.HealthPercent) });
                }
                __instance.components.Add(component);
                if (byKeys != null) byKeys[props.key] = component;
                Recache?.Invoke(__instance, new object[] { component });
                added++;
            }
            catch (Exception error)
            {
                Log.Warning(VehicleSystemsMod.LogPrefix + " could not add the part " + props.key + " to " + vehicle.LabelShort + ": " + error.Message);
                break;
            }
        }
        if (added == 0) return;
        MarkDirty?.Invoke(__instance, null);
    }

    /// <summary>
    /// Framework 0.368.0 (the vehicle standard's batch 5): a vehicle saved with an older part layout drops the saved entries of the parts its
    /// design has had taken out since, last first, before Vehicle Framework binds the rest to the design in order, so every other part keeps its
    /// own wear (PartLayoutRule). Its systems' saved layout was read earlier in the load, so it is known here; it is then the current one.
    /// </summary>
    static void MoveToCurrentLayout(VehiclePawn vehicle, List<VehicleComponent> saved)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } comp) return;
        int was = comp.PartLayout;
        comp.PartLayout = PartLayouts.Current;
        List<RemovedPart> removed = comp.Props.removedParts;
        if (was >= PartLayouts.Current || removed.Count == 0) return;
        List<int> drop = Phobos.Framework.Vehicles.Rules.PartLayoutRule.DropAt(saved.Count, was, removed.Select(r => (r.index, r.layout)));
        foreach (int i in drop) saved.RemoveAt(i);
        if (drop.Count == 0) return;
        Log.Message(VehicleSystemsMod.LogPrefix + " " + vehicle.LabelShort + " was saved with " + drop.Count + " part" + (drop.Count == 1 ? "" : "s")
                    + " its design has since taken out (" + string.Join(", ", removed.Where(r => r.index < saved.Count + drop.Count).Select(r => r.key)) + "); dropped in place, so the other parts keep their wear.");
        if (Seen.Wants("vehicles.layout-moved", vehicle))
            Seen.Note("vehicles.layout-moved", vehicle, string.Join(", ", removed.Select(r => r.key)), null, new[] { new KeyValuePair<string, double>("dropped", drop.Count) });
    }

    /// <summary>Cuts a running vehicle's parts back to <paramref name="count"/> and rebuilds the lookups. Returns how many went.</summary>
    public static int TrimTo(VehicleStatHandler handler, int count)
    {
        int extra = handler.components.Count - count;
        if (extra <= 0 || count < 0) return 0;
        handler.components.RemoveRange(count, extra);
        if (ByKeys?.GetValue(handler) is IDictionary byKeys)
        {
            byKeys.Clear();
            foreach (VehicleComponent component in handler.components) byKeys[component.props.key] = component;
        }
        if (StatComponents?.GetValue(handler) is IDictionary statComponents)
        {
            statComponents.Clear();
            foreach (VehicleComponent component in handler.components) Recache?.Invoke(handler, new object[] { component });
        }
        MarkDirty?.Invoke(handler, null);
        return extra;
    }
}

/// <summary>
/// The drivetrain's speed cap: a vehicle whose engine cannot deliver the power, or whose wheels cannot get the grip, pays less path
/// cost each tick and so moves slower, without touching its MoveSpeed stat or path planning (drivetrain design). Vehicle Framework has
/// no extension point here. It runs first so Vanilla Vehicles Expanded's acceleration postfix, which also scales this cost and adds up
/// what it pays to decide when to brake, counts the capped figure (read from its 1.7 source, 8 Nov 2026).
/// </summary>
[HarmonyPatch(typeof(VehiclePathFollower), "CostToPayThisTick")]
public static class SpeedCapPatch
{
    [HarmonyPriority(Priority.First)]
    public static void Postfix(ref float __result, VehiclePawn ___vehicle)
    {
        if (___vehicle == null) return;
        // A boat's speed order (SF5's slider, Framework 0.731.0) holds it too, with or without the systems.
        float cap = (CompPhobosVehicleSystems.Of(___vehicle)?.SpeedCap ?? 1f) * Submersibles.SpeedShareOf(___vehicle);
        if (cap < 1f) __result *= cap;
    }
}

/// <summary>Lets the systems' stages scale any Vehicle Framework stat (a worn tyre slows the vehicle).</summary>
public class VehicleStatPart_PhobosSystems : VehicleStatPart
{
    public override float TransformValue(VehiclePawn vehicle, float value)
    {
        CompPhobosVehicleSystems? comp = vehicle?.GetComp<CompPhobosVehicleSystems>();
        if (comp == null || !comp.Usable) return value;
        // A thrown track stops the vehicle outright (Framework 0.115.0, M2): every faction's, read only when the stat is recalculated.
        if (statDef == VehicleStatDefOf.MoveSpeed && Mobility.ThrownTrack(vehicle!, comp.Props) != null) return 0f;
        float result = value * comp.StatFactor(statDef);
        // Fitted accessories take their kilograms from the cargo capacity (Framework 0.129.0, vehicle accessories); never below nothing.
        if (statDef == VehicleStatDefOf.CargoCapacity)
        {
            float kilograms = comp.Fittings.KilogramsFitted;
            if (kilograms > 0f) result = Math.Max(0f, result - kilograms);
            // The ammunition locker's room, for rounds only (Framework 0.319.0).
            result += AmmoLocker.Room(vehicle!, result, out _);
        }
        return result;
    }

    public override string ExplanationPart(VehiclePawn vehicle)
    {
        CompPhobosVehicleSystems? comp = vehicle?.GetComp<CompPhobosVehicleSystems>();
        if (comp == null || !comp.Usable) return "";
        if (statDef == VehicleStatDefOf.MoveSpeed && Mobility.ThrownTrack(vehicle!, comp.Props) is { } track)
        {
            return "PhobosVehicleSystems_StatTrackThrown".Translate((track.props.label ?? track.props.key).Named("PART")).Resolve();
        }
        string fitted = "";
        if (statDef == VehicleStatDefOf.CargoCapacity && comp.Fittings.KilogramsFitted > 0f)
        {
            fitted = "PhobosVehicleSystems_StatFittedKilograms".Translate(comp.Fittings.KilogramsFitted.ToString("0").Named("KILOGRAMS")).Resolve();
        }
        // The ammunition locker (Framework 0.319.0): its room, and why it counts less once other cargo spills into it.
        if (statDef == VehicleStatDefOf.CargoCapacity && AmmoLocker.Kilograms(vehicle!) is var locker && locker > 0f)
        {
            string line = AmmoLocker.SpilledWhenLastWorkedOut(vehicle!)
                ? "PhobosVehicleSystems_StatAmmoLockerSpilled".Translate(locker.ToString("0").Named("KILOGRAMS")).Resolve()
                : "PhobosVehicleSystems_StatAmmoLocker".Translate(locker.ToString("0").Named("KILOGRAMS")).Resolve();
            fitted = fitted.Length == 0 ? line : fitted + "\n" + line;
        }
        if (comp.StatFactor(statDef) == 1f) return fitted;
        string reasons = string.Join("\n", comp.StatFactorReasons(statDef));
        return fitted.Length == 0 ? reasons : reasons + "\n" + fitted;
    }
}

/// <summary>
/// What has to be settled after Vehicle Framework has added an upgrade's own amount to a stat, which it does last of all, after every stat
/// part (`VehicleStatWorker.TransformValue`); it has no extension point after that. It reads only when the stat is recalculated, and skips nothing.
/// <para>A thrown track stops the vehicle even with a speed upgrade (Framework 0.120.5, fault-read K2): our part's 0 became the upgrade's amount
/// (Vanilla Vehicles Expanded's Bulldog drove on at about 0.7 cells a second with a track gone). This keeps the 0.</para>
/// <para>A flight speed upgrade counts in the measure of the aircraft's real speed (Framework 0.1007.4, PV9): <see cref="WorldSpeeds.WithUpgrades"/>.</para>
/// </summary>
[HarmonyPatch(typeof(VehicleStatWorker), nameof(VehicleStatWorker.TransformValue))]
public static class AfterUpgradeOffsets
{
    public static void Postfix(VehicleStatWorker __instance, VehiclePawn vehicle, ref float __result)
    {
        if (vehicle == null) return;
        if (__instance.statDef == VehicleStatDefOf.FlightSpeed)
        {
            __result = WorldSpeeds.WithUpgrades(vehicle, __result);
            return;
        }
        if (__result <= 0f || __instance.statDef != VehicleStatDefOf.MoveSpeed) return;
        CompPhobosVehicleSystems? comp = vehicle.GetComp<CompPhobosVehicleSystems>();
        if (comp == null || !comp.Usable) return;
        if (Mobility.ThrownTrack(vehicle, comp.Props) != null) __result = 0f;
    }
}

/// <summary>
/// A destroyed part waits for supplies (vehicle health, slice 3): this list is what Vehicle Framework's repair job, its caravans and the
/// garage heal from, and it has no extension point. A postfix that takes the waiting parts out of a list made fresh for each call.
/// </summary>
[HarmonyPatch(typeof(VehicleStatHandler), nameof(VehicleStatHandler.ComponentsPrioritized), MethodType.Getter)]
public static class DestroyedPartsLeftForSupplies
{
    public static void Postfix(VehiclePawn ___vehicle, List<VehicleComponent> __result)
    {
        VehicleRepairs? repairs = ___vehicle?.GetComp<CompPhobosVehicleSystems>()?.Repairs;
        if (repairs != null) __result.RemoveAll(repairs.PartBlocked);
    }
}

/// <summary>
/// The watchdog on Vehicle Framework's own free repair (owner, 9 Nov 2026: a long repair and a stuck one look alike): each step reports the
/// vehicle's total health, and a mechanic whose steps stop raising it is stood down and told so. No extension point on the job; a postfix.
/// </summary>
[HarmonyPatch(typeof(JobDriver_RepairVehicle), "WorkComplete")]
public static class FreeRepairWatchdog
{
    public static void Postfix(JobDriver_RepairVehicle __instance, Pawn actor)
    {
        if (__instance.job?.targetA.Thing is not VehiclePawn vehicle) return;
        CompPhobosVehicleSystems? comp = vehicle.GetComp<CompPhobosVehicleSystems>();
        if (comp == null || !comp.Notify_FreeRepairStep(actor) || actor.CurJob != __instance.job) return;
        actor.jobs.EndCurrentJob(Verse.AI.JobCondition.Incompletable);
    }
}

/// <summary>While the watchdog has repairs waiting, Vehicle Framework's work giver leaves the vehicle alone.</summary>
[HarmonyPatch(typeof(WorkGiver_RepairVehicle), nameof(WorkGiver_RepairVehicle.CanBeWorkedOn))]
public static class FreeRepairWaits
{
    public static void Postfix(VehiclePawn vehicle, ref bool __result)
    {
        if (__result && vehicle.GetComp<CompPhobosVehicleSystems>()?.RepairsPaused == true) __result = false;
    }
}

/// <summary>
/// The spall liner is left out of a vehicle's overall health (Framework 0.209.0, fault-read of 21 Nov 2026). Vehicle Framework sums every
/// part, so a truck whose liner is not fitted, and so held at nothing by design, read "injured" from new (92 % on the Talus); a worn liner
/// has its own row and state on the Health tab instead. No extension point: Vehicle Framework's private sum, and its private setter. Acts
/// only on a vehicle that has a liner, so the Hind's and Mongoose's postfixes here, on their own aircraft, never meet it.
/// </summary>
[HarmonyPatch(typeof(VehicleStatHandler), "RecalculateHealthPercent")]
public static class SpallLinerLeftOutOfHealth
{
    static readonly Action<VehicleStatHandler, float> SetHealthPercent =
        AccessTools.MethodDelegate<Action<VehicleStatHandler, float>>(AccessTools.PropertySetter(typeof(VehicleStatHandler), nameof(VehicleStatHandler.HealthPercent)));

    public static void Postfix(VehicleStatHandler __instance)
    {
        // The glass too (Framework 0.238.0): its own row and state, never the vehicle's health.
        if (__instance.GetComponent(Spall.LinerKey) == null && __instance.GetComponent(Glass.Key) == null) return;
        float health = 0f, max = 0f;
        foreach (VehicleComponent part in __instance.components)
        {
            if (OwnGoodsParts.Is(part.props.key)) continue;
            health += part.Health;
            max += part.MaxHealth;
        }
        if (max > 0f) SetHealthPercent(__instance, health / max);
    }
}

/// <summary>The same for the question "does it need repairs?", or mechanics would walk to a vehicle with nothing they could do.</summary>
[HarmonyPatch(typeof(VehicleStatHandler), nameof(VehicleStatHandler.NeedsRepairs), MethodType.Getter)]
public static class DestroyedPartsNeedNoFreeRepair
{
    public static void Postfix(VehicleStatHandler __instance, VehiclePawn ___vehicle, ref bool __result)
    {
        if (!__result) return;
        VehicleRepairs? repairs = ___vehicle?.GetComp<CompPhobosVehicleSystems>()?.Repairs;
        if (repairs == null) return;
        __result = __instance.components.Any(part => part.HealthPercent < 1f && !repairs.PartBlocked(part));
    }
}

/// <summary>
/// On every part bound to a role: tells the vehicle's systems the part was hit. What counts is the health the part lost, not the
/// shot's damage: Combat Extended gives reactors the full damage before armour, sometimes twice, even when the armour stopped the
/// round (read 8 Nov 2026), and Vehicle Framework may fire before or after the health is written, so the comp compares the part's
/// health with what it last saw, here and on its next update. The kind of damage is passed on, for part-hit rules that name kinds
/// (a radiator holed by shot, not scratched by an animal or Vehicle Framework's hand brakes).
/// </summary>
public class Reactor_PhobosVehicleSystems : Reactor
{
    public string role = "";

    public override void Hit(VehiclePawn vehicle, VehicleComponent component, ref DamageInfo dinfo, VehicleComponent.Penetration penetration)
    {
        vehicle.GetComp<CompPhobosVehicleSystems>()?.Notify_PartSeen(role, component, dinfo.Def, dinfo.Weapon);
    }
}

/// <summary>
/// The lift-off check (owner's hover-limit setting, 8 Nov 2026): an aircraft that lifts off through Vehicle Framework's own launch
/// (its stock helicopters and the drop pods) and whose engines cannot lift it now, too heavy, too hot or with engines out, is refused
/// with the reason when the player chose to refuse. Every launch path and the launch button ask this method, which already gives
/// the button its reason (read from Vehicle Framework 1.6, 8 Nov 2026); a postfix adds ours only when it would otherwise allow.
/// </summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.CanLaunchWithCargoCapacity))]
public static class LiftOffPatch
{
    public static void Postfix(CompVehicleLauncher __instance, ref bool __result, ref string disableReason)
    {
        if (!__result || __instance.Vehicle is not VehiclePawn vehicle) return;
        // Framework 0.106.0 (avionics A8): a stage's launch refusal, such as flight controls too damaged to fly, on every aircraft our
        // systems run. It replaces D'thorga Patches' Harrier-only rule, which reached any vehicle with a flight-control part.
        if (CompPhobosVehicleSystems.Of(vehicle)?.LaunchRefusal() is { } refusal)
        {
            __result = false;
            disableReason = refusal;
            return;
        }
        // Framework 0.119.0 (AD7): another mod's state may close the sky, such as an air defence on alert over the aircraft's map.
        if (LaunchChecks.Refusal(vehicle) is { } closed)
        {
            __result = false;
            disableReason = closed;
            return;
        }
        // Framework 0.149.0 and 0.151.0: an aircraft on our own flight answers for itself (Patch_CanLaunch_Flight): in the air its
        // thresholds, on the ground a straight lift-off or a roll along a strip.
        if (FlightArrival.Flies(vehicle) || !HoverLimits.RefusesLaunch(vehicle)) return;
        __result = false;
        disableReason = HoverLimits.LaunchRefusalText(vehicle);
    }
}

/// <summary>
/// A passenger's temperature comes from the cab (docs/development/vehicle-world-map-design.md): the game asks a held thing's
/// holders for a fixed temperature before it looks at the cell or the world tile (so a transport pod stays at 14 °C), and a
/// passenger's holder is the vehicle's role handler. The Framework's registry answers for holder types that registered a reader
/// (CabClimate registers VehicleRoleHandler); everything else falls through to the game. A postfix, so the game's own answers stand.
/// </summary>
[HarmonyPatch(typeof(ThingOwnerUtility), nameof(ThingOwnerUtility.TryGetFixedTemperature))]
public static class HeldTemperaturePatch
{
    public static void Postfix(IThingHolder holder, Thing forThing, ref float temperature, ref bool __result)
    {
        if (__result || holder == null) return;
        if (HeldTemperature.TryGet(holder, forThing, out float held))
        {
            temperature = held;
            __result = true;
        }
    }
}

/// <summary>
/// The drivetrain's speed cap on the world map: a caravan moves as its slowest vehicle, so a laden truck on mountains takes longer
/// per tile, and the caravan's own explanation says which vehicle holds it back. Vehicle Framework's utility has no extension point
/// for this; a postfix on the figure it returns.
/// </summary>
[HarmonyPatch(typeof(VehicleCaravanTicksPerMoveUtility), nameof(VehicleCaravanTicksPerMoveUtility.GetTicksPerMove),
    new[] { typeof(List<Pawn>), typeof(float), typeof(float), typeof(StringBuilder) })]
public static class CaravanSpeedCapPatch
{
    public static void Postfix(List<Pawn> pawns, StringBuilder explanation, ref int __result)
    {
        if (pawns == null || pawns.Count == 0) return;
        double worst = 1;
        VehiclePawn? slowest = null;
        bool byOrder = false;
        foreach (Pawn pawn in pawns)
        {
            if (pawn is not VehiclePawn vehicle) continue;
            CompPhobosVehicleSystems? comp = vehicle.GetComp<CompPhobosVehicleSystems>();
            float systems = comp != null && comp.Usable ? comp.SpeedCap : 1f;
            // A boat's speed order (SF5's slider, Framework 0.731.0; the owner's answer to sf-speed-hold) means the same at sea as on a map.
            float order = Submersibles.SpeedShareOf(vehicle);
            float cap = systems * order;
            if (cap < worst)
            {
                worst = cap;
                slowest = vehicle;
                byOrder = order < systems;
            }
        }
        // LR46 (Framework 0.650.0, WB13): a convoy towing a ship keeps TowRule.SpeedShare of its pace.
        double tow = RimWorld.Planet.CaravanUtility.GetCaravan(pawns[0]) is { } caravan ? Phobos.Framework.WorldMap.SeaDistress.PaceShare(caravan) : 1;
        if (tow < 1)
        {
            __result = CaravanRules.TicksPerMove(__result, tow);
            explanation?.AppendLine().Append("PhobosVehicleSystems_CaravanTowExplanation".Translate(((float)tow).ToStringPercent().Named("CAP")).Resolve());
        }
        if (slowest == null || worst >= 1) return;
        double combined = CaravanRules.CombineCaps(new[] { worst });
        __result = CaravanRules.TicksPerMove(__result, combined);
        explanation?.AppendLine().Append((byOrder ? "PhobosSubmersible_CaravanSpeedExplanation" : "PhobosVehicleSystems_CaravanCapExplanation").Translate(slowest.LabelShort.Named("VEHICLE"),
            ((float)combined).ToStringPercent().Named("CAP")).Resolve());
    }
}

/// <summary>
/// A vehicle that will not move (a flat battery, worn brakes, a cold boiler) stops its caravan too: Vehicle Framework asks each
/// vehicle's CanMoveFinal on the world map and halts the caravan when one says no (its VehicleCantMove). On a map the float menu
/// asks the comp's CanMove instead, so this applies only off-map; the reason is in the caravan's inspect text.
/// </summary>
[HarmonyPatch(typeof(VehiclePawn), nameof(VehiclePawn.CanMoveFinal), MethodType.Getter)]
public static class CaravanRefusalPatch
{
    public static void Postfix(VehiclePawn __instance, ref bool __result)
    {
        if (!__result || __instance.Spawned) return;
        CompPhobosVehicleSystems? comp = __instance.GetComp<CompPhobosVehicleSystems>();
        if (comp != null && comp.Usable && comp.MoveRefusal != null) __result = false;
        // Framework 0.322.0 (EM44): a convoy that turned back from an ambush waits for the road to clear. Cheap: only while any convoy waits.
        else if (AmbushChoices.Holding(__instance)) __result = false;
    }
}

/// <summary>
/// How fast an electric vehicle charges from the grid follows its battery's state: a cold battery takes charge slowly (charging a
/// frozen lithium battery fast damages it), a hot one too. Vehicle Framework draws ChargeRate from the grid's stored energy and adds
/// the same to the vehicle each time it charges, so scaling the getter keeps both sides equal. No extension point: the rate is a
/// protected property of CompFueledTravel. Postfix only.
/// </summary>
[HarmonyPatch(typeof(CompFueledTravel), "ChargeRate", MethodType.Getter)]
public static class ChargeRatePatch
{
    public static void Postfix(CompFueledTravel __instance, ref float __result)
    {
        CompPhobosVehicleSystems? comp = __instance.Vehicle?.GetComp<CompPhobosVehicleSystems>();
        if (comp != null && comp.Usable) __result *= comp.ChargeFactor;
    }
}

/// <summary>
/// Keeps the player's aircraft awake while they fly. The game stops ticking an idle world pawn at its next six-hourly sweep unless it is in a caravan, and an aircraft on the
/// world map counts as idle, so a holed tank stopped leaking and every system stopped running partway through a flight (owner, 9 Nov 2026). Vehicle Framework's own leak then
/// goes on at its usual rate; its fuel burn in flight is separate and needs the vehicle on a map, so nothing is charged twice.
/// </summary>
[HarmonyPatch(typeof(RimWorld.Planet.WorldPawns), "ShouldMothball")]
public static class FlyingAircraftStayAwakePatch
{
    public static void Postfix(ref bool __result, Pawn p)
    {
        if (!__result || p is not VehiclePawn { CompVehicleLauncher: not null } vehicle || vehicle.Faction != Faction.OfPlayer) return;
        // Framework 0.139.0: an aircraft down on its journey to refuel from its cargo is still on that journey.
        if (vehicle.CompVehicleLauncher.inFlight || vehicle.GetComp<CompPhobosVehicleSystems>() is { LandedRefuelUntil: > 0 }) __result = false;
    }
}

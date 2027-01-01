using System.Collections.Generic;
using System.Linq;
using Phobos.VehicleSystems;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// One kind of system a building of ours carries (Framework 0.628.0; docs/development/machine-systems.md, MS4): the shared model's quantities,
/// flows and stages, and what only a building has: the services a builder does to put a reading right (a chipper's blades sharpened).
/// </summary>
public class PhobosBuildingSystemDef : PhobosMachineSystemDef
{
    /// <summary>What a builder does to put a reading right, once it has gone past a level.</summary>
    public List<MachineServiceSpec> services = new();

    [Unsaved] Dictionary<string, double>? resolved;

    /// <summary>Its parameters as the model reads them, one dictionary for every building that carries it (a building has no overrides).</summary>
    public Dictionary<string, double> Parameters => resolved ??= new Dictionary<string, double>(parameters.AsDoubles());

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (MachineServiceSpec service in services)
        {
            if (QuantityIndex(service.quantity) < 0) yield return "service " + service.label + " names no quantity of this system (" + service.quantity + ")";
            if (service.work <= 0f) yield return "service " + service.label + " takes no work";
            foreach (MachineRestore also in service.alsoRestores)
                if (QuantityIndex(also.quantity) < 0) yield return "service " + service.label + " also restores " + also.quantity + ", which this system does not have";
        }
    }
}

/// <summary>
/// A builder's service to one reading (Framework 0.628.0): once the reading has gone past <see cref="above"/>, a builder with the skill brings
/// what it takes and sets it back to <see cref="value"/>. Done by the same builders' jobs as an upgrade or a plant's mending.
/// </summary>
public class MachineServiceSpec
{
    public string quantity = "";
    /// <summary>The reading past which the service is wanted (for a reading that falls as it wears, below it: <see cref="QuantitySpec.wears"/>).</summary>
    public float above = 0.5f;
    /// <summary>Wanted while the reading is below this instead (Framework 0.784.0), for a reading that falls without wearing, such as a
    /// fluid's level that only a leak lowers. NaN: <see cref="above"/> decides.</summary>
    public float below = float.NaN;
    /// <summary>What the reading is once the service is done.</summary>
    public float value;
    /// <summary>Other readings of the same system the service puts right as well (Framework 0.784.0): new hoses come filled with fluid.</summary>
    public List<MachineRestore> alsoRestores = new();
    /// <summary>What the work is called on the machine's line: "sharpen the blades".</summary>
    [MustTranslate] public string label = "";
    public float work = 600f;
    /// <summary>A figure by this name, set by a fitted upgrade (<see cref="Upgrades.PhobosUpgradeFigure"/>), is the share of this service's work it saves (Framework 0.1068.0): lifting gear
    /// for a heavy repair. Empty: nothing shortens it.</summary>
    public string savedByFigure = "";
    public int constructionSkill;
    public List<ThingDefCountClass> costList = new();
    /// <summary>
    /// A large repair, done inside the machine (Framework 0.723.0; docs/development/walk-in-machines.md, WR9): its materials are brought to
    /// the hatch as any service's, and its work is done by a team inside, at the inside's work points. On a machine with no inside
    /// (the vehicle part's <c>CompProperties_PhobosWalkIn</c>) it is done at the hatch like any other.
    /// </summary>
    public bool inside;
}

/// <summary>One more reading a service sets, and the value it sets it to (Framework 0.784.0).</summary>
public class MachineRestore
{
    public string quantity = "";
    public float value;
}

/// <summary>Whether any building carries machines, or a machine that runs hot (Framework 0.631.0): for the settings window, which shows a
/// setting only where some mod brings what it governs. Worked out once, after the Defs load.</summary>
public static class MachineKinds
{
    static bool? any, anyHeat;

    public static bool Any => any ??= DefDatabase<ThingDef>.AllDefsListForReading.Any(def => def.GetCompProperties<CompProperties_PhobosMachine>() != null);

    public static bool AnyHeat => anyHeat ??= DefDatabase<ThingDef>.AllDefsListForReading.Any(def =>
        def.GetCompProperties<CompProperties_PhobosMachine>() is { } machine && machine.systems.Any(system => system.Worker is MachineHeatWorker));
}

/// <summary>The systems a building of ours carries (Framework 0.628.0, MS4). Name them in XML; the comp runs them.</summary>
public class CompProperties_PhobosMachine : CompProperties
{
    public List<PhobosBuildingSystemDef> systems = new();

    /// <summary>
    /// The reading, in watts, that the building draws from its power net (Framework 0.631.0, MS6: a building sets its own draw). Set at each
    /// full look while it has power; nothing while it is stopped or shed. Empty: its power comp's own figure, as the game sets it.
    /// </summary>
    public string? drawQuantity;

    /// <summary>A reading from 0 to 1 that the work at it goes at, beside the stages' <see cref="Effect_WorkSpeed"/> (Framework 0.631.0): a
    /// computer slowed by heat. Empty: none.</summary>
    public string? speedQuantity;

    /// <summary>
    /// Where it stands when batteries on its net run low (Framework 0.631.0, MS8: "stored charge is never flattened by surprise"): 0 never
    /// switches itself off (kept for what keeps someone alive or safe); 1 goes first, <see cref="MachineShedding.Ranks"/> last. Read only for
    /// a building that sets its own draw.
    /// </summary>
    public int shedRank;

    /// <summary>
    /// Where it stands when its map is rigged for quiet (Framework 0.734.0; SF7 in docs/development/submarine-finding-and-depth.md): above
    /// nought, it switches itself off while the order holds, as the workshop, galley and laundry do aboard a boat hiding from listeners. Nought:
    /// it stays on. Read only for a building that sets its own draw, as <see cref="shedRank"/> is.
    /// </summary>
    public int quietRank;

    /// <summary>
    /// The power it gives at its best, in watts (Framework 0.722.0, MS14: a generator). Its stages' <see cref="Effect_PowerOutput"/> take it
    /// lower; its power comp is a <see cref="CompPowerPlantPhobosMachine"/>. Nought: it gives none.
    /// </summary>
    public float outputWatts;

    /// <summary>
    /// The share of its fuel tank's full-load rate (<c>fuelConsumptionRate</c>) a generator burns with nothing on its net used, rising
    /// straight to all of it at full load (<see cref="Phobos.Framework.Rules.FuelEnergyRule.BurnShare"/>). Authored for each generator.
    /// </summary>
    public float idleBurnShare = 0.3f;

    /// <summary>A generator whose stack shows how hard it works (Framework 0.810.0, FX8): nothing at idle, a haze cruising, dark puffs hard at
    /// work, and a black puff as it starts. Off by default: a generator with no engine to see (a fuel cell) shows nothing.</summary>
    public bool stack;

    /// <summary>
    /// Whether another comp of the building looks at it (Framework 0.831.0): a Chemistry works, whose readings are its one system, calls
    /// <see cref="CompPhobosMachine.LookFor"/> at the end of each of its own looks, so the machine keeps no tick of its own. Given at start-up to
    /// the machine comp each works gets (<c>PlantMachines</c>); not for XML.
    /// </summary>
    public bool lookedBySibling;

    /// <summary>
    /// The kind of machine its look is timed as, a short plain word such as "chipper", "computer" or "generator hall" (Framework 0.841.0, slice
    /// ms-s6), so the dev-mode timing gives one cost line for each kind. Empty: the building's own defName, so a machine nobody tagged still has a
    /// line of its own. Never shown to players.
    /// </summary>
    public string? costKind;

    public CompProperties_PhobosMachine() => compClass = typeof(CompPhobosMachine);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (systems.Count == 0) yield return "a machine comp with no systems";
        if (parentDef.tickerType is TickerType.Never or TickerType.Long && !lookedBySibling)
            yield return "a machine comp on a building whose tickerType is " + parentDef.tickerType + ": its systems would never run (it must be Rare or Normal)";
        if (shedRank < 0 || shedRank > MachineShedding.Ranks) yield return "shedRank runs from 0 (never shed) to " + MachineShedding.Ranks;
        if (quietRank < 0) yield return "quietRank runs from 0 (stays on when rigged for quiet) up";
        foreach (string? name in new[] { drawQuantity, speedQuantity })
        {
            if (name.NullOrEmpty()) continue;
            bool found = false;
            foreach (PhobosBuildingSystemDef system in systems) found |= system.QuantityIndex(name!) >= 0;
            if (!found) yield return "the machine names a reading none of its systems has: " + name;
        }
        if (!drawQuantity.NullOrEmpty())
        {
            System.Type? power = parentDef.GetCompProperties<CompProperties_Power>()?.compClass;
            if (power == null || !typeof(CompPowerTrader).IsAssignableFrom(power)) yield return "a machine that sets its own draw needs a power comp that draws (CompPowerTrader)";
        }
        if (outputWatts > 0f)
        {
            CompProperties_Power? power = parentDef.GetCompProperties<CompProperties_Power>();
            if (power == null || !typeof(CompPowerPlantPhobosMachine).IsAssignableFrom(power.compClass))
                yield return "a machine that gives power needs CompPowerPlantPhobosMachine as its power comp";
            else if (power.PowerConsumption > -outputWatts + 0.5f || power.PowerConsumption < -outputWatts - 0.5f)
                yield return "a generator's basePowerConsumption should be its outputWatts as a negative number (" + -outputWatts + "), so the game shows the same";
            // Its fuel is burned by its machine, by the load: the game's own steady burn would burn it twice.
            if (parentDef.GetCompProperties<CompProperties_Refuelable>() is { consumeFuelOnlyWhenUsed: false })
                yield return "a generator's fuel tank must have consumeFuelOnlyWhenUsed: its machine burns the fuel by the load";
            if (!drawQuantity.NullOrEmpty()) yield return "a machine either gives power or sets its own draw, not both";
            if (idleBurnShare < 0f || idleBurnShare > 1f) yield return "idleBurnShare runs from 0 to 1";
        }
    }
}

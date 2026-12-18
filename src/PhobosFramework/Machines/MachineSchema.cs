using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

// Framework 0.625.0 (docs/development/machine-systems.md, MS1 to MS3): what a machine's flows and stages read and do, shared by vehicles and
// buildings. The bases are new; the generic inputs, conditions and effects moved here from D'thorga Framework's vehicles, keeping their
// namespace and names, so every Def that names them reads as before. They read the machine through its host (IMachineHost), never a
// vehicle's comp. What only a vehicle has (its engine, drive, flight, refusals) stays in the vehicles' own Schema folder.
namespace Phobos.VehicleSystems;

/// <summary>A fixed number.</summary>
public class Input_Constant : MachineInput
{
    public float value;
    protected override float Raw(MachineContext context) => value;
}

/// <summary>One of the system's parameters, after the loadout's overrides.</summary>
public class Input_Parameter : MachineInput
{
    public string parameter = "";
    protected override float Raw(MachineContext context) => context.Parameter(parameter);
}

/// <summary>The temperature around the machine in degrees Celsius: its room on a map, the weather on the world map.</summary>
public class Input_Ambient : MachineInput
{
    protected override float Raw(MachineContext context) => context.Host.Ambient;
}

/// <summary>The efficiency of the parts bound to a role, averaged, 0 to 1; <c>missing</c> when the machine has none.</summary>
public class Input_PartEfficiency : MachineInput
{
    public string role = "";
    public float missing = 1f;
    // Framework 0.131.0: a role that drives something (the drive belt) reads with what it still passes when it slips.
    protected override float Raw(MachineContext context) => context.Host.RoleEfficiency(role, missing);
}

/// <summary>How worn a role's parts are: their average share of full health (1 sound), or <c>missing</c> when the machine has none.
/// Unlike <see cref="Input_PartEfficiency"/>, which follows the part's efficiency curve, this is the health itself.</summary>
public class Input_PartHealth : MachineInput
{
    public string role = "";
    public float missing = 1f;
    protected override float Raw(MachineContext context) => context.Host.PartHealthShare(role, missing);
}

/// <summary>Another quantity of this machine, from this system or any other; <c>fallback</c> when no system has it.</summary>
public class Input_Quantity : MachineInput
{
    public string quantity = "";
    public MachineInput? fallback;

    protected override float Raw(MachineContext context)
    {
        if (context.Host.TryGetQuantity(quantity, out float value)) return value;
        return fallback?.Evaluate(context) ?? 0f;
    }
}

/// <summary>1 when the condition holds, else 0.</summary>
public class Input_Condition : MachineInput
{
    public MachineCondition? condition;
    protected override float Raw(MachineContext context) => condition == null || condition.Holds(context) ? 1f : 0f;
}

/// <summary>1 when the player's setting of this name is on, else 0 (settings: fuelGelling).</summary>
public class Input_Setting : MachineInput, Phobos.Framework.Defs.IConfigChecked
{
    public string setting = "";
    protected override float Raw(MachineContext context) => context.Host.FlagOn(setting) ? 1f : 0f;
    public string? ConfigError() => MachineFlags.Unknown(setting, "Input_Setting");
}

/// <summary>Always holds: a condition for a slot that must hold at all times. With <c>invert</c>, never.</summary>
public class When_Always : MachineCondition
{
    protected override bool HoldsRaw(MachineContext context) => true;
}

/// <summary>Every listed condition holds.</summary>
public class When_All : MachineCondition
{
    public List<MachineCondition> conditions = new();

    protected override bool HoldsRaw(MachineContext context)
    {
        foreach (MachineCondition condition in conditions)
        {
            if (!condition.Holds(context)) return false;
        }
        return true;
    }
}

/// <summary>At least one listed condition holds.</summary>
public class When_Any : MachineCondition
{
    public List<MachineCondition> conditions = new();

    protected override bool HoldsRaw(MachineContext context)
    {
        foreach (MachineCondition condition in conditions)
        {
            if (condition.Holds(context)) return true;
        }
        return false;
    }
}

/// <summary>The air around the machine is below <c>celsius</c> (the game's temperature where the machine is; 0 when not set). A
/// fuel-gelling fault's cold, for example.</summary>
public class When_AmbientBelow : MachineCondition
{
    public float celsius;
    protected override bool HoldsRaw(MachineContext context) => context.Host.Ambient < celsius;
}

/// <summary>The air around the machine is above <c>celsius</c> (the game's temperature where the machine is; 0 when not set).</summary>
public class When_AmbientAbove : MachineCondition
{
    public float celsius;
    protected override bool HoldsRaw(MachineContext context) => context.Host.Ambient > celsius;
}

/// <summary>The machine's <c>quantity</c>, in any running system, is below <c>value</c> (a cold engine: <c>coolantTemperature</c> below
/// 40). False when no running system has that quantity, so a machine without it never matches.</summary>
public class When_QuantityBelow : MachineCondition
{
    public string quantity = "";
    public float value;
    protected override bool HoldsRaw(MachineContext context) => context.Host.TryGetQuantity(quantity, out float current) && current < value;
}

/// <summary>The machine's <c>quantity</c>, in any running system, is above <c>value</c>. False when no running system has that
/// quantity, so a machine without it never matches.</summary>
public class When_QuantityAbove : MachineCondition
{
    public string quantity = "";
    public float value;
    protected override bool HoldsRaw(MachineContext context) => context.Host.TryGetQuantity(quantity, out float current) && current > value;
}

/// <summary>
/// The stage being entered was entered on the way down (Framework 0.383.1; the owner's card of 28 Nov 2026, "Warn only on the way down"):
/// a warning that something is running low, given as it falls into the stage and not as it climbs back up into it from a worse one (a flat
/// battery warmed by day). Holds at every time but a stage's entry from below, so it changes nothing elsewhere.
/// </summary>
public class When_Falling : MachineCondition
{
    protected override bool HoldsRaw(MachineContext context)
    {
        if (!context.StageFalling && Seen.Wants("vehicles.warning-rising-quiet", context.Host.Thing))
        {
            Seen.Note("vehicles.warning-rising-quiet", context.Host.Thing, context.StageKey);
        }
        return context.StageFalling;
    }
}

/// <summary>Some running system on the machine has this quantity (an engine with coolant: <c>coolantTemperature</c>); <c>invert</c>
/// for one without.</summary>
public class When_HasQuantity : MachineCondition
{
    public string quantity = "";
    protected override bool HoldsRaw(MachineContext context) => context.Host.TryGetQuantity(quantity, out _);
}

/// <summary>Whether one of this system's parameters, after the loadout's overrides, is below a value (a boiler without a fusible
/// plug: fusiblePlugFitted 0).</summary>
public class When_ParameterBelow : MachineCondition
{
    public string parameter = "";
    public float value;
    protected override bool HoldsRaw(MachineContext context) => context.Parameter(parameter) < value;
}

/// <summary>The player's setting named <c>setting</c> is on (<c>fuelGelling</c>, <c>nightHeater</c>). The names XML may
/// use are listed in the vehicle systems guide; an unknown name is a config error at load and always reads off.</summary>
public class When_Setting : MachineCondition, Phobos.Framework.Defs.IConfigChecked
{
    public string setting = "";
    protected override bool HoldsRaw(MachineContext context) => context.Host.FlagOn(setting);
    public string? ConfigError() => MachineFlags.Unknown(setting, "When_Setting");
}

/// <summary>
/// Takes health from a part bound to the role without armour or the part's own reactions: <c>perHour</c> while the stage lasts,
/// and <c>amount</c> once when it starts or the event fires (a cold start's wear).
/// </summary>
public class Effect_DamagePart : MachineEffect
{
    public string role = "";
    public float perHour;
    /// <summary>A share of the part's whole health each hour, so a small engine and a big one last the same time.</summary>
    public float sharePerHour;
    public float amount;
    /// <summary>A one-off loss of this share of the part's whole health on entry (Framework 0.106.0: a pump run dry loses 5 %).</summary>
    public float share;
    public override bool Severe => true;

    public override void OnEnter(MachineContext context)
    {
        if (amount > 0f || share > 0f) context.Host.WearRole(role, amount, share);
    }

    public override void Apply(MachineContext context, float hours)
    {
        if (perHour > 0f || sharePerHour > 0f) context.Host.WearRole(role, perHour * hours, sharePerHour * hours);
    }
}

/// <summary>
/// Pushes heat into the room the machine stands in through the game's own temperature system, the way a heater does
/// (heat per second, scaled by the input).
/// </summary>
public class Effect_PushHeat : MachineEffect
{
    public float heatPerSecond;
    public MachineInput? scaleBy;
    public override bool Consequential => false;

    public override void Apply(MachineContext context, float hours)
    {
        Thing thing = context.Host.Thing;
        if (!thing.Spawned) return;
        float scale = scaleBy?.Evaluate(context) ?? 1f;
        if (scale <= 0f) return;
        float seconds = hours * ElapsedRule.TicksPerHour / 60f;
        GenTemperature.PushHeat(thing.Position, thing.Map, heatPerSecond * scale * seconds);
    }
}

/// <summary>
/// Puts a gas into the room the machine stands in, by its real weight (Framework 0.187.0; docs/development/vehicle-emergent-play.md, EM20:
/// an engine's carbon monoxide in a closed garage). Grams an hour, scaled by the input, become the framework's room gas through the gas's
/// molar mass and what its full concentration stands for (GasMassRule). Outdoors, in a doorway or under an open roof the framework loses
/// it at once, so only a closed room fills. Behind its setting, when one is named; only where the framework carries the gas itself.
/// D'thorga Medical is what turns breathing it into harm.
/// </summary>
public class Effect_PushGas : MachineEffect, Phobos.Framework.Defs.IConfigChecked
{
    public Phobos.Framework.Gases.PhobosGasDef? gas;
    public float gramsPerHour;
    public MachineInput? scaleBy;
    /// <summary>The settings flag that switches it on (the host's FlagOn); none means always.</summary>
    public string? setting;

    public string? ConfigError() => MachineFlags.Unknown(setting, "Effect_PushGas");

    // A consequence by the owner's choice (28 Nov 2026: poisoned colonists are one), so "figures only" stops the garage filling too.

    public override void Apply(MachineContext context, float hours)
    {
        if (gas == null || (setting != null && !context.Host.FlagOn(setting))) return;
        Thing thing = context.Host.Thing;
        if (!thing.Spawned || Phobos.Framework.Gases.PhobosGases.Source(gas) != Phobos.Framework.Rules.GasSource.Own) return;
        Room? room = thing.Position.GetRoom(thing.Map);
        if (room == null || room.UsesOutdoorTemperature) return;
        float scale = scaleBy?.Evaluate(context) ?? 1f;
        if (scale <= 0f) return;
        double cells = Phobos.Framework.Rules.GasMassRule.CellsFromGrams(gramsPerHour * scale * hours, gas.molarMassGramsPerMole, gas.ppmAtFullConcentration);
        if (cells <= 0) return;
        Phobos.Framework.Gases.MapComponent_PhobosRoomGases.For(thing.Map)?.AddGas(thing.Position, gas, (float)cells);
        Seen.Note("vehicles.exhaust-indoors", thing, gas.defName);
    }
}

/// <summary>
/// Changes a quantity of this machine (in any system) once, when the stage starts or the event fires: amount, times a parameter,
/// divided by a parameter, times an input. The starter's draw on the battery is one. Wear it spends follows the wear setting (MachineWear).
/// </summary>
public class Effect_AddQuantity : MachineEffect
{
    public string quantity = "";
    public float amount;
    public string? scaleByParameter;
    public string? divideByParameter;
    public MachineInput? scaleBy;
    public override bool Consequential => false;

    public override void OnEnter(MachineContext context)
    {
        float value = amount;
        if (scaleByParameter != null) value *= context.Parameter(scaleByParameter);
        if (divideByParameter != null)
        {
            float divisor = context.Parameter(divideByParameter);
            if (divisor == 0f) return;
            value /= divisor;
        }
        if (scaleBy != null) value *= scaleBy.Evaluate(context);
        context.Host.AddToQuantity(quantity, MachineWear.Scale(context, quantity, value));
    }
}

/// <summary>Sets a quantity of this machine once, when the stage starts.</summary>
public class Effect_SetQuantity : MachineEffect
{
    public string quantity = "";
    public float value;
    public override bool Consequential => false;
    public override void OnEnter(MachineContext context) => context.Host.SetQuantity(quantity, value);
}

/// <summary>Moves a quantity of this machine per hour while the stage lasts: a boil-over drains the coolant.</summary>
public class Effect_RateQuantity : MachineEffect
{
    public string quantity = "";
    public float perHour;
    public override bool Consequential => false;
    public override void Apply(MachineContext context, float hours) => context.Host.AddToQuantity(quantity, MachineWear.Scale(context, quantity, perHour * hours));
}

/// <summary>What a burst hose's oil leaves on the ground: the player's "Oil from a burst hose" (Framework 0.785.0, card wm-burst-oil-burns).</summary>
public enum SpiltOil
{
    /// <summary>The default: a puddle that burns, as spilt chemfuel does.</summary>
    Burns,

    /// <summary>A puddle that only needs cleaning.</summary>
    CleansOnly,

    /// <summary>No puddle: the oil is lost, and shows in the readings and the drips only.</summary>
    None,
}

/// <summary>
/// Lays puddles by the machine while its stage lasts (Framework 0.785.0; the owner's card wm-burst-oil-burns of 18 Dec 2026): <c>burst</c> when the
/// stage starts, then <c>perHour</c> while <c>whileQuantity</c> (if named) stays above <c>above</c>, so a hose stops spilling once its oil is gone.
/// Which puddle is the player's "Oil from a burst hose": <c>burningFilth</c>, <c>filth</c>, or none. A consequence, so the figures-only setting
/// stands it down. The first look after a load lays nothing, since the stage was not entered then and nothing may be spawned while a machine is set
/// up (src/AGENTS.md: never spawn a thing from PostSpawnSetup).
/// </summary>
public class Effect_Spill : MachineEffect
{
    public ThingDef? filth;
    public ThingDef? burningFilth;
    public int burst = 3;
    public float perHour = 3f;
    public string? whileQuantity;
    public float above = 0.02f;
    /// <summary>How far from the machine's middle a puddle may land, in cells.</summary>
    public float radius = 1.5f;

    /// <summary>The share of a puddle each machine has carried over from its last look, so the long-run rate is exact without a roll.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Thing, System.Runtime.CompilerServices.StrongBox<float>> carried = new();

    ThingDef? Puddle => FrameworkMod.Settings.spiltOil switch
    {
        SpiltOil.Burns => burningFilth ?? filth,
        SpiltOil.CleansOnly => filth,
        _ => null,
    };

    public override void OnEnter(MachineContext context)
    {
        if (context.Machine.staged) Lay(context, burst);
    }

    public override void Apply(MachineContext context, float hours)
    {
        if (perHour <= 0f || hours <= 0f || !context.Machine.staged || !Leaking(context)) return;
        System.Runtime.CompilerServices.StrongBox<float> box = carried.GetValue(context.Host.Thing, static _ => new System.Runtime.CompilerServices.StrongBox<float>());
        box.Value += perHour * hours;
        int whole = (int)box.Value;
        if (whole <= 0) return;
        box.Value -= whole;
        Lay(context, whole);
    }

    bool Leaking(MachineContext context) =>
        whileQuantity == null || (context.Host.TryGetQuantity(whileQuantity, out float left) && left > above);

    void Lay(MachineContext context, int count)
    {
        ThingDef? puddle = Puddle;
        Thing thing = context.Host.Thing;
        if (puddle == null || count <= 0 || !thing.Spawned || !Leaking(context)) return;
        Map map = thing.Map;
        List<IntVec3> cells = GenRadial.RadialCellsAround(thing.Position, radius, useCenter: true).Where(cell => cell.InBounds(map)).ToList();
        if (cells.Count == 0) return;
        for (int i = 0; i < count; i++) FilthMaker.TryMakeFilth(cells.RandomElement(), map, puddle);
    }
}

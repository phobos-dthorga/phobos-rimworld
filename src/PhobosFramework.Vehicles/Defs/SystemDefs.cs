using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Named figures in XML as plain elements, &lt;batteryAmpHours&gt;45&lt;/batteryAmpHours&gt;, the way the game reads stat lists. A system
/// declares its parameters with their defaults; a loadout overrides some of them for its vehicles.
/// </summary>
public class ParameterSet
{
    public readonly Dictionary<string, float> values = new();

    public void LoadDataFromXmlCustom(XmlNode xmlRoot)
    {
        foreach (XmlNode child in xmlRoot.ChildNodes)
        {
            if (child is not XmlElement element) continue;
            values[element.Name] = ParseHelper.FromString<float>(element.InnerText);
        }
    }

    public IEnumerable<KeyValuePair<string, double>> AsDoubles()
    {
        foreach (KeyValuePair<string, float> pair in values) yield return new KeyValuePair<string, double>(pair.Key, pair.Value);
    }
}

/// <summary>Where a quantity starts on a vehicle that has never run the system.</summary>
public enum QuantityStart
{
    Ambient,
    Full,
    Empty,
    Value,
}

/// <summary>How a quantity is shown. The unit changes only the words around the number, never the number.</summary>
public enum QuantityUnit
{
    Plain,
    Celsius,
    Fraction,
    Hours,
    /// <summary>Degrees above (or below) something, such as a limit: shown as a temperature difference (Framework 0.92.1).</summary>
    CelsiusOffset,
    /// <summary>A switch that is 0 or 1: shown as off or on.</summary>
    OnOff,
}

/// <summary>A range of a quantity with a name and what happens while the quantity is in it.</summary>
public class StageSpec
{
    public float from = float.NaN;
    public float to = float.NaN;
    [MustTranslate] public string label = "";
    /// <summary>What the stage is called while the engine is off, where its usual word would mislead (Framework 0.114.0; owner, 16 Nov
    /// 2026: a parked helicopter read "hydraulic pressure 0%, control boost 100% (boosted)"). The inspect line then gives this word alone,
    /// without the figure. Empty: the usual label.</summary>
    [MustTranslate] public string? labelEngineOff;
    /// <summary>Whether Plain mode names this stage on the inspect line (a normal stage stays quiet there).</summary>
    public bool notable;
    /// <summary>
    /// Whether entering this stage is kept in the vehicle's event log and noted as seen in play, with no inspect line, lamp, chime or report
    /// tone (Framework 0.290.0; the owner's choice by card, 25 Nov 2026, "logged only, no lamps", so a test row can be evidenced from saves
    /// without the stage looking like a warning). The log is what the graphs mark, so it still marks them. A notable stage is always
    /// logged as well.
    /// </summary>
    public bool logged;

    /// <summary>Whether entering this stage is kept in the event log and noted as seen in play: notable or logged.</summary>
    public bool Recorded => notable || logged;
    public List<VehicleSystemEffect> effects = new();

    /// <summary>Whether the stage stops the vehicle or harms it (a refusal, damage, an explosion, a forced stop): a red lamp on the dashboard, and
    /// the warning chime when a lamp lights. One rule for both, read by the presentation and the sounds alike.</summary>
    public bool Severe
    {
        get
        {
            foreach (VehicleSystemEffect effect in effects)
            {
                if (effect is Effect_RefuseDraft or Effect_RefuseMove or Effect_DamagePart or Effect_Explosion or Effect_ForceUndraft) return true;
            }
            return false;
        }
    }
}

/// <summary>One state variable of a system: a temperature, a charge, a level, a count of hours.</summary>
public class QuantitySpec
{
    public string name = "";
    /// <summary>The dashboard picture for this quantity's warnings: one white shape the dashboard tints. Without a picture the warning shows in words.</summary>
    public string? telltale;
    [MustTranslate] public string label = "";
    /// <summary>What the Systems tab and a report call the reading, where its label only reads well in front of a stage ("turbine
    /// temperature: over its continuous limit"); the label when empty (Framework 0.92.1).</summary>
    [MustTranslate] public string? detailLabel;
    /// <summary>What the reading is and what moves it, in a sentence or two: its tooltip on the Systems tab and the Dashboard (Framework
    /// 0.96.0; owner, 11 Nov 2026: context, not the figure again). In the game world: no mod, setting or signal is named.</summary>
    [MustTranslate] public string? description;
    public QuantityUnit unit = QuantityUnit.Plain;
    public float min;
    public float max = 1f;
    public QuantityStart startsAt = QuantityStart.Full;
    public float startValue;
    /// <summary>When set, the quantity is not integrated: each interval it is the product of these inputs.</summary>
    public List<VehicleSystemInput>? derivedFrom;
    /// <summary>Hidden quantities work as usual but never appear on the inspect line.</summary>
    public bool hidden;
    /// <summary>A hidden quantity whose day is kept and saved all the same (Framework 0.346.0; the owner's yes of 27 Nov 2026), so a
    /// save check can read what a test row depends on: engine load, a body fire, the engine's condition. Engineer mode graphs it.
    /// Shown quantities always keep theirs.</summary>
    public bool keepHistory;
    /// <summary>A reading that means nothing on an aircraft (fording a river): its tabs and the diagnosis leave it out there (Framework
    /// 0.136.1; the owner's screenshot of 18 Nov 2026 showed "Fording: off" on a Harrier). It still works as usual.</summary>
    public bool groundOnly;
    /// <summary>Shown as a gauge on the vehicle's Dashboard tab.</summary>
    public bool showOnDashboard;
    /// <summary>A slow reading that only rises between services (tread, brakes, hours since service): kept hourly for fifteen days and
    /// projected to its next stage worth a look on the Health tab (Framework 0.86.0).</summary>
    public bool wearTrend;
    /// <summary>For a quantity that counts what is used up (tread wear): the label for what is left ("tread"). The tabs' gauges then
    /// show what is left, full when new, as the battery and oil gauges do; the inspect line keeps the quantity's own label.</summary>
    [MustTranslate] public string? remainingLabel;
    public List<StageSpec> stages = new();
    /// <summary>Each part of a role keeps its own figure of this quantity (Framework 0.248.0; per-engine realism round two, the owner's card of
    /// 23 Nov 2026). Null: the vehicle keeps one figure, as every quantity did before.</summary>
    public PerPartSpec? perPart;

    public bool Derived => derivedFrom != null;
}

/// <summary>
/// A quantity kept per part (Framework 0.248.0, PartFigures): the system still works out one figure; what it gains each update is shared
/// among the parts, and the figure then reads the most worn part, so its stages, warnings and dashboard follow the part that needs it. A
/// restore sees to the most worn part first (or its whole axle), and a breakdown marked <c>mostWornOf</c> hits that part. Kept only where the
/// vehicle has two or more such parts. Saved with the vehicle.
/// </summary>
public class PerPartSpec
{
    /// <summary>Each engine of the powertrain, wearing by the work each does (Engine1, Engine2 and so on).</summary>
    public bool engines;
    /// <summary>Otherwise every part bound to this role.</summary>
    public string? role;
    /// <summary>For parts that sit at the wheels: how much the front axle's parts wear against the others' 1 (AUTHORED per system).</summary>
    public float frontAxleWeight = 1f;
    /// <summary>A restore does the most worn part's whole axle, as brake pads are changed an axle at a time.</summary>
    public bool restoreByAxle;
}

/// <summary>A rate rule that moves one quantity: in, out, or toward a target.</summary>
public class FlowSpec
{
    public string name = "";
    public string quantity = "";
    public FlowKind kind = FlowKind.Into;
    /// <summary>For a Toward flow, what the quantity moves toward (the air, another quantity).</summary>
    public VehicleSystemInput? target;
    /// <summary>Multiplied together, then by the factor.</summary>
    public List<VehicleSystemInput> inputs = new();
    public float factor = 1f;
    public string? factorParameter;
    public string? divideByParameter;
    public float openAbove = float.NaN;
    public string? openAboveParameter;
    public float openBelow = float.NaN;
    public string? openBelowParameter;
    public float band;
    /// <summary>The flow runs only while this holds.</summary>
    public VehicleSystemCondition? when;
}

/// <summary>Effects that run once when one of Vehicle Framework's events happens to the vehicle (ignition, stopping, refuelling).</summary>
public class EventRule
{
    public VehicleEventDef? eventDef;
    public List<VehicleSystemEffect> effects = new();
}

/// <summary>
/// What a hit on a part playing a role does: a quantity changes (a holed radiator loses coolant at once), or the part gets a condition
/// (it goes on leaking). The filters limit the rule to kinds of damage; with none, any hit counts. A hit whose kind is unknown (one
/// the systems only noticed in the part's health) counts only for a rule without filters.
/// </summary>
public class PartHitRule
{
    public string role = "";
    public string quantity = "";
    /// <summary>The change per hit point the part loses (negative to drain); for a condition, the severity per hit point.</summary>
    public float perHealthLost;
    /// <summary>The change per share of the part's whole health lost (1 is all of it), so a small part and a big one agree. Adds to <see cref="perHealthLost"/>.</summary>
    public float perShareLost;
    public PhobosVehicleConditionDef? condition;
    /// <summary>Only damage of these armour categories (Sharp, Blunt, Heat).</summary>
    public List<DamageArmorCategoryDef>? armorCategories;
    /// <summary>Only these kinds of damage (EMP).</summary>
    public List<DamageDef>? damageDefs;
    /// <summary>Never these kinds of damage: Scratch, which Vehicle Framework's hand brakes use on wheels, and animals' bites.</summary>
    public List<DamageDef>? exceptDamageDefs;
    /// <summary>Not on a part whose author already gave it a reaction of this kind (Framework 0.123.0, cross-links G11: a fuel tank whose
    /// author made it leak with Vehicle Framework's Reactor_FuelLeak gets no holed tank of ours as well). Named in XML by the class's full name.</summary>
    public System.Type? unlessReactor;

    bool Filtered => armorCategories != null || damageDefs != null;

    /// <summary>Whether the rule may act on this part: false where the part's own author has already given it the reaction named in
    /// <see cref="unlessReactor"/>.</summary>
    public bool AppliesTo(VehicleComponent part)
    {
        if (unlessReactor == null) return true;
        List<Reactor>? reactors = part.props?.reactors;
        return reactors == null || !reactors.Any(reactor => reactor != null && unlessReactor.IsInstanceOfType(reactor));
    }

    /// <summary>What losing this much of the part's health moves the quantity or adds to the condition.</summary>
    public float Amount(float healthLost, float maxHealth) => (float)Phobos.Framework.Vehicles.Rules.PartHitMath.Amount(perHealthLost, perShareLost, healthLost, maxHealth);

    public bool Matches(DamageDef? damage)
    {
        if (damage == null) return !Filtered && exceptDamageDefs == null;
        if (exceptDamageDefs != null && exceptDamageDefs.Contains(damage)) return false;
        if (!Filtered) return true;
        return (damageDefs != null && damageDefs.Contains(damage))
               || (armorCategories != null && damage.armorCategory != null && armorCategories.Contains(damage.armorCategory));
    }
}

/// <summary>A quantity set back when the vehicle is serviced.</summary>
public class QuantityRestore
{
    public string quantity = "";
    public float value;
    /// <summary>Sets the quantity to <see cref="value"/> only where it stands above it (Framework 0.374.0): a partial fix, such as rinsing a fuel
    /// filter back to half, never makes a cleaner one dirtier.</summary>
    public bool onlyLowers;
}

/// <summary>
/// A further reason a service falls due: a quantity of any system on the vehicle past a threshold (the engine service when the oil is
/// low), optionally only while a player's setting is on. A quantity the vehicle does not have never makes it due.
/// </summary>
public class ServiceDueRule : Phobos.Framework.Defs.IConfigChecked
{
    public string quantity = "";
    public float above = float.NaN;
    public float below = float.NaN;
    /// <summary>A player's setting (VehicleSystemsSettings.FlagOn) that must be on for this rule to count; none means always.</summary>
    public string? setting;
    public string? ConfigError() => VehicleSystemsSettings.UnknownFlag(setting, "a service's alsoDue rule");
}

/// <summary>
/// What a mechanic does to service the system: the supplies loaded into the vehicle's cargo first, then work at the vehicle with
/// the Construction skill, then the restores. Due when the named quantity passes its threshold, when one of <c>alsoDue</c> holds, or
/// whenever the player asks.
/// </summary>
public class ServiceSpec : Phobos.Framework.Defs.IConfigChecked
{
    [MustTranslate] public string label = "";
    public string dueQuantity = "";
    public float dueAbove = float.NaN;
    public float dueBelow = float.NaN;
    public List<ServiceDueRule> alsoDue = new();
    /// <summary>Serious work that waits for the vehicle to be parked within reach of a working tuning rig (cross-links round two S3,
    /// Framework 0.124.0; owner, 17 Nov 2026): machining a cylinder head, a turbine's hot-section overhaul. The player's "tunes and changes
    /// of grade need a dyno bay" setting covers it too (VehicleFittings.AtRig). Supplies are still loaded wherever the vehicle is.</summary>
    public bool needsRig;
    public List<QuantityRestore> restores = new();
    public List<ThingDefCountClass> supplies = new();
    /// <summary>What the service took before its kit existed (S4, Framework 0.74.0): taken instead of <c>supplies</c> while the colony
    /// still accepts raw materials (<see cref="GameComponent_PhobosServiceKits"/>, on for saves from before kits). Empty for a service
    /// that has no kit.</summary>
    public List<ThingDefCountClass> rawSupplies = new();
    /// <summary>Supplies used as well only when nothing provides water (without Dubs Bad Hygiene): chemfuel in place of a coolant's
    /// water (owner, 8 Nov 2026). With a water source, the service draws its water and needs none of these.</summary>
    public List<ThingDefCountClass> suppliesWithoutWaterSource = new();
    List<ThingDefCountClass>? suppliesWithFallback;
    List<ThingDefCountClass>? rawWithFallback;

    /// <summary>What the service takes from the cargo as things stand now.</summary>
    public List<ThingDefCountClass> SuppliesNow
    {
        get
        {
            bool raw = rawSupplies.Count > 0 && GameComponent_PhobosServiceKits.RawAccepted;
            List<ThingDefCountClass> basis = raw ? rawSupplies : supplies;
            if (VehicleWater.HasSource || suppliesWithoutWaterSource.Count == 0) return basis;
            return raw
                ? rawWithFallback ??= rawSupplies.Concat(suppliesWithoutWaterSource).ToList()
                : suppliesWithFallback ??= supplies.Concat(suppliesWithoutWaterSource).ToList();
        }
    }

    /// <summary>Conditions the service clears on every part of the vehicle; the service is due while the vehicle has one of them.</summary>
    public List<PhobosVehicleConditionDef> clearsConditions = new();
    /// <summary>Litres of water the service draws when it is done: from Dubs Bad Hygiene's plumbing beside the vehicle when that mod is
    /// active, otherwise free, as the base game treats water (owner, 8 Nov 2026).</summary>
    public float waterLitres;
    /// <summary>A parameter of the system holding the litres instead (so each loadout sets its own: a locomotive's tender).</summary>
    public string? waterLitresParameter;
    /// <summary>Draw only the share the due quantity is short of its restored value (a half-empty tender takes half its litres).</summary>
    public bool waterForShortfall;
    /// <summary>The litres are for each engine, times the vehicle's engines (Framework 0.300.0: a compressor wash rinses every engine).</summary>
    public bool waterPerEngine;
    /// <summary>A parameter holding a scaled-down figure used instead, unless the player chose realistic water (the setting named by
    /// <see cref="realisticWaterSetting"/>): a steam tender's real 68,000 L would empty most colonies' towers.</summary>
    public string? scaledWaterLitresParameter;
    public string realisticWaterSetting = "realisticFeedWater";
    public string? ConfigError() => scaledWaterLitresParameter == null ? null : VehicleSystemsSettings.UnknownFlag(realisticWaterSetting, "a service's realisticWaterSetting");
    /// <summary>Work in ticks for a mechanic of construction speed 1.</summary>
    public float work = 1200f;
}

/// <summary>
/// How a colonist jump-starts a vehicle from another: when the quantity is below <c>raiseTo</c>, a donor vehicle of the player's
/// within <c>reach</c> cells whose same quantity is at least <c>donorMinimum</c> (or whose engine runs) gives it enough to reach
/// <c>raiseTo</c>. The charge moved is worked out in the unit of <c>capacityParameter</c> (ampere-hours), so a big battery takes
/// more from a small one. A donor with its engine running gives without losing charge: its alternator covers it.
/// </summary>
public class JumpStartSpec
{
    public string quantity = "";
    public string capacityParameter = "";
    public float raiseTo = 0.3f;
    public float donorMinimum = 0.5f;
    public float reach = 8f;
    /// <summary>Work in ticks: fetching the leads, connecting, cranking.</summary>
    public int work = 300;
}

/// <summary>
/// One kind of vehicle system (electrical, cooling, lubrication, wear, running gear, brakes and more): quantities moved by flows,
/// stages with effects, events, part hits and a service. Everything is data, so another mod adds a system or changes one in XML;
/// inputs, conditions and effects are classes another mod can add to (docs/vehicle-systems-modding.md).
/// </summary>
public class PhobosVehicleSystemDef : Def
{
    public System.Type workerClass = typeof(VehicleSystemWorker);
    public ParameterSet parameters = new();
    public List<QuantitySpec> quantities = new();
    public List<FlowSpec> flows = new();
    public List<EventRule> onEvents = new();
    public List<PartHitRule> onPartHit = new();
    /// <summary>The system stands down on a vehicle with an open cab (the Cabin system).</summary>
    public bool needsClosedCab;
    /// <summary>The system stands down unless a fitting on the vehicle grants this ability (Framework 0.129.0: the house battery runs only
    /// once one is fitted). Null: it always runs.</summary>
    public string? needsGrant;
    /// <summary>The system stands down unless this vehicle stat is above zero (Framework 0.318.0: an upgrade node fits it, as the
    /// reverse-osmosis kit's water treatment). Null: it always runs.</summary>
    public VehicleStatDef? needsStat;
    public ServiceSpec? service;
    /// <summary>Systems that always come with this one (Framework 0.300.0: the gas turbine brings its compressor wash), added once to every
    /// vehicle whose loadout names this system, after the loadout's own list.</summary>
    public List<PhobosVehicleSystemDef> comesWith = new();
    public JumpStartSpec? jumpStart;
    /// <summary>The part roles the system reads; the schema check warns when a loadout binds none of them.</summary>
    public List<string> roles = new();
    /// <summary>Roles of <see cref="roles"/> that a vehicle may rightly have none of (Framework 0.368.0, the vehicle standard's VS11: a turbine
    /// has no radiator or drive belt), read as sound where unbound. Nothing in play reads this list; it tells the schema check not to warn.</summary>
    public List<string> optionalRoles = new();
    /// <summary>The system's parameters come from the loadout's avionics fit (Framework 0.110.0; the avionics system).</summary>
    public bool takesAvionicsFit;
    /// <summary>Left off a design that dives (one with CompProperties_PhobosSubmersible), Framework 0.359.0: submarine work is on the
    /// owner's back burner (20 Nov 2026), so what is added for boats in general is not added to them.</summary>
    public bool notOnSubmersibles;
    /// <summary>A part this system gives each engine of a design that carries it (Framework 0.360.0; docs/development/vehicle-standard.md,
    /// batch 3: each aircraft engine its own fuel and oil pump, the owner's card of 27 Nov 2026). Bound to the role numbered as each engine
    /// is (Engine2's to FuelPump2), or to the plain role on a design with one engine; appended after every other part we add.</summary>
    public PartPerEngine? partPerEngine;

    [Unsaved] VehicleSystemWorker? worker;

    public VehicleSystemWorker Worker => worker ??= DefWorkers.Make<VehicleSystemWorker>(workerClass, typeof(VehicleSystemWorker));

    public int QuantityIndex(string name)
    {
        for (int i = 0; i < quantities.Count; i++)
        {
            if (quantities[i].name == name) return i;
        }
        return -1;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<VehicleSystemWorker>(workerClass) is { } workerProblem) yield return workerProblem;
        var names = new HashSet<string>();
        foreach (QuantitySpec quantity in quantities)
        {
            if (quantity.name.NullOrEmpty()) yield return "a quantity has no name";
            else if (!names.Add(quantity.name)) yield return "two quantities are called " + quantity.name;
            if (quantity.max < quantity.min) yield return quantity.name + ": max is below min";
            var from = new List<double>();
            var to = new List<double>();
            foreach (StageSpec stage in quantity.stages)
            {
                from.Add(stage.from);
                to.Add(stage.to);
            }
            if (!StageRule.Ordered(from, to)) yield return quantity.name + ": stages overlap or are out of order";
            if (quantity.perPart is { } perPart)
            {
                if (perPart.engines == !perPart.role.NullOrEmpty()) yield return quantity.name + ": perPart needs either engines or a role, not both";
                if (quantity.Derived) yield return quantity.name + ": a derived quantity cannot be kept per part";
            }
        }
        foreach (FlowSpec flow in flows)
        {
            if (QuantityIndex(flow.quantity) < 0) yield return "flow " + flow.name + " names no quantity of this system (" + flow.quantity + ")";
            else if (quantities[QuantityIndex(flow.quantity)].Derived) yield return "flow " + flow.name + " moves a derived quantity";
            if (flow.kind == FlowKind.Toward && flow.target == null) yield return "flow " + flow.name + " moves toward nothing";
            foreach (string? parameter in new[] { flow.factorParameter, flow.divideByParameter, flow.openAboveParameter, flow.openBelowParameter })
            {
                if (parameter != null && !parameters.values.ContainsKey(parameter)) yield return "flow " + flow.name + " names an undeclared parameter " + parameter;
            }
        }
        foreach (EventRule rule in onEvents)
        {
            if (rule.eventDef == null) yield return "an event rule names no event";
        }
        foreach (PartHitRule rule in onPartHit)
        {
            if (string.IsNullOrEmpty(rule.role)) yield return "a part-hit rule names no role";
            if (string.IsNullOrEmpty(rule.quantity) && rule.condition == null) yield return "the part-hit rule on " + rule.role + " moves no quantity and gives no condition";
            if (rule.condition != null && rule.perHealthLost <= 0f && rule.perShareLost <= 0f) yield return "the part-hit rule giving " + rule.condition.defName + " adds no severity";
        }
        if (service != null)
        {
            if (QuantityIndex(service.dueQuantity) < 0) yield return "the service is due on an unknown quantity " + service.dueQuantity;
            if (float.IsNaN(service.dueAbove) && float.IsNaN(service.dueBelow)) yield return "the service never falls due";
            foreach (ServiceDueRule rule in service.alsoDue)
            {
                if (rule.quantity.NullOrEmpty()) yield return "a service due rule names no quantity";
                if (float.IsNaN(rule.above) && float.IsNaN(rule.below)) yield return "the service due rule on " + rule.quantity + " never trips";
            }
        }
        if (jumpStart != null)
        {
            if (QuantityIndex(jumpStart.quantity) < 0) yield return "the jump-start names an unknown quantity " + jumpStart.quantity;
            if (!parameters.values.ContainsKey(jumpStart.capacityParameter)) yield return "the jump-start names an undeclared parameter " + jumpStart.capacityParameter;
        }
    }
}

/// <summary>How a loadout binds a role to a vehicle's parts: the first finder that matches wins (or every match, for "all").</summary>
public class PartFinder
{
    public string? key;
    /// <summary>A hint by name, for parts that carry no effect to find them by (Vanilla Vehicles Expanded's alternator).</summary>
    public string? keyContains;
    /// <summary>Hints by name, any of which will do: a role made of several kinds of part (a helicopter's transmissions and rotor
    /// masts, bound together with "all").</summary>
    public List<string>? keyContainsAny;
    public List<VehicleStatDef>? categories;
    public VehicleComponent.VehiclePartDepth depth = VehicleComponent.VehiclePartDepth.Undefined;
    public Match priority = Match.Any;
    public string? tag;

    public bool Matches(VehicleComponentProperties part)
    {
        if (key != null && part.key != key) return false;
        if (keyContains != null && (part.key == null || part.key.IndexOf(keyContains, System.StringComparison.OrdinalIgnoreCase) < 0)) return false;
        if (keyContainsAny != null && (part.key == null || !keyContainsAny.Any(hint => part.key.IndexOf(hint, System.StringComparison.OrdinalIgnoreCase) >= 0))) return false;
        if (depth != VehicleComponent.VehiclePartDepth.Undefined && part.depth != depth) return false;
        if (priority != Match.Any && part.priorityStatEfficiency != (priority == Match.Yes)) return false;
        if (tag != null && (part.tags == null || !part.tags.Contains(tag))) return false;
        if (categories != null)
        {
            foreach (VehicleStatDef category in categories)
            {
                if (part.categories == null || !part.categories.Contains(category)) return false;
            }
        }
        return true;
    }
}

/// <summary>A part made once for each engine (Framework 0.360.0): the role it is bound to, numbered as each engine is, and the part.
/// A design with one engine takes the add as it is; with numbered engines each part's key and role take its engine's number, and its
/// label is the add's eachLabel with {PART} as that engine's label.</summary>
public class PartPerEngine
{
    public string role = "";
    public PartToAdd? add;
}

/// <summary>A part the loadout appends when nothing on the vehicle plays the role.</summary>
public class PartToAdd
{
    public string key = "";
    [MustTranslate] public string label = "";
    public int health = 20;
    public VehicleComponent.VehiclePartDepth depth = VehicleComponent.VehiclePartDepth.Internal;
    public float hitWeight = 0.3f;
    /// <summary>The hit weight under Combat Extended, which sorts the other way (a smaller weight is hit more); NaN inverts hitWeight.
    /// Leave it out unless the part is to be hit less under Combat Extended: one under the inverse makes a rarely hit part a favourite (Framework 0.444.0).</summary>
    public float hitWeightCE = float.NaN;
    public float efficiencyWeight = 1f;
    public List<IntVec2>? cells;
    /// <summary>Take the cells (and the armour, unless given) of the part bound to this role, so Combat Extended can reach it.</summary>
    public string? cellsOf;
    public List<VehicleStatDef>? categories;
    public List<StatModifier>? armor;
    public List<string>? tags;
    /// <summary>
    /// Whether the part counts toward the vehicle's destruction (Vehicle Framework destroys a vehicle when its parts' health together
    /// falls under 1 %; Framework 0.114.5, owner, 16 Nov 2026). True for a part that does a job on the vehicle. False for an empty
    /// mounting point for a fitting (a bracket, a cradle, tie-downs): it can still be hit and broken, but it neither keeps a wreck
    /// alive nor brings a vehicle closer to destruction (docs/development/vehicle-health-design.md).
    /// </summary>
    public bool countsTowardDestruction = true;
    /// <summary>
    /// One part for each part bound to this role, rather than one in all (Framework 0.250.0; per-engine realism round two, the owner's card of
    /// 23 Nov 2026: brakes one per wheel). The first keeps <see cref="key"/> and takes the first such part's cells; the others are
    /// "key_their key", each at its own part, appended after every other part we add so the saved order of earlier parts stays. A part added
    /// to a vehicle saved before takes the first's health (PartsOnLoad). With fewer than two such parts, one part as before.
    /// </summary>
    public string? eachOf;
    /// <summary>The label of each part made by <see cref="eachOf"/>, with {PART} for the part it sits at ("{PART} brake"). Empty: the label.</summary>
    [MustTranslate] public string? eachLabel;
    /// <summary>
    /// Appended after every other part we add, rather than in the loadout's order (Framework 0.258.0): for a part added to a design that saves
    /// already hold, since Vehicle Framework matches saved parts to the design by position. Late parts go in the order of the loadout's
    /// list, so a later one is added at the end of that list.
    /// </summary>
    public bool late;
    /// <summary>
    /// Appended at the very end (Framework 0.366.0, the vehicle standard's batch 4): after the late parts, the turbocharger and each engine's
    /// pumps, which code appends after the late list, so a late part added today would still move those in a saved vehicle. <b>A part added
    /// to a design that saves already hold takes this</b>, never <see cref="late"/>. Last parts go in the order of the loadout's list.
    /// </summary>
    public bool last;
    /// <summary>
    /// Among the parts added <see cref="last"/>, those with a higher number go after all with a lower one, whatever list they come from (Framework 0.418.0).
    /// A part added to a loadout others build on needs it: a child's own last parts stand after its parent's in the list, so one more in the parent's would
    /// move them in a saved vehicle (the trawler's bays and galley). <b>Give each later release's parts the next number.</b>
    /// </summary>
    public int lastOrder;
}

/// <summary>One entry of a loadout's cellsOfRemap: parts placed by the cells of <c>from</c> take the cells of <c>to</c> instead.</summary>
public class CellsOfRemap
{
    public string from = "";
    public string to = "";
}

public class PartRoleSpec
{
    public string role = "";
    /// <summary>Bind every matching part rather than the first: wheels, tracks.</summary>
    public bool all;
    public List<PartFinder> find = new();
    public PartToAdd? add;
    /// <summary>Left off a design that dives (one with CompProperties_PhobosSubmersible), Framework 0.359.0: submarine work is on the
    /// owner's back burner (20 Nov 2026), so what is added for boats in general is not added to them.</summary>
    public bool notOnSubmersibles;
    /// <summary>Added only to a design on which this other role is bound (Framework 0.366.0: a searchlight mount only where there is a rotor
    /// drive). Read for a part added <see cref="PartToAdd.last"/>, when every other role is bound; elsewhere it is reported as a problem.</summary>
    public string? onlyWithRole;
    /// <summary>
    /// Not on a military vehicle (Framework 0.368.0, the vehicle standard's batch 5, VS11; the owner's cards of 28 Nov 2026): armed by design,
    /// or rated military, as the factory radios judge it (<see cref="VehicleClasses.CountsAsMilitary"/>).
    /// The part is still made, in its place, and then taken out of the design with its place recorded (<see cref="RemovedPart"/>), so a vehicle
    /// saved with it has the saved entry dropped at its first load and every other part keeps its own wear. Only an added part is taken out;
    /// a design's own part never is.
    /// </summary>
    public bool notOnMilitary;
}

/// <summary>
/// A part taken out of a design that saves may still hold (Framework 0.368.0): where it stood in the design's parts before it was taken out,
/// and the part layout that took it out, so a vehicle saved with an older layout drops its saved entry there (PartsOnLoad).
/// </summary>
public class RemovedPart
{
    public int index;
    public string key = "";
    public int layout;
}

/// <summary>
/// The part layouts a vehicle can be saved with (Framework 0.368.0). Vehicle Framework saves a vehicle's parts as healths by position, so a
/// part taken out of the middle of a design would shift every later part's wear in a save; each vehicle remembers the layout it was saved with,
/// and a load from an older one drops the entries of the parts taken out since. Raise <see cref="Current"/> whenever a release takes a part out.
/// </summary>
public static class PartLayouts
{
    /// <summary>0: every save before Framework 0.368.0. 1: the vehicle standard's batch 5 took the civilian bays off military vehicles.</summary>
    public const int Current = 1;
}

/// <summary>An electrical consumer: amperes drawn while its condition holds (and, for a switch, while it is switched on).</summary>
public class ElectricalLoadSpec
{
    public string name = "";
    [MustTranslate] public string label = "";
    [MustTranslate] public string description = "";
    public float amps;
    public VehicleSystemCondition? when;
    public bool toggle;
    public bool defaultOn = true;
    public string? iconPath;
    /// <summary>Whether this vehicle has the load fitted at all (climate control only on vehicles built with it): while it does not
    /// hold, the load never runs and its switch is not shown. Null: always fitted.</summary>
    public VehicleSystemCondition? available;
    /// <summary>The load lights the ground ahead of the vehicle while it runs (headlights, Framework 0.104.0). Null: it casts no light.</summary>
    public BeamSpec? beam;
    /// <summary>The lamps seen on the vehicle while the load runs (Framework 0.326.0: headlamps and tail lamps, navigation lights, a beacon),
    /// drawn under the Vehicle effects setting. Null: none seen.</summary>
    public List<LampSpec>? lamps;
    /// <summary>
    /// When the charging fails, the order loads are switched off to save the battery (cross-links G16 and avionics A6, Framework 0.106.0):
    /// 1 goes first (air conditioning), higher ranks later (the lights last). 0, the default, is essential and never shed (instruments,
    /// avionics, ignition). The player's switch is left as it was, so a shed load comes back by itself when the charging recovers.
    /// </summary>
    public int shedOrder;
    /// <summary>The load's amps come from the loadout's avionics fit (Framework 0.110.0): what its essential capabilities draw, or what the
    /// rest draw. None: the amps written here.</summary>
    public AvionicsAmps ampsFromAvionics = AvionicsAmps.None;
    /// <summary>The load that does this one's job while it runs (Framework 0.119.1: climate control works the cab heater and the air
    /// conditioner itself), by name. While that load runs and this one stands by, the Systems tab says who has the job, so a switched-on
    /// heater that reads "standing by" is not taken for broken (the owner's report, 17 Nov 2026). Presentation only: the load's own
    /// <c>when</c> still decides whether it draws.</summary>
    public string? yieldsTo;
    /// <summary>A camp load (Framework 0.129.0, vehicle accessories: the fridge, the power outlet): with a house battery fitted it draws on that
    /// battery and never the starting battery, and its low-voltage cut-off stops it instead of the shedding order.</summary>
    public bool campLoad;
    /// <summary>The reading the starter depends on (the electrical system's <c>startingPower</c>) that this load keeps clear of while it
    /// draws on the starting battery (Framework 0.276.3; the owner's card of 24 Nov 2026, "House battery, plus a floor"): it goes out as that
    /// reading enters the band just above the one that refuses a start, so the engine still starts, and comes back once charging lifts it
    /// past again (<c>StartReserveRule</c>). Nothing of this on a house battery. Null: the load runs the battery down as the player leaves it.</summary>
    public string? startReserve;
    /// <summary>The load keeps someone aboard alive or safe (cabin oxygen): while anyone is aboard, the charge reserve never switches it off,
    /// and the player is warned instead (Framework 0.563.0, the shared rule "Stored charge is never flattened by surprise").</summary>
    public bool keepWhileAboard;
    /// <summary>A standing load of a running engine (Framework 0.243.0: its control, injectors, fuel pump and ignition), which a rated power
    /// and the vehicle author's fuel rate already allow for: the alternator's work for it is counted in the nominal cruise and takes nothing
    /// off driving, as the water pump's does.</summary>
    public bool baseline;
    /// <summary>Multiplied together with <see cref="amps"/> to give what the load draws now (Framework 0.129.0): a fridge by the air's
    /// temperature, an outlet by what the camp asks of it. Empty: the amps written here.</summary>
    public List<VehicleSystemInput> ampsInputs = new();
    /// <summary>
    /// When the load switches itself on (Framework 0.171.0; owner, 19 Nov 2026: lights that turn on and off by themselves, a setting on by
    /// default). With the player's "Lights switch themselves" setting on, a load that has this is switched by it, not by hand: its button
    /// then says whether the load may switch itself on at all on this vehicle (on by default), and <see cref="when"/> still applies after it.
    /// Null: switched by hand only.
    /// </summary>
    public VehicleSystemCondition? autoOn;
    /// <summary>
    /// The part a device wears by running (GAT9, slice 10 of the 6 Dec 2026 round; the owner's running costs: a radar left running in a
    /// parked vehicle wears it): the role of the part, worn by <see cref="wearSharePerHour"/> of its health for every hour the load runs. A
    /// load switched off, on standby, shed or without power wears nothing. Null: running wears nothing.
    /// </summary>
    public string? wearRole;
    /// <summary>The share of the part's health worn for each hour the load runs (for example 0.002: from new to its floor in about a fortnight of running).</summary>
    public float wearSharePerHour;
    /// <summary>The share of the part's health running alone never wears it below (agent's default 0.25: wear makes a device want repair, it
    /// never breaks one by itself; damage still can).</summary>
    public float wearFloorShare = 0.25f;
    /// <summary>What <see cref="autoOn"/> waits for, in the player's words, for the button's description: "they light at night while...".</summary>
    [MustTranslate] public string autoDescription = "";
    /// <summary>What the Systems tab says while the load is switched on but waiting for its <see cref="when"/> ("waiting for dark"), so a
    /// switched-on load that draws nothing is not taken for broken (the owner's report of the work lamps, 19 Nov 2026). Empty: "standing by".</summary>
    [MustTranslate] public string standbyLabel = "";
    /// <summary>The same while the load switches itself (<see cref="autoOn"/>), which waits for more. Empty: <see cref="standbyLabel"/>.</summary>
    [MustTranslate] public string autoStandbyLabel = "";
    /// <summary>The aircraft follows the ground low while this load is fitted and switched on (UA10, Framework 0.569.0: a terrain-following
    /// radar). Each leg is then flown at <c>CruiseRule.TerrainFollowingMetres</c> over its highest ground, under an enemy radar's clutter
    /// line, with what the thicker air does to its speed and fuel.</summary>
    public bool followsTerrain;
}

public enum AvionicsAmps
{
    None,
    Essential,
    Other,
}

/// <summary>
/// What an aircraft's avionics carry (Framework 0.110.0; docs/development/vehicle-avionics.md, the fit and the override contract's avionics
/// block). Written once on the aircraft loadout; a child loadout names only what differs. Every aircraft carries attitude instruments and
/// basic navigation unless its loadout says otherwise.
/// </summary>
public class AvionicsFit
{
    public bool attitude = true;
    public AvionicsLevel navigation = AvionicsLevel.Basic;
    public bool autopilot;
    public bool radar;
    public AvionicsLevel sight = AvionicsLevel.None;
    public bool nightSight;
    public bool warning;
    public bool countermeasures;
    /// <summary>How many cartridges the dispensers' magazine holds (Framework 0.180.0; owner, 20 Nov 2026: countermeasures handled as
    /// ammunition, loaded into the dispensers, not carried as cargo). Read only where <see cref="countermeasures"/> is carried.</summary>
    public int countermeasureCartridges = 30;
    /// <summary>Its salvo is the long programme, more cartridges over longer (Framework 0.479.0; ACM in
    /// docs/development/aircraft-countermeasures.md: the big transports); the short one otherwise. Read only where <see cref="countermeasures"/>
    /// is carried.</summary>
    public bool longProgramme;
    /// <summary>
    /// Its dispensers come only with an upgrade node, aircraft by aircraft (Framework 0.316.0; the owner's card of 26 Nov 2026 for the C-27J's
    /// defensive aids): the node raises <c>Phobos_Countermeasures</c>; until then the aircraft carries no chaff or flares and its magazine
    /// takes no cartridges. Read only where <see cref="countermeasures"/> is carried.
    /// </summary>
    public bool countermeasuresByUpgrade;
    public bool oxygen;
    /// <summary>The aircraft cruises where its crew needs oxygen (Framework 0.119.0, avionics A14): with its oxygen out it flies low.</summary>
    public bool cruisesHigh;
    /// <summary>How the aircraft looks to another mod's air defence in flight (Framework 0.119.0, AD3); null for the rules' defaults.</summary>
    public AirTrackSpec? airTrack;
    /// <summary>
    /// The built-in radar's figures (UA3, Framework 0.547.0), so it gives a radar picture as a fitted radar does: read only where
    /// <see cref="radar"/> is carried and no fitted radar stands. It works while the avionics' radar does, with no standby switch of its own.
    /// </summary>
    public CarriedRadarExtension? radarSet;
    /// <summary>The chance, 0 to 1, that a shot at the aircraft misses while it is in the air on a map, for an aircraft whose own mod gives it
    /// no dodge (Framework 0.203.0; owner, 21 Nov 2026: Close Air Support's jets). Scaled by its flight controls and warning receiver, with a
    /// salvo's bonus, as the Harrier's own figure is. 0, the default, leaves shots alone: never set it where the aircraft's mod has a dodge.</summary>
    public float mapEvasion;

    public AvionicsFitValues Values => new()
    {
        Attitude = attitude, Navigation = navigation, Autopilot = autopilot, Radar = radar, Sight = sight, NightSight = nightSight,
        Warning = warning, Countermeasures = countermeasures, Oxygen = oxygen, CruisesHigh = cruisesHigh,
    };
}

/// <summary>
/// What an aircraft in flight shows another mod's air defence (Framework 0.119.0; docs/development/air-defence-tie-ins.md, AD3). The figures
/// are on The Dead Man's Switch - Expedition's own scales, read from its code and its missiles' Defs (17 Nov 2026): <c>speed</c> on its scale,
/// where 15 is its default and its cruise missiles are 18 to 32 (above 15 a radar locks more slowly and hits less); heights in metres;
/// <c>size</c> multiplies the range at which a radar sees it (its missiles are 1 to 2.2). Every figure is authored for play; the direction
/// is real (a transport helicopter is a bigger, slower, lower target than a jet).
/// </summary>
public class AirTrackSpec
{
    public float speed = 12f;
    public float cruiseMetres = 3000f;
    /// <summary>Where it cruises without oxygen (an aircraft that cruises high, A14).</summary>
    public float lowCruiseMetres = 1500f;
    public float size = 1.5f;
    /// <summary>
    /// Its radar size in square metres, for D'thorga Radio Framework's radars (Framework 0.384.0; docs/development/radar-and-air-defence.md,
    /// RD2). 0, the default, works it out from <see cref="size"/>: The Dead Man's Switch's figure multiplies the range a radar sees it at,
    /// and a radar's range goes as the fourth root of a target's size, so <c>5 m² × (size / 1.5)⁴</c>, with its default 1.5 as a 5 m² fighter
    /// (the worked example's source). So a C-17 (4.0) is about 250 m², a Hind (2.0) about 16 m², a Harrier (1.4) about 4 m²: inferred from
    /// authored figures, not measured ones. Set it where a source gives a real figure.
    /// </summary>
    public float radarSquareMetres;

    /// <summary>The fighter the default <see cref="size"/> stands for, in m² (the worked example's 5 m², a cited figure).</summary>
    public const float DefaultSizeSquareMetres = 5f;

    /// <summary>Its radar size in square metres: its own figure, else worked out from <see cref="size"/>.</summary>
    public float RadarSquareMetres => radarSquareMetres > 0f ? radarSquareMetres
        : DefaultSizeSquareMetres * UnityEngine.Mathf.Pow(UnityEngine.Mathf.Max(0.1f, size) / 1.5f, 4f);
}

/// <summary>
/// A light beam a load casts while it runs (Framework 0.104.0, headlights; docs/development/vehicle-headlights.md): one pool of the game's
/// own light, centred <see cref="ahead"/> cells past the vehicle's nose. Every figure is authored.
/// </summary>
public class BeamSpec
{
    /// <summary>The pool's radius, in cells.</summary>
    public float radius = 6f;
    /// <summary>How far past the nose the pool's centre stands, in cells.</summary>
    public float ahead = 5f;
    /// <summary>The light's colour (red, green, blue, 0).</summary>
    public ColorInt colour = new ColorInt(255, 228, 190, 0);
    /// <summary>The colour's scale: the game's glowers use 1.45 for a lamp's brightness.</summary>
    public float brightness = 1.45f;
    /// <summary>How far a crew member can turn it onto a spot or a person, in cells (slice 29 of the 6 Dec 2026 round, FDP9); 0 for a beam
    /// that only shines ahead.</summary>
    public float aimReachCells;
}

/// <summary>Three-way XML switch for a selector: match either way, only yes, only no.</summary>
public enum Match
{
    Any,
    Yes,
    No,
}

/// <summary>Which vehicles a loadout claims. Every condition given must hold.</summary>
public class LoadoutSelector
{
    public List<string>? vehicleDefs;
    public List<string>? packageIds;
    public List<VehicleType>? vehicleTypes;
    public Match fuelled = Match.Any;
    public Match electricPowered = Match.Any;
    public Match flies = Match.Any;
    /// <summary>Whether the design is a trailer (CompProperties_PhobosTrailer; Framework 0.133.0). No by default, so a loadout written for
    /// driven vehicles never claims a trailer; the trailer loadout says Yes.</summary>
    public Match trailer = Match.No;
    /// <summary>Whether the design is a trailer whose deck takes camp gear (CompProperties_PhobosTrailer.campDeck; Framework 0.216.0).</summary>
    public Match campDeck = Match.Any;
    /// <summary>Whether the design is a trailer whose side takes camp gear (CompProperties_PhobosTrailer.campSide; Framework 0.217.0).</summary>
    public Match campSide = Match.Any;
    public List<ThingDef>? fuelTypes;
    public List<ThingDef>? excludeFuelTypes;
    public float massMin = float.NaN;
    public float massMax = float.NaN;
    public List<string>? partTags;
    /// <summary>Some part's key ends with one of these (Track: Vanilla Vehicles Expanded's tracked designs). A hint by name, because
    /// nothing else marks a tracked vehicle.</summary>
    public List<string>? partKeySuffixes;
    /// <summary>The design's code class, or one it is built on, is one of these, by full name (Framework 0.203.0; owner, 21 Nov 2026:
    /// "recognise the framework"). How the catch-all loadouts know an aircraft of the fixed-wing or VTOL flight frameworks, which keep it
    /// on the map while it flies, without naming each design. By name: no Phobos assembly references those frameworks.</summary>
    public List<string>? thingClasses;

    public bool Matches(VehicleDef def)
    {
        if (vehicleDefs != null && !vehicleDefs.Contains(def.defName)) return false;
        if (packageIds != null)
        {
            string? package = def.modContentPack?.PackageId;
            bool any = false;
            foreach (string id in packageIds)
            {
                if (package != null && string.Equals(package, id, System.StringComparison.OrdinalIgnoreCase)) { any = true; break; }
            }
            if (!any) return false;
        }
        if (vehicleTypes != null && !vehicleTypes.Contains(def.type)) return false;
        if (thingClasses != null && !BuiltOn(def.thingClass, thingClasses)) return false;
        CompProperties_FueledTravel? fuel = def.GetCompProperties<CompProperties_FueledTravel>();
        if (!Fits(fuelled, fuel != null)) return false;
        if (!Fits(electricPowered, fuel != null && fuel.electricPowered)) return false;
        bool flying = def.GetCompProperties<CompProperties_VehicleLauncher>() != null;
        if (!Fits(flies, flying)) return false;
        if (!Fits(trailer, IsTrailer(def))) return false;
        if (!Fits(campDeck, IsCampDeck(def))) return false;
        if (!Fits(campSide, IsCampSide(def))) return false;
        if (fuelTypes != null && (fuel?.fuelType == null || !fuelTypes.Contains(fuel.fuelType))) return false;
        if (excludeFuelTypes != null && fuel?.fuelType != null && excludeFuelTypes.Contains(fuel.fuelType)) return false;
        if (!float.IsNaN(massMin) || !float.IsNaN(massMax))
        {
            // By name, not VehicleStatDefOf: this runs while Defs are still being resolved.
            float mass = BaseStat(def, DefDatabase<VehicleStatDef>.GetNamedSilentFail("Mass"));
            if (!float.IsNaN(massMin) && mass < massMin) return false;
            if (!float.IsNaN(massMax) && mass > massMax) return false;
        }
        if (partKeySuffixes != null)
        {
            bool found = def.components != null && def.components.Any(part => part.key != null
                && partKeySuffixes.Any(suffix => part.key.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)));
            if (!found) return false;
        }
        if (partTags != null)
        {
            foreach (string tag in partTags)
            {
                bool found = false;
                if (def.components != null)
                {
                    foreach (VehicleComponentProperties part in def.components)
                    {
                        if (part.tags != null && part.tags.Contains(tag)) { found = true; break; }
                    }
                }
                if (!found) return false;
            }
        }
        return true;
    }

    static bool Fits(Match match, bool value) => match == Match.Any || (match == Match.Yes) == value;

    /// <summary>Whether the class, or any class it is built on, has one of the full names.</summary>
    static bool BuiltOn(System.Type? type, List<string> names)
    {
        for (; type != null; type = type.BaseType)
        {
            if (type.FullName != null && names.Contains(type.FullName)) return true;
        }
        return false;
    }

    /// <summary>Whether a design is a trailer: towed, with no engine, crew or seats of its own.</summary>
    public static bool IsTrailer(VehicleDef def) => def.comps?.Any(c => c is CompProperties_PhobosTrailer) == true;

    /// <summary>A trailer whose deck takes camp gear.</summary>
    public static bool IsCampDeck(VehicleDef def) => def.comps?.Any(c => c is CompProperties_PhobosTrailer { campDeck: true }) == true;

    /// <summary>A trailer whose side takes camp gear.</summary>
    public static bool IsCampSide(VehicleDef def) => def.comps?.Any(c => c is CompProperties_PhobosTrailer { campSide: true }) == true;

    /// <summary>A trailer that can pitch a camp at all: by its deck or by its side.</summary>
    public static bool TrailerCamps(VehicleDef def) => IsCampDeck(def) || IsCampSide(def);

    public static float BaseStat(VehicleDef def, VehicleStatDef? stat)
    {
        if (stat == null || def.vehicleStats == null) return 0f;
        foreach (VehicleStatModifier modifier in def.vehicleStats)
        {
            if (modifier.statDef == stat) return modifier.value;
        }
        return stat.defaultBaseValue;
    }
}

/// <summary>Whether a loadout's vehicles have a closed cab that shelters everyone aboard (the Cabin system) or an open one.</summary>
public class CabinSpec
{
    public bool closed = true;
    /// <summary>The vehicles have automatic climate control fitted (Framework 0.22.0): it holds the cab near a set temperature.</summary>
    public bool climateControl;
}

/// <summary>On a VehicleDef, in any mod's XML: whether this vehicle's cab is closed, overriding its loadout's cabin block.</summary>
public class PhobosVehicleCabinExtension : DefModExtension
{
    public bool closed = true;
    /// <summary>This vehicle has automatic climate control fitted, whatever its loadout says (Framework 0.22.0).</summary>
    public bool climateControl;
}

/// <summary>Why a design's cab counts as open or closed, for the notes (<see cref="Cabins.Judge"/>).</summary>
public enum CabinReason
{
    /// <summary>A <see cref="PhobosVehicleCabinExtension"/> on the design says so.</summary>
    Marked,
    /// <summary>Its loadout's cabin block says it is open.</summary>
    Loadout,
    /// <summary>A ground vehicle whose author marked every seat exposed.</summary>
    Seats,
    /// <summary>Nothing says otherwise.</summary>
    Default,
}

/// <summary>
/// Whether a design's cab is closed: the one answer the cab system, the glass and the notes share (Framework 0.268.0). A marking on the
/// design wins; then a loadout that says open; then, the owner's rule of 23 Nov 2026 (the open-top Humvee had been given a closed cab and
/// full glass), a ground vehicle whose author marked every seat exposed is open; otherwise it is closed. Aircraft are left out of the
/// seats rule, since a jet's or a gunship's exposed seats sit under a canopy. It reads the design's seats as built: an upgrade that
/// changes a seat's exposure on one vehicle does not move it.
/// </summary>
public static class Cabins
{
    public static bool Closed(VehicleDef? def, PhobosVehicleLoadoutDef? loadout) => Judge(def, loadout).closed;

    public static (bool closed, CabinReason reason) Judge(VehicleDef? def, PhobosVehicleLoadoutDef? loadout)
    {
        if (def?.GetModExtension<PhobosVehicleCabinExtension>() is { } marked) return (marked.closed, CabinReason.Marked);
        if (loadout != null && !loadout.cabin.closed) return (false, CabinReason.Loadout);
        if (def != null && def.type == VehicleType.Land && EverySeatExposed(def)) return (false, CabinReason.Seats);
        return (true, CabinReason.Default);
    }

    static bool EverySeatExposed(VehicleDef def)
    {
        List<VehicleRole>? seats = def.properties?.roles;
        if (seats == null || seats.Count == 0) return false;
        foreach (VehicleRole seat in seats)
        {
            if (seat == null || !seat.Exposed) return false;
        }
        return true;
    }
}

/// <summary>
/// A vehicle's own figures, for a design whose Vehicle Framework Mass says little about its real weight (VF's Mass figures are not
/// comparable between mods): its empty (kerb) mass in kilograms and, where the class rule of power per tonne would be far off (a
/// motorcycle), its engine's rated power in kilowatts. Each wins over a loadout's or drivetrain's figure and over the per-Mass and
/// per-tonne rules; the player's tuning of empty mass in Vehicle Framework's window wins over it. Content mods add it with
/// PatchOperationAddModExtension (docs/vehicle-systems-modding.md).
/// </summary>
public class PhobosVehicleFiguresExtension : DefModExtension
{
    public float emptyKilograms = float.NaN;
    public float ratedKilowatts = float.NaN;

    public static bool Given(float value) => !float.IsNaN(value) && value > 0;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!Given(emptyKilograms) && !Given(ratedKilowatts)) yield return "give emptyKilograms or ratedKilowatts, as a positive figure";
    }
}

/// <summary>One system in a loadout, with the loadout's overrides of its parameters.</summary>
public class LoadoutSystem
{
    public PhobosVehicleSystemDef? def;
    public ParameterSet? set;
}

/// <summary>
/// Binds systems to vehicles: which vehicles (by name, by mod or by what they do), which systems with which figures, how each part
/// role maps to the vehicle's own parts or to an appended one, and the electrical loads. The highest priority match wins.
/// </summary>
/// <summary>What a helicopter's cargo hook takes (sling loads; docs/development/vehicle-sling-design.md).</summary>
public class SlingSpec
{
    /// <summary>The hook's rated load in kilograms, from a named source in the loadout's comment.</summary>
    public float ratedKilograms;
    /// <summary>Mods (by package ID) that bring their own airlift for this aircraft: while one is active, ours stands down here, no hook
    /// mount and no sling, so the player never has two on one aircraft and the other author's design is left alone.</summary>
    public List<string> standDownIfActive = new();

    public bool StandsDown => standDownIfActive.Any(ModsConfig.IsActive);
}

/// <summary>
/// The systems, parts and figures a group of vehicles runs with: its <c>selector</c> says which vehicles it claims, and the highest
/// <c>priority</c> (Vehicle, then Mod, then Effect, then Default) and then <c>rank</c> wins among those that match. Every vehicle already
/// gets a shipped default, so a loadout of yours usually inherits one (<c>ParentName</c>) and changes figures; a <c>Vehicle</c>-priority
/// loadout with no systems takes a vehicle out of the service.
/// </summary>
public class PhobosVehicleLoadoutDef : Def
{
    public LoadoutPriority priority = LoadoutPriority.Effect;
    /// <summary>How much of a twin jet's dodge lopsided thrust costs at worst, one engine out (Framework 0.247.0, per-engine realism step 2):
    /// larger the further its engines sit from the centreline, 0 (the default) where one gearbox or a cross-shaft shares the engines' work
    /// (helicopters, the Osprey). Authored per aircraft.</summary>
    public float engineOutYaw;
    /// <summary>How exposed the engines' intakes are to stones and grit thrown up on rough ground (Framework 0.250.0, per-engine realism round
    /// two, step 10): 1 for a low intake close behind the wheels, less for one set high or guarded, 0 (the default) for none. Authored per
    /// aircraft (StripDebris).</summary>
    public float intakeDebris;
    /// <summary>A twin keeps a fuel tank on each side, each feeding its own engine, with a cross-feed between them (Framework 0.250.0, step 11;
    /// SideTanks). Only with two engines.</summary>
    public bool sideTanks;
    /// <summary>Another mod's comps whose held things are carried weight, by their full type names (Framework 0.254.0; the owner's card of 23 Nov
    /// 2026: the C-17's hold, whose vehicles our engine model could not see). Read by name, never by reference (HeldMass).</summary>
    public List<string> heldMassComps = new();
    /// <summary>Each engine's place across the craft, Engine1 first, where the design's parts do not say (Framework 0.255.0: thrusters that
    /// each cover the whole body). Empty: from where each engine's part sits, or one each side for a twin. Authored per craft. One to each
    /// engine role the loadout binds (Engine1 and on, or the one Engine): any other count is a config error, as the code would ignore the
    /// list (the owner's card of 28 Nov 2026).</summary>
    public List<float> engineArms = new();

    /// <summary>How many engine roles this loadout binds: its numbered ones (Engine1 and on), else the one Engine, as the drivetrain reads
    /// them (Powertrain.EngineRolesOf, which reads what a design actually bound).</summary>
    public int EngineRoleCount()
    {
        int numbered = 0;
        foreach (PartRoleSpec role in partRoles)
        {
            for (int i = 1; i <= Powertrain.MaxEngines; i++)
            {
                if (role.role == "Engine" + i) numbered++;
            }
        }
        return numbered > 0 ? numbered : 1;
    }
    /// <summary>Breaks ties within a priority, higher winning: the tracked loadout beats the plain land ones.</summary>
    public int rank;
    /// <summary>The engine and drivetrain (drivetrain design), or an aircraft's engine (turbine design).</summary>
    public LoadoutDrivetrain? drivetrain;
    /// <summary>Closed or open cab (closed by default); a vehicle's PhobosVehicleCabinExtension overrides it.</summary>
    public CabinSpec cabin = new();
    /// <summary>What a closed cab's glass is (Framework 0.238.0, VG2): ordinary glass, or vision blocks for a tracked loadout. The armoured
    /// cab upgrade and a vehicle's own <see cref="PhobosFittedEquipmentExtension"/> override it.</summary>
    public Phobos.Framework.Vehicles.Rules.GlassKind glass = Phobos.Framework.Vehicles.Rules.GlassKind.Ordinary;
    /// <summary>An aircraft's flight phases and the demand each puts on its engines.</summary>
    public PhobosVehicleFlightProfileDef? flightProfile;
    /// <summary>A helicopter's cargo hook, once fitted (Framework 0.92.0, sling loads): its rated load, sourced per aircraft.</summary>
    public SlingSpec? sling;
    /// <summary>A land vehicle of this loadout gets no hitch (Framework 0.101.0): for a design that should never tow.</summary>
    public bool noHitch;
    /// <summary>How well its electrics are guarded against EMP (Framework 0.109.0); by class unless set: armed is military, else civilian.</summary>
    public EmpHardening empHardening = EmpHardening.ByClass;
    /// <summary>Groups loadouts in the settings window: CombustionLand, Aircraft, Boat, Electric, Rail, Heavy.</summary>
    public string kind = "General";
    public LoadoutSelector selector = new();
    public List<LoadoutSystem> systems = new();
    public List<PartRoleSpec> partRoles = new();
    /// <summary>
    /// Roles whose added parts this design goes without, though a parent loadout names them (Framework 0.398.0; the owner's answer of 1 Dec
    /// 2026: the Chinook and Caracal take either our searchlight and hook or their author's, by a setting). A role cannot be bound twice and a
    /// child cannot take a parent's list entry out, so this is how a child drops an inherited part; an XML patch may fill it from a setting.
    /// The part is made in its place and taken out at the end with its place recorded, as a military vehicle's civilian bays are, so a saved
    /// vehicle that had it loads with every other part's wear where it was. Only an added part is taken out; a design's own part never is.
    /// </summary>
    public List<string> withoutRoles = new();
    /// <summary>
    /// Where an added part sits when the role its <c>cellsOf</c> names would put it in the wrong place on this design (Framework 0.166.0;
    /// fault-read A2 of 19 Nov 2026): each entry sends parts placed by one role's cells to another's. The aircraft loadout puts its
    /// generator, battery, starter and cabin fittings on the engine's cells, right for a helicopter whose engine is in the body and wrong
    /// for a tiltrotor, whose "Engine" is its left nacelle. A child loadout adds entries; a role cannot be bound twice, so this is how it
    /// moves an inherited part.
    /// </summary>
    public List<CellsOfRemap> cellsOfRemap = new();
    public List<ElectricalLoadSpec> loads = new();
    /// <summary>What the aircraft's avionics carry (Framework 0.110.0); null for a loadout with none.</summary>
    public AvionicsFit? avionics;
    /// <summary>Fittings a vehicle saved before this loadout began without them is given once, free, when the save loads (aircraft service-life
    /// upgrades: a Harrier built with a night sight and radar keeps them when the Harrier starts as its day-attack version). A vehicle made
    /// afterwards, the player's or another faction's, is given none.</summary>
    public List<PhobosVehicleFittingDef> fittedOnOlderSaves = new();
    /// <summary>
    /// Fittings every vehicle of this loadout leaves the factory with (Framework 0.356.0; docs/development/vehicle-standard.md, VS3; the
    /// owner's card of 27 Nov 2026: aircraft, military vehicles and boats come with a radio). Each is given once, free, on the first free
    /// part it suits, to a new vehicle and to one already in a save alike, and remembered by name, so one the player takes off stays off.
    /// A child loadout adds to its parent's list. Any faction's vehicles.
    /// </summary>
    public List<PhobosVehicleFittingDef> factoryFittings = new();
    /// <summary>The same, for a vehicle that counts as military: armed, or a loadout rated military against EMP (as EMP hardening decides).</summary>
    public List<PhobosVehicleFittingDef> factoryFittingsMilitary = new();
    /// <summary>This aircraft's own cruising figures (Framework 0.141.0), in place of its flight profile's; null to use the profile's.</summary>
    public CruiseSpec? cruise;

    /// <summary>The cruising figures that govern an aircraft of this loadout: its own, else its flight profile's; null when neither gives them.</summary>
    public CruiseSpec? Cruise => cruise is { Given: true } ? cruise : flightProfile?.cruise is { Given: true } shared ? shared : null;

    public override void ResolveReferences()
    {
        base.ResolveReferences();
        // The avionics loads draw what the fit carries.
        if (avionics == null) return;
        AvionicsFitValues fit = avionics.Values;
        foreach (ElectricalLoadSpec load in loads)
        {
            if (load.ampsFromAvionics == AvionicsAmps.Essential) load.amps = (float)AvionicsRule.EssentialAmps(fit);
            else if (load.ampsFromAvionics == AvionicsAmps.Other) load.amps = (float)AvionicsRule.OtherAmps(fit);
        }
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var roles = new HashSet<string>();
        var added = new HashSet<string>();
        foreach (string without in withoutRoles)
        {
            if (!partRoles.Any(r => r.role == without && r.add != null)) yield return "withoutRoles names " + without + ", which no part role of this loadout adds";
        }
        foreach (PartRoleSpec role in partRoles)
        {
            if (role.role.NullOrEmpty()) yield return "a part role has no name";
            else if (!roles.Add(role.role)) yield return "the role " + role.role + " is bound twice";
            if (role.add != null)
            {
                if (role.add.key.NullOrEmpty()) yield return "the part added for " + role.role + " has no key";
                else if (!added.Add(role.add.key)) yield return "two added parts are called " + role.add.key;
                if (role.add.health <= 0) yield return "the part added for " + role.role + " has no health";
                if (role.add.efficiencyWeight == 0f) yield return "the part added for " + role.role + " has an efficiency weight of 0";
            }
        }
        foreach (LoadoutSystem system in systems)
        {
            if (system.def == null) { yield return "a system entry names no system"; continue; }
            if (system.set == null) continue;
            foreach (string name in system.set.values.Keys)
            {
                if (!system.def.parameters.values.ContainsKey(name)) yield return system.def.defName + " has no parameter " + name;
            }
        }
        if (cruise != null) foreach (string error in cruise.ConfigErrors("the loadout")) yield return error;
        // The owner's card of 28 Nov 2026: a list of the wrong length had been ignored without a word.
        if (engineArms.Count > 0 && engineArms.Count != EngineRoleCount())
            yield return "engineArms lists " + engineArms.Count + " places, but the loadout binds " + EngineRoleCount() + " engine roles; the list would be ignored";
        var loadNames = new HashSet<string>();
        foreach (ElectricalLoadSpec load in loads)
        {
            if (load.name.NullOrEmpty() || !loadNames.Add(load.name)) yield return "a load has no name or a repeated one (" + load.name + ")";
        }
    }
}

/// <summary>The service's own constants. One instance, patchable in XML; player preferences are mod settings.</summary>
public class PhobosVehicleRulesDef : PhobosRulesDef
{
    /// <summary>The most game hours a vehicle catches up on at once, after a long time unspawned or switched off.</summary>
    public float maxCatchUpHours = 24f;
    /// <summary>A piston engine's alternator output as a share of its rating, against the alternator's own speed in rpm (Framework 0.130.0,
    /// step S5: written once here, where the starting and house batteries each had a copy). Shaped from the drivetrain record's sources;
    /// authored. The alternator turns at the engine's speed times its Def's alternatorRatio.</summary>
    public SimpleCurve alternatorOutput = new()
    {
        new CurvePoint(1200f, 0f), new CurvePoint(1800f, 0.5f), new CurvePoint(2400f, 0.7f), new CurvePoint(4000f, 0.9f), new CurvePoint(6000f, 1f),
    };
    /// <summary>A turbine's generator output against its spool speed in percent (avionics A5): about half at ground idle, full from cruise.
    /// Authored; written once here (step S5).</summary>
    public SimpleCurve generatorSpoolOutput = new() { new CurvePoint(60f, 0.5f), new CurvePoint(80f, 0.85f), new CurvePoint(90f, 1f) };
    /// <summary>Game hours each turbine engine of an aircraft takes to light, one after another, before it may take off (Framework 0.250.0,
    /// per-engine realism round two, step 9; the owner's card of 23 Nov 2026: game-scaled). AUTHORED for play: a real turbine starts in 30 to
    /// 45 seconds, under half a second of play at the game's clock, so 6 game minutes (about 4 seconds at normal speed) stands in for it.</summary>
    public float engineStartHours = 0.1f;
    /// <summary>The fuel left in a side tank below which it counts as dry and starves its engine (Framework 0.250.0, step 11).</summary>
    public float sideTankDry = 0.01f;
    /// <summary>Electrical watts out per watt of shaft power in, against the alternator's speed in rpm (step S5; the owner's pick of 18 Nov
    /// 2026: Remy's typical 55 %, falling with speed). Remy's white paper (Bradfield, 2015) gives 55 % as typical and measured duty-cycle
    /// averages of 54 to 60.5 %, its losses growing with speed; the shape is authored from that.</summary>
    public SimpleCurve alternatorEfficiency = new()
    {
        new CurvePoint(1800f, 0.58f), new CurvePoint(4000f, 0.55f), new CurvePoint(6000f, 0.5f), new CurvePoint(10000f, 0.45f),
    };
    /// <summary>Load shedding (cross-links G16): a generator below this share of its output counts as lost; below <see cref="shedLowCharge"/>
    /// a battery running down with the engine on sheds; shedding ends once the charge is back above <see cref="shedRecoveredCharge"/>.
    /// Authored; moved here from code in step S5.</summary>
    public float shedGeneratorLost = 0.2f;
    public float shedLowCharge = 0.3f;
    public float shedRecoveredCharge = 0.35f;
    /// <summary>A battery that went flat powers its loads again at this many times the flat line (check C1; authored).</summary>
    public float flatRecoveryFactor = 2f;
    /// <summary>The charge reserve (Framework 0.563.0; ChargeReserveRule): the band above the line worth keeping (the top of "barely enough
    /// to start") over which ranked loads go out, rank 1 first; how far past it a rank must charge back to come on again; and, for electrics
    /// with no starter that refuses a start, the charge kept instead. Authored.</summary>
    public float reserveHeadroom = 0.3f;
    public float reserveRecoveryMargin = 0.05f;
    public float reserveFloorCharge = 0.2f;
    /// <summary>What a sound drive belt can carry, as a share of the engine's rated power (Framework 0.131.0, the engine-load ledger;
    /// authored: comfortably more than everything on it at once, so only a worn or damaged belt slips). A belt in poorer condition
    /// carries that share times its condition; asked for more, it slips and underdrives everything on it.</summary>
    public float beltCapacityShare = 0.3f;
    /// <summary>
    /// The alternator's true size on the engine (Framework 0.243.0; the owner's report of 23 Nov 2026 that it put no felt strain on the
    /// engine; docs/development/vehicle-engine-loads.md, "The alternator, right-sized"). A charging system runs at about 14 V on a 12 V
    /// vehicle and 28 V on a 24 V one, so its watts are its amps times the system's voltage times <see cref="chargingVoltsFactor"/>
    /// (14 / 12, general). Turning, it drags even making nothing: its bearings, brushes and fan, <see cref="alternatorDragShare"/> of its
    /// rated electrical watts (authored, approximate: about 70 W on a car's 65 A alternator, 220 W on a truck's 100 A at 24 V).
    /// </summary>
    public float chargingVoltsFactor = 14f / 12f;
    public float alternatorDragShare = 0.08f;
    /// <summary>
    /// Idle-up (Framework 0.243.0): an engine's control raises its idle when the alternator, air conditioner or other loads are heavy, so
    /// the engine does not stall or let the battery run down. Idle rises by <see cref="idleUpShare"/> of itself once what the engine drives
    /// beyond its standing loads reaches <see cref="idleUpAtLoadShare"/> of its rated power, in proportion below that (authored: an air
    /// conditioner commonly lifts a car's idle by 50 to 150 rpm, general).
    /// </summary>
    public float idleUpShare = 0.2f;
    public float idleUpAtLoadShare = 0.05f;
    /// <summary>
    /// An electric vehicle's 12 V side (Framework 0.243.0): its converter draws on the drive battery for what the lights and other loads
    /// take, at <see cref="converterEfficiency"/> (authored, approximate: DC-DC converters run about 90 to 95 %, general), from a pack taken
    /// as <see cref="tractionPackKilowattHours"/> (the 72 kWh the traction battery's other draws are written against).
    /// </summary>
    public float converterEfficiency = 0.92f;
    public float tractionPackKilowattHours = 72f;
    /// <summary>The share of the country's grade a road keeps on the world map (Framework 0.131.0; authored: roads are cut and filled),
    /// and the share a railway keeps (authored: a ruling grade is a quarter of a road's or less).</summary>
    public float roadGradeFactor = 0.5f;
    public float railGradeFactor = 0.25f;
    /// <summary>Refuelling from cargo on the world map (Framework 0.137.0): a tank tops up when it falls to this share (owner, 18 Nov 2026:
    /// a quarter), and pouring a whole tank holds the caravan up this many hours, less in proportion (owner: a short stop; the quarter
    /// hour is authored).</summary>
    public float refuelFromCargoBelow = 0.25f;
    public float refuelStopHoursPerTank = 0.25f;
    /// <summary>An aircraft setting down on a journey to refuel from its cargo (Framework 0.139.0): the hours it spends coming down and
    /// lifting off again, on top of the pouring (authored).</summary>
    public float refuelLandingHours = 0.1f;
    /// <summary>Thin air (Framework 0.132.0; docs/development/vehicle-altitude-and-turbines.md): the height a turbocharged piston engine
    /// holds its rated power to, in metres, unless its Def says otherwise; and how closely a radiator's cooling follows the air's
    /// pressure (1: in step; below 1, a little less than in step). The record gives each figure's source or says it is authored.</summary>
    public float turbochargerHoldsToMetres = 1500f;
    public float airCoolingExponent = 0.8f;
    /// <summary>The turbocharger as a part of its own (Framework 0.320.0; docs/development/vehicle-turbocharger.md): the part's label and
    /// health on every design with a piston engine, there only while a turbocharger is built in or fitted (authored: a radiator's health).</summary>
    [MustTranslate] public string turbochargerPartLabel = "turbocharger";
    public int turbochargerPartHealth = 30;
    /// <summary>Turbines (Framework 0.132.0): the speed a turbine's accessory gearbox turns its generator at with the engine at full
    /// speed, in rpm, where its efficiency is read (authored: mid-curve, where an alternator works best); and what a worn hot section
    /// adds to the fuel burned for the same work, as a share of the condition lost.</summary>
    public float generatorRatedRpm = 4000f;
    public float turbineWearFuelPenalty = 0.45f;
    /// <summary>A turbine's compressor fouling (Framework 0.300.0; CompressorFoulingRule): fouling gained per running hour on paving, how much
    /// faster rough ground fouls it in step with the intake's exposure, and the share of output lost when fully fouled (all authored, the
    /// loss inside the few percent published for fouled gas turbines).</summary>
    public float compressorFoulingPerHour = 0.01f;
    public float compressorFoulingRoughFactor = 2f;
    public float compressorFoulingFullLoss = 0.05f;
    /// <summary>The longest integration step in hours.</summary>
    public float stepHours = 0.025f;
    /// <summary>A stage's message is not repeated within this many hours, so a value hovering on a threshold stays quiet.</summary>
    public float messageCooldownHours = 6f;
    /// <summary>A letter is not repeated within this many hours.</summary>
    public float letterCooldownHours = 48f;
    /// <summary>Framework 0.266.1: air hotter than this, in degrees Celsius, is a fire or a furnace, never weather, so a hot part's message
    /// blames the heat around the vehicle (<see cref="Effect_Message.hotAirMessage"/>) rather than its work (authored: water's boiling
    /// point, well above the hottest air ever measured outdoors, 57 °C).</summary>
    public float hotAirCelsius = 100f;
    /// <summary>The hour the night's loads (lights) come on and the hour they go off.</summary>
    public int nightStartsHour = 19;
    public int nightEndsHour = 6;
    /// <summary>The power hook-up (Framework 0.120.0; owner, 17 Nov 2026): a parked vehicle on a powered grid has its loads carried up to this many
    /// amps, and the grid pays for them and the battery's charge through a supply this efficient. Authored: about a 1.5 kW supply at 24 V.</summary>
    public float hookUpRatingAmps = 60f;
    public float hookUpEfficiency = 0.85f;
    /// <summary>Vehicle accessories (Framework 0.129.0; docs/development/vehicle-accessories.md): the power outlet's most watts on a 12 V vehicle,
    /// scaled by the system's voltage (300 W on 12 V, 600 W on 24 V; authored, so it never rivals the generator set), and its inverter's efficiency.</summary>
    public float outletWattsAt12Volts = 300f;
    public float inverterEfficiency = 0.85f;
    /// <summary>The fridge: how much cargo food it keeps cold, and how cold (authored: a 47 L compressor fridge's useful load, 4 degrees C).</summary>
    public float fridgeKilograms = 30f;
    public float fridgeDegrees = 4f;
    /// <summary>The house battery's low-voltage cut-off: camp loads stop below this share of its charge, as a real one's does (authored). Since
    /// Framework 0.333.0 only the fallback: each house battery system names its own (<c>houseCutoff</c>: lead-acid half, lithium a tenth).</summary>
    public float houseBatteryCutoff = 0.1f;
    /// <summary>The share of full health a replaced part comes back with; ordinary repair does the rest.</summary>
    public float replacedPartHealth = 0.25f;
    /// <summary>The same, for a part fitted within reach of a working tuning rig, whose hoist and instruments do the job properly.</summary>
    public float replacedPartHealthAtRig = 0.6f;
    /// <summary>What the work of fitting a new part is multiplied by within reach of a working tuning rig.</summary>
    public float rigReplaceWorkFactor = 0.7f;
    /// <summary>What fitting and tuning cost by weight (Framework 0.91.0, authored): the weight at which the listed figures hold, the
    /// powers materials and time grow by, and the least and most they are multiplied by.</summary>
    public float fitCostReferenceKilograms = 5000f;
    public float fitMaterialWeightExponent = 0.5f;
    public float fitWorkWeightExponent = 0.25f;
    public float fitWeightFactorMin = 0.5f;
    public float fitWeightFactorMax = 3f;
    /// <summary>Our upgrade nodes priced like tunes (Framework 0.106.0; owner, 13 Nov 2026; authored): what a node's listed work and bulk
    /// materials are raised by to reach the fittings' scale before weight and presets, and the stack size above which an ingredient
    /// counts as bulk (a part counted in ones is never multiplied).</summary>
    public float upgradeWorkUplift = 5f;
    public float upgradeMaterialUplift = 2.5f;
    public int upgradeBulkStackAbove = 10;
    /// <summary>Sling loads (Framework 0.92.0, authored): a hot day's derating of a hook (from this temperature, this share of the rated load
    /// lost per degree, at most this much), and the work of hooking a load up.</summary>
    public float slingDerateFromCelsius = 15f;
    public float slingLossPerDegree = 0.01f;
    public float slingMaxLoss = 0.3f;
    public float slingHookUpWork = 1500f;
    /// <summary>How far, in cells, a load may stand from the helicopter that lifts it, and how far around it a load is set down.</summary>
    public float slingReachCells = 25f;
    /// <summary>Sling slice 2 (Framework 0.101.0, authored): no lift above this wind speed (the game's own figure, a share of a normal
    /// breeze), nor in a storm with lightning.</summary>
    public float slingMaxWind = 1.5f;
    /// <summary>A slung flight flies at this share of the helicopter's speed and burns this many times its fuel per tile.</summary>
    public float slingSpeedFactor = 0.7f;
    public float slingFuelPerTileFactor = 1.3f;
    /// <summary>A dropped load: no harm from a fall up to the first height in metres, every part ruined from the second.</summary>
    public float slingDropSafeMetres = 2f;
    public float slingDropRuinMetres = 40f;
    /// <summary>How far a load falls when released in cruise, and when its helicopter comes down in a crash, in metres.</summary>
    public float slingReleaseMetres = 30f;
    public float slingCrashDropMetres = 15f;
    /// <summary>Blunt damage each person riding in a dropped load takes for each tenth of a part's health the fall costs (authored).</summary>
    public float slingDropPersonDamage = 6f;
    /// <summary>The side, in cells, of the map made when a caravan reaches a wreck.</summary>
    public int slingWreckMapSize = 100;
    /// <summary>A parked vehicle's tank filling from a fuel line touching it (Framework 0.107.0; owner, 14 Nov 2026): how much fuel an hour
    /// it takes, authored, the same as the depot bay's pump; and the most hours one look may cover.</summary>
    public float pipeRefuelPerHour = 30f;
    public float pipeRefuelMostHours = 1f;
    /// <summary>EMP on vehicles (Framework 0.109.0; EmpRule): the part roles whose parts get Vehicle Framework's EMP rating, the rating
    /// for civilian (and mechanical) vehicles and for military ones, and the mods whose vehicles are never stunned (their authors opted
    /// out), by package ID. Authored.</summary>
    public List<string> empRoles = new();
    public VehicleEMPSeverity empSeverityCivilian = VehicleEMPSeverity.Moderate;
    public VehicleEMPSeverity empSeverityMilitary = VehicleEMPSeverity.Minor;
    public List<string> empNoStunPackages = new();
    /// <summary>Poor visibility for flying (Framework 0.110.0, avionics A1 and A2): night by the hours above, or weather whose accuracy multiplier
    /// is below this (fog and heavy rain in the base game). Authored.</summary>
    public float poorVisibilityAccuracy = 0.8f;
    /// <summary>A turbine held at a rating above maximum continuous for longer than its time limit uses hot-section life this many times as
    /// fast (Framework 0.110.0, avionics L1). Authored.</summary>
    public float ratingOverLimitLifeFactor = 2f;
    /// <summary>Weather on grip (Framework 0.113.0, cross-links G5; WeatherGripRule): the driven wheels' grip in rain, falling snow and on ice.
    /// Authored.</summary>
    public float weatherGripRain = 0.85f;
    public float weatherGripSnow = 0.75f;
    public float weatherGripIce = 0.6f;
    /// <summary>Ammunition cooking off in a burning vehicle (Framework 0.113.0, cross-links G13; CookOffRule): the mean hours between blasts at
    /// a full-grown fire, the share of the ammunition aboard one blast uses and the least it uses, and a blast's radius and damage from the
    /// kilograms it uses. Authored.</summary>
    public float cookOffMtbHours = 0.5f;
    public float cookOffShare = 0.25f;
    public float cookOffLeastKg = 2f;
    public float cookOffRadiusBase = 1.5f;
    public float cookOffRadiusPerCubeRootKg = 0.6f;
    public float cookOffRadiusMax = 5.9f;
    public float cookOffDamageBase = 10f;
    public float cookOffDamagePerCubeRootKg = 6f;
    public float cookOffDamageMax = 60f;
    /// <summary>The hitch (Framework 0.101.0, authored): how far a trailer may stand from the vehicle that hitches it, the work of coupling it
    /// up, and the gap from a vehicle's rear edge to its hitch, in cells.</summary>
    public float hitchReachCells = 8f;
    public float hitchUpWork = 900f;
    public float hitchGapCells = 0.3f;
    /// <summary>Chains of tows (Framework 0.193.0, authored [A]): the most vehicles behind the one that drives, such as a tractor's plough and the
    /// cart behind it, or an articulated tractor's rear half with both.</summary>
    public int hitchMostBehind = 3;
    /// <summary>The wider way round (Framework 0.277.0, authored): the extra cost to a vehicle that tows of a cell 1, 2, 3 ... cells from
    /// ground a trailer cannot stand on; a cost of 1 averaged under the vehicle is worth about a cell of detour a step. When its route is
    /// checked and a trailer would not fit: the cost laid around where it would hit, how far out from that spot, for how many ticks, and how
    /// many routes are asked for before the vehicle drives the last one anyway. The route is checked in this many steps a cell, and no further
    /// than this many cells ahead.</summary>
    public List<int> towClearanceCosts = new() { 3, 2, 1 };
    public int towSnagCost = 30;
    public int towSnagReachCells = 3;
    public int towSnagTicks = 2500;
    public int towRouteTries = 3;
    public int towCheckSteps = 4;
    public int towCheckMostCells = 300;
    /// <summary>Recovery (Framework 0.103.0; docs/development/vehicle-upgrades-round-two.md, RecoveryRule). The winch: its rated pull in
    /// kilograms-force, the farthest it reaches in cells, the ticks it takes to pull a light load one cell (twice that at its limit), and the
    /// suction the softest ground adds as a share of the stuck vehicle's weight. The recovery tow: the heaviest vehicle towed as a multiple of
    /// the tractor's weight, the tow bar from the hitch to the towed vehicle's front in cells, and how far the towed vehicle may swing.</summary>
    public float winchRatedKgf = 5443f;
    public float winchReachCells = 12f;
    public int winchTicksPerCell = 180;
    public float winchMireAdd = 0.3f;
    public float recoveryMaxTowRatio = 1.5f;
    public float recoveryTowBarCells = 1.5f;
    public float recoveryJackKnifeDegrees = 55f;
    /// <summary>Bay trips (Framework 0.201.0; docs/development/vehicle-bay-trips.md, authored [A]): the ticks between an idle vehicle's looks,
    /// how long a drive may stand still before it has stalled, how many drives may fail before a trip is given up, how long a vehicle then
    /// waits before it looks again, how long it may stand at the bay with nothing ready to be done before it gives up its place, and how
    /// long a call for a driver may stand before the vehicle says nobody is free to drive.</summary>
    public int bayTripLookTicks = 1000;
    public int bayTripStuckTicks = 600;
    public int bayTripFailedDrives = 3;
    public int bayTripBackOffTicks = 60000;
    public int bayTripIdleTicks = 60000;
    public int bayTripDriverWaitTicks = 15000;
    /// <summary>Carrying a vehicle that cannot drive to the bay (Framework 0.201.0, bay trips batches 3 and 4, authored [A]): how long a
    /// recovery vehicle waits for a colonist to couple the wreck, how long a wreck waits for enough people to push it, a person's steady
    /// push in kilograms-force (a ballpark, unverified), the most people who can get their hands on one vehicle, the ticks to push it one
    /// cell at a light load (twice that at their limit), and the most cells a search for its way may look at.</summary>
    public int bayTripCoupleWaitTicks = 10000;
    public int bayTripPushWaitTicks = 10000;
    public float pushKgfPerPerson = 25f;
    public int pushMostPeople = 6;
    public int pushTicksPerCell = 90;
    public int bayTripPathNodes = 6000;
    /// <summary>The service yard (Framework 0.210.0; docs/development/vehicle-service-yard.md, all authored [A], owner: "as proposed, tuned after
    /// play"): the share of the usual work a job takes on a vehicle in a working yard (a depot bay's own pad gives 0.7, a little better), the
    /// ticks between the yard's looks at its lines and pumps, and how long a vehicle must stand idle in a full yard before it is taken out to
    /// make room.</summary>
    public float serviceYardWorkFactor = 0.8f;
    public int serviceYardLookTicks = 250;
    public int serviceYardIdleBeforeMoveTicks = 2500;
    /// <summary>The generator set's service lead (Framework 0.101.0, authored): the watts it takes off the top of the set's output, a heavy
    /// battery charger and its losses.</summary>
    public float serviceLeadWatts = 300f;
    /// <summary>The Busbar's ground jammer (Framework 0.227.0, authored): the watts it takes off the top of the generator's output, and how far
    /// its field reaches, in cells (about two fifths of the EA-6B Prowler's 44: a mast on the ground against pods in the air).</summary>
    public float groundJammerWatts = 800f;
    public float groundJammerRadius = 18f;
    /// <summary>The mast's switch (Framework 0.355.0; docs/development/electronic-warfare.md, EW11, authored): the share of the watts it draws
    /// that it sends out as radio noise (the rest is heat, as the radio's own transmitters lose it), and the share of its power that jams
    /// radar when it jams both (the rest jams radios). Radar reach falls with the square root of that share, as a one-way field does.</summary>
    public float groundJammerRadioEfficiency = 0.5f;
    public float groundJammerBothRadarShare = 0.5f;
    /// <summary>
    /// A jamming jet's choice of radar, radios or both (Framework 0.385.0; docs/development/electronic-warfare.md, EW4): the watts its pods send
    /// out on radios (authored: no public figure was found), the frequencies they cover (the EA-6B's pods' bands 1 and 3, 64 to 150 and 270 to
    /// 500 MHz: Wikipedia, "AN/ALQ-99", citing Teal Group, 2022), and the share on radar when it jams both (authored, as the Busbar's). Its
    /// separate communications jammer (the ICAP III's AN/USQ-113): watts authored; its bands were not found, so 30 to 500 MHz is assumed
    /// (unverified).
    /// </summary>
    public float jetJammerRadioWatts = 1000f;
    public List<FloatRange> jetJammerRadioMHz = new();
    public float jetJammerBothRadarShare = 0.5f;
    public float commsJammerRadioWatts = 300f;
    public List<FloatRange> commsJammerRadioMHz = new();
    /// <summary>The generator set's battery drive (Framework 0.104.0, the hybrid; all authored, BatteryDriveRule): the share of its speed it
    /// keeps on the battery, the buffer's watt-days one cell costs (a full 150 carries 300 cells), and the watts the running engine puts back
    /// into the buffer while the set is not set up.</summary>
    public float batteryDriveSpeedFactor = 0.35f;
    public float batteryDriveWattDaysPerCell = 0.5f;
    public float batteryDriveChargeWatts = 400f;
    /// <summary>The tipper's loading grab (Framework 0.101.0, authored): its reach from the truck's edge in cells, and the game seconds one
    /// lift takes. What one lift carries is the vehicle's stat Phobos_GrabLift, set by the grab's node.</summary>
    public float grabReachCells = 4f;
    public float grabSecondsPerLift = 20f;
    /// <summary>How far round the first thing a lift's jaws also close on the same kind, in cells (Framework 0.144.0; owner, 19 Nov 2026:
    /// several chunks a lift). Authored: 2 cells each way, so a lift can fill its 500 kg with about 20 granite chunks lying together. 0 takes
    /// one stack a lift, as before.</summary>
    public int grabJawCells = 2;
    /// <summary>A helicopter's water bucket (Framework 0.101.0, all authored; WaterDropRule): the litres a bucket holds, the litres that put out a
    /// cell, how far from the helicopter a fire and the water may be, the run's speed in cells a tick, and the seconds to climb (and to come
    /// down), to dip and to pour.</summary>
    public float waterBucketLitres = 3000f;
    public float waterDropLitresPerCell = 100f;
    public float waterDropReachCells = 50f;
    public float waterDropCellsPerTick = 0.15f;
    public float waterDropClimbSeconds = 3f;
    public float waterDropDipSeconds = 6f;
    public float waterDropPourSeconds = 2f;
    /// <summary>The litter kit (Framework 0.101.0, authored): the litters one kit brings. Tending aboard follows the game's caravan interval.</summary>
    public int litterSlots = 4;
    /// <summary>The camp order (Framework 0.212.0; vehicle-accessories.md, Y3, all authored): the work of pitching or striking a roof tent and an
    /// awning, at construction speed (each piece of gear carries its own); how many cells out from the vehicle gear may be laid; and, at another
    /// faction's base, the chance a vehicle carrying an awning or roof tent stands with its camp out, and how many swags lie there.</summary>
    public float campTentWork = 600f;
    public float campAwningWork = 450f;
    /// <summary>The work of pitching or striking one closed tent of a camp, at construction speed (Framework 0.217.0, authored).</summary>
    public float campRoomWork = 900f;
    /// <summary>
    /// A deck tent's air (Framework 0.217.0, authored): how many degrees warmer than the outside its people and canvas keep it, and the
    /// temperature that warmth never takes it past.
    /// </summary>
    public float deckTentWarmerBy = 4f;
    public float deckTentWarmTo = 15f;
    /// <summary>The roomy deck tent's extra warmth, and how much further it may warm (Framework 0.234.0, authored: 2 degrees more).</summary>
    public float deckTentRoomyWarmerBy = 2f;
    public int campReachCells = 6;
    public float campAtBaseChance = 0.6f;
    public IntRange campAtBaseSwags = new(1, 3);
    /// <summary>The cab bunk's sleep accelerator (Framework 0.265.0; vehicle-crew-machines.md, CM2): what it adds to the bunk's rest figure
    /// and to its sleeper's hunger while it has power. The game's own sleep accelerator's figures (read 23 Nov 2026), kept here so they
    /// hold without the Ideology DLC's Def.</summary>
    public float bunkAcceleratorRest = 0.35f;
    public float bunkAcceleratorHunger = 0.2f;
    /// <summary>The litters' vitals monitor (Framework 0.265.0; CM5): what it adds to a tend's quality aboard. The game's own vitals
    /// monitor's figure (read 23 Nov 2026).</summary>
    public float litterMonitorTendQuality = 0.07f;
    /// <summary>Cab bunks and driving through the night (Framework 0.214.0; vehicle-accessories.md, B2 and B3, authored): a rider takes the bunk
    /// on the move below this rest; a driver may drive on above the first line, and a passenger takes over above the second.</summary>
    public float bunkWantsBelowRest = 0.95f;
    /// <summary>
    /// Loads a vehicle gains from what it tows, through the trailer's lead (Framework 0.216.0: a packed cold box). Each load's
    /// <c>available</c> says whether this tow brings it, and its <c>when</c> whether it draws now.
    /// </summary>
    public List<ElectricalLoadSpec> towLoads = new();
    /// <summary>
    /// Loads a vehicle gains from its camp (Framework 0.231.0: camp lights on a pole, fed from the vehicle's battery). Each load's
    /// <c>available</c> says whether its camp has them set out, and its <c>when</c> whether they draw now.
    /// </summary>
    public List<ElectricalLoadSpec> campLoads = new();
    /// <summary>
    /// Water on the road (Framework 0.216.0; docs/development/vehicle-trailers.md), all authored: what one drink and one wash take from a
    /// caravan's tanks, in litres; the hygiene below which a member washes; and what a wash from a basin's worth and a shower leave it at.
    /// Used only with a mod that gives water a meaning (Dubs Bad Hygiene).
    /// </summary>
    public float caravanDrinkLitres = 1.5f;
    public float caravanWashLitres = 5f;
    public float caravanShowerLitres = 20f;
    public float caravanWashBelow = 0.3f;
    public float caravanWashTo = 0.7f;
    public float caravanShowerTo = 1f;
    /// <summary>
    /// The chemfuel one shower on the road burns in a packed water heater for hot water (Framework 0.228.0; authored, about 2 MJ to warm 20 L
    /// by 25 degrees). With too little left, the shower is cold.
    /// </summary>
    public float caravanShowerFuel = 0.25f;
    /// <summary>
    /// The crew water tank (Framework 0.232.0; docs/development/vehicle-accessories.md, Y2): what it holds, in litres, and the share below which
    /// it is "low" (authored: 120 L, the design's 60 L raised because one of Dubs' showers takes 65 L; low at a quarter, the design's).
    /// </summary>
    public float crewTankLitres = 120f;
    /// <summary>
    /// Life aboard and hotboxing (Framework 0.233.0; docs/development/vehicle-accessories.md, "Built: life aboard"; vehicle-hotboxing.md), all
    /// authored: recreation an hour from the stereo and a book; riders read and take treats below this recreation; a treat at most every so
    /// many hours; smoking for recreation below this, at most every so many hours; the bystanders' share in a closed and an open cab and the
    /// least worth giving (the owner's starting figures, 12 Nov 2026); hours for smoke to clear; and the chance another faction's driver lit up.
    /// </summary>
    public float stereoJoyPerHour = 0.08f;
    public float readingJoyPerHour = 0.12f;
    public float lifeAboardJoyBelow = 0.9f;
    public int treatGapHours = 4;
    public float smokeJoyBelow = 0.5f;
    public int smokeGapHours = 6;
    public float bystanderShareClosed = 0.3f;
    public float bystanderShareOpen = 0.05f;
    public float bystanderLeast = 0.05f;
    public float smokeClearHours = 1f;
    public float smokeClearHoursOpen = 0.25f;
    public float raiderHotboxChance = 0.05f;
    /// <summary>
    /// People use parked vehicles (Framework 0.289.0; docs/development/vehicle-parked-use.md): recreation an hour for someone who came to sit
    /// with the radio (the game's own 0.36 for a recreation job, read from its code); how far, in cells, a colonist looks for a parked vehicle;
    /// the opinion that makes a friend and how much likelier a friend's hotbox session draws someone in; the hours a session lasts after the
    /// smoke; the rest a seat gives a napper (between the ground's 0.8, the game's figure, and a bedroll); and the hours of a nap worth
    /// remembering. All authored but the 0.36.
    /// </summary>
    public float visitStereoJoyPerHour = 0.36f;
    public float visitReachCells = 60f;
    public float hotboxFriendOpinion = 20f;
    public float hotboxFriendFactor = 3f;
    public float hotboxStayHours = 1f;
    public float napRestEffectiveness = 0.85f;
    public float napMemoryHours = 1f;
    /// <summary>A chat aboard (Framework 0.292.0, PV8), authored: the social recreation an hour two or more awake riders give each other in a
    /// vehicle on a map, below life aboard's recreation line; and the hours between chats a pair has, on average, each with the game's
    /// own chit-chat memories and social log line.</summary>
    public float chatJoyPerHour = 0.1f;
    public float chatGapHours = 2f;
    /// <summary>Defenders in their trucks (Framework 0.292.0), authored: at a hostile base, the chance each parked vehicle has someone sitting in
    /// it, and the most at one base; how near one of the player's people comes before they notice, in cells; the hours before they climb out
    /// anyway; and the most ticks their scramble out takes (at least half of it).</summary>
    public float baseDefenderChance = 0.5f;
    public int baseDefendersMax = 3;
    public float baseDefenderNoticeCells = 25f;
    public float baseDefenderMaxHours = 3f;
    public int baseDefenderScrambleTicks = 180;
    public float crewTankLowShare = 0.25f;
    public float nightDriverFitRest = 0.3f;
    public float nightReliefRest = 0.6f;
    /// <summary>Jamming fields (Framework 0.225.0; docs/development/ea6b-prowler.md, step 2): the capabilities a hostile jamming field blinds,
    /// by the air-combat service's quantity names. A radar jammer floods radar frequencies, so a radar and a warning receiver; an infrared
    /// night sight and an autopilot's gyros are left alone (agent's realism default, owner to revise).</summary>
    public List<string> jammedQuantities = new();
    /// <summary>Claiming another faction's vehicle (owner, 11 Nov 2026): hours to get in and make it answer to us, more for each cell it covers,
    /// and the most it can take. All authored.</summary>
    public float claimBaseHours = 0.5f;
    public float claimHoursPerCell = 0.08f;
    public float claimMaxHours = 6f;
    /// <summary>A vehicle cannot be claimed while one of its faction's armed people stands within this many cells of it.</summary>
    public float claimGuardCells = 12f;
    /// <summary>Goodwill lost with a faction that is not hostile when one of its vehicles is taken (authored).</summary>
    public int claimGoodwillLoss = 30;
    /// <summary>Work in ticks for a mechanic to diagnose a vehicle at a tuning rig.</summary>
    public float diagnoseWork = 1500f;
    /// <summary>Below this share of their hydraulic supply, a working vehicle's hydraulic work stops (a drill mast, a tipper body).</summary>
    public float hydraulicWorkFloor = 0.2f;
    /// <summary>Work in ticks to patch a leak or a short in the field.</summary>
    public float fieldFixWork = 600f;
    /// <summary>The chance another faction's vehicle is found with a set of fittings and a tune (authored).</summary>
    public float enemyFitSetChance = 0.25f;
    /// <summary>What a field fix uses up.</summary>
    public List<ThingDefCountClass> fieldFixSupplies = new();
    /// <summary>Work at a vehicle that gets nowhere for this many ticks is stopped (the repair watchdog).</summary>
    public int repairStallTicks = 2500;
    /// <summary>Steps further apart than this are separate attempts, not one that stalled.</summary>
    public int repairStepGapTicks = 600;
    /// <summary>How long repairs to that vehicle then wait before they are tried again.</summary>
    public int repairPauseTicks = 60000;
    /// <summary>What the whole vehicle model may cost, simulation side, all maps, on average per tick (docs/development/vehicle-health-design.md).</summary>
    public float budgetMsPerTick = 0.05f;
    /// <summary>The most one call of the vehicle model may cost.</summary>
    public float budgetMsSingleCall = 0.5f;
    /// <summary>A danger clock is shown only within this many hours.</summary>
    public float dangerClockHours = 72f;
    /// <summary>The flight phases, by the flight profiles' names, in which an aircraft on a map is off the ground (Framework 0.119.0, avionics
    /// L3: When_Airborne). In flight on the world map always counts.</summary>
    public List<string> airbornePhases = new();
    /// <summary>The quantities another faction's vehicle keeps up on the light tier, by name (Framework 0.123.0; owner, 17 Nov 2026): derived
    /// ones only, read from their inputs on the rare tick, whose stat factors then reach the vehicle (CompPhobosVehicleSystems.UpdateLiteQuantities).</summary>
    public List<string> liteTierQuantities = new();
}

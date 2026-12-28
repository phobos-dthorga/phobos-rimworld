using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>Whether a fluid needs an open liquid tank or a pressure vessel.</summary>
public enum TankPhase
{
    Liquid,
    Gas,
}

/// <summary>Whether a fluid counts as food. Auto reads the game's own nutrition figure; the other two are the whitelist and blacklist.</summary>
public enum TankFoodStatus
{
    Auto,
    Food,
    NotFood,
}

/// <summary>
/// A fluid a tanker can carry. Anyone can write one in XML: its phase decides the tank it needs, its limits decide how temperature
/// treats it, and its ports decide where it can be pumped from and to. Each ships in the folder of the mod that gives it meaning.
/// </summary>
public class PhobosTankContentsDef : Def
{
    /// <summary>The reverse-osmosis kit can treat it (Framework 0.318.0): water, where a water mod gives water its quality.</summary>
    public bool treatable;
    public TankPhase phase = TankPhase.Liquid;
    /// <summary>What one unit is called in the tank's readout (litres, for instance).</summary>
    public string unitLabel = "units";
    /// <summary>Food cannot share a tank with anything that is not food. Auto: food if its item has a nutrition value.</summary>
    public TankFoodStatus foodStatus = TankFoodStatus.Auto;
    /// <summary>The mass balance: what one unit adds to the vehicle.</summary>
    public float kilogramsPerUnit = 1f;
    /// <summary>
    /// How much of a tank's capacity one unit of this load takes (Framework 0.632.0; the owner's choice of 12 Dec 2026, that a load carried as
    /// items counts one item to one unit). 1 for a fluid counted in the tank's own units; a wastepack takes 3.3, so a 3,300-unit tank holds
    /// 1,000 of them. The pump moves capacity, so a load that takes more room moves fewer units an hour; leaks, venting and a blast follow
    /// the room it fills.
    /// </summary>
    public float roomPerUnit = 1f;
    /// <summary>
    /// What a save from before Framework 0.632.0 counted as one unit of this load: that many of its saved units make one of today's (thirty
    /// to a wastepack), converted once when the save loads. 1 for a load whose count did not change.
    /// </summary>
    public float savedUnitsPerUnit = 1f;
    /// <summary>Burns, and may explode when the tank is destroyed under it.</summary>
    public bool flammable;
    /// <summary>Puts out fires: a helicopter's water bucket may fill from a tank holding it (Framework 0.187.0, EM21). Water.</summary>
    public bool putsOutFires;
    /// <summary>What a leak leaves on the ground. None for a gas.</summary>
    public ThingDef? spillFilth;
    /// <summary>Below this the contents are frozen and cannot be pumped. NaN never freezes.</summary>
    public float freezesBelow = float.NaN;
    /// <summary>Below this the pump starts to slow. NaN never thickens.</summary>
    public float thickensBelow = float.NaN;
    /// <summary>At or below this the pump is at thickFloor.</summary>
    public float thickestAt = float.NaN;
    public float thickFloor = 0.15f;
    /// <summary>A player's setting that must be on before the contents thicken (fuelGelling, for chemfuel: it is not diesel).</summary>
    public string? thickensOnlyWithSetting;
    /// <summary>Days above freezing before the whole load spoils. Zero never spoils.</summary>
    public float spoilsAfterDays;
    /// <summary>The relief valve opens at this outside temperature, or in a fire. NaN never vents.</summary>
    public float ventsAbove = float.NaN;
    /// <summary>How the loss is described when the clock runs out ("spoiled", "dissolved").</summary>
    public string spoilWord = "spoiled";
    /// <summary>The chance that a hit on the shell sets off the whole load (FSX). Needs the tank explosion setting.</summary>
    public float detonatesOnHit;
    /// <summary>What the load explodes as; flame if not given.</summary>
    public DamageDef? explosionDamage;
    /// <summary>How much further this load's blast reaches than chemfuel's.</summary>
    public float explosionRadiusFactor = 1f;
    /// <summary>A spill catches fire by itself (prometheum).</summary>
    public bool ignitesWhenSpilled;
    /// <summary>Cells of ground each unit pollutes when it is spilled or dissolves (Biotech).</summary>
    public float pollutionCellsPerUnit;
    /// <summary>Where it can be pumped from and to, tried in order.</summary>
    public List<TankPort> ports = new();

    public bool Vents => !float.IsNaN(ventsAbove);

    /// <summary>The units of this load a share of a tank's capacity holds.</summary>
    public float UnitsIn(float room) => Phobos.Framework.Rules.TankRule.UnitsInRoom(room, roomPerUnit);

    /// <summary>The share of a tank's capacity these units fill.</summary>
    public float RoomOf(float units) => Phobos.Framework.Rules.TankRule.RoomOfUnits(units, roomPerUnit);

    /// <summary>The item this load is eaten as, and how many units make one: its item port's thing, when that is food a person may eat for
    /// nutrition (nutrient paste's paste meal; not beer or wort). Null for any other load. A tank's compartments and a building's store
    /// (the Billy's paste tap) both read it (Framework 0.347.0).</summary>
    public (ThingDef item, float units)? EdibleItem
    {
        get
        {
            foreach (TankPort port in ports)
            {
                if (port is Port_Items { thing: { } item } items && item.IsNutritionGivingIngestible
                    && item.ingestible.preferability != FoodPreferability.NeverForNutrition)
                {
                    return (item, items.unitsPerItem);
                }
            }
            return null;
        }
    }

    /// <summary>The item this load is set down as when its tank ends with the load still in it, and how many units make one (Framework
    /// 0.960.0): its item port's thing, such as chemfuel. Null for a load no item stands for, which can only spill.</summary>
    public (ThingDef item, float units)? ItemForm
    {
        get
        {
            foreach (TankPort port in ports)
            {
                if (port is Port_Items { thing: { } item, unitsPerItem: > 0f } items) return (item, items.unitsPerItem);
            }
            return null;
        }
    }

    public bool IsFood => foodStatus switch
    {
        TankFoodStatus.Food => true,
        TankFoodStatus.NotFood => false,
        _ => ports.OfType<Port_Items>().Any(port => port.thing?.ingestible != null && port.thing.GetStatValueAbstract(StatDefOf.Nutrition) > 0f),
    };

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kilogramsPerUnit < 0f) yield return "kilogramsPerUnit is negative";
        if (roomPerUnit <= 0f) yield return "roomPerUnit must be above zero";
        if (savedUnitsPerUnit <= 0f) yield return "savedUnitsPerUnit must be above zero";
        if (ports.Count == 0) yield return "no ports: it could never be loaded or unloaded";
        if (float.IsNaN(thickensBelow) != float.IsNaN(thickestAt)) yield return "thickensBelow and thickestAt must be given together";
        if (VehicleSystemsSettings.UnknownFlag(thickensOnlyWithSetting, "thickensOnlyWithSetting") is { } unknown) yield return unknown;
    }
}

/// <summary>A tank a node of the vehicle's upgrade tree can fit, and what it means.</summary>
public class TankFitting
{
    /// <summary>The upgrade node's key, the only link between the tree and the tank. Empty for a tank built into the vehicle, always fitted (a bowser's,
    /// Framework 0.111.0); list it after any fitting with a node that replaces it, since the first one fitted is used.</summary>
    public string node = "";
    /// <summary>The only fluids this tank may hold (a water bowser's water), set by themselves when there is one; empty for any fluid of its phase. A fluid
    /// from a mod that is not loaded is simply left out of the list.</summary>
    public List<PhobosTankContentsDef> onlyContents = new();
    public TankPhase phase = TankPhase.Liquid;
    /// <summary>Hours for the contents to reach the outside temperature.</summary>
    public float hoursToOutside = 6f;
    /// <summary>How fast the spoilage clock runs in this tank (1 is a plain tank).</summary>
    public float spoilRate = 1f;
    /// <summary>How much a full tank of this kind weighs on the truck, for its heavy stages (1 is the general tank).</summary>
    public float loadWeight = 1f;
    /// <summary>The most compartments this tank can be divided into (one per hatch on the liquid tanks).</summary>
    public int maxCompartments = 1;
}

/// <summary>An upgrade node that divides the tank.</summary>
public class TankCompartmentNode
{
    public string node = "";
    public int compartments = 1;
}

/// <summary>When a damage overlay applies: always, or only with that kind of tank fitted.</summary>
public enum TankDamageScope
{
    Vehicle,
    Liquid,
    Gas,
}

/// <summary>Marks drawn over the vehicle while a part is damaged. Drawn by the tank's comp: Vehicle Framework never reads a graphic overlay's
/// part requirement, so one written on the overlay itself shows all the time. A damage look (<c>part</c>, <c>belowHealth</c>, <c>overlay</c>,
/// Framework 0.749.0) with one field of its own: which kind of tank it is for.</summary>
public class TankDamageOverlay : DamageLook
{
    public TankDamageScope scope = TankDamageScope.Vehicle;
}

/// <summary>Where a tank trailer's electric pump takes its power from now (Framework 0.283.0).</summary>
public enum TrailerPumpPower
{
    None,
    /// <summary>The power point of what it has set out, wired to a grid.</summary>
    PowerPoint,
    /// <summary>The grid hook-up beneath it while it is parked (VehicleConduits).</summary>
    Grid,
    /// <summary>The towing vehicle's battery, through the trailer's lead (TrailerPumpInTow).</summary>
    TowingVehicle,
}

/// <summary>Gives a vehicle a bulk tank for fluids (<c>PhobosTankContentsDef</c>s): a tanker, a bowser or a tank trailer that sets up to
/// pump, with compartments, temperature, leaks, venting and a blast when it bursts. Goes on the VehicleDef: <c>fittings</c> names the
/// upgrade nodes that fit a tank (or none, for a tank built in), and the vehicle needs <c>Phobos_TankCapacity</c>,
/// <c>Phobos_PumpRate</c>, <c>Phobos_TankIntegrity</c> and <c>Phobos_RigControl</c> in its <c>vehicleStats</c>, fed by its parts.</summary>
public class CompProperties_PhobosTank : VehicleCompProperties
{
    public List<TankFitting> fittings = new();
    public List<TankCompartmentNode> compartmentNodes = new();
    /// <summary>The part whose loss bursts the tank.</summary>
    public string shellPart = "TankShell";
    /// <summary>The part holding the relief valve.</summary>
    public string valvePart = "TankFittings";
    /// <summary>Pump, hoses and controls below these shares of their full rating refuse to run (authored).</summary>
    public float pumpFloor = 0.35f;
    public float controlFloor = 0.35f;
    /// <summary>A shell below this will not take a load (authored).</summary>
    public float integrityFloor = 0.25f;
    /// <summary>The share of capacity leaking each hour at zero integrity (authored).</summary>
    public float leakFractionPerHour = 0.1f;
    /// <summary>The share of capacity a working relief valve vents each hour (authored).</summary>
    public float ventFractionPerHour = 0.5f;
    /// <summary>How far a hose reaches another vehicle, in cells from centre to centre (authored).</summary>
    public float hoseReach = 10f;
    /// <summary>The purge job: 4 in-game hours, and its water where plumbing rules apply (authored).</summary>
    public int purgeTicks = 10000;
    public float purgeLitres = 200f;
    /// <summary>The explosion the cube root scales from: Vanilla Chemfuel Expanded's fixed tank, radius up to 12 at 4,500 units.</summary>
    public float explosionReferenceUnits = 4500f;
    public float explosionReferenceRadius = 12f;
    public int explosionDamage = 40;
    /// <summary>However strong the load, its blast stops here, so one truck cannot erase the map (authored).</summary>
    public float explosionMaxRadius = 15f;
    /// <summary>Days before a settlement can sell the same fluid in bulk again (authored).</summary>
    public int bulkRestockDays = 15;
    public List<TankDamageOverlay> damageOverlays = new();
    /// <summary>The hose laid out while the tanker is set up.</summary>
    public GraphicDataOverlay? hosesOut;
    /// <summary>
    /// Pumps while packed (Framework 0.283.0; the owner's card of 25 Nov 2026, the shower trailer): a trailer whose set-up is something else
    /// (a tent) may pump while it stands packed, parked or on a hitch that has stopped, so it is filled without pitching anything.
    /// </summary>
    public bool pumpsPacked;
    /// <summary>
    /// Needs pump power (Framework 0.283.0; the owner's cards of 25 Nov 2026, every Pintle tank trailer): with no engine, its pump pushes only
    /// with the electric pump upgrade fitted and powered (a power point, a grid hook-up or the towing vehicle's battery). Without, it works by
    /// gravity: it can be filled, and emptied by a pump beside it, but it pushes nothing out by itself.
    /// </summary>
    public bool needsPumpPower;
    /// <summary>What the electric pump draws while it runs, in watts (authored: a one-horsepower transfer pump).</summary>
    public float electricPumpWatts = 750f;
    /// <summary>The reverse-osmosis kit's draw while it treats (Framework 0.318.0; agent's figure: the US Army's Lightweight Water Purifier runs
    /// on a 3 kW generator, and its manual gives no draw).</summary>
    public float treatmentWatts = 1500f;

    public CompProperties_PhobosTank() => compClass = typeof(CompPhobosTank);
}

[DefOf]
public static class TankDefOf
{
    public static VehicleStatDef Phobos_PumpRate = null!;
    public static VehicleStatDef Phobos_TankIntegrity = null!;
    public static VehicleStatDef Phobos_TankCapacity = null!;
    public static VehicleStatDef Phobos_RigControl = null!;
    /// <summary>Above zero while the electric pump upgrade is fitted (Framework 0.116.0, W3).</summary>
    public static VehicleStatDef Phobos_ElectricPump = null!;
    /// <summary>Litres an hour the reverse-osmosis kit treats; above zero while it is fitted (Framework 0.318.0).</summary>
    public static VehicleStatDef Phobos_WaterTreatment = null!;
    public static JobDef PhobosVehicleSystems_PurgeTank = null!;

    static TankDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(TankDefOf));
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;

namespace Phobos.VehicleSystems;

/// <summary>What the pump is told to do while the tanker is set up.</summary>
public enum TankPumpMode
{
    Hold,
    Load,
    Unload,
}

/// <summary>One division of a tank, with its own fluid. A tank without compartment upgrades has exactly one.</summary>
public class TankCompartment : IExposable
{
    const float EmptyBelow = 0.5f;

    public PhobosTankContentsDef? contents;
    /// <summary>What this empty compartment last held, until it is purged.</summary>
    public PhobosTankContentsDef? residue;
    public float amount;
    public float spoilHours;
    /// <summary>A number a port may keep about the load's quality (Dubs Bad Hygiene's contamination level).</summary>
    public int quality;
    /// <summary>Litres of this load the reverse-osmosis kit has passed through its membrane so far (Framework 0.318.0; WaterTreatment):
    /// once it reaches the amount, the load is clean.</summary>
    public float treated;
    /// <summary>
    /// What the load was made from (Framework 0.271.0; docs/development/vehicle-nutrient-paste.md, NP1): the game's own meal ingredients,
    /// taken from what it was drawn from and handed on to what it fills, so paste made from human meat never comes out clean. Every
    /// ingredient ever mixed in stays until the compartment is emptied, as in a vat. Empty for loads that have none.
    /// </summary>
    public List<ThingDef> ingredients = new();
    /// <summary>The amount is counted in today's units (Framework 0.632.0: a load carried as items, one item to one unit). False only while a
    /// compartment from an older save loads, until its amount is converted.</summary>
    bool countedInItems = true;

    public bool HasLoad => amount >= EmptyBelow;
    public float Kilograms => contents == null ? 0f : amount * contents.kilogramsPerUnit;

    /// <summary>The units of its load a compartment of this much of the tank's capacity holds.</summary>
    public float CapacityIn(float room) => contents?.UnitsIn(room) ?? room;

    /// <summary>The share of the tank's capacity its load fills.</summary>
    public float Room => contents?.RoomOf(amount) ?? amount;

    /// <summary>Adds what a load drawn in was made from.</summary>
    public void AddIngredients(IEnumerable<ThingDef>? more)
    {
        if (more == null) return;
        foreach (ThingDef def in more)
        {
            if (def != null && !ingredients.Contains(def)) ingredients.Add(def);
        }
    }

    /// <summary>Empties it, leaving what it held as residue to be purged.</summary>
    public void Clear()
    {
        if (contents != null) residue = contents;
        amount = 0f;
        spoilHours = 0f;
        quality = 0;
        treated = 0f;
        ingredients.Clear();
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref contents, "PhobosTankContents");
        Scribe_Defs.Look(ref residue, "PhobosTankResidue");
        Scribe_Values.Look(ref amount, "PhobosTankAmount");
        Scribe_Values.Look(ref spoilHours, "PhobosTankSpoilHours");
        Scribe_Values.Look(ref quality, "PhobosTankQuality");
        Scribe_Values.Look(ref treated, "PhobosTankTreated");
        Scribe_Collections.Look(ref ingredients, "PhobosTankIngredients", LookMode.Def);
        Scribe_Values.Look(ref countedInItems, "PhobosTankItemUnits", false);
        // A fluid whose mod has gone: a load of nothing would break the tank's menus.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && contents == null) amount = 0f;
        // A save from before Framework 0.632.0 counted a load carried as items in smaller units (thirty to a wastepack): converted once.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && !countedInItems)
        {
            if (contents != null) amount = TankRule.FromSavedUnits(amount, contents.savedUnitsPerUnit);
            countedInItems = true;
        }
        // A save from before ingredients were kept, or an ingredient whose mod has gone.
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            ingredients ??= new List<ThingDef>();
            ingredients.RemoveAll(def => def == null);
        }
    }
}

/// <summary>
/// A vehicle's bulk tank (docs/development/vehicle-bulk-tanker.md). Which tank is fitted, and how many compartments it has,
/// is read from the upgrade tree; each compartment's fluid and the tank's temperature and set-up state are saved here. One tank, one
/// temperature; the pump serves one compartment at a time, the selected one. Everything runs on the rare tick. Gizmos in TankGizmos read
/// this and call its service methods; nothing else changes it.
/// </summary>
public class CompPhobosTank : CompPhobosSetUp, IVehicleCarriedLoad
{
    const string DamageOverlayKey = "PhobosTankDamage";
    const float HoursPerRareTick = GenTicks.TickRareInterval / (float)GenDate.TicksPerHour;
    /// <summary>Degrees above its freezing point that a fresh load arrives at (authored).</summary>
    const float ArrivalMargin = 5f;
    /// <summary>How big a fire a self-igniting spill starts (authored).</summary>
    const float SpillFireSize = 0.6f;

    List<TankCompartment> compartments = new();
    int selected;
    /// <summary>The reverse-osmosis kit's switch (Framework 0.318.0; WaterTreatment), on unless the player turns it off.</summary>
    bool treatOn = true;

    public bool TreatOn
    {
        get => treatOn;
        set => treatOn = value;
    }

    /// <summary>The kit changed the load: its weight is worked out again.</summary>
    internal void AfterTreatment() => AfterLoadChange();

    float temperature = 21f;
    TankPumpMode mode = TankPumpMode.Hold;
    bool ventWarned;
    /// <summary>Whether a compartment leaked at the last look. Derived, never saved.</summary>
    bool leaking;
    bool registered;
    /// <summary>Which damage overlays are drawn now. Derived from part health, never saved.</summary>
    readonly DamageMarkSet damageShown = new();

    /// <summary>Why the pump last did nothing, for the inspect line. Derived, never saved.</summary>
    string? pumpStatus;

    /// <summary>Why the pump did nothing at its last look, in-world, or null while it moved a load or has not looked yet (a loop's drop-off reads it).</summary>
    public string? PumpStatus => pumpStatus;
    /// <summary>When the towing vehicle last ran this trailer's electric pump through its lead (TrailerPumpInTow). Derived, never saved.</summary>
    int poweredInTowTick = -TowWordLastsTicks - 1;
    /// <summary>Word from the towing vehicle holds for two of its looks, as a cold box's does.</summary>
    const int TowWordLastsTicks = 2 * GenTicks.TickRareInterval;

    public CompProperties_PhobosTank Props => (CompProperties_PhobosTank)props;
    public float Temperature => temperature;
    public TankPumpMode Mode => mode;
    public float Capacity => Vehicle.GetStatValue(TankDefOf.Phobos_TankCapacity);

    public IReadOnlyList<TankCompartment> Compartments
    {
        get
        {
            EnsureOne();
            return compartments;
        }
    }

    /// <summary>The compartment the pump and the contents button work on.</summary>
    TankCompartment Selected
    {
        get
        {
            EnsureOne();
            return compartments[Mathf.Clamp(selected, 0, compartments.Count - 1)];
        }
    }

    public int SelectedIndex => Mathf.Clamp(selected, 0, Mathf.Max(0, compartments.Count - 1));
    public PhobosTankContentsDef? Contents => Selected.contents;
    public float Amount => Selected.amount;
    /// <summary>The selected compartment's spoilage clock, in hours (fault-read 25 Nov 2026, B7): a port passes it on with the load.</summary>
    public float SpoilHours => Selected.spoilHours;
    /// <summary>What the selected compartment's load was made from (Framework 0.271.0, NP1): ports read it to pass it on, and add to it.</summary>
    public IReadOnlyList<ThingDef> Ingredients => Selected.ingredients;
    /// <summary>A port adds what a load it drew in was made from.</summary>
    public void AddIngredients(IEnumerable<ThingDef>? more) => Selected.AddIngredients(more);
    /// <summary>The share of the tank's capacity each compartment has. A load that takes more room a unit fits fewer units in it
    /// (Framework 0.632.0): ask <see cref="CapacityOf"/> or <see cref="CapacityFor"/> for a load's units.</summary>
    public float CompartmentCapacity => TankRule.CompartmentCapacity(Capacity, Compartments.Count);
    /// <summary>The units of its load a compartment holds when full.</summary>
    public float CapacityOf(TankCompartment compartment) => compartment.CapacityIn(CompartmentCapacity);
    /// <summary>The units of this load one compartment holds when full.</summary>
    public float CapacityFor(PhobosTankContentsDef fluid) => fluid.UnitsIn(CompartmentCapacity);
    public float Space => Mathf.Max(0f, CapacityOf(Selected) - Selected.amount);
    /// <summary>Room for more of this load in the selected compartment, counted in its own units, whether or not it is chosen there yet.</summary>
    public float SpaceFor(PhobosTankContentsDef fluid) => Mathf.Max(0f, CapacityFor(fluid) - Selected.amount);
    public bool HasLoad => Compartments.Any(c => c.HasLoad);
    public float LoadKilograms => Compartments.Sum(c => c.Kilograms);

    /// <summary>The tank's load as a carried load (Framework 0.182.0, CarriedLoads).</summary>
    public float CarriedKilograms => LoadKilograms;
    public bool NeedsPurge => Compartments.Any(NeedsPurging);
    public string ResidueLabels => Compartments.Where(NeedsPurging).Select(c => c.residue!.label).Distinct().ToCommaList();

    static bool NeedsPurging(TankCompartment compartment) => compartment.residue != null && !compartment.HasLoad;

    public int Quality
    {
        get => Selected.quality;
        set => Selected.quality = value;
    }

    public float WeightedLoad
    {
        get
        {
            TankFitting? fitting = Fitted;
            float capacity = fitting == null ? 0f : Capacity;
            return capacity <= 0f ? 0f : Compartments.Sum(c => c.Room) / capacity * fitting!.loadWeight;
        }
    }

    /// <summary>The tank the upgrade tree has fitted, or null. Read each time: a handful of keys, and the tree is the only authority.</summary>
    public TankFitting? Fitted
    {
        get
        {
            CompUpgradeTree? tree = Vehicle.CompUpgradeTree;
            foreach (TankFitting fitting in Props.fittings)
            {
                // A tank built in has no node: always fitted (Framework 0.111.0).
                if (string.IsNullOrEmpty(fitting.node)) return fitting;
                if (tree != null && Unlocked(tree, fitting.node)) return fitting;
            }
            return null;
        }
    }

    static bool Unlocked(CompUpgradeTree tree, string key) => VehicleUpgrades.Unlocked(tree, key);

    /// <summary>How many compartments the fitted tank has: by its upgrades, or its most if the player's setting makes them free.</summary>
    int WantedCompartments
    {
        get
        {
            TankFitting? fitting = Fitted;
            CompUpgradeTree? tree = Vehicle.CompUpgradeTree;
            if (fitting == null || tree == null) return 1;
            if (!VehicleSystemsMod.Settings.FlagOn("tankCompartmentsNeedUpgrades")) return Mathf.Max(1, fitting.maxCompartments);
            int count = 1;
            foreach (TankCompartmentNode entry in Props.compartmentNodes)
            {
                if (entry.compartments > count && Unlocked(tree, entry.node)) count = entry.compartments;
            }
            return Mathf.Clamp(count, 1, Mathf.Max(1, fitting.maxCompartments));
        }
    }

    float Outside
    {
        get
        {
            CompPhobosVehicleSystems? systems = Vehicle.GetComp<CompPhobosVehicleSystems>();
            if (systems != null) return systems.Ambient;
            return Vehicle.Spawned ? Vehicle.Position.GetTemperature(Vehicle.Map) : temperature;
        }
    }

    bool SelectedFrozen => Selected.HasLoad && Selected.contents != null && TankRule.Frozen(temperature, Selected.contents.freezesBelow);

    /// <summary>A fresh load arrives at the outside temperature, but what can freeze arrives liquid and cools in the tank.</summary>
    float ArrivalTemperature(PhobosTankContentsDef def, float outside) =>
        float.IsNaN(def.freezesBelow) ? outside : Mathf.Max(outside, def.freezesBelow + ArrivalMargin);

    /// <summary>The cells a hose or a coupling reaches: under the vehicle and all round it.</summary>
    public IEnumerable<IntVec3> ContactCells()
    {
        foreach (IntVec3 cell in Vehicle.OccupiedRect()) yield return cell;
        foreach (IntVec3 cell in Vehicle.SurroundingCells) yield return cell;
    }

    void EnsureOne()
    {
        if (compartments.Count == 0) compartments.Add(new TankCompartment());
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref compartments, "PhobosTankCompartments", LookMode.Deep);
        Scribe_Values.Look(ref selected, "PhobosTankSelected");
        Scribe_Values.Look(ref temperature, "PhobosTankTemperature", 21f);
        Scribe_Values.Look(ref mode, "PhobosTankMode", TankPumpMode.Hold);
        Scribe_Values.Look(ref treatOn, "PhobosTankTreatOn", true);
        compartments ??= new List<TankCompartment>();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        LongEventHandler.ExecuteWhenFinished(() =>
        {
            // A tanker left set up with no tank by an earlier version: there is nothing to pack up, and no button to do it with.
            if (deployed && Fitted == null)
            {
                deployed = false;
                mode = TankPumpMode.Hold;
            }
            if (deployed) ShowHoses(true);
            RedrawDamage();
        });
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // Leaving the map, for a caravan or a launch, takes the hoses in.
        ShowHoses(false);
        damageLaidCarried = false;
        deployed = false;
        this.mode = TankPumpMode.Hold;
        base.PostDeSpawn(map, mode);
    }

    /// <summary>
    /// Taken apart or wrecked on a map with a load aboard, the load comes out where she stood, as when a tank is taken off with a load in
    /// it (Framework 0.959.0: before, the whole load went without a trace or a word, since nothing here heard of her end). It is set down
    /// as its own item where it has one, and spills only as the last resort (<see cref="ComeOut"/>, Framework 0.960.0). Vehicle Framework
    /// calls this while she still stands on the map, and only <see cref="VehicleAccess.ModeOf"/> knows which end it is. Any other end (sold,
    /// flown off by her own faction) takes the load with her.
    /// </summary>
    public override void OnDestroy()
    {
        base.OnDestroy();
        if (!Vehicle.Spawned || !HasLoad) return;
        if (VehicleAccess.ModeOf(Vehicle, DestroyMode.Vanish) is not (DestroyMode.Deconstruct or DestroyMode.Refund or DestroyMode.KillFinalize)) return;
        LoadOut came = LoadOut.None;
        foreach (TankCompartment compartment in Compartments)
        {
            if (!compartment.HasLoad) continue;
            came |= ComeOut(compartment, compartment.amount);
            compartment.Clear();
        }
        TellCameOut(came, "PhobosVehicleSystems_TankLostSetDown".Translate(Vehicle.LabelShort.Named("VEHICLE")),
                "PhobosVehicleSystems_TankLostSpilled".Translate(Vehicle.LabelShort.Named("VEHICLE")));
    }

    /// <summary>The game's work bar while the pump runs (owner, 12 Nov 2026): the pumped compartment's fill, rising as it fills and
    /// falling as it empties. Not shown while the pump holds or waits on something; the inspect pane says what.</summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (!PumpReady || mode == TankPumpMode.Hold || pumpStatus != null || Fitted == null) return;
        float capacity = CapacityOf(Selected);
        if (capacity > 0f) Phobos.Framework.Interface.MapProgressBar.DrawOver(Vehicle, Amount / capacity);
    }

    public override void EventRegistration()
    {
        base.EventRegistration();
        if (registered) return;
        registered = true;
        Vehicle.AddEvent(VehicleEventDefOf.UpgradeRefundCompleted, OnTankRemoved);
        Vehicle.AddEvent(VehicleEventDefOf.UpgradeRefundCompleted, OnTreeChanged);
        Vehicle.AddEvent(VehicleEventDefOf.UpgradeCompleted, OnTreeChanged);
    }

    void OnTreeChanged()
    {
        SyncCompartments();
        SyncDamage();
    }

    /// <summary>Taking a tank off with a load in it puts the load out: Vehicle Framework has no way to refuse the job (agent's choice, 8 Nov
    /// 2026, instead of a Harmony patch). Since Framework 0.960.0 it is set down as its own item where it has one, and spills only as the
    /// last resort (<see cref="ComeOut"/>). A new tank starts clean.</summary>
    void OnTankRemoved()
    {
        if (Fitted != null) return;
        if (HasLoad)
        {
            LoadOut came = LoadOut.None;
            foreach (TankCompartment compartment in Compartments)
            {
                if (compartment.HasLoad) came |= ComeOut(compartment, compartment.amount);
            }
            TellCameOut(came, "PhobosVehicleSystems_TankRemovedSetDown".Translate(Vehicle.LabelShort.Named("VEHICLE")),
                "PhobosVehicleSystems_TankRemovedSpilled".Translate(Vehicle.LabelShort.Named("VEHICLE")));
        }
        compartments.Clear();
        selected = 0;
        // With no tank the gizmos go, Pack up among them: a tanker left set up could never move again.
        deployed = false;
        mode = TankPumpMode.Hold;
        ShowHoses(false);
        AfterLoadChange();
    }

    /// <summary>Makes the compartments match the tree and the player's setting. What no longer fits comes out (<see cref="ComeOut"/>), and the
    /// player is told, as when a tank is taken off with a load in it.</summary>
    void SyncCompartments()
    {
        EnsureOne();
        int wanted = WantedCompartments;
        while (compartments.Count < wanted) compartments.Add(new TankCompartment());
        bool lost = false;
        LoadOut came = LoadOut.None;
        for (int i = compartments.Count - 1; i >= wanted; i--)
        {
            TankCompartment extra = compartments[i];
            if (extra.HasLoad)
            {
                came |= ComeOut(extra, extra.amount);
                lost = true;
            }
            compartments.RemoveAt(i);
        }
        selected = Mathf.Clamp(selected, 0, compartments.Count - 1);
        SetOnlyContents();
        foreach (TankCompartment compartment in compartments)
        {
            float room = CapacityOf(compartment);
            if (room <= 0f || compartment.amount <= room + 0.5f) continue;
            came |= ComeOut(compartment, compartment.amount - room);
            compartment.amount = room;
            lost = true;
        }
        if (!lost) return;
        TellCameOut(came, "PhobosVehicleSystems_TankCompartmentsSetDown".Translate(Vehicle.LabelShort.Named("VEHICLE")),
                "PhobosVehicleSystems_TankCompartmentsSpilled".Translate(Vehicle.LabelShort.Named("VEHICLE")));
        AfterLoadChange();
    }

    /// <summary>A tank that may hold one fluid only (a bowser's) is always set to it, and the dregs of that same fluid need no purge: the player has nothing
    /// to choose and nothing to rinse out.</summary>
    void SetOnlyContents()
    {
        if (Fitted is not { onlyContents.Count: 1 } fitting) return;
        PhobosTankContentsDef only = fitting.onlyContents[0];
        foreach (TankCompartment compartment in compartments)
        {
            if (compartment.residue == only) compartment.residue = null;
            if (compartment.contents == null && compartment.residue == null) compartment.contents = only;
        }
    }

    protected override string DeployedSaveKey => "PhobosTankDeployed";

    protected override GraphicDataOverlay? SetUpLook => Props.hosesOut;

    protected override string SetUpRefusal => "PhobosVehicleSystems_TankSetUpRefusal".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override bool HeldBySetUp => TankRule.HoldsVehicle(deployed, Fitted != null);

    /// <summary>Whether the shell is sound enough to be filled, by the pump or by a bulk order.</summary>
    public bool ShellTakesLoad => TankRule.TakesLoad(Vehicle.GetStatValue(TankDefOf.Phobos_TankIntegrity), Props.integrityFloor);

    public override void CompTickRare()
    {
        base.CompTickRare();
        leaking = false;
        RareTank();
        MeterPump();
        SyncSounds();
    }

    /// <summary>The pump while it moves a load, and a leak while one runs (docs/development/sound-catalogue.md). Presentation only.</summary>
    void SyncSounds()
    {
        VehicleWorkSounds.Loop(Vehicle, "Pump", PumpReady && mode != TankPumpMode.Hold && pumpStatus == null);
        VehicleWorkSounds.Loop(Vehicle, "Leak", leaking);
    }

    void RareTank()
    {
        SyncDamage();
        SyncCompartments();
        TankFitting? fitting = Fitted;
        float outside = Outside;
        if (fitting == null || !HasLoad)
        {
            temperature = outside;
            ventWarned = false;
            if (fitting != null && PumpReady) Pump();
            return;
        }
        temperature = TankRule.NextTemperature(temperature, outside, HoursPerRareTick, fitting.hoursToOutside);
        if (Burst()) return;
        Leak();
        Vent(outside);
        Spoil(fitting);
        WaterTreatment.Step(this, PumpMeter is { PowerOn: true, PowerNet.HasActivePowerSource: true });
        if (PumpReady) Pump();
    }

    bool Burst()
    {
        VehicleComponent? shell = Vehicle.statHandler?.GetComponent(Props.shellPart);
        if (shell == null || shell.Health > 0f) return false;
        Rupture();
        return true;
    }

    /// <summary>The whole tank goes at once, whatever its compartments hold. Only what burns feeds the blast.</summary>
    void Rupture()
    {
        List<TankCompartment> loaded = Compartments.Where(c => c.HasLoad && c.contents != null).ToList();
        if (loaded.Count == 0) return;
        float burning = 0f;
        float factor = 1f;
        DamageDef? damage = null;
        foreach (TankCompartment compartment in loaded)
        {
            PhobosTankContentsDef fluid = compartment.contents!;
            SpillOnGround(fluid, compartment.amount);
            if (fluid.flammable)
            {
                // The blast follows the room the load fills, however it is counted (Framework 0.632.0).
                burning += compartment.Room;
                factor = Mathf.Max(factor, fluid.explosionRadiusFactor);
                damage ??= fluid.explosionDamage;
            }
        }
        string labels = loaded.Select(c => c.contents!.label).Distinct().ToCommaList();
        foreach (TankCompartment compartment in loaded) compartment.Clear();
        AfterLoadChange();
        if (Vehicle.Spawned && burning > 0f && VehicleSystemsMod.Settings.FlagOn("tankExplosions"))
        {
            float radius = TankRule.ExplosionRadius(burning, Props.explosionReferenceUnits, Props.explosionReferenceRadius, factor, Props.explosionMaxRadius);
            if (radius > 0.5f) GenExplosion.DoExplosion(Vehicle.Position, Vehicle.Map, radius, damage ?? DamageDefOf.Flame, Vehicle, Props.explosionDamage);
        }
        Tell("PhobosVehicleSystems_TankBurst".Translate(Vehicle.LabelShort.Named("VEHICLE"), labels.Named("CONTENTS")), MessageTypeDefOf.NegativeEvent);
    }

    void Leak()
    {
        float integrity = Vehicle.GetStatValue(TankDefOf.Phobos_TankIntegrity);
        foreach (TankCompartment compartment in Compartments)
        {
            if (!compartment.HasLoad) continue;
            float lost = TankRule.Leaked(CapacityOf(compartment), integrity, Props.leakFractionPerHour, HoursPerRareTick, compartment.amount);
            if (lost <= 0f) continue;
            leaking = true;
            compartment.amount -= lost;
            SpillOnGround(compartment.contents, lost);
            if (!compartment.HasLoad) compartment.Clear();
            AfterLoadChange();
        }
    }

    /// <summary>A relief valve opens in a fire or extreme heat and vents the load; one too damaged to open lets the vessel burst.</summary>
    void Vent(float outside)
    {
        foreach (TankCompartment compartment in Compartments)
        {
            PhobosTankContentsDef? fluid = compartment.contents;
            if (!compartment.HasLoad || fluid is not { Vents: true }) continue;
            if (outside < fluid.ventsAbove && !Phobos.Framework.Environment.AttachedFires.OnFire(Vehicle))
            {
                ventWarned = false;
                continue;
            }
            VehicleComponent? valve = Vehicle.statHandler?.GetComponent(Props.valvePart);
            if (valve != null && valve.Efficiency < Props.controlFloor)
            {
                Rupture();
                return;
            }
            compartment.amount = Mathf.Max(0f, compartment.amount - CapacityOf(compartment) * Props.ventFractionPerHour * HoursPerRareTick);
            if (!compartment.HasLoad) compartment.Clear();
            AfterLoadChange();
            if (!ventWarned)
            {
                ventWarned = true;
                VehicleWorkSounds.Play(Vehicle, "Relief");
                Tell("PhobosVehicleSystems_TankVenting".Translate(Vehicle.LabelShort.Named("VEHICLE"), fluid.label.Named("CONTENTS")), MessageTypeDefOf.NegativeEvent);
            }
        }
    }

    void Spoil(TankFitting fitting)
    {
        foreach (TankCompartment compartment in Compartments)
        {
            PhobosTankContentsDef? fluid = compartment.contents;
            if (!compartment.HasLoad || fluid == null || fluid.spoilsAfterDays <= 0f) continue;
            compartment.spoilHours = TankRule.NextSpoilHours(compartment.spoilHours, temperature, HoursPerRareTick, fitting.spoilRate);
            if (!TankRule.Spoiled(compartment.spoilHours, fluid.spoilsAfterDays)) continue;
            // Seen in play (Framework 0.301.0, row 452): a tank's load spoiled, lagged (a slower rate) or plain.
            string lagging = fitting.spoilRate < 1f ? "lagged" : "plain";
            if (Seen.Wants("vehicles.tank-spoiled", Vehicle, lagging))
                Seen.Note("vehicles.tank-spoiled", Vehicle, fluid.defName, lagging, new[] { new KeyValuePair<string, double>("rate", fitting.spoilRate) });
            Tell("PhobosVehicleSystems_TankSpoiled".Translate(Vehicle.LabelShort.Named("VEHICLE"), fluid.label.Named("CONTENTS"), fluid.spoilWord.Named("SPOILED")), MessageTypeDefOf.NegativeEvent);
            Pollute(fluid, compartment.amount);
            compartment.Clear();
            AfterLoadChange();
        }
    }

    /// <summary>Why the pump cannot run now, in-world, or null. The gizmos and the inspect line show it.</summary>
    public string? PumpBlocked()
    {
        if (SelectedFrozen) return "PhobosVehicleSystems_TankFrozen".Translate(Selected.contents!.label.Named("CONTENTS")).Resolve();
        if (Vehicle.GetStatValue(TankDefOf.Phobos_RigControl) < Props.controlFloor) return "PhobosVehicleSystems_TankControlsDamaged".Translate().Resolve();
        if (PumpShare() < Props.pumpFloor) return "PhobosVehicleSystems_TankPumpDamaged".Translate().Resolve();
        return null;
    }

    // ---- The pump's power (Framework 0.116.0; owner, 17 Nov 2026: engine-driven, with an electric pump as an upgrade) ----

    /// <summary>The electric pump's feed: its battery load.</summary>
    static readonly FeedSpec ElectricPumpFeed = new() { load = "tankPump" };

    /// <summary>Whether the electric pump upgrade is fitted. Without it the pump runs off the engine, as it always has.</summary>
    public bool ElectricPump => Vehicle.GetStatValue(TankDefOf.Phobos_ElectricPump) > 0.5f;

    /// <summary>The engine-driven pump stops when the engine does; the electric one does not, and runs on the battery instead.</summary>
    protected override bool NeedsEngineNow => !ElectricPump;

    /// <summary>Set up, pumping in or out, and not stalled: when the electric pump draws on the battery.</summary>
    public bool PumpWorking => PumpReady && mode != TankPumpMode.Hold && !stalled;

    // ---- Pumping while packed, and a trailer's electric pump (Framework 0.283.0; the owner's cards of 25 Nov 2026) ----

    /// <summary>
    /// Whether it may pump though packed: a trailer whose Def lets it (the shower trailer), standing still, unhitched or on a hitch whose
    /// towing vehicle has stopped.
    /// </summary>
    public bool PumpsPackedNow =>
        Props.pumpsPacked && !deployed && Fitted != null && Vehicle.Spawned && !StillMoving
        && !(Hitches.Towing(Vehicle) is { } towedBy && towedBy.Vehicle.vehiclePather is { Moving: true });

    /// <summary>Set up, or standing packed where its Def lets it pump.</summary>
    public bool PumpReady => deployed || PumpsPackedNow;

    /// <summary>Whether the pump buttons are offered: set up, or a trailer that pumps packed and stands on the map.</summary>
    public bool OffersPumpModes => deployed || (Props.pumpsPacked && Fitted != null && Vehicle.Spawned);

    /// <summary>
    /// Whether its pump had something to push at the last look: a load out to plumbing, a vehicle or a building, or a transfer with a tank
    /// beside it that has no pump of its own. Loading by gravity, a full or empty tank, or nowhere taking the load asks nothing (fault-read
    /// 25 Nov 2026, B1). Derived, never saved.
    /// </summary>
    bool pushWanted;

    /// <summary>Whether its electric pump asks for power now: fitted on a trailer that needs it, and with something to push.</summary>
    public bool PumpWantsPower => Props.needsPumpPower && ElectricPump && PumpReady && mode != TankPumpMode.Hold && !stalled && pushWanted;

    /// <summary>What the trailer's electric pump draws through a lead now, in watts: its own figure while it asks for power.</summary>
    public float PumpWattsWanted => PumpWantsPower ? Props.electricPumpWatts : 0f;

    /// <summary>The towing vehicle runs the pump through the trailer's lead now (TrailerPumpInTow.Power).</summary>
    internal void PoweredInTow(int tick) => poweredInTowTick = tick;

    bool PoweredInTowNow
    {
        get
        {
            int since = Find.TickManager.TicksGame - poweredInTowTick;
            return since >= 0 && since <= TowWordLastsTicks && Hitches.Towing(Vehicle) != null;
        }
    }

    /// <summary>The grid hook-up beneath a parked trailer (VehicleConduits), when it has one.</summary>
    CompPowerTrader? PumpMeter => Props.needsPumpPower && Vehicle.GetComp<CompPhobosTrailer>() is { } trailer ? VehicleConduits.Meter(trailer) : null;

    /// <summary>
    /// Where the electric pump's power comes from now: the power point of what it has set out, the grid through the hook-up beneath it, or
    /// the towing vehicle's battery through its lead. Null with none.
    /// </summary>
    public TrailerPumpPower PumpPowerSource
    {
        get
        {
            if (Vehicle.GetComp<CompPhobosSetOut>() is { Powered: true }) return TrailerPumpPower.PowerPoint;
            if (PumpMeter is { PowerOn: true, PowerNet.HasActivePowerSource: true }) return TrailerPumpPower.Grid;
            if (PoweredInTowNow) return TrailerPumpPower.TowingVehicle;
            return TrailerPumpPower.None;
        }
    }

    /// <summary>Whether the pump can push its load out now: always for a truck's tank; for a trailer, its electric pump fitted and powered.</summary>
    public bool PumpPushes =>
        TankRule.Pushes(Props.needsPumpPower, ElectricPump, Props.needsPumpPower && ElectricPump && PumpPowerSource != TrailerPumpPower.None);

    /// <summary>
    /// Asks the grid hook-up for the pump's draw while it runs on it, and nothing otherwise, so the grid pays for what it gives. While a
    /// set-out power point is wired, the point carries it instead (CompPhobosSetOut counts this as one of its loads).
    /// </summary>
    void MeterPump()
    {
        if (PumpMeter is not { } meter) return;
        bool onPoint = Vehicle.GetComp<CompPhobosSetOut>() is { Powered: true };
        // Framework 0.318.0: the reverse-osmosis kit of a parked trailer draws on the same hook-up, so the meter carries both.
        meter.PowerOutput = -((PumpWantsPower && !onPoint ? Props.electricPumpWatts : 0f) + WaterTreatment.GridWatts(this));
    }

    /// <summary>Why the trailer's pump cannot push now, for the inspect line: no electric pump, or no power for it.</summary>
    string NoPushLine => ElectricPump
        ? "PhobosTank_PumpNoPower".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve()
        : "PhobosTank_PumpGravityOnly".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    /// <summary>Why the electric pump cannot run on the battery now (the engine off and the battery flat), or null.</summary>
    string? BatteryPumpRefusal()
    {
        // A trailer's electric pump runs on a lead, never a battery of its own (Framework 0.283.0): its power is PumpPowerSource's.
        if (!ElectricPump || Props.needsPumpPower) return null;
        CompPhobosVehicleSystems? systems = Vehicle.GetComp<CompPhobosVehicleSystems>();
        if (systems == null || systems.EngineRunning) return null;
        return Feeds.Refusal(systems, ElectricPumpFeed, "PhobosVehicleSystems_TankPumpName".Translate().Resolve());
    }

    float PumpShare()
    {
        float design = Vehicle.VehicleDef.GetStatValueAbstract(TankDefOf.Phobos_PumpRate);
        return design <= 0f ? 0f : Vehicle.GetStatValue(TankDefOf.Phobos_PumpRate) / design;
    }

    float ThickFactor(PhobosTankContentsDef fluid)
    {
        if (fluid.thickensOnlyWithSetting != null && !VehicleSystemsMod.Settings.FlagOn(fluid.thickensOnlyWithSetting)) return 1f;
        return TankRule.PumpFactor(temperature, fluid.thickensBelow, fluid.thickestAt, fluid.thickFloor);
    }

    // ---- One tank into another (Framework 0.111.0; docs/development/vehicle-trailers.md, Q3 and Q4) ----

    /// <summary>What it is giving to another tank, for the inspect line. Derived, never saved.</summary>
    string? transferStatus;

    /// <summary>Whether this tank is set up (or pumping packed), pumping out, and has this fluid in its selected compartment to give.</summary>
    bool GivesNow(PhobosTankContentsDef fluid) =>
        PumpReady && mode == TankPumpMode.Unload && !stalled && Selected.contents == fluid && Selected.HasLoad && PumpBlocked() == null;

    /// <summary>Whether this tank is set up (or pumping packed), pumping in, set to this fluid, with room and a sound shell.</summary>
    bool TakesNow(PhobosTankContentsDef fluid) =>
        PumpReady && mode == TankPumpMode.Load && !stalled && Selected.contents == fluid && Space > 0.5f && ShellTakesLoad && PumpBlocked() == null;

    /// <summary>The same side's other vehicles within a hose's reach of this one, centre to centre (Framework 0.399.0: one loop for the tank's
    /// neighbours, refuelling and drill rigs, from the sweep). The fire tank measures to an aircraft's nearest cell instead, on purpose.</summary>
    public static IEnumerable<VehiclePawn> WithinHose(VehiclePawn self, float reach)
    {
        if (!self.Spawned) yield break;
        foreach (VehiclePawn other in MapVehicles.Of(self.Map, self.Faction))
            if (other != self && other.Position.DistanceTo(self.Position) <= reach) yield return other;
    }

    /// <summary>The player's other tanks within reach of the hose.</summary>
    IEnumerable<CompPhobosTank> TanksBeside()
    {
        foreach (VehiclePawn other in WithinHose(Vehicle, Props.hoseReach))
            if (other.GetComp<CompPhobosTank>() is { } tank) yield return tank;
    }

    // Framework 0.283.0: a load passes between two tanks only with a pump on one side (TankRule.Transfers); two trailers by gravity alone move nothing.
    CompPhobosTank? GiverBeside(PhobosTankContentsDef fluid) =>
        TanksBeside().FirstOrDefault(tank => tank.GivesNow(fluid) && TankRule.Transfers(tank.PumpPushes, PumpPushes));

    CompPhobosTank? LoaderBeside(PhobosTankContentsDef fluid) =>
        TanksBeside().FirstOrDefault(tank => tank.TakesNow(fluid) && TankRule.Transfers(PumpPushes, tank.PumpPushes));

    /// <summary>Gives up to <paramref name="most"/> of its selected compartment to another tank's compartment, which the caller then adds to; returns what
    /// moved. The worse water of the two is kept (Dubs Bad Hygiene's contamination).</summary>
    float GiveTo(TankCompartment into, float most) => Give(Selected, into, most);

    float Give(TankCompartment from, TankCompartment into, float most)
    {
        float moved = Mathf.Min(most, from.amount);
        if (moved <= 0f) return 0f;
        from.amount -= moved;
        into.quality = Mathf.Max(into.quality, from.quality);
        // Its age goes with it: the older of the two loads sets the clock (fault-read 25 Nov 2026, B7), so pumping food across never freshens it.
        into.spoilHours = into.HasLoad ? Mathf.Max(into.spoilHours, from.spoilHours) : from.spoilHours;
        // What it was made from goes with it (Framework 0.271.0, NP1).
        into.AddIngredients(from.ingredients);
        if (!from.HasLoad) from.Clear();
        AfterLoadChange();
        return moved;
    }

    void Pump()
    {
        pumpStatus = null;
        transferStatus = null;
        pushWanted = false;
        TankCompartment compartment = Selected;
        PhobosTankContentsDef? fluid = compartment.contents;
        if (mode == TankPumpMode.Hold) return;
        // The pump runs off the engine: stopped under it, the pump stops until someone aboard starts it again (Framework 0.106.1).
        if (stalled)
        {
            pumpStatus = StalledLine;
            return;
        }
        if (fluid == null)
        {
            pumpStatus = "PhobosVehicleSystems_TankNoContents".Translate().Resolve();
            return;
        }
        pumpStatus = PumpBlocked();
        if (pumpStatus != null) return;
        // The electric pump with the engine off runs on the battery, and waits while it is flat (Framework 0.116.0, W3).
        pumpStatus = BatteryPumpRefusal();
        if (pumpStatus != null) return;
        if (ElectricPump && !Props.needsPumpPower && Vehicle.GetComp<CompPhobosVehicleSystems>() is { EngineRunning: false }) Seen.Note("vehicles.tank-pump-on-battery", Vehicle);
        // The pump moves the tank's capacity: a load that takes more room a unit moves fewer units an hour (Framework 0.632.0).
        float rate = fluid.UnitsIn(Vehicle.GetStatValue(TankDefOf.Phobos_PumpRate));
        if (mode == TankPumpMode.Load)
        {
            if (!ShellTakesLoad)
            {
                pumpStatus = "PhobosVehicleSystems_TankHoled".Translate().Resolve();
                return;
            }
            float most = TankRule.Moved(rate, HoursPerRareTick, ThickFactor(fluid), float.MaxValue, Space);
            if (most <= 0f)
            {
                pumpStatus = "PhobosVehicleSystems_TankFull".Translate().Resolve();
                return;
            }
            bool tankWasEmpty = !HasLoad;
            // A tank beside it giving with no pump of its own is drawn by this one's (fault-read 25 Nov 2026, B1): that wants power.
            if (Props.needsPumpPower && TanksBeside().Any(tank => tank.GivesNow(fluid) && !tank.PumpPushes)) pushWanted = true;
            // Another tank beside it, set up and pumping out the same, comes first (Framework 0.111.0): the tanker fills a bowser, or a bowser a tanker.
            float moved = GiverBeside(fluid) is { } giver ? giver.GiveTo(compartment, most) : RunPorts(fluid, most, load: true);
            if (moved <= 0f) return;
            // Seen in play (Framework 0.301.0, row 105): a bowser (a tank set up by hand) loading, then unloading below.
            if (Seen.Wants("vehicles.bowser-transfer", Vehicle, "load") && SetUpByHand) Seen.Note("vehicles.bowser-transfer", Vehicle, fluid.defName, "load");
            if (!deployed && Seen.Wants("trailers.packed-pump", Vehicle)) Seen.Note("trailers.packed-pump", Vehicle, moved.ToString("0") + " " + fluid.defName);
            if (tankWasEmpty) temperature = ArrivalTemperature(fluid, Outside);
            compartment.residue = null;
            compartment.amount += moved;
            AfterLoadChange();
            return;
        }
        if (!compartment.HasLoad)
        {
            pumpStatus = "PhobosVehicleSystems_TankEmpty".Translate().Resolve();
            return;
        }
        // A tank beside it taking with no pump of its own is filled by this one's (fault-read 25 Nov 2026, B1): that wants power.
        if (Props.needsPumpPower && TanksBeside().Any(tank => tank.TakesNow(fluid) && !tank.PumpPushes)) pushWanted = true;
        // A tank beside it set up to take the same draws from this one on its own round; this one gives nothing else meanwhile.
        if (LoaderBeside(fluid) is { } loader)
        {
            // Seen in play (Framework 0.295.0, row 106): a tank beside it drawing from this one, tank to tank.
            Seen.Note("vehicles.tank-to-tank", Vehicle, loader.Vehicle.LabelShort);
            transferStatus = "PhobosTank_InspectGivingTo".Translate(loader.Vehicle.LabelShort.Named("OTHER")).Resolve();
            return;
        }
        // Pushing out to plumbing, a vehicle or a building wants the pump's power.
        pushWanted = true;
        // A trailer with no powered pump pushes nothing out by itself (Framework 0.283.0): it is emptied only by a pump beside it, above.
        if (!PumpPushes)
        {
            pumpStatus = NoPushLine;
            return;
        }
        if (Props.needsPumpPower && Seen.Wants("trailers.electric-pump", Vehicle))
        {
            Seen.Note("trailers.electric-pump", Vehicle, PumpPowerSource.ToString(), PumpPowerSource.ToString());
        }
        float given = RunPorts(fluid, TankRule.Moved(rate, HoursPerRareTick, ThickFactor(fluid), compartment.amount, float.MaxValue), load: false);
        // Nowhere took the load: the pump stands idle and asks for nothing until the next look.
        if (given <= 0f)
        {
            pushWanted = false;
            return;
        }
        compartment.amount = Mathf.Max(0f, compartment.amount - given);
        if (Seen.Wants("vehicles.bowser-transfer", Vehicle, "unload") && SetUpByHand) Seen.Note("vehicles.bowser-transfer", Vehicle, fluid.defName, "unload");
        if (!compartment.HasLoad) compartment.Clear();
        AfterLoadChange();
    }

    float RunPorts(PhobosTankContentsDef fluid, float most, bool load)
    {
        string? reason = null;
        foreach (TankPort port in fluid.ports)
        {
            float moved = load ? port.Draw(this, most, out string? why) : port.Give(this, most, out why);
            if (moved > 0f)
            {
                pumpStatus = null;
                return moved;
            }
            reason ??= why;
        }
        pumpStatus = reason ?? "PhobosVehicleSystems_TankNothingToPump".Translate().Resolve();
        return 0f;
    }

    void AfterLoadChange() => Vehicle.GetComp<CompPhobosVehicleSystems>()?.Powertrain?.MarkMassDirty();

    // ---- Food from the tank on the road (Framework 0.271.0; docs/development/vehicle-nutrient-paste.md, NP2) ----

    /// <summary>The item a compartment's load is eaten as: the item its item port sets down, when that is food a person may eat for nutrition
    /// (nutrient paste's paste meal; not beer or wort). Null for any other load.</summary>
    static (ThingDef item, float units)? EdibleItemOf(TankCompartment compartment) =>
        compartment is { contents.EdibleItem: { } edible, HasLoad: true } && compartment.amount >= edible.units ? edible : null;

    /// <summary>The meals each compartment could still make, for a caravan's days of food.</summary>
    public IEnumerable<ThingDefCount> EdibleMeals()
    {
        foreach (TankCompartment compartment in Compartments)
        {
            if (EdibleItemOf(compartment) is not { } edible) continue;
            int meals = Mathf.FloorToInt(compartment.amount / edible.units);
            if (meals > 0) yield return new ThingDefCount(edible.item, meals);
        }
    }

    /// <summary>
    /// Draws one meal from the first compartment that can make one a person may eat, carrying what the load was made from, and returns it
    /// unplaced (null with none). The caller hands it to the game's own eating.
    /// </summary>
    public Thing? TakeMeal(Pawn forPawn)
    {
        foreach (TankCompartment compartment in Compartments)
        {
            if (EdibleItemOf(compartment) is not { } edible) continue;
            Thing meal = ThingMaker.MakeThing(edible.item);
            if (meal.TryGetComp<CompIngredients>() is { } made)
            {
                foreach (ThingDef ingredient in compartment.ingredients) made.RegisterIngredient(ingredient);
            }
            if (!RimWorld.Planet.CaravanPawnsNeedsUtility.CanEatForNutritionNow(meal, forPawn))
            {
                meal.Destroy();
                continue;
            }
            compartment.amount -= edible.units;
            if (!compartment.HasLoad) compartment.Clear();
            AfterLoadChange();
            return meal;
        }
        return null;
    }

    /// <summary>How a load came out of a tank that ended under it: set down as items, spilled, or some of each.</summary>
    [System.Flags]
    enum LoadOut
    {
        None = 0,
        SetDown = 1,
        Spilled = 2,
    }

    /// <summary>
    /// Puts out a load whose tank is ending while the vehicle is not being shot at: she is taken apart or wrecked, her tank is taken
    /// off, or a compartment goes (Framework 0.960.0; the owner's answer to card tank-taken-apart, 29 Dec 2026: "If it's chemfuel, then
    /// it should 'spill out' as chemfuel itself, not the puddles ... The puddles, etc. are a last resort"). Where the load has an item
    /// (<see cref="PhobosTankContentsDef.ItemForm"/>) whole items are set down beside her, carrying what the load was made from; less
    /// than one item is let go, as the pump lets its dregs go. A load with no item, and whatever finds no ground to lie on, spills as
    /// before. A leak, a hit, an open valve and a burst are damage and still spill (<see cref="SpillOnGround"/>). That taking a tank off
    /// and losing a compartment follow the same rule is the agent's reading of that answer, for the owner to revise.
    /// </summary>
    LoadOut ComeOut(TankCompartment compartment, float units)
    {
        PhobosTankContentsDef? fluid = compartment.contents;
        if (fluid == null || !Vehicle.Spawned || units <= 0f) return LoadOut.None;
        if (fluid.ItemForm is not { } form)
        {
            SpillOnGround(fluid, units);
            return LoadOut.Spilled;
        }
        Map map = Vehicle.Map;
        int wanted = TankRule.ItemsSetDown(units, form.units);
        int down = 0;
        while (down < wanted)
        {
            Thing stack = ThingMaker.MakeThing(form.item);
            int count = Mathf.Min(wanted - down, form.item.stackLimit);
            stack.stackCount = count;
            if (stack.TryGetComp<CompIngredients>() is { } made)
            {
                foreach (ThingDef ingredient in compartment.ingredients) made.RegisterIngredient(ingredient);
            }
            if (GenPlace.TryPlaceThing(stack, Vehicle.Position, map, ThingPlaceMode.Near))
            {
                down += count;
                continue;
            }
            // No ground for all of it: part of the stack may have joined stacks already lying there.
            if (!stack.Destroyed)
            {
                down += count - stack.stackCount;
                if (!stack.Spawned) stack.Destroy();
            }
            else down += count;
            break;
        }
        LoadOut came = down > 0 ? LoadOut.SetDown : LoadOut.None;
        if (down < wanted)
        {
            SpillOnGround(fluid, (wanted - down) * form.units);
            came |= LoadOut.Spilled;
        }
        return came;
    }

    /// <summary>Says how a load came out: one message when it was set down, one when any of it spilled.</summary>
    void TellCameOut(LoadOut came, string setDown, string spilled)
    {
        if ((came & LoadOut.SetDown) != 0) Tell(setDown, MessageTypeDefOf.NeutralEvent);
        if ((came & LoadOut.Spilled) != 0) Tell(spilled, MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>What a spill leaves: the load's puddles, its fire where it lights by itself, and its pollution. For a load lost to damage,
    /// and the last resort for one whose tank ends under it (<see cref="ComeOut"/>).</summary>
    void SpillOnGround(PhobosTankContentsDef? fluid, float units)
    {
        if (fluid == null || !Vehicle.Spawned || units <= 0f) return;
        if (fluid.spillFilth != null)
        {
            int count = Mathf.Clamp(Mathf.CeilToInt(fluid.RoomOf(units) / 100f), 1, 6);
            FilthMaker.TryMakeFilth(Vehicle.Position, Vehicle.Map, fluid.spillFilth, count);
        }
        if (fluid.ignitesWhenSpilled) FireUtility.TryStartFireIn(Vehicle.Position, Vehicle.Map, SpillFireSize, Vehicle);
        Pollute(fluid, units);
    }

    void Pollute(PhobosTankContentsDef fluid, float units)
    {
        if (fluid.pollutionCellsPerUnit <= 0f || !Vehicle.Spawned || !ModsConfig.BiotechActive) return;
        int cells = GenMath.RoundRandom(units * fluid.pollutionCellsPerUnit);
        if (cells > 0) PollutionUtility.GrowPollutionAt(Vehicle.Position, Vehicle.Map, cells);
    }

    void Tell(string text, MessageTypeDef type) => VehicleNotices.Tell(Vehicle, text, type);

    // ---- Services the gizmos and the purge job call. ----

    /// <summary>A hit strikes one compartment that holds something. If that load can detonate, the whole tank may go.</summary>
    public void ShellHit(float units)
    {
        if (units <= 0f) return;
        if (!Compartments.Where(c => c.HasLoad).TryRandomElement(out TankCompartment struck)) return;
        if (struck.contents is { detonatesOnHit: > 0f } && VehicleSystemsMod.Settings.FlagOn("tankExplosions") && Rand.Chance(struck.contents.detonatesOnHit))
        {
            Rupture();
            return;
        }
        // A hit throws out a share of the tank's capacity, counted in the load's own units (Framework 0.632.0).
        float lost = Mathf.Min(struck.contents?.UnitsIn(units) ?? units, struck.amount);
        struck.amount -= lost;
        SpillOnGround(struck.contents, lost);
        if (!struck.HasLoad) struck.Clear();
        AfterLoadChange();
    }

    /// <summary>The fluids this tank could be set to hold; CannotHold explains why not, when not.</summary>
    public IEnumerable<PhobosTankContentsDef> ContentsChoices()
    {
        TankFitting? fitting = Fitted;
        if (fitting == null) return Enumerable.Empty<PhobosTankContentsDef>();
        return DefDatabase<PhobosTankContentsDef>.AllDefsListForReading.Where(def =>
            def.phase == fitting.phase && (fitting.onlyContents.Count == 0 || fitting.onlyContents.Contains(def)));
    }

    /// <summary>Why the selected compartment cannot be set to this, or null.</summary>
    public string? CannotHold(PhobosTankContentsDef def) => CannotHold(Selected, def);

    string? CannotHold(TankCompartment compartment, PhobosTankContentsDef def)
    {
        if (compartment.HasLoad) return "PhobosVehicleSystems_TankDrainFirst".Translate(compartment.contents!.label.Named("CONTENTS")).Resolve();
        if (compartment.residue != null && compartment.residue != def) return "PhobosVehicleSystems_TankPurgeFirst".Translate(compartment.residue.label.Named("CONTENTS")).Resolve();
        foreach (TankCompartment other in Compartments)
        {
            if (other == compartment) continue;
            PhobosTankContentsDef? neighbour = other.contents ?? other.residue;
            if (neighbour != null && neighbour.IsFood != def.IsFood)
            {
                return "PhobosVehicleSystems_TankFoodApart".Translate(def.label.Named("CONTENTS"), neighbour.label.Named("OTHER")).Resolve();
            }
        }
        return null;
    }

    // ---- Tank to tank by a friendly town's pump (Framework 0.404.0; docs/development/town-help-by-radio.md, TH4) ----

    /// <summary>The compartments this fluid could be pumped into: those part filled with it, then the empty ones that may hold it.</summary>
    IEnumerable<TankCompartment> TakersOf(PhobosTankContentsDef fluid) =>
        Compartments.Where(c => c.HasLoad && c.contents == fluid).Concat(Compartments.Where(c => !c.HasLoad && CannotHold(c, fluid) == null));

    /// <summary>How much more of this fluid the tank has room for, over every compartment that may take it.</summary>
    public float RoomFor(PhobosTankContentsDef fluid)
    {
        float each = CapacityFor(fluid);
        return TakersOf(fluid).Sum(c => Mathf.Max(0f, each - c.amount));
    }

    /// <summary>Why this fluid cannot be pumped into the tank now, in-world, or null.</summary>
    public string? TakeRefusal(PhobosTankContentsDef fluid)
    {
        if (!ContentsChoices().Contains(fluid)) return "PhobosTownHelp_WhyTankKind".Translate(Vehicle.LabelShort.Named("VEHICLE"), fluid.label.Named("FLUID")).Resolve();
        if (!ShellTakesLoad) return "PhobosVehicleSystems_TankHoled".Translate().Resolve();
        if (RoomFor(fluid) >= 1f) return null;
        return Compartments.Where(c => !c.HasLoad).Select(c => CannotHold(c, fluid)).FirstOrDefault(why => why != null) ?? "PhobosVehicleSystems_TankFull".Translate().Resolve();
    }

    /// <summary>Pumps up to this much of a fluid out of another tank into this one, as far as it fits, as two tanks side by side pass it: its quality,
    /// age and ingredients go with it. Returns what moved.</summary>
    public float PumpFrom(CompPhobosTank source, PhobosTankContentsDef fluid, float most)
    {
        if (source == this || TakeRefusal(fluid) != null) return 0f;
        float each = CapacityFor(fluid), total = 0f;
        foreach (TankCompartment into in TakersOf(fluid).ToList())
        {
            // An empty one may no longer take it once another has been filled beside it.
            if (!into.HasLoad && CannotHold(into, fluid) != null) continue;
            foreach (TankCompartment from in source.Compartments.Where(c => c.contents == fluid && c.HasLoad).ToList())
            {
                float want = Mathf.Min(most - total, Mathf.Max(0f, each - into.amount));
                bool tankWasEmpty = !HasLoad;
                float moved = source.Give(from, into, want);
                if (moved <= 0f) continue;
                if (tankWasEmpty) temperature = source.temperature;
                into.contents = fluid;
                into.residue = null;
                into.amount += moved;
                total += moved;
            }
        }
        if (total > 0f) AfterLoadChange();
        return total;
    }

    public void ChooseContents(PhobosTankContentsDef def)
    {
        string? refused = CannotHold(def);
        if (refused != null)
        {
            Tell(refused, MessageTypeDefOf.RejectInput);
            return;
        }
        Selected.contents = def;
        Tell("PhobosVehicleSystems_TankContentsSet".Translate(Vehicle.LabelShort.Named("VEHICLE"), def.label.Named("CONTENTS")), MessageTypeDefOf.SilentInput);
        // What it carries decides which pipes a trailer lays beneath it; a truck's systems look on their own round.
        Vehicle.GetComp<CompPhobosTrailer>()?.LookAtPipes();
    }

    /// <summary>Moves the pump and the contents button on to the next compartment.</summary>
    public void SelectNextCompartment(bool quietly = false)
    {
        selected = (SelectedIndex + 1) % Compartments.Count;
        pumpStatus = null;
        if (!quietly) Tell("PhobosVehicleSystems_TankCompartmentSelected".Translate(Vehicle.LabelShort.Named("VEHICLE"), (selected + 1).Named("INDEX")), MessageTypeDefOf.SilentInput);
    }

    /// <summary>Whether the selected compartment already holds fluid that more of the same can join.</summary>
    public bool CanTopUp => Selected.HasLoad;

    /// <summary>Fills the selected compartment with a purchase. BulkOrders has already checked and taken payment.</summary>
    public void ReceiveBulk(PhobosTankContentsDef fluid, float units)
    {
        TankCompartment compartment = Selected;
        if (!HasLoad) temperature = ArrivalTemperature(fluid, Outside);
        compartment.contents = fluid;
        compartment.residue = null;
        compartment.amount += units;
        AfterLoadChange();
    }

    /// <summary>Empties this much of the selected compartment into a sale (Framework 0.401.0). BulkOrders has already checked and been paid.</summary>
    public void SendBulk(float units)
    {
        TankCompartment compartment = Selected;
        compartment.amount = Mathf.Max(0f, compartment.amount - units);
        // Emptied, it forgets its load as every other drain does.
        if (!compartment.HasLoad) compartment.Clear();
        AfterLoadChange();
    }

    /// <summary>
    /// Takes up to this much of a fluid out of the compartments holding it, for a part of the trailer that uses it (Framework 0.121.0: the shower
    /// trailer's stand-in water tower). Returns what came out, and the worst quality it came from.
    /// </summary>
    public float TakeOut(PhobosTankContentsDef fluid, float most, out int quality)
    {
        quality = 0;
        float taken = 0f;
        foreach (TankCompartment compartment in Compartments)
        {
            if (taken >= most) break;
            if (compartment.contents != fluid || compartment.amount <= 0f) continue;
            float take = Mathf.Min(most - taken, compartment.amount);
            compartment.amount -= take;
            taken += take;
            quality = Mathf.Max(quality, compartment.quality);
            // Emptied, it forgets its load as every other drain does (fault-read 25 Nov 2026, B2): its quality, ingredients and
            // freshness would otherwise mark the next load, and clean water pumped in later would read as contaminated.
            if (!compartment.HasLoad) compartment.Clear();
        }
        if (taken > 0f) AfterLoadChange();
        return taken;
    }

    /// <summary>How much this tank holds of fluids that put out fires, and the first such fluid; 0 with none (Framework 0.187.0, EM21).</summary>
    public float FireWater(out PhobosTankContentsDef? fluid)
    {
        fluid = null;
        float total = 0f;
        foreach (TankCompartment compartment in Compartments)
        {
            if (compartment.contents is not { putsOutFires: true } contents || compartment.amount <= 0f) continue;
            if (fluid != null && contents != fluid) continue;
            fluid = contents;
            total += compartment.amount;
        }
        return total;
    }

    /// <summary>Puts up to this much of a fluid back into compartments holding it or set to it, as far as they have room. Returns what went in.</summary>
    public float PutIn(PhobosTankContentsDef fluid, float most, int quality)
    {
        float room = CapacityFor(fluid);
        float put = 0f;
        foreach (TankCompartment compartment in Compartments)
        {
            if (put >= most) break;
            if (compartment.contents != fluid) continue;
            float add = Mathf.Min(most - put, Mathf.Max(0f, room - compartment.amount));
            compartment.amount += add;
            compartment.quality = Mathf.Max(compartment.quality, quality);
            put += add;
        }
        if (put > 0f) AfterLoadChange();
        return put;
    }

    /// <summary>Why the tanker cannot set up now, or null.</summary>
    public string? CannotDeploy()
    {
        if (Fitted == null) return "PhobosVehicleSystems_TankNoneFitted".Translate().Resolve();
        if (Selected.contents == null && !Compartments.Any(c => c.contents != null)) return "PhobosVehicleSystems_TankNoContents".Translate().Resolve();
        if (!Vehicle.Spawned) return "PhobosVehicleSystems_TankNotOnMap".Translate().Resolve();
        if (CrewAndEngineRefusal(engineNeeded: !ElectricPump) is { } crew) return crew;
        if (StillMoving) return "PhobosVehicleSystems_TankStopFirst".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();
        if (BatteryPumpRefusal() is { } unpowered) return unpowered;
        if (PumpShare() < Props.pumpFloor) return "PhobosVehicleSystems_TankPumpDamaged".Translate().Resolve();
        return null;
    }

    /// <summary>
    /// Sets the tanker up or packs it away. <paramref name="quietly"/> (Framework 0.303.0) tells the player nothing, for a loop vehicle doing it
    /// by itself at every drop-off; its inspect line still says what it is doing.
    /// </summary>
    public void SetDeployed(bool on, bool quietly = false)
    {
        if (on)
        {
            string? refused = CannotDeploy();
            if (refused != null)
            {
                if (!quietly) Tell(refused, MessageTypeDefOf.RejectInput);
                return;
            }
        }
        // A trailer is set up by a colonist (Framework 0.111.0): the order waits for the work. Packing up stops the pump at once.
        if (OrderByHand(on))
        {
            if (!on && mode != TankPumpMode.Hold)
            {
                mode = TankPumpMode.Hold;
                pumpStatus = null;
                SyncSounds();
            }
            return;
        }
        ApplyDeployed(on, quietly);
    }

    protected override string? HandSetUpRefusal() => CannotDeploy();

    protected override void FinishByHand(bool on, Pawn worker)
    {
        ApplyDeployed(on);
        // Seen in play (Framework 0.301.0, row 105): a colonist set the bowser up by hand.
        if (on) Seen.Note("vehicles.bowser-transfer", Vehicle, worker.LabelShort, "set-up");
    }

    void ApplyDeployed(bool on, bool quietly = false)
    {
        if (deployed != on) VehicleWorkSounds.Play(Vehicle, "Hoses");
        deployed = on;
        if (!on) mode = TankPumpMode.Hold;
        pumpStatus = null;
        ShowHoses(on);
        SyncSounds();
        if (!quietly) Tell(on ? "PhobosVehicleSystems_TankSetUp".Translate(Vehicle.LabelShort.Named("VEHICLE")) : "PhobosVehicleSystems_TankPackedUp".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.SilentInput);
        Vehicle.GetComp<CompPhobosTrailer>()?.LookAtPipes();
    }

    /// <summary>Sets the pump to load, unload or hold; <paramref name="quietly"/> as for <see cref="SetDeployed"/>.</summary>
    public void SetMode(TankPumpMode wanted, bool quietly = false)
    {
        mode = wanted;
        pumpStatus = null;
        SyncSounds();
        if (quietly) return;
        NamedArgument name = Vehicle.LabelShort.Named("VEHICLE");
        Tell(wanted switch
        {
            TankPumpMode.Load => "PhobosVehicleSystems_TankPumpLoading".Translate(name),
            TankPumpMode.Unload => "PhobosVehicleSystems_TankPumpUnloading".Translate(name),
            _ => "PhobosVehicleSystems_TankPumpHolding".Translate(name),
        }, MessageTypeDefOf.SilentInput);
    }

    /// <summary>Finishes a purge of every empty compartment that needs one, drawing its water; false (with the message said) if the water is not there.</summary>
    public bool FinishPurge()
    {
        if (!NeedsPurge) return false;
        if (!VehicleWater.TryDraw(Vehicle, Props.purgeLitres))
        {
            Tell("PhobosVehicleSystems_TankPurgeNoWater".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.RejectInput);
            return false;
        }
        foreach (TankCompartment compartment in Compartments.Where(NeedsPurging))
        {
            compartment.residue = null;
            compartment.contents = null;
        }
        Tell("PhobosVehicleSystems_TankPurged".Translate(Vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.TaskCompletion);
        return true;
    }

    /// <summary>Whether this carry's damage is laid (Framework 0.898.1). Never saved.</summary>
    bool damageLaidCarried;

    /// <summary>Carried by another vehicle, the tank's damage shows as it did on the ground (Framework 0.898.1, LL17).</summary>
    public override int DrawCarried(Rot8 facing)
    {
        int pictures = base.DrawCarried(facing);
        if (CarriedLooks.LayNow(Vehicle, damageLaidCarried))
        {
            RedrawDamage();
            damageLaidCarried = true;
        }
        return pictures + DamageLookDrawer.Count(damageShown, Props.damageOverlays.Count);
    }

    /// <summary>Starts the damage overlays again from nothing, after spawning.</summary>
    void RedrawDamage()
    {
        if (Vehicle.DrawTracker?.overlayRenderer == null) return;
        DamageLookDrawer.Clear(Vehicle, Props.damageOverlays, damageShown, DamageOverlayKey);
        SyncDamage();
    }

    /// <summary>Shows each damage overlay while its part is damaged, and only for the kind of tank it is for. Runs on the rare tick because
    /// Combat Extended writes part health without an event, and after a tank is fitted or removed. The shared damage-look drawer does the
    /// showing (Framework 0.749.0); the kind of tank is this comp's own.</summary>
    void SyncDamage()
    {
        TankFitting? fitting = Fitted;
        DamageLookDrawer.Sync(Vehicle, Props.damageOverlays, damageShown, DamageOverlayKey, entry => entry.scope == TankDamageScope.Vehicle
            || (fitting != null && (entry.scope == TankDamageScope.Liquid ? fitting.phase == TankPhase.Liquid : fitting.phase == TankPhase.Gas)));
    }

    void ShowHoses(bool on) => ShowSetUp(on);

    string InspectLine(TankCompartment compartment, int index, float room)
    {
        // A load's own units when it is set (a thousand wastepacks); the tank's when nothing is chosen yet.
        NamedArgument capacity = compartment.CapacityIn(room).ToString("N0").Named("CAPACITY");
        if (Compartments.Count == 1)
        {
            return compartment.contents == null
                ? "PhobosVehicleSystems_TankInspectUnset".Translate(capacity).Resolve()
                : "PhobosVehicleSystems_TankInspect".Translate(compartment.amount.ToString("N0").Named("AMOUNT"), capacity, compartment.contents.unitLabel.Named("UNIT"), compartment.contents.label.Named("CONTENTS")).Resolve();
        }
        NamedArgument number = (index + 1).Named("INDEX");
        return compartment.contents == null
            ? "PhobosVehicleSystems_TankInspectCompartmentUnset".Translate(number, capacity).Resolve()
            : "PhobosVehicleSystems_TankInspectCompartment".Translate(number, compartment.amount.ToString("N0").Named("AMOUNT"), capacity, compartment.contents.unitLabel.Named("UNIT"), compartment.contents.label.Named("CONTENTS")).Resolve();
    }

    public override string? CompInspectStringExtra()
    {
        if (Fitted == null) return "PhobosVehicleSystems_TankNoneFitted".Translate().Resolve();
        float room = CompartmentCapacity;
        var lines = new List<string>();
        for (int i = 0; i < Compartments.Count; i++) lines.Add(InspectLine(Compartments[i], i, room));
        if (HasLoad) lines.Add("PhobosVehicleSystems_TankInspectTemperature".Translate(temperature.ToStringTemperature("F0").Named("TEMPERATURE")).Resolve());
        if (NeedsPurge) lines.Add("PhobosVehicleSystems_TankInspectNeedsPurge".Translate(ResidueLabels.Named("CONTENTS")).Resolve());
        if (PumpReady && pumpStatus != null) lines.Add(pumpStatus);
        if (PumpReady && transferStatus != null) lines.Add(transferStatus);
        // Framework 0.283.0: a trailer pumping packed waits while it is towed along.
        if (!PumpReady && OffersPumpModes && mode != TankPumpMode.Hold)
        {
            lines.Add("PhobosTank_PackedPumpWaits".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve());
        }
        if (HandOrderLine is { } waiting) lines.Add(waiting);
        return string.Join("\n", lines);
    }

    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || Fitted == null) yield break;
        foreach (Gizmo gizmo in TankGizmos.ForCaravan(this)) yield return gizmo;
        if (WaterTreatment.Toggle(this) is { } treat) yield return treat.In(BarFamilyDefOf.PhobosBar_Switches, "tank.treat");
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (Vehicle.Faction != Faction.OfPlayer || Fitted == null) yield break;
        foreach (Gizmo gizmo in TankGizmos.For(this)) yield return gizmo;
        if (WaterTreatment.Toggle(this) is { } treat) yield return treat.In(BarFamilyDefOf.PhobosBar_Switches, "tank.treat");
        // An empty tank still holding a residue: the button sends the nearest colonist to purge it (Framework 0.242.0).
        if (Vehicle.Spawned && NeedsPurge)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosVehicleSystems_TankPurgeButton".Translate(),
                defaultDesc = "PhobosVehicleSystems_TankPurgeButtonDesc".Translate(ResidueLabels.Named("CONTENTS")),
                icon = SystemIcons.For("Phobos/VehicleSystems/Tank/Purge"),
                action = () =>
                {
                    if (TankPurgeSend.OrderNearest(Vehicle) is { } why) Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
                },
            }.In(BarFamilyDefOf.PhobosBar_Workshop, "shop.purge");
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Health;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A building that sends neutrons to a works beside it (<see cref="CompPhobosNeutronSource"/>).</summary>
public class CompProperties_PhobosNeutronSource : CompProperties
{
    /// <summary>Moles of neutrons an hour at full work.</summary>
    public double neutronsPerHour;
    /// <summary>The devices of its own plant that make them, each as hard as it works; none for one that has no plant.</summary>
    [NoTranslate] public List<string> devices = new();
    /// <summary>The nuclear changes that make them, for the check that it is no reactor; none where another mod or nature says how.</summary>
    public List<NuclearChangeFigures> bornBy = new();
    /// <summary>The dose it gives one cell away while it works, grays an hour. 0 for one whose own mod gives its dose.</summary>
    public double graysPerHour;

    public CompProperties_PhobosNeutronSource() => compClass = typeof(CompPhobosNeutronSource);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (neutronsPerHour <= 0) yield return parentDef.defName + ": CompProperties_PhobosNeutronSource sends no neutrons";
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (devices.Any(device => plant == null || plant.Device(device) < 0)) yield return parentDef.defName + ": CompProperties_PhobosNeutronSource names a device its plant has not";
        else if (plant != null && devices.Count == 0) yield return parentDef.defName + ": CompProperties_PhobosNeutronSource is on a plant, and names none of its devices";
        else if (plant != null && Reactor(plant) is { } why) yield return parentDef.defName + ": " + why;
    }

    /// <summary>The owner's ruling, "no reactor of ours, anywhere": whatever works takes its neutrons, it draws more than they and the making of them give.</summary>
    string? Reactor(PlantSpec plant)
    {
        double own = NeutronSourceRule.OwnHeat(bornBy, out string error);
        if (error != "") return error;
        double kilowatts = plant.devices.Where(device => device.onCall && device.kind is ProcessDeviceKind.Heater or ProcessDeviceKind.Cell).Sum(device => device.rating);
        foreach (PhobosPlantDef taker in DefDatabase<PhobosPlantDef>.AllDefs)
        {
            foreach (DeviceSpec device in taker.plant.devices)
            {
                if (!device.linked || DefDatabase<PhobosReactionDef>.GetNamedSilentFail(device.reaction)?.figures.nuclear is not { } figures) continue;
                if (NuclearChange.Make(figures, out _) is { NeutronsIn: > 0 } change && NeutronSourceRule.Outside(neutronsPerHour, kilowatts, change, own) is { } why) return why;
            }
        }
        return null;
    }
}

/// <summary>
/// A neutron source (Framework 0.1069.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC58): a plant of ours that works while it is called, something that shines
/// for ever, or another mod's reactor while it has its power. It serves one works at a time (<see cref="CompPhobosNeutronUser"/>), and everybody near it takes a dose
/// (<see cref="MapComponent_PhobosNeutronDose"/>).
/// </summary>
public class CompPhobosNeutronSource : ThingComp, ISteadyLook, IPlantTrouble, IBuildingMachine
{
    [Unsaved]
    CompPhobosPlant? plant;
    [Unsaved]
    CompPowerTrader? power;
    /// <summary>The works it serves now. Found again at the next looks after a load, so not saved.</summary>
    [Unsaved]
    CompPhobosNeutronUser? serves;
    [Unsaved]
    bool open;

    public CompProperties_PhobosNeutronSource Props => (CompProperties_PhobosNeutronSource)props;
    public ThingWithComps Building => parent;
    public CompPhobosNeutronUser? Serves => serves is { } user && user.Source == this ? user : null;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        plant = parent.GetComp<CompPhobosPlant>();
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<CompPhobosNeutronSource>.Add(parent.Map, this);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        // A works' trouble is told by the works itself; one that is no works tells its own, and another mod's building none.
        if (plant == null && Props.graysPerHour > 0) MapRegistry<IBuildingMachine>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosNeutronSource>.Remove(map, this);
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<IBuildingMachine>.Remove(map, this);
        serves = null;
        open = false;
        base.PostDeSpawn(map, mode);
    }

    /// <summary>Whether it would send neutrons were it called now.</summary>
    public bool Ready
    {
        get
        {
            if (!parent.Spawned) return false;
            if (plant == null) return power == null || power.PowerOn;
            if (plant.Run is not { } run || !plant.HasPower || plant.Tripped || run.ShutOff || run.Stopped) return false;
            foreach (int feed in run.Feeds) if (run.Held(feed) <= 0.01) return false;
            return true;
        }
    }

    /// <summary>Moles of neutrons an hour it sends now.</summary>
    public double Strength
    {
        get
        {
            if (plant == null) return Ready ? Props.neutronsPerHour : 0;
            if (plant.Run is not { } run) return 0;
            double duty = 1;
            foreach (string device in Props.devices) duty = Math.Min(duty, run.Duty(run.Spec.Device(device)));
            return Props.neutronsPerHour * duty;
        }
    }

    /// <summary>Called by a works that takes its neutrons; null to let it go.</summary>
    internal void Call(CompPhobosNeutronUser? user)
    {
        serves = user;
        if (plant?.Run is { } run) run.Called = user != null;
    }

    public void SteadyLook()
    {
        if (!parent.Spawned) return;
        if (Serves == null && (serves != null || plant?.Run is { Called: true })) Call(null);
        open = Doses && Strength > 0 && NeutronScreens.Open(parent);
    }

    /// <summary>Whether it gives anybody a dose at all: there is a model that takes one, and the player has not switched it off.</summary>
    bool Doses => Props.graysPerHour > 0 && FrameworkMod.Settings.neutronDose && RadiationDoses.Active;

    public string? Trouble => open ? "PhobosNeutron_Open".Translate().Resolve() : null;

    void IBuildingMachine.Troubles(List<string> into)
    {
        if (parent.Faction == Faction.OfPlayer && Trouble is { } words) into.Add(words);
    }

    bool IBuildingMachine.Says(MachineLine line, out string? words)
    {
        words = null;
        return false;
    }

    // ---- What it says and shows ----

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        string text = Serves is { } user ? "PhobosNeutron_Serves".Translate(user.parent.LabelNoParenthesis.Named("KETTLE")).Resolve()
            : plant == null && power == null ? "PhobosNeutron_Always".Translate().Resolve() : Ready ? "PhobosNeutron_Waits".Translate().Resolve() : "PhobosNeutron_NotReady".Translate().Resolve();
        if (Doses && Strength > 0) text += "\n" + "PhobosNeutron_Dose".Translate(Props.graysPerHour.ToString("0.00").Named("DOSE")).Resolve();
        return text;
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        if (Serves is { } user) GenDraw.DrawLineBetween(parent.TrueCenter(), user.parent.TrueCenter(), SimpleColor.Magenta);
        if (Doses) GenDraw.DrawRadiusRing(parent.Position, (float)NeutronDoseRule.Reach, DoseRing);
    }

    static readonly Color DoseRing = new(0.86f, 0.55f, 0.9f, 0.6f);
}

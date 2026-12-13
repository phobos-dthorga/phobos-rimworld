using System.Collections.Generic;
using System.Linq;
using DubsBadHygiene;
using Phobos.Framework.Hygiene;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems.Hygiene;

/// <summary>The crew water tank's side of a vehicle (Framework 0.232.0): the hidden tower it lays beneath itself while parked.</summary>
public class CompProperties_PhobosCrewWater : CompProperties
{
    public ThingDef? towerDef;

    public CompProperties_PhobosCrewWater() => compClass = typeof(CompPhobosCrewWater);
}

/// <summary>
/// The crew water tank (Framework 0.232.0; docs/development/vehicle-accessories.md, Y2 and "Built: the crew water tank"). A fitting in the
/// vehicle's water tank bay holds water in litres, a store that runs down as it is used and is refilled by the player's people, never by
/// itself (the accessory rule). On the road it is the caravan's water (riders drink and wash from it); parked with its engine off, it stands in
/// a hidden Dubs water tower beneath the vehicle, so plumbing or a water bowser beside it fills it, and the basin and shower its camp sets out
/// draw from it through the pipes the vehicle lays beneath the camp. Driving off takes the tower's water back aboard. With Dubs Bad Hygiene
/// only: without it water has no meaning, and the comp is never added.
/// </summary>
public sealed class CompPhobosCrewWater : ThingComp, IVehicleCarriedLoad, IVehicleWaterStore
{
    /// <summary>The ability the crew water tank fitting grants.</summary>
    public const string Ability = "CrewWater";

    float litres;
    int quality;
    float atLay;
    Thing? tower;
    bool saidLow;

    public CompProperties_PhobosCrewWater Props => (CompProperties_PhobosCrewWater)props;

    VehiclePawn Vehicle => (VehiclePawn)parent;

    CompWaterStorage? Tower => tower is { Spawned: true } ? tower.TryGetComp<CompWaterStorage>() : null;

    /// <summary>Dubs' own "unlimited pumping": every tower is kept full by the player's choice, so the stand-in gives back only what it was given.</summary>
    static bool UnlimitedPumping => ModOption.WaterPumpCapacity.Val == 0f;

    /// <summary>Whether the tank is fitted now.</summary>
    public bool Fitted => parent.GetComp<CompPhobosVehicleSystems>() is { Usable: true } systems && systems.Fittings.Grants(Ability);

    public float Capacity => Fitted ? PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().crewTankLitres : 0f;

    /// <summary>The water held now, in the hidden tower while parked or aboard otherwise.</summary>
    public float Litres => Tower is { } water ? water.WaterStorage : litres;

    /// <summary>Water weighs a kilogram a litre, carried as cargo is (the accessory rule: its weight takes cargo room only).</summary>
    public float CarriedKilograms
    {
        get
        {
            DrainIfTakenOff();
            return Litres;
        }
    }

    /// <summary>
    /// A tank taken off is drained (Framework 0.344.0, the fittings audit): its water is let out where it stands. Before, water held aboard
    /// stayed with the vehicle while no tank was fitted and came back with the next tank, which arrives empty. Asked at every look at the
    /// tank (its weight, a drink, a fill, the hidden tower), so a tank taken off in a caravan is drained before another is fitted.
    /// </summary>
    void DrainIfTakenOff()
    {
        if (litres <= 0f || Fitted) return;
        float lost = litres;
        litres = 0f;
        // Seen in play (Framework 0.344.0, row 671): a tank taken off with water in it, drained.
        if (Seen.Wants("vehicles.crew-water-drained", Vehicle))
            Seen.Note("vehicles.crew-water-drained", Vehicle, lost.ToString("0") + " L", values: new[] { new KeyValuePair<string, double>("litres", lost) });
    }

    /// <summary>Takes up to this much, from the tower while parked or from aboard; second, the worst quality it came from.</summary>
    public float Take(float most, out int from)
    {
        DrainIfTakenOff();
        from = quality;
        if (most <= 0f) return 0f;
        float got;
        if (Tower is { } water)
        {
            got = Mathf.Min(most, water.WaterStorage);
            water.WaterStorage -= got;
            from = (int)water.WaterQuality;
        }
        else
        {
            got = Mathf.Min(most, litres);
            litres -= got;
        }
        if (got > 0f) Changed();
        return got;
    }

    /// <summary>
    /// Puts up to this much in, aboard (Framework 0.317.0: a water bore on the road fills it); a parked tank's tower is filled by Dubs'
    /// own pipes, so nothing goes in here then. The worse quality of what was there and what came in is kept. Returns what went in.
    /// </summary>
    public float Put(float most, int from)
    {
        DrainIfTakenOff();
        if (most <= 0f || Tower != null) return 0f;
        float put = Mathf.Min(most, Mathf.Max(0f, Capacity - litres));
        if (put <= 0f) return 0f;
        litres += put;
        quality = Mathf.Max(quality, from);
        Changed();
        return put;
    }

    /// <summary>Whether it is to be laid as a tower beneath the vehicle now: fitted, and the vehicle parked with its pipes beneath it.</summary>
    public void Settle(bool parked)
    {
        DrainIfTakenOff();
        if (PlumbingFeed.LiteMode || !Vehicle.Spawned) return;
        bool lay = parked && Fitted;
        if (lay && tower is not { Spawned: true }) Lay();
        else if (!lay && tower is { Spawned: true }) TakeUp();
        // A save that holds the tower on top of our underlay's pipe is cleared at the next look (Framework 0.551.1).
        if (tower is { Spawned: true } && DubsPipes.ClearUnderlayAt(tower.Position, tower.Map, tower)) DubsPipes.Redraw(tower.Map, CellRect.SingleCell(tower.Position));
    }

    void Lay()
    {
        if (Props.towerDef == null) return;
        DubsPipes.ClearUnderlayAt(Vehicle.Position, Vehicle.Map);
        tower = GenSpawn.Spawn(ThingMaker.MakeThing(Props.towerDef), Vehicle.Position, Vehicle.Map, WipeMode.Vanish);
        tower.SetFaction(Vehicle.Faction);
        if (Tower is not { } water) return;
        water.WaterStorage = Mathf.Min(litres, Mathf.Min(water.Props.WaterStorageCap, Capacity));
        water.WaterQuality = (ContaminationLevel)quality;
        litres -= water.WaterStorage;
        atLay = water.WaterStorage;
        if (Seen.Wants("vehicles.crew-water-laid", Vehicle)) Seen.Note("vehicles.crew-water-laid", Vehicle, water.WaterStorage.ToString("0") + " L");
    }

    void TakeUp()
    {
        if (Tower is { } water)
        {
            // Under Dubs' unlimited pumping only what it held when laid comes back; otherwise all it holds, up to the tank's size.
            float back = UnlimitedPumping ? atLay : water.WaterStorage;
            litres = Mathf.Min(Capacity, litres + back);
            if ((int)water.WaterQuality > quality || back > 0f) quality = (int)water.WaterQuality;
            water.WaterStorage = 0f;
        }
        tower?.Destroy(DestroyMode.Vanish);
        tower = null;
        Changed();
    }

    void Changed()
    {
        CarriedLoads.Changed(Vehicle);
        if (Capacity <= 0f) return;
        bool low = Litres < Capacity * PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().crewTankLowShare;
        if (!low)
        {
            saidLow = false;
            return;
        }
        if (saidLow || Vehicle.Faction != Faction.OfPlayer) return;
        saidLow = true;
        // Pointed at the vehicle on a map, or at its caravan on the road.
        Thing self = parent;
        LookTargets at = self.Spawned ? new LookTargets(self) : ((Pawn)self).GetCaravan() is { } caravan ? new LookTargets(caravan) : LookTargets.Invalid;
        Messages.Message("PhobosCrewWater_Low".Translate(parent.LabelShort.Named("VEHICLE")).Resolve(), at, MessageTypeDefOf.CautionInput, historical: false);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (tower is { Spawned: true })
        {
            if (mode == DestroyMode.KillFinalize)
            {
                tower.Destroy(DestroyMode.Vanish);
                tower = null;
            }
            else
            {
                TakeUp();
            }
        }
        base.PostDeSpawn(map, mode);
    }

    public override string? CompInspectStringExtra()
    {
        if (PlumbingFeed.LiteMode || Capacity <= 0f) return null;
        return "PhobosCrewWater_Inspect".Translate(Litres.ToString("0").Named("LITRES"), Capacity.ToString("0").Named("CAPACITY")).Resolve();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref litres, "PhobosCrewWater_Litres");
        Scribe_Values.Look(ref quality, "PhobosCrewWater_Quality");
        Scribe_Values.Look(ref atLay, "PhobosCrewWater_AtLay");
        Scribe_References.Look(ref tower, "PhobosCrewWater_Tower");
        Scribe_Values.Look(ref saidLow, "PhobosCrewWater_SaidLow");
    }
}

/// <summary>Every land vehicle that can camp, trailers apart, gets the crew water tank's comp, with Dubs Bad Hygiene only (Framework 0.232.0).</summary>
[StaticConstructorOnStartup]
public static class CrewWaterSetup
{
    static CrewWaterSetup()
    {
        if (PlumbingFeed.LiteMode) return;
        LifeAboard.Drink = RiderDrinks;
        ThingDef? towerDef = DefDatabase<ThingDef>.GetNamedSilentFail("Phobos_CrewWaterStandIn");
        if (towerDef == null) return;
        foreach (VehicleDef def in DefDatabase<VehicleDef>.AllDefsListForReading)
        {
            if (def.comps == null || !def.comps.Any(c => c is CompProperties_PhobosCamp) || def.comps.Any(c => c is CompProperties_PhobosTrailer)) continue;
            if (def.comps.Any(c => c is CompProperties_PhobosCrewWater)) continue;
            def.comps.Add(new CompProperties_PhobosCrewWater { towerDef = towerDef });
        }
    }

    /// <summary>
    /// A thirsty rider aboard a vehicle on a map drinks from its crew water tank (Framework 0.233.0, life aboard): the rules' drink, with Dubs'
    /// own check of the water's quality. Nobody aboard could drink before: a rider starts no jobs.
    /// </summary>
    static bool RiderDrinks(VehiclePawn vehicle, Pawn pawn)
    {
        if (pawn.needs?.TryGetNeed<Need_Thirst>() is not { } thirst || thirst.CurCategory == ThirstCategory.Hydrated) return false;
        if (vehicle.GetComp<CompPhobosCrewWater>() is not { Fitted: true } tank) return false;
        float litres = PhobosVehicleRulesDef.Current<PhobosVehicleRulesDef>().caravanDrinkLitres;
        if (tank.Litres < litres) return false;
        tank.Take(litres, out int quality);
        thirst.CurLevel = 1f;
        SanitationUtil.ContaminationCheckWater(pawn, (ContaminationLevel)quality);
        return true;
    }
}

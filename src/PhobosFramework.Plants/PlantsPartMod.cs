using System.Linq;
using HarmonyLib;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.Shared;
using Verse;

namespace Phobos.Framework;

/// <summary>
/// D'thorga Framework's plants part (Framework 0.958.0; docs/development/framework-homes.md, slice fh-s7): process plants, their stores, hatches and hands,
/// and our own gas, liquid and heated pipes. LoadFolders.xml loads this assembly only while a mod that makes plants is active (D'thorga Chemistry), so a
/// player without one gets none of its map components, alerts, jobs or its one patch.
/// <para>It has no settings of its own: the Framework's settings window keeps them, since their saved keys are the core's, and shows the heater's only while
/// this part says some plant or pipe is heated. The core never names a class of this part: where it or another part must ask something of it (the machine
/// tab, a vehicle's tank on our pipes, the world line pump), it asks through <see cref="PlantNetworks.Part"/>, which this constructor fills.</para>
/// </summary>
public class PlantsPartMod : Mod
{
    /// <summary>The Harmony ID is the Framework's packageId with the part's name; never change it once published.</summary>
    public const string HarmonyId = FrameworkMod.PackageId + ".Plants";

    public PlantsPartMod(ModContentPack content) : base(content)
    {
        PlantNetworks.Part = new Facts();
        Buildings.Plumes.HomeSmoke = new HomeSmoke();
        TankJolts.Listen();
        HumanDead.Register();
        HarmonyPatchApplier.ApplyEach(new Harmony(HarmonyId), typeof(PlantsPartMod).Assembly, FrameworkMod.LogPrefix);
    }

    /// <summary>What the core, the vehicle part and the tie-ins ask of this part.</summary>
    sealed class Facts : IPhobosPlantsPart
    {
        public int JoinMachines() => PlantMachines.Join();

        public bool AnyPlant => DefDatabase<PhobosPlantDef>.DefCount > 0;

        public bool IsWorks(ThingDef building) => building.GetCompProperties<CompProperties_PhobosPlant>()?.plant is { plant.devices.Count: > 0 };

        // Framework 0.1072.0: any works that takes the dead, not the bone works alone, since the fermenter takes them by the very same rules.
        public bool AnyWorksTakeTheDead => DefDatabase<ThingDef>.AllDefsListForReading.Any(static def =>
            def.comps != null && def.comps.Exists(static comp => comp.compClass != null && typeof(IPhobosTakesTheDead).IsAssignableFrom(comp.compClass)));

        public bool AnyRotaryKiln => DefDatabase<ThingDef>.AllDefsListForReading.Any(static def => def.HasComp(typeof(CompPhobosRotaryKiln)));

        public bool AnyNeutronSource => DefDatabase<ThingDef>.AllDefsListForReading.Any(static def => def.HasComp(typeof(CompPhobosNeutronSource)));

        public bool AnyBlastFurnace => DefDatabase<ThingDef>.AllDefsListForReading.Any(static def => def.HasComp(typeof(CompPhobosFurnaceHearth)));

        public bool AnySmoky => DefDatabase<PhobosPlantDef>.AllDefsListForReading.Any(static def => def.map.smoky);

        public bool AnyHeating => DefDatabase<PhobosPlantDef>.AllDefsListForReading.Any(def => def.plant.vessels.Exists(vessel => vessel.heating != null))
            || DefDatabase<ThingDef>.AllDefsListForReading.Any(def => def.HasModExtension<PhobosHeatedPipeExtension>());

        public float[] HeaterSteps => HeatedStoreRule.HeaterSteps;

        static PhobosPipedDef? Good(string good) => good.NullOrEmpty() ? null
            : (PhobosPipedDef?)DefDatabase<PhobosLiquidDef>.GetNamedSilentFail(good) ?? DefDatabase<PhobosGasDef>.GetNamedSilentFail(good);

        static MapComponent_PhobosPipes PipesOf(Map map, PhobosPipedDef good) =>
            MapComponent_PhobosPipes.For(map, good is PhobosLiquidDef liquid ? liquid.heated ? PipeKind.Heated : PipeKind.Liquid : PipeKind.Gas);

        public bool KnowsGood(string good) => Good(good) != null;

        public double TakeFromPipes(Thing by, CellRect footprint, string good, double kilograms, out VehiclePipeMeet meet, out string? otherGood)
        {
            (meet, otherGood) = (VehiclePipeMeet.NoPipe, null);
            if (Good(good) is not { } def || by.Map is not { } map) return 0;
            double taken = PipesOf(map, def).TakeForVehicle(by, footprint, def, kilograms, out meet, out PhobosPipedDef? other);
            otherGood = other?.label;
            return taken;
        }

        public double GiveToPipes(Thing by, CellRect footprint, string good, double kilograms, out VehiclePipeMeet meet, out string? otherGood)
        {
            (meet, otherGood) = (VehiclePipeMeet.NoPipe, null);
            if (Good(good) is not { } def || by.Map is not { } map) return 0;
            double given = PipesOf(map, def).GiveFromVehicle(by, footprint, def, kilograms, out meet, out PhobosPipedDef? other);
            otherGood = other?.label;
            return given;
        }

        public Gizmo? DeskButton(Thing computer) => WorksDesks.Button(computer);

        public string? StoreError(ThingDef building, string vessel, string substance)
        {
            if (building.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant is not { } plant) return "the building has no plant to fill.";
            int at = plant.Vessel(vessel);
            return at < 0 || !plant.vessels[at].store || !plant.substances.Contains(substance)
                ? vessel + " is no store of the plant, or the plant has no " + substance + "."
                : null;
        }
    }
}

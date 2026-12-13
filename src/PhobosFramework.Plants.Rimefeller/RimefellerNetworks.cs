using System;
using System.Linq;
using Rimefeller;
using Verse;

namespace Phobos.Framework.Plants.Oil;

/// <summary>
/// Rimefeller's oil pipeline as two networks a plant can join (Framework 0.670.0; fractional-distillation.md, FD4): its crude, and its chemfuel. A building is
/// on the pipeline when it carries Rimefeller's own pipe part, as Rimefeller's power plants do (D'thorga Chemistry's crude column gets it by a patch, only
/// with Rimefeller active). Read from Rimefeller's code: one unit of its chemfuel is one chemfuel, as its pipes refuel buildings; it stores nothing when the
/// whole amount does not fit, so only what has room is offered. Rimefeller's own refinery and cracker are left as they are.
/// </summary>
[StaticConstructorOnStartup]
public static class RimefellerNetworks
{
    public const string Crude = "Rimefeller:crude";
    public const string Chemfuel = "Rimefeller:chemfuel";

    static RimefellerNetworks()
    {
        PlantNetworks.Register(Crude, new Pipeline(chemfuel: false));
        PlantNetworks.Register(Chemfuel, new Pipeline(chemfuel: true));
    }

    sealed class Pipeline : IPlantNetwork
    {
        readonly bool chemfuel;

        public Pipeline(bool chemfuel) => this.chemfuel = chemfuel;

        public string Label => "PhobosPlant_RimefellerPipeline".Translate().Resolve();

        static PipelineNet? Net(Thing building) => building.TryGetComp<CompPipe>()?.pipeNet;

        public bool Joined(Thing building) => Net(building) != null;

        public double Has(Thing building) => Net(building) is not { } net ? 0
            : chemfuel ? net.FuelStorage.Where(tank => !tank.DrainTank).Sum(tank => (double)tank.Storage)
            : net.OilStorage.Sum(tank => (double)tank.Storage);

        public double Room(Thing building) => Net(building) is not { } net ? 0
            : (chemfuel ? net.FuelStorage : net.OilStorage).Where(tank => tank.space > 0f && !tank.DrainTank).Sum(tank => (double)tank.space);

        public double Take(Thing building, double units)
        {
            if (Net(building) is not { } net || units <= 0) return 0;
            units = Math.Min(units, Has(building));
            return units > 0 && (chemfuel ? net.PullFuel(units) : net.PullOil(units)) ? units : 0;
        }

        public double Give(Thing building, double units)
        {
            if (Net(building) is not { } net || units <= 0) return 0;
            units = Math.Min(units, Room(building));
            if (units <= 0) return 0;
            double left = chemfuel ? net.PushFuel((float)units) : net.PushCrude(units);
            return Math.Max(0, units - left);
        }
    }
}

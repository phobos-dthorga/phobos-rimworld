using System;
using System.Collections.Generic;
using PipeSystem;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants.PipeNets;

/// <summary>
/// Every pipe network made with Vanilla Expanded Framework's pipe system, as a network a plant's link can name (Framework 0.1069.0;
/// docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC68): "PipeNet:" and the network's defName, so "PipeNet:VGE_OxygenNet" is the oxygen pipe of Vanilla Gravship Expanded.
/// A building is on one when it carries the pipe system's own part for it (<c>PipeSystem.CompProperties_Resource</c>), which a patch adds only with the mod whose network it is. Amounts are the
/// network's own units, which the link turns into kilograms. Only what its stores hold is drawn on, and only through its own public calls.
/// </summary>
[StaticConstructorOnStartup]
public static class PipeNetworks
{
    public const string Prefix = "PipeNet:";

    static PipeNetworks()
    {
        foreach (PipeNetDef def in DefDatabase<PipeNetDef>.AllDefsListForReading) PlantNetworks.Register(Prefix + def.defName, new Network(def));
    }

    sealed class Network : IPlantNetwork
    {
        readonly PipeNetDef def;

        public Network(PipeNetDef def) => this.def = def;

        public string Label => "PhobosPlant_PipeNetwork".Translate((def.resource?.name ?? def.label ?? def.defName).UncapitalizeFirst().Named("GOOD")).Resolve();

        PipeNet? Net(Thing building)
        {
            if (building is not ThingWithComps { Spawned: true } with) return null;
            List<ThingComp> comps = with.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                if (comps[i] is CompResource each && each.Props?.pipeNet == def) return each.PipeNet;
            }
            return null;
        }

        /// <summary>On the network once something else is: a building's own part is a network of one until a pipe meets it.</summary>
        public bool Joined(Thing building) => Net(building) is { } net && net.connectors.Count > 1;

        public double Has(Thing building) => Net(building)?.CurrentStored() ?? 0;

        public double Room(Thing building) => Math.Max(0, Net(building)?.AvailableCapacity ?? 0);

        public double Take(Thing building, double units)
        {
            if (Net(building) is not { } net) return 0;
            units = Math.Min(units, net.CurrentStored());
            if (units <= 0) return 0;
            net.DrawAmongStorage((float)units, out float drawn, null);
            return drawn;
        }

        public double Give(Thing building, double units)
        {
            if (Net(building) is not { } net) return 0;
            units = Math.Min(units, Room(building));
            if (units <= 0) return 0;
            net.DistributeAmongStorage((float)units, out float stored);
            return stored;
        }
    }
}

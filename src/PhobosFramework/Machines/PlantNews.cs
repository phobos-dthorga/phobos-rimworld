using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Environment;
using Phobos.Framework.Mail;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A home's works that will not come right by themselves, for its reports (Framework 0.442.0; docs/development/radio-mail.md, ML19): what the alert says, said from afar.
/// Since Framework 0.812.0 (docs/development/machine-systems.md, slice 4) what the one alert says of every building machine of ours, a works or a machine on the
/// shared model, as the alert names them both. The core's since Framework 0.994.0, with the alert.
/// </summary>
[StaticConstructorOnStartup]
public static class PlantNews
{
    static PlantNews() => PhobosReports.AddStanding("the works", Of);

    static IEnumerable<PhobosNews> Of(Map home)
    {
        var troubles = new List<string>();
        foreach (Machines.IBuildingMachine machine in MapRegistry<Machines.IBuildingMachine>.On(home))
        {
            ThingWithComps building = machine.Building;
            if (building.Faction != Faction.OfPlayer) continue;
            troubles.Clear();
            machine.Troubles(troubles);
            if (troubles.Count == 0) continue;
            string trouble = string.Join(" ", troubles);
            // Seen in play (row 2857): a machine on the shared model, not only a works, told of from afar.
            if (machine is Machines.CompPhobosMachine && Seen.Wants("framework.report-machine", building)) Seen.Note("framework.report-machine", building, null, building.def.defName);
            yield return new PhobosNews("plant:" + building.thingIDNumber + ":" + trouble, "PhobosReports_Plant".Translate(building.LabelShort.Named("BUILDING"), trouble.Named("TROUBLE")).Resolve(), trouble: true);
        }
    }
}

using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Machines that will not come right by themselves (Framework 0.427.0, BS8): one has run out, or something in it is being harmed, or a badly worn part waits for it to be
/// let go cold. A machine set to off is left out, and so is trouble that has only just begun. Presentation only.
/// Since Framework 0.631.0 (docs/development/machine-systems.md, MS10) it is the one alert for every building machine of ours: a building on
/// the shared machine model is named with its troubles too (<see cref="Machines.CompPhobosMachine.Troubles"/>). Since Framework 0.812.0 (slice 4,
/// MS12) it walks one list, every building machine of ours on the map (<see cref="Machines.IBuildingMachine"/>), a works and a machine alike.
/// Since Framework 0.994.0 it is the core's: in the plants part it was there only with a mod that makes plants, so a generator hall in trouble was named by nobody.
/// Its full name stays as it was, since players' alert mods may have kept it.
/// </summary>
public class Alert_PhobosPlantTrouble : Alert_PhobosNamed
{
    public Alert_PhobosPlantTrouble() : base("PhobosPlant_AlertTrouble".Translate()) { }

    protected override TaggedString Intro => "PhobosPlant_AlertTroubleDesc".Translate();
    protected override int RecheckTicks => 250;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<Machines.IBuildingMachine> machines = MapRegistry<Machines.IBuildingMachine>.On(map);
            for (int i = 0; i < machines.Count; i++)
            {
                ThingWithComps building = machines[i].Building;
                if (building.Faction != Faction.OfPlayer) continue;
                troubles.Clear();
                machines[i].Troubles(troubles);
                if (troubles.Count == 0) continue;
                Name(building, "PhobosPlant_AlertTroubleLine".Translate(building.LabelShortCap.Named("BUILDING"), string.Join(" ", troubles).Named("TROUBLE")).Resolve());
            }
        }
    }

    readonly List<string> troubles = new();
}

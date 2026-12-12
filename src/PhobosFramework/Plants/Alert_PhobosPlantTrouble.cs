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
/// the shared machine model is named with its troubles too (<see cref="Machines.CompPhobosMachine.Troubles"/>).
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
            IReadOnlyList<CompPhobosPlant> plants = MapRegistry<CompPhobosPlant>.On(map);
            for (int i = 0; i < plants.Count; i++)
            {
                if (plants[i].parent.Faction != Faction.OfPlayer || plants[i].Trouble() is not { } trouble) continue;
                Name(plants[i].parent, "PhobosPlant_AlertTroubleLine".Translate(plants[i].parent.LabelShortCap.Named("BUILDING"), trouble.Named("TROUBLE")).Resolve());
            }
            IReadOnlyList<Machines.CompPhobosMachine> machines = MapRegistry<Machines.CompPhobosMachine>.On(map);
            for (int i = 0; i < machines.Count; i++)
            {
                troubles.Clear();
                machines[i].Troubles(troubles);
                if (troubles.Count == 0) continue;
                Name(machines[i].parent, "PhobosPlant_AlertTroubleLine".Translate(machines[i].parent.LabelShortCap.Named("BUILDING"), string.Join(" ", troubles).Named("TROUBLE")).Resolve());
            }
        }
    }

    readonly List<string> troubles = new();
}

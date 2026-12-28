using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// Names every holed store that is losing what it holds (Framework 0.742.0; docs/development/tank-farm.md, TF4: "a warning comes first"), with how fast,
/// so the player can see the loss and repair it before a fuel tank's spill catches or the tank is destroyed. Presentation only: it reads the rates the
/// breaches' last look found.
/// </summary>
public class Alert_PhobosTankLeaking : Alert_PhobosNamed
{
    public Alert_PhobosTankLeaking() : base("PhobosPlant_AlertLeaking".Translate(), AlertPriority.High) { }

    protected override TaggedString Intro => "PhobosPlant_AlertLeakingDesc".Translate();
    protected override int RecheckTicks => 250;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<CompPhobosPlantBreaches> tanks = MapRegistry<CompPhobosPlantBreaches>.On(map);
            for (int i = 0; i < tanks.Count; i++)
            {
                if (tanks[i].parent.Faction != Faction.OfPlayer || !tanks[i].Leaking) continue;
                foreach (string line in tanks[i].Lines())
                {
                    Name(tanks[i].parent, "PhobosPlant_AlertTroubleLine".Translate(tanks[i].parent.LabelShortCap.Named("BUILDING"), line.Named("TROUBLE")).Resolve());
                }
            }
        }
    }
}

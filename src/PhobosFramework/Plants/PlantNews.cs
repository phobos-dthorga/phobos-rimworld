using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Mail;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A home's works that will not come right by themselves, for its reports (Framework 0.442.0; docs/development/radio-mail.md, ML19): what the alert says, said from afar.</summary>
[StaticConstructorOnStartup]
public static class PlantNews
{
    static PlantNews() => PhobosReports.AddStanding("the works", Of);

    static IEnumerable<PhobosNews> Of(Map home)
    {
        foreach (CompPhobosPlant plant in MapRegistry<CompPhobosPlant>.On(home))
        {
            if (plant.parent.Faction != Faction.OfPlayer || plant.Trouble() is not { } trouble) continue;
            yield return new PhobosNews("plant:" + plant.parent.thingIDNumber + ":" + trouble, "PhobosReports_Plant".Translate(plant.parent.LabelShort.Named("BUILDING"), trouble.Named("TROUBLE")).Resolve(), trouble: true);
        }
    }
}

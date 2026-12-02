using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>The doors that may set off a flare-up when opened (Framework 0.405.0). Presentation only: it reads what
/// <see cref="MapComponent_PhobosFlareUps"/> has worked out.</summary>
public class Alert_PhobosFlareUp : Alert
{
    readonly List<GlobalTargetInfo> doors = new();

    public Alert_PhobosFlareUp()
    {
        defaultLabel = "PhobosFramework_AlertFlareUp".Translate();
        defaultPriority = AlertPriority.High;
    }

    public override AlertReport GetReport()
    {
        doors.Clear();
        foreach (Map map in Find.Maps)
        {
            if (MapComponent_PhobosFlareUps.For(map) is not { Doors.Count: > 0 } flareUps || !map.mapPawns.AnyColonistSpawned) continue;
            foreach (Building_Door door in flareUps.Doors)
            {
                if (door.Spawned && !door.Position.Fogged(map)) doors.Add(door);
            }
        }
        return doors.Count == 0 ? false : AlertReport.CulpritsAre(doors);
    }

    public override TaggedString GetExplanation() => "PhobosFramework_AlertFlareUpDesc".Translate(doors.Count.Named("COUNT"));
}

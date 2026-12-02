using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>The rooms people keep out of because of smoke or carbon monoxide (Framework 0.403.0), so work left undone there has its reason on
/// screen. Presentation only: it reads what <see cref="MapComponent_PhobosBadAir"/> has worked out.</summary>
public class Alert_PhobosBadAir : Alert
{
    readonly List<GlobalTargetInfo> places = new();

    public Alert_PhobosBadAir()
    {
        defaultLabel = "PhobosFramework_AlertBadAir".Translate();
        defaultPriority = AlertPriority.Medium;
    }

    public override AlertReport GetReport()
    {
        places.Clear();
        if (!BadAir.Any) return false;
        foreach (Map map in Find.Maps)
        {
            if (!map.mapPawns.AnyColonistSpawned || MapComponent_PhobosBadAir.For(map) is not { } air) continue;
            foreach ((Room _, IntVec3 cell) in air.SeenRooms) places.Add(new GlobalTargetInfo(cell, map));
        }
        return places.Count == 0 ? false : AlertReport.CulpritsAre(places);
    }

    public override TaggedString GetExplanation() => "PhobosFramework_AlertBadAirDesc".Translate(places.Count.Named("COUNT"));
}

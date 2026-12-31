using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>On a building whose plant has a well that fills by drying (<see cref="PlantWell.drying"/>): how near salt water it must lie.</summary>
public class CompProperties_PhobosDryingPan : CompProperties
{
    /// <summary>Cells from its edge to the salt water it is filled from.</summary>
    public int reach = 8;

    public CompProperties_PhobosDryingPan() => compClass = typeof(CompPhobosDryingPan);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.wells.Exists(static well => well.drying) != true) yield return "PhobosDryingPan: its plant has no well that dries";
        if (reach < 1) yield return "PhobosDryingPan: it reaches no water";
    }
}

/// <summary>Says how its salt comes on: the weather sets the pace (Framework 0.1055.0, HM141). It holds nothing of its own.</summary>
public sealed class CompPhobosDryingPan : ThingComp
{
    /// <summary>The share of its best day the sun and the air over a thing dry at now.</summary>
    public static double Share(Thing at)
    {
        if (!at.Spawned) return 0;
        Map map = at.Map;
        CellRect under = at.OccupiedRect();
        double open = under.Cells.Count(cell => !cell.Roofed(map)) / (double)under.Area;
        return SunDryingRule.Share(map.skyManager.CurSkyGlow, open, at.AmbientTemperature, map.weatherManager.RainRate, map.weatherManager.SnowRate);
    }

    public override string CompInspectStringExtra()
    {
        double share = Share(parent);
        return share <= 0 ? "PhobosDrying_Stands".Translate().Resolve() : "PhobosDrying_Pace".Translate(((float)share).ToStringPercent().Named("SHARE")).Resolve();
    }
}

/// <summary>A salt pan goes near salt water: the sea, or a salt lake another mod makes (Framework 0.1055.0, HM141).</summary>
public class PlaceWorker_PhobosSaltWater : PlaceWorker_NotUnderRoof
{
    public override AcceptanceReport AllowsPlacing(BuildableDef checkingDef, IntVec3 loc, Rot4 rot, Map map, Thing? thingToIgnore = null, Thing? thing = null)
    {
        AcceptanceReport open = base.AllowsPlacing(checkingDef, loc, rot, map, thingToIgnore, thing);
        if (!open.Accepted) return open;
        int reach = (checkingDef as ThingDef)?.GetCompProperties<CompProperties_PhobosDryingPan>()?.reach ?? 8;
        foreach (IntVec3 cell in GenAdj.OccupiedRect(loc, rot, checkingDef.Size).ExpandedBy(reach).ClipInsideMap(map))
        {
            if (cell.GetWaterBodyType(map) == WaterBodyType.Saltwater) return true;
        }
        return "PhobosDrying_NoSaltWater".Translate(reach.Named("CELLS")).Resolve();
    }
}

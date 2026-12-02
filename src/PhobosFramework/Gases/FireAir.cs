using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>How short of air a fire at a cell is (<see cref="FireAirRule"/>): the carbon monoxide its room holds stands for the air the fires
/// have used, or, where the Framework carries none of its own, the smoke at the cell and how enclosed it is.</summary>
public static class FireAir
{
    public static float StarvedAt(IntVec3 cell, Map map)
    {
        PhobosGasRulesDef rules = PhobosGasRulesDef.Current;
        return FireAirRule.Starved(SpentAt(cell, map), rules.fireStarvesFrom, rules.fireOutOfAirAt);
    }

    /// <summary>The share of used-up air a fire at this cell draws on, 0 to 1. A fire in a wall or a doorway draws on the best air beside it.</summary>
    static float SpentAt(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map)) return 0f;
        if (cell.GetRoom(map) is { IsDoorway: false }) return SpentInRoom(cell, map);
        float least = 1f;
        bool any = false;
        foreach (IntVec3 side in GenAdj.CardinalDirections)
        {
            IntVec3 beside = cell + side;
            if (!beside.InBounds(map) || beside.GetRoom(map) is not { IsDoorway: false }) continue;
            any = true;
            float spent = SpentInRoom(beside, map);
            if (spent < least) least = spent;
        }
        return any ? least : 0f;
    }

    static float SpentInRoom(IntVec3 cell, Map map)
    {
        PhobosGasDef? gas = PhobosGasRulesDef.Current.fireCarbonMonoxideGas;
        if (gas != null && PhobosGases.Source(gas) == GasSource.Own) return PhobosGases.Concentration(cell, map, gas);
        float smoke = PhobosGases.Density(cell, map, GasKind.Smoke);
        return smoke <= 0f ? 0f : smoke * PhobosGases.Enclosure(cell, map);
    }
}

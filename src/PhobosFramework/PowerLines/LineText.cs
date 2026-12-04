using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>Power lines' figures in the player's words (Framework 0.450.0).</summary>
public static class LineText
{
    public static string Cost(IEnumerable<ThingDefCountClass> cost) => cost.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true);

    public static string Watts(float watts) => "PhobosLine_Watts".Translate(watts.ToString("N0").Named("WATTS")).Resolve();
}

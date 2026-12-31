using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.Environment;

/// <summary>
/// On a good dug from the ground: it is the ore of a metal the game's own rock already gives as metal (Framework 0.1053.0;
/// docs/development/machines-and-chemistry/blast-furnace.md, HM191 to HM193). Our iron ore is steel's. It lies where the world's seed puts that metal
/// (<c>GenStep_PhobosSeedOre</c>), and a town's mine that digs the metal has the ore to sell too (D'thorga Industry).
/// </summary>
public class PhobosOreOf : DefModExtension
{
    public ThingDef? metal;

    static Dictionary<ThingDef, List<ThingDef>>? ores;

    /// <summary>The ores of a metal that installed mods have; most have none.</summary>
    public static IReadOnlyList<ThingDef> Of(ThingDef metal)
    {
        ores ??= DefDatabase<ThingDef>.AllDefsListForReading.Where(static def => def.GetModExtension<PhobosOreOf>()?.metal != null)
            .GroupBy(static def => def.GetModExtension<PhobosOreOf>().metal!).ToDictionary(static group => group.Key, static group => group.ToList());
        return ores.TryGetValue(metal, out List<ThingDef>? known) ? known : System.Array.Empty<ThingDef>();
    }

    public override IEnumerable<string> ConfigErrors()
    {
        if (metal == null) yield return "PhobosOreOf names no metal";
    }
}

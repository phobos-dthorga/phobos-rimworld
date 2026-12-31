using System.Collections.Generic;
using Phobos.Framework.Items;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// On an acid that takes the scale off steel before a press forges it (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, the owner's card "Acid pickles steel"). Where it
/// is stored, a smith's forgings come out as if they were a few levels better at it; without it the press works as before.
/// </summary>
public class PhobosPicklingExtension : DefModExtension
{
    /// <summary>What clean steel is worth to a smith, in levels of Crafting: fine forgings from 12, not 15. Authored.</summary>
    public const int SkillWorth = 3;

    /// <summary>The kilograms of steel one of it cleans.</summary>
    public float kilogramsEach = 60f;

    static ThingDef? acid;
    static bool looked;

    static ThingDef? Acid
    {
        get
        {
            if (looked) return acid;
            looked = true;
            return acid = DefDatabase<ThingDef>.AllDefsListForReading.Find(static def => def.HasModExtension<PhobosPicklingExtension>());
        }
    }

    /// <summary>How many it takes for so much steel: at least one.</summary>
    public static int Needed(float kilograms, float each) => each <= 0f ? 1 : Mathf.Max(1, Mathf.CeilToInt(kilograms / each));

    /// <summary>Uses the acid for a piece, if there is enough of it stored. Half a bath cleans nothing, so with too little none is used.</summary>
    public static bool Pickle(Thing press, float kilograms)
    {
        if (!press.Spawned || Acid is not { } def) return false;
        int needed = Needed(kilograms, def.GetModExtension<PhobosPicklingExtension>()!.kilogramsEach);
        if (press.Map.resourceCounter.GetCount(def) < needed || StockUse.Use(press.Map, def, needed) == 0) return false;
        if (Seen.Wants("chemistry.pickled", press)) Seen.Note("chemistry.pickled", press, def.defName, null, new[] { new KeyValuePair<string, double>("kilograms", kilograms), new KeyValuePair<string, double>("used", needed) });
        return true;
    }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Setup;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>How large a good's lumps are in a heap's picture.</summary>
public enum HeapGrain : byte { Coarse, Fine }

/// <summary>A good that warms by itself in a great heap (HM256).</summary>
public class HeapWarming
{
    /// <summary>A smaller heap never warms, and a smouldering one goes out below it.</summary>
    public float leastTonnes = 10f;
    /// <summary>Days until it smoulders at 20 C.</summary>
    public float days = 40f;
    /// <summary>The ID of a tick registered with SetupSettings that switches it off; none: always on.</summary>
    [NoTranslate] public string setting = "";
    public bool On => setting.Length == 0 || SetupSettings.Get(setting)?.Current == "true";
}

/// <summary>What may lie on a stockyard's heap: things, or whole categories. A new good is one of these, in XML.</summary>
public class PhobosHeapGoodsDef : Def
{
    public List<ThingDef> things = new();
    /// <summary>With everything under them.</summary>
    public List<ThingCategoryDef> categories = new();
    public HeapGrain grain = HeapGrain.Coarse;
    /// <summary>The colour of most lumps and of the rest; left out, the good's own.</summary>
    public Color? colour, colourTwo;
    public HeapWarming? warms;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (things.Count == 0 && categories.Count == 0) yield return "names no things and no categories, so nothing may lie on a heap by it";
        foreach (ThingDef thing in things.Where(thing => !HeapGoods.Fits(thing)))
            yield return "names " + thing.defName + ", which cannot be kept as a count: it rots, has quality or a stuff, weighs nothing or cannot be stored";
        if (warms is { } heat && (heat.days <= 0f || heat.leastTonnes < 0f)) yield return "warms in no days, or from less than nothing";
    }
}

public static class HeapGoods
{
    static Dictionary<ThingDef, PhobosHeapGoodsDef>? all;
    static Dictionary<ThingDef, PhobosHeapGoodsDef> All => all ??= Make();

    static Dictionary<ThingDef, PhobosHeapGoodsDef> Make()
    {
        var goods = new Dictionary<ThingDef, PhobosHeapGoodsDef>();
        // Everything named by itself first, in any Def, so another mod's row for its own chunk stands before the stone chunks' category. Then the first to name a good has it.
        foreach (PhobosHeapGoodsDef def in DefDatabase<PhobosHeapGoodsDef>.AllDefsListForReading)
            foreach (ThingDef thing in def.things)
                if (Fits(thing)) goods.TryAdd(thing, def);
        foreach (PhobosHeapGoodsDef def in DefDatabase<PhobosHeapGoodsDef>.AllDefsListForReading)
            foreach (ThingDef thing in def.categories.SelectMany(static category => category.DescendantThingDefs))
                if (Fits(thing)) goods.TryAdd(thing, def);
        return goods;
    }

    public static IReadOnlyCollection<ThingDef> Things => All.Keys;
    public static PhobosHeapGoodsDef? Of(ThingDef? def) => def != null && All.TryGetValue(def, out PhobosHeapGoodsDef? goods) ? goods : null;

    static Dictionary<ThingDef, string>? kinds;

    /// <summary>
    /// The stones a crusher breaks to one size are of one kind where a machine takes them for the same thing: limestone and marble, which both make lime. Named by what the machine
    /// makes of them, and worked out from the machines, so a kiln another mod adds counts too. Null for every other good.
    /// </summary>
    public static string? KindOf(ThingDef? def) => def != null && (kinds ??= MakeKinds()).TryGetValue(def, out string? kind) ? kind : null;

    static Dictionary<ThingDef, string> MakeKinds()
    {
        var made = new Dictionary<ThingDef, string>();
        foreach (PhobosPlantDef plant in DefDatabase<PhobosPlantDef>.AllDefsListForReading)
            foreach (PlantHatch hatch in plant.hatches.Where(static hatch => hatch.sized.Count > 0))
                foreach (PlantGood good in hatch.goods)
                    if (good.thing != null && All.ContainsKey(good.thing)) made.TryAdd(good.thing, hatch.substance);
        return made;
    }

    /// <summary>Whether it can become a number and come back the same.</summary>
    public static bool Fits(ThingDef def) => def.category == ThingCategory.Item && def.EverStorable(false) && !def.MadeFromStuff && def.BaseMass > 0f
        && !def.HasComp(typeof(CompRottable)) && !def.HasComp(typeof(CompQuality));
}

/// <summary>
/// What the yards' storage tabs offer is what the goods Defs name, so a good is added in one place; and nothing a heap cannot keep is offered, or it would lie at the loading end
/// for ever. Once, as the game starts.
/// </summary>
[StaticConstructorOnStartup]
public static class HeapGoodsStartup
{
    static HeapGoodsStartup()
    {
        foreach (ThingDef yard in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (!yard.HasComp(typeof(CompPhobosHeap)) || yard.building?.fixedStorageSettings?.filter is not { } filter) continue;
            foreach (ThingDef good in HeapGoods.Things) filter.SetAllow(good, true);
            NoOthers(filter);
            if (yard.building.defaultStorageSettings?.filter is { } usual) NoOthers(usual);
        }
    }

    static void NoOthers(ThingFilter filter)
    {
        foreach (ThingDef other in filter.AllowedThingDefs.Where(static def => HeapGoods.Of(def) == null).ToList()) filter.SetAllow(other, false);
    }
}

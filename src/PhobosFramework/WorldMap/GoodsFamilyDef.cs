using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>A good a recipe's "any material of this kind" is read as, for the input table (world industry IN12).</summary>
public class PhobosGoodsStandIn
{
    /// <summary>The kind of material, a StuffCategoryDef by name.</summary>
    public string stuff = "";
    /// <summary>The good read for it, a ThingDef by name.</summary>
    public string good = "";
}

/// <summary>
/// A family of goods (world industry IN10; Framework 0.769.0): about twenty of them divide every tradeable good, each naming one of the five kinds of
/// goods ships already reckon in. Data, so a mod adds a family with a Def of its own, or claims its goods for one of ours by name; a modder's
/// <see cref="PhobosGoodsFamilyExtension"/> on a good wins over every Def. Every name in the lists is a plain string, so one no installed mod has is
/// nothing. The sort itself is <see cref="GoodsSort"/>; <see cref="GoodsFamilies"/> runs it once at start-up.
/// </summary>
public class PhobosGoodsFamilyDef : Def
{
    public CargoKind cargo = CargoKind.Made;
    /// <summary>ThingCategoryDefs that place a good here, by name; a category below one counts, and the nearest named one wins.</summary>
    public List<string> categories = new();
    /// <summary>Broad ThingCategoryDefs that place a good here only when nothing firmer does.</summary>
    public List<string> weakCategories = new();
    /// <summary>StuffCategoryDefs that place a material here, by name.</summary>
    public List<string> stuffCategories = new();
    /// <summary>ThingDefs claimed by name, over their categories.</summary>
    public List<string> claims = new();
    /// <summary>Where a fuel goes that nothing firmer placed. One family should say so.</summary>
    public bool fuels;
    /// <summary>Where an explosive goes that nothing firmer placed (a bomb, a shell, a missile). One family should say so.</summary>
    public bool explosives;
    /// <summary>Where a building that packs up goes that nothing else placed. One family should say so.</summary>
    public bool buildings;
    /// <summary>The good read for a recipe's choice of a kind of material.</summary>
    public List<PhobosGoodsStandIn> standIns = new();
    /// <summary>The share of an ordinary town's output this family is [A]; the shares are divided by their sum, so they need not add to 1.</summary>
    public float makeShare;
    /// <summary>The share of an ordinary person's needs this family is [A].</summary>
    public float needShare;
    /// <summary>The smallest place that makes it in full (IN14).</summary>
    public TownSize leastPlace = TownSize.Village;
    /// <summary>The least tech level that makes or wants it in full.</summary>
    public TechLevel leastTech = TechLevel.Undefined;
    /// <summary>
    /// The ground sheet's yields that feed this family (world industry IN25 to IN27, Framework 0.772.0), by the names a sheet gives ("Ore", "Stone",
    /// "Fields", "Lime"): a town on ground that gives one makes more of it, on ground that gives none less. Empty: the ground does not matter.
    /// </summary>
    public List<string> groundYields = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (makeShare < 0f || needShare < 0f) yield return "makeShare and needShare must not be below 0";
        foreach (PhobosGoodsStandIn standIn in standIns)
            if (string.IsNullOrEmpty(standIn.stuff) || string.IsNullOrEmpty(standIn.good)) yield return "every stand-in needs both a stuff and a good";
    }

    /// <summary>The family as the game-free rules know it.</summary>
    public GoodsFamilyFigures ToFigures() => new()
    {
        Key = defName,
        Cargo = cargo,
        Categories = categories.ToList(),
        WeakCategories = weakCategories.ToList(),
        StuffCategories = stuffCategories.ToList(),
        Claims = claims.ToList(),
        Fuels = fuels,
        Explosives = explosives,
        Buildings = buildings,
        StuffStandIns = standIns.Where(s => !string.IsNullOrEmpty(s.stuff)).GroupBy(s => s.stuff).ToDictionary(g => g.Key, g => g.First().good),
        MakeShare = makeShare,
        NeedShare = needShare,
        LeastPlace = (int)leastPlace,
        LeastTech = (int)leastTech,
        GroundYields = groundYields.ToList(),
    };
}

/// <summary>
/// A modder's word on a good's family (world industry IN10): put on a ThingDef, it wins over every Def and the sort. <c>family</c> is a family Def's
/// name; one no Def has is passed over, and the good is sorted as if it had no extension.
/// </summary>
public class PhobosGoodsFamilyExtension : DefModExtension
{
    public string family = "";
}

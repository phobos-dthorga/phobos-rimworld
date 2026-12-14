using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>What kind of thing research unlocks, by the game's own flags, so that it holds for any mod's.</summary>
public enum JointThingKind { Plant, Food, Medicine, Drug, BodyPart, Surgery, Weapon, Turret, Apparel, Power, Bench, Floor, Vehicle }

/// <summary>One test of a <see cref="JointFieldDef"/>: it passes when any one of its lists matches.</summary>
public class JointFieldTest
{
    public List<JointThingKind> kinds = new();
    /// <summary>Thing categories, by name, so that one from a mod or an expansion that is not there is no error: the thing is in it, or in one below it.</summary>
    public List<string> categories = new();
    /// <summary>The architect tabs it may be built from, by name.</summary>
    public List<string> designations = new();
    /// <summary>The beginnings of words in its name: "pump" finds "pumps". They are looked for in its label and in its name in code, so they work in any language.</summary>
    [NoTranslate] public List<string> words = new();
    /// <summary>Words found only whole (Radio 0.475.1): "engine" finds "jet engine", never "missile engineering".</summary>
    [NoTranslate] public List<string> wholeWords = new();
    public float weight = 1f;

    /// <summary>Whether any of its words is among these, which are in small letters with a space before and after each.</summary>
    public bool Says(string text)
    {
        foreach (string word in words)
            if (text.Contains(" " + word, System.StringComparison.Ordinal)) return true;
        foreach (string word in wholeWords)
            if (text.Contains(" " + word + " ", System.StringComparison.Ordinal)) return true;
        return false;
    }

    public bool Passes(Def def, string text)
    {
        foreach (JointThingKind kind in kinds)
            if (Is(def, kind)) return true;
        if (designations.Count > 0 && def is BuildableDef { designationCategory: { } tab } && designations.Contains(tab.defName)) return true;
        return def is ThingDef thing && InCategory(thing, categories) || Says(text);
    }

    /// <summary>Whether a thing is in one of these categories, by name, or in one below it.</summary>
    public static bool InCategory(ThingDef thing, List<string> categories)
    {
        if (categories.Count > 0 && thing.thingCategories is { } of)
            foreach (ThingCategoryDef category in of)
                if (categories.Contains(category.defName) || category.Parents.Any(above => categories.Contains(above.defName))) return true;
        return false;
    }

    static bool Is(Def def, JointThingKind kind) => def switch
    {
        TerrainDef => kind == JointThingKind.Floor,
        RecipeDef recipe => kind == JointThingKind.Surgery && recipe.IsSurgery,
        ThingDef thing => kind switch
        {
            JointThingKind.Plant => thing.plant != null,
            JointThingKind.Food => thing.IsNutritionGivingIngestible && !thing.IsDrug && thing.plant == null,
            JointThingKind.Medicine => thing.IsMedicine,
            JointThingKind.Drug => thing.IsDrug,
            JointThingKind.BodyPart => thing.isTechHediff,
            JointThingKind.Weapon => thing.IsWeapon,
            JointThingKind.Turret => thing.building is { IsTurret: true },
            JointThingKind.Apparel => thing.IsApparel,
            JointThingKind.Power => thing.comps.Any(comp => comp is CompProperties_Battery || comp.compClass != null && typeof(CompPowerPlant).IsAssignableFrom(comp.compClass)),
            JointThingKind.Bench => thing.IsWorkTable,
            // Vehicles come from another framework, which this mod does not need: its kinds of Def are known by their name.
            JointThingKind.Vehicle => thing.GetType() != typeof(ThingDef) && thing.GetType().Name.StartsWith("Vehicle", System.StringComparison.Ordinal),
            _ => false,
        },
        _ => false,
    };
}

/// <summary>
/// A field of research (Radio 0.161.0; docs/development/radio-data-links.md, DL63 and DL64): which projects are in it, which towns are good at it, and what a paper
/// in it measures. A modder adds one with a Def; nothing in code names one.
/// </summary>
public class JointFieldDef : Def
{
    /// <summary>How a project is known to be in it: everything the project unlocks goes by every test, and counts with the weight of the best that passes.</summary>
    public List<JointFieldTest> tests = new();
    /// <summary>
    /// Research projects, by name, that are in it whatever they unlock (Radio 0.382.0): the game's and its expansions' own, so they are always where a person would
    /// look for them, and any a modder adds. Names, so one from a mod or an expansion that is not there is no error. A name two fields pin goes to the first in order.
    /// </summary>
    [NoTranslate] public List<string> projects = new();
    /// <summary>Where it stands among the others, the lowest first.</summary>
    public int order;
    public ThingDef? iconThing;

    /// <summary>How often a town is good at it, beside the others.</summary>
    public float commonality = 1f;
    /// <summary>What that is multiplied by where it is freezing or hot on average, by the sea, among large hills or mountains, and where things grow most of the year.</summary>
    public float cold = 1f, hot = 1f, coast = 1f, hills = 1f, fertile = 1f;
    /// <summary>The least tech level of a faction whose towns may be good at it.</summary>
    public TechLevel leastTech = TechLevel.Undefined;

    /// <summary>The thing categories, by name, a town good at it asks samples of (Radio 0.165.0); none, and it asks for none.</summary>
    public List<string> samples = new();
    /// <summary>The skill in which a faction's own doctor (Medicine) or mechanic (Construction) is better after a project in this field finished together (DL69).</summary>
    public SkillDef? helperSkill;

    /// <summary>How its papers' figures are drawn, what they may show up the side, and against what along the foot.</summary>
    public JointFigure figure;
    [MustTranslate] public List<string> measures = new();
    [MustTranslate] public List<string> against = new();

    static List<JointFieldDef>? inOrder;
    public static List<JointFieldDef> InOrder => inOrder ??= DefDatabase<JointFieldDef>.AllDefsListForReading.OrderBy(each => each.order).ThenBy(each => each.defName).ToList();

    public Texture2D? Icon => iconThing?.uiIcon;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (tests.Count == 0) yield return "a field needs tests, or no project is ever in it";
        if (measures.Count == 0 || against.Count == 0) yield return "a field needs measures and against, for its papers' figures";
    }
}

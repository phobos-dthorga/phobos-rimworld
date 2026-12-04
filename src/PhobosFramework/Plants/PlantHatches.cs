using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>A thing people carry in or out, and the kilograms of the substance in one of it.</summary>
public class PlantGood
{
    public ThingDef? thing;
    /// <summary>0 for what one of it weighs.</summary>
    public float kilograms;
    /// <summary>Not brought until the player says so: marble makes lime as limestone does, and is worth more.</summary>
    public bool startOff;

    public double Kilograms => kilograms > 0f ? kilograms : thing?.BaseMass ?? 0f;
}

/// <summary>
/// Where goods go in or come out of one store of a plant (Framework 0.426.0). Haulers keep an inlet filled and empty an outlet by themselves; the player may stop either,
/// and choose which goods are brought.
/// </summary>
public class PlantHatch
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";
    /// <summary>What is brought, the first that can be had first; or, for an outlet, the one thing that comes out.</summary>
    public List<PlantGood> goods = new();
    /// <summary>Goods come out here.</summary>
    public bool gives;
    /// <summary>An inlet is filled once it is down to this share.</summary>
    public float askBelow = 0.6f;
    /// <summary>An outlet is emptied once this many are ready, or it is full.</summary>
    public int load = 10;
    /// <summary>The sound of goods going in or coming out here; none, and they sound as they do set down anywhere.</summary>
    public SoundDef? sound;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Vessel(vessel);
        string who = "the hatch on " + vessel;
        if (at < 0 || !plant.vessels[at].store) yield return who + " is on no store of the plant";
        if (!plant.substances.Contains(substance)) yield return who + " is for " + substance + ", which the plant has not";
        if (goods.Count == 0 || goods.Any(good => good.thing == null)) yield return who + " names no goods, or goods that are not there";
        if (gives && goods.Count != 1) yield return who + " gives more than one kind of thing";
        if (goods.Any(good => good.thing != null && good.Kilograms <= 0)) yield return who + " has goods that weigh nothing";
    }
}

/// <summary>A store that fills itself: water from the plant's own well (Framework 0.426.0).</summary>
public class PlantWell
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";
    public float kilogramsPerDay;
    /// <summary>A bucket on a rope needs no electricity.</summary>
    public bool unpowered;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Vessel(vessel);
        if (at < 0 || !plant.vessels[at].store) yield return "the well on " + vessel + " is on no store of the plant";
        if (!plant.substances.Contains(substance)) yield return "the well on " + vessel + " is for " + substance + ", which the plant has not";
        if (kilogramsPerDay <= 0f) yield return "the well on " + vessel + " gives nothing";
    }
}

/// <summary>What mending a part takes (Framework 0.426.0, BS5; <see cref="PlantMendRule"/>).</summary>
public class PlantPartService
{
    [NoTranslate] public string part = "";
    /// <summary>The materials of a whole new one; mending takes the share that is worn.</summary>
    public List<ThingDefCountClass> costList = new();
    /// <summary>The work of a whole new one, in the game's work units.</summary>
    public float work = 1000f;
    public int constructionSkill;
    /// <summary>It is changed whole, never mended, and gives back this share of its materials.</summary>
    public bool whole;
    public float givesBack = 0.25f;
    /// <summary>It can be touched only while this vessel is cooler than <see cref="coolBelow"/> °C; none, and it can be mended at work.</summary>
    [NoTranslate] public string coolVessel = "";
    public float coolBelow = 60f;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        if (plant.Part(part) < 0) yield return "the service of " + part + " is for no part of the plant";
        if (costList.Count == 0 || costList.Any(line => line.thingDef == null)) yield return "the service of " + part + " takes nothing, or materials that are not there";
        if (coolVessel != "" && plant.Vessel(coolVessel) < 0) yield return "the service of " + part + " waits for " + coolVessel + ", which the plant has not";
    }
}

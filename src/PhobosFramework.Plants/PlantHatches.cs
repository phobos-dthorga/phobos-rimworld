using System;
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
    /// <summary>What one of it is made of, by mass, when it is more than the hatch's one substance (Framework 0.669.0): chemfuel is a light, a middle and a
    /// heavy cut. Each names the hatch's substance or one of its <see cref="PlantHatch.with"/>. None: all of it is the hatch's substance.</summary>
    public List<PlantGoodPart> mixture = new();

    public double Kilograms => kilograms > 0f ? kilograms : thing?.BaseMass ?? 0f;
}

/// <summary>One substance of a <see cref="PlantGood"/> that is a mixture, and its share of the good by mass.</summary>
public class PlantGoodPart
{
    [NoTranslate] public string substance = "";
    public float share;
}

/// <summary>
/// Where goods go in or come out of one store of a plant (Framework 0.426.0). Haulers keep an inlet filled and empty an outlet by themselves; the player may stop either,
/// and choose which goods are brought.
/// </summary>
public class PlantHatch
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";
    /// <summary>More substances that are the same goods (Framework 0.669.0): counted with <see cref="substance"/> in the store, and taken out with it. A still's
    /// chemfuel holds its light and heavy cuts as well as its middle one.</summary>
    [NoTranslate] public List<string> with = new();
    /// <summary>What is brought, the first that can be had first; or, for an outlet, the one thing that comes out.</summary>
    public List<PlantGood> goods = new();
    /// <summary>Goods come out here.</summary>
    public bool gives;
    /// <summary>
    /// Goods go in and come out here (Framework 0.741.0; docs/development/tank-farm.md, TF2): a tank between the works that fill it and whoever uses its goods.
    /// Its store holds one of its goods at a time (<see cref="OneGoodRule"/>), and haulers keep it by the player's levels (<see cref="TwoWayHatchRule"/>).
    /// </summary>
    public bool both;
    /// <summary>For a hatch both ways, how many of its goods haulers leave about the map for whoever uses them, until the player says otherwise.</summary>
    public int keepOut = 25;
    /// <summary>
    /// For a store used only under one option of a control (Framework 0.1029.0): both keys, and nobody fills it by themselves while another option is chosen. A
    /// boiler set to wood takes no chemfuel. None, and it is filled whatever the controls say. An order by hand still fills it.
    /// </summary>
    [NoTranslate] public string control = "", option = "";
    /// <summary>The upgrade that brings this store, by its defName (Framework 0.1050.0): nobody fills it until that is fitted. A kiln's standby drive has a tank of its own.</summary>
    [NoTranslate] public string needs = "";
    /// <summary>An inlet is filled once it is down to this share.</summary>
    public float askBelow = 0.6f;
    /// <summary>An outlet is emptied once this many are ready, or it is full.</summary>
    public int load = 10;
    /// <summary>What is changed in the plant while most of what this store holds was broken to one size by a crusher (Framework 0.1068.0, HM255): even lumps heat through evenly.</summary>
    public List<PlantChange> sized = new();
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
        if (gives && both) yield return who + " gives and is both ways: a hatch both ways gives already";
        if ((control != "" || option != "") && (plant.Control(control) is not (>= 0 and var by) || !plant.controls[by].options.Exists(each => each.key == option)))
            yield return who + " is filled only with " + option + " of " + control + ", which is no option of a control of the plant";
        if (sized.Count > 0)
        {
            if (gives || both) yield return who + " changes something for crushed goods, and is no inlet";
            var wrong = new List<string>();
            PlantCheck.CheckChanges(plant, sized, who, wrong);
            foreach (string each in wrong) yield return each;
        }
        if (both && keepOut < 0) yield return who + " keeps fewer than none out";
        if (goods.Any(good => good.thing != null && good.Kilograms <= 0)) yield return who + " has goods that weigh nothing";
        foreach (string other in with.Where(other => !plant.substances.Contains(other))) yield return who + " counts " + other + ", which the plant has not";
        foreach (PlantGood good in goods.Where(good => good.mixture.Count > 0))
        {
            if (good.mixture.Any(part => part.substance != substance && !with.Contains(part.substance)))
                yield return who + " has " + good.thing?.defName + " made of a substance the hatch does not count";
            if (Math.Abs(good.mixture.Sum(part => part.share) - 1f) > 0.001f) yield return who + " has " + good.thing?.defName + " whose shares do not make one";
        }
    }

    /// <summary>Every substance counted as these goods, the hatch's own first.</summary>
    public List<int> Substances(PlantRun run)
    {
        var all = new List<int> { run.SubstanceOf(substance) };
        foreach (string other in with) all.Add(run.SubstanceOf(other));
        return all;
    }

    /// <summary>What one good is made of, by its place in the plant's substances: its mixture's, or the hatch's own substance.</summary>
    public List<int> MadeOf(PlantRun run, PlantGood good)
    {
        if (good.mixture.Count == 0) return new List<int> { run.SubstanceOf(substance) };
        var made = new List<int>();
        foreach (PlantGoodPart part in good.mixture) made.Add(run.SubstanceOf(part.substance));
        return made;
    }

    /// <summary>The shares by mass of one good over <see cref="Substances"/>, or null where it is all the hatch's substance.</summary>
    public List<double>? Shares(PlantGood? good)
    {
        if (good == null || good.mixture.Count == 0) return null;
        var shares = new List<double>();
        foreach (string name in new[] { substance }.Concat(with)) shares.Add(good.mixture.Where(part => part.substance == name).Sum(part => (double)part.share));
        return shares;
    }
}

/// <summary>
/// The player's levels for a hatch both ways (Framework 0.741.0, TF2; <see cref="TwoWayHatchRule"/>), kept by its store. The steps are the buttons the window
/// offers; every one is authored.
/// </summary>
public sealed class HatchLevels : IExposable
{
    public static readonly float[] FillSteps = { 0.25f, 0.5f, 0.75f, 1f }, KeepSteps = { 0f, 0.1f, 0.25f, 0.5f };
    public static readonly int[] OutSteps = { 0, 25, 75, 150 };

    /// <summary>Haulers bring goods in while the store is below this share of full.</summary>
    public float fillTo = 1f;
    /// <summary>They take goods out only while it holds more than this share.</summary>
    public float keepAtLeast;
    /// <summary>How many of its goods they leave about the map.</summary>
    public int keepOut;
    /// <summary>
    /// How the store shares with another mod's tanks it is joined to both ways (Framework 0.745.0, TF6; the owner's card tf-pipeline-flow, "A switch per
    /// tank"): evening out with them until the player says otherwise.
    /// </summary>
    public LinkShare pipeline = LinkShare.Even;

    public void ExposeData()
    {
        Scribe_Values.Look(ref fillTo, "PhobosHatch_fillTo", 1f);
        Scribe_Values.Look(ref keepAtLeast, "PhobosHatch_keepAtLeast");
        Scribe_Values.Look(ref keepOut, "PhobosHatch_keepOut");
        Scribe_Values.Look(ref pipeline, "PhobosHatch_pipeline", LinkShare.Even);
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
    /// <summary>The upgrade that brings this well, by its defName (Framework 0.1055.0): a saturator's brine bore. None, and it comes with the building.</summary>
    [NoTranslate] public string needs = "";
    /// <summary>
    /// It fills by drying in the sun (Framework 0.1055.0, <see cref="SunDryingRule"/>): <see cref="kilogramsPerDay"/> is what a whole day of hot clear noon would leave. The building needs
    /// CompProperties_PhobosDryingPan, which says its pace.
    /// </summary>
    public bool drying;

    public IEnumerable<string> ConfigErrors(PlantSpec plant)
    {
        int at = plant.Vessel(vessel);
        if (at < 0 || !plant.vessels[at].store) yield return "the well on " + vessel + " is on no store of the plant";
        if (!plant.substances.Contains(substance)) yield return "the well on " + vessel + " is for " + substance + ", which the plant has not";
        if (kilogramsPerDay <= 0f) yield return "the well on " + vessel + " gives nothing";
        if (needs != "" && DefDatabase<Upgrades.PhobosBuildingUpgradeDef>.GetNamedSilentFail(needs) == null) yield return "the well on " + vessel + " needs an upgrade no Def is called: " + needs;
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

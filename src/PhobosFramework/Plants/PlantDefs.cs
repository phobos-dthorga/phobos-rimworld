using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// One state of one compound (Framework 0.423.0; docs/development/building-systems.md, BS1): water and steam are two. Other mods add their own in XML, with
/// measured figures and where they come from; what a reaction gives and where it stops is worked out from them. Saves hold its defName.
/// </summary>
public class PhobosSubstanceDef : Def
{
    public SubstanceFigures figures = new();
    /// <summary>Its colour in pipes, in the building's window and through its porthole.</summary>
    public Color colour = Color.white;
    /// <summary>Where the figures come from; one that is ours says "authored".</summary>
    [NoTranslate] public string source = "";

    public static SubstanceFigures? FiguresOf(string name) => DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(name)?.figures;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var problems = new List<string>();
        PlantCheck.Make(defName, figures, problems);
        foreach (string problem in problems) yield return problem;
        if (source.NullOrEmpty()) yield return "does not say where its figures come from (source)";
    }
}

/// <summary>A reaction: what it uses and makes and how fast (<see cref="ReactionFigures"/>). One whose atoms do not balance is a config error.</summary>
public class PhobosReactionDef : Def
{
    public ReactionFigures figures = new();
    [NoTranslate] public string source = "";

    public static ReactionFigures? FiguresOf(string name) => DefDatabase<PhobosReactionDef>.GetNamedSilentFail(name)?.figures;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        var problems = new List<string>();
        var substances = new List<Substance>();
        foreach (string name in figures.uses.Concat(figures.makes).Concat(figures.leansOn).Select(amount => amount.substance).Distinct())
        {
            SubstanceFigures? found = PhobosSubstanceDef.FiguresOf(name);
            if (found == null) problems.Add("no substance is called " + name);
            // A substance with figures that are wrong says so itself.
            else if (PlantCheck.Make(name, found, new List<string>()) is { } made) substances.Add(made);
        }
        if (problems.Count == 0) PlantCheck.CheckReaction(defName, figures, substances, problems);
        foreach (string problem in problems) yield return problem;
        if (source.NullOrEmpty()) yield return "does not say where its figures come from (source)";
    }
}

/// <summary>
/// One building's works (<see cref="PlantSpec"/>): its vessels, devices, parts, controls and readings, named by a building's
/// <see cref="CompProperties_PhobosPlant"/>. Everything wrong with it is said when the game starts.
/// </summary>
public class PhobosPlantDef : Def
{
    public PlantSpec plant = new();
    /// <summary>The live picture in the building's window; none, and the window has its figures alone.</summary>
    public PlantViewSpec view = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string problem in PlantCheck.Problems(plant, PhobosSubstanceDef.FiguresOf, PhobosReactionDef.FiguresOf)) yield return problem;
        foreach (string problem in view.Problems(plant)) yield return problem;
    }
}

/// <summary>
/// On a <see cref="PhobosBuildingUpgradeDef"/>: the figures of the plant it changes while fitted (BS7). It gives no bonus of its own; a second stack is a
/// stack's rating doubled, and what that is worth depends on what holds the works back.
/// </summary>
public class PhobosPlantChangesExtension : DefModExtension
{
    public List<PhobosPlantDef> plants = new();
    public List<PlantChange> changes = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (plants.Count == 0 || changes.Count == 0) yield return "PhobosPlantChangesExtension names no plant or changes nothing";
        foreach (PhobosPlantDef plant in plants)
        {
            if (plant == null) continue;
            var problems = new List<string>();
            PlantCheck.CheckChanges(plant.plant, changes, "an upgrade", problems);
            foreach (string problem in problems) yield return plant.defName + ": " + problem;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>One figure an upgrade sets on its building, by name: the building's comp asks for it (<see cref="CompPhobosBuildingUpgrades.Figure"/>).</summary>
public class PhobosUpgradeFigure
{
    public string name = "";
    public float value;
}

/// <summary>
/// An upgrade fitted to a placed building (D'thorga Framework 0.210.0; docs/development/vehicle-service-yard.md, "Building upgrades"; owner,
/// 20 Nov 2026: a charging point "as an upgrade, if possible? ... perhaps even a Framework of some kind"). Data, not code: which buildings it
/// fits, what it costs and takes to fit, what it needs first, and what it changes, either a named ability a comp asks for ("charges
/// vehicles") or a figure by name ("pumpPerHour"). A building takes upgrades by carrying <see cref="CompProperties_PhobosBuildingUpgrades"/>;
/// other modders add upgrades in XML. A mechanic brings the materials and does the work, as for a vehicle fitting.
/// </summary>
public class PhobosBuildingUpgradeDef : Def
{
    /// <summary>The buildings it can be fitted to. Each must carry <see cref="CompProperties_PhobosBuildingUpgrades"/>.</summary>
    public List<ThingDef> buildings = new();
    /// <summary>What fitting it costs, brought to the building before the work starts.</summary>
    public List<ThingDefCountClass> costList = new();
    /// <summary>The work to fit it, in the game's work units (as a building's WorkToBuild).</summary>
    public float work = 1000f;
    /// <summary>The Construction skill a colonist needs to fit or take it off.</summary>
    public int constructionSkill;
    public ResearchProjectDef? researchPrerequisite;
    /// <summary>An upgrade that must be fitted first: this one builds on it.</summary>
    public PhobosBuildingUpgradeDef? prerequisite;
    /// <summary>Abilities it gives the building, by name, for the building's own comps to ask for.</summary>
    public List<string> grants = new();
    /// <summary>Figures it sets on the building, by name. Where two fitted upgrades set one, the larger is used.</summary>
    public List<PhobosUpgradeFigure> figures = new();
    /// <summary>
    /// Factors on the parameters of the building's machine systems (Framework 0.795.0; docs/development/machine-systems.md, the finishing plan's
    /// step 2), in the words a vehicle's fittings use: a system's defName (empty for every system with that parameter), the parameter, the
    /// factor, and the label its Machine tab shows. Two fitted upgrades on one parameter both count, multiplied.
    /// </summary>
    public List<ParameterFactorSpec> parameterFactors = new();
    /// <summary>The least a machine system's parameter may be while it is fitted, as a vehicle fitting's floors; the highest of them counts.</summary>
    public List<ParameterFloorSpec> parameterFloors = new();
    /// <summary>The share of its materials taking it off gives back (authored, as a vehicle fitting's removal).</summary>
    public float refundShare = 0.5f;
    /// <summary>The share of its work taking it off takes.</summary>
    public float removeWorkShare = 0.5f;
    /// <summary>A picture drawn over the building while it is fitted; none where the inspect text is enough.</summary>
    public GraphicData? overlay;
    /// <summary>
    /// A small picture of the upgrade itself (Framework 0.972.0; docs/development/fittings-catalogue.md, FG9), drawn beside its words on its card, as a
    /// vehicle fitting's is: for one that sits inside its building, so the building looks the same with it.
    /// </summary>
    [NoTranslate] public string? iconPath;
    /// <summary>False for one no longer offered (0.416.0): a building that has it keeps it, and it can be taken off.</summary>
    public bool offered = true;
    /// <summary>The overlay's height above the building (authored: just over it).</summary>
    public float overlayAltitude = 0.04f;
    /// <summary>
    /// Upgrades whose overlay is not drawn while this one is fitted (Framework 0.541.0): where this one's picture takes the other's place, as the
    /// radio jammer's taller mast carries the radar horns its short pole held.
    /// </summary>
    public List<PhobosBuildingUpgradeDef> hidesOverlayOf = new();
    /// <summary>
    /// Upgrades that fill the same place on the building (Framework 0.580.0, the harbour board's signal mast or its screen): while one of them is fitted, this one
    /// waits until it comes off. Named on either side is enough; <see cref="Rival"/> reads both.
    /// </summary>
    public List<PhobosBuildingUpgradeDef> inPlaceOf = new();

    /// <summary>Whether this one and that one fill the same place, named on either side.</summary>
    public bool Rival(PhobosBuildingUpgradeDef other) => other != this && (inPlaceOf.Contains(other) || other.inPlaceOf.Contains(this));
    // Those that hide this one's overlay, worked out on first draw (a list of none for nearly all).
    List<PhobosBuildingUpgradeDef>? hiddenBy;

    [Unsaved] Graphic? overlayGraphic;
    [Unsaved] Texture2D? icon;
    [Unsaved] bool iconSought;

    /// <summary>The overlay, made on first use on the main thread (pictures cannot be loaded while Defs are read).</summary>
    public Graphic? OverlayGraphic => overlay == null ? null : overlayGraphic ??= overlay.Graphic;

    /// <summary>The small picture, looked for once, on first draw; none where it names none or no loaded mod has it, so a card without one keeps its words' full width.</summary>
    public Texture2D? Icon
    {
        get
        {
            if (iconSought) return icon;
            iconSought = true;
            return icon = iconPath.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(iconPath, reportFailure: false);
        }
    }

    public bool Researched => researchPrerequisite == null || researchPrerequisite.IsFinished;

    /// <summary>Whether its overlay is drawn beside these fitted upgrades: not when one of them hides it.</summary>
    public bool OverlayShownWith(System.Func<PhobosBuildingUpgradeDef, bool> fitted)
    {
        hiddenBy ??= DefDatabase<PhobosBuildingUpgradeDef>.AllDefsListForReading.Where(other => other.hidesOverlayOf.Contains(this)).ToList();
        for (int i = 0; i < hiddenBy.Count; i++)
            if (fitted(hiddenBy[i])) return false;
        return true;
    }

    public bool Sets(string figure) => figures.Any(f => f.name == figure);

    /// <summary>The cost as plain pairs, for the rules.</summary>
    public IEnumerable<(ThingDef what, int count)> Cost => costList.Where(line => line.thingDef != null).Select(line => (line.thingDef, line.count));

    /// <summary>The cost in the player's words, "steel x40, components x2", or "nothing".</summary>
    public string CostText => costList.Count == 0 ? "PhobosUpgrade_CostNothing".Translate().Resolve()
        : costList.Where(line => line.thingDef != null).Select(line => line.thingDef.label + " x" + line.count).ToCommaList(useAnd: true);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (buildings.Count == 0) yield return "names no building to fit";
        foreach (ThingDef building in buildings)
        {
            if (building?.GetCompProperties<CompProperties_PhobosBuildingUpgrades>() == null)
            {
                yield return "names " + (building?.defName ?? "a missing building") + ", which has no CompProperties_PhobosBuildingUpgrades";
            }
        }
        if (work < 0f) yield return "has negative work";
        if (prerequisite == this) yield return "needs itself first";
        foreach (PhobosUpgradeFigure figure in figures)
        {
            if (figure.name.NullOrEmpty()) yield return "sets a figure with no name";
        }
        // A factor or floor that no building it fits could read would promise the player something that never happens.
        foreach (ParameterFactorSpec spec in parameterFactors)
        {
            if (spec.factor <= 0f) yield return "gives " + spec.parameter + " a factor of nought or less";
            if (!AnyMachineHas(spec.system, spec.parameter)) yield return "moves " + Named(spec.system, spec.parameter) + ", which no machine of its buildings has";
        }
        foreach (ParameterFloorSpec spec in parameterFloors)
        {
            if (!AnyMachineHas(spec.system, spec.parameter)) yield return "holds up " + Named(spec.system, spec.parameter) + ", which no machine of its buildings has";
        }
    }

    static string Named(string system, string parameter) => system.NullOrEmpty() ? parameter : system + "/" + parameter;

    /// <summary>Whether a machine system of one of its buildings has this parameter: the one named, or any where none is named.</summary>
    bool AnyMachineHas(string system, string parameter)
    {
        foreach (ThingDef building in buildings)
        {
            if (building?.GetCompProperties<CompProperties_PhobosMachine>() is not { } machine) continue;
            foreach (PhobosBuildingSystemDef spec in machine.systems)
            {
                if (spec != null && (system.NullOrEmpty() || spec.defName == system) && spec.parameters.values.ContainsKey(parameter)) return true;
            }
        }
        return false;
    }

    /// <summary>Whether it moves any machine parameter, so a machine on its building is looked at again when it is fitted or taken off.</summary>
    public bool MovesParameters => parameterFactors.Count > 0 || parameterFloors.Count > 0;

    /// <summary>The upgrades that fit each kind of building, worked out once.</summary>
    static Dictionary<ThingDef, List<PhobosBuildingUpgradeDef>>? byBuilding;

    static readonly List<PhobosBuildingUpgradeDef> None = new();

    public static List<PhobosBuildingUpgradeDef> For(ThingDef building)
    {
        if (byBuilding == null)
        {
            byBuilding = new Dictionary<ThingDef, List<PhobosBuildingUpgradeDef>>();
            foreach (PhobosBuildingUpgradeDef def in DefDatabase<PhobosBuildingUpgradeDef>.AllDefsListForReading)
            {
                if (!def.offered) continue;
                foreach (ThingDef fits in def.buildings)
                {
                    if (fits == null) continue;
                    if (!byBuilding.TryGetValue(fits, out List<PhobosBuildingUpgradeDef>? list)) byBuilding[fits] = list = new List<PhobosBuildingUpgradeDef>();
                    list.Add(def);
                }
            }
        }
        return byBuilding.TryGetValue(building, out List<PhobosBuildingUpgradeDef>? found) ? found : None;
    }
}

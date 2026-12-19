using Verse;

// The words a fitted thing uses to move a machine's parameters, shared by vehicles' fittings and tunes and buildings' upgrades (Framework
// 0.795.0; docs/development/machine-systems.md, the finishing plan's step 2; the owner's card of 12 Dec 2026, "one vocabulary, two thin Defs").
// Moved here from PhobosFramework.Vehicles with their namespace and names kept, so every Def that writes them reads as before. The arithmetic
// is ParameterFitRule.
namespace Phobos.VehicleSystems;

/// <summary>A factor on a system's parameter, by the parameter's name (radiatorRate, alternatorAmps). Name the system where several
/// have a parameter of that name: heatAtFullLoad is the engine's, and the gearbox's too.</summary>
public class ParameterFactorSpec
{
    /// <summary>The system's defName; empty for every system with this parameter.</summary>
    public string system = "";
    public string parameter = "";
    public float factor = 1f;
    /// <summary>What the parameter is, in a player's words, for the Engineer display mode's figures and a building's Machine tab; a factor
    /// without one is not listed.</summary>
    [MustTranslate] public string label = "";
}

/// <summary>The least a system's parameter may be while the fitted thing stands (Framework, aircraft service-life upgrades): a kit that
/// adds a capability raises its figure from 0 to 1, where a factor could not. The highest floor among the fitted things counts.</summary>
public class ParameterFloorSpec
{
    /// <summary>The system's defName; empty for every system with this parameter.</summary>
    public string system = "";
    public string parameter = "";
    public float value = 1f;
}

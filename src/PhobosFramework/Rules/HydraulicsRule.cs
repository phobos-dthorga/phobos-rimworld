namespace Phobos.Framework.Rules;

/// <summary>
/// How hard the player has hydraulics run (Framework 0.785.0; the owner's card wm-hydraulic-figures of 18 Dec 2026: "A setting to be decided by
/// the player, with keep them as built, to be the default"). The card's three options as the setting's three steps.
/// </summary>
public enum HydraulicFigures
{
    /// <summary>Half the heat, dirt and hose ageing: pauses and services come half as often.</summary>
    Gentler,

    /// <summary>The authored figures (docs/development/vehicle-working-machines.md, "As built").</summary>
    AsBuilt,

    /// <summary>Twice them: the oil runs hot even below freezing outside.</summary>
    Harsher,
}

/// <summary>The arithmetic of the hydraulics' player figures, game-free (Framework 0.785.0; docs/development/vehicle-working-machines.md).</summary>
public static class HydraulicsRule
{
    /// <summary>What the working heat, the filter's dirt and the hoses' ageing are multiplied by at this step: 0.5, 1 or 2. The heat at its
    /// steady state moves with it, since the cooler brings the oil back toward the air at its own pace (45 degrees above the air as built).</summary>
    public static double Pace(HydraulicFigures figures) => figures switch
    {
        HydraulicFigures.Gentler => FigureSteps.Gentler,
        HydraulicFigures.Harsher => FigureSteps.Harsher,
        _ => 1.0,
    };

    /// <summary>
    /// The share of the pump's flow each job gets with this many running at once (Framework 0.785.0; the owner's card wm-flow-sharing of 18 Dec
    /// 2026, "Build it now, for every machine"): one job, or none, the whole of it; two jobs half each, three a third. A simplification [A]: a real
    /// pump's flow is split by the valves to the rams, so jobs together go no faster than one alone, and no job is favoured.
    /// </summary>
    public static double FlowShare(int jobsAtOnce) => jobsAtOnce <= 1 ? 1.0 : 1.0 / jobsAtOnce;
}

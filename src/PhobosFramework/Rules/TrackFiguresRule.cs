namespace Phobos.Framework.Rules;

/// <summary>
/// The three steps a player's wear figure may take, gentler, as built or harsher, as factors (Framework 0.790.0): shared by "How hard hydraulics
/// run" and "How fast tracks wear", so the two say the same thing by the same words.
/// </summary>
public static class FigureSteps
{
    /// <summary>Gentler: half the authored figures.</summary>
    public const double Gentler = 0.5;

    /// <summary>Harsher: twice them.</summary>
    public const double Harsher = 2.0;
}

/// <summary>
/// How fast the player has tracks wear and hang slack (Framework 0.790.0; the owner's card wm-track-figures of 18 Dec 2026: "As built, as a
/// setting for the player"). The card's figures as the setting's three steps.
/// </summary>
public enum TrackFigures
{
    /// <summary>Half the pins' wear and the tracks' stretch: services come half as often.</summary>
    Gentler,

    /// <summary>The authored figures (docs/development/vehicle-working-machines.md, "Tracks as built").</summary>
    AsBuilt,

    /// <summary>Twice them.</summary>
    Harsher,
}

/// <summary>The arithmetic of the tracks' player figure, game-free (Framework 0.790.0).</summary>
public static class TrackFiguresRule
{
    /// <summary>What the pins' wear and the tracks' stretch are multiplied by at this step: 0.5, 1 or 2. "How fast they wear" multiplies with
    /// it, as it does for the hydraulics.</summary>
    public static double Pace(TrackFigures figures) => figures switch
    {
        TrackFigures.Gentler => FigureSteps.Gentler,
        TrackFigures.Harsher => FigureSteps.Harsher,
        _ => 1.0,
    };
}

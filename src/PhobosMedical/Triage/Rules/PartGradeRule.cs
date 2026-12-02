namespace Phobos.Triage.Rules;

/// <summary>
/// The lowest grade of replacement part the doctors may fit without orders (Medical 0.40.0, the owner's card of 1 Dec 2026: "a minimum
/// grade you set"). A grade is read from what a part does, its efficiency against a natural part, never from its name. Saved in the
/// settings by name: never rename a value.
/// </summary>
public enum PartGrade
{
    /// <summary>Anything that fills the gap: a peg leg, a wooden hand.</summary>
    Makeshift,
    Prosthetic,
    Bionic,
    Archotech,
}

/// <summary>The efficiency each grade starts at, from the rules Def (authored, read against the parts in the owner's game).</summary>
public readonly struct PartGradeThresholds
{
    public readonly float Prosthetic;
    public readonly float Bionic;
    public readonly float Archotech;

    public PartGradeThresholds(float prosthetic, float bionic, float archotech)
    {
        Prosthetic = prosthetic;
        Bionic = bionic;
        Archotech = archotech;
    }
}

/// <summary>The one place that says which grade a part is, and whether it is good enough for the grade the player set.</summary>
public static class PartGradeRule
{
    /// <summary>Efficiencies are authored to two places; this keeps 0.75 from failing a 0.75 threshold through float rounding.</summary>
    const float Tolerance = 0.0001f;

    /// <summary>The lowest efficiency a grade accepts. A natural part counts as 1.</summary>
    public static float MinimumEfficiency(PartGrade grade, in PartGradeThresholds t) => grade switch
    {
        PartGrade.Prosthetic => t.Prosthetic,
        PartGrade.Bionic => t.Bionic,
        PartGrade.Archotech => t.Archotech,
        _ => 0f,
    };

    /// <summary>The highest grade the part reaches.</summary>
    public static PartGrade GradeOf(float efficiency, in PartGradeThresholds t)
    {
        if (Meets(efficiency, PartGrade.Archotech, t)) return PartGrade.Archotech;
        if (Meets(efficiency, PartGrade.Bionic, t)) return PartGrade.Bionic;
        return Meets(efficiency, PartGrade.Prosthetic, t) ? PartGrade.Prosthetic : PartGrade.Makeshift;
    }

    public static bool Meets(float efficiency, PartGrade grade, in PartGradeThresholds t) =>
        efficiency + Tolerance >= MinimumEfficiency(grade, t);
}

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Which way a leg with nobody aboard is flown (UA6).</summary>
public enum ThreatChoice
{
    /// <summary>Straight across, as it was planned.</summary>
    Straight,
    /// <summary>Round the known fire, through one turning place.</summary>
    Round,
    /// <summary>Not at all: it waits, saying why.</summary>
    Wait,
}

/// <summary>
/// Launching unattended (UA5, Framework 0.540.0; docs/development/autonomous-aircraft.md): with nobody aboard to answer the yes/no box before a
/// risky launch, the risk it may take decides instead. Since Framework 0.542.0 that is the player's setting (the owner's answer of 8 Dec 2026:
/// "It depends on the risk as chosen in the main-menu settings, unless another setting is chosen to overrule entirely to ignore completely,
/// which is off by default"). Since Framework 0.572.0 (UA6) it goes round known fire where a way round is clearly safer and its fuel allows.
/// Game-free and tested.
/// </summary>
public static class ThreatPolicyRule
{
    /// <summary>
    /// Whether it goes: when the player has it ignore air defences, when the chance is too small to be worth a word (the crewed box's own
    /// threshold), or when it is no more than the risk the player allows.
    /// </summary>
    public static bool Goes(double chance, int riskPercent, bool ignoreDefences, double worthSaying) =>
        ignoreDefences || chance < worthSaying || chance <= riskPercent / 100.0;

    /// <summary>
    /// Which way it takes (UA6): with the player's leave to ignore air defences, straight. Else round, wherever a way round was found (one is
    /// offered only when clearly safer) and its fuel allows, so long as the way round is within the risk allowed; the agent's lean, taken by
    /// the owner on 10 Dec 2026, that a crewless aircraft avoids known fire even when straight across would be allowed. Else straight where
    /// that is within the risk, and otherwise it waits. <paramref name="round"/> is NaN where no way round was found.
    /// </summary>
    public static ThreatChoice Choose(double straight, double round, bool fuelForRound, int riskPercent, bool ignoreDefences, double worthSaying)
    {
        if (ignoreDefences) return ThreatChoice.Straight;
        if (!double.IsNaN(round) && fuelForRound && round < straight && Goes(round, riskPercent, false, worthSaying)) return ThreatChoice.Round;
        return Goes(straight, riskPercent, false, worthSaying) ? ThreatChoice.Straight : ThreatChoice.Wait;
    }

    /// <summary>Whether a going aircraft should say it flies into known fire.</summary>
    public static bool SaysSo(double chance, double worthSaying) => chance >= worthSaying;
}

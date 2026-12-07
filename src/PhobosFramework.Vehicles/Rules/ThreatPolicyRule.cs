namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// Launching unattended (UA5, Framework 0.540.0; docs/development/autonomous-aircraft.md): with nobody aboard to answer the yes/no box before a
/// risky launch, the risk it may take decides instead. Since Framework 0.542.0 that is the player's setting (the owner's answer of 8 Dec 2026:
/// "It depends on the risk as chosen in the main-menu settings, unless another setting is chosen to overrule entirely to ignore completely,
/// which is off by default"). Routing round the threat comes with UA6. Game-free and tested.
/// </summary>
public static class ThreatPolicyRule
{
    /// <summary>
    /// Whether it goes: when the player has it ignore air defences, when the chance is too small to be worth a word (the crewed box's own
    /// threshold), or when it is no more than the risk the player allows.
    /// </summary>
    public static bool Goes(double chance, int riskPercent, bool ignoreDefences, double worthSaying) =>
        ignoreDefences || chance < worthSaying || chance <= riskPercent / 100.0;

    /// <summary>Whether a going aircraft should say it flies into known fire.</summary>
    public static bool SaysSo(double chance, double worthSaying) => chance >= worthSaying;
}

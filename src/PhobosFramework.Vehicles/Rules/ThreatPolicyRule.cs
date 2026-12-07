namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a crewless aircraft does about known sites that would fire on its way (UA5).</summary>
public enum ThreatPolicy
{
    /// <summary>Stays until the way is clear enough.</summary>
    Refuse,
    /// <summary>Flies anyway, and says so.</summary>
    Accept,
}

/// <summary>
/// Launching unattended (UA5, Framework 0.540.0; docs/development/autonomous-aircraft.md): with nobody aboard to answer the yes/no box before a
/// risky launch, the mission's threat policy decides instead. Routing round the threat ("avoid") comes with UA6. Game-free and tested.
/// </summary>
public static class ThreatPolicyRule
{
    /// <summary>A crewless round's policy until the mission planner offers a choice (the agent's default, for the owner to revise): it stays
    /// rather than fly into fire nobody chose.</summary>
    public const ThreatPolicy RoundDefault = ThreatPolicy.Refuse;

    /// <summary>Whether it goes, given the chance of being hit on the way and the least chance worth a word (the crewed box's own threshold).</summary>
    public static bool Goes(ThreatPolicy policy, double chance, double worthSaying) => chance < worthSaying || policy == ThreatPolicy.Accept;

    /// <summary>Whether a going aircraft should say it flies into known fire.</summary>
    public static bool SaysSo(double chance, double worthSaying) => chance >= worthSaying;
}

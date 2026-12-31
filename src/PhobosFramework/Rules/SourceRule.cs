namespace Phobos.Framework.Rules;

/// <summary>Where a consumer should read a gas from.</summary>
public enum GasSource
{
    /// <summary>Nothing carries this gas right now: infer the effect, or do nothing.</summary>
    None,
    /// <summary>An effect or gas that already exists (the game's, or another mod's) carries it.</summary>
    Existing,
    /// <summary>The framework's own room gas carries it.</summary>
    Own,
}

/// <summary>
/// The owner's rule (4 Nov 2026): reuse an existing gas or effect where one is present; add our own only where its value is
/// greater than inference could give or nothing exists to infer from. The player's override went in Framework 0.1038.0 (the owner's card of
/// 31 Dec 2026): of all the gases, only a fire's carbon monoxide is a choice, and it has its own setting. Game-free.
/// </summary>
public static class SourceRule
{
    /// <param name="existingPresent">Whether an existing gas or effect covers this gas right now.</param>
    /// <param name="alwaysOwn">The gas Def's pin: this gas is always ours.</param>
    public static GasSource Decide(bool existingPresent, bool alwaysOwn) =>
        existingPresent && !alwaysOwn ? GasSource.Existing : GasSource.Own;
}

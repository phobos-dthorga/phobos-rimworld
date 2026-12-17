namespace Phobos.MissilePatches.Strike;

// The strike's zones, falloff, fires and burns (StrikeZone, StrikeRule, StrikeFireMode) moved to D'thorga Framework's core in Patches 0.64.0
// (Framework 0.757.0, Phobos.Framework.Rules.NuclearStrikeRule), so a warhead of ours shares them. What stays here is this mod's own.

/// <summary>Fallout and radiation (a setting; owner, 7 November 2026: Rimatomics' when it is active).</summary>
public enum FalloutMode
{
    /// <summary>Dubs Rimatomics' fallout and radiation when it is active, otherwise the missile mod's nuclear winter.</summary>
    Automatic,
    MissileWinterOnly,
    None,
}

global using Phobos.Patches;

namespace Phobos.Patches;

/// <summary>
/// The names every part of D'thorga Patches shares, compiled into each part's own assembly from src/PhobosPatches.props (6 Dec 2026;
/// docs/development/ui-kit-2026-12-06.md): sixteen parts had each written them, so a release changed sixteen copies of the version.
/// </summary>
internal static class PatchesPart
{
    /// <summary>The Harmony ID is the packageId, shared by every part; never change it once the mod is published.</summary>
    public const string PackageId = "PhobosDthorga.Patches";

    /// <summary>What every part's log lines open with.</summary>
    public const string LogPrefix = "[D'thorga Patches]";

    /// <summary>The mod's version as this part was built: the one <c>Version</c> in src/PhobosPatches.props, read from the informational
    /// version, since the assembly version holds only the first number (Directory.Build.targets).</summary>
    public static readonly string ModVersion = Phobos.Framework.Rules.BuiltVersionRule.Of(typeof(PatchesPart).Assembly);
}

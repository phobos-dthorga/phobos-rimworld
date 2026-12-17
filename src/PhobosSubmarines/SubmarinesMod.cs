using Phobos.Framework;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// D'thorga Submarines (docs/development/strategic-submarine.md, "Her own mod"): the strategic submarine, a Typhoon-inspired boat of
/// our own with rooms that close. Anything another mod could use lives in D'thorga Framework's core (rooms that close, the ledger and
/// census, walk-in machines, finding a vessel); this mod keeps her Defs, her policy and her text. Version 0.1.0 holds only the plain
/// measuring hull (docs/development/strategic-submarine-hull.md, "The measuring hull"), so there are no settings yet.
/// </summary>
public class SubmarinesMod : Mod
{
    public const string PackageId = "PhobosDthorga.Submarines";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published. Nothing is patched yet.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.4.1";
    public const string LogPrefix = "[D'thorga Submarines]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Submarines");

    public SubmarinesMod(ModContentPack content) : base(content)
    {
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("measuring hull").On("her tubes").Log());
    }
}

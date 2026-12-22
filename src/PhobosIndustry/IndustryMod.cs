using Phobos.Framework;
using Verse;

namespace Phobos.Industry;

/// <summary>
/// D'thorga Industry's player preferences. Empty in 0.1.0: the section "Towns act" and its settings come with slice 3's later pieces
/// (docs/development/world-industry-slice-3.md, "Settings"). Saved keys, once added, are stable: never rename.
/// </summary>
public class IndustrySettings : ModSettings
{
}

/// <summary>
/// D'thorga Industry (docs/development/world-industry-slice-3.md, "The new mod: D'thorga Industry"): towns' halls, their kinds, texts
/// and pages. The parts every mod can use stay out of it: the initiative kit and the sums go in D'thorga Framework's core, prices and the
/// living economy stay in D'thorga Signals and Society. Version 0.1.0 is the frame only (slice wi-s3.0), and changes nothing in play.
/// </summary>
public class IndustryMod : Mod
{
    public const string PackageId = "PhobosDthorga.Industry";
    /// <summary>The Harmony ID is the packageId; never change it once the mod is published. Nothing is patched yet.</summary>
    public const string HarmonyId = PackageId;
    public const string ModVersion = "0.1.1";
    public const string LogPrefix = "[D'thorga Industry]";

    public static readonly Phobos.Logging.PhobosLog Logger = Framework.Logging.Logs.For("D'thorga Industry");

    public static IndustrySettings Settings { get; private set; } = new();

    public IndustryMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<IndustrySettings>();
        LongEventHandler.ExecuteWhenFinished(() => new LoadReport(LogPrefix, ModVersion).On("frame").Log());
    }
}

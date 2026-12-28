using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// The launch buttons' own icons (Framework 0.755.0; the owner's picks of 17 Dec 2026, night 36), in
/// <c>Textures/Phobos/Framework/UI/Launch/</c>. Each falls back to a game icon that always exists, never the red X. These three are every
/// launcher's, the satellite kit's among them; a strike's own (its keys, its warheads, a boat's parties) are the world part's <c>StrikeIcons</c>
/// since Framework 0.958.0.
/// </summary>
[StaticConstructorOnStartup]
public static class LaunchIcons
{
    const string Folder = "Phobos/Framework/UI/Launch/";

    public static readonly Texture2D ChooseLoad = Get("ChooseLoad", TexCommand.Install);
    public static readonly Texture2D KeepLoaded = Get("KeepLoaded", TexCommand.RearmTrap);
    public static readonly Texture2D Unload = Get("Unload", TexCommand.ClearPrioritizedWork);

    static Texture2D Get(string name, Texture2D fallback) => ContentFinder<Texture2D>.Get(Folder + name, reportFailure: false) ?? fallback;
}

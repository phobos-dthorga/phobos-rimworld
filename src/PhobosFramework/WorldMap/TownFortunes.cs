using System;
using RimWorld.Planet;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// How a town is doing, for parts of the Framework that need it without the living economy (Framework 0.804.0; first for the yards that build
/// other factions' vessels, docs/development/strategic-submarine-other-boats.md, OB6). The economy lives in D'thorga Signals and Society, which
/// fills <see cref="VerdictFrom"/> as it starts; without it every town reads as ordinary times.
/// </summary>
public static class TownFortunes
{
    /// <summary>The economy's last verdict for a town: 1 a boom, 0 ordinary or unmeasured, -1 hard times. Set by Signals and Society.</summary>
    public static Func<Settlement, int>? VerdictFrom { get; set; }

    /// <summary>A town's verdict: 1 a boom, 0 ordinary, unmeasured or with no economy, -1 hard times.</summary>
    public static int VerdictOf(Settlement town) => VerdictFrom?.Invoke(town) ?? 0;
}

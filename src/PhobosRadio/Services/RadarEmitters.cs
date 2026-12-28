using System.Collections.Generic;
using Phobos.Framework.Emitters;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Our radar buildings as emitters (Radio 0.572.0; RD17 and RD18 in docs/development/radar-and-air-defence.md): the search radars (<see cref="CompRadar"/>)
/// and the batteries' guidance radars (<see cref="CompFireControlRadar"/>), whoever they belong to, through D'thorga Framework's
/// <see cref="SendingBuildings"/>. An anti-radar missile homes on an enemy's, and a direction-finding set takes its bearing.
/// </summary>
internal static class RadarEmitters
{
    /// <summary>
    /// The radar as an emitter at its peak power in its main beam, as carried radars are given. The player's own are spared by whatever hunts by signal
    /// while "Enemies hunt our running radars and stations" is off: nothing of an enemy's does so yet, and none may begin to unasked.
    /// </summary>
    public static Emitter Of(Thing radar, IReadOnlyList<FloatRange>? mhz, float peakWatts, float gainDbi, bool on) =>
        new Emitter(radar.TrueCenter(), PlanetTile.Invalid, 0.0, radar.Faction, radar, EmitterUse.Radar, 0f, peakWatts, mhz, gainDbi, on)
            .Spared(radar.Faction is { IsPlayer: true } && !RadioMod.Settings.emittersCanBeFound);

    /// <summary>One frequency as the emitter list wants it; null, every band, where a Def names none.</summary>
    public static IReadOnlyList<FloatRange>? At(float megahertz) => megahertz > 0f ? new[] { new FloatRange(megahertz, megahertz) } : null;
}

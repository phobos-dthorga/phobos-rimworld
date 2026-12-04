using Phobos.Framework;
using Phobos.Framework.Persistence;
using Phobos.Framework.PowerLines;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The hum of an old power line on HF (Radio 0.207.0; docs/development/remote-power.md, RP8): a line that carries power and that nobody has seen to for a while raises the noise at every place it ends at or passes. A caravan
/// that goes over it stops it. With the Framework's setting for wear off, lines never hum. The sum is <see cref="LineHumRule"/>'s.
/// <para>Cost: with no line a count is read each time HF's noise is weighed. With one, each stretch is looked at once every 250 ticks for each place asked about.</para>
/// </summary>
public static class LineHum
{
    static readonly TickCache<int, float> years = new(GenTicks.TickRareInterval, 256);

    /// <summary>How far it raises a band's noise at a tile now, in dB.</summary>
    public static double DbOn(BandDef band, PlanetTile tile)
    {
        if (band.path != BandPath.Hf || YearsAt(tile) is not (> 0f and var untended)) return 0.0;
        RadioRulesDef rules = RadioRulesDef.Current;
        return LineHumRule.Db(untended, band.centreMHz, rules.lineHumQuietYears, rules.lineHumDbPerYear, rules.lineHumMostDb, rules.lineHumWholeBelowMHz);
    }

    /// <summary>The years since anybody saw to the line that hums the most at a place, or nought.</summary>
    public static float YearsAt(PlanetTile tile) => !tile.Valid || !FrameworkMod.Settings.powerLinesWear || WorldComponent_PhobosPowerLines.Current is not { Spans.Count: > 0 } ? 0f
        : years.Get(tile.tileId, _ => WorldComponent_PhobosPowerLines.Current?.YearsUntendedAt(tile) ?? 0f);
}

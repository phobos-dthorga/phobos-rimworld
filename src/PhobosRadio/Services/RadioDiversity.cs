using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Diversity reception (Radio 0.186.0; docs/development/radio-upgrades-review.md, RU20): an HF station's second transceiver listens on a second antenna, and
/// a signal from the sky that fades on one is often still there on the other. It helps on each band two of the antennas on its coax work, in what is copied
/// by ear, and only where the sky carries the signal: the ground wave does not fade so.
/// <para>Cost: with the upgrade, one count over the station's few antennas when its ends are built; without it, one figure read.</para>
/// </summary>
public static class RadioDiversity
{
    const int KeepTicks = 250;
    static readonly TickCache<int, List<BandDef>> shown = new(KeepTicks, 64);

    /// <summary>Tells a station's ends which bands it hears twice.</summary>
    internal static void Fit(CompRadio station, List<RadioEndpoint> ends)
    {
        float db = RadioUpgrades.Figure(station.parent, RadioUpgrades.DiversityDb, 0f);
        if (db <= 0f) return;
        List<BandDef> twice = Twice(ends);
        if (twice.Count == 0) return;
        foreach (RadioEndpoint end in ends)
        {
            if (end.Feedline.Count == 0) continue;
            end.DiversityBands = twice;
            end.DiversityDb = db;
        }
    }

    static List<BandDef> Twice(List<RadioEndpoint> ends) => StationExtrasRule.HeardTwice(
        ends.Where(end => end.Feedline.Count > 0).Select(end => end.Bands.Where(band => band.path == BandPath.Hf)));

    /// <summary>What the station's pane says of it, or null without the upgrade.</summary>
    public static string? InspectLine(CompRadio station)
    {
        if (!station.parent.Spawned || RadioUpgrades.Figure(station.parent, RadioUpgrades.DiversityDb, 0f) <= 0f) return null;
        if (!shown.TryGet(station.parent.thingIDNumber, out List<BandDef>? bands))
            shown.Set(station.parent.thingIDNumber, bands = Twice(RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell)));
        return bands!.Count == 0 ? "PhobosRadio_DiversityNone".Translate().Resolve()
            : "PhobosRadio_DiversityBands".Translate(bands.Select(band => band.label).ToCommaList(useAnd: true).Named("BANDS")).Resolve();
    }
}

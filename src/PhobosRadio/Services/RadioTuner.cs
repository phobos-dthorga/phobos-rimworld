using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The SWR meter (Radio 0.97.0; docs/development/radio-hf-upgrades.md, the owner's card of 30 Nov 2026, "the tuner and an SWR meter"): for a
/// station with a tuner of its own, each antenna on its coax and its standing-wave ratio on each band, with whether the set's tuner matches
/// it, a tuner at the antenna does, or the mismatch is beyond them and costs power. Presentation reads it; the link budget reads the same
/// figures through <see cref="RadioEndpoint.MatchLossOn"/>. Worked out at most once a rare tick a station, only while its text is read.
/// </summary>
public static class RadioTuner
{
    static readonly Dictionary<int, (int tick, string text)> kept = new();
    const int KeepTicks = 250;

    /// <summary>The meter's lines for a station with a tuner, or null for one without, or with no antenna on its coax.</summary>
    public static string? MeterText(CompRadio station)
    {
        if (station.Props.tunerMaxSwr <= 0f || !station.parent.Spawned) return null;
        int now = Find.TickManager.TicksGame;
        int id = station.parent.thingIDNumber;
        if (kept.TryGetValue(id, out var held) && now - held.tick >= 0 && now - held.tick < KeepTicks) return held.text.Length == 0 ? null : held.text;
        if (kept.Count > 128) kept.Clear();
        var sb = new StringBuilder();
        Map map = station.parent.Map;
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (end.Feedline.Count == 0 || AntennaAt(map, end.Cell) is not { } antenna) continue;
            string bands = string.Join(", ", end.Bands.Select(band => "PhobosRadio_SwrBand".Translate(band.label.Named("BAND"),
                antenna.Props.SwrOn(band).ToString("0.0").Named("SWR")).Resolve()));
            float worst = end.Bands.Count == 0 ? 1f : end.Bands.Max(band => antenna.Props.SwrOn(band));
            string how = antenna.Props.tunerAtAntenna ? "PhobosRadio_SwrAtAntenna".Translate().Resolve()
                : worst <= 1f ? "PhobosRadio_SwrMatched".Translate().Resolve()
                : worst <= station.Props.tunerMaxSwr ? "PhobosRadio_SwrTunedBySet".Translate().Resolve()
                : "PhobosRadio_SwrBeyondTuner".Translate((TunerRule.ReflectedShare(worst) * 100).ToString("0").Named("PERCENT")).Resolve();
            if (sb.Length > 0) sb.AppendLine();
            sb.Append("PhobosRadio_SwrLine".Translate(end.AntennaLabel.Named("ANTENNA"), bands.Named("BANDS"), how.Named("HOW")).Resolve());
            string kind = antenna.Props.tunerAtAntenna ? "AtAntenna" : worst <= 1f ? "Matched" : worst <= station.Props.tunerMaxSwr ? "TunedBySet" : "BeyondTuner";
            if (Seen.Wants("radio.swr-meter", station.parent, kind))
                Seen.Note("radio.swr-meter", station.parent, end.AntennaLabel, kind, new[] { new KeyValuePair<string, double>("swr", worst) });
        }
        string text = sb.ToString();
        kept[id] = (now, text);
        return text.Length == 0 ? null : text;
    }

    static CompAntenna? AntennaAt(Map map, IntVec3 cell)
    {
        foreach (Thing thing in cell.GetThingList(map))
            if (thing.TryGetComp<CompAntenna>() is { } antenna) return antenna;
        return null;
    }
}

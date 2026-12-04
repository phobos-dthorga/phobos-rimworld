using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// TVI, television interference (Radio 0.110.0; docs/development/radio-hf-upgrades.md, slice G, the owner's card of 30 Nov 2026): while a
/// station sends at the rules' power or more, a colonist watching a television within the rules' cells of one of its antennas gets a small
/// mood thought, as every ham with a neighbour knows. Behind the setting "Strong signals spoil nearby television" (on: a small mood hit, low
/// risk). Since 0.186.0 (RU25) a harmonic filter cures it. Cost: called from a station's rare tick only while it sends; one look at its antennas and at the colonists watching television.
/// </summary>
public static class RadioTvi
{
    static JobDef? watch;
    static bool looked;

    static JobDef? Watch
    {
        get
        {
            if (!looked) watch = DefDatabase<JobDef>.GetNamedSilentFail("WatchTelevision");
            looked = true;
            return watch;
        }
    }

    /// <summary>The station is sending now: spoil the picture for anyone watching a television close to one of its antennas.</summary>
    public static void Spoil(CompRadio station)
    {
        if (!RadioMod.Settings.strongSignalsSpoilTelevision || !station.parent.Spawned || Watch is not { } job) return;
        Map map = station.parent.Map;
        var rules = RadioRulesDef.Current;
        List<IntVec3>? near = null, clean = null;
        float watts = 0f;
        foreach (RadioEndpoint end in RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell))
        {
            if (end.TransmitPowerWatts < rules.tviWatts) continue;
            if (end.Filtered)
            {
                (clean ??= new List<IntVec3>()).Add(end.Cell);
                continue;
            }
            (near ??= new List<IntVec3>()).Add(end.Cell);
            if (end.TransmitPowerWatts > watts) watts = end.TransmitPowerWatts;
        }
        bool noteClean = clean != null && Seen.Wants("radio.harmonic-filter", station.parent);
        if (near == null && !noteClean) return;
        foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
        {
            if (pawn.CurJobDef != job || pawn.CurJob.targetA.Thing is not { } tv) continue;
            if (!Close(near, tv, rules))
            {
                if (noteClean && Close(clean, tv, rules)) Seen.Note("radio.harmonic-filter", station.parent, pawn.LabelShort);
                continue;
            }
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioTviDefOf.PhobosRadio_Tvi);
            if (Seen.Wants("radio.tvi", pawn))
                Seen.Note("radio.tvi", pawn, station.parent.LabelShort, null, new[] { new KeyValuePair<string, double>("watts", watts) });
        }
    }

    static bool Close(List<IntVec3>? antennas, Thing television, RadioRulesDef rules)
    {
        if (antennas == null) return false;
        foreach (IntVec3 cell in antennas) if (television.Position.DistanceTo(cell) <= rules.tviCells) return true;
        return false;
    }
}

[DefOf]
public static class RadioTviDefOf
{
    public static ThoughtDef PhobosRadio_Tvi = null!;

    static RadioTviDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioTviDefOf));
}

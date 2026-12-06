using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Emitters;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Where the radio hears jammers from (Radio 0.45.0; EW1, "the join"): since slice 8 of the 6 Dec 2026 round (GAT7,
/// docs/development/frameworks-to-gather-2026-12-06.md) D'thorga Framework's one list of emitters (<see cref="EmitterList"/>; slice 9, GAT5), its jammers, which radars and
/// vehicles read too; a jammer registers there, once. The radio's core names no vehicle and no other mod. A jammer is heard by its radio
/// watts, from where it stands (the cell under it), over the bands its frequencies cover.
/// </summary>
public static class RadioJamming
{
    /// <summary>Whether anything could jam: no source registered costs the snapshot nothing.</summary>
    public static bool Any => EmitterList.Any;

    /// <summary>The cell a jammer on a map is heard from.</summary>
    public static IntVec3 CellOf(in Emitter jammer) => jammer.centre.ToIntVec3();

    /// <summary>
    /// The radio's bands a jammer covering these frequencies jams (Radio 0.75.0; docs/development/electronic-warfare.md, EW4 and EW10): each band
    /// whose centre lies in one of the ranges, in MHz (a simplification, labelled: a range that clips a band's edge jams all of it or none).
    /// Null ranges, null: every band. Kept per list of ranges, as a jammer's ranges come from a rules Def and do not change while the game runs.
    /// </summary>
    public static IReadOnlyList<BandDef>? BandsIn(IReadOnlyList<FloatRange>? rangesMHz)
    {
        if (rangesMHz == null) return null;
        if (bandsByRanges.TryGetValue(rangesMHz, out var known)) return known;
        var bands = new List<BandDef>();
        foreach (var band in DefDatabase<BandDef>.AllDefsListForReading)
        {
            if (band.Microwave) continue;
            foreach (var range in rangesMHz)
            {
                if (band.centreMHz < range.min || band.centreMHz > range.max) continue;
                bands.Add(band);
                break;
            }
        }
        bandsByRanges[rangesMHz] = bands;
        return bands;
    }

    private static readonly Dictionary<IReadOnlyList<FloatRange>, IReadOnlyList<BandDef>> bandsByRanges = new();

    // ---- Jammers over a world tile (Radio 0.75.0; EW3) ----

    private static readonly List<Emitter> overhead = new(), overheadRead = new();
    private static int overheadTick = int.MinValue;
    private static Game? overheadGame;

    /// <summary>
    /// The jammers over this tile now (EW3), read again from every source at most every <c>worldJammerRefreshTicks</c> of the rules: one pass
    /// over the world's objects, and an empty list in almost every game. Into <paramref name="into"/>; nothing while the setting is off.
    /// </summary>
    internal static void Overhead(RimWorld.Planet.PlanetTile tile, List<Emitter> into)
    {
        if (!EmitterList.AnyOverhead || !tile.Valid || !RadioMod.Settings.jammingReachesRadios || Current.Game == null) return;
        var now = Find.TickManager.TicksGame;
        if (overheadGame != Current.Game || now - overheadTick >= RadioRulesDef.Current.worldJammerRefreshTicks || now < overheadTick)
        {
            overheadGame = Current.Game;
            overheadTick = now;
            overhead.Clear();
            overheadRead.Clear();
            EmitterList.Overhead(overheadRead);
            foreach (var jammer in overheadRead)
            {
                if (jammer.Jams && jammer.watts > 0f && jammer.tile.Valid) overhead.Add(jammer);
            }
            overheadRead.Clear();
        }
        foreach (var jammer in overhead)
        {
            if (jammer.tile == tile) into.Add(jammer);
        }
    }

    /// <summary>Every jammer on the map now that sends out radio watts, into <paramref name="into"/>.</summary>
    internal static void Collect(Map map, List<Emitter> into)
    {
        foreach (var jammer in EmitterList.On(map))
        {
            if (jammer.Jams && jammer.watts > 0f) into.Add(jammer);
        }
    }
}

/// <summary>
/// Calls sent off the map by another mod's building (Radio 0.46.0; docs/development/electronic-warfare.md, EW18): whether jamming at the
/// building drowns the far end's reply, so the call cannot go out. Reads the net's last noise snapshot: one lookup, no walk. Any faction's
/// building, ours included (noise is noise). With the setting "Jamming reaches radios" off, nothing is jammed.
/// </summary>
public static class JammedCalls
{
    /// <summary>Whether a call from this cell is jammed now, and the jamming at its receiver, in dBm (−∞ when none).</summary>
    public static bool Jammed(Map map, IntVec3 cell, out double jammingDbm)
    {
        jammingDbm = double.NegativeInfinity;
        if (!RadioMod.Settings.jammingReachesRadios || !RadioJamming.Any) return false;
        var rules = RadioRulesDef.Current;
        var band = rules.callOutBand ?? DefDatabase<BandDef>.AllDefsListForReading.FirstOrDefault();
        var mode = rules.callOutMode ?? DefDatabase<ModeDef>.AllDefsListForReading.FirstOrDefault();
        if (band == null || mode == null) return false;
        var noise = RadioNet.For(map).Noise;
        if (noise.JammerCount == 0) return false;
        var metresPerCell = RadioMod.Settings.metresPerCell;
        jammingDbm = noise.JammingDbm(cell, metresPerCell, mode.bandwidthHz, band);
        var floor = Physics.NoiseFloor.TotalDbm(mode.bandwidthHz, rules.callOutNoiseFigureDb, noise.LocalNoiseDbm(cell, metresPerCell));
        return Physics.Jamming.Drowns(rules.callOutReplyDbm, floor, jammingDbm, mode.requiredSnrDb);
    }
}

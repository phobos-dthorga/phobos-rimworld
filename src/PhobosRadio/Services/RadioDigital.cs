using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Weak-signal digital and the station extras around it (Radio 0.89.0; docs/development/radio-hf-upgrades.md, the owner's cards of 30 Nov
/// 2026): which radios can send it (a station with the digital interface and SSB, or a set with a modem of its own), whether a station's
/// clock is synced (the beacon monitor), whether RF in the radio room locks its computer up (no ferrite chokes), and the operator's ear
/// for Morse and SSB voice. Every answer is worked out when a link between tiles is weighed or a station's inspect text is read, never per
/// frame for a whole map; what a station's coax reaches is kept a little while.
/// </summary>
public static class RadioDigital
{
    /// <summary>The station figures the upgrades set (each 1 when fitted).</summary>
    public const string DigitalModes = "digitalModes", AllMode = "allMode", TimeSync = "timeSync", BeaconMonitor = "beaconMonitor",
        FerriteChokes = "ferriteChokes";

    static ModeDef? mode;
    static ModeDef? ssb;

    /// <summary>The weak-signal digital mode, or null when its Def is missing.</summary>
    public static ModeDef? Mode => mode ??= DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_DigitalWeak");

    static ModeDef? Ssb => ssb ??= DefDatabase<ModeDef>.GetNamedSilentFail("PhobosRadio_VoiceSSB");

    /// <summary>Whether a link was worked in digital.</summary>
    public static bool IsDigital(ModeDef? linkMode) => linkMode != null && linkMode == Mode;

    /// <summary>Whether a station's set has single sideband: its own mode, a software radio (all modes), or the all-mode transceiver.</summary>
    public static bool HasSsb(Thing station) => station.TryGetComp<CompRadio>() is { } radio
        && (radio.Props.mode == Ssb || radio.Props.allMode || RadioUpgrades.Figure(station, AllMode, 0f) >= 1f);

    /// <summary>
    /// Whether this radio can send and decode weak-signal digital now: a set with a modem of its own (the manpack), or a station with the
    /// digital interface on a set with SSB, whose computer RF in the radio room is not locking up.
    /// </summary>
    public static bool Can(Thing radio)
    {
        if (radio.TryGetComp<CompRadio>() is not { } comp) return false;
        if (comp.Props.digitalModem) return true;
        return comp.Props.isStation && RadioUpgrades.Figure(radio, DigitalModes, 0f) >= 1f && HasSsb(radio) && !RfInShack(radio);
    }

    static readonly List<System.Func<RadioEndpoint, (bool Can, bool Synced)?>> endSources = new();

    /// <summary>
    /// A tie-in answers for ends of its own (Radio 0.95.0; docs/development/radio-vehicle-hf.md: a vehicle's HF set, whose modem and clock
    /// belong to the set, not to the vehicle's own radio): whether the end sends digital and whether its clock is synced, or null for an
    /// end that is not its own.
    /// </summary>
    public static void RegisterEnds(System.Func<RadioEndpoint, (bool Can, bool Synced)?> source)
    {
        if (!endSources.Contains(source)) endSources.Add(source);
    }

    static (bool Can, bool Synced)? OfEnd(RadioEndpoint end)
    {
        for (int i = 0; i < endSources.Count; i++)
            if (endSources[i](end) is { } answer) return answer;
        return null;
    }

    /// <summary>Whether this end can send and decode weak-signal digital now: a tie-in's answer for an end of its own, else its radio's.</summary>
    public static bool Can(RadioEndpoint end) => OfEnd(end) is { } own ? own.Can : end.Thing != null && Can(end.Thing);

    /// <summary>Whether this end's clock is synced: a tie-in's answer for an end of its own, else its radio's.</summary>
    public static bool Synced(RadioEndpoint end) => OfEnd(end) is { } own ? own.Synced : end.Thing != null && Synced(end.Thing);

    /// <summary>Whether its clock is synced: a set with its own (the manpack's GPS), or a station with the beacon monitor's time receiver.</summary>
    public static bool Synced(Thing radio) =>
        radio.TryGetComp<CompRadio>()?.Props.timeSynced == true || RadioUpgrades.Figure(radio, TimeSync, 0f) >= 1f;

    static readonly Dictionary<int, (int tick, bool locked)> shack = new();
    const int ShackKeepTicks = 250;

    /// <summary>
    /// Whether RF comes back into this station's radio room now: it sends the rules' watts or more (through its amplifiers) into an antenna on
    /// its coax whose feed is within the rules' cells of it, and has no ferrite chokes. Its computer locks up while it sends. Kept a rare tick.
    /// </summary>
    public static bool RfInShack(Thing station)
    {
        if (!station.Spawned || station.TryGetComp<CompRadio>() is not { Props.isStation: true } radio) return false;
        int now = Find.TickManager.TicksGame;
        if (shack.TryGetValue(station.thingIDNumber, out var held) && now - held.tick >= 0 && now - held.tick < ShackKeepTicks) return held.locked;
        if (shack.Count > 256) shack.Clear();
        var rules = RadioRulesDef.Current;
        bool chokes = RadioUpgrades.Figure(station, FerriteChokes, 0f) >= 1f;
        bool locked = false;
        if (!chokes)
        {
            foreach (RadioEndpoint end in RadioNet.StationEndpoints(radio, RadioMod.Settings.metresPerCell))
            {
                if (end.Feedline.Count == 0) continue;
                if (StationExtrasRule.RfInShack(end.TransmitPowerWatts, end.Cell.DistanceTo(station.Position), chokes, rules.rfInShackWatts, rules.rfInShackCells))
                {
                    locked = true;
                    break;
                }
            }
        }
        shack[station.thingIDNumber] = (now, locked);
        if (locked && Seen.Wants("radio.rf-in-shack", station)) Seen.Note("radio.rf-in-shack", station);
        return locked;
    }

    /// <summary>
    /// What this end needs more (or less) to receive in <paramref name="linkMode"/>, in dB, on a link between tiles: by ear (Morse, SSB voice),
    /// the most practised colonist on radio watch at a station's map shifts it either way; in digital, an unsynced clock needs more. Ends with
    /// nobody behind them (a settlement, a convoy) shift nothing by ear.
    /// </summary>
    public static double NeedShiftDb(RadioEndpoint end, ModeDef linkMode)
    {
        var rules = RadioRulesDef.Current;
        double shift = 0;
        if (linkMode.needsTimeSync && end.Thing != null) shift += StationExtrasRule.TimeSyncShiftDb(Synced(end), rules.unsyncedDigitalDb);
        if (linkMode.byEar && end.Thing is { Spawned: true } station && station.TryGetComp<CompRadio>() is { Props.isStation: true }
            && BestEar(station.Map) is { } share)
        {
            double ear = StationExtrasRule.EarShiftDb(share, rules.operatorEarDb);
            if (Seen.Wants("radio.operator-ear", station))
                Seen.Note("radio.operator-ear", station, linkMode.label, null, new[] { new KeyValuePair<string, double>("shiftDb", ear) });
            shift += ear;
        }
        return shift;
    }

    /// <summary>The practice share of the most practised colonist on radio watch on a map, or null with nobody listening.</summary>
    static float? BestEar(Map map)
    {
        float? best = null;
        foreach (Pawn watcher in RadioWatch.Of(map).Watchers)
        {
            float share = RadioOperators.Share(watcher);
            if (best == null || share > best) best = share;
        }
        return best;
    }
}

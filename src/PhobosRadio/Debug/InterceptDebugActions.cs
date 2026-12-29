using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Radio.Traffic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for what the colony overhears (Radio 0.609.0; docs/development/signals-intelligence-files.md).</summary>
public static class InterceptDebugActions
{
    /// <summary>Every ear the colony has now, and how much of the last day's talk each would have followed. Changes nothing.</summary>
    [DebugAction("Phobos Radio", "Traffic: what each ear hears (to the log)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void WhatEachEarHears()
    {
        int now = Find.TickManager.TicksGame;
        List<TrafficMessage> sent = TrafficLedger.Between(now - GenDate.TicksPerDay, now);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string text = Ears.Describe(sent);
        watch.Stop();
        Log.Message("[D'thorga Radio] " + text + $"Worked out in {watch.Elapsed.TotalMilliseconds:0.0} ms.");
        Messages.Message("Written to the log.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Files the last two days' real talk of the forty nearest senders at this home as if a set here had caught it with nobody listening: logs to read, at once.</summary>
    [DebugAction("Phobos Radio", "Traffic: this home overheard the last two days", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void OverheardTwoDays()
    {
        if (Find.CurrentMap is not { IsPlayerHome: true, Parent: { } home } map) return;
        int now = Find.TickManager.TicksGame;
        List<TrafficMessage> sent = TrafficLedger.Between(now - 2 * GenDate.TicksPerDay, now).Where(static message => message.Sender.Faction != Faction.OfPlayer.loadID).ToList();
        var near = new HashSet<PlanetTile>(sent.Select(static message => message.From.Tile).Distinct().OrderBy(tile => Phobos.Framework.WorldMap.WorldPlaces.TilesApart(map.Tile, tile)).Take(40));
        List<HeardCall> calls = sent.Where(message => near.Contains(message.From.Tile)).OrderBy(static message => message.Tick)
            .Select(message => Intercepts.Take(message, 10.0, "dev", map.Tile, listened: false)).ToList();
        Intercepts.Unload(calls, home);
        Messages.Message($"{calls.Count} calls filed, {GameComponent_PhobosIntercepts.Current?.Logs.Count ?? 0} logs kept.", MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

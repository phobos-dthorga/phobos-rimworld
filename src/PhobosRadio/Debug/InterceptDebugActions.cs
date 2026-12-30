using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using Phobos.Radio.Physics;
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
        List<TrafficMessage> sent = TrafficLedger.Between(now - 2 * GenDate.TicksPerDay, now).Where(static message => !message.Kind.readsPaper && message.Sender.Faction != Faction.OfPlayer.loadID).ToList();
        var near = new HashSet<PlanetTile>(sent.Select(static message => message.From.Tile).Distinct().OrderBy(tile => Phobos.Framework.WorldMap.WorldPlaces.TilesApart(map.Tile, tile)).Take(40));
        List<HeardCall> calls = sent.Where(message => near.Contains(message.From.Tile)).OrderBy(static message => message.Tick)
            .Select(message => Intercepts.Take(message, 10.0, "dev", map.Tile, listened: false)).ToList();
        Intercepts.Unload(calls, home);
        Messages.Message($"{calls.Count} calls filed, {GameComponent_PhobosIntercepts.Current?.Logs.Count ?? 0} logs kept.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Every net heard, with what was counted and what it says, to the log. Changes nothing.</summary>
    [DebugAction("Phobos Radio", "Listening: how each net reads (to the log)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HowEachNetReads()
    {
        if (GameComponent_PhobosIntercepts.Current is not { } store) return;
        var text = new System.Text.StringBuilder("[D'thorga Radio] ").Append(store.Nets.Count).AppendLine(" nets heard.");
        foreach (HeardNet net in store.Nets)
        {
            NetCounts seen = NetReadings.CountsOf(net);
            NetRead read = NetReadings.Of(net);
            text.AppendLine($"  {Intercepts.NetName(net.Net)} ({(Intercepts.Named(net.Net) ? "named" : "no name yet")}): {read.What}; {seen.Recent} calls in {seen.RecentHours:0.0} h lately, {seen.Earlier} in {seen.EarlierHours:0.0} h before; {read.Due:0.0} due, luck {read.Chance:0.0000}; told last {net.told}.");
        }
        foreach (Faction side in Find.FactionManager.AllFactionsListForReading)
            if (NumbersStations.ListsADay(side) is > 0 and var lists) text.AppendLine($"  {side.Name} reads out {lists} lists of numbers a day.");
        Log.Message(text.ToString());
        Messages.Message("Written to the log.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Every station placed by ear now, and how far that is from the truth, to the log. Changes nothing.</summary>
    [DebugAction("Phobos Radio", "Listening: where each station is placed (to the log)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void WhereEachIsPlaced()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        string text = StationPlaces.Describe();
        watch.Stop();
        Log.Message("[D'thorga Radio] Stations placed by ear:\n" + text + $"\nWorked out in {watch.Elapsed.TotalMilliseconds:0.0} ms.");
        Messages.Message("Written to the log.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Files the last two days' real talk of the forty nearest senders as if this home and a post twelve tiles off, north and east of it in turn, had each taken a bearing on every
    /// call: stations are placed at once.</summary>
    [DebugAction("Phobos Radio", "Listening: bearings on the last two days", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void BearingsOnTwoDays()
    {
        if (Find.CurrentMap is not { IsPlayerHome: true, Parent: { } home } map || !Phobos.Framework.WorldMap.WorldPlaces.OnSurface(map.Tile)) return;
        int now = Find.TickManager.TicksGame;
        List<TrafficMessage> sent = TrafficLedger.Between(System.Math.Max(1, now - 2 * GenDate.TicksPerDay), now).Where(message => !message.Kind.readsPaper && message.Sender.Faction != Faction.OfPlayer.loadID
            && message.From.Tile != map.Tile && Phobos.Framework.WorldMap.WorldPlaces.SameLayer(message.From.Tile, map.Tile)).ToList();
        var near = new HashSet<PlanetTile>(sent.Select(static message => message.From.Tile).Distinct().OrderBy(tile => Phobos.Framework.WorldMap.WorldPlaces.TilesApart(map.Tile, tile)).Take(40));
        sent.RemoveAll(message => !near.Contains(message.From.Tile));
        PlanetTile[] posts = { StationPlaces.Away(map.Tile, 0.0, 12f), StationPlaces.Away(map.Tile, 90.0, 12f) };
        Intercepts.Unload(sent.Select(message =>
        {
            EarBearing here = Ears.Bear(message, map.Tile, 4.0);
            HeardCall call = Intercepts.Take(message, 10.0, "dev", map.Tile, true, here.bearing, here.error);
            call.others = posts.Where(post => post != message.From.Tile).Select(post => Ears.Bear(message, post, 6.0)).ToList();
            return call;
        }).ToList(), home);
        Messages.Message($"{sent.Count} calls with bearings filed.", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Counts the last ten days' real talk of the eighty nearest senders as if this home had listened to every band all the while: what is usual is known at once, and what is not is told.</summary>
    [DebugAction("Phobos Radio", "Listening: this home listened for the last ten days", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void ListenedTenDays()
    {
        if (Find.CurrentMap is not { IsPlayerHome: true, Parent: { } home } map || GameComponent_PhobosIntercepts.Current is not { } store) return;
        const int days = 10;
        int now = Find.TickManager.TicksGame;
        List<TrafficMessage> sent = TrafficLedger.Between(System.Math.Max(1, now - days * GenDate.TicksPerDay), now).Where(static message => !message.Kind.readsPaper && message.Sender.Faction != Faction.OfPlayer.loadID).ToList();
        var near = new HashSet<PlanetTile>(sent.Select(static message => message.From.Tile).Distinct().OrderBy(tile => Phobos.Framework.WorldMap.WorldPlaces.TilesApart(map.Tile, tile)).Take(80));
        sent.RemoveAll(message => !near.Contains(message.From.Tile));
        Intercepts.Unload(sent.Select(message => Intercepts.Take(message, 10.0, "dev", map.Tile, listened: true)).ToList(), home);
        NetReadings.Pretend(store, sent, NetReadings.WaysOf(DefDatabase<BandDef>.AllDefsListForReading), days * 4);
        Messages.Message($"{sent.Count} calls counted on {store.Nets.Count} nets.", MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

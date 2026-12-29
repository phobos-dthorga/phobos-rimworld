using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Radio.Services;
using Phobos.Radio.Traffic;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev action for the ledger of radio traffic (Radio 0.608.0; docs/development/signals-intelligence-ledger.md): it reads and changes nothing.</summary>
public static class TrafficDebugActions
{
    /// <summary>What was on the air in the last day, trade included, as the log's text: when, on which band, from whom to whom, and how far from this home.</summary>
    [DebugAction("Phobos Radio", "Traffic: what was on the air today (to the log)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void OnTheAirToday()
    {
        if (GameComponent_PhobosTraffic.Current is not { } store) return;
        int now = Find.TickManager.TicksGame;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        List<TrafficMessage> sent = TrafficLedger.Between(now - GenDate.TicksPerDay, now);
        watch.Stop();
        PlanetTile home = Find.CurrentMap.Tile;
        var text = new StringBuilder();
        text.AppendLine($"On the air in the last day: {sent.Count} messages, worked out in {watch.Elapsed.TotalMilliseconds:0.0} ms. The ledger keeps {store.Entries.Count} entries, "
            + $"{store.Entries.Count(static entry => entry.IsOpen)} of them still going on. Trade is {(TrafficDeals.Kept ? "read from the deals" : "not kept: world industry is off, so no town has a usual")}.");
        foreach (IGrouping<string, TrafficMessage> kind in sent.GroupBy(static message => message.Kind.label).OrderByDescending(static group => group.Count()))
            text.AppendLine($"  {kind.Key}: {kind.Count()}, on {string.Join(", ", kind.GroupBy(static message => message.Band.label).Select(static band => band.Key + " " + band.Count()))}");
        foreach (TrafficMessage message in sent.OrderBy(message => Phobos.Framework.WorldMap.WorldPlaces.TilesApart(home, message.From.Tile)).Take(60).OrderBy(static message => message.Tick))
            text.AppendLine($"  {(now - message.Tick) / (float)GenDate.TicksPerHour:0.0} h ago, {message.Band.label} at {TrafficNets.FrequencyMHz(message.Net, message.Band):0.000} MHz: {message.Kind.label}, "
                + $"{message.Sender.Name} ({TrafficLedger.FactionOf(message.Sender.Faction)?.Name ?? "?"}) to {message.Receiver.Name}, {message.Protection?.label ?? "?"}, "
                + $"{Phobos.Framework.WorldMap.WorldPlaces.TilesApart(home, message.From.Tile):0} tiles away{(message.Goods.Length > 0 ? ", " + message.Goods : "")}");
        Log.Message("[D'thorga Radio] " + text);
        Messages.Message("Written to the log.", MessageTypeDefOf.NeutralEvent, historical: false);
    }
}

using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// What is on the air because something stands or walks somewhere now (Radio 0.609.0; docs/development/signals-intelligence-files.md, SI3 and NR4): a camp's daily talk, and raiders talking among
/// themselves on the road. Read from the world as it is asked for, like the trade's calls, and never written in the ledger: the camp or the raid is the record. So a look back finds only what is
/// still there, which is all any ear asks for.
/// <para>Cost: a walk of the world's sites and of the raids on the road, each a few at most, whenever somebody asks what was on the air.</para>
/// </summary>
public static class TrafficLive
{
    /// <summary>Adds what camps and raiders on the road sent within these ticks.</summary>
    internal static void Between(int from, int to, List<TrafficMessage> found)
    {
        foreach (Site site in Find.WorldObjects.Sites)
            if (site is { Destroyed: false, Faction: { IsPlayer: false, Hidden: false } faction } && SettlementRadios.KitOf(faction.def) is { radio: { } set } && SettlementRadios.EndFor(set) is { } end)
                Add(TrafficDefOf.PhobosTraffic_CampTalk, site, new RelayNode(end, site.Tile, site.LabelCap, site, SiteMetres: RelayNode.SiteOf(site.Tile)), TrafficEnd.Camp, site.LabelCap, from, to, found);
        foreach (WorldObject_PhobosRaidColumn column in RaidColumns.OnRoad())
            if (column is { Destroyed: false, from: { } town, Faction: { } faction } && TrafficLedger.SetOf(town, column.Tile, TrafficEnd.Raid) is { } set)
                Add(TrafficDefOf.PhobosTraffic_RaidersTalk, column, set, TrafficEnd.Column, faction.Name, from, to, found);
    }

    static void Add(PhobosTrafficKindDef kind, WorldObject who, RelayNode end, TrafficEnd sort, string name, int from, int to, List<TrafficMessage> found)
    {
        // A run like any other, numbered by the thing itself, so its hours are the same after a load.
        var run = new TrafficEntry { id = who.ID, sent = who.creationGameTicks, until = TrafficRule.Open, run = true, messages = kind.messages, seconds = kind.seconds };
        var sender = new TrafficParty(sort, who.ID, name, who.Faction.loadID);
        PhobosTrafficProtectionDef? kept = PhobosTrafficProtectionDef.For(kind, who.Faction.def.techLevel);
        foreach (int tick in TrafficRule.Times(run, from, to, GenDate.TicksPerDay))
            // To one another, close by.
            if (TrafficNets.Carry(kind, end, end, tick) is { } sent && sent.Tick >= from && sent.Tick < to)
                found.Add(new TrafficMessage(kind, sent.Tick, sent.Band, end, sender, new TrafficParty(TrafficEnd.None, -1, "", who.Faction.loadID), -1, kept, kind.seconds, TrafficEvent.None, who.ID));
    }
}

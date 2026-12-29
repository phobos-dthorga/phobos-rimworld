using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.Traffic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// One sensor tells another where to look (Radio 0.611.0; docs/development/signals-intelligence-places.md, SI12): a satellite whose player lets it is asked for a picture of the towns a side's
/// orders come from, once those orders are heard to be busier than usual, or are new, and bearings or a pass have placed them. A picture taken there shows a gathering for what it is, as any
/// picture of the town does.
/// <para>And each net that is new to the colony gets one look, once (Radio 0.613.0; the owner's card si-follow-orders, "Orders, and every net heard for the first time"): when it has a name and one
/// of its towns is placed, within <see cref="PhobosTrafficRulesDef.newNetDays"/> of its first call. It gives way to orders: it takes only a satellite with few places to look at, and tries again later
/// where none has. No letter tells of it, only the radio's log.</para>
/// <para>It asks as the player's own button does, and nothing else: one close look a town, kept few (<see cref="PhobosTrafficRulesDef.followUpsAtOnce"/>), and none of a town pictured within
/// days. It goes by the town the bearings point to, never by the plan, so it may be the wrong one.</para>
/// <para>Cost: looked at as orders are told of, and four times a day while they stay busy, and four times a day for each net still new; a walk of the few recon satellites.</para>
/// </summary>
public static class ReconFollowUps
{
    /// <summary>Asks a satellite that follows up what is heard for the towns this net's orders come from; what the letter says of it, or nothing.</summary>
    internal static string Consider(TrafficNet net)
    {
        if (FreestFollower() == null) return "";
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        string said = "";
        foreach (Settlement town in LikelyTowns(net).Take(figures.followUpsAtOnce))
        {
            if (LookedAt(town.Tile)) continue;
            if (FreestFollower() is not { } camera || camera.Tasks.Count >= 2 * figures.followUpsAtOnce) break;
            Send(camera, town, net);
            said += (said.Length > 0 ? " " : "") + "PhobosRadioPlaced_Looks".Translate(camera.Satellite.Label.Named("SATELLITE"), town.LabelCap.Named("TOWN")).Resolve();
            if (Seen.Wants("radio.heard-followed", null)) Seen.Note("radio.heard-followed", null, camera.Satellite.Label + " to " + town.LabelCap);
        }
        return said;
    }

    /// <summary>Asks for one look at a town of a net that is new to the colony, once: nothing where it had its look, is known too long, or has no name or place yet.</summary>
    internal static void ConsiderNew(HeardNet net, int now)
    {
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        if (net.looked || !NetReadingRule.StillNew(net.first, now, Mathf.RoundToInt(figures.newNetDays * GenDate.TicksPerDay)) || !Intercepts.Named(net.Net)) return;
        if (FreestFollower() is not { } camera) return;
        if (LikelyTowns(net.Net).FirstOrDefault(static town => town.Faction != Faction.OfPlayer) is not { } town) return;
        // Somebody looks there already, or has: that was its look.
        if (!LookedAt(town.Tile))
        {
            // A side's orders may use twice as many places, so new nets never crowd them out.
            if (camera.Tasks.Count >= figures.followUpsAtOnce) return;
            Send(camera, town, net.Net);
            if (Seen.Wants("radio.new-net-followed", null))
            {
                Seen.Note("radio.new-net-followed", null, camera.Satellite.Label + " to " + town.LabelCap,
                    values: new[] { new KeyValuePair<string, double>("days", (now - net.first) / (double)GenDate.TicksPerDay), new KeyValuePair<string, double>("tasks", camera.Tasks.Count) });
            }
        }
        net.looked = true;
    }

    static void Send(WorldObjectComp_ReconCamera camera, Settlement town, TrafficNet net)
    {
        camera.Ask(town.Tile);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioPlaced_LooksLog".Translate(camera.Satellite.Label.Named("SATELLITE"), town.LabelCap.Named("TOWN"), Intercepts.NetName(net).Named("NET")).Resolve());
    }

    /// <summary>The satellite that follows up what is heard and has the fewest places to look at; null with none.</summary>
    static WorldObjectComp_ReconCamera? FreestFollower() => ReconPictures.Cameras().Where(static camera => camera.FollowsHeard).OrderBy(static camera => camera.Tasks.Count).FirstOrDefault();

    static IEnumerable<Settlement> LikelyTowns(TrafficNet net) => StationPlaces.Of(net).Select(station => StationPlaces.LikelyTown(net, station)).OfType<Settlement>().Distinct();

    /// <summary>Whether a look at this place is asked for, or was taken within days.</summary>
    static bool LookedAt(PlanetTile tile) =>
        Asked(tile) || Pictured(tile, Find.TickManager.TicksGame - Mathf.RoundToInt(PhobosTrafficRulesDef.Current.followUpAgainDays * GenDate.TicksPerDay));

    /// <summary>Whether any satellite is asked for a picture of this place already.</summary>
    internal static bool Asked(PlanetTile tile) => ReconPictures.Cameras().Any(camera => camera.Tasks.Any(task => task.tile == tile));

    static bool Pictured(PlanetTile tile, int since) =>
        ReconPictures.PicturedSince(tile, since, ReconSense.Light) || ReconPictures.PicturedSince(tile, since, ReconSense.Heat) || ReconPictures.PicturedSince(tile, since, ReconSense.Radar);

    /// <summary>The satellite the desk's own button asks: the one with the fewest places to look at; null with none that takes pictures.</summary>
    internal static WorldObjectComp_ReconCamera? ToAsk() => ReconPictures.Cameras().Where(static camera => camera.Looks).OrderBy(static camera => camera.Tasks.Count).FirstOrDefault();
}

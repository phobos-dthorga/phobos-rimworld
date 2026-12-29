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
/// <para>It asks as the player's own button does, and nothing else: one close look a town, kept few (<see cref="PhobosTrafficRulesDef.followUpsAtOnce"/>), and none of a town pictured within
/// days. It goes by the town the bearings point to, never by the plan, so it may be the wrong one.</para>
/// <para>Cost: looked at as orders are told of, and four times a day while they stay busy; a walk of the few recon satellites.</para>
/// </summary>
public static class ReconFollowUps
{
    /// <summary>Asks a satellite that follows up what is heard for the towns this net's orders come from; what the letter says of it, or nothing.</summary>
    internal static string Consider(TrafficNet net)
    {
        List<WorldObjectComp_ReconCamera> able = ReconPictures.Cameras().Where(static camera => camera.FollowsHeard).ToList();
        if (able.Count == 0) return "";
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        int since = Find.TickManager.TicksGame - Mathf.RoundToInt(figures.followUpAgainDays * GenDate.TicksPerDay);
        string said = "";
        foreach (Settlement town in StationPlaces.Of(net).Select(station => StationPlaces.LikelyTown(net, station)).OfType<Settlement>().Distinct().Take(figures.followUpsAtOnce))
        {
            if (Asked(town.Tile) || Pictured(town.Tile, since)) continue;
            WorldObjectComp_ReconCamera camera = able.OrderBy(static one => one.Tasks.Count).First();
            if (camera.Tasks.Count >= 2 * figures.followUpsAtOnce) break;
            camera.Ask(town.Tile);
            said += (said.Length > 0 ? " " : "") + "PhobosRadioPlaced_Looks".Translate(camera.Satellite.Label.Named("SATELLITE"), town.LabelCap.Named("TOWN")).Resolve();
            RadioLog.Add(RadioLogKind.World, "PhobosRadioPlaced_LooksLog".Translate(camera.Satellite.Label.Named("SATELLITE"), town.LabelCap.Named("TOWN"), Intercepts.NetName(net).Named("NET")).Resolve());
            if (Seen.Wants("radio.heard-followed", null)) Seen.Note("radio.heard-followed", null, camera.Satellite.Label + " to " + town.LabelCap);
        }
        return said;
    }

    /// <summary>Whether any satellite is asked for a picture of this place already.</summary>
    internal static bool Asked(PlanetTile tile) => ReconPictures.Cameras().Any(camera => camera.Tasks.Any(task => task.tile == tile));

    static bool Pictured(PlanetTile tile, int since) =>
        ReconPictures.PicturedSince(tile, since, ReconSense.Light) || ReconPictures.PicturedSince(tile, since, ReconSense.Heat) || ReconPictures.PicturedSince(tile, since, ReconSense.Radar);

    /// <summary>The satellite the desk's own button asks: the one with the fewest places to look at; null with none that takes pictures.</summary>
    internal static WorldObjectComp_ReconCamera? ToAsk() => ReconPictures.Cameras().Where(static camera => camera.Looks).OrderBy(static camera => camera.Tasks.Count).FirstOrDefault();
}

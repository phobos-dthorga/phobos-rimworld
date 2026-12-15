using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>Something that may bring down what flies a way (Framework 0.458.0).</summary>
/// <param name="Source">The sort of danger.</param>
/// <param name="Says">Who and where, for a list: "Iron Pact's medium-range missiles at Harrow".</param>
/// <param name="By">Whose it is, or null.</param>
/// <param name="Chance">The chance that it brings it down, with the storyteller's share in it.</param>
/// <param name="Share">Where on the way, as a share of it.</param>
/// <param name="Mistake">Whether it is no enemy, and would fire only by mistake.</param>
/// <param name="Site">The site, where it is one the player can learn of.</param>
public sealed record SkyThreat(PhobosSkyDangerDef Source, string Says, Faction? By, double Chance, double Share, bool Mistake, SkySite? Site = null)
{
    /// <summary>What is seen of it when this is what brought a flight down (Framework 0.460.0): a missile leaving its launcher, where that is somewhere the player can see.</summary>
    public Action? Fires { get; init; }
}

/// <summary>One sort of danger to what flies. It answers for one way at a time, and only when asked.</summary>
public abstract class SkyDanger
{
    public PhobosSkyDangerDef def = null!;

    /// <summary>What threatens this way, with the chances as they are before the storyteller has a say.</summary>
    public abstract IEnumerable<SkyThreat> Along(SkyWay way);
}

/// <summary>
/// Whether what flies across the world map gets through (Framework 0.458.0; docs/development/faction-dispatches.md, FD20): the same for a supply drop, a helper, another faction's flight and another
/// mod's. Whoever asks decides when it is asked, and what a loss means.
/// <para>Cost: nothing until a way is looked at. Then one sum for each site on the list, some hundreds in a full world, and nothing is walked tile by tile.</para>
/// </summary>
public static class Skies
{
    /// <summary>Less than this is not worth a word to the player (authored).</summary>
    public const double WorthSaying = 0.01;

    /// <summary>How far to the side of the middle the ways round go, as shares of the straight way's length, and the least in tiles (authored).</summary>
    static readonly double[] Sideways = { 0.15, 0.3, 0.5, 0.8 };
    const double LeastSideways = 3.0;

    /// <summary>What threatens a way, in the order it is met.</summary>
    /// <param name="share">The storyteller's share of every chance (<c>StoryMercy</c>).</param>
    public static List<SkyThreat> Along(SkyWay way, double share = 1.0)
    {
        var threats = new List<SkyThreat>();
        if (!way.Known || share <= 0.0) return threats;
        foreach (PhobosSkyDangerDef source in DefDatabase<PhobosSkyDangerDef>.AllDefsListForReading)
        {
            try
            {
                foreach (SkyThreat threat in source.Worker.Along(way))
                    if (threat.Chance * share is > 0.0 and var chance) threats.Add(threat with { Chance = Math.Min(1.0, chance) });
            }
            catch (Exception e)
            {
                // One mod's fault must not stop every flight.
                FrameworkMod.Logger.ErrorOnce("Dangers on the way: " + source.defName + " could not say what it threatens: " + e);
            }
        }
        threats.SortBy(static threat => threat.Share);
        return threats;
    }

    /// <summary>The chance that any of them brings it down.</summary>
    public static double Chance(IEnumerable<SkyThreat> threats) => SkyRule.Together(threats.Select(static threat => threat.Chance));

    /// <summary>Flies the way once: what brought it down, or null when it got through.</summary>
    public static SkyThreat? Fly(IReadOnlyList<SkyThreat> threats)
    {
        double one = 1.0 - threats.Aggregate(1.0, static (through, threat) => through * (1.0 - threat.Chance)), all = Chance(threats);
        // Never worse than what was told: past the most there is, every chance is less by the same share.
        double less = one > all && one > 0.0 ? all / one : 1.0;
        foreach (SkyThreat threat in threats)
            if (Rand.Chance((float)(threat.Chance * less))) return threat;
        return null;
    }

    /// <summary>The safest way round by one place, where that is clearly safer than straight across; else null. Of two as safe, the shorter.</summary>
    /// <param name="counts">Which threats are weighed (UA6, Framework 0.572.0): a player's aircraft steers round only the sites the colony knows
    /// of, never by what it cannot know. Null: all of them, as for another faction's flight.</param>
    public static SkyWay? Round(SkyWay straight, double share, Func<SkyThreat, bool>? counts = null)
    {
        double ChanceOf(SkyWay way) => counts == null ? Chance(Along(way, share)) : Chance(Along(way, share).Where(counts));
        double worst = ChanceOf(straight);
        if (!straight.Known || worst <= 0.0) return null;
        SkyWay? best = null;
        double least = worst;
        GlobePoint from = SkyWay.PlaceOf(straight.From), to = SkyWay.PlaceOf(straight.To);
        double toRadian = 1.0 / Find.WorldGrid.ApproxDistanceInTiles(1f);
        foreach (double part in Sideways)
        {
            double off = Math.Max(LeastSideways, part * straight.Tiles) * toRadian;
            foreach (double side in new[] { off, -off })
            {
                var way = new SkyWay(straight.Traveller, straight.From, straight.To, SkyRule.Beside(from, to, side));
                double chance = ChanceOf(way);
                if (chance > least - (best == null ? 0.0 : 0.005)) continue;
                best = way;
                least = chance;
            }
        }
        return best != null && SkyRule.WorthGoingRound(worst, least) ? best : null;
    }

    /// <summary>Somebody has told the player of these, so they are known from now on.</summary>
    public static void Name(IEnumerable<SkyThreat> threats)
    {
        foreach (SkyThreat threat in threats)
            if (threat.Site is { Known: false } site) WorldComponent_PhobosSkies.Current?.Learn(site, "named");
    }
}

/// <summary>The missiles of towns and stations (FD24): those of the traveller's enemies, and by mistake, where a setting allows it, those of anybody else.</summary>
public sealed class SkyDanger_Sites : SkyDanger
{
    public override IEnumerable<SkyThreat> Along(SkyWay way)
    {
        if (WorldComponent_PhobosSkies.Current is not { } skies) yield break;
        SkyTraveller traveller = way.Traveller;
        foreach (SkySite site in skies.Sites)
        {
            if (site.Def.missileTiles <= 0f || site.Faction == traveller.Of) continue;
            bool enemy = site.Faction.HostileTo(traveller.Of);
            // Slice 34 of the 6 Dec 2026 round (FDP14): a transponder answering everyone tells a site that is no enemy whose it is.
            if (!enemy && !FrameworkMod.Settings.friendlyFire) continue;
            // Framework 0.704.0: an ally or a client state keeps the colony's flights on its lists, so it is no danger to them by mistake.
            if (Rules.IffRule.KnownFriend(enemy, traveller.AnswersEveryone, !enemy && traveller.Of.IsPlayer && FlightLists.KeepsColonys(site.Faction))) continue;
            double tiles = way.TilesFrom(site.Tile, out double share);
            if (tiles > site.Def.missileTiles) continue;
            bool warned = skies.Warned(site.Faction, way, share);
            double reach = SkyRule.ReachTiles(site.Def.missileTiles, site.Def.radarTiles, traveller.Metres, traveller.SeenSquareMetres, warned);
            double chance = SkyRule.Chance(site.Def.hitChance, tiles, reach, warned) * traveller.ChanceFactor * (enemy ? 1.0 : site.Def.mistakeShare);
            if (chance > 0.0) yield return new SkyThreat(def, site.Says, site.Faction, chance, share, !enemy, site);
        }
    }
}

/// <summary>Armed places the game or a mod puts on the world map for a while (camps, outposts): somebody there with a missile on the shoulder, or only many rifles, at what flies low over them.</summary>
public sealed class SkyDanger_Camps : SkyDanger
{
    public override IEnumerable<SkyThreat> Along(SkyWay way)
    {
        foreach (Site site in Find.WorldObjects.Sites)
        {
            if (site is WorldObject_PhobosWatchStation || site.Faction is not { } faction || faction.def.techLevel < TechLevel.Industrial || site.ActualThreatPoints <= 0f || !faction.HostileTo(way.Traveller.Of)) continue;
            double tiles = way.TilesFrom(site.Tile, out double share);
            double chance = SkyRule.Chance(def.chance, tiles, def.reachTiles, warned: true) * way.Traveller.ChanceFactor;
            if (chance <= 0.0) continue;
            yield return new SkyThreat(def, "PhobosSky_SiteAlone".Translate(faction.Name.Named("FACTION"), site.Label.Named("SITE"), WorldPlaces.Describe(site.Tile).Named("PLACE")).Resolve(), faction,
                chance, share, false);
        }
    }
}

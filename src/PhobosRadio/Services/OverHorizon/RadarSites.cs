using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Power;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldMap;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a caravan does at a radar site, and to found one (Radio 0.200.0; docs/development/radio-over-the-horizon.md, OH2, OH3). Every refusal says why.</summary>
public static class RadarSites
{
    static List<WorldObjectDef>? kinds;

    /// <summary>The two kinds of site, the sender first.</summary>
    public static List<WorldObjectDef> Kinds => kinds ??= DefDatabase<WorldObjectDef>.AllDefsListForReading
        .Where(static def => def.worldObjectClass != null && typeof(WorldObject_PhobosRadarSite).IsAssignableFrom(def.worldObjectClass) && def.HasModExtension<PhobosRadarSiteExtension>())
        .OrderBy(static def => def.GetModExtension<PhobosRadarSiteExtension>().role).ToList();

    /// <summary>Whether a caravan is offered to found one at all.</summary>
    public static bool Offered => Kinds.Exists(static def => def.GetModExtension<PhobosRadarSiteExtension>().research is not { IsFinished: false });

    static string Count(float tiles) => tiles.ToString("0.#");

    // ---- Founding ----

    /// <summary>Why this caravan cannot found a site of this kind where it is, or null.</summary>
    public static string? FoundRefusal(Caravan caravan, WorldObjectDef kind)
    {
        var site = kind.GetModExtension<PhobosRadarSiteExtension>();
        if (site.research is { IsFinished: false } research) return "PhobosRadarSite_Research".Translate(research.LabelCap.Named("PROJECT")).Resolve();
        if (!CaravanTravel.Halted(caravan)) return "PhobosRadarSite_Moving".Translate().Resolve();
        if (TileRefusal(caravan.Tile) is { } why) return why;
        SiteStage first = site.stages[0];
        return SiteBuild.CanPay(caravan, first) ? null : "PhobosRadarSite_Short".Translate(first.CostText.Named("COST")).Resolve();
    }

    static string? TileRefusal(PlanetTile tile) =>
        !WorldPlaces.OnSurface(tile) || Find.WorldGrid[tile] is { WaterCovered: true } or { hilliness: Hilliness.Mountainous or Hilliness.Impassable } ? "PhobosRadarSite_Land".Translate().Resolve()
        : Find.WorldObjects.ObjectsAt(tile).Any(static here => here is MapParent or WorldObject_PhobosRelayMast or WorldObject_PhobosPowerStation) ? "PhobosRadarSite_Taken".Translate().Resolve() : null;

    /// <summary>What to know before paying, where the other half is missing or stands wrongly; null when the two would work together.</summary>
    public static string? FoundWarning(PlanetTile tile, WorldObjectDef kind)
    {
        var rules = OverHorizonRulesDef.Current;
        RadarSiteRole role = kind.GetModExtension<PhobosRadarSiteExtension>().role;
        WorldObject_PhobosRadarSite? nearest = null;
        float best = float.PositiveInfinity;
        foreach (WorldObject_PhobosRadarSite other in OverHorizon.Sites)
        {
            if (other.Role == role) continue;
            float tiles = WorldPlaces.TilesApart(tile, other.Tile);
            if (OverHorizon.RightApart(tiles)) return null;
            if (tiles >= best) continue;
            (nearest, best) = (other, tiles);
        }
        return nearest == null ? null : (best < rules.leastTilesApart ? "PhobosRadarSite_TooNear" : "PhobosRadarSite_TooFar").Translate(nearest.LabelCap.Named("OTHER"), Count(best).Named("TILES"),
            Count(rules.leastTilesApart).Named("LEAST"), Count(rules.mostTilesApart).Named("MOST")).Resolve();
    }

    public static void Found(Caravan caravan, WorldObjectDef kind, float facing)
    {
        if (FoundRefusal(caravan, kind) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        SiteBuild.PayFirst(caravan, kind.GetModExtension<PhobosRadarSiteExtension>().stages[0]);
        WorldObject_PhobosRadarSite site = WorldObject_PhobosRadarSite.Found(kind, caravan.Tile, facing);
        Messages.Message("PhobosRadarSite_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), site.Label.Named("SITE")), site, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.radar-site", null, site.Role + ".founded")) Seen.Note("radio.radar-site", null, site.LabelCap, site.Role + ".founded");
    }

    // ---- Generators ----

    /// <summary>For trying it: as many of our largest generators as it is at its best with.</summary>
    internal static void DevPower(WorldObject_PhobosRadarSite site)
    {
        ThingDef? largest = DefDatabase<ThingDef>.AllDefsListForReading.Where(static def => def.Minifiable && def.HasComp<CompPhobosRadioisotope>())
            .OrderBy(static def => def.GetCompProperties<CompProperties_Power>().PowerConsumption).FirstOrDefault();
        while (largest != null && site.Watts < site.Site.fullWatts && site.GeneratorRoom > 0)
            site.AddGenerator(ThingMaker.MakeThing(largest, GenStuff.DefaultStuffFor(largest)).MakeMinified());
    }

    /// <summary>For trying it: both sites finished and powered behind a home, looking over it at the nearest enemy town.</summary>
    internal static string DevPair(Map home)
    {
        Settlement? enemy = NearestEnemy(home.Tile, static _ => true);
        float facing = enemy == null ? 0f : Mathf.Round(Find.WorldGrid.GetHeadingFromTo(home.Tile, enemy.Tile) / 45f) % 8f * 45f;
        PlanetTile receiver = DevTile(home.Tile, facing + 180f, 17, 30), sender = receiver.Valid ? DevTile(receiver, facing + 180f, 4, 6) : PlanetTile.Invalid;
        if (!receiver.Valid || !sender.Valid) return "No open land behind " + home.Parent.LabelCap + " for them.";
        foreach ((WorldObjectDef kind, PlanetTile tile) in new[] { (Kinds[0], sender), (Kinds[1], receiver) })
        {
            WorldObject_PhobosRadarSite site = WorldObject_PhobosRadarSite.Found(kind, tile, facing);
            while (!site.Finished) site.FinishStage(quietly: true);
            DevPower(site);
        }
        return "Both sites stand behind " + home.Parent.LabelCap + ", looking " + RadarWarning.CompassOf(facing) + ".";
    }

    static PlanetTile DevTile(PlanetTile from, float bearing, int least, int most)
    {
        var beside = new List<PlanetTile>();
        for (int tiles = least; tiles <= most; tiles++)
        {
            Vector3 wanted = OverHorizon.PointAt(Find.WorldGrid.GetTileCenter(from), bearing, tiles * RadioRulesDef.Current.radarMetresPerWorldTile / 1000f);
            PlanetTile at = from;
            for (int step = 0; step < 200; step++)
            {
                PlanetTile next = TileAir.StepToward(Find.WorldGrid, at, wanted, beside);
                if (next == at) break;
                at = next;
            }
            if (TileRefusal(at) == null) return at;
        }
        return PlanetTile.Invalid;
    }

    static Settlement? NearestEnemy(PlanetTile from, Func<Settlement, bool> also) => Find.WorldObjects.Settlements
        .Where(town => town.Faction is { IsPlayer: false, defeated: false } faction && faction.HostileTo(Faction.OfPlayer) && WorldPlaces.SameLayer(from, town.Tile) && also(town))
        .OrderBy(town => WorldPlaces.TilesApart(from, town.Tile)).FirstOrDefault();

    /// <summary>For trying it: a drop raid on a home as the storyteller would send one, from the enemy whose nearest town this radar looks at. Says what became of it.</summary>
    internal static string DevRaid(WorldObject_PhobosRadarSite site)
    {
        foreach (Map home in Find.Maps)
        {
            if (!home.IsPlayerHome || home.IsPocketMap || !WorldPlaces.SameLayer(home.Tile, site.Tile)) continue;
            foreach (Faction enemy in Find.FactionManager.AllFactionsVisible.Where(static faction => faction.HostileTo(Faction.OfPlayer) && !faction.def.pawnGroupMakers.NullOrEmpty()))
            {
                if (NearestEnemy(home.Tile, town => town.Faction == enemy) is not { } town || !OverHorizon.InView(site.Tile, site.Facing, Find.WorldGrid.GetTileCenter(town.Tile))) continue;
                IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, home);
                (parms.faction, parms.raidArrivalMode) = (enemy, PawnsArrivalModeDefOf.EdgeDrop);
                if (RadarWarning.TryHold(new FiringIncident(IncidentDefOf.RaidEnemy, null, parms))) return "A raid by " + enemy.Name + " is on its way to " + home.Parent.LabelCap + ".";
            }
        }
        return "No radar saw a raid from the towns it looks at, now. None was sent.";
    }

    // ---- The buttons of a caravan at a site ----

    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, WorldObject_PhobosRadarSite site)
    {
        if (site.Build.HandOverButton(caravan, site, RadarSiteTextures.HandOver) is { } give) yield return give;
    }
}

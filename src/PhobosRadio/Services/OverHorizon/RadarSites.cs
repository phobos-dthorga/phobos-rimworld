using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Power;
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

    public static string CostText(RadarSiteStage stage) => stage.cost.Select(static cost => cost.count + " " + cost.thingDef.label).ToCommaList(useAnd: true);

    public static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>Who rides in a caravan's vehicles, and whether its vehicles are driving: the vehicles tie-in says so, as the game's own caravan knows neither.</summary>
    public static Func<Caravan, IEnumerable<Pawn>>? Aboard;
    public static Func<Caravan, bool>? Driving;

    public static bool Halted(Caravan caravan) => caravan.pather is not { MovingNow: true } && Driving?.Invoke(caravan) != true;

    /// <summary>Everybody with a caravan who can be put to work, on foot or in a vehicle.</summary>
    public static IEnumerable<Pawn> Hands(Caravan caravan) => (Aboard is { } aboard ? caravan.PawnsListForReading.Concat(aboard(caravan)) : caravan.PawnsListForReading).Where(CaravanHands.CanWork).Distinct();

    static string Count(float tiles) => tiles.ToString("0.#");

    // ---- Founding ----

    /// <summary>Why this caravan cannot found a site of this kind where it is, or null.</summary>
    public static string? FoundRefusal(Caravan caravan, WorldObjectDef kind)
    {
        var site = kind.GetModExtension<PhobosRadarSiteExtension>();
        if (site.research is { IsFinished: false } research) return "PhobosRadarSite_Research".Translate(research.LabelCap.Named("PROJECT")).Resolve();
        if (!Halted(caravan)) return "PhobosRadarSite_Moving".Translate().Resolve();
        if (TileRefusal(caravan.Tile) is { } why) return why;
        RadarSiteStage first = site.stages[0];
        return first.cost.Any(cost => Stacks.Count(Carried(caravan, cost.thingDef)) < cost.count) ? "PhobosRadarSite_Short".Translate(CostText(first).Named("COST")).Resolve() : null;
    }

    static string? TileRefusal(PlanetTile tile) =>
        !WorldPlaces.OnSurface(tile) || Find.WorldGrid[tile] is { WaterCovered: true } or { hilliness: Hilliness.Mountainous or Hilliness.Impassable } ? "PhobosRadarSite_Land".Translate().Resolve()
        : Find.WorldObjects.ObjectsAt(tile).Any(static here => here is MapParent or WorldObject_PhobosRelayMast) ? "PhobosRadarSite_Taken".Translate().Resolve() : null;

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
        foreach (ThingDefCountClass cost in kind.GetModExtension<PhobosRadarSiteExtension>().stages[0].cost) Stacks.Spend(Carried(caravan, cost.thingDef), cost.count);
        WorldObject_PhobosRadarSite site = WorldObject_PhobosRadarSite.Found(kind, caravan.Tile, facing);
        Messages.Message("PhobosRadarSite_Founded".Translate(caravan.LabelCap.Named("CARAVAN"), site.Label.Named("SITE")), site, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.radar-site", null, site.Role + ".founded")) Seen.Note("radio.radar-site", null, site.LabelCap, site.Role + ".founded");
    }

    // ---- Generators ----

    /// <summary>The comp that makes a packed building a generator a site can run on, or its watts by its Def for another mod's.</summary>
    public static float WattsOf(Thing packed)
    {
        Thing? inner = packed is MinifiedThing { InnerThing: { } inside } ? inside : packed;
        if (inner.TryGetComp<CompPhobosRadioisotope>() is { } ours) return ours.WattsNow;
        return Mathf.Max(0f, -(inner.def.GetCompProperties<CompProperties_Power>()?.PowerConsumption ?? 0f));
    }

    static bool Takes(WorldObject_PhobosRadarSite site, Thing thing) => thing is MinifiedThing { InnerThing: ThingWithComps inner }
        && (inner.GetComp<CompPhobosRadioisotope>() is { WattsNow: > 0f } || site.Site.otherGenerators.Contains(inner.def.defName));

    static List<Thing> CarriedGenerators(Caravan caravan, WorldObject_PhobosRadarSite site) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => Takes(site, thing)).ToList();

    static string GeneratorLabel(Thing packed) => PackedThings.CountsAs(packed)!.LabelCap + " (" + WattsOf(packed).ToString("0") + " W)";

    static void SetUp(Caravan caravan, WorldObject_PhobosRadarSite site, IEnumerable<Thing> packs)
    {
        int count = 0;
        foreach (Thing packed in packs)
        {
            if (site.GeneratorRoom <= 0) break;
            Thing one = packed.SplitOff(1);
            one.holdingOwner?.Remove(one);
            site.AddGenerator(one);
            count++;
        }
        if (count == 0) return;
        Messages.Message("PhobosRadarSite_GeneratorsSet".Translate(count.Named("COUNT"), site.Label.Named("SITE"), site.Watts.ToString("0").Named("WATTS")), site, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.radar-site", null, "power")) Seen.Note("radio.radar-site", null, site.LabelCap + ", " + site.Watts.ToString("0") + " W", "power");
    }

    static void TakeBack(Caravan caravan, WorldObject_PhobosRadarSite site, Thing packed)
    {
        if (site.TakeGenerator(packed) is not { } taken) return;
        CaravanInventoryUtility.GiveThing(caravan, taken);
        Messages.Message("PhobosRadarSite_GeneratorTaken".Translate(GeneratorLabel(taken).Named("GENERATOR"), site.Label.Named("SITE")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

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
        if (site.Wanting(nextStageOnly: false).Any())
        {
            var give = new Command_Action
            {
                defaultLabel = "PhobosRadarSite_HandOver".Translate(),
                defaultDesc = "PhobosRadarSite_HandOverDesc".Translate(site.Label.Named("SITE"),
                    site.Wanting(nextStageOnly: false).Select(static want => want.count + " " + want.thingDef.label).ToCommaList(useAnd: true).Named("WANTS")),
                icon = RadarSiteTextures.HandOver,
                action = () =>
                {
                    if (site.HandOver(caravan) is { } gave)
                        Messages.Message("PhobosRadarSite_HandedOver".Translate(gave.Named("GOODS"), site.Label.Named("SITE")), site, MessageTypeDefOf.TaskCompletion, historical: false);
                },
            };
            if (!site.Wanting(nextStageOnly: false).Any(want => Carried(caravan, want.thingDef).Any())) give.Disable("PhobosRadarSite_HandOverNone".Translate());
            yield return give;
        }
        List<Thing> packs = CarriedGenerators(caravan, site);
        var set = new Command_Action
        {
            defaultLabel = "PhobosRadarSite_SetGenerator".Translate(),
            defaultDesc = "PhobosRadarSite_SetGeneratorDesc".Translate(site.Label.Named("SITE"), site.Site.leastWatts.ToString("0").Named("LEAST"), site.Site.fullWatts.ToString("0").Named("FULL")),
            icon = RadarSiteTextures.Generator,
            action = () =>
            {
                var options = packs.GroupBy(GeneratorLabel).Select(kind => new FloatMenuOption(kind.Key, () => SetUp(caravan, site, kind.Take(1)))).ToList();
                if (packs.Count > 1) options.Insert(0, new FloatMenuOption("PhobosRadarSite_AllGenerators".Translate(packs.Count.Named("COUNT")), () => SetUp(caravan, site, packs)));
                if (options.Count == 1) options[0].action();
                else Find.WindowStack.Add(new FloatMenu(options));
            },
        };
        if (site.GeneratorRoom <= 0) set.Disable("PhobosRadarSite_NoRoom".Translate(site.Site.mostGenerators.Named("COUNT")));
        else if (packs.Count == 0) set.Disable("PhobosRadarSite_NoneCarried".Translate());
        yield return set;
        if (site.PackedGenerators.Count == 0) yield break;
        yield return new Command_Action
        {
            defaultLabel = "PhobosRadarSite_TakeGenerator".Translate(),
            defaultDesc = "PhobosRadarSite_TakeGeneratorDesc".Translate(site.Label.Named("SITE")),
            icon = RadarSiteTextures.TakeGenerator,
            action = () => Find.WindowStack.Add(new FloatMenu(site.PackedGenerators.GroupBy(GeneratorLabel)
                .Select(kind => new FloatMenuOption(kind.Key, () => TakeBack(caravan, site, kind.First()))).ToList())),
        };
    }
}

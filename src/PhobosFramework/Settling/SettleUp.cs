using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>What one settling up did, for its letter, its seen-in-play note and the log.</summary>
public sealed class SettleReport
{
    public double hours;
    public SettleLines lines;
    public int people, animals;
    public float eaten, feedEaten, grazed;
    public readonly List<Pawn> hungry = new();
    public int healed, aged, gatherables, plantsGrown, frostbitten, spoiled;

    public bool Nothing => hours <= 0.0;
}

/// <summary>
/// Settling up (Framework 0.728.0; SB3 and SB4 in docs/development/strategic-submarine.md, PS7 to PS9 in docs/development/places-that-sleep.md):
/// the one service that applies the hours a room was closed or a place rested to the real things, when it comes back. Its sums are
/// <see cref="SettleUpRule"/>'s and every rate is the game's own; this reads the game's figures and writes the answers. A host chooses its lines
/// (<see cref="SettleLines"/>); what it does not choose waits, and <see cref="SettleUpRule.List"/> names it.
/// <para><b>The hourly sums</b> are run once, at the end: the tile's temperature and the sun's light are read for each hour of the spell
/// [C: <c>GenTemperature.GetTemperatureFromSeasonAtTile</c>, <c>OffsetFromSunCycle</c>, <c>GenCelestial.CelestialSunGlow</c>], with the
/// weather's own swings left out [A], and every line reads that one list.</para>
/// <para>Cost: nothing while away. Once on return: one pass over the place's things, and the spell's hours once for each kind of plant.</para>
/// </summary>
public static class SettleUp
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Settling");

    // ---- The game's own figures that it keeps to itself, read by name ----

    static readonly MethodInfo? LeaflessThreshold = AccessTools.PropertyGetter(typeof(Plant), "LeaflessTemperatureThresh");
    static readonly AccessTools.FieldRef<CompHasGatherableBodyResource, float>? Fullness = FieldOrNull<CompHasGatherableBodyResource, float>("fullness");
    static readonly MethodInfo? GatherDays = AccessTools.PropertyGetter(typeof(CompHasGatherableBodyResource), "GatherResourcesIntervalDays");
    static readonly MethodInfo? GatherActive = AccessTools.PropertyGetter(typeof(CompHasGatherableBodyResource), "Active");
    static readonly AccessTools.FieldRef<CompEggLayer, float>? EggProgress = FieldOrNull<CompEggLayer, float>("eggProgress");
    static readonly AccessTools.FieldRef<CompEggLayer, int>? EggFertilized = FieldOrNull<CompEggLayer, int>("fertilizationCount");
    static readonly MethodInfo? EggActive = AccessTools.PropertyGetter(typeof(CompEggLayer), "Active");

    static AccessTools.FieldRef<T, F>? FieldOrNull<T, F>(string name)
    {
        try
        {
            return AccessTools.FieldRefAccess<T, F>(name);
        }
        catch (Exception)
        {
            return null;
        }
    }

    // ---- Rooms (step 4 of rooms that close) ----

    /// <summary>Ages every rotting thing among these by some ticks of full-speed rot: a room's food at opening. The number aged.</summary>
    public static int Spoil(IEnumerable<Thing> things, int rotTicks)
    {
        if (rotTicks <= 0) return 0;
        int spoiled = 0;
        foreach (Thing thing in things)
        {
            if (thing is Pawn || thing.TryGetComp<CompRottable>() is not { } rot) continue;
            rot.RotProgress += rotTicks;
            spoiled++;
        }
        return spoiled;
    }

    // ---- Places (PS7 to PS9) ----

    /// <summary>The tile's hours over a spell, read once and shared by every line.</summary>
    public static List<SpellHour> Hours(PlanetTile tile, int fromTick, int toTick)
    {
        float longitude = Find.WorldGrid.LongLatOf(tile).x;
        var hours = new List<SpellHour>();
        foreach ((int tick, double weight) in SettleUpRule.HourTicks(fromTick, toTick))
        {
            int abs = GenDate.TickGameToAbs(tick);
            float temperature = GenTemperature.GetTemperatureFromSeasonAtTile(abs, tile) + GenTemperature.OffsetFromSunCycle(abs, tile);
            hours.Add(new SpellHour(temperature, GenCelestial.CelestialSunGlow(tile, abs), GenDate.DayPercent(abs, longitude), weight));
        }
        return hours;
    }

    /// <summary>
    /// Settles a place that rested from <paramref name="fromTick"/> to <paramref name="toTick"/>: its people and animals eat from its stores,
    /// heal, age and fill; its plants grow and meet the frosts; its food spoils. Each by its line. What it did.
    /// </summary>
    public static SettleReport Place(Map map, int fromTick, int toTick, SettleLines lines)
    {
        var report = new SettleReport { hours = SettleUpRule.Hours(fromTick, toTick), lines = lines };
        if (report.Nothing || lines == SettleLines.None) return report;
        List<SpellHour> hours = Hours(map.Tile, fromTick, toTick);
        int ticks = toTick - fromTick;

        // Plants first: grazing animals then eat from what grew.
        if ((lines & (SettleLines.PlantsGrow | SettleLines.Frost)) != 0) Plants(map, hours, ticks, lines, report);

        if ((lines & SettleLines.Living) != 0)
        {
            var people = new List<Pawn>();
            var animals = new List<Pawn>();
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (!Census.Lives(pawn)) continue;
                if (pawn.RaceProps.Humanlike) people.Add(pawn);
                else animals.Add(pawn);
            }
            report.people = people.Count;
            report.animals = animals.Count;
            var fedHours = new Dictionary<Pawn, double>();
            if ((lines & SettleLines.PeopleEat) != 0) PeopleEat(map, people, report, fedHours);
            if ((lines & SettleLines.AnimalsEat) != 0) AnimalsEat(map, animals, report, fedHours);
            foreach (Pawn pawn in people.Concat(animals))
            {
                if (pawn.Dead) continue;
                // Held still from eating: fed throughout. Otherwise the hours they had food, and the hours before they starved.
                double fed = fedHours.TryGetValue(pawn, out double h) ? h : report.hours;
                if ((lines & SettleLines.Healing) != 0 && Heal(pawn, fed)) report.healed++;
                if ((lines & SettleLines.Gatherables) != 0) report.gatherables += Fill(pawn, fed);
                if ((lines & SettleLines.Ageing) != 0 && pawn.ageTracker != null)
                {
                    pawn.ageTracker.AgeTickMothballed(ticks);
                    report.aged++;
                }
            }
        }

        if ((lines & SettleLines.Spoil) != 0) report.spoiled = SpoilPlace(map, hours);
        return report;
    }

    // ---- Plants (PS9) ----

    static void Plants(Map map, List<SpellHour> hours, int ticks, SettleLines lines, SettleReport report)
    {
        double? coldest = SettleUpRule.Coldest(hours);
        var byKind = new Dictionary<ThingDef, double>();
        foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).ToList())
        {
            if (thing is not Plant plant || !plant.Spawned || plant.Destroyed) continue;
            // Under a roof a plant lives by lamps, whose power waits with everything else's: it waits too (a stated limit).
            if (map.roofGrid.Roofed(plant.Position)) continue;
            if ((lines & SettleLines.Frost) != 0 && !plant.LeaflessNow && LeaflessThreshold?.Invoke(plant, null) is float threshold
                && SettleUpRule.MetFrost(coldest, threshold))
            {
                plant.MakeLeafless(Plant.LeaflessCause.Cold, sendMessage: false);
                report.frostbitten++;
                if (plant.Destroyed) continue;
            }
            if ((lines & SettleLines.PlantsGrow) == 0) continue;
            plant.Age += ticks;
            if (plant.LifeStage != PlantLifeStage.Growing || plant.Blighted) continue;
            PlantGrowthFigures figures = Figures(plant.def);
            if (!byKind.TryGetValue(plant.def, out double growing)) byKind[plant.def] = growing = SettleUpRule.GrowingHours(figures, hours);
            if (growing <= 0.0) continue;
            float before = plant.Growth;
            plant.Growth = (float)SettleUpRule.Grow(before, figures, growing, plant.GrowthRateFactor_Fertility);
            if (plant.Growth <= before) continue;
            report.plantsGrown++;
            if ((int)(before * 10f) != (int)(plant.Growth * 10f)) map.mapDrawer.MapMeshDirty(plant.Position, MapMeshFlagDefOf.Things);
        }
    }

    static PlantGrowthFigures Figures(ThingDef def)
    {
        PlantProperties plant = def.plant;
        return new PlantGrowthFigures(plant.growDays, plant.minGrowthTemperature, plant.minOptimalGrowthTemperature, plant.maxOptimalGrowthTemperature,
            plant.maxGrowthTemperature, plant.growMinGlow, plant.growOptimalGlow);
    }

    // ---- Eating (PS7, PS8) ----

    /// <summary>The food in a place's storage for one kind of eater, in the order it is eaten: what rots soonest first, then the best.</summary>
    static List<Thing> Stores(Map map, Census.Kind kind) => map.listerThings.AllThings
        .Where(thing => thing.Spawned && !thing.IsForbidden(Faction.OfPlayer) && thing.IsInAnyStorage() && Census.FoodKind(thing) == kind)
        .OrderBy(static thing => thing.TryGetComp<CompRottable>() is { } rot ? rot.TicksUntilRotAtCurrentTemp : int.MaxValue)
        .ThenByDescending(static thing => thing.def.ingestible.preferability)
        .ToList();

    /// <summary>Takes the nutrition from the stores, whole units in order. The nutrition taken.</summary>
    static float TakeFrom(List<Thing> stores, double nutrition)
    {
        var stacks = stores.Select(static thing => new FoodStack(thing.stackCount, thing.GetStatValue(StatDefOf.Nutrition))).ToList();
        int[] taken = SettleUpRule.Take(stacks, nutrition);
        float eaten = 0f;
        for (int i = 0; i < taken.Length; i++)
        {
            if (taken[i] <= 0) continue;
            eaten += (float)(taken[i] * stacks[i].NutritionPerUnit);
            Thing thing = stores[i];
            if (taken[i] >= thing.stackCount) thing.Destroy();
            else thing.SplitOff(taken[i]).Destroy();
        }
        return eaten;
    }

    static Eater EaterOf(Pawn pawn)
    {
        Need_Food need = pawn.needs.food;
        float malnutrition = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Malnutrition)?.Severity ?? 0f;
        // The game spreads each person's rate between 0.8 and 1.2 by their id [C: Need_Food.MalnutritionSeverityPerInterval].
        double spread = Mathf.Lerp(0.8f, 1.2f, Rand.ValueSeeded(pawn.thingIDNumber ^ 0x26EF7A));
        return new Eater(need.CurLevel, Census.NutritionPerDay(pawn), malnutrition, SettleUpRule.MalnutritionPerHour(spread));
    }

    /// <summary>
    /// Malnutrition stops short of what kills [A, card settle-hunger-kills]: their work did not happen either, so the hunt or the foraging that
    /// might have fed them is not counted.
    /// </summary>
    static double MalnutritionCap => HediffDefOf.Malnutrition.lethalSeverity > 0f ? HediffDefOf.Malnutrition.lethalSeverity - 0.01 : 0.99;

    static void Fed(Pawn pawn, Eater eater, double hoursFed, double hoursShort, SettleReport report, Dictionary<Pawn, double> fedHours)
    {
        Ate ate = SettleUpRule.Settle(eater, hoursFed, hoursShort, MalnutritionCap);
        pawn.needs.food.CurLevel = (float)ate.FoodLevel;
        float change = (float)(ate.Malnutrition - eater.Malnutrition);
        if (Math.Abs(change) > 1e-6f) HealthUtility.AdjustSeverity(pawn, HediffDefOf.Malnutrition, change);
        fedHours[pawn] = report.hours - ate.HoursStarving;
        if (ate.WentHungry) report.hungry.Add(pawn);
    }

    static void PeopleEat(Map map, List<Pawn> people, SettleReport report, Dictionary<Pawn, double> fedHours)
    {
        if (people.Count == 0) return;
        var eaters = people.Select(EaterOf).ToList();
        List<Thing> stores = Stores(map, Census.Kind.People);
        double pool = stores.Sum(static thing => (double)Census.Nutrition(thing));
        StockDraw draw = SettleUpRule.DrawDown(pool, SettleUpRule.NutritionPerHour(eaters), report.hours);
        report.eaten = TakeFrom(stores, draw.Drawn);
        for (int i = 0; i < people.Count; i++) Fed(people[i], eaters[i], draw.HoursMet, draw.HoursShort, report, fedHours);
    }

    /// <summary>
    /// The player's animals eat together: grazers from the place's open pasture first (wild plants outside growing zones, under open sky), then
    /// everyone from the feed in storage [A]. A grazed plant gives up the same share of its growth as the pasture gave of its food.
    /// </summary>
    static void AnimalsEat(Map map, List<Pawn> animals, SettleReport report, Dictionary<Pawn, double> fedHours)
    {
        if (animals.Count == 0) return;
        var eaters = animals.Select(EaterOf).ToList();
        double perHour = SettleUpRule.NutritionPerHour(eaters);
        double grazersPerHour = 0.0;
        for (int i = 0; i < animals.Count; i++)
            if (animals[i].RaceProps.Eats(FoodTypeFlags.Plant)) grazersPerHour += eaters[i].NutritionPerDay / 24.0;

        double grazedAll = 0.0;
        if (grazersPerHour > 0.0)
        {
            List<Plant> pasture = map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>()
                .Where(plant => plant.Spawned && plant.def.ingestible != null && plant.IngestibleNow && !map.roofGrid.Roofed(plant.Position)
                    && map.zoneManager.ZoneAt(plant.Position) is not Zone_Growing)
                .ToList();
            double pool = pasture.Sum(static plant => (double)plant.GetStatValue(StatDefOf.Nutrition));
            StockDraw graze = SettleUpRule.DrawDown(pool, grazersPerHour, report.hours);
            grazedAll = graze.Drawn;
            if (pool > 0.0 && grazedAll > 0.0)
            {
                float keep = (float)(1.0 - grazedAll / pool);
                foreach (Plant plant in pasture) plant.Growth = Mathf.Max(0.05f, plant.Growth * keep);
            }
        }
        report.grazed = (float)grazedAll;

        // What grazing did not cover comes from the feed, at the same rate across the spell.
        double fromFeed = Math.Max(0.0, perHour * report.hours - grazedAll);
        List<Thing> stores = Stores(map, Census.Kind.Animals);
        double feedPool = stores.Sum(static thing => (double)Census.Nutrition(thing));
        StockDraw feed = SettleUpRule.DrawDown(feedPool, fromFeed / report.hours, report.hours);
        report.feedEaten = TakeFrom(stores, feed.Drawn);
        // Together they were fed as long as the grazing and the feed lasted: the hours the feed met, the grazing being the first of it.
        double met = fromFeed <= 0.0 ? report.hours : feed.HoursMet;
        for (int i = 0; i < animals.Count; i++) Fed(animals[i], eaters[i], met, report.hours - met, report, fedHours);
    }

    // ---- Healing (PS7) ----

    /// <summary>Wounds heal by the game's slow rates for the hours their owner was fed [C]; whether any healed.</summary>
    static bool Heal(Pawn pawn, double hoursFed)
    {
        if (hoursFed <= 0.0 || !(pawn.RaceProps.IsFlesh || pawn.RaceProps.IsAnomalyEntity)) return false;
        HediffSet set = pawn.health.hediffSet;
        double stageFactor = 1.0;
        foreach (Hediff hediff in set.hediffs)
            if (hediff.CurStage is { naturalHealingFactor: not -1f } stage) stageFactor *= stage.naturalHealingFactor;
        double scale = pawn.HealthScale, factor = pawn.GetStatValue(StatDefOf.InjuryHealingFactor);
        double days = hoursFed / 24.0;
        bool healed = false;

        List<Hediff_Injury> natural = set.hediffs.OfType<Hediff_Injury>().Where(static injury => injury.CanHealNaturally()).ToList();
        if (natural.Count > 0) healed |= HealAll(natural, SettleUpRule.NaturalHealPerDay(stageFactor, scale, factor) * days);
        List<Hediff_Injury> tended = set.hediffs.OfType<Hediff_Injury>().Where(static injury => injury.CanHealFromTending()).ToList();
        if (tended.Count > 0)
        {
            double quality = tended.Average(static injury => injury.TryGetComp<HediffComp_TendDuration>()?.tendQuality ?? 0f);
            healed |= HealAll(tended, SettleUpRule.TendedHealPerDay(quality, scale, factor) * days);
        }
        return healed;
    }

    static bool HealAll(List<Hediff_Injury> injuries, double pool)
    {
        double[] heal = SettleUpRule.Spread(pool, injuries.Select(static injury => (double)injury.Severity).ToList());
        bool any = false;
        for (int i = 0; i < injuries.Count; i++)
        {
            if (heal[i] <= 0.0) continue;
            injuries[i].Heal((float)heal[i]);
            any = true;
        }
        return any;
    }

    // ---- Milk, wool and eggs (PS8) ----

    /// <summary>Fills a pawn's gatherables for the hours they were fed [C: each comp's interval and the body's growth speed]. How many filled.</summary>
    static int Fill(Pawn pawn, double hoursFed)
    {
        if (hoursFed <= 0.0 || pawn.AllComps == null) return 0;
        float speed = PawnUtility.BodyResourceGrowthSpeed(pawn);
        int filled = 0;
        foreach (ThingComp comp in pawn.AllComps)
        {
            if (comp is CompHasGatherableBodyResource gather && Fullness != null && GatherActive?.Invoke(gather, null) is true
                && GatherDays?.Invoke(gather, null) is int days)
            {
                ref float fullness = ref Fullness(gather);
                fullness = (float)SettleUpRule.Fill(fullness, SettleUpRule.GatherPerHour(days, speed), hoursFed);
                filled++;
            }
            else if (comp is CompEggLayer eggs && EggProgress != null && EggFertilized != null && EggActive?.Invoke(eggs, null) is true)
            {
                ref float progress = ref EggProgress(eggs);
                double cap = SettleUpRule.EggCap(eggs.Props.eggProgressUnfertilizedMax, EggFertilized(eggs) > 0);
                progress = (float)SettleUpRule.Fill(progress, SettleUpRule.GatherPerHour(eggs.Props.eggLayIntervalDays, speed), hoursFed, cap);
                filled++;
            }
        }
        return filled;
    }

    // ---- Spoiling ----

    /// <summary>
    /// Food spoils by the hours away: under open sky or in a room open to the weather, by the tile's hours; indoors, at the room's air as it is
    /// now, which its machines held while it rested (their fuel and charge wait with the rest, a stated limit) [A]. The number aged.
    /// </summary>
    static int SpoilPlace(Map map, List<SpellHour> hours)
    {
        int outdoors = (int)Math.Round(SettleUpRule.RotHours(hours) * ElapsedRule.TicksPerHour);
        double total = hours.Sum(static hour => hour.Weight);
        int spoiled = 0;
        foreach (Thing thing in map.listerThings.AllThings.ToList())
        {
            if (thing is Pawn || !thing.Spawned || thing.TryGetComp<CompRottable>() is not { } rot) continue;
            Room? room = thing.GetRoom();
            int ticks = room == null || room.UsesOutdoorTemperature
                ? outdoors
                : (int)Math.Round(total * RoomSpoilRule.RotRate(room.Temperature) * ElapsedRule.TicksPerHour);
            if (ticks <= 0) continue;
            rot.RotProgress += ticks;
            spoiled++;
        }
        return spoiled;
    }

    /// <summary>A short line for the log.</summary>
    public static string Describe(SettleReport report) =>
        $"{report.hours:0.#} h: {report.people} people ate {report.eaten:0.##}, {report.animals} animals grazed {report.grazed:0.##} and ate {report.feedEaten:0.##} "
        + $"of feed, {report.hungry.Count} went hungry; {report.healed} healed, {report.aged} aged, {report.gatherables} filled; {report.plantsGrown} plants grew, "
        + $"{report.frostbitten} met frost; {report.spoiled} things spoiled";
}

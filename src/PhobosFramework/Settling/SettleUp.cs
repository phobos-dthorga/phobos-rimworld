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
    /// <summary>What the people gathered from wild plants and hunted, in nutrition, and how many plants and animals that took (card settle-hunger-kills).</summary>
    public float foraged, hunted;
    public int plantsGathered, animalsHunted;
    /// <summary>The power nets run, those that failed, the fuel burnt, and the rooms that lost their air (card settle-indoor-air).</summary>
    public int nets, netsFailed, roomsDrifted;
    public float fuelBurnt;
    /// <summary>What the mind lines did to the people (slice sub-pe-s3), or null when neither rest nor recreation was settled.</summary>
    public MindReport? minds;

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

    /// <summary>
    /// Ages every rotting thing among these, and everything they hold, by some ticks of full-speed rot: a room's food at opening, people's packs
    /// and containers included (fault-read A11). A thing whose rot the game holds still (a fertilised egg that can hatch) is left. The number aged.
    /// </summary>
    public static int Spoil(IEnumerable<Thing> things, int rotTicks)
    {
        if (rotTicks <= 0) return 0;
        int spoiled = 0;
        foreach (Thing thing in WithContents(things))
            if (Age(thing, rotTicks)) spoiled++;
        return spoiled;
    }

    /// <summary>
    /// <see cref="Spoil"/> for things still off the map (Framework 0.914.1, SV38): everything but the bodies among them, which it hands back for
    /// <see cref="SpoilBodies"/> once they are set down. A body that dries out may drop what it carries where it lies (Altered Carbon 2 drops the
    /// person's neural stack [C: its <c>CompRottable_Stage_Patch</c>]), and off the map that place is nowhere: the person was lost. Goods cannot
    /// wait as bodies do: a stack set down may join one already lying there, and would then age that one too.
    /// </summary>
    public static List<Corpse> SpoilGoods(IEnumerable<Thing> things, int rotTicks)
    {
        var bodies = new List<Corpse>();
        if (rotTicks <= 0) return bodies;
        foreach (Thing thing in WithContents(things))
        {
            if (thing is Corpse body) bodies.Add(body);
            else Age(thing, rotTicks);
        }
        return bodies;
    }

    /// <summary>Ages the bodies <see cref="SpoilGoods"/> handed back, each only where it is on a map; one that is not stays as fresh as it was. The number left so.</summary>
    public static int SpoilBodies(List<Corpse> bodies, int rotTicks)
    {
        int offMap = 0;
        foreach (Corpse body in bodies)
        {
            if (body.Destroyed || body.MapHeld == null) offMap++;
            else Age(body, rotTicks);
        }
        return offMap;
    }

    static bool Age(Thing thing, int rotTicks)
    {
        if (Rotting(thing) is not { } rot) return false;
        rot.RotProgress += rotTicks;
        return true;
    }

    /// <summary>
    /// The ticks of full-speed rot a closed room's things took while closed, from its ledger: its air at closing drifting to
    /// <paramref name="outside"/>, with no hours of power, as the ledger keeps none of its machines' power (step 4's rule). For a room set
    /// down again and a room set ashore alike (fault-read A11).
    /// </summary>
    public static int ClosedRotTicks(Rooms.PhobosRoomLedger ledger, float outside)
    {
        // The room's air at closing: the first room the ledger wrote (packed cell, then hundredths of a degree), else the air outside now.
        float closedAt = ledger.temperatures.Count >= 2 ? ledger.temperatures[1] / 100f : outside;
        var spell = new ClosedSpell(RoomSpoilRule.HoursClosed(ledger.closedAt, GameNow.Ticks()), 0.0, closedAt, outside, RoomSpoilRule.DefaultDriftHours);
        return RoomSpoilRule.RotTicks(spell);
    }

    /// <summary>A thing's rot, when the game would rot it now: not a pawn, and its rot active [C: <c>CompRottable.Active</c>, off for an egg that can hatch].</summary>
    static CompRottable? Rotting(Thing thing) => thing is Pawn || thing.TryGetComp<CompRottable>() is not { Active: true } rot ? null : rot;

    /// <summary>
    /// Every thing given, and everything each holds however deep (a pawn's pack, gear and clothes, a container's goods), but never what the game
    /// holds still: a cryptosleep casket's, or a holder whose contents do not tick [C: <c>ThingOwnerUtility.ContentsSuspended</c>,
    /// <c>ThingOwner.dontTickContents</c>].
    /// </summary>
    static List<Thing> WithContents(IEnumerable<Thing> things)
    {
        var all = new List<Thing>();
        var inner = new List<Thing>();
        foreach (Thing thing in things)
        {
            all.Add(thing);
            if (thing is not IThingHolder holder) continue;
            ThingOwnerUtility.GetAllThingsRecursively(holder, inner, allowUnreal: true, passCheck: Ticks);
            all.AddRange(inner);
        }
        return all;
    }

    static bool Ticks(IThingHolder holder) => !ThingOwnerUtility.ContentsSuspended(holder) && holder.GetDirectlyHeldThings() is not { dontTickContents: true };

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
            // Their rest and recreation (slice sub-pe-s3; ends the waiting line for sleep, fault-read B14): a night's sleep a day, and what the
            // place's own comforts give. The outdoors stay theirs to walk out into, so that line is a closed room's only.
            if ((lines & (SettleLines.Rest | SettleLines.Recreation)) != 0)
            {
                int kinds = MindLines.RecreationKinds(map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial));
                report.minds = MindLines.Settle(people.Where(static p => !p.Dead).ToList(), report.hours, toTick,
                    new MindPlan(lines & (SettleLines.Rest | SettleLines.Recreation), MindLines.NoBill), kinds, 0);
                if (report.minds.people > 0 && Seen.Wants("places.minds-settled", null))
                    Seen.Note("places.minds-settled", null, MindLines.Describe(report.minds), values: new[]
                    {
                        new KeyValuePair<string, double>("people", report.minds.people), new KeyValuePair<string, double>("kinds", report.minds.kinds),
                    });
            }
        }

        PowerReport? power = null;
        if ((lines & SettleLines.FuelAndCharge) != 0)
        {
            power = PlacePower.Settle(map, hours);
            report.nets = power.nets;
            report.netsFailed = power.failed;
            report.fuelBurnt = power.fuelBurnt;
        }
        if ((lines & SettleLines.Spoil) != 0) report.spoiled = SpoilPlace(map, hours, power, report);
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
            // A sown plant ages by the whole spell; a wild one never past its lifespan, while wild plants spreading waits (fault-read B9).
            plant.Age = plant.sown ? plant.Age + ticks
                : SettleUpRule.WildPlantAge(plant.Age, ticks, plant.def.plant.LifespanTicks, plant.def.plant.LimitedLifespan);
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
        .Where(thing => Census.InStores(thing) && Census.FoodKind(thing) == kind)
        .OrderBy(static thing => thing.TryGetComp<CompRottable>() is { } rot ? rot.TicksUntilRotAtCurrentTemp : int.MaxValue)
        .ThenByDescending(static thing => thing.def.ingestible.preferability)
        .ToList();

    /// <summary>
    /// The food in a place's storage that one kind of animal eats (fault-read B2), in the order it is eaten: feed first (hay, kibble), then raw
    /// food the people left; within each, what rots soonest first.
    /// </summary>
    static List<Thing> Feed(Map map, RaceProperties race) => map.listerThings.AllThings
        .Where(thing => Census.InStores(thing) && Census.AnimalMayEat(thing, race))
        .OrderBy(static thing => Census.FoodKind(thing) == Census.Kind.Animals ? 0 : 1)
        .ThenBy(static thing => thing.TryGetComp<CompRottable>() is { } rot ? rot.TicksUntilRotAtCurrentTemp : int.MaxValue)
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
    /// Malnutrition stops well short of what kills (<see cref="SettleUpRule.MalnutritionCap"/>, fault-read B1): before the stage where they cannot
    /// walk to food, and a day at their own rate short of death. Foraging comes first (<see cref="Forage"/>); only what the land could not give
    /// is hunger.
    /// </summary>
    static double MalnutritionCap(Eater eater)
    {
        HediffDef malnutrition = HediffDefOf.Malnutrition;
        double lastStage = malnutrition.stages is { Count: > 1 } stages ? stages[stages.Count - 1].minSeverity : 0.0;
        return SettleUpRule.MalnutritionCap(malnutrition.lethalSeverity, lastStage, eater.MalnutritionPerHour);
    }

    static void Fed(Pawn pawn, Eater eater, double hoursFed, double hoursShort, SettleReport report, Dictionary<Pawn, double> fedHours)
    {
        Ate ate = SettleUpRule.Settle(eater, hoursFed, hoursShort, MalnutritionCap(eater));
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
        double wantPerHour = SettleUpRule.NutritionPerHour(eaters);
        StockDraw draw = SettleUpRule.DrawDown(pool, wantPerHour, report.hours);
        report.eaten = TakeFrom(stores, draw.Drawn);
        double met = draw.HoursMet, shortHours = draw.HoursShort;
        if (shortHours > 0.0)
        {
            double fed = Forage(map, people, wantPerHour, shortHours, report);
            met += fed;
            shortHours -= fed;
        }
        for (int i = 0; i < people.Count; i++) Fed(people[i], eaters[i], met, shortHours, report, fedHours);
    }

    // ---- Foraging (the owner's answer to card settle-hunger-kills, "Count foraging too") ----

    /// <summary>
    /// Once the stores are gone, people live off the land: wild plants outside growing zones that people may eat, gathered at their plant work
    /// speed [C: <c>StatDefOf.PlantWorkSpeed</c>, each plant's harvest work and its yield, by the gatherer's harvest yield], and wild animals,
    /// one a day for each person with a ranged weapon who may do violence [A]. The land gives up what was taken: plants gathered as the game
    /// gathers them, animals gone. The hours of full feeding it gave; the rest stay short.
    /// </summary>
    static double Forage(Map map, List<Pawn> people, double wantPerHour, double hoursShort, SettleReport report)
    {
        var foragers = people.Where(static pawn => !pawn.Downed && !pawn.WorkTagIsDisabled(WorkTags.PlantWork)).ToList();
        var hunters = people.Where(static pawn => !pawn.Downed && !pawn.WorkTagIsDisabled(WorkTags.Violent)
            && pawn.equipment?.Primary?.def.IsRangedWeapon == true).ToList();
        if (foragers.Count == 0 && hunters.Count == 0) return 0.0;

        double gathererYield = foragers.Count == 0 ? 0.0 : foragers.Average(static pawn => (double)pawn.GetStatValue(StatDefOf.PlantHarvestYield));
        var plants = new List<(Plant plant, double nutrition)>();
        double plantPool = 0.0, plantWork = 0.0;
        if (foragers.Count > 0)
            foreach (Thing thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Plant))
            {
                if (thing is not Plant plant || !plant.Spawned || plant.def.plant.IsTree || plant.Blighted || !plant.HarvestableNow) continue;
                if (plant.def.plant.harvestedThingDef is not { ingestible: { HumanEdible: true } food } yielded || food.preferability <= FoodPreferability.DesperateOnly) continue;
                if (map.zoneManager.ZoneAt(plant.Position) is Zone_Growing) continue;
                double each = SettleUpRule.PlantYield(plant.def.plant.harvestYield, plant.def.plant.harvestMinGrowth, plant.Growth,
                    plant.HitPoints / (double)System.Math.Max(1, plant.MaxHitPoints), gathererYield) * yielded.GetStatValueAbstract(StatDefOf.Nutrition);
                if (each <= 0.0) continue;
                plants.Add((plant, each));
                plantPool += each;
                plantWork += System.Math.Max(1f, plant.def.plant.harvestWork);
            }
        var animals = new List<(Pawn animal, double nutrition)>();
        double animalPool = 0.0;
        if (hunters.Count > 0)
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned)
            {
                if (pawn.Faction != null || pawn.Dead || !pawn.RaceProps.Animal || pawn.InAggroMentalState || pawn.RaceProps.meatDef == null) continue;
                double meat = pawn.GetStatValue(StatDefOf.MeatAmount) * pawn.RaceProps.meatDef.GetStatValueAbstract(StatDefOf.Nutrition);
                if (meat <= 0.0) continue;
                animals.Add((pawn, meat));
                animalPool += meat;
            }
        double perWork = plantWork <= 0.0 ? 0.0 : plantPool / plantWork;
        double gatherPerHour = foragers.Sum(pawn => SettleUpRule.ForageNutritionPerHour(pawn.GetStatValue(StatDefOf.PlantWorkSpeed), perWork));
        double huntPerHour = animals.Count == 0 ? 0.0 : SettleUpRule.HuntNutritionPerHour(hunters.Count, animalPool / animals.Count);
        if (plantPool <= 0.0) gatherPerHour = 0.0;
        (StockDraw draw, double fed) = SettleUpRule.Forage(plantPool + animalPool, gatherPerHour + huntPerHour, wantPerHour, hoursShort);
        if (draw.Drawn <= 0.0) return 0.0;

        // What was taken, shared between the plants and the hunt by what each could give an hour [A].
        double fromPlants = draw.Drawn * (gatherPerHour + huntPerHour <= 0.0 ? 0.0 : gatherPerHour / (gatherPerHour + huntPerHour));
        double fromHunt = draw.Drawn - fromPlants;
        Pawn gatherer = foragers.Count > 0 ? foragers[0] : hunters[0];
        double taken = 0.0;
        foreach ((Plant plant, double nutrition) in plants)
        {
            if (taken + nutrition / 2.0 > fromPlants) break;
            taken += nutrition;
            report.plantsGathered++;
            plant.PlantCollected(gatherer, PlantDestructionMode.Smash);
        }
        report.foraged = (float)taken;
        taken = 0.0;
        foreach ((Pawn animal, double nutrition) in animals.OrderBy(static entry => entry.nutrition))
        {
            if (taken + nutrition / 2.0 > fromHunt) break;
            taken += nutrition;
            report.animalsHunted++;
            animal.Destroy(DestroyMode.Vanish);
        }
        report.hunted = (float)taken;
        return fed;
    }

    /// <summary>
    /// The player's animals eat by their kind (fault-read B2): grazers from the place's open pasture first (<see cref="Graze"/>), the same share
    /// of each grazer's want, then each kind from the food in storage its diet takes, feed first, then raw food the people left [A]. A grazed
    /// plant gives up the same share of its growth as the pasture gave of its food.
    /// </summary>
    static void AnimalsEat(Map map, List<Pawn> animals, SettleReport report, Dictionary<Pawn, double> fedHours)
    {
        if (animals.Count == 0) return;
        var eaters = animals.Select(EaterOf).ToList();
        double grazersPerHour = 0.0;
        for (int i = 0; i < animals.Count; i++)
            if (animals[i].RaceProps.Eats(FoodTypeFlags.Plant)) grazersPerHour += eaters[i].NutritionPerDay / 24.0;

        double grazedAll = grazersPerHour > 0.0 ? Graze(map, grazersPerHour, report.hours) : 0.0;
        report.grazed = (float)grazedAll;
        double grazedShare = grazersPerHour <= 0.0 ? 0.0 : Math.Min(1.0, grazedAll / (grazersPerHour * report.hours));

        // What grazing did not cover comes from storage, kind by kind, at the same rate across the spell; each kind was fed as long as its
        // food lasted, the grazing being the first of it.
        foreach (IGrouping<ThingDef, int> kind in Enumerable.Range(0, animals.Count).GroupBy(i => animals[i].def))
        {
            RaceProperties race = animals[kind.First()].RaceProps;
            double perHour = kind.Sum(i => eaters[i].NutritionPerDay / 24.0);
            double fromFeed = perHour * report.hours * (race.Eats(FoodTypeFlags.Plant) ? 1.0 - grazedShare : 1.0);
            double met = report.hours;
            if (fromFeed > 1e-9)
            {
                List<Thing> stores = Feed(map, race);
                double feedPool = stores.Sum(static thing => (double)Census.Nutrition(thing));
                StockDraw feed = SettleUpRule.DrawDown(feedPool, fromFeed / report.hours, report.hours);
                report.feedEaten += TakeFrom(stores, feed.Drawn);
                met = feed.HoursMet;
            }
            foreach (int i in kind) Fed(animals[i], eaters[i], met, report.hours - met, report, fedHours);
        }
    }

    /// <summary>
    /// Grazers eat the place's open pasture (fault-read B4): plants of the grazers' own food type, so no tree, under open sky, outside growing
    /// zones and planters [C: <c>FoodTypeFlags.Plant</c>, which trees are not]. Each gives up the share eaten, never below a twentieth grown, and
    /// is redrawn when its look changes. The nutrition grazed.
    /// </summary>
    static double Graze(Map map, double grazersPerHour, double hours)
    {
        List<Plant> pasture = map.listerThings.ThingsInGroup(ThingRequestGroup.Plant).OfType<Plant>()
            .Where(plant => plant.Spawned && plant.def.ingestible is { } food && (food.foodType & FoodTypeFlags.Plant) != 0 && plant.IngestibleNow
                && !map.roofGrid.Roofed(plant.Position) && map.zoneManager.ZoneAt(plant.Position) is not Zone_Growing
                && plant.Position.GetEdifice(map) is not Building_PlantGrower)
            .ToList();
        double pool = pasture.Sum(static plant => (double)plant.GetStatValue(StatDefOf.Nutrition));
        double grazed = SettleUpRule.DrawDown(pool, grazersPerHour, hours).Drawn;
        if (pool <= 0.0 || grazed <= 0.0) return grazed;
        float keep = (float)(1.0 - grazed / pool);
        foreach (Plant plant in pasture)
        {
            float before = plant.Growth;
            plant.Growth = Mathf.Max(0.05f, before * keep);
            if ((int)(before * 10f) != (int)(plant.Growth * 10f)) map.mapDrawer.MapMeshDirty(plant.Position, MapMeshFlagDefOf.Things);
        }
        return grazed;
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
    /// Food spoils by the hours away: under open sky or in a room open to the weather, by the tile's hours; indoors, at the air its climate
    /// machines held while their nets had power, drifting to each hour's weather while they had none (card settle-indoor-air: fuel and charge
    /// now settle, <see cref="PlacePower"/>), and a room so drifted wakes at the air it drifted to. A room no climate machine holds keeps its
    /// air, as before [A]. The number aged.
    /// </summary>
    static int SpoilPlace(Map map, List<SpellHour> hours, PowerReport? power, SettleReport report)
    {
        int outdoors = (int)Math.Round(SettleUpRule.RotHours(hours) * ElapsedRule.TicksPerHour);
        double total = hours.Sum(static hour => hour.Weight);
        var byRoom = new Dictionary<Room, int>();
        if (power != null)
            foreach ((Room room, List<bool> powered) in power.rooms)
            {
                float held = room.Temperature;
                (double rot, double end) = PlantSumsRule.RoomSpell(held, powered, hours, RoomSpoilRule.DefaultDriftHours);
                byRoom[room] = (int)Math.Round(rot * ElapsedRule.TicksPerHour);
                if (Math.Abs(end - held) < 0.5) continue;
                room.Temperature = (float)end;
                report.roomsDrifted++;
            }
        int spoiled = 0;
        // What lies on the map and what it holds: people's and animals' packs, containers' goods (fault-read A11).
        foreach (Thing thing in WithContents(map.listerThings.AllThings.Where(static thing => thing.Spawned).ToList()))
        {
            if (Rotting(thing) is not { } rot) continue;
            Room? room = thing.PositionHeld.GetRoom(map);
            float air = room?.Temperature ?? map.mapTemperature.OutdoorTemp;
            float own = thing.AmbientTemperature;
            // A thing kept at air of its own (another mod's fridge or warmer) keeps that air through the spell (fault-read B3) [A].
            int ticks = Math.Abs(own - air) > OwnAirDifference
                ? (int)Math.Round(total * RoomSpoilRule.RotRate(own) * ElapsedRule.TicksPerHour)
                : room == null || room.UsesOutdoorTemperature
                ? outdoors
                : byRoom.TryGetValue(room, out int heldTicks) ? heldTicks
                : (int)Math.Round(total * RoomSpoilRule.RotRate(room.Temperature) * ElapsedRule.TicksPerHour);
            if (ticks <= 0) continue;
            rot.RotProgress += ticks;
            spoiled++;
        }
        return spoiled;
    }

    /// <summary>How far, in °C, a thing's own air must differ from its room's before it counts as kept at its own [A].</summary>
    const float OwnAirDifference = 1f;

    /// <summary>A short line for the log.</summary>
    public static string Describe(SettleReport report) =>
        $"{report.hours:0.#} h: {report.people} people ate {report.eaten:0.##}, {report.animals} animals grazed {report.grazed:0.##} and ate {report.feedEaten:0.##} "
        + $"of feed, {report.hungry.Count} went hungry; {report.healed} healed, {report.aged} aged, {report.gatherables} filled; {report.plantsGrown} plants grew, "
        + $"{report.frostbitten} met frost; {report.spoiled} things spoiled; foraged {report.foraged:0.##} from {report.plantsGathered} plants and hunted "
        + $"{report.hunted:0.##} from {report.animalsHunted} animals; {report.nets} nets ran ({report.netsFailed} failed), {report.fuelBurnt:0.#} fuel burnt, "
        + $"{report.roomsDrifted} rooms drifted" + (report.minds is { } minds ? "; " + MindLines.Describe(minds) : "");
}

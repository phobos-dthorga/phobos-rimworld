using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>
/// The census, read from the game (Framework 0.728.0; RL4 in docs/development/rooms-that-close.md, SB2 in docs/development/strategic-submarine.md,
/// PS7 in docs/development/places-that-sleep.md): what things do, counted by effect, never by name, for a room closing and for a place going to
/// rest alike. The sums are <see cref="RoomCensusRule"/>'s; this reads each thing's part, and saves a census under a host's own keys.
/// <para>Cost: one pass over the things counted, once, when a room closes or a place rests.</para>
/// </summary>
public static class Census
{
    /// <summary>What these things add up to, by what each does: a room's lifted things, all of them its stores.</summary>
    public static RoomCensus Of(IEnumerable<Thing> things) => RoomCensusRule.Sum(things.Select(static thing => Part(thing, inStores: true)));

    /// <summary>
    /// What a place holds now: its buildings, the food in its storage, and the player's people and animals there (their prisoners and slaves
    /// among the people). Food lying outside storage is not counted: nobody fetches it while the place rests [A].
    /// </summary>
    public static RoomCensus OfPlace(Map map)
    {
        var parts = new List<CensusPart>();
        foreach (Thing thing in map.listerThings.AllThings)
        {
            if (thing is Pawn pawn)
            {
                if (Lives(pawn)) parts.Add(Part(pawn, inStores: false));
                continue;
            }
            if (thing.def.category is ThingCategory.Item or ThingCategory.Building) parts.Add(Part(thing, inStores: InStores(thing)));
        }
        return RoomCensusRule.Sum(parts);
    }

    /// <summary>
    /// Whether a thing of a place is in its stores, for the census and the sums alike (fault-read B8): spawned, in storage and not forbidden,
    /// as nobody would fetch a forbidden thing while the place rests [A].
    /// </summary>
    public static bool InStores(Thing thing) => thing.Spawned && thing.IsInAnyStorage() && !thing.IsForbidden(Faction.OfPlayer);

    /// <summary>Each map's census as last counted for a button's text, by the map's unique id: a cache of the running game, never saved.</summary>
    static readonly Persistence.TickCache<int, RoomCensus> recent = new(ElapsedRule.TicksPerHour, maxCount: 32);

    /// <summary>A place's census counted at most once a game hour: for text shown each frame, such as the rest order's days of food.</summary>
    public static RoomCensus Recent(Map map) => recent.Get(map.uniqueID, _ => OfPlace(map));

    /// <summary>Whether a pawn lives on by the sums of a place: the player's own, their prisoners, alive, with a food need.</summary>
    public static bool Lives(Pawn pawn) =>
        !pawn.Dead && pawn.needs?.food != null && (pawn.Faction == Faction.OfPlayer || pawn.IsPrisonerOfColony || pawn.IsSlaveOfColony);

    /// <summary>What one thing does, by effect: never by its name, so another mod's bed is a bed. <paramref name="inStores"/>: its food counts.</summary>
    public static CensusPart Part(Thing thing, bool inStores)
    {
        float mass = thing.GetStatValue(StatDefOf.Mass) * Math.Max(1, thing.stackCount);
        if (thing is Pawn pawn)
        {
            bool person = pawn.RaceProps.Humanlike;
            return new CensusPart(MassKg: mass, Person: person, Animal: !person && pawn.RaceProps.Animal, FoodPerDay: (float)NutritionPerDay(pawn));
        }
        float made = 0f, used = 0f;
        if (thing.TryGetComp<CompPower>() is { } power && power.Props is CompProperties_Power props)
            (made, used) = RoomCensusRule.Watts(props.PowerConsumption);
        bool bench = thing is IBillGiver && thing.def.IsWorkTable;
        bool cooking = bench && thing.def.AllRecipes.Any(static recipe => recipe.products.Any(static product => product.thingDef?.ingestible?.IsMeal ?? false));
        float food = 0f, feed = 0f;
        if (inStores)
            switch (FoodKind(thing))
            {
                case Kind.People: food = Nutrition(thing); break;
                case Kind.Animals: feed = Nutrition(thing); break;
            }
        return new CensusPart(
            Berths: thing is Building_Bed bed && bed.def.building.bed_humanlike ? bed.SleepingSlotsCount : 0,
            Bench: bench, Cooking: cooking,
            StoreCells: thing is Building_Storage ? thing.def.size.Area : 0,
            WattsMade: made, WattsUsed: used, MassKg: mass, Nutrition: food, Feed: feed);
    }

    /// <summary>Whom a piece of food is for.</summary>
    public enum Kind { None, People, Animals }

    /// <summary>
    /// Whom a thing feeds, by what the game says of it: fresh, nutritious, not a drug and not a body. People eat what they may eat outside
    /// desperation; kibble is animals' feed first, though people could eat it (fault-read B2), and so are hay and the rest [A, from the game's
    /// food types and preferability]. Raw food counts as the people's; the animals that eat it take what the people leave (<see cref="AnimalMayEat"/>).
    /// </summary>
    public static Kind FoodKind(Thing thing)
    {
        ThingDef def = thing.def;
        if (thing is Corpse or Pawn || !def.IsNutritionGivingIngestible || def.IsDrug) return Kind.None;
        if (thing.TryGetComp<CompRottable>() is { Stage: not RotStage.Fresh }) return Kind.None;
        IngestibleProperties food = def.ingestible;
        if ((food.foodType & FoodTypeFlags.Kibble) != 0) return Kind.Animals;
        return food.HumanEdible && food.preferability > FoodPreferability.DesperateOnly ? Kind.People : Kind.Animals;
    }

    /// <summary>
    /// Whether an animal of this race eats this food from a place's stores while it rests (fault-read B2): its diet takes the food's type [C:
    /// <c>RaceProperties.CanEverEat</c>], and the food is feed or raw, never a meal cooked for people [A: a pen animal's ordinary allowance].
    /// </summary>
    public static bool AnimalMayEat(Thing thing, RaceProperties race)
    {
        Kind kind = FoodKind(thing);
        if (kind == Kind.None || !race.CanEverEat(thing.def)) return false;
        return kind == Kind.Animals || thing.def.ingestible.preferability <= FoodPreferability.RawTasty;
    }

    /// <summary>A stack's nutrition: each unit's, by the stack.</summary>
    public static float Nutrition(Thing thing) => thing.GetStatValue(StatDefOf.Nutrition) * thing.stackCount;

    /// <summary>What a pawn eats in a day while fed [C: <c>Need_Food.FoodFallPerTickAssumingCategory</c>], or nought with no food need.</summary>
    public static double NutritionPerDay(Pawn pawn) =>
        pawn.needs?.food is { } need ? need.FoodFallPerTickAssumingCategory(HungerCategory.Fed) * SettleUpRule.TicksPerDay : 0.0;

    /// <summary>
    /// Saves or loads a census under a host's own key prefix: the one place that names a census's saved keys. The ledger's keys
    /// (<c>PhobosRoom_</c>) are those it has saved since Framework 0.706.0; the food figures are new with 0.728.0 and read as none from an older save.
    /// </summary>
    public static void Look(ref RoomCensus census, string prefix)
    {
        int berths = census.Berths, benches = census.Benches, cooking = census.CookingBenches, stores = census.StoreCells, people = census.People;
        int none = census.NoFigure, animals = census.Animals;
        float made = census.WattsMade, used = census.WattsUsed, noise = census.Noise, mass = census.MassKg, nutrition = census.Nutrition;
        float feed = census.Feed, peopleEat = census.PeopleFoodPerDay, animalsEat = census.AnimalFoodPerDay;
        Scribe_Values.Look(ref berths, prefix + "Berths");
        Scribe_Values.Look(ref benches, prefix + "Benches");
        Scribe_Values.Look(ref cooking, prefix + "CookingBenches");
        Scribe_Values.Look(ref stores, prefix + "StoreCells");
        Scribe_Values.Look(ref people, prefix + "People");
        Scribe_Values.Look(ref none, prefix + "NoFigure");
        Scribe_Values.Look(ref made, prefix + "WattsMade");
        Scribe_Values.Look(ref used, prefix + "WattsUsed");
        Scribe_Values.Look(ref noise, prefix + "Noise");
        Scribe_Values.Look(ref mass, prefix + "Mass");
        Scribe_Values.Look(ref nutrition, prefix + "Nutrition");
        Scribe_Values.Look(ref feed, prefix + "Feed");
        Scribe_Values.Look(ref animals, prefix + "Animals");
        Scribe_Values.Look(ref peopleEat, prefix + "PeopleFoodPerDay");
        Scribe_Values.Look(ref animalsEat, prefix + "AnimalFoodPerDay");
        if (Scribe.mode == LoadSaveMode.LoadingVars)
            census = new RoomCensus(berths, benches, cooking, stores, made, used, noise, mass, people, none, nutrition, feed, animals, peopleEat, animalsEat);
    }
}

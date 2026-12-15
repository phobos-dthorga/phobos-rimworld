using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What one thing in a room or a place does, by effect, never by name (RL4 in docs/development/rooms-that-close.md, SB2 in
/// docs/development/strategic-submarine.md): filled by the game's side from the thing's Def and comps, so another mod's bed is a bed.
/// </summary>
/// <param name="Nutrition">Food people eat, in the stores: what settling up draws on (SB2's meals; PS7). Framework 0.728.0.</param>
/// <param name="Feed">Food only animals eat, in the stores: hay, kibble (PS8). Framework 0.728.0.</param>
/// <param name="Animal">One of the player's animals. Framework 0.728.0.</param>
/// <param name="FoodPerDay">For a person or an animal, what they eat in a day while fed. Framework 0.728.0.</param>
public readonly record struct CensusPart(
    int Berths = 0,
    bool Bench = false,
    bool Cooking = false,
    int StoreCells = 0,
    float WattsMade = 0f,
    float WattsUsed = 0f,
    float Noise = 0f,
    float MassKg = 0f,
    bool Person = false,
    float Nutrition = 0f,
    float Feed = 0f,
    bool Animal = false,
    float FoodPerDay = 0f);

/// <summary>A room's or a place's census: the sums of its parts, as kept in its ledger or its record while away.</summary>
public readonly record struct RoomCensus(
    int Berths,
    int Benches,
    int CookingBenches,
    int StoreCells,
    float WattsMade,
    float WattsUsed,
    float Noise,
    float MassKg,
    int People,
    int NoFigure,
    float Nutrition = 0f,
    float Feed = 0f,
    int Animals = 0,
    float PeopleFoodPerDay = 0f,
    float AnimalFoodPerDay = 0f)
{
    /// <summary>Watts made less watts used: below nothing, the room needs power from elsewhere.</summary>
    public float WattsSpare => WattsMade - WattsUsed;

    /// <summary>Days the stores feed the people counted, or null when nobody eats.</summary>
    public double? DaysOfFood => SettleUpRule.DaysOfFood(Nutrition, PeopleFoodPerDay);

    /// <summary>Days the feed feeds the animals counted, or null when no animal eats. Grazing is not in it: it is counted at settling up.</summary>
    public double? DaysOfFeed => SettleUpRule.DaysOfFood(Feed, AnimalFoodPerDay);
}

/// <summary>The census's sums (RL4, SB2). Game-free; its figures are what the parts say, with nothing authored.</summary>
public static class RoomCensusRule
{
    /// <summary>Whether a part does anything the census counts. A part with no figure is counted apart, so the room's window can name what is frozen.</summary>
    public static bool HasFigure(CensusPart part) =>
        part.Berths > 0 || part.Bench || part.Cooking || part.StoreCells > 0 || part.WattsMade > 0f || part.WattsUsed > 0f || part.Noise > 0f
        || part.Person || part.Animal || part.Nutrition > 0f || part.Feed > 0f;

    /// <summary>The sums of a room's parts. Weight counts every part, figure or none.</summary>
    public static RoomCensus Sum(IEnumerable<CensusPart> parts)
    {
        int berths = 0, benches = 0, cooking = 0, stores = 0, people = 0, animals = 0, none = 0;
        float made = 0f, used = 0f, noise = 0f, mass = 0f, nutrition = 0f, feed = 0f, peopleEat = 0f, animalsEat = 0f;
        foreach (CensusPart part in parts)
        {
            mass += part.MassKg > 0f ? part.MassKg : 0f;
            if (!HasFigure(part))
            {
                none++;
                continue;
            }
            berths += part.Berths > 0 ? part.Berths : 0;
            if (part.Bench) benches++;
            if (part.Cooking) cooking++;
            stores += part.StoreCells > 0 ? part.StoreCells : 0;
            made += part.WattsMade > 0f ? part.WattsMade : 0f;
            used += part.WattsUsed > 0f ? part.WattsUsed : 0f;
            noise += part.Noise > 0f ? part.Noise : 0f;
            nutrition += part.Nutrition > 0f ? part.Nutrition : 0f;
            feed += part.Feed > 0f ? part.Feed : 0f;
            float eats = part.FoodPerDay > 0f ? part.FoodPerDay : 0f;
            if (part.Person)
            {
                people++;
                peopleEat += eats;
            }
            else if (part.Animal)
            {
                animals++;
                animalsEat += eats;
            }
        }
        return new RoomCensus(berths, benches, cooking, stores, made, used, noise, mass, people, none, nutrition, feed, animals, peopleEat, animalsEat);
    }

    /// <summary>
    /// A power comp's figure as the census reads it: the game writes a consumer's draw as a positive number and a generator's output as a
    /// negative one, so a negative figure is watts made.
    /// </summary>
    public static (float made, float used) Watts(float basePowerConsumption) =>
        basePowerConsumption < 0f ? (-basePowerConsumption, 0f) : (0f, basePowerConsumption);
}

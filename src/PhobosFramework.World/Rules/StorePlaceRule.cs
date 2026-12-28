using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a store held, as raiders who saw it remember it (Framework 0.716.0; FA18's aim). Kept in a fact's detail as a number: never renumber one.</summary>
[Flags]
public enum StoreHeld
{
    None = 0,
    /// <summary>Food people eat.</summary>
    Food = 1,
    /// <summary>Fuel: wood or chemfuel.</summary>
    Fuel = 2,
    /// <summary>One of the richest stores of the home.</summary>
    Riches = 4,
    /// <summary>The richest store of all.</summary>
    Richest = 8,
}

/// <summary>One store raiders saw: what it held and the map cell (by index) at its middle.</summary>
public readonly record struct StorePlace(StoreHeld Held, int Cell);

/// <summary>One store as counted when raiders saw it: what it held, the value of its food and fuel, and of all of it.</summary>
public readonly record struct StoreCount(int Cell, bool Food, bool Fuel, float FoodFuelValue, float Value);

/// <summary>
/// The stores raiders carry word of, and the one a planned raid heads for first (Framework 0.716.0; FA18's aim and FA16's prize in
/// docs/development/faction-attacks.md, the owner's card fa-plan-aim: "Go for the stores, then assault"). Game-free, with tests, and no dice.
/// <para>A fact of the way "carried home by its raiders" keeps in its detail the stored and built riches first (Framework 0.709.0), then two numbers
/// for each store: what it held, and its cell. An older fact holds only the riches, so it names no store.</para>
/// </summary>
public static class StorePlaceRule
{
    /// <summary>How many stores of each sort are remembered [A]: the largest of food and fuel, and the richest.</summary>
    public const int EachSort = 2;

    /// <summary>The riches figures that come before the stores in a fact's detail.</summary>
    public const int RichesFigures = 2;

    /// <summary>The stores to remember from those counted: the <see cref="EachSort"/> holding most food and fuel by value, then the
    /// <see cref="EachSort"/> richest not already among them (or marked richest too), in that order. Empty stores are never remembered.</summary>
    public static List<StorePlace> Remember(IReadOnlyList<StoreCount> counted)
    {
        var places = new List<StorePlace>();
        var byFood = new List<StoreCount>();
        foreach (StoreCount each in counted)
            if ((each.Food || each.Fuel) && each.FoodFuelValue > 0f) byFood.Add(each);
        byFood.Sort(static (a, b) => b.FoodFuelValue.CompareTo(a.FoodFuelValue) is var by and not 0 ? by : a.Cell.CompareTo(b.Cell));
        var byValue = new List<StoreCount>();
        foreach (StoreCount each in counted)
            if (each.Value > 0f) byValue.Add(each);
        byValue.Sort(static (a, b) => b.Value.CompareTo(a.Value) is var by and not 0 ? by : a.Cell.CompareTo(b.Cell));
        var richest = new HashSet<int>();
        for (int i = 0; i < byValue.Count && i < EachSort; i++) richest.Add(byValue[i].Cell);
        for (int i = 0; i < byFood.Count && i < EachSort; i++)
            places.Add(new StorePlace(Held(byFood[i], richest.Contains(byFood[i].Cell), Top(byValue, byFood[i])), byFood[i].Cell));
        for (int i = 0; i < byValue.Count && i < EachSort; i++)
            if (!places.Exists(place => place.Cell == byValue[i].Cell)) places.Add(new StorePlace(Held(byValue[i], true, i == 0), byValue[i].Cell));
        return places;
    }

    static bool Top(List<StoreCount> byValue, StoreCount count) => byValue.Count > 0 && byValue[0].Cell == count.Cell;

    static StoreHeld Held(StoreCount count, bool richest, bool top) =>
        (count.Food ? StoreHeld.Food : StoreHeld.None) | (count.Fuel ? StoreHeld.Fuel : StoreHeld.None) | (richest ? StoreHeld.Riches : StoreHeld.None)
        | (top ? StoreHeld.Richest : StoreHeld.None);

    /// <summary>A fact's detail: the riches figures, then each store's two numbers.</summary>
    public static List<int> Detail(int stored, int built, IReadOnlyList<StorePlace> places)
    {
        var detail = new List<int> { stored, built };
        foreach (StorePlace place in places)
        {
            detail.Add((int)place.Held);
            detail.Add(place.Cell);
        }
        return detail;
    }

    /// <summary>The stores a fact's detail names; none for an older fact.</summary>
    public static List<StorePlace> Places(IReadOnlyList<int> detail)
    {
        var places = new List<StorePlace>();
        for (int i = RichesFigures; i + 1 < detail.Count; i += 2) places.Add(new StorePlace((StoreHeld)detail[i], detail[i + 1]));
        return places;
    }

    /// <summary>The riches a fact tells of, in silver: its first figures only.</summary>
    public static float Riches(IReadOnlyList<int> detail)
    {
        float sum = 0f;
        for (int i = 0; i < detail.Count && i < RichesFigures; i++) sum += detail[i];
        return sum;
    }

    /// <summary>The store a raid heads for first: from hunger, the first remembered for food or fuel; for a prize, the first remembered among the
    /// richest, the richest of all first. Null when none fits, and the raid goes as before.</summary>
    public static StorePlace? Aim(IReadOnlyList<StorePlace> places, bool hunger)
    {
        foreach (StoreHeld wanted in hunger ? new[] { StoreHeld.Food | StoreHeld.Fuel } : new[] { StoreHeld.Richest, StoreHeld.Riches })
            foreach (StorePlace place in places)
                if ((place.Held & wanted) != 0) return place;
        return null;
    }
}

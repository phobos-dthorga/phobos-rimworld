using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a holed store lets out (Framework 0.742.0; docs/development/tank-farm.md, TF4).</summary>
public enum BreachKind
{
    /// <summary>A liquid that runs out on the ground, as a fuel tank's does, and may burst into flame when the store is destroyed.</summary>
    Spills,
    /// <summary>A liquid that boils away into the air, as a cold sphere's oxygen does, and makes fires near it burn fiercer. It never burns by itself.</summary>
    Vents,
}

/// <summary>
/// What a store does once it is holed (Framework 0.742.0, TF4), on a <see cref="VesselSpec"/>. Every figure is authored, a gameplay figure for the owner to
/// revise; how they are used is in <see cref="StoreBreachRule"/>.
/// </summary>
public class BreachSpec
{
    public BreachKind kind;
    /// <summary>The share of its hit points below which it leaks: a blow above it dents the steel, below it opens a seam.</summary>
    public double below = 0.5;
    /// <summary>The share of a full store lost in an hour with no hit points left. Less holed, or less full, it loses less.</summary>
    public double fullPerHour;
    /// <summary>
    /// A part of the plant whose wear lets it leak though nothing has hit the building (Framework 0.1055.0; docs/development/machines-and-chemistry/cell-hall.md, HM158): the seals of a chlorine
    /// header. It leaks once that part's health is below <see cref="sealsBelow"/>, and loses <see cref="sealsPerHour"/> of a full store in an hour with the part gone. None, and only blows hole it.
    /// </summary>
    public string seals = "";
    public double sealsBelow = 0.4, sealsPerHour = 0.05;
    /// <summary>For a store that spills: the filth its spill leaves, by defName, and how many kilograms make one puddle.</summary>
    public string spill = "";
    public double kilogramsPerPuddle = 10;
    /// <summary>
    /// For a store that spills: what it holds is dry and runs out as grain does (Framework 0.744.0, TF5: the bulk silo), as fast however full it is, since a
    /// heap's weight bears on the walls and not on the hole (Beverloo's law [C]). Otherwise a liquid's leak slows as the store empties.
    /// </summary>
    public bool dry;
    /// <summary>For a store that spills: whether it bursts into flame when destroyed with something in it, and how far, for this much held.</summary>
    public bool bursts;
    public double burstKilograms = 1000, burstRadius = 4, burstMost = 9;
    /// <summary>For a store that vents: how far fires grow fiercer at this rate (kilograms an hour, or all it held when it is destroyed), at most how far, and how fast.</summary>
    public double fireKilograms = 1000, fireRadius = 4, fireMost = 8;
    /// <summary>How much bigger a fire near it grows in an hour, for each tonne an hour it vents (the game's fires run from 0.1 to 1.75).</summary>
    public double fireGrowthPerTonne = 0.5;
    /// <summary>For a store that vents: the substances that feed fires, where it may hold others that do not (Framework 0.858.0): oxygen does, ammonia does not. None, all do.</summary>
    public List<string> feeds = new();
}

/// <summary>
/// A holed store leaks (Framework 0.742.0; docs/development/tank-farm.md, TF4; the owner's card of 17 Dec 2026: tanks always leak and burn). Every figure comes
/// from what the store holds and how badly it is holed, never from dice. Game-free.
/// </summary>
public static class StoreBreachRule
{
    /// <summary>How holed it is, 0 (sound, at or above <paramref name="below"/> of its hit points) to 1 (none left).</summary>
    public static double Holed(double hitPointShare, double below)
    {
        if (below <= 0 || hitPointShare >= below) return 0;
        return Math.Clamp((below - hitPointShare) / below, 0, 1);
    }

    /// <summary>
    /// Kilograms an hour out of a store holding <paramref name="heldKilograms"/>, <paramref name="full"/> of its room. A hole lets out what stands above it as
    /// fast as the square root of its height (Torricelli's law [C]), so a full store holed alike loses most and a nearly empty one hardly any: the rate is
    /// <paramref name="fullPerHour"/> of a full store, times how holed it is, times the square root of how full. A <paramref name="dry"/> store runs out as grain
    /// does, as fast whatever is above the hole (Beverloo's law [C]), so its rate is not slowed by how full it is, only stopped once it is empty. A
    /// simplification: a hole is taken to be low on the wall, and the store's shape is not counted.
    /// </summary>
    public static double KilogramsPerHour(double heldKilograms, double full, double holed, double fullPerHour, bool dry = false)
    {
        if (heldKilograms <= 0 || full <= 0 || holed <= 0 || fullPerHour <= 0) return 0;
        // The full store's weight is what it holds over how full it is.
        double whole = heldKilograms / Math.Min(1, full);
        return holed * fullPerHour * whole * (dry ? 1 : Math.Sqrt(Math.Min(1, full)));
    }

    /// <summary>The whole puddles a spill of <paramref name="kilograms"/> makes, with what is over carried to the next.</summary>
    public static int Puddles(double kilograms, double kilogramsPerPuddle, out double over)
    {
        if (kilogramsPerPuddle <= 0 || kilograms <= 0)
        {
            over = Math.Max(0, kilograms);
            return 0;
        }
        int puddles = (int)Math.Floor(kilograms / kilogramsPerPuddle + 1e-9);
        over = Math.Max(0, kilograms - puddles * kilogramsPerPuddle);
        return puddles;
    }

    /// <summary>How far a store bursts into flame, destroyed holding this much: as the cube root of what it held, as a tank's load does (<see cref="TankRule.ExplosionRadius"/>).</summary>
    public static double BurstRadius(double heldKilograms, BreachSpec spec) =>
        spec.bursts ? TankRule.ExplosionRadius((float)heldKilograms, (float)spec.burstKilograms, (float)spec.burstRadius, 1f, (float)spec.burstMost) : 0;

    /// <summary>How far round a store that vents fires grow fiercer, at this rate (kilograms an hour) or for all it let out at once.</summary>
    public static double FireRadius(double kilograms, BreachSpec spec) =>
        spec.kind == BreachKind.Vents ? TankRule.ExplosionRadius((float)kilograms, (float)spec.fireKilograms, (float)spec.fireRadius, 1f, (float)spec.fireMost) : 0;

    /// <summary>How much bigger each fire in that reach grows over these hours, venting at this rate.</summary>
    public static double FireGrowth(double kilogramsPerHour, double hours, BreachSpec spec) =>
        spec.kind != BreachKind.Vents || kilogramsPerHour <= 0 || hours <= 0 ? 0 : kilogramsPerHour / 1000 * spec.fireGrowthPerTonne * hours;

    /// <summary>The problems with a store's breach figures, or none.</summary>
    public static string? Problem(VesselSpec vessel)
    {
        if (vessel.breach is not { } spec) return null;
        if (!vessel.store) return "is no store, so it cannot be holed";
        if (spec.below <= 0 || spec.below > 1) return "leaks below a share of its hit points that is not one";
        if (spec.fullPerHour <= 0 || spec.fullPerHour > 1) return "loses a share an hour when holed that is not one";
        if (spec.seals != "" && (spec.sealsBelow is <= 0 or > 1 || spec.sealsPerHour is <= 0 or > 1)) return "leaks by its seals at figures that are not shares";
        if (spec.kind == BreachKind.Spills && (spec.spill == "" || spec.kilogramsPerPuddle <= 0)) return "spills, but names no filth or no kilograms a puddle";
        if (spec.kind == BreachKind.Vents && spec.bursts) return "vents, and so never bursts into flame";
        if (spec.dry && (spec.kind != BreachKind.Spills || spec.bursts)) return "is dry, and so only spills: it neither vents nor bursts into flame";
        if (spec.bursts && (spec.burstKilograms <= 0 || spec.burstRadius <= 0 || spec.burstMost < spec.burstRadius)) return "bursts with no figures to say how far";
        if (spec.kind == BreachKind.Vents && (spec.fireKilograms <= 0 || spec.fireRadius <= 0 || spec.fireMost < spec.fireRadius || spec.fireGrowthPerTonne <= 0)) return "vents with no figures to say how fires grow";
        return null;
    }
}

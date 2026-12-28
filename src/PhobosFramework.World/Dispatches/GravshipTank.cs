using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>
/// One fuel tank of a gravship: what goes in it and how much it holds (Framework 0.449.0). The game's own tanks are filled by hand with chemfuel. Vanilla Gravship Expanded turns the same tanks
/// into tanks of a pipe network, filled by hand with its own fuel; their figures are read by name, so without that mod nothing of it is asked for.
/// </summary>
/// <param name="Fuel">The thing that fills it.</param>
/// <param name="Held">What is in it, in its own units.</param>
/// <param name="Room">What still goes in, in its own units.</param>
/// <param name="PerTile">How many units a tile of flight takes, before the ship's own savings.</param>
/// <param name="PerItem">How many units one item gives.</param>
public readonly record struct GravshipTank(ThingDef Fuel, float Held, float Room, float PerTile, float PerItem)
{
    /// <summary>The game's own use, in chemfuel a tile (Building_GravEngine.FuelPerTile).</summary>
    const float GamePerTile = 10f;

    public static GravshipTank? Of(ThingWithComps thing)
    {
        if (thing.DefComp<CompGravshipFacility>() is not { Props.providesFuel: true }) return null;
        if (thing.DefComp<CompRefuelable>() is { } refuelable)
        {
            ThingDef? fuel = refuelable.Props.fuelFilter.AllowedThingDefs.FirstOrDefault();
            return fuel == null ? null : new GravshipTank(fuel, refuelable.Fuel, refuelable.Props.fuelCapacity - refuelable.Fuel, GamePerTile,
                Math.Max(0.01f, refuelable.Props.FuelMultiplierCurrentDifficulty));
        }
        return Piped.Of(thing);
    }

    /// <summary>Puts so many units into a tank that was found by <see cref="Of"/> and has the room.</summary>
    public static void Fill(ThingWithComps thing, float units)
    {
        // The game's refuelling counts items, so a fuel that gives more than one unit each would be counted twice.
        if (thing.DefComp<CompRefuelable>() is { } refuelable) refuelable.Refuel(units / Math.Max(0.01f, refuelable.Props.FuelMultiplierCurrentDifficulty));
        else Piped.Fill(thing, units);
    }

    /// <summary>A tank on a pipe network of Vanilla Expanded Framework's, read by name: the core refers to no other mod.</summary>
    static class Piped
    {
        static readonly Type? Storage = AccessTools.TypeByName("PipeSystem.CompResourceStorage");
        static readonly PropertyInfo? Stored = Storage == null ? null : AccessTools.Property(Storage, "AmountStored");

        public static GravshipTank? Of(ThingWithComps thing)
        {
            if (Storage == null || Stored == null || thing.AllComps.Find(c => Storage.IsInstanceOfType(c)) is not { } tank) return null;
            if (Read(tank.props, "refillOptions") is not { } refill || Read(refill, "thing") is not ThingDef fuel || Read(tank.props, "storageCapacity") is not { } capacity) return null;
            float held = Convert.ToSingle(Stored.GetValue(tank));
            float perItem = Read(refill, "ratio") is float ratio && ratio > 0f ? ratio : 1f;
            return new GravshipTank(fuel, held, Math.Max(0f, Convert.ToSingle(capacity) - held), PerTileOf(Read(tank.props, "pipeNet") as Def), perItem);
        }

        /// <summary>What the network's own Def says a tile takes (Vanilla Gravship Expanded's fuel extension), else the game's figure.</summary>
        static float PerTileOf(Def? net)
        {
            foreach (DefModExtension extension in net?.modExtensions ?? Enumerable.Empty<DefModExtension>())
                if (Read(extension, "resourceToRangeRatio") is float ratio && ratio > 0f) return ratio;
            return GamePerTile;
        }

        public static void Fill(ThingWithComps thing, float units)
        {
            if (Storage != null && thing.AllComps.Find(c => Storage.IsInstanceOfType(c)) is { } tank) AccessTools.Method(Storage, "AddResource")?.Invoke(tank, new object[] { units });
        }

        static object? Read(object? from, string field) => from == null ? null : AccessTools.Field(from.GetType(), field)?.GetValue(from);
    }
}

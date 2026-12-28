using Phobos.Framework.Machines;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

// What a hull's systems wear by (YD17 of docs/development/strategic-submarine-yard.md; Framework 0.935.0): her way through the water, how deep she
// lies, who breathes her air, whether her masts are up, and whether she is in the water at all. On a vehicle that is no hull each reads nothing.

/// <summary>
/// How hard her motors work, 0 to 1: 0 lying still, and the share of her best speed she is ordered to, raised to <c>exponent</c>, under way. Above 1
/// the exponent spares a hull that creeps.
/// </summary>
public class Input_HullWay : VehicleSystemInput
{
    public float exponent = 2f;
    protected override float Raw(SystemContext context) =>
        Submersibles.CompOf(context.Vehicle) is not { } sub ? context.Comp.Moving ? 1f : 0f : sub.UnderWay ? Mathf.Pow(Mathf.Clamp01(sub.AskedSpeedShare), exponent) : 0f;
}

/// <summary>A figure that grows with her depth: <c>atSurface</c> on the surface, <c>atTestDepth</c> at the deepest her hull is made for.</summary>
public class Input_HullDepth : VehicleSystemInput
{
    public float atSurface = 1f;
    public float atTestDepth = 1f;
    protected override float Raw(SystemContext context) =>
        Mathf.Lerp(atSurface, atTestDepth, Submersibles.CompOf(context.Vehicle) is { Props.testDepthMetres: > 0f } sub ? (float)sub.DepthNow / sub.Props.testDepthMetres : 0f);
}

/// <summary>How many breathe her air, as a share of what her air plant was built to serve: 0 with nobody aboard, more than 1 in a crowd.</summary>
public class Input_HullPeople : VehicleSystemInput
{
    protected override float Raw(SystemContext context) =>
        HullRooms.Of(context.Vehicle) is { Budgets: { } budgets, Props.airServesPeople: > 0f } rooms ? budgets.Breathers / rooms.Props.airServesPeople : 0f;
}

/// <summary>She is under the surface, or on her way down.</summary>
public class When_HullUnder : VehicleSystemCondition
{
    protected override bool HoldsRaw(SystemContext context) => Submersibles.CompOf(context.Vehicle) is { Down: true };
}

/// <summary>She lies at a depth her masts reach the air from, with her masts up.</summary>
public class When_HullMasts : VehicleSystemCondition
{
    // Read without the masts' own fault: a mast that has jammed down still stands in the sea.
    protected override bool HoldsRaw(SystemContext context) => Submersibles.CompOf(context.Vehicle) is { AtMastDepth: true };
}

/// <summary>She is at sea: away from any map, under the surface, or under way on one. Lying at her berth or in a dock is not.</summary>
public class When_HullAtSea : VehicleSystemCondition
{
    protected override bool HoldsRaw(SystemContext context) => HullYards.AtSea(context.Vehicle);
}

/// <summary>There is water under her: everywhere but on the floor of a drained dock.</summary>
public class When_HullInWater : VehicleSystemCondition
{
    protected override bool HoldsRaw(SystemContext context) => HullYards.InWater(context.Vehicle);
}

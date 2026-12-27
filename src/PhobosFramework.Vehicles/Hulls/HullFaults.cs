using Phobos.Framework.Machines;

namespace Phobos.VehicleSystems;

/// <summary>
/// What a hull's worn systems take from her now (YD17 and YD23 of docs/development/strategic-submarine-yard.md; Framework 0.935.0), added up from the
/// stages in force at each update and never saved. What owns each figure reads it here: her depth, her masts, her ears, her plant and her budgets.
/// </summary>
/// <param name="RungsLost">Rungs of her depth ladder she must stay above her deepest; she keeps her first rung below the surface whatever is lost.</param>
/// <param name="MastsDown">Her masts will not go up: no snorkel, periscope or aerial from under the surface.</param>
/// <param name="Ears">The share of her hearing left.</param>
/// <param name="Plant">The share of her plant's power that reaches her machines.</param>
/// <param name="AirServesFewer">How many people fewer her air plant serves.</param>
/// <param name="LouderDecibels">Decibels of her hull's quiet gone.</param>
/// <param name="CoolingLostWatts">Watts of cooling gone.</param>
public readonly record struct HullFaults(int RungsLost, bool MastsDown, float Ears, float Plant, float AirServesFewer, float LouderDecibels, float CoolingLostWatts)
{
    public static readonly HullFaults None = new(0, false, 1f, 1f, 0f, 0f, 0f);

    public HullFaults With(in HullFaults more) => new(RungsLost + more.RungsLost, MastsDown || more.MastsDown, Ears * more.Ears, Plant * more.Plant,
        AirServesFewer + more.AirServesFewer, LouderDecibels + more.LouderDecibels, CoolingLostWatts + more.CoolingLostWatts);

    /// <summary>What her worn systems take from her now; nothing from a vehicle with no systems of ours.</summary>
    public static HullFaults Of(Vehicles.VehiclePawn vehicle) => vehicle.GetCachedComp<CompPhobosVehicleSystems>() is { Usable: true } comp ? comp.Factors.Hull : None;
}

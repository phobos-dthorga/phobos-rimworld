using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using Vehicles;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// The satellite dome (Radio 0.169.0; docs/development/radio-orbit-gear.md, SG7): a steadied antenna under a dome that stays on its satellite while the
/// vehicle drives or sails, for the dual-band radio beside it. Since Radio 0.183.0 the flat satellite antenna is one too, on the same mount: smaller, never turned, and far
/// weaker. A fitting's <see cref="SkyGearExtension"/> says what it hears.
/// <para>Cost: a few fitting lookups, when a caller asks for the dual-band radio's end between tiles.</para>
/// </summary>
public static class SatelliteDome
{
    /// <summary>What such a fitting grants (SatelliteDome.xml, FlatAntenna.xml); its fitting's feed says what powers it.</summary>
    public const string Grant = "RadioSatelliteDome";

    /// <summary>This vehicle's dome, fitted, standing and powered, or null.</summary>
    public static SkyGear? On(VehiclePawn vehicle) => Fitted(vehicle)?.Gear;

    /// <summary>The same, with the fitting it is.</summary>
    public static (PhobosVehicleFittingDef Fitting, SkyGear Gear)? Fitted(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems || !Feeds.Works(systems, Grant)) return null;
        foreach (PhobosVehicleFittingDef fitting in systems.Fittings.FittedDefs())
            if (fitting.grants.Contains(Grant) && fitting.GetModExtension<SkyGearExtension>() is { } dome) return (fitting, dome.Gear);
        return null;
    }

    /// <summary>Whether a vehicle of the player's works a dome and the dual-band radio it serves.</summary>
    public static bool Works(VehiclePawn vehicle) => CrossBand.Fitted(vehicle) && On(vehicle) != null;
}

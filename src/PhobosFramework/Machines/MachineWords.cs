using Phobos.VehicleSystems;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>How a machine's reading reads to the player, a vehicle's or a building's (moved from the vehicles' InspectText, Framework 0.629.0).</summary>
public static class MachineWords
{
    /// <summary>How far a reading is from its limit: "750C below" or "20C over", never "-750C", which reads as a temperature under zero
    /// (owner, 11 Nov 2026).</summary>
    static string OffsetText(double value)
    {
        string degrees = ((float)System.Math.Abs(value)).ToStringTemperatureOffset("F0");
        return value < 0
            ? "PhobosVehicleSystems_OffsetBelow".Translate(degrees.Named("DEGREES")).Resolve()
            : "PhobosVehicleSystems_OffsetOver".Translate(degrees.Named("DEGREES")).Resolve();
    }

    public static string Reading(QuantitySpec quantity, double value) => quantity.unit switch
    {
        QuantityUnit.Celsius => ((float)value).ToStringTemperature("F0"),
        QuantityUnit.Fraction => ((float)value).ToStringPercent(),
        QuantityUnit.Hours => "PhobosVehicleSystems_HoursValue".Translate(value.ToString("0").Named("HOURS")).Resolve(),
        QuantityUnit.CelsiusOffset => OffsetText(value),
        QuantityUnit.OnOff => value >= 0.5 ? "PhobosVehicleSystems_ValueOn".Translate().Resolve() : "PhobosVehicleSystems_ValueOff".Translate().Resolve(),
        QuantityUnit.Watts => "PhobosFramework_MachineWatts".Translate(value.ToString("0").Named("WATTS")).Resolve(),
        _ => value.ToString("0.##"),
    };
}

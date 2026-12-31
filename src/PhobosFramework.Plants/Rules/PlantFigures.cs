namespace Phobos.Framework.Rules;

/// <summary>Reads a plant's changeable figures from its blueprint and writes them to the plant at work: the one place that knows both names. Game-free.</summary>
public static class PlantFigures
{
    /// <summary>Whether a figure is a vessel's; the rest are devices'.</summary>
    public static bool OfVessel(PlantFigure figure) => figure is PlantFigure.Litres or PlantFigure.Room or PlantFigure.CatalystKg;

    public static double Written(VesselSpec vessel, PlantFigure figure) => figure switch
    {
        PlantFigure.Litres => vessel.litres,
        PlantFigure.Room => vessel.room,
        _ => vessel.catalystKg,
    };

    public static double Written(DeviceSpec device, PlantFigure figure) => figure switch
    {
        PlantFigure.Working => device.working,
        PlantFigure.Rating => device.rating,
        PlantFigure.SetCelsius => device.setCelsius,
        PlantFigure.Efficiency => device.efficiency,
        PlantFigure.ExcessAir => device.excessAir,
        PlantFigure.FlueRecovery => device.flueRecovery,
        PlantFigure.FlueShare => device.flueShare,
        PlantFigure.AirShare => device.airShare,
        PlantFigure.HeldBack => device.heldBack,
        PlantFigure.KilowattHoursPerMole => device.kilowattHoursPerMole,
        PlantFigure.MostBar => device.mostBar,
        PlantFigure.MostMoles => device.mostMoles,
        PlantFigure.LeastMoles => device.leastMoles,
        PlantFigure.WatchBelow => device.watchBelow,
        PlantFigure.WatchAbove => device.watchAbove,
        PlantFigure.RestBelow => device.restBelow,
        _ => device.least,
    };

    public static void Write(ProcessVessel vessel, PlantFigure figure, double value)
    {
        switch (figure)
        {
            case PlantFigure.Litres:
                vessel.Litres = value;
                break;
            case PlantFigure.Room:
                vessel.Room = value;
                break;
            case PlantFigure.CatalystKg:
                vessel.CatalystKilograms = value;
                break;
        }
    }

    public static void Write(ProcessDevice device, PlantFigure figure, double value)
    {
        switch (figure)
        {
            case PlantFigure.Working:
                device.Working = System.Math.Clamp(value, 0, 1);
                break;
            case PlantFigure.Rating:
                device.Rating = value;
                break;
            case PlantFigure.SetCelsius:
                device.SetKelvin = PlantSpec.Kelvin(value);
                break;
            case PlantFigure.Efficiency:
                device.Efficiency = value;
                break;
            case PlantFigure.ExcessAir:
                device.ExcessAir = value;
                break;
            case PlantFigure.FlueRecovery:
                device.FlueRecovery = value;
                break;
            case PlantFigure.FlueShare:
                device.FlueShare = System.Math.Clamp(value, 0, 1);
                break;
            case PlantFigure.AirShare:
                device.AirShare = System.Math.Clamp(value, 0, 1);
                break;
            case PlantFigure.HeldBack:
                device.HeldBack = System.Math.Clamp(value, 0, 1);
                break;
            case PlantFigure.KilowattHoursPerMole:
                device.KilowattHoursPerMole = value;
                break;
            case PlantFigure.MostBar:
                device.MostBar = value;
                break;
            case PlantFigure.MostMoles:
                device.MostMoles = value;
                break;
            case PlantFigure.LeastMoles:
                device.LeastMoles = value;
                break;
            case PlantFigure.WatchBelow:
                device.WatchBelow = PlantSpec.Kelvin(value);
                break;
            case PlantFigure.WatchAbove:
                device.WatchAbove = PlantSpec.Kelvin(value);
                break;
            case PlantFigure.RestBelow:
                device.RestBelow = double.IsNaN(value) ? double.PositiveInfinity : PlantSpec.Kelvin(value);
                break;
            case PlantFigure.Least:
                device.Least = System.Math.Clamp(value, 0, 1);
                break;
        }
    }
}

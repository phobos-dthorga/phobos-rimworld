using System;

namespace Phobos.Framework.Rules;

/// <summary>What an arc furnace's window says of the hours to come, game-free (docs/development/machines-and-chemistry/arc-furnace-and-press.md).</summary>
public static class ArcMeltRule
{
    /// <summary>
    /// The hours until what is in a hearth is all molten and hot enough to pour: the heat it still takes, against what the arc gives less what the walls lose now.
    /// Below nothing when it would never get there.
    /// </summary>
    public static double HoursToPour(ProcessVessel hearth, int solid, int liquid, double pourKelvin, double kilowatts, double wallKilowattsPerKelvin, double airKelvin)
    {
        double moles = hearth.Moles[solid] + hearth.Moles[liquid];
        if (moles <= 0) return 0;
        double joules = hearth.WallHeat * (pourKelvin - hearth.Kelvin) + moles * hearth.Substances[liquid].Enthalpy(pourKelvin)
            - hearth.Moles[solid] * hearth.Substances[solid].Enthalpy(hearth.Kelvin) - hearth.Moles[liquid] * hearth.Substances[liquid].Enthalpy(hearth.Kelvin);
        if (joules <= 0) return 0;
        // The walls lose more as it heats; half way there stands for the whole.
        double net = kilowatts - wallKilowattsPerKelvin * ((hearth.Kelvin + pourKelvin) / 2 - airKelvin);
        return net <= 0 ? -1 : joules / 1000 / ProcessPlant.KilojoulesPerKilowattHour / net;
    }

    /// <summary>The whole heats a wearing part still lasts, by its health, what a heat takes from it, and the health at which it has failed.</summary>
    public static int HeatsLeft(double health, double perHeat, double failsAt) => perHeat <= 0 ? 0 : (int)Math.Floor(Math.Max(0, health - failsAt) / perHeat);
}

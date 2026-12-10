using System;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// What a friendly coastal town asks to watch, fill and mend the boats a crew leaves with it (working boats, WB17; docs/development/working-boats.md).
/// Game-free. The fee is the town's charge for each boat [A] and the fuel it pours into her tanks at its own market value, so the town never gives
/// fuel away; rounded up to whole silver.
/// </summary>
public static class ShoreWatchRule
{
    /// <summary>The town's charge for each boat it watches and mends, in silver [A]: a small fee, about a day's hire of a hand.</summary>
    public const int SilverPerBoat = 30;

    /// <summary>The whole fee: a charge for each boat and the fuel at its market value. Never below nothing.</summary>
    public static int Fee(int boats, double fuelUnits, double fuelUnitValue, int perBoat = SilverPerBoat) =>
        (int)Math.Ceiling(Math.Max(0, boats) * Math.Max(0, perBoat) + Math.Max(0, fuelUnits) * Math.Max(0, fuelUnitValue) - 1e-9);
}

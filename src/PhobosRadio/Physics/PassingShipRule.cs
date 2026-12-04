using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// How long before a ship passes overhead a home's radio hears it (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG14). Game-free. A ship far out calls ahead
/// with the set it calls from overhead with. Its signal falls by the square of the distance, so what is to spare overhead says how much farther out it is still heard.
/// </summary>
public static class PassingShipRule
{
    /// <summary>How far out a signal with this much to spare from <paramref name="overheadMetres"/> away is still heard, in metres; 0 when it is not heard overhead either.</summary>
    public static double HeardFromMetres(double spareDb, double overheadMetres) =>
        double.IsNaN(spareDb) || spareDb < 0 ? 0 : overheadMetres * Math.Pow(10.0, spareDb / 20.0);

    /// <summary>How many hours before it is overhead a ship is first heard, coming straight at this speed: never more than <paramref name="most"/>, and none at all under
    /// <paramref name="least"/>, which is too late to be worth saying.</summary>
    public static double HoursAhead(double spareDb, double overheadMetres, double metresPerSecond, double least, double most)
    {
        if (metresPerSecond <= 0) return 0;
        double hours = (HeardFromMetres(spareDb, overheadMetres) - overheadMetres) / metresPerSecond / 3600.0;
        return hours < least ? 0 : Math.Min(hours, most);
    }

    /// <summary>How far out a ship is so many hours before it is overhead, in metres.</summary>
    public static double MetresOut(double hours, double overheadMetres, double metresPerSecond) => overheadMetres + Math.Max(0, hours) * 3600.0 * metresPerSecond;
}

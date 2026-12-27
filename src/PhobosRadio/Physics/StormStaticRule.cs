using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// A thunderstorm's static on HF and MF (Radio 0.564.0; docs/development/radio-machine-noise.md, "Thunderstorms on HF"). Lightning is a burst of radio noise on
/// every band at once, loudest on the lowest, heard as crashes.
/// <para><b>Source</b>: the received spectrum of a flash, D. M. Le Vine, "Review of measurements of the RF spectrum of radiation from lightning", NASA TM-87788
/// (1986), Fig. 5, the curve of Horner and Bradley (1964), set for 50 km and falling as one over the distance: it falls about 17 dB a decade in field from 1
/// to 100 MHz, so about 37 dB a decade in what an antenna of no gain receives. <b>Ours</b>: the figures read off that graph; half a full-size impulse a
/// second; its average power, as VOACAP counts the usual sky's; a storm overhead counted as 10 km off; its pace; and how it fades past half way to the
/// horizon of a charge 5 km up. Game-free.</para>
/// </summary>
public static class StormStaticRule
{
    /// <summary>A storm at 50 km on 10 MHz, in dBm in 12.5 kHz at an antenna of no gain.</summary>
    public const double AtFiftyKmDbm = -65.7;
    public const double DbPerDecade = 37.0;
    /// <summary>A storm overhead is counted as this far off, and one past the horizon is part of the usual sky.</summary>
    public const double OverheadKm = 10.0, HorizonKm = 290.0;
    /// <summary>How fast a storm goes over the ground, in km an hour. Authored: a usual pace.</summary>
    public const double KmPerHour = 40.0;
    /// <summary>What it has lost to the curve of the ground by the horizon, besides the distance: it then sinks into the usual sky. Authored.</summary>
    public const double HorizonLossDb = 30.0;

    /// <summary>How far a storm is from a place so many km from the map it is of, so many hours after it left that map or before it comes: across the line
    /// between the two, as nobody knows its bearing.</summary>
    public static double DistanceKm(double kmFromItsMap, double hoursFromItsMap)
    {
        double gone = hoursFromItsMap * KmPerHour;
        return Math.Max(OverheadKm, Math.Sqrt(kmFromItsMap * kmFromItsMap + gone * gone));
    }

    /// <summary>How far static lifts a noise it is added to, both in dBm in one bandwidth.</summary>
    public static double LiftDb(double usualDbm, double staticDbm) => 10.0 * Math.Log10(1.0 + Math.Pow(10.0, (staticDbm - usualDbm) / 10.0));

    /// <summary>Its static at an antenna of no gain, in dBm in this bandwidth; −∞ past the horizon.</summary>
    public static double Dbm(double mhz, double km, double bandwidthHz)
    {
        if (!(km < HorizonKm) || !(mhz > 0) || !(bandwidthHz > 0)) return double.NegativeInfinity;
        double past = Math.Max(km / (HorizonKm / 2.0) - 1.0, 0.0);
        return AtFiftyKmDbm - DbPerDecade * Math.Log10(mhz / 10.0) - 20.0 * Math.Log10(Math.Max(km, OverheadKm) / 50.0)
            - HorizonLossDb * past * past + 10.0 * Math.Log10(bandwidthHz / NoiseFloor.ReferenceBandwidthHz);
    }
}

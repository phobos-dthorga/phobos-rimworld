using System;

namespace Phobos.Radio.Physics;

/// <summary>The one thing that keeps a place and a satellite from passing data.</summary>
public enum SkyFault
{
    /// <summary>Nothing does.</summary>
    None,
    /// <summary>No powered station has an antenna for its bands.</summary>
    NoAntenna,
    /// <summary>Too weak, even in a quiet place.</summary>
    TooWeak,
    /// <summary>It would be heard in a quiet place: the colony's machines drown it.</summary>
    MachineNoise,
    /// <summary>The same, by a jammer.</summary>
    Jamming,
}

/// <summary>
/// Why a satellite and a place cannot pass data, and by how many decibels (Radio 0.153.1; the owner's word of 3 Dec 2026: say that the colony's machines
/// drown it, and how far short it is). Game-free. Noise and jamming are at the place's own receiver only: they can be blamed for the way down, never for
/// the way up, and only where the link would close without them.
/// </summary>
public static class SkyFaultRule
{
    /// <summary>How far short each way is (0 or less: it closes), and what noise and then jamming add to the place's floor, all in dB.</summary>
    public static (SkyFault Fault, double ShortDb) Judge(double downShortDb, double upShortDb, double noiseRaiseDb, double jammingRaiseDb)
    {
        double worst = Math.Max(downShortDb, upShortDb);
        if (worst <= 0) return (SkyFault.None, 0);
        double quiet = Math.Max(upShortDb, downShortDb - noiseRaiseDb - jammingRaiseDb);
        if (quiet > 0) return (SkyFault.TooWeak, quiet);
        return (jammingRaiseDb > noiseRaiseDb ? SkyFault.Jamming : SkyFault.MachineNoise, worst);
    }
}

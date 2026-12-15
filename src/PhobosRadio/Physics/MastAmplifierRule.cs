using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// An amplifier at a relay mast, run by a radioisotope generator left there (Radio 0.488.0; docs/development/rtg-carried.md, RC9, the owner's
/// card of 15 Dec 2026: the amplifier is the first extra). A mast with two relay radios sends each through a combiner that costs it
/// <c>combinerLossDb</c>; each radio's amplifier drives harder to put back what the combiner takes, so calls reach as far as with one radio.
/// Game-free; compiled into the tests.
/// <para>The physics: to give the antenna its full power through a loss of L dB, the amplifier must put out 10^(L/10) times it, so the extra is
/// the transmitter's power times (10^(L/10) − 1): 25 W more for a 25 W radio through 3 dB. The power that takes is the extra over the
/// amplifier's efficiency [authored: 50%, about right for a solid-state VHF amplifier, unverified]. Short of it, each radio makes up that share
/// of the lost power, not of the decibels.</para>
/// </summary>
public static class MastAmplifierRule
{
    /// <summary>The power an amplifier stage turns into radio power [authored, approximate; unverified].</summary>
    public const double Efficiency = 0.5;

    /// <summary>The extra power every radio's amplifier needs, in watts, to make up the whole loss.</summary>
    public static double WattsNeeded(double transmitWatts, double lossDb, int radios) =>
        transmitWatts <= 0 || lossDb <= 0 || radios <= 0 ? 0 : radios * transmitWatts * (Math.Pow(10, lossDb / 10) - 1) / Efficiency;

    /// <summary>
    /// The loss left, in dB, with <paramref name="watts"/> to run the amplifiers: the whole loss with none, nothing with enough, and between,
    /// the loss of the power not made up.
    /// </summary>
    public static double LossLeftDb(double transmitWatts, double lossDb, int radios, double watts)
    {
        if (lossDb <= 0) return 0;
        double need = WattsNeeded(transmitWatts, lossDb, radios);
        if (need <= 0 || watts <= 0) return lossDb;
        double share = Math.Min(1, watts / need);
        double through = Math.Pow(10, -lossDb / 10);
        return -10 * Math.Log10(through + (1 - through) * share);
    }
}

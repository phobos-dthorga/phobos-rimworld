using System;

namespace Phobos.Radio.Physics;

/// <summary>What an S-meter shows for a received level: S-units 0 to 9, the decibels over S9 (in tens, as meters are marked), and how
/// many of its <see cref="SMeter.Segments"/> segments are lit.</summary>
public readonly record struct SReading(int Units, int OverDb, int Lit)
{
    /// <summary>Whether the signal is at S9 or stronger.</summary>
    public bool AtOrOverS9 => Units >= 9;
}

/// <summary>
/// The S-meter (Radio 0.93.0; docs/development/radio-logbook-qsl-sstv-morse.md, "The Log tab's new look"), on the scale of IARU Region 1
/// Technical Recommendation R.1 (1981): one S-unit is 6 dB; S9 is −73 dBm (50 µV into 50 Ω) below 30 MHz and −93 dBm (5 µV) from 30 MHz up.
/// Past S9 a meter reads in decibels over it, marked every 10 dB; its segments past S9 here stand for +20, +40 and +60. A real meter's
/// calibration varies from set to set: this is the standard's scale, not any one radio's. Game-free; compiled into the unit tests.
/// </summary>
public static class SMeter
{
    public const double DbPerUnit = 6.0;
    public const double S9HfDbm = -73.0;
    public const double S9VhfDbm = -93.0;
    /// <summary>The frequency from which the VHF reference applies, in MHz.</summary>
    public const double VhfFromMHz = 30.0;
    /// <summary>S1 to S9, then +20, +40 and +60.</summary>
    public const int Segments = 12;
    /// <summary>The decibels over S9 that each segment past S9 stands for.</summary>
    public const int OverDbPerSegment = 20;

    /// <summary>S9's level at a frequency, in dBm.</summary>
    public static double S9Dbm(double mhz) => mhz >= VhfFromMHz ? S9VhfDbm : S9HfDbm;

    /// <summary>What the meter shows for a received level, in dBm, at a frequency, in MHz.</summary>
    public static SReading Read(double receivedDbm, double mhz)
    {
        if (double.IsNaN(receivedDbm) || double.IsNegativeInfinity(receivedDbm)) return new SReading(0, 0, 0);
        double over = receivedDbm - S9Dbm(mhz);
        if (over >= 0)
        {
            int overDb = (int)Math.Floor(over / 10.0) * 10;
            int lit = 9 + Math.Min(Segments - 9, (int)Math.Floor(over / OverDbPerSegment));
            return new SReading(9, overDb, lit);
        }
        int units = Math.Max(0, (int)Math.Floor(9 + over / DbPerUnit));
        return new SReading(units, 0, units);
    }

    /// <summary>The strength figure of a signal report (the S of RS or RST, 1 to 9) for a reading (Radio 0.94.0; the owner's card of 30 Nov
    /// 2026: a card's report follows the S-meter): its S-units, at least 1, as an operator reads the meter; S9 and over is 9.</summary>
    public static int ReportStrength(SReading reading) => Math.Max(1, Math.Min(9, reading.Units));

    /// <summary>How strong a reading is in plain words, 0 (faint) to 4 (very strong), for the Plain display mode, which shows no figure
    /// (agent's bands): S1 to S2 faint, S3 to S4 weak, S5 to S6 fair, S7 to S8 strong, S9 and over very strong.</summary>
    public static int PlainStrength(SReading reading) =>
        reading.Units >= 9 ? 4 : reading.Units >= 7 ? 3 : reading.Units >= 5 ? 2 : reading.Units >= 3 ? 1 : 0;
}

using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>
/// Passive radar (Radio 0.192.0; docs/development/radio-upgrades-review.md, RU23): a receiver that sends nothing and listens for a broadcast's echo off an
/// aircraft. The echo crosses two ways of its own, broadcast to aircraft and aircraft to receiver, so what counts is the two distances multiplied, and the
/// picture is an oval and not a circle: near a broadcast, or near home, and little between two that are far apart.
/// <para>The figures are P. E. Howland, D. Maksimiuk and G. Reitsma's, "FM radio based bistatic radar", IEE Proc. Radar Sonar Navig. 152 (3), June 2005: an FM
/// station on 96.8 MHz, one second of listening over 50 kHz giving 47 dB, 15 dB wanted over the noise, and aircraft followed to 150 km in practice.</para>
/// <para>Game-free arithmetic.</para>
/// </summary>
public static class PassiveRadarRule
{
    /// <summary>A broadcast's frequency, in MHz (the paper's).</summary>
    public const double BroadcastMHz = 96.8;
    /// <summary>The broadcast's effective width, in Hz (the paper's).</summary>
    public const double BandwidthHz = 50000.0;
    /// <summary>What a second of listening gains against noise, in dB (the paper's): the width times the time.</summary>
    public const double ProcessingGainDb = 47.0;
    /// <summary>The echo wanted over the noise once listened to, in dB (the paper's).</summary>
    public const double WantedSnrDb = 15.0;

    /// <summary>The echo at a plain antenna at the receiver's place, in dBm: the broadcast's radiated power, both ways' loss, and the target's size between.</summary>
    public static double EchoDbm(double radiatedDbm, double squareMetres, double broadcastMetres, double receiverMetres) =>
        radiatedDbm - Propagation.FreeSpacePathLossDb(Math.Max(1.0, broadcastMetres), BroadcastMHz) + RadarRule.TargetGainDb(squareMetres, BroadcastMHz)
        - Propagation.FreeSpacePathLossDb(Math.Max(1.0, receiverMetres), BroadcastMHz);

    /// <summary>The least echo a receiver follows, in dBm at a plain antenna at its place: its noise at its input, less what listening gains, and what its
    /// antenna and cable bring.</summary>
    public static double LeastEchoDbm(double floorAtInputDbm, double antennaGainDbi, double lossDb) =>
        floorAtInputDbm - ProcessingGainDb + WantedSnrDb - antennaGainDbi + lossDb;

    /// <summary>The farthest both ways may multiply to, in square metres, for a target of this size to be followed.</summary>
    public static double ReachProduct(double radiatedDbm, double squareMetres, double leastEchoDbm)
    {
        double spare = EchoDbm(radiatedDbm, squareMetres, 1000.0, 1000.0) - leastEchoDbm;
        return 1e6 * Math.Pow(10.0, spare / 20.0);
    }

    /// <summary>
    /// Whether an echo is followed: strong enough, the target over the edge of the planet from both ends, and no farther from the receiver than the set works out.
    /// The distances are along the ground; heights make them a little longer, so straight overhead is not nothing.
    /// </summary>
    public static bool Follows(double reachProduct, double broadcastGroundMetres, double receiverGroundMetres, double broadcastHeightMetres, double receiverHeightMetres,
        double targetHeightMetres, double farthestMetres)
    {
        if (receiverGroundMetres > farthestMetres) return false;
        double there = Slant(broadcastGroundMetres, targetHeightMetres), here = Slant(receiverGroundMetres, targetHeightMetres);
        return there * here <= reachProduct
            && broadcastGroundMetres <= Propagation.RadioHorizonMetres(broadcastHeightMetres, targetHeightMetres)
            && receiverGroundMetres <= Propagation.RadioHorizonMetres(receiverHeightMetres, targetHeightMetres);
    }

    static double Slant(double ground, double height) => Math.Sqrt(ground * ground + height * height);

    /// <summary>
    /// How far out along a line from the receiver a target is followed all the way in, by any of the broadcasts, in metres: steps of
    /// <paramref name="stepMetres"/> outward until the first that none of them follows.
    /// </summary>
    public static double AlongMetres(IReadOnlyList<PassiveBroadcast> broadcasts, double bearingDegrees, double squareMetres, double leastEchoDbm,
        double receiverHeightMetres, double targetHeightMetres, double farthestMetres, double stepMetres = 1000.0)
    {
        double along = 0.0;
        if (broadcasts.Count == 0) return along;
        var products = new double[broadcasts.Count];
        for (int i = 0; i < products.Length; i++) products[i] = ReachProduct(broadcasts[i].RadiatedDbm, squareMetres, leastEchoDbm);
        for (double here = 0.0; here <= farthestMetres; here += stepMetres)
        {
            bool followed = false;
            for (int i = 0; i < products.Length && !followed; i++)
            {
                PassiveBroadcast from = broadcasts[i];
                double cos = Math.Cos((from.BearingDegrees - bearingDegrees) * Math.PI / 180.0);
                double there = Math.Sqrt(Math.Max(0.0, from.ApartMetres * from.ApartMetres + here * here - 2.0 * from.ApartMetres * here * cos));
                followed = Follows(products[i], there, here, from.HeightMetres, receiverHeightMetres, targetHeightMetres, farthestMetres);
            }
            if (!followed) break;
            along = here;
        }
        return along;
    }
}

/// <summary>A broadcast a passive radar listens by: what it radiates, in dBm, its antenna's height, and how far and which way it stands from the receiver.</summary>
public readonly record struct PassiveBroadcast(double RadiatedDbm, double HeightMetres, double ApartMetres, double BearingDegrees);

using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Where a very large bomb being built in a hold stands (RB23 to RB29; docs/development/ramp-bombs.md).</summary>
public enum BombStage
{
    /// <summary>Its case waits for more of its filling.</summary>
    Filling,
    /// <summary>All of its filling is in, and somebody has still to set its fuze.</summary>
    Fuzing,
    Ready,
}

/// <summary>What a fire near a bomb with something in it does at this look (RB29).</summary>
public enum BombFire
{
    Nothing,
    /// <summary>The fire has just reached it: the player is told how long is left.</summary>
    Warn,
    /// <summary>It was put out in time.</summary>
    Safe,
    Burst,
}

/// <summary>
/// A very large bomb built where it will be dropped from (RB23 to RB29): how full its case is, what it weighs meanwhile, and what a fire does to it.
/// Nothing is rolled: a fire gives a warning first, always as long. Game-free and tested.
/// </summary>
public static class BombFillingRule
{
    /// <summary>How long a fire takes to set one off, on the map's clock, ticks: 20 seconds [authored].</summary>
    public const int FireTicks = 1200;

    /// <summary>The share of its filling that is in, each kind of thing counted by how many of it there are; 1 for a bomb that asks for none.</summary>
    public static double Share(IReadOnlyList<(int Has, int Wants)> filling)
    {
        long has = 0, wants = 0;
        for (int i = 0; i < filling.Count; i++)
        {
            wants += Math.Max(0, filling[i].Wants);
            has += Math.Clamp(filling[i].Has, 0, Math.Max(0, filling[i].Wants));
        }
        return wants == 0 ? 1 : has / (double)wants;
    }

    /// <summary>What it weighs: its case, and the rest of the finished bomb's real weight in step with how full it is (RB27).</summary>
    public static double Kilograms(double caseKilograms, double finishedKilograms, double share) =>
        caseKilograms + Math.Max(0, finishedKilograms - caseKilograms) * Math.Clamp(share, 0, 1);

    public static BombStage Stage(double share, bool fuzed) => fuzed ? BombStage.Ready : share >= 1 ? BombStage.Fuzing : BombStage.Filling;

    /// <summary>What the fire does now. <paramref name="since"/> is the tick it reached the bomb, below 0 while none has; it is moved along.</summary>
    /// <param name="share">How full it is: an empty case has nothing in it to go off.</param>
    public static BombFire Fire(bool burning, double share, int now, ref int since)
    {
        if (!burning || share <= 0)
        {
            bool was = since >= 0;
            since = -1;
            return was ? BombFire.Safe : BombFire.Nothing;
        }
        if (since < 0)
        {
            since = now;
            return BombFire.Warn;
        }
        return now - since >= FireTicks ? BombFire.Burst : BombFire.Nothing;
    }

    /// <summary>How many of its filling are still whole when what carried it is wrecked.</summary>
    public static int Kept(int count, double lost) => (int)Math.Floor(Math.Max(0, count) * (1 - Math.Clamp(lost, 0, 1)) + 1e-9);
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>
/// How a relay mast left on the world map is lost (Radio 0.37.0; the owner's cards of 27 Nov 2026: "Raids and wear", behind a setting that
/// starts off as a high risk). Game-free; compiled into the tests. Every figure is authored, for the owner to revise.
/// <para><b>Wear</b>: a mast loses a share of its condition each day in the weather, and passes nothing on once worn out, until a convoy
/// services it. <b>Raids</b>: a mast within reach of a hostile faction's settlement may be knocked down, the likelier the nearer it stands. When
/// is the storyteller's since Radio 0.615.0 (docs/development/world/storyteller-timers.md, ST1); here is only how likely each mast makes it.</para>
/// </summary>
public static class RelayMastRule
{
    /// <summary>Days a mast stands before it is worn out: a RimWorld year (authored).</summary>
    public const double DaysToWearOut = 60;
    /// <summary>Below this condition it passes nothing on (authored: a mast a tenth worn still works).</summary>
    public const double WorkingFloor = 0.1;
    /// <summary>World tiles within which a hostile settlement's raiders find a mast (authored).</summary>
    public const double RaidReachTiles = 12;
    /// <summary>How many times likelier a mast right beside a hostile settlement is to be raided than one at the edge of their reach (authored: the
    /// 20 and 120 days of before 0.615.0).</summary>
    public const double BesideOverEdge = 6;
    /// <summary>The most all the colony's masts together make of the storyteller's chance, so many masts never crowd out its other small threats
    /// (authored): two masts beside a hostile settlement.</summary>
    public const double MostShare = 2;

    /// <summary>The condition after this many days of weather, never below nothing.</summary>
    public static double Worn(double condition, double days) => Math.Max(0, condition - Math.Max(0, days) / DaysToWearOut);

    /// <summary>Whether a mast in this condition still passes calls on.</summary>
    public static bool Works(double condition) => condition >= WorkingFloor;

    /// <summary>
    /// How likely raiders are to find a mast this many tiles from the nearest hostile settlement, as a share of one standing beside it: 1 there, a
    /// sixth at the edge of their reach, nothing beyond.
    /// </summary>
    public static double RaidShare(double tilesToHostile) =>
        tilesToHostile > RaidReachTiles ? 0 : 1 / (1 + (BesideOverEdge - 1) * Math.Max(0, tilesToHostile) / RaidReachTiles);

    /// <summary>What masts with these shares make of the storyteller's chance together: their sum, up to <see cref="MostShare"/>.</summary>
    public static double RaidChance(IEnumerable<double> shares) => Math.Min(MostShare, shares.Sum());
}

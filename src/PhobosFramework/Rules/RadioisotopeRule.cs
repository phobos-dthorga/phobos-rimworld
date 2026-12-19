using System;

namespace Phobos.Framework.Rules;

/// <summary>What happens when a radioisotope capsule is broken: the player's choice (the owner's card of 4 Dec 2026: Realistic by default).</summary>
public enum CapsuleGrade
{
    /// <summary>It always holds, as the real ones are built to.</summary>
    Mild,
    /// <summary>It nearly always holds: only a blast or a very hot fire can open it, and then one time in ten.</summary>
    Realistic,
    /// <summary>Breaking it always opens it.</summary>
    Harsh,
}

/// <summary>
/// A radioisotope generator (Framework 0.441.0; docs/development/rtg.md): how it weakens with the years, when its capsule cracks, and what the dust
/// gives whoever is in it. The half-life is plutonium-238's own; every other figure is authored. Game-free.
/// </summary>
public static class RadioisotopeRule
{
    /// <summary>Plutonium-238's half-life, in years: 0.79% a year.</summary>
    public const double HalfLifeYears = 87.7;
    /// <summary>Below this share of its health it is badly damaged, and the capsule may crack.</summary>
    public const double BadlyDamagedBelow = 1.0 / 3.0;
    /// <summary>How hot it must be round it, in degrees Celsius, for fire to open a capsule.</summary>
    public const double VeryHotCelsius = 1000;
    /// <summary>How often a blast or a very hot fire opens one, when Realistic.</summary>
    public const double RealisticChance = 0.1;
    /// <summary>Grays an hour in the thickest dust, with nothing over the mouth and nose.</summary>
    public const double MostGraysPerHour = 0.1;
    /// <summary>The layers of dust on and round somebody that give the most.</summary>
    public const int LayersForMost = 9;
    /// <summary>
    /// Its thermocouples' hot side, in degrees Celsius (Framework 0.797.0; the owner's card ms-rtg-hot-room, 19 Dec 2026: "Yes, a little").
    /// About a lead-telluride generator's, as in NASA's MMRTG; an approximation, as the hot side really warms a little with the room too.
    /// </summary>
    public const double HotSideCelsius = 550;
    /// <summary>The room its rated output is for, in degrees Celsius: the game's own comfortable room.</summary>
    public const double RatedRoomCelsius = 21;
    /// <summary>The least and most share of its output a room can make it give: it never stops for heat, nor gains much in a freezer.</summary>
    public const double LeastRoomShare = 0.5, MostRoomShare = 1.15;

    /// <summary>The share of its first power and heat that is left after so many years, from 1 down towards 0.</summary>
    public static double Left(double years) => years <= 0 ? 1 : Math.Pow(0.5, years / HalfLifeYears);

    /// <summary>
    /// The share of its output for its age that its room lets it give: a thermocouple's efficiency follows the gap between its hot side and its
    /// cold side, and the cold side follows the room, so a hot room takes a little off and a cold one adds a little. The gap's share of the gap
    /// in a rated room, held between <see cref="LeastRoomShare"/> and <see cref="MostRoomShare"/>; 1 in a rated room. A simplification: the
    /// heat through it is taken as fixed by the fuel.
    /// </summary>
    public static double RoomShare(double roomCelsius) =>
        double.IsNaN(roomCelsius) ? 1 : Math.Clamp((HotSideCelsius - roomCelsius) / (HotSideCelsius - RatedRoomCelsius), LeastRoomShare, MostRoomShare);

    /// <summary>Whether it was sound before a blow and is badly damaged after it: each such fall is one chance to crack.</summary>
    public static bool FellToBadlyDamaged(double shareBefore, double shareAfter) => shareBefore >= BadlyDamagedBelow && shareAfter < BadlyDamagedBelow;

    /// <summary>The chance that the capsule cracks, from 0 to 1.</summary>
    public static double CrackChance(CapsuleGrade grade, bool blast, double celsiusRound) => grade switch
    {
        CapsuleGrade.Harsh => 1,
        CapsuleGrade.Realistic when blast || celsiusRound >= VeryHotCelsius => RealisticChance,
        _ => 0,
    };

    /// <summary>The dose in grays for a time in the dust: by the layers on and beside somebody, and the share of the dust their mask lets through.</summary>
    public static double Grays(int layers, double breathed, double hours) =>
        layers <= 0 || hours <= 0 ? 0 : MostGraysPerHour * Math.Min(1.0, (double)layers / LayersForMost) * Math.Clamp(breathed, 0, 1) * hours;
}

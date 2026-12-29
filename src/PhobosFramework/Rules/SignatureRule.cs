using System;

namespace Phobos.Framework.Rules;

/// <summary>What makes up an aircraft's radar cross-section, square metres each: how she is with nothing hung on her and everything shut, what hangs
/// in the open, an open bay, a worn skin, and reflectors fitted so that she shows on purpose.</summary>
public readonly record struct RadarSize(double Clean, double Outside, double Doors, double Skin, double Reflectors)
{
    /// <summary>All of it together: what a radar goes by.</summary>
    public double SquareMetres => Clean + Outside + Doors + Skin + Reflectors;

    /// <summary>Whether anything adds to how she is clean.</summary>
    public bool More => Outside > 0 || Doors > 0 || Skin > 0 || Reflectors > 0;
}

/// <summary>
/// How plainly an aircraft shows (Framework 0.931.0; docs/development/vehicle-f35b-signature-sensors.md, JS1 to JS6), game-free, with tests: her radar
/// cross-section as a sum of what is on her now, her heat, and both on another mod's scale. Real parts of a cross-section do not simply add, since their
/// echoes meet in and out of step; the sum of them is their average over the angles, which is what a radar looking for long enough goes by. No real figure
/// for a stealthy aircraft is public: every one that goes in is authored, and the game says so.
/// </summary>
public static class SignatureRule
{
    /// <summary>A fighter of the ordinary kind, square metres (the worked example's source), and what The Dead Man's Switch's scale calls it.</summary>
    public const double FighterSquareMetres = 5, FighterLevel = 1.5;

    /// <summary>From this size down an aircraft counts as stealthy on that mod's scale of whole levels, and from this one as very much so [authored].</summary>
    public const double StealthyBelow = 0.5, VeryStealthyBelow = 0.05;

    /// <summary>How much more a kilogram of fuel glows burnt in the open jet pipe than inside the engine [authored: the flame itself is in sight].</summary>
    public const double BurnerGlow = 3;

    /// <summary>How hot an engine may run, against full power without an afterburner, before a flare no longer outshines it [authored].</summary>
    public const double FlareOutshines = 2;

    /// <param name="clean">With nothing in the open and everything shut.</param>
    /// <param name="outside">What hangs in the open adds (<see cref="StoresSum.OutsideSquareMetres"/>).</param>
    /// <param name="doors">What an open bay adds; 0 with all of them shut.</param>
    /// <param name="skinWorn">How worn her skin is, 0 to 1, and what a wholly worn one adds.</param>
    /// <param name="reflectors">What fitted reflectors add; 0 with none.</param>
    public static RadarSize Sum(double clean, double outside, double doors, double skinWorn = 0, double skinAllWorn = 0, double reflectors = 0) =>
        new(Math.Max(0.0001, clean), Math.Max(0, outside), Math.Max(0, doors), Math.Clamp(skinWorn, 0, 1) * Math.Max(0, skinAllWorn), Math.Max(0, reflectors));

    /// <summary>How far a radar sees one size against another: by the fourth root, as an echo falls with the fourth power of distance.</summary>
    public static double ReachShare(double squareMetres, double against) => against <= 0 ? 1 : Math.Pow(Math.Max(0, squareMetres) / against, 0.25);

    // ---- Another mod's scale ----

    /// <summary>Her size on The Dead Man's Switch's scale, where a figure multiplies the distance a radar sees her at: 1.5 for the ordinary fighter.</summary>
    public static double DistanceLevel(double squareMetres) => FighterLevel * ReachShare(squareMetres, FighterSquareMetres);

    /// <summary>Her level of stealth there, a whole number: it makes a lock take longer and miss more often.</summary>
    public static int StealthLevel(double squareMetres) => squareMetres < VeryStealthyBelow ? 2 : squareMetres < StealthyBelow ? 1 : 0;

    /// <summary>
    /// Her size there with her level of stealth taken into account: that mod shortens the distance for a level too, and counting her twice would hide her
    /// twice. Against the radar it gives most sites (<paramref name="usualAgainst"/>) the two together come to just what the fourth root says; a weaker one
    /// sees her less and a better one more, as its author means.
    /// </summary>
    /// <param name="bonus">What each level a radar is better than she is adds to its reach there, and <paramref name="most"/> the most it adds up to.</param>
    /// <param name="behind">What is left of its reach once she is better than the radar.</param>
    public static double DistanceLevel(double squareMetres, int level, int usualAgainst, double bonus, double most, double behind)
    {
        double plain = There(usualAgainst, bonus, most, behind), stealthy = There(usualAgainst - level, bonus, most, behind);
        return DistanceLevel(squareMetres) * (stealthy <= 0 ? 1 : plain / stealthy);
    }

    static double There(int better, double bonus, double most, double behind) => better < 0 ? behind : Math.Min(1 + bonus * better, most);

    // ---- Heat ----

    /// <summary>How hot she is from behind, against full power without an afterburner: by the fuel she burns, and by the open flame where there is one.</summary>
    /// <param name="fuelShare">The fuel burnt now against what full power without the afterburner burns.</param>
    public static double Heat(double fuelShare, bool afterburner) => Math.Max(0, fuelShare) * (afterburner ? BurnerGlow : 1);

    /// <summary>The most of an engine's heat that shields may hide: some of it always shows.</summary>
    public const double MostHidden = 0.9;

    /// <summary>What is left to see of an engine's heat once shields hide this share of it.</summary>
    public static double Shown(double heat, double hidden) => heat * (1 - Math.Clamp(hidden, 0, MostHidden));

    /// <summary>
    /// What a flare is worth against a missile that homes on heat: all of it until the engine is hotter than it can outshine, and more where shields hide
    /// part of the engine's heat (Framework 0.1000.0; GP1 of docs/development/aircraft-protection.md): a flare beside two thirds of the heat counts for
    /// half as much again [authored: that such shields help flares is their maker's own claim, by how much is not published].
    /// </summary>
    /// <param name="heat">The engine's own heat, before any shield.</param>
    /// <param name="hidden">The share of it that shields hide, 0 to 1.</param>
    public static double FlareWorth(double heat, double hidden = 0) =>
        (heat <= FlareOutshines ? 1 : FlareOutshines / heat) / (1 - Math.Clamp(hidden, 0, MostHidden));
}

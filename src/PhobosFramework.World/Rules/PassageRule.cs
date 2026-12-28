using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Passage by sea for a caravan with no boat (Framework 0.599.0; working boats WB18, docs/development/working-boats.md): what a skipper asks,
/// how long the voyage takes, and when the skipper will not sail. Game-free.
/// <para>Every figure is authored [A], a gameplay simplification: a fare by the person and the tile with the people's meals aboard in it,
/// a small coaster's speed, and the sea a careful skipper of one will not put out in.</para>
/// </summary>
public static class PassageRule
{
    /// <summary>Silver a person pays a tile [A]: meals aboard are in it.</summary>
    public const double PerPersonTile = 2.0;
    /// <summary>Silver an animal costs a tile [A]: deck room and fodder.</summary>
    public const double PerAnimalTile = 1.0;
    /// <summary>Silver a hundred kilograms of goods cost a tile [A].</summary>
    public const double PerHundredKgTile = 0.5;
    /// <summary>The least a skipper will sail for [A].</summary>
    public const int LeastFare = 40;
    /// <summary>World tiles a day under way [A]: a small coaster's steady passage, with the nights' anchorages in it.</summary>
    public const double TilesPerDay = 8.0;
    /// <summary>Waves at which the skipper waits for better, in metres [A]: the top of a rough sea for a boat of her size.</summary>
    public const double WaitAboveWaves = 2.5;
    /// <summary>The longest voyage a skipper takes, in tiles of sea [A].</summary>
    public const int LongestTiles = 120;

    /// <summary>What a skipper asks, in whole silver: never below <see cref="LeastFare"/>.</summary>
    public static int Fare(int people, int animals, double goodsKg, int tiles)
    {
        if (tiles <= 0) return 0;
        double each = Math.Max(0, people) * PerPersonTile + Math.Max(0, animals) * PerAnimalTile + Math.Max(0.0, goodsKg) / 100.0 * PerHundredKgTile;
        return Math.Max(LeastFare, (int)Math.Ceiling(each * tiles));
    }

    /// <summary>Days under way for this many tiles, in calm water.</summary>
    public static double Days(int tiles) => Math.Max(0, tiles) / TilesPerDay;

    /// <summary>Whether the skipper puts out, or keeps going, in waves this high.</summary>
    public static bool Sails(double waves) => waves <= WaitAboveWaves;

    /// <summary>Whether a voyage of this many tiles is one a skipper takes.</summary>
    public static bool Takes(int tiles) => tiles >= 1 && tiles <= LongestTiles;
}

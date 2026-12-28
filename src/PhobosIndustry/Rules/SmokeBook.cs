using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// Our own smoke on every tile it has fallen on (Framework 0.912.0; world industry IN42; piece 8 of docs/development/world-industry-slice-4.md), kept as
/// one line for a save: "tile:soot:metals;" with the parts in hundred-thousandths, about 14 bytes a tile. Game-free, with tests.
/// </summary>
public static class SmokeBook
{
    const double Unit = 100_000.0;

    /// <summary>Below this our part of a tile is forgotten: it is then the land's own.</summary>
    public const double Least = 0.0005;

    public static string ToText(IEnumerable<KeyValuePair<int, PlaceSmoke>> tiles)
    {
        var text = new StringBuilder();
        foreach (KeyValuePair<int, PlaceSmoke> one in tiles)
            text.Append(one.Key.ToString(CultureInfo.InvariantCulture)).Append(':').Append(Whole(one.Value.Soot)).Append(':').Append(Whole(one.Value.Metals)).Append(';');
        return text.ToString();
    }

    static string Whole(double part) => ((long)Math.Round(Math.Clamp(double.IsNaN(part) ? 0.0 : part, 0.0, 1.0) * Unit)).ToString(CultureInfo.InvariantCulture);

    /// <summary>The tiles a line holds. What does not read is left out, and counted in <paramref name="dropped"/>.</summary>
    public static Dictionary<int, PlaceSmoke> Parse(string? text, out int dropped)
    {
        var tiles = new Dictionary<int, PlaceSmoke>();
        dropped = 0;
        foreach (string one in (text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] f = one.Split(':');
            if (f.Length == 3 && Number(f[0]) is { } tile && Number(f[1]) is { } soot && Number(f[2]) is { } metals)
                tiles[tile] = new PlaceSmoke(Math.Min(1.0, soot / Unit), Math.Min(1.0, metals / Unit));
            else dropped++;
        }
        return tiles;
    }

    static int? Number(string text) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;
}

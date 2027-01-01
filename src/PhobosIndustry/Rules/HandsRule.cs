using System.Collections.Generic;
using System.Linq;

namespace Phobos.Industry.Rules;

/// <summary>A town near enough to send hands, and how far off it is, in tiles.</summary>
public readonly record struct HandsTown(int Town, double Tiles);

/// <summary>What one of the colony's places asks of the towns near it: how many hands, how many one town sends it at most, and the towns.</summary>
/// <param name="Place">Which place, by its number: it only settles ties.</param>
public readonly record struct HandsAsked(int Place, int Wants, int EachTown, IReadOnlyList<HandsTown> Towns);

/// <summary>
/// Who gets the hands that towns send (D'thorga Industry 0.26.0; world industry, IN61): a town has so many to send in all, whatever the number of places that ask, and the nearer place is served first.
/// Game-free, with tests, and no chance in it.
/// </summary>
public static class HandsRule
{
    /// <summary>How many hands each place gets, in the order they were given.</summary>
    public static int[] Share(IReadOnlyList<HandsAsked> places)
    {
        int[] got = new int[places.Count];
        var left = new Dictionary<int, int>();
        foreach (HandsAsked place in places)
            foreach (HandsTown town in place.Towns)
                left[town.Town] = System.Math.Max(left.TryGetValue(town.Town, out int had) ? had : 0, place.EachTown);
        foreach ((int i, HandsTown town) in places.SelectMany(static (place, i) => place.Towns.Select(town => (i, town)))
            .OrderBy(static pair => pair.town.Tiles).ThenBy(pair => places[pair.i].Place).ThenBy(static pair => pair.town.Town))
        {
            int count = System.Math.Min(System.Math.Min(left[town.Town], places[i].EachTown), places[i].Wants - got[i]);
            if (count <= 0) continue;
            got[i] += count;
            left[town.Town] -= count;
        }
        return got;
    }
}

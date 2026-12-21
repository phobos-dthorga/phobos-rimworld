using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Space;

/// <summary>
/// The numbers launch pads go by (LC1 in docs/development/launch-control.md): each pad of a home has one of its own, given once and kept, and a new
/// pad takes the lowest number nobody there holds. Game-free.
/// </summary>
public static class LaunchPadRule
{
    /// <summary>The lowest number, from 1, that is not among those held. Zero and less stand for "none yet".</summary>
    public static int LowestFree(IEnumerable<int> held)
    {
        var taken = new HashSet<int>(held);
        int number = 1;
        while (taken.Contains(number)) number++;
        return number;
    }

    /// <summary>
    /// Every pad's number, given the ones they hold now in the order they were built (0: none yet). A number held is never changed; each pad with
    /// none takes the lowest free one, the first built first.
    /// </summary>
    public static int[] Number(IReadOnlyList<int> held)
    {
        int[] numbers = held.Select(static one => one > 0 ? one : 0).ToArray();
        for (int i = 0; i < numbers.Length; i++)
            if (numbers[i] == 0) numbers[i] = LowestFree(numbers);
        return numbers;
    }
}

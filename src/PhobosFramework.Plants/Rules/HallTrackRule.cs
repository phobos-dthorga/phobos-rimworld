using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// The hall a travelling hoist works in, game-free (Framework 0.1068.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM250): its beam runs from the wall its post stands at
/// to the one opposite, and travels along both for as far as they go side by side under one roof. It is the same kind of place as a gantry crane's rails. Every figure is authored.
/// </summary>
public static class HallTrackRule
{
    /// <summary>The clear cells its beam spans, and how far it travels.</summary>
    public const int Narrowest = 3, Widest = 9, Shortest = 4, Longest = 40;

    /// <param name="wall">Whether something that holds the roof up fills a cell: a wall, a door, rock.</param>
    /// <param name="clear">Whether a cell has a roof over it and no such thing in it.</param>
    /// <param name="x">Where the post stands.</param>
    /// <param name="track">The longest hall found; where it is longer than a hoist travels, the part nearest the post.</param>
    public static CraneTrackFault Find(Func<int, int, bool> wall, Func<int, int, bool> clear, int x, int z, out CraneTrack track)
    {
        track = default;
        if (!clear(x, z)) return CraneTrackFault.NoRoof;
        var fault = CraneTrackFault.NoWall;
        foreach ((int dx, int dz) in new[] { (0, 1), (1, 0), (0, -1), (-1, 0) })
        {
            if (!wall(x + dx, z + dz)) continue;
            int span = 1;
            while (span <= Widest && clear(x - dx * span, z - dz * span)) span++;
            if (span < Narrowest || span > Widest || !wall(x - dx * span, z - dz * span))
            {
                if (fault == CraneTrackFault.NoWall) fault = CraneTrackFault.NoSpan;
                continue;
            }
            bool alongX = dx == 0;
            bool Whole(int at)
            {
                int ax = x + (alongX ? at : 0), az = z + (alongX ? 0 : at);
                if (!wall(ax + dx, az + dz) || !wall(ax - dx * span, az - dz * span)) return false;
                for (int i = 0; i < span; i++) if (!clear(ax - dx * i, az - dz * i)) return false;
                return true;
            }
            int low = 0, high = 0;
            while (low > -Longest && Whole(low - 1)) low--;
            while (high < Longest && Whole(high + 1)) high++;
            int length = high - low + 1;
            if (length > Longest)
            {
                low = Math.Clamp(-Longest / 2, low, high - Longest + 1);
                length = Longest;
            }
            if (length < Shortest)
            {
                if (fault != CraneTrackFault.None) fault = CraneTrackFault.Short;
                continue;
            }
            if (fault == CraneTrackFault.None && length <= track.Length) continue;
            // Its lower wall: the one the post stands at, or the one opposite.
            int lower = dx + dz > 0 ? -span : -1;
            track = alongX ? new CraneTrack(x + low, z + lower, true, length, span + 1) : new CraneTrack(x + lower, z + low, false, length, span + 1);
            fault = CraneTrackFault.None;
        }
        return fault;
    }
}

using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>One hop of a picture's way: the share of the whole picture it carries (0 for none), and the channels the relay radio at each end gives it: none
/// where microwave carries it, or a ground station's own radio.</summary>
public readonly record struct PictureHop(double Share, int AtFrom, int AtTo)
{
    public static readonly PictureHop None = new(0, 0, 0);
}

/// <summary>
/// The best way home for a moving picture, through relays (Radio 0.181.0; docs/development/radio-data-links.md). As <see cref="RelayRule"/> a way is as
/// good as its worst hop, but what a relay must have free depends on both the hops beside it: a picture that comes in by radio and goes on by radio needs
/// channels twice, and one that goes on by microwave once. So every way of up to a few hops is tried, the weak ones left as soon as they are seen to be.
/// Game-free. Node 0 is the camera; the relays follow it; the homes come last, from <c>firstHome</c>.
/// </summary>
public static class PictureWayRule
{
    /// <summary>A share this much greater is worth a longer way; less is no difference anybody sees.</summary>
    public const double Better = 0.001;

    /// <summary>The way found: the share of the picture that arrives, and the nodes from the camera to the home. Nothing arrives where none is found.</summary>
    public sealed record Way(double Share, IReadOnlyList<int> Path)
    {
        public bool Found => Share > 0;
    }

    public static readonly Way NoWay = new(0, Array.Empty<int>());

    /// <summary>The channels a picture takes of the relay radio at one node of a way: for what comes in and for what goes out.</summary>
    public static int ChannelsAt(IReadOnlyList<int> path, int place, Func<int, int, PictureHop> hop) =>
        (place > 0 ? hop(path[place - 1], path[place]).AtTo : 0) + (place + 1 < path.Count ? hop(path[place], path[place + 1]).AtFrom : 0);

    /// <summary>
    /// The way that brings home the most of the picture in at most <paramref name="maxHops"/> hops, and of those the shortest.
    /// <paramref name="free"/> is how many channels a node can give it; asked of no node that needs to give none.
    /// </summary>
    public static Way Best(int nodes, int firstHome, Func<int, int, PictureHop> hop, Func<int, int> free, int maxHops)
    {
        Way best = NoWay;
        var path = new List<int> { 0 };
        for (var hops = 1; hops <= maxHops; hops++) Go(1.0, 0, hops);
        return best;

        void Go(double share, int takenIn, int left)
        {
            var at = path[^1];
            for (var to = left == 1 ? firstHome : 1; to < (left == 1 ? nodes : firstHome); to++)
            {
                if (path.Contains(to)) continue;
                var next = hop(at, to);
                var worst = Math.Min(share, next.Share);
                if (worst <= best.Share + Better || !Has(at, at == 0 ? 0 : takenIn + next.AtFrom)) continue;
                path.Add(to);
                if (left > 1) Go(worst, next.AtTo, left - 1);
                else if (Has(to, next.AtTo)) best = new Way(worst, path.ToArray());
                path.RemoveAt(path.Count - 1);
            }
        }

        bool Has(int node, int channels) => channels <= 0 || free(node) >= channels;
    }
}

using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// The channels at relays between tiles (Radio 0.24.0; the relay design's rule 5, radio-advice-and-relays.md: "a relayed call takes
/// channels at each relay through the ledger; two at a relay between tiles, one in and one out"). Each relay is a small pool of channels,
/// counted by kind as a station's are (<see cref="Channels"/>): one use of a kind takes twice its channels at a relay, since a repeater
/// hears on one and sends on the other, and the radios on a use take turns. A call through a relay holds a <b>lease</b> there, renewed
/// each time its caller is asked about again and lapsing when it is not, so a convoy that stops asking frees its place by itself, and
/// nothing is saved. A kind that pre-empts (vehicle control) may take a place from the kinds served after it, as at a station. Nodes and
/// callers are any objects with equality; game-free, compiled into the tests.
/// </summary>
public sealed class RelayLedger
{
    /// <summary>One caller's place at a relay. <paramref name="Own"/> (Radio 0.181.0): the channels it holds to itself, where it is no call but a picture, and
    /// <paramref name="With"/> the caller whose own call shares them.</summary>
    readonly record struct Lease(object Caller, int Kind, int Until, int Since, int Own = 0, object? With = null);

    readonly Dictionary<object, List<Lease>> byNode = new();

    /// <summary>The channels one use of a channel takes at a relay: one in and one out. A relay with fewer passes on nothing.</summary>
    public const int PerUse = 2;

    /// <summary>A kind's shape at a relay: twice the channels of one use, one in and one out; the same turns.</summary>
    public static KindShape AtRelay(KindShape shape) => shape with { ChannelsPerUse = Math.Max(1, shape.ChannelsPerUse) * PerUse };

    List<Lease> Live(object node, int now)
    {
        if (!byNode.TryGetValue(node, out var leases)) return new List<Lease>();
        leases.RemoveAll(l => l.Until < now);
        if (leases.Count == 0) byNode.Remove(node);
        return leases;
    }

    /// <summary>The calls at a relay by kind, without this caller's; nor one that shares a picture's channels.</summary>
    static int[] Count(List<Lease> leases, int kinds, object? except)
    {
        var counts = new int[kinds];
        foreach (var lease in leases)
        {
            if (lease.Own > 0 || except != null && Equals(lease.Caller, except)) continue;
            if (leases.Exists(other => other.Own > 0 && Equals(other.With, lease.Caller))) continue;
            if (lease.Kind >= 0 && lease.Kind < kinds) counts[lease.Kind]++;
        }
        return counts;
    }

    /// <summary>The channels pictures hold to themselves at a relay, but for this caller's own and one it shares.</summary>
    static int Owned(List<Lease> leases, object? except)
    {
        var owned = 0;
        foreach (var lease in leases)
            if (except == null || !Equals(lease.Caller, except) && !Equals(lease.With, except)) owned += lease.Own;
        return owned;
    }

    static KindShape[] AtRelay(IReadOnlyList<KindShape> shapes)
    {
        var atRelay = new KindShape[shapes.Count];
        for (var k = 0; k < shapes.Count; k++) atRelay[k] = AtRelay(shapes[k]);
        return atRelay;
    }

    static int Room(List<Lease> leases, object caller, int kind, IReadOnlyList<KindShape> shapes, int channels) =>
        Channels.Room(kind, Count(leases, shapes.Count, caller), AtRelay(shapes), channels - Owned(leases, caller));

    /// <summary>
    /// The places that must go before this caller's call finds room: none where there is room already, null where nothing it may push aside would make any.
    /// A kind that pre-empts takes from the kinds served last, the newest first.
    /// </summary>
    static List<Lease>? InTheWay(List<Lease> leases, object caller, int kind, IReadOnlyList<KindShape> shapes, int channels)
    {
        var stay = new List<Lease>(leases);
        var gone = new List<Lease>();
        while (Room(stay, caller, kind, shapes, channels) <= 0)
        {
            if (!shapes[kind].Preempts) return null;
            var last = -1;
            for (var i = 0; i < stay.Count; i++)
            {
                var lease = stay[i];
                if (lease.Kind <= kind || lease.Kind >= shapes.Count || shapes[lease.Kind].Preempts) continue;
                if (last < 0 || lease.Kind > stay[last].Kind || lease.Kind == stay[last].Kind && lease.Since > stay[last].Since) last = i;
            }
            if (last < 0) return null;
            gone.Add(stay[last]);
            stay.RemoveAt(last);
        }
        return gone;
    }

    /// <summary>Whether this caller holds a place at this relay already.</summary>
    public bool Holds(object node, object caller, int now) => Live(node, now).Exists(l => Equals(l.Caller, caller));

    /// <summary>
    /// Whether this caller's call of this kind may pass through this relay now: it holds a place there already, there is room, or its kind
    /// pre-empts and a call of a kind served after it could make room.
    /// </summary>
    public bool HasRoom(object node, object caller, int kind, IReadOnlyList<KindShape> shapes, int channels, int now)
    {
        if (kind < 0 || kind >= shapes.Count || channels <= 0) return false;
        var leases = Live(node, now);
        if (leases.Exists(l => Equals(l.Caller, caller))) return true;
        return InTheWay(leases, caller, kind, shapes, channels) != null;
    }

    /// <summary>
    /// The channels left at a relay for a picture (Radio 0.181.0): what no call holds, and no other picture. Its own convoy's call
    /// (<paramref name="with"/>) is not counted, as the speech goes with it.
    /// </summary>
    public int Left(object node, object caller, object? with, IReadOnlyList<KindShape> shapes, int channels, int now)
    {
        var others = Live(node, now).FindAll(lease => !Equals(lease.Caller, caller) && (with == null || !Equals(lease.Caller, with)));
        return Math.Max(0, channels - Owned(others, null) - Channels.ChannelsHeld(Count(others, shapes.Count, null), AtRelay(shapes)));
    }

    /// <summary>Holds these channels for a picture at each relay on its way until then, and lets go of its channels anywhere else. It pushes nobody aside.</summary>
    public void HoldOwn(object caller, object? with, int kind, IReadOnlyDictionary<object, int> channelsAt, int now, int until)
    {
        Release(caller);
        foreach (var (node, channels) in channelsAt)
        {
            if (channels <= 0) continue;
            var leases = Live(node, now);
            leases.Add(new Lease(caller, kind, until, now, channels, with));
            byNode[node] = leases;
        }
    }

    /// <summary>
    /// Holds a place for this caller at each relay on its path until <paramref name="until"/>, and lets go of its places anywhere else. A
    /// relay with no room for it, where its kind pre-empts, loses the newest calls of the kinds served last until there is: those callers
    /// find no room at their next ask.
    /// </summary>
    public void Hold(object caller, int kind, IEnumerable<object> path, IReadOnlyList<KindShape> shapes, Func<object, int> channelsOf, int now, int until)
    {
        var on = new HashSet<object>(path);
        foreach (var node in new List<object>(byNode.Keys))
        {
            if (on.Contains(node)) continue;
            byNode[node].RemoveAll(l => Equals(l.Caller, caller));
            if (byNode[node].Count == 0) byNode.Remove(node);
        }
        foreach (var node in on)
        {
            var leases = Live(node, now);
            var mine = leases.FindIndex(l => Equals(l.Caller, caller));
            if (mine >= 0)
            {
                leases[mine] = leases[mine] with { Until = until, Kind = kind };
                continue;
            }
            if (kind >= 0 && kind < shapes.Count && InTheWay(leases, caller, kind, shapes, channelsOf(node)) is { } gone) leases.RemoveAll(gone.Contains);
            leases.Add(new Lease(caller, kind, until, now));
            byNode[node] = leases;
        }
    }

    /// <summary>Lets go of every place this caller holds.</summary>
    public void Release(object caller)
    {
        foreach (var node in new List<object>(byNode.Keys))
        {
            byNode[node].RemoveAll(l => Equals(l.Caller, caller));
            if (byNode[node].Count == 0) byNode.Remove(node);
        }
    }

    /// <summary>How many calls and pictures pass through this relay now, and how many channels they hold there.</summary>
    public (int Calls, int Channels) Use(object node, IReadOnlyList<KindShape> shapes, int now)
    {
        var leases = Live(node, now);
        return (leases.Count, Owned(leases, null) + Channels.ChannelsHeld(Count(leases, shapes.Count, null), AtRelay(shapes)));
    }

    /// <summary>Forgets everything: a new game.</summary>
    public void Clear() => byNode.Clear();
}

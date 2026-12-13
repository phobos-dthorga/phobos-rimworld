using System;
using System.Collections.Generic;
using Phobos.Framework.Space;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A link's round trip, for the link sheets (Radio 0.461.0; docs/development/signal-delay.md, LT1 and LT2): the hops' lengths as each hop's link
/// already measured them, through <see cref="LinkDelay"/>. It decides nothing yet; from LT3 the hands-on aim will read it.
/// <para>Which relays rebuild the signal [A, the record's "Relays" section]: a satellite repeats as it hears (a bent pipe), and so do a vehicle's
/// or an aircraft's repeater kit and a relay that passes speech alone; a relay mast, relay post or home station that sends data on does so through
/// its modem, which takes a whole frame in before it sends it, so it adds a frame's time. The same split the road camera's search makes.</para>
/// <para>Cost: worked out only while a link sheet is open, from the hops it already holds: at most four sums a frame. Nothing runs in the background.</para>
/// </summary>
public static class RoundTrips
{
    /// <summary>Whether a relay takes a whole frame in before it sends it on.</summary>
    public static bool Rebuilds(RelayNode relay) =>
        relay.Owner is not ISpaceNode && RelayNodes.ClassOf(relay) == RelayClass.Station && !relay.End.Radio.Props.relayOnly && RadioData.HasFastModem(relay.End);

    /// <summary>A control frame's time at the full picture's speed, which hands-on control rides; none where no picture kind is defined.</summary>
    public static double FrameSeconds(RadioRulesDef rules)
    {
        if (DefDatabase<ChannelKindDef>.GetNamedSilentFail(RadioNet.PictureKindName)?.mode is not { } mode) return 0.0;
        return LinkDelay.FrameSeconds(rules.controlFrameBytes, PictureRule.FullBps(mode.bandwidthHz, mode.requiredSnrDb, rules.pictureShortfallDb));
    }

    /// <summary>A chain between world tiles, hop by hop, or null where a hop has no line.</summary>
    public static ChainDelay? Of(IReadOnlyList<WorldLinkPath> hops, RadioRulesDef rules)
    {
        if (hops.Count == 0 || hops.Count > 8) return null;
        Span<double> metres = stackalloc double[hops.Count];
        Span<bool> rebuilds = stackalloc bool[hops.Count];
        for (int i = 0; i < hops.Count; i++)
        {
            if (hops[i].Link == null) return null;
            metres[i] = hops[i].Metres;
            rebuilds[i] = i < hops.Count - 1 && Rebuilds(hops[i].B);
        }
        return LinkDelay.Of(metres, rebuilds, FrameSeconds(rules));
    }

    /// <summary>Whether Plain names it: only once people would notice it.</summary>
    public static bool Felt(ChainDelay delay, RadioRulesDef rules) => delay.RoundTripSeconds > rules.delayFeltSeconds;
}
